#!/usr/bin/env bash
set -euo pipefail

binary="$(cd "$(dirname "$1")" && pwd)/$(basename "$1")"
work="$(mktemp -d)"
trap 'pkill -KILL -f "$work/" 2>/dev/null || true; rm -rf "$work"' EXIT

current_output=""

fail() {
  echo "FAIL: $*" >&2
  if [[ -f "$current_output" ]]; then
    echo "--- screen output ---" >&2
    cat "$current_output" >&2
  fi
  exit 1
}

new_app_folder() {
  local folder="$work/$1"
  mkdir -p "$folder/content"
  cp "$binary" "$folder/vocabdrill"
  printf 'summer\tété\n' > "$folder/content/seasons.txt"
  echo "$folder"
}

write_simple_config() {
  mkdir -p "$1/configuration"
  printf '{\n  "WordRepetitionsAmount": 5,\n  "FileCompletionsForSuccess": 3,\n  "Theme": "Dark",\n  "TargetLanguage": "en_US",\n  "Voice": "",\n  "Mode": "Simple"\n}\n' > "$1/configuration/config.json"
}

wait_for_text() {
  local file="$1" text="$2" tries=200
  until [[ -f "$file" ]] && grep -q "$text" "$file"; do
    (( tries-- > 0 )) || return 1
    sleep 0.1
  done
}

wait_for_count() {
  local file="$1" text="$2" count="$3" tries=200
  until [[ -f "$file" ]] && (( $(grep -o "$text" "$file" | wc -l) >= count )); do
    (( tries-- > 0 )) || return 1
    sleep 0.1
  done
}

run_in_pty() {
  local folder="$1" input="$2"
  ( sleep 30; pkill -KILL -f "^$folder/vocabdrill" 2>/dev/null || true ) &
  local watchdog=$!
  (cd "$folder" && "$input" "$folder" | script -q -F output.raw "$folder/vocabdrill" > /dev/null) || true
  { kill "$watchdog" && wait "$watchdog"; } 2>/dev/null || true
  perl -pe 's/\e\[[0-9;]*[A-Za-z]//g; s/\r//g; s/[ \t]+$//' "$folder/output.raw" > "$folder/output.txt"
  current_output="$folder/output.txt"
}

expect_lines_in_order() {
  local output="$1"
  shift
  perl -CSDA -e '
    my ($file, @patterns) = @ARGV;
    open my $in, "<:encoding(UTF-8)", $file or die;
    my $i = 0;
    while (my $line = <$in>) {
      chomp $line;
      last if $i == @patterns;
      $i++ if $line =~ /\A$patterns[$i]\z/;
    }
    if ($i < @patterns) { print STDERR "missing line matching: $patterns[$i]\n"; exit 1; }
  ' "$output" "$@" || fail "screen output"
}

statistics_field() {
  python3 -I -c '
import json, sys
records = json.load(open(sys.argv[1]))
assert len(records) == 1, records
print(records[0][sys.argv[2]])
' "$1/.vocabdrill/statistics.json" "$2"
}

file_id() {
  head -n 1 "$1/content/seasons.txt" | sed -n 's/^# vocabdrill-id: \([0-9a-f]\{8\}\)$/\1/p'
}

success_input() {
  wait_for_text "$1/output.raw" "Enter a file name or number:" || true; printf 'winter\r'
  sleep 0.5; printf 'seasons\r'
  sleep 0.5; printf '1\r'
  sleep 0.5; printf '\r'
  sleep 0.5; printf 'ete\r'
  sleep 0.5; printf '\r'
  sleep 0.5; printf 'été\r'
  sleep 0.5; printf 'x'
  sleep 1; printf '\033'
  sleep 0.5; printf 'y'
  sleep 1
}

