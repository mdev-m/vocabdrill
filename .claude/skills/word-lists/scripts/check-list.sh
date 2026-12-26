#!/usr/bin/env bash
set -u
shopt -s nocaseglob nullglob

if [ "$#" -eq 0 ]; then
  echo "usage: check-list.sh <file.txt>..." >&2
  exit 2
fi

refs=$(mktemp)
counts=$(mktemp)
trap 'rm -f "$refs" "$counts"' EXIT

status=0
for file in "$@"; do
  if [ ! -f "$file" ]; then
    echo "$file: not found"
    status=1
    continue
  fi
  if ! perl -MEncode -0777 -ne 'eval { decode("UTF-8", $_, Encode::FB_CROAK); 1 } or exit 1' "$file"; then
    echo "$file: not valid UTF-8"
    status=1
    continue
  fi
  : >"$refs"
  awk -F '\t' -v file="$file" -v refs="$refs" -v counts="$counts" '
    function trim(s) { gsub(/^[ \t\r]+|[ \t\r]+$/, "", s); return s }
    {
      line = $0
      if (NR == 1 && substr(line, 1, 3) == "\357\273\277") line = substr(line, 4)
      if (trim(line) == "----") {
        if (open) { open = 0 } else { open = NR }
        next
      }
      if (open) next
      t = trim(line)
      if (index(t, "# vocabdrill-audio:") == 1) {
        name = trim(substr(t, 20))
        if (name == "" || tolower(name) !~ /\.wav$/ || index(name, "/") > 0 || index(name, "\\") > 0) {
          printf "%s:%d: warning: audio line ignored, the name must end in .wav and have no / or \\: %s\n", file, NR, t
          warnings++
        } else {
          if (audio != "") {
            printf "%s:%d: warning: audio line replaces line %d above the same pair\n", file, NR, audioLine
            warnings++
          }
          audio = name
          audioLine = NR
        }
        next
      }
      if (t == "# vocabdrill-type: pronunciation" && pairs == 0) pronunciation = 1
      if (t == "# vocabdrill-type: translation" && pairs == 0) pronunciation = 0
      if (t == "" || t ~ /^#/) next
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
      if (audio != "") { print audioLine "\t" audio > refs; audio = "" }
      key = tolower(part[1])
      if (key in seen) {
        printf "%s:%d: warning: original repeats line %d: %s\n", file, NR, seen[key], part[1]
        warnings++
      } else {
        seen[key] = NR
      }
      if (pronunciation && part[1] != part[2]) {
        printf "%s:%d: warning: a pronunciation pair needs the same text on both sides\n", file, NR
        warnings++
      }
      if (index(part[2], "\342\200\231") > 0) {
        printf "%s:%d: warning: typographic apostrophe in translation, use '\''\n", file, NR
        warnings++
      }
    }
    END {
      if (audio != "") { printf "%s:%d: warning: audio line has no pair below it\n", file, audioLine; warnings++ }
      if (open) { printf "%s:%d: error: notes are not closed: \"----\" has no closing \"----\"\n", file, open; errors++ }
      if (errors == 0 && pairs == 0) { printf "%s: error: no pairs\n", file; errors++ }
      printf "%d %d %d\n", pairs, errors, warnings > counts
    }
  ' "$file"
  read -r pairs errors warnings <"$counts"

  dir=$(dirname "$file")
  recordings=0
  while IFS=$'\t' read -r line name; do
    recordings=$((recordings + 1))
    wav="$dir/$name"
    if [ ! -f "$wav" ]; then
      echo "$file:$line: error: recording not found: $wav"
      errors=$((errors + 1))
    elif command -v afinfo >/dev/null 2>&1; then
      format=$(afinfo "$wav" 2>/dev/null | grep 'Data format')
      case "$format" in
        *", Int16"*) ;;
        *)
          echo "$file:$line: warning: $name is not 16-bit PCM WAV: ${format:-unreadable}"
          warnings=$((warnings + 1))
          ;;
      esac
    fi
  done <"$refs"

  if [ "$recordings" -gt 0 ]; then
    for wav in "$dir"/*.wav; do
      [ -f "$wav" ] || continue
      if ! cut -f 2 "$refs" | grep -qixF "$(basename "$wav")"; then
        echo "$file: warning: recording not used by any pair: $wav"
        warnings=$((warnings + 1))
      fi
    done
  fi

  if [ "$errors" -gt 0 ]; then
    status=1
  elif [ "$warnings" -gt 0 ]; then
    echo "$file: $pairs pairs, $recordings recordings, $warnings warnings"
    status=1
  elif [ "$recordings" -gt 0 ]; then
    echo "$file: OK, $pairs pairs, $recordings recordings"
  else
    echo "$file: OK, $pairs pairs"
  fi
done
exit "$status"
