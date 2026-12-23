#!/usr/bin/env bash
set -euo pipefail

dist="$(cd "$1" && pwd)"
installer="$dist/install.sh"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

fail() {
  echo "FAIL: $*" >&2
  exit 1
}

install_into() {
  local home="$1" url="$2"
  HOME="$home" PATH="/usr/bin:/bin:/usr/sbin:/sbin" VOCABDRILL_DOWNLOAD_URL="$url" bash "$installer"
}

wait_for_text() {
  local file="$1" text="$2" tries=200
  until [[ -f "$file" ]] && grep -q "$text" "$file"; do
    (( tries-- > 0 )) || return 1
    sleep 0.1
  done
}

menu_output() {
  local home="$1" command="$1/.local/bin/vocabdrill"
  ( sleep 30; pkill -KILL -f "^$command" ) > /dev/null 2>&1 &
  local watchdog=$!
  ( wait_for_text "$home/menu.raw" "Enter a mode number:" || true
    printf '1\r'
    wait_for_text "$home/menu.raw" "Enter a file name or number:" || true
    printf '\033'; sleep 0.5; printf '\033'; sleep 0.5; printf 'y'; sleep 1
  ) | script -q -F "$home/menu.raw" "$command" > /dev/null || true
  { kill "$watchdog" && wait "$watchdog"; } 2>/dev/null || true
  perl -pe 's/\e\[[0-9;]*[A-Za-z]//g; s/\r//g; s/[ \t]+$//' "$home/menu.raw"
}

scenario_fresh_install() {
  local home="$work/fresh"
  mkdir -p "$home"
  local output
  output="$(install_into "$home" "file://$dist")"

  local app="$home/vocabdrill"
  [[ -x "$app/vocabdrill" ]] || fail "executable installed"
  [[ -f "$app/LICENSE" ]] || fail "LICENSE installed"
  [[ "$(readlink "$home/.local/bin/vocabdrill")" == "$app/vocabdrill" ]] || fail "command link"
  [[ "$(find "$app/content" -name '*.txt' | wc -l | tr -d ' ')" == 15 ]] || fail "15 demo word lists"
  grep -q '"TargetLanguage": "fr_FR"' "$app/configuration/config.json" || fail "demo config"
  grep -q '"Mode": "Both"' "$app/configuration/config.json" || fail "demo config sets Mode Both"
  grep -q "is not in your PATH" <<< "$output" || fail "PATH hint"

  local menu
  menu="$(menu_output "$home")"
  grep -q "The config file is invalid" <<< "$menu" && fail "first run asked to restore the config"
  grep -q "^Enter a mode number: 1$" <<< "$menu" || fail "demo config shows the mode screen"
  grep -q "^15     wild animals" <<< "$menu" || fail "menu lists the demo word lists"
  grep -q "NATURE" <<< "$menu" || fail "menu shows categories"
  echo "PASS: fresh install"
}

scenario_update_keeps_user_data() {
  local home="$work/update"
  mkdir -p "$home"
  install_into "$home" "file://$dist" > /dev/null

  local app="$home/vocabdrill"
  rm "$app/content/body.txt"
  printf 'red\trouge\n' > "$app/content/colors.txt"
  printf '{\n  "WordRepetitionsAmount": 3,\n  "FileCompletionsForSuccess": 3,\n  "Theme": "Nord",\n  "TargetLanguage": "fr_FR",\n  "Voice": ""\n}\n' > "$app/configuration/config.json"
  cp "$app/configuration/config.json" "$work/config.before"
  mkdir -p "$app/.vocabdrill"
  printf '[]\n' > "$app/.vocabdrill/statistics.json"
  printf 'old' > "$app/vocabdrill"

  install_into "$home" "file://$dist" > /dev/null

  cmp -s "$app/vocabdrill" <(tar -xzOf "$dist/vocabdrill-osx-arm64.tar.gz" vocabdrill/vocabdrill) || fail "executable replaced"
  [[ ! -e "$app/content/body.txt" ]] || fail "deleted word list restored"
  [[ -f "$app/content/colors.txt" ]] || fail "own word list kept"
  cmp -s "$work/config.before" "$app/configuration/config.json" || fail "config kept"
  [[ "$(cat "$app/.vocabdrill/statistics.json")" == "[]" ]] || fail "statistics kept"
  echo "PASS: update keeps word lists, config, and progress"
}

scenario_checksum_mismatch() {
  local home="$work/mismatch" fake="$work/fake-dist"
  mkdir -p "$home" "$fake"
  cp "$dist/SHA256SUMS" "$fake/"
  printf 'not the release' > "$fake/vocabdrill-osx-arm64.tar.gz"

  if install_into "$home" "file://$fake" > "$work/mismatch.out" 2>&1; then
    fail "install succeeded with a wrong checksum"
  fi
  grep -q "does not match SHA256SUMS" "$work/mismatch.out" || fail "checksum message"
  [[ ! -e "$home/vocabdrill" && ! -e "$home/.local" ]] || fail "nothing installed after a wrong checksum"
  echo "PASS: wrong checksum installs nothing"
}

scenario_windows_package() {
  local zip="$dist/vocabdrill-win-x64.zip" listing
  [[ -f "$zip" ]] || fail "Windows archive packaged"
  listing="$(unzip -Z1 "$zip")"
  grep -qx "vocabdrill/vocabdrill.exe" <<< "$listing" || fail "Windows archive holds vocabdrill.exe"
  grep -qx "vocabdrill/LICENSE" <<< "$listing" || fail "Windows archive holds LICENSE"
  grep -qx "vocabdrill/configuration/config.json" <<< "$listing" || fail "Windows archive holds the demo config"
  [[ "$(grep -c '^vocabdrill/content/.*\.txt$' <<< "$listing")" == 15 ]] || fail "Windows archive holds 15 demo word lists"
  unzip -q "$zip" vocabdrill/vocabdrill.exe -d "$work/windows"
  local type
  type="$(file -b "$work/windows/vocabdrill/vocabdrill.exe")"
  [[ "$type" == *PE32+* && "$type" == *console* && "$type" == *x86-64* ]] || fail "vocabdrill.exe is a Windows x64 console executable"
  grep -q " vocabdrill-win-x64.zip$" "$dist/SHA256SUMS" || fail "SHA256SUMS lists the Windows archive"
  grep -q " install.ps1$" "$dist/SHA256SUMS" || fail "SHA256SUMS lists install.ps1"
  (cd "$dist" && shasum -a 256 -c SHA256SUMS > /dev/null) || fail "SHA256SUMS matches every file"
  if LC_ALL=C grep -q $'[^\t -~]' "$dist/install.ps1"; then
    fail "install.ps1 is ASCII only"
  fi
  if command -v pwsh > /dev/null; then
    INSTALL_PS1="$dist/install.ps1" pwsh -NoProfile -Command '$errors = $null; [System.Management.Automation.Language.Parser]::ParseFile($env:INSTALL_PS1, [ref] $null, [ref] $errors) > $null; $errors | ForEach-Object { $_.ToString() }; exit $errors.Count' \
      || fail "install.ps1 parses"
  fi
  echo "PASS: Windows package"
}

scenario_fresh_install
scenario_update_keeps_user_data
scenario_checksum_mismatch
scenario_windows_package