scenario_success() {
  local folder
  folder="$(new_app_folder success)"
  write_simple_config "$folder"
  run_in_pty "$folder" success_input

  local menu_row
  menu_row="$(printf '%-7s%-55s%-7s' 1 seasons 1)"
  expect_lines_in_order "$folder/output.txt" \
    'WELCOME TO VOCABDRILL!' \
    'No\.    File name {46}Words  Completions' \
    '_{80}' \
    "${menu_row}0" \
    'Today practice time: 0 minutes' \
    'Week practice time: 0 minutes' \
    'Total practice time: 0 minutes' \
    'Enter a file name or number: winter' \
    'File not found\.' \
    'Enter a file name or number: seasons' \
    'Enter repetitions per word \(5\): 1' \
    'Shuffle the words\? \(Y/n\)' \
    '={34} VOCABULARY ={34}' \
    'summer  été' \
    'summer' \
    'Enter the translation: ete' \
    'Wrong\. The correct answer is: été' \
    'summer' \
    'Enter the translation:' \
    'The correct answer is: été' \
    'summer' \
    'Enter the translation: été' \
    'Great!' \
    'CONGRATULATIONS!!!' \
    'Practice time: 0 minutes, [0-9]+ seconds?' \
    'Press any key to return to the menu\.' \
    'WELCOME TO VOCABDRILL!' \
    "${menu_row}1" \
    'Today practice time: 0 minutes' \
    'Week practice time: 0 minutes' \
    'Total practice time: 0 minutes' \
    'Enter a file name or number:' \
    'Quit vocabdrill\? \(y/n\) y'

  perl -0777 -ne 'exit(/^={34} VOCABULARY ={34}\nsummer  été\n\nsummer\n/m ? 0 : 1)' "$folder/output.txt" \
    || fail "vocabulary table and empty line right before the first exercise"

  perl -0777 -ne 'exit(/Enter a file name or number: \r?\nQuit vocabdrill\? \(y\/n\) y\r?\n\e\[0m\e\[2J\e\[H/ ? 0 : 1)' "$folder/output.raw" \
    || fail "exit sequence after Esc and y at the menu"

  [[ ! -e "$folder/.vocabdrill/vocabdrill.db" ]] || fail "Simple mode created the database"

  local id
  id="$(file_id "$folder")"
  [[ -n "$id" ]] || fail "file ID inserted as line 1"
  [[ "$(sed -n 2p "$folder/content/seasons.txt")" == $'summer\tété' ]] || fail "exercise line preserved"
  [[ "$(statistics_field "$folder" FileId)" == "$id" ]] || fail "statistics FileId"
  [[ "$(statistics_field "$folder" FileCompletions)" == 1 ]] || fail "statistics FileCompletions"
  local seconds
  seconds="$(statistics_field "$folder" TotalPracticeSeconds)"
  (( seconds >= 1 && seconds <= 20 )) || fail "statistics TotalPracticeSeconds = $seconds"
  echo "PASS: success flow"
}

restore_input() {
  wait_for_text "$1/output.raw" "restore the default" || true; printf 'y'
  wait_for_text "$1/output.raw" "Enter a vocabulary name or number:" || true; printf '\033'
  wait_for_text "$1/output.raw" "Quit vocabdrill?" || true; printf 'y'
  sleep 1
}

scenario_restore_default() {
  local folder
  folder="$(new_app_folder restore)"
  run_in_pty "$folder" restore_input

  expect_lines_in_order "$folder/output.txt" \
    'The config file is invalid\. Would you like to restore the default\? \(y/n\) y' \
    'WELCOME TO VOCABDRILL!' \
    'No\.    Vocabulary {33}Words  Success  Last practiced' \
    '_{80}' \
    "$(printf '%-7s%-43s%-7s' 1 seasons 1)0%" \
    'Today practice time: 0 minutes' \
    'Week practice time: 0 minutes' \
    'Total practice time: 0 minutes' \
    'Enter a vocabulary name or number:' \
    'Quit vocabdrill\? \(y/n\) y'

  perl -0777 -ne 'exit(/Enter a vocabulary name or number: \r?\nQuit vocabdrill\? \(y\/n\) y\r?\n\e\[0m\e\[2J\e\[H/ ? 0 : 1)' "$folder/output.raw" \
    || fail "exit sequence after Esc and y at the smart menu"

  printf '{\n  "WordRepetitionsAmount": 5,\n  "FileCompletionsForSuccess": 3,\n  "Theme": "Dark",\n  "TargetLanguage": "en_US",\n  "Voice": "",\n  "AutoPlay": false,\n  "PlayAtStart": true,\n  "DisplayVocabularyOnStart": true,\n  "AutoTips": false,\n  "Mode": "Smart",\n  "SessionWordsAmount": 20,\n  "SuccessRateForSuccess": 80\n}\n' > "$work/expected-config.json"
  cmp -s "$work/expected-config.json" "$folder/configuration/config.json" || fail "restored config.json"
  [[ -f "$folder/configuration/themes/Dark.json" ]] || fail "Dark.json recreated"
  [[ -f "$folder/.vocabdrill/vocabdrill.db" ]] || fail "Smart mode created the database"
  [[ -n "$(file_id "$folder")" ]] || fail "sync inserted the file ID as line 1"
  echo "PASS: restored default config opens the smart menu"
}

