#!/usr/bin/env bash
# Decides whether a pull request runs the macOS publish job: it does when the PR has the
# label `publish`, or when it changes files that affect the build, the packaging, or the install.
# A project file where only the <Version> line changed does not count: the release workflow checks it.
# Usage: publish-needed.sh <base> <head> <has-publish-label: true|false>
set -euo pipefail

base=${1:?usage: publish-needed.sh <base> <head> <has-publish-label>}
head=${2:?usage: publish-needed.sh <base> <head> <has-publish-label>}
label=${3:?usage: publish-needed.sh <base> <head> <has-publish-label>}

if [[ $label == true ]]; then
  echo "Label publish is set."
  echo "needed=true" >>"${GITHUB_OUTPUT:-/dev/stdout}"
  exit 0
fi

pattern='(\.csproj$|^Directory\.Build\.props$|^global\.json$|^install\.sh$|^install\.ps1$|^tests/e2e/|^\.github/scripts/package-release\.sh$|^\.github/workflows/release\.yml$|^examples/)'

only_version_changed() {
  [[ $1 == *.csproj ]] || return 1
  local changes
  changes=$(git diff --unified=0 "$base...$head" -- "$1" | grep -E '^[+-]' | grep -vE '^(\+\+\+|---) ' || true)
  [[ -n $changes ]] && ! grep -qvE '^[+-][[:space:]]*<Version>[^<]*</Version>[[:space:]]*$' <<<"$changes"
}

matched=""
while IFS= read -r file; do
  if [[ -n $file ]] && ! only_version_changed "$file"; then
    matched+="$file"$'\n'
  fi
done < <(git diff --name-only "$base...$head" | grep -E "$pattern" || true)
matched=${matched%$'\n'}
if [[ -n $matched ]]; then
  echo "Files that affect the build or the packaging changed:"
  sed 's/^/  /' <<<"$matched"
  echo "needed=true" >>"${GITHUB_OUTPUT:-/dev/stdout}"
else
  echo "No build or packaging files changed; add the label publish to run the job."
  echo "needed=false" >>"${GITHUB_OUTPUT:-/dev/stdout}"
fi
