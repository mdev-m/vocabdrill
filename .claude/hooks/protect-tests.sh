#!/usr/bin/env bash
# PreToolUse hook for the implementer agent (.claude/agents/implementer.md).
# Blocks writes to tests/ so the GREEN phase cannot change the tests it must pass.
# Exit 2 blocks the tool call; stderr is shown to the agent.
# Best effort for Bash: CI (.github/scripts/check-tdd-commits.sh) is the final gate.
set -euo pipefail

input=$(cat)
tool=$(jq -r '.tool_name // empty' <<<"$input")
root=${CLAUDE_PROJECT_DIR:-$(jq -r '.cwd // empty' <<<"$input")}
root=${root%/}

block() {
  echo "Blocked: $1. The implementer must not modify tests/ or rewrite git history." \
       "If a test looks wrong, stop and report it to the user." >&2
  exit 2
}

shopt -s nocasematch # macOS file systems are case-insensitive

case "$tool" in
  Edit|Write|MultiEdit|NotebookEdit)
    path=$(jq -r '.tool_input.file_path // .tool_input.notebook_path // empty' <<<"$input")
    [[ -z $path ]] && exit 0
    [[ $path != /* ]] && path="$root/$path"
    if [[ $path == "$root/tests/"* || $path == "$root/tests" ]]; then
      block "$tool on $path"
    fi
    # Paths with .. could escape the prefix check; refuse those that mention tests.
    if [[ $path == *"/../"* && $path == *tests* ]]; then
      block "$tool on $path"
    fi
    ;;
  Bash)
    cmd=$(jq -r '.tool_input.command // empty' <<<"$input")
    # Commands that rewrite history or discard changes can undo the red commit.
    if grep -Eiq '(^|[^[:alnum:]_-])git[[:space:]]+(reset|rebase|restore|checkout|stash|clean|apply|am|cherry-pick|revert|filter-branch|update-ref)([^[:alnum:]_-]|$)|commit[^;&|]*--amend' <<<"$cmd"; then
      block "git history or worktree command"
    fi
    if grep -Eiq '(^|[^[:alnum:]_.-])tests(/|[[:space:]]|$)' <<<"$cmd"; then
      # Redirection into tests/
      if grep -Eiq '>>?[[:space:]]*["'"'"']?[^[:space:]]*tests/' <<<"$cmd"; then
        block "redirection into tests/"
      fi
      # File-mutating commands in a command that references tests/
      if grep -Eiq '(^|[^[:alnum:]_-])(rm|mv|cp|ln|touch|mkdir|rmdir|tee|truncate|dd|install|rsync|patch|chmod)([^[:alnum:]_-]|$)|sed[[:space:]]+(-[a-z]*[[:space:]]+)*-[a-z]*i|perl[[:space:]]+-[a-z]*i|git[[:space:]]+(mv|rm|add)' <<<"$cmd"; then
        block "file-changing command that references tests/"
      fi
    fi
    ;;
esac

exit 0