sigterm_input() {
  local folder="$1"
  wait_for_text "$folder/output.raw" "Enter a file name or number:" || true; printf 'seasons\r'
  sleep 0.5; printf '3\r'
  sleep 0.5; printf '\r'
  sleep 2; printf 'ét'
  sleep 1; pkill -TERM -f "^$folder/vocabdrill"
  sleep 2
}

scenario_sigterm() {
  local folder
  folder="$(new_app_folder sigterm)"
  write_simple_config "$folder"
  run_in_pty "$folder" sigterm_input

  pgrep -f "^$folder/vocabdrill" > /dev/null && fail "process still running after SIGTERM"
  perl -0777 -ne 'exit(/Enter the translation:\e\[[0-9;]*m ét\e\[0m\e\[2J\e\[H/ ? 0 : 1)' "$folder/output.raw" \
    || fail "exit sequence right after the typed text"
  grep -q 'End this session?' "$folder/output.txt" && fail "SIGTERM asked to end the session"

  [[ "$(statistics_field "$folder" FileId)" == "$(file_id "$folder")" ]] || fail "statistics FileId"
  [[ "$(statistics_field "$folder" FileCompletions)" == 1 ]] || fail "statistics FileCompletions"
  local seconds
  seconds="$(statistics_field "$folder" TotalPracticeSeconds)"
  (( seconds >= 1 && seconds <= 20 )) || fail "statistics TotalPracticeSeconds = $seconds"
  echo "PASS: SIGTERM during a practice"
}

autoplay_pause_input() {
  wait_for_text "$1/output.raw" "Enter a file name or number:" || true; printf 'seasons\r'
  sleep 0.5; printf '1\r'
  sleep 0.5; printf '\r'
  sleep 0.5; printf 'ete\r'
  sleep 0.5; printf 'x'
  sleep 0.5; printf ' '
  sleep 0.5; printf 'été\r'
  sleep 0.5; printf 'x'
  sleep 1; printf '\033'
  sleep 0.5; printf 'y'
  sleep 1
}

scenario_autoplay_pause() {
  local folder
  folder="$(new_app_folder autoplay)"
  mkdir -p "$folder/configuration"
  printf '{\n  "WordRepetitionsAmount": 5,\n  "FileCompletionsForSuccess": 3,\n  "Theme": "Dark",\n  "TargetLanguage": "xx_XX",\n  "Voice": "",\n  "AutoPlay": true,\n  "Mode": "Simple"\n}\n' > "$folder/configuration/config.json"
  run_in_pty "$folder" autoplay_pause_input

  expect_lines_in_order "$folder/output.txt" \
    'Voice is unavailable: no voice found for xx_XX\.' \
    'Enter a file name or number: seasons' \
    'Enter repetitions per word \(5\): 1' \
    'Shuffle the words\? \(Y/n\)' \
    'summer' \
    'Enter the translation: ete' \
    'Wrong\. The correct answer is: été' \
    '' \
    'summer' \
    'Enter the translation: été' \
    'Great!' \
    'CONGRATULATIONS!!!' \
    'Quit vocabdrill\? \(y/n\) y'
  [[ "$(statistics_field "$folder" FileCompletions)" == 1 ]] || fail "statistics FileCompletions"
  echo "PASS: AutoPlay pause after a wrong answer"
}

file_order_input() {
  wait_for_text "$1/output.raw" "Enter a file name or number:" || true; printf 'seasons\r'
  sleep 0.5; printf '1\r'
  sleep 0.5; printf 'n'
  sleep 0.5; printf 'été\r'
  sleep 0.5; printf 'hiver\r'
  sleep 0.5; printf 'printemps\r'
  sleep 0.5; printf 'x'
  sleep 1; printf '\033'
  sleep 0.5; printf 'y'
  sleep 1
}

