#!/usr/bin/env bash
set -euo pipefail

forced="${1:-false}"
base="${2:-}"

if [[ "$forced" == "true" ]]; then
  echo "run=true"
  exit 0
fi

if git diff --name-only "$base...HEAD" | grep -qE '\.cs$|(^|/)stryker-config\.json$|(^|/)dotnet-tools\.json$'; then
  echo "run=true"
else
  echo "run=false"
fi
