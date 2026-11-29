#!/usr/bin/env bash
set -euo pipefail

publish_dir="$1"
out_dir="$2"
archive="vocabdrill-osx-arm64.tar.gz"

stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT
package="$stage/vocabdrill"

mkdir -p "$package/configuration" "$out_dir"
cp "$publish_dir/vocabdrill" "$package/vocabdrill"
chmod +x "$package/vocabdrill"
cp -R examples/content "$package/content"
cp examples/configuration/config.json "$package/configuration/config.json"
cp LICENSE README.md "$package/"

COPYFILE_DISABLE=1 tar -czf "$out_dir/$archive" -C "$stage" vocabdrill
cp install.sh "$out_dir/install.sh"
(cd "$out_dir" && shasum -a 256 "$archive" install.sh > SHA256SUMS)

echo "Packaged $out_dir/$archive"