scenario_file_order() {
  local folder
  folder="$(new_app_folder file-order)"
  printf 'summer\tété\nwinter\thiver\nspring\tprintemps\n' > "$folder/content/seasons.txt"
  mkdir -p "$folder/configuration"
  printf '{\n  "WordRepetitionsAmount": 5,\n  "FileCompletionsForSuccess": 3,\n  "Theme": "Dark",\n  "TargetLanguage": "fr_FR",\n  "Voice": "",\n  "DisplayVocabularyOnStart": false,\n  "Mode": "Simple"\n}\n' > "$folder/configuration/config.json"
  run_in_pty "$folder" file_order_input

  expect_lines_in_order "$folder/output.txt" \
    'Enter a file name or number: seasons' \
    'Enter repetitions per word \(5\): 1' \
    'Shuffle the words\? \(Y/n\) n' \
    'summer' \
    'Enter the translation: été' \
    'Great!' \
    'winter' \
    'Enter the translation: hiver' \
    'Great!' \
    'spring' \
    'Enter the translation: printemps' \
    'Great!' \
    'CONGRATULATIONS!!!' \
    'Quit vocabdrill\? \(y/n\) y'
  grep -q 'Wrong\.' "$folder/output.txt" && fail "file order not followed"
  echo "PASS: file order after n at the shuffle question"
}

smart_quit_input() {
  wait_for_text "$1/output.raw" "Enter a vocabulary name or number:" || true; printf '\033'
  sleep 0.5; printf 'y'
  sleep 1
}

scenario_config_upgrade() {
  local folder
  folder="$(new_app_folder upgrade)"
  mkdir -p "$folder/configuration"
  printf '{\n  "WordRepetitionsAmount": 5,\n  "FileCompletionsForSuccess": 3,\n  "Theme": "Dark",\n  "TargetLanguage": "fr_FR",\n  "Voice": ""\n}\n' > "$folder/configuration/config.json"
  run_in_pty "$folder" smart_quit_input

  expect_lines_in_order "$folder/output.txt" \
    'WELCOME TO VOCABDRILL!' \
    'Enter a vocabulary name or number:' \
    'Quit vocabdrill\? \(y/n\) y'
  grep -q 'The config file is invalid' "$folder/output.txt" && fail "1.0.0 config treated as invalid"

  printf '{\n  "WordRepetitionsAmount": 5,\n  "FileCompletionsForSuccess": 3,\n  "Theme": "Dark",\n  "TargetLanguage": "fr_FR",\n  "Voice": "",\n  "AutoPlay": false,\n  "PlayAtStart": true,\n  "DisplayVocabularyOnStart": true,\n  "AutoTips": false,\n  "Mode": "Smart",\n  "SessionWordsAmount": 20,\n  "SuccessRateForSuccess": 80\n}\n' > "$work/expected-upgraded-config.json"
  cmp -s "$work/expected-upgraded-config.json" "$folder/configuration/config.json" || fail "1.0.0 config.json completed with optional fields"
  echo "PASS: 1.0.0 config completed at startup"
}

refresh_input() {
  local folder="$1" prompt="Enter a file name or number:"
  wait_for_count "$folder/output.raw" "$prompt" 1 || true
  printf 'winter\thiver\n' > "$folder/content/winter.txt"
  printf '\022'
  wait_for_text "$folder/output.raw" "winter" || true
  wait_for_count "$folder/output.raw" "$prompt" 2 || true
  printf 'spring\tprintemps\n' > "$folder/content/spring.txt"
  printf '\033[15~'
  wait_for_text "$folder/output.raw" "spring" || true
  wait_for_count "$folder/output.raw" "$prompt" 3 || true
  printf '\033'
  wait_for_text "$folder/output.raw" "Quit vocabdrill?" || true
  printf 'y'
  sleep 1
}

