#!/usr/bin/env bash
set -euo pipefail

download_url="${VOCABDRILL_DOWNLOAD_URL:-https://github.com/mdev-m/vocabdrill/releases/latest/download}"
archive="vocabdrill-osx-arm64.tar.gz"
app_dir="$HOME/vocabdrill"
bin_dir="$HOME/.local/bin"

fail() {
  echo "vocabdrill install: $*" >&2
  exit 1
}

case "$(uname -s)" in
  MINGW* | MSYS* | CYGWIN*)
    fail "on Windows, run this in PowerShell instead: irm https://github.com/mdev-m/vocabdrill/releases/latest/download/install.ps1 | iex"
    ;;
esac

[[ "$(uname -s)" == "Darwin" && "$(uname -m)" == "arm64" ]] \
  || fail "vocabdrill runs on macOS on Apple silicon and on Windows only."

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

echo "Downloading vocabdrill..."
curl -fsSL "$download_url/$archive" -o "$work/$archive" || fail "could not download $download_url/$archive"
curl -fsSL "$download_url/SHA256SUMS" -o "$work/SHA256SUMS" || fail "could not download $download_url/SHA256SUMS"

(cd "$work" && grep " $archive\$" SHA256SUMS | shasum -a 256 -c - > /dev/null 2>&1) \
  || fail "the checksum of $archive does not match SHA256SUMS. Nothing was installed."

tar -xzf "$work/$archive" -C "$work"
package="$work/vocabdrill"

mkdir -p "$app_dir"
cp "$package/vocabdrill" "$app_dir/.vocabdrill-new"
chmod +x "$app_dir/.vocabdrill-new"
mv -f "$app_dir/.vocabdrill-new" "$app_dir/vocabdrill"
cp "$package/LICENSE" "$app_dir/LICENSE"

if [[ ! -e "$app_dir/content" ]]; then
  cp -R "$package/content" "$app_dir/content"
  echo "Added demo word lists to $app_dir/content."
fi

if [[ ! -e "$app_dir/configuration/config.json" ]]; then
  mkdir -p "$app_dir/configuration"
  cp "$package/configuration/config.json" "$app_dir/configuration/config.json"
fi

mkdir -p "$bin_dir"
ln -sfn "$app_dir/vocabdrill" "$bin_dir/vocabdrill"

echo "Installed vocabdrill in $app_dir."

case ":$PATH:" in
  *":$bin_dir:"*)
    echo "Run: vocabdrill"
    ;;
  *)
    echo
    echo "$bin_dir is not in your PATH. Add it, then open a new Terminal window:"
    echo
    echo "  echo 'export PATH=\"\$HOME/.local/bin:\$PATH\"' >> ~/.zshrc"
    echo
    echo "Or run vocabdrill directly: $app_dir/vocabdrill"
    ;;
esac
