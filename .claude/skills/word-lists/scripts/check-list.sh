#!/usr/bin/env bash
set -u

if [ "$#" -eq 0 ]; then
  echo "usage: check-list.sh <file.txt>..." >&2
  exit 2
fi

status=0
for file in "$@"; do
  if [ ! -f "$file" ]; then
    echo "$file: not found"
    status=1
    continue
  fi
  if ! iconv -f UTF-8 -t UTF-8 "$file" >/dev/null 2>&1; then
    echo "$file: not valid UTF-8"
    status=1
    continue
  fi
  awk -F '\t' -v file="$file" '
    function trim(s) { gsub(/^[ \t\r]+|[ \t\r]+$/, "", s); return s }
    {
      line = $0
      if (NR == 1 && substr(line, 1, 3) == "\357\273\277") line = substr(line, 4)
      if (trim(line) == "----") {
        if (open) { open = 0 } else { open = NR }
        next
      }
      if (open) next
      if (trim(line) == "" || trim(line) ~ /^#/) next
      n = split(line, raw, "\t")
      parts = 0
      for (i = 1; i <= n; i++) {
        p = trim(raw[i])
        if (p != "") { parts++; part[parts] = p }
      }
      if (parts != 2) {
        printf "%s:%d: error: needs exactly original<Tab>translation: %s\n", file, NR, line
        errors++
        next
      }
      pairs++
      key = tolower(part[1])
      if (key in seen) {
        printf "%s:%d: warning: original repeats line %d: %s\n", file, NR, seen[key], part[1]
        warnings++
      } else {
        seen[key] = NR
      }
      if (index(part[2], "\342\200\231") > 0) {
        printf "%s:%d: warning: typographic apostrophe in translation, use '\''\n", file, NR
        warnings++
      }
    }
    END {
      if (open) { printf "%s:%d: error: notes are not closed: \"----\" has no closing \"----\"\n", file, open; errors++ }
      if (errors == 0 && pairs == 0) { printf "%s: error: no pairs\n", file; exit 1 }
      if (errors > 0) exit 1
      if (warnings > 0) { printf "%s: %d pairs, %d warnings\n", file, pairs, warnings; exit 1 }
      printf "%s: OK, %d pairs\n", file, pairs
    }
  ' "$file" || status=1
done
exit "$status"