scenario_refresh() {
  local folder
  folder="$(new_app_folder refresh)"
  mkdir -p "$folder/configuration"
  printf '{\n  "WordRepetitionsAmount": 5,\n  "FileCompletionsForSuccess": 3,\n  "Theme": "Dark",\n  "TargetLanguage": "fr_FR",\n  "Voice": "",\n  "Mode": "Simple"\n}\n' > "$folder/configuration/config.json"
  TERM=xterm-256color run_in_pty "$folder" refresh_input

  expect_lines_in_order "$folder/output.txt" \
    'WELCOME TO VOCABDRILL!' \
    "$(printf '%-7s%-55s%-7s' 1 seasons 1)0" \
    'WELCOME TO VOCABDRILL!' \
    "$(printf '%-7s%-55s%-7s' 1 seasons 1)0" \
    "$(printf '%-7s%-55s%-7s' 2 winter 1)0" \
    'WELCOME TO VOCABDRILL!' \
    "$(printf '%-7s%-55s%-7s' 1 seasons 1)0" \
    "$(printf '%-7s%-55s%-7s' 2 spring 1)0" \
    "$(printf '%-7s%-55s%-7s' 3 winter 1)0" \
    'Enter a file name or number:' \
    'Quit vocabdrill\? \(y/n\) y'
  [[ "$(grep -c 'Quit vocabdrill?' "$folder/output.txt")" == 1 ]] || fail "F5 read as Esc"
  echo "PASS: menu refresh with Control-R and F5"
}

statistics_input() {
  local folder="$1" prompt="Enter a file name or number:"
  wait_for_count "$folder/output.raw" "$prompt" 1 || true
  printf -- '-s\r'
  wait_for_text "$folder/output.raw" "1–30 of 32" || true
  printf '\033[C'
  wait_for_text "$folder/output.raw" "31–32 of 32" || true
  printf 'x\033[D'
  wait_for_count "$folder/output.raw" "1–30 of 32" 2 || true
  printf '\r'
  wait_for_count "$folder/output.raw" "$prompt" 2 || true
  printf '\033'
  wait_for_text "$folder/output.raw" "Quit vocabdrill?" || true
  printf 'y'
  sleep 1
}

scenario_statistics() {
  local folder
  folder="$(new_app_folder statistics)"
  mkdir -p "$folder/configuration" "$folder/.vocabdrill"
  printf '{\n  "WordRepetitionsAmount": 5,\n  "FileCompletionsForSuccess": 3,\n  "Theme": "Dark",\n  "TargetLanguage": "fr_FR",\n  "Voice": "",\n  "Mode": "Simple"\n}\n' > "$folder/configuration/config.json"
  python3 -I -c '
import datetime, json, sys
days = {(datetime.date(2026, 11, 1) + datetime.timedelta(days=i)).isoformat(): 120 for i in range(31)}
json.dump([{"FileId": "7f3a9c2e", "FileCompletions": 2, "TotalPracticeSeconds": 7200, "Days": days}], open(sys.argv[1], "w"))
' "$folder/.vocabdrill/statistics.json"
  run_in_pty "$folder" statistics_input

  expect_lines_in_order "$folder/output.txt" \
    'Enter a file name or number: -s' \
    '={34} STATISTICS ={34}' \
    'Date {8}Day {8}Practice time' \
    '_{80}' \
    '2026-12-01  Tuesday    2 minutes' \
    '2026-11-02  Monday     2 minutes' \
    '1–30 of 32\. Press → for the next page\.' \
    'Total practice time: 2 hours, 0 minutes' \
    'Press Esc or Enter to return to the menu\.' \
    '2026-11-01  Sunday     2 minutes' \
    'Earlier {16}58 minutes' \
    '31–32 of 32\. Press ← for the previous page\.' \
    '2026-12-01  Tuesday    2 minutes' \
    '1–30 of 32\. Press → for the next page\.' \
    'WELCOME TO VOCABDRILL!' \
    'Enter a file name or number:' \
    'Quit vocabdrill\? \(y/n\) y'
  [[ "$(grep -c 'Quit vocabdrill?' "$folder/output.txt")" == 1 ]] || fail "arrow read as Esc"
  echo "PASS: statistics screen with pages and Enter back to the menu"
}

scenario_success
scenario_restore_default
scenario_statistics
scenario_sigterm
scenario_autoplay_pause
scenario_file_order
scenario_config_upgrade
scenario_refresh
