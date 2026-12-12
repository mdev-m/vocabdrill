#!/usr/bin/env bash
set -euo pipefail

publish_dir="$1"
out_dir="$2"
windows_publish_dir="${3:-}"
archive="vocabdrill-osx-arm64.tar.gz"
windows_archive="vocabdrill-win-x64.zip"

stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT

stage_package() {
  local package="$1" executable="$2" source="$3"
  mkdir -p "$package/configuration"
  cp "$source/$executable" "$package/$executable"
  cp -R examples/content "$package/content"
  cp examples/configuration/config.json "$package/configuration/config.json"
  cp LICENSE README.md "$package/"
}

mkdir -p "$out_dir"
out_dir="$(cd "$out_dir" && pwd)"

stage_package "$stage/macos/vocabdrill" vocabdrill "$publish_dir"
chmod +x "$stage/macos/vocabdrill/vocabdrill"
COPYFILE_DISABLE=1 tar -czf "$out_dir/$archive" -C "$stage/macos" vocabdrill
cp install.sh "$out_dir/install.sh"
sums=("$archive" install.sh)
echo "Packaged $out_dir/$archive"

if [[ -n "$windows_publish_dir" ]]; then
  stage_package "$stage/windows/vocabdrill" vocabdrill.exe "$windows_publish_dir"
  rm -f "$out_dir/$windows_archive"
  (cd "$stage/windows" && zip -qrX "$out_dir/$windows_archive" vocabdrill)
  cp install.ps1 "$out_dir/install.ps1"
  sums+=("$windows_archive" install.ps1)
  echo "Packaged $out_dir/$windows_archive"
fi

(cd "$out_dir" && shasum -a 256 "${sums[@]}" > SHA256SUMS)
