#!/usr/bin/env bash
# TDD guard: in a commit range, feat: and fix: commits (the GREEN step) must not modify tests/.
# Tests change only in test: (RED) and refactor: commits.
# Usage: check-tdd-commits.sh <base> <head>
set -euo pipefail

base=${1:?usage: check-tdd-commits.sh <base> <head>}
head=${2:?usage: check-tdd-commits.sh <base> <head>}
status=0

while IFS= read -r line; do
  sha=${line%% *}
  subject=${line#* }
  if grep -Eq '^(feat|fix)(\([^)]*\))?!?:' <<<"$subject"; then
    changed=$(git diff-tree --root --no-commit-id --name-only -r "$sha" -- tests/)
    if [[ -n $changed ]]; then
      echo "::error::${sha:0:7} \"$subject\" modifies tests/ in a GREEN commit:"
      sed 's/^/  /' <<<"$changed"
      status=1
    fi
  fi
done < <(git log --no-merges --format='%H %s' "$base..$head")

if [[ $status -eq 0 ]]; then
  echo "TDD guard: no feat/fix commit in $base..$head modifies tests/."
fi
exit $status
