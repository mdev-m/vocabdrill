# vocabdrill — Specification

vocabdrill is a single-user console application for macOS and Windows for memorizing foreign words and phrases by typing their translations repeatedly. It runs locally, has no accounts, and is licensed under MIT.

## 1. Terms

| Term | Meaning |
|---|---|
| App folder | The folder that contains the `vocabdrill` executable. All paths are relative to it. |
| Content file | A `.txt` file inside `content/` with exercises. |
| Exercise | One line of a content file: an original and its translation. An original may be a word, a phrase, or a sentence. |
| Notes | Text of a content file between two `----` lines (§5.7), shown during a practice but not drilled. |
| Tip | The notes of one exercise (§5.7), shown on request or automatically (§10.6). |
| Spoken side | The side of the exercises of a content file that voice speaks: `translation` or `original` (§5.8). |
| Recording | A `.wav` file in the folder of a content file that holds the sound of one exercise (§5.9). |
| Category | A first-level subfolder of `content/`. |
| File ID | A unique identifier stored inside a content file. |
| Practice | One session of drilling the exercises of one content file. |
| Word repetitions | `R`: the number of correct answers an exercise needs before it leaves the practice. |
| File completion | A practice that ends with every exercise of the file shown at least once, by finishing (§10.4) or by Esc → y (§10.3). A practice adds at most one completion. |

## 2. Platform

- macOS, Terminal.app and iTerm2; Windows 11, Windows Terminal.
- Distributed as a self-contained single-file executable: `vocabdrill` for `osx-arm64` (Apple Silicon) and `vocabdrill.exe` for `win-x64`, which also runs on Windows on Arm through x64 emulation. The .NET runtime is not required on the user's machine.
- On Windows, at startup the application turns on virtual terminal processing of the console output, so the escape sequences of §7–§10 take effect; when it cannot, startup continues.
- All text I/O uses UTF-8. Console input and output encodings are set to UTF-8 at startup.

## 3. App folder layout

```
vocabdrill                   executable (vocabdrill.exe on Windows)
.vocabdrill/                 hidden on macOS; files the application needs but the user does not edit
  statistics.json
configuration/
  config.json
  themes/
    Dark.json
    Light.json
    ...
content/
  <files>.txt                files without a category
  <Category>/                category
    <files>.txt
    <subfolders>/...         files belong to <Category>
  Archive/                   archived files, hidden from the menu
```

The executable resolves every path from its own location. The executable requires the app folder to run.

## 4. Startup sequence

1. Set console encodings to UTF-8.
2. Load and validate `configuration/config.json` (§6).
3. Recreate missing or invalid built-in theme files (§7.3). Load and validate the configured theme (§7). Apply the theme: fill the screen with the background color.
4. Ensure the terminal is at least 80 columns wide (§8).
5. Resolve the voice (§12).
6. Show the menu (§9). With `Mode` `Smart` or `Both`, step 6 follows [spec-smart.md](spec-smart.md) S2.

## 5. Content files

### 5.1 Format

- Encoding: UTF-8. A UTF-8 BOM is accepted. Line endings: LF or CRLF.
- Each line is one of:
  - **Blank line** — empty or whitespace only. Ignored.
  - **Comment** — first non-whitespace character is `#`. Ignored, except the File ID (§5.5), the spoken side (§5.8), and recordings (§5.9). A `#` in the middle of an exercise line is part of the text.
  - **Exercise** — `original<TAB>translation`.
  - **Notes delimiter** — `----` after trimming. Lines between an opening and a closing delimiter are notes (§5.7), not blank lines, comments, or exercises.
- There is no header line.

### 5.2 Exercise line parsing

1. Split the line by tab characters.
2. Trim each part. Drop parts that are empty after trimming.
3. Exactly two parts must remain: `original` and `translation`. Any other count makes the line invalid.
4. In each part, replace every run of whitespace with a single space.

### 5.3 Reading result

The reader returns one of:

| Result | Condition | Message |
|---|---|---|
| Exercises | At least one valid exercise, no invalid lines, every notes block closed. The result also holds the file notes (§5.7) and the spoken side (§5.8). | — |
| Empty | Zero exercises (empty file, or only blank, comment, and notes lines) | `The file is empty.` |
| Invalid structure | At least one invalid line. The first invalid line is reported. | `Invalid file structure on line {line}. Each line must be: original<Tab>translation.` |
| Notes not closed | An opening `----` without a closing one; no invalid line above it. `{line}` is the line of the opening `----`. | `Notes are not closed: "----" on line {line} has no closing "----".` |
| Invalid encoding | The file is not valid UTF-8 | `The file must be UTF-8 encoded.` |
| Not found | The file or its folder was deleted or moved after the menu was shown | `File not found.` |
| Access denied | The file exists, but the user has no permission to read it | `Cannot read the file: permission denied.` |
| Read failed | Any other I/O error while reading the file | `Could not read the file: general error.` |

Encoding is checked before structure: a file that is not valid UTF-8 returns Invalid encoding, whatever its lines contain. Lines are checked from the top: an invalid line above an unclosed `----` is reported as Invalid structure; lines below it are notes text.

After any message the menu prompt `Enter a file name or number:` appears again.

### 5.4 Exercise model

```
Exercise
  string Original
  string Translation
  int    SuccessAmount   // 0 on load
  string Tip             // notes that follow the exercise (§5.7); empty when none
  string Recording       // path of the recording (§5.9); empty when none
  ExerciseType Type      // exercise type of the file (§5.10)
```

### 5.5 File ID

- Format: a comment line `# vocabdrill-id: <id>`, where `<id>` is 8 lowercase hex characters, as the first line of the file (after the BOM, if present). The same text on any other line is not an ID: it is a comment, or notes text inside a notes block (§5.7).
- Every menu scan (§9.1) ensures each listed file has a unique ID:
  - A file without an ID gets a new ID line inserted as its first line, after the BOM if present.
  - When several files share an ID, the file with the earliest creation time keeps it; on equal times, the first in menu order keeps it. Each other file gets its ID line replaced with a new ID.
- Writing an ID preserves the rest of the file byte for byte and uses the file's existing line ending style.
- The ID keeps statistics attached to a file through renames, moves inside `content/`, and content edits. Deleting the ID line makes the file new for statistics.

### 5.6 Answer comparison

An answer matches a translation when both strings are equal after:
1. Trimming and replacing whitespace runs with a single space.
2. Unicode normalization to NFC.
3. Comparison with `StringComparison.OrdinalIgnoreCase`.

Accents and diacritics are significant: `e`, `é`, `è`, `ê` are different letters, as are `c` and `ç`.

### 5.7 Notes

- A notes block starts at a delimiter line (`----` after trimming) and ends at the next one. The delimiters are not shown. Other runs of dashes (`---`, `-----`) are ordinary lines.
- Inside a block every line is text: lines starting with `#` and lines with tabs are not parsed. Trailing whitespace is trimmed; blank lines are kept, except at the start and end of the block, which are dropped. A block without text adds nothing.
- A block above the first exercise belongs to the file (file notes). A block below an exercise belongs to the nearest exercise above it and is that exercise's tip (§10.6).
- Several blocks that belong to the same file or exercise are joined with one empty line between them.
- Notes are not spoken, not compared with answers, not counted in the Words column (§9.2), and not shown in the vocabulary (§10.2).

### 5.8 Spoken side

- A comment line that, after trimming, is exactly `# vocabdrill-speak: original` or `# vocabdrill-speak: translation`, above the first exercise and outside notes blocks, sets the spoken side of the file. Voice (§12.2) speaks the original or the translation of each exercise accordingly.
- Without such a line the spoken side is `translation`. When there are several, the last one counts.
- The same text below the first exercise, with any other value, or inside a notes block is an ordinary comment or notes text.

### 5.9 Recordings

- A comment line that, after trimming, starts with `# vocabdrill-audio:`, outside notes blocks, sets the recording of the next exercise line below it; blank lines, comments, and notes blocks may stand between. The rest of the line, trimmed, is the file name of the recording, in the folder of the content file. The recording of the exercise is the path of that file.
- When several such lines come before the same exercise, the last one counts. An exercise without such a line has no recording.
- The name must end in `.wav` (case-insensitive) and contain neither `/` nor `\`. With another name, with an empty name, below the last exercise, or inside a notes block, the line is an ordinary comment or notes text.
- The reader does not check that the file exists; playback does (§12.2). Recordings are not content files and are not listed in the menu (§9.1).
- A recording is a WAV file with 16-bit PCM samples; mono at 22,050 Hz is enough for speech. Other WAV encodings may not play on Windows.
- Recordings are placed, by convention, in a folder of their own inside a category, together with their content file: `content/<Category>/<list>/<list>.txt` and its `.wav` files. A first-level folder would show as a category of its own.

### 5.10 Exercise type

- A comment line that, after trimming, is exactly `# vocabdrill-type: translation` or `# vocabdrill-type: pronunciation`, above the first exercise and outside notes blocks, sets the type of every exercise of the file: `Translation` (the user types the translation, §10.2) or `Pronunciation` (the user listens to the word and types nothing, §10.7).
- Without such a line the type is `Translation`. When there are several, the last one counts.
- The same text below the first exercise, with any other value, or inside a notes block is an ordinary comment or notes text.
- The exercise lines of a pronunciation file keep the structure of §5.2; by convention both sides hold the same text, the word with its meaning in parentheses: `un chat (a cat)⇥un chat (a cat)`.

## 6. Configuration

### 6.1 config.json

```json
{
  "WordRepetitionsAmount": 5,
  "FileCompletionsForSuccess": 3,
  "Theme": "Dark",
  "TargetLanguage": "en_US",
  "Voice": "",
  "AutoPlay": false,
  "PlayAtStart": true,
  "DisplayVocabularyOnStart": true,
  "AutoTips": false,
  "Mode": "Smart",
  "SessionWordsAmount": 20,
  "SuccessRateForSuccess": 80,
  "RepetitionsForSuccess": 3
}
```

| Field | Rule | Purpose |
|---|---|---|
| WordRepetitionsAmount | integer, 1–99 | Default `R` offered before a practice |
| FileCompletionsForSuccess | integer, 1–99 | A menu row is shown in the success color when the file's completions ≥ this value |
| Theme | non-empty string; a built-in theme name or the name of an existing file in `configuration/themes/` | Active theme |
| TargetLanguage | string matching `^[a-z]{2}_[A-Z]{2}$` | Locale of translations, used to pick a voice |
| Voice | string, may be empty | Name of a voice of the system (§12.1); empty means the first listed voice for TargetLanguage (§12.1) |
| AutoPlay | `true` or `false`; optional, a missing field means `false` | Speak the translation automatically, when an exercise appears or after the answer (PlayAtStart, §12.2) |
| PlayAtStart | `true` or `false`; optional, a missing field means `true` | With AutoPlay `true`: `true` speaks the exercise when it appears, `false` speaks it after the answer (§12.2); ignored while AutoPlay is `false` |
| DisplayVocabularyOnStart | `true` or `false`; optional, a missing field means `true` | Print the file's originals and translations before the first exercise (§10.2) |
| AutoTips | `true` or `false`; optional, a missing field means `false` | Print each exercise's tip when the exercise appears, instead of on `tt` (§10.6) |
| Mode, SessionWordsAmount, SuccessRateForSuccess, RepetitionsForSuccess | optional; rules and defaults in spec-smart S14 | Smart mode (spec-smart S14) |

- The file is valid when it is a JSON object containing all fields except the optional ones, with valid values. Unknown fields are ignored. Integers must be JSON integers (`5.0` is invalid), strings must be JSON strings, booleans must be JSON `true` or `false`, and `null` is invalid. A UTF-8 BOM is accepted.
- A Theme name is matched case-sensitively; a name containing `/` is invalid.
- The application reads the file and writes it only during restore and when a valid file lacks optional fields.
- A valid file that lacks optional fields is rewritten at startup with the missing fields added after the existing ones, in the order of the default content, with their default values. Existing fields, their values and order, and unknown fields are kept. The file is written as UTF-8 without BOM, LF line endings, two-space indentation, one field per line, non-ASCII characters as they are (characters outside the Basic Multilingual Plane, such as emoji, as `\u` escapes), and a final line break. The write is atomic: the content goes to a temporary file `.config.json.vocabdrill-tmp` in `configuration/`, which gets the file's permissions and is renamed over `config.json`; a leftover temporary file is overwritten. A read-only `config.json` is not changed. When it cannot be written, startup continues; the fields are added at a later start. Nothing is printed.
- The default content above is hard-coded in the application. Restore writes exactly that text (UTF-8 without BOM, LF line endings) and creates `configuration/` when it is missing. When the file cannot be written, startup continues with the default config; the question is asked again at the next start.

### 6.2 Invalid or missing config

1. Print `The config file is invalid. Would you like to restore the default? (y/n)`.
2. `y` — write the default config and continue startup.
3. `n` — print `Fix configuration/config.json or restore the default to start vocabdrill. Press Enter to exit.` Exit on Enter. The terminal stays open.

Keys other than `y` and `n` (case-insensitive) are ignored.

## 7. Themes

### 7.1 Theme file

`configuration/themes/<Name>.json`:

```json
{
  "Background": "#1E1E1E",
  "Text": "#FFFFFF",
  "Success": "#4EC94E",
  "Error": "#F14C4C",
  "Notes": "#FFD700"
}
```

`Background`, `Text`, `Success`, and `Error` are required; `Notes` is optional. Each color is a JSON string in `#RRGGBB` format (hex digits in either case). A missing `Notes` is the built-in theme's Notes color (§7.2) when the file name is a built-in theme name, and the theme's `Text` color otherwise; the file is not changed. Unknown fields are ignored. A UTF-8 BOM is accepted. A file that cannot be read is invalid.

| Color | Used for |
|---|---|
| Background | Whole screen background |
| Text | All regular text |
| Success | `Great!`, `CONGRATULATIONS!!!`, menu rows of mastered files |
| Error | `Wrong.` |
| Notes | File notes (§5.7) |

The Muted color is not in the theme file; it is computed from the theme: each channel is `0.55 × Text + 0.45 × Background`, rounded to the nearest integer (halves up). Muted is used for `Enter the translation:` and for tips (§10.6).

### 7.2 Built-in themes

| Name | Background | Text | Success | Error | Notes |
|---|---|---|---|---|---|
| Dark | #1E1E1E | #FFFFFF | #4EC94E | #F14C4C | #FFD700 |
| Light | #FFFFFF | #1E1E1E | #107C10 | #C50F1F | #986801 |
| Blue | #012456 | #FFFFFF | #3BD16F | #FF6B6B | #FFD700 |
| SolarizedDark | #002B36 | #93A1A1 | #859900 | #DC322F | #B58900 |
| Nord | #2E3440 | #ECEFF4 | #A3BE8C | #BF616A | #EBCB8B |
| Gruvbox | #282828 | #EBDBB2 | #B8BB26 | #FB4934 | #FABD2F |
| Dracula | #282A36 | #F8F8F2 | #50FA7B | #FF5555 | #F1FA8C |
| Monokai | #272822 | #F8F8F2 | #A6E22E | #F92672 | #E6DB74 |
| Latte | #EFF1F5 | #4C4F69 | #2E7D1F | #D20F39 | #A0620F |
| Paper | #F7F0E1 | #433422 | #3F6B2A | #A33A2B | #8A5A12 |

### 7.3 Loading and recovery

- At startup every built-in theme file that is missing or invalid (including a missing `themes/` folder) is recreated from the hard-coded definition without asking, whichever theme is configured. The file is written in the layout of §7.1, with all five colors (UTF-8 without BOM, LF line endings, upper-case hex). When a file cannot be written, it is skipped without a message; for the configured theme the hard-coded definition is used for this session.
- Custom theme file invalid: use the hard-coded Dark theme for this session and show `Theme file {name}.json is invalid. Using Dark.` above the menu.
- Rendering: 24-bit color when the `COLORTERM` environment variable is `truecolor` or `24bit`, or when the `WT_SESSION` environment variable is set and not empty (Windows Terminal); otherwise the nearest color of the 256-color palette. Colors are set with SGR sequences: `ESC[38;2;{r};{g};{b}m` and `ESC[48;2;{r};{g};{b}m` for 24-bit, `ESC[38;5;{n}m` and `ESC[48;5;{n}m` for 256 colors; `ESC[0m` resets.
- Nearest color: the palette entry 16–255 with the smallest squared RGB distance; on a tie, the lowest index. Cube levels are 0, 95, 135, 175, 215, 255; grays are 8 + 10·k for k = 0…23. Entries 0–15 are skipped.
- On every exit (normal, Esc, signal) the application resets terminal colors and clears the screen.

## 8. Terminal size

- Layout width `W` is 80 columns. Output never uses more than `W` columns, regardless of the window width.
- At startup, when the window is narrower than 80 columns, the application requests a resize to 80 columns with the escape sequence `ESC[8;{rows};80t`. Terminals that ignore it, such as Windows Terminal, keep their width.
- When the window is still narrower than 80 columns, the menu shows `Please widen the window to at least 80 columns.` above the header. The width is checked each time the menu is shown; the application does not wait for the resize.

## 9. Menu

### 9.1 Scan

- Scan `content/` recursively for files with the `.txt` extension (case-insensitive). Skip `content/Archive/` and everything in it.
- Files directly in `content/` have no category and come first.
- Each first-level subfolder is a category. Files from deeper subfolders belong to their first-level category.
- Order (all names sorted alphabetically, case-insensitive, culture-invariant):
  1. Files without a category.
  2. Categories. Inside a category: its own files, then each subfolder in order, depth-first, with the same rule.
- A category without files is hidden.
- `Archive` is matched case-insensitively. Hidden files and folders (names starting with `.`) are skipped. Symbolic links to folders are not followed; symbolic links to files are listed. A subfolder that cannot be read is skipped.
- Equal names under the case-insensitive comparison are ordered by ordinal comparison.
- A missing `content/` folder is created; when it cannot be created, the menu shows no files.
- Numbers start at 1 and continue across categories.
- The menu rescans `content/` and reloads statistics every time it is shown.

### 9.2 Layout

```
WELCOME TO VOCABDRILL!

No.    File name                                              Words  Completions
________________________________________________________________________________
1      greetings                                              24     3
2      numbers                                                40     0
==================================== FRENCH ====================================
3      irregular verbs                                        112    1
4      food                                                   35     5

Today practice time: 35 minutes
Week practice time: 2 hours, 10 minutes
Total practice time: 25 hours, 20 minutes
Enter a file name or number:
```

Columns, left-aligned, separated by two spaces (total width `W`):

| Column | Width | Content |
|---|---|---|
| No. | 5 | File number |
| File name | 53 | File name without `.txt`. Longer names are cut to 52 characters plus `…` |
| Words | 5 | Number of exercise lines (blank and comment lines excluded); 0 when the file cannot be read or is not valid UTF-8 |
| Completions | 11 | FileCompletions from statistics, 0 when absent |

- The underline is `W` underscore characters.
- Category separator: the category folder name in upper case, padded with one space on each side, centered in a line of `=` characters of length `W`. When the padding is odd, the extra `=` goes to the right. Names longer than `W − 6` are cut with `…`.
- A row is drawn in the Success color when Completions ≥ FileCompletionsForSuccess.
- Empty `content/`: the list area shows `No files found. Add .txt files to the content folder.`
- The practice time lines follow the list: today, week, total (§11.3).
- Lengths are counted in user-perceived characters (a letter with a combining accent is one character). Lines have no trailing spaces. Upper case uses the invariant culture; a cut category name keeps its first `W − 7` characters plus `…`.
- Screen order: messages above the menu, one per line, in startup order (ThemeInvalid, NarrowWindow, VoiceUnavailable); the welcome line; a blank line; the header; the underline; the list; the page line (§9.3), when shown; a blank line; the today, week, and total practice time lines; the prompt.

### 9.3 Pages

- A page holds up to 100 files. Pages are split by file number.
- When a category continues on the next page, its separator is repeated at the top of that page.
- When there are more than 100 files, a page line follows the list:
  - First page: `1–100 of 250. Press → for the next page.`
  - Middle page: `101–200 of 250. Press ← for the previous page, → for the next page.`
  - Last page: `201–250 of 250. Press ← for the previous page.`
- Arrow keys switch pages only while the input is empty. Switching pages clears the screen and shows the menu again.

### 9.4 Input

The prompt `Enter a file name or number:` accepts text, Backspace, Enter, Esc, ← / →, and F5 / Ctrl+R.

On Enter the trimmed input is resolved in this order:
1. Input of ASCII digits only, without a leading zero, with a value from 1 to the number of files, selects the file with that number.
2. Otherwise input equal to `-s` or `-statistics` under the rules of §5.6 opens the statistics screen (§11.4). A file named `-s` or `-statistics` is selected by its number. The menu shows no hint for the command.
3. Otherwise the input is compared to file names (without `.txt`) using the rules of §5.6.
   - One match: that file.
   - Several matches: print `Several files are named "{name}": {numbers}. Enter the file number.` and prompt again. `{name}` is the trimmed input; `{numbers}` is a comma-separated list of file numbers in ascending order.
   - No match: print `File not found.` and prompt again.

The selected file is read (§5.3). On success:

`Enter repetitions per word ({default}):`
- The input is trimmed. Enter on empty input uses WordRepetitionsAmount.
- Input of ASCII digits only, without a leading zero, with a value from 1 to 99, is accepted.
- Any other input prints `Invalid input. Enter a number from 1 to 99.` and prompts again.
- Esc returns to `Enter a file name or number:`.

After accepted repetitions:

`Shuffle the words? (Y/n)`
- `y` or Enter — Shuffle is `y`: exercises are picked at random (§10.2).
- `n` — Shuffle is `n`: exercises follow file order (§10.2).
- `y` and `n` are case-insensitive. The accepted `y` or `n` is echoed; Enter echoes nothing. A new line follows. Other keys are ignored.
- Esc returns to `Enter a file name or number:`.

Esc at `Enter a file name or number:` discards the typed text and prints `Quit vocabdrill? (y/n)` on a new line:
- `y` — exit the application.
- `n` — clear the screen and show the menu at its first page, as at startup.
- Keys other than `y` and `n` (case-insensitive) are ignored.

F5 or Ctrl+R at `Enter a file name or number:` discards the typed text, clears the screen, and shows the menu at its first page, as at startup (§9.1: `content/` is rescanned and statistics are reloaded). The key echoes nothing. The menu shows no hint for it.

A message after the input (file not found, several files, a reading error, invalid repetitions) is printed on its own line, and the prompt is printed again below it without redrawing the menu; Esc at the repetitions prompt or at the shuffle question prints `Enter a file name or number:` again in the same way. ← on the first page and → on the last page are ignored. After a practice the menu shows its first page.

A practice is recorded under the file's ID read when the practice starts; a file without an ID (§5.5, decision 45) is practiced without updating statistics.

### 9.5 Key input

- Printable characters are echoed. Backspace removes the last character (a letter with a combining accent is one character). Enter ends the line and moves to a new line.
- Keys not listed for a prompt (for example Tab, Delete, ↑, ↓) are ignored. Esc echoes nothing; the caller prints what follows on a new line.
- At a `(y/n)` question the accepted key is echoed, followed by a new line.
- A prompt or a `(y/n)` question is followed by one space, and the input appears after it (as in the example of §10.2).
- Clearing the screen writes `ESC[2J` and `ESC[H` while the theme colors are active. Each time the menu is shown (at startup, after a practice, after the statistics screen, on a page switch, after Esc → `n`, and on F5 / Ctrl+R), the screen and the scrollback are cleared right before it: `ESC[2J`, `ESC[3J`, `ESC[H`. Clearing a line writes `\r` and `ESC[2K`. Text in another color or style (Success, Error, Notes, Muted, italic) switches back to the Text color and normal style right after it.

## 10. Practice

### 10.1 Input

- The exercises returned by the reader.
- `R` — the word repetitions chosen in the menu.
- Shuffle — the answer to the shuffle question in the menu (§9.4).

### 10.2 Loop

The screen is cleared. When DisplayVocabularyOnStart is `true`, the vocabulary is printed first:

- the separator line of §9.2 with the title `VOCABULARY` (§16 Vocabulary);
- one line per exercise, in file order: the `Original`, padded with spaces to the length of the longest `Original` plus two, then the `Translation`; a pronunciation exercise (§5.10) shows its `Original` only. Lengths are counted as in §9.2; nothing is cut; lines have no trailing spaces;
- an empty line.

When the file has notes (§5.7), the file notes are printed right after the screen is cleared, before the vocabulary, followed by one empty line.

The timer starts when the first exercise appears.

1. Shuffle `y`: pick a random exercise from the remaining collection with uniform probability. When the collection has more than one exercise, repeat the pick until it differs from the last shown exercise. Shuffle `n`: take the first exercise of the file at the start; after a wrong or empty answer, the same exercise; after a correct answer, the next remaining exercise after it in file order, continuing from the first remaining exercise after the last one.
2. Print the exercise's `Original`. When AutoTips is `true` and the exercise has a tip, print the tip (§10.6) on the next lines.
3. On a new line print `Enter the translation:` in the Muted color and read input; the input is in the Text color. At this prompt `tt` shows the tip (§10.6).
4. On Enter, when the exercise has a tip that is not on screen, the tip is shown above the prompt first (§10.6). Then:

| Input | Output | Effect |
|---|---|---|
| Matches the translation (§5.6) | `Great!` (Success color) | SuccessAmount + 1. When SuccessAmount = R, remove the exercise from the collection. |
| Non-empty, different | `Wrong. The correct answer is: {translation}` (`Wrong.` in the Error color, the rest in the Text color) | — |
| Empty | `The correct answer is: {translation}` | — |

5. When AutoPlay is `true` (§6.1) and the result is not `Great!`, wait after the empty line for Enter or Space; nothing is printed, and other keys are ignored. Esc prints `End this session? (y/n)`: `y` as in §10.3; `n` continues with step 6.
6. When the collection is empty, finish (§10.4). Otherwise go to step 1.

The user's input appears on the prompt line; the result goes on the next line, followed by an empty line that separates it from the next exercise:

```
Hello
Enter the translation: bonjour
Great!

Dog
Enter the translation: shien
Wrong. The correct answer is: chien

Cat
Enter the translation:
The correct answer is: chat

```

Every shown exercise counts as practiced, including exercises answered with empty input. Input that is empty after the trimming of §5.6 counts as empty.

File notes are printed in the Notes color (§7.1). Each notes line is wrapped at `W` columns: a line longer than `W` is broken after the last space that fits, and that space is dropped; a word longer than `W` is broken at `W`. Lengths are counted as in §9.2. Leading spaces of a line are kept; an empty notes line is printed as an empty line.

### 10.3 Exit with Esc

- Esc at any moment of input discards the typed text and prints `End this session? (y/n)`.
- `n` — print the same exercise again (with its tip only when AutoTips is `true`) and continue (in the pause of §10.2 step 5, continue with the next exercise instead). SuccessAmount values and the collection stay unchanged.
- `y` — stop the timer and update statistics: add the practice time; add 1 file completion when every exercise of the file was shown at least once. Clear the screen and show the menu.
- The question is printed on a new line after the discarded input.
- Keys other than `y` and `n` (case-insensitive) are ignored.

### 10.4 Finish

1. Stop the timer.
2. Print `CONGRATULATIONS!!!` in the Success color.
3. Print `Practice time: {time}` (format in §11.3).
4. Update statistics: add the practice time, add 1 file completion.
5. Print `Press any key to return to the menu.` On any key, clear the screen and show the menu.

### 10.5 Idle time

When 60 seconds pass without a key press, the timer pauses and those 60 seconds are subtracted. The timer resumes on the next key press. Any idle period of 60 seconds or longer adds nothing to the practice time; a shorter one counts in full.

The practice time is the sum of the gaps between consecutive moments — the first exercise appearing, each key press, and the stop — counting only gaps shorter than 60 seconds. It is truncated to whole seconds when the timer stops.

### 10.6 Tips

- A tip is printed line by line: each line is indented by two spaces and printed in the Muted color and italic (`ESC[3m`, ended by `ESC[23m`). Lines are wrapped as notes (§10.2) at `W − 2` columns; every wrapped line gets the indent; an empty line stays empty, without the indent. There is no empty line before or after a tip.
- AutoTips `true`: the tip is printed after the `Original` each time the exercise is printed (§10.2 step 2, and again after Esc → `n`). `tt` is ordinary input.
- AutoTips `false`: at `Enter the translation:`, when the input is empty, typing lower-case `t` and then `t` as two consecutive key presses (any other key in between breaks the pair) erases both characters, clears the prompt line, prints the tip there, and prints `Enter the translation:` again below it. The input stays empty, and AutoPlay does not speak again. Once the tip is shown, `tt` is ordinary input until the exercise is printed again; after Esc → `n` the tip is hidden again.
- For an exercise without a tip, `tt` is ordinary input.
- After any answer (correct, wrong, or empty), when the exercise has a tip that is not on screen, the tip is shown where `tt` shows it: the cursor moves up to the start of the prompt line (`ESC[{n}A` and `\r`, where `{n}` is the number of rows the prompt line with the input takes in a window `Width` columns wide: `(length − 1) / Width + 1`, at least 1; 1 when the width is not known (0); length counted as in §9.2), the screen below is cleared (`ESC[J`), the tip is printed, then `Enter the translation:` and the input again, as typed, and a new line. The result line follows. The screen is then the same as after `tt` and the same answer. AutoPlay does not speak for the tip.

### 10.7 Pronunciation

An exercise of the type `Pronunciation` (§5.10) is practiced by listening. It follows §10.1–§10.6 with these changes:

- After the `Original` its tip is printed (§10.6), whatever AutoTips is; then, on a new line, `Sounds good. Press Enter or Space for next word.` in the Muted color instead of `Enter the translation:`.
- Its sound (§12.2) plays right after that line each time the exercise is printed, whatever AutoPlay and PlayAtStart are, and does not play after the answer.
- Nothing is typed. Enter or Space counts as a correct answer: SuccessAmount + 1, no `Great!`; the line ends and is followed by an empty line. `pp` plays the sound again, as in §12.2, without printing anything. Esc works as in §10.3. Other keys are ignored and echo nothing.
- Without a sound the exercise is practiced the same way.

```
un chat (a cat)
  un = nasal, t = silent
Sounds good. Press Enter or Space for next word.

```

## 11. Statistics

### 11.1 Storage

`.vocabdrill/statistics.json` in the app folder — a JSON array. The `.vocabdrill/` folder holds only application data; the user does not edit it.

```json
[
  { "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }
]
```

| Field | Meaning |
|---|---|
| FileId | File ID (§5.5) |
| FileCompletions | Number of file completions (§1) |
| TotalPracticeSeconds | Sum of practice times, in whole seconds |
| Days | Object: for each local date with a saved practice, `yyyy-MM-dd`, the sum of practice times saved on that date, in whole seconds |

```json
{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840, "Days": { "2026-12-02": 1200, "2026-12-04": 600 } }
```

- The file is valid when it is a JSON array of objects, each with a `FileId` in the format of §5.5 and `FileCompletions` and `TotalPracticeSeconds` as non-negative integers (at most 2147483647 and 9223372036854775807), and no `FileId` appears twice. `Days` is optional: a JSON object whose names are valid calendar dates in the exact form `yyyy-MM-dd`, no name twice, and whose values are non-negative integers (at most 9223372036854775807). A record without `Days` has no dates. Unknown fields, including `LastPracticeDate`, `DayPracticeSeconds`, and `WeekPracticeSeconds` written by vocabdrill 1.10.0 and earlier, are ignored and are not kept when the file is written. A UTF-8 BOM is accepted; the file is written without one.
- Read every time the menu is shown. Written when a practice ends (finish or Esc → y): the file is read again, the practiced file's record is updated or appended, and the other records are written unchanged.
- Saving a practice adds the practice time to the local date of the save in `Days`, which is created when missing. `Days` is written after TotalPracticeSeconds, its dates in ascending order. A practice that crosses midnight counts for the day it is saved.
- Writes are atomic: write to a temporary file `.statistics.json.vocabdrill-tmp` in the same folder, then rename it over `statistics.json`. A leftover temporary file is overwritten.
- Records of deleted files are kept.
- Missing file or folder: statistics are empty. The folder and the file are created on the first save.

### 11.2 Failures

- Invalid JSON or schema: rename the file to `statistics.corrupted-{yyyy-MM-dd-HHmmss}.json` (local time) in the same folder, and start with empty statistics.
- The file cannot be read, or an invalid file cannot be renamed: statistics are empty for this menu.
- Save failure: the practice is not saved, and the application keeps running. A save fails without changing the file when the file cannot be read or is invalid.
- No message is shown for any of these: the user does not edit `.vocabdrill/`.

### 11.3 Time formats

| Where | Format | Examples |
|---|---|---|
| Practice time | `{m} minute(s), {s} second(s)` — minutes are unbounded, hours are never shown | `0 minutes, 5 seconds`; `1 minute, 1 second`; `95 minutes, 30 seconds` |
| Today, week, and total practice time | `{h} hour(s), {m} minute(s)`; the hours part is omitted when 0 | `0 minutes`; `45 minutes`; `1 hour, 1 minute`; `25 hours, 20 minutes` |

Total practice time = sum of TotalPracticeSeconds of all records, including records of deleted and archived files. Seconds are truncated.

Today practice time = sum of the seconds of today's local date in `Days` of all records. Week practice time = sum of the seconds of the dates of the current week (Monday to Sunday, local time) in `Days` of all records. Both include deleted and archived files and drop to 0 when the day or the week ends: after 23:59:59 every day, and after Sunday 23:59:59 for the week. Records without `Days` count 0.

### 11.4 Statistics screen

Opened from the menu (§9.4): the screen is cleared, statistics are read (§11.1, §11.2), and the screen shows:

```
================================== STATISTICS ==================================
Date        Day        Practice time
________________________________________________________________________________
2026-12-11  Friday     1 hour, 5 minutes
2026-12-10  Thursday   45 minutes
2026-12-07  Monday     20 minutes
Earlier                23 hours, 10 minutes

Total practice time: 25 hours, 20 minutes
Press Esc or Enter to return to the menu.
```

- The day practice time of a date is the sum of that date's seconds in `Days` of all records, including records of deleted and archived files.
- One row per date with a day practice time above 0, newest first.
- After the dates, when the total practice time (§11.3) is greater than the sum of the day practice times of all dates, a row `Earlier` with the difference: the time saved before vocabdrill kept `Days` (1.10.0). Its Date column holds `Earlier` and its Day column is empty. It is the last row and counts as a row for pages.
- Columns, left-aligned, separated by two spaces: Date (width 10, `yyyy-MM-dd`), Day (width 9, the English name of the weekday), Practice time (the today, week, and total format of §11.3). Lines have no trailing spaces.
- The first line is the separator line of §9.2 with the title `STATISTICS`; the underline is as in §9.2.
- No rows: the list area shows `No practice yet.`
- A page holds up to 30 rows. When there are more than 30 rows, the page line of §9.3 follows the list, with the same texts; ← / → switch pages: the screen is cleared and shown again with the other page. ← on the first page and → on the last page are ignored. The screen opens at its first page.
- Total practice time is the total of the menu (§11.3); the practice times of the rows add up to it.
- Screen order: the separator line; the header; the underline; the list; the page line, when shown; a blank line; the total practice time line; `Press Esc or Enter to return to the menu.`
- Esc or Enter clears the screen and shows the menu at its first page, as at startup. Other keys are ignored and echo nothing.

## 12. Voice

### 12.1 Resolution at startup

1. Voices come from the system, as a list of names with their locales.
   - macOS: `/usr/bin/say -v '?'` (name and locale per line). In each line, the text before the first `#` holds the name and the locale; the locale is its last word, and the name is the rest (names may contain spaces). When `say` cannot be run or fails, the list is empty.
   - Windows: the installed voices of System.Speech, in the order it lists them: the voice name, and its culture name with `-` replaced by `_` as the locale (`fr-FR` → `fr_FR`). When the voices cannot be listed, the list is empty.
2. Voice is set and present in the list (compared case-insensitively) → use the listed name.
3. Voice is empty → use the first listed voice with the locale TargetLanguage.
4. Otherwise voice is disabled, and the menu shows `Voice is unavailable: no voice found for {voice}.` above the header. `{voice}` is the Voice field, or TargetLanguage when Voice is empty.

### 12.2 Playback

At `Enter the translation:`, when the input is empty, typing lower-case `p` and then `p` as two consecutive key presses (any other key in between breaks the pair) erases both characters and plays the sound of the current exercise.

The sound of an exercise is its recording (§5.9) when it has one and the file exists when the exercise is printed (§10.2 step 2, and again after Esc → `n`); otherwise its spoken text, spoken with the voice; otherwise, while voice is disabled, there is no sound. A recording plays whether voice is available or not.

- macOS: a recording plays with `/usr/bin/afplay` and the argument `{path}`; the spoken text with `/usr/bin/say` and the arguments `-v`, `{voice}`, `{text}`. Both run directly, without a shell.
- Windows: a recording plays with the system function `PlaySound` (winmm) asynchronously, from the file, without the default sound when it cannot be played; a new recording stops the one playing. A new System.Speech synthesizer speaks `{text}` with `{voice}` on the default audio device.

Sound runs in the background; input stays available. Each sound starts anew (a new `afplay` or `say` on macOS, `PlaySound` or a new synthesizer on Windows) and stops the previous one when it is still playing, so sounds do not overlap; a failure to start or to stop a sound is ignored. When the exercise has no sound, `pp` is ordinary input.

The spoken text is the exercise's translation, or its original when the spoken side of the file is `original` (§5.8), with every part in parentheses removed: from each `(` to the next `)`, both included. Whitespace is then trimmed and collapsed as in §5.2. When nothing remains, nothing is spoken. The screen is unchanged: parentheses are removed only from what is spoken. A recording plays as it is.

When AutoPlay is `true` and PlayAtStart is `true`, the sound is also played the same way each time an exercise is printed (§10.2 step 3, and again after Esc → `n`), right after `Enter the translation:` appears. When AutoPlay is `true` and PlayAtStart is `false`, the sound is played instead once after each answer, whatever the result, right after the result line and its empty line (§10.2 step 4); nothing is played when the exercise is printed. When the exercise has no sound, nothing is played. `pp` works as above. After a wrong or empty answer the next exercise waits for Enter or Space (§10.2 step 5), so its sound does not start while the correct answer is being read.

## 13. Signals and hard exit

- SIGINT (Ctrl+C), SIGTERM, SIGHUP (closing the terminal window, Cmd+Q; on Windows, closing the window or the tab): during a practice, save statistics as for Esc → y first (a practice is saved at most once); then reset terminal colors and clear the screen, ignoring output errors; then exit.
- A killed process (SIGKILL) loses the current practice. Atomic writes keep `statistics.json` intact.

## 14. Performance

The menu renders in under 1 second with 3,000 content files of up to 150 lines each.

## 15. Modules

| Module | Responsibility |
|---|---|
| Program | Entry point and orchestration. Holds no logic of its own. The entry point (`Program.cs`) creates the real console, the speech engine and the audio player of the platform (§12), clock, and random and handles signals; the orchestration of §4, §9, and §10 lives in an `App` class that receives them injected, so it can be tested. |
| ConfigurationModule | Reads, validates, and restores `config.json`. |
| ThemeModule | Reads, validates, and restores themes; renders colors. |
| Defaults | Hard-coded default config and built-in themes. |
| InputReader | Key-by-key line input: text, Backspace, Enter, Esc, arrows, F5 / Ctrl+R, `pp`, `tt`. |
| MenuBuilder | Scans `content/`, builds categories, pages and rows, resolves file selection. |
| FileIdentity | Reads, assigns, and deduplicates File IDs. |
| FileReader | Reads and parses a content file into exercises, notes, recordings, the spoken side, and the exercise type, or an error. |
| PracticeModule | Practice loop, selection algorithm, timer with idle handling, notes and tips output. |
| VoiceModule | Voice resolution and the sound of an exercise: a recording through the audio player of the platform (`afplay` on macOS, `PlaySound` on Windows), or speech through its speech engine (`say` on macOS, System.Speech on Windows). |
| StatisticsModule | Reads and writes `statistics.json`, recovers from corruption, sums practice time per day. |
| StatisticsScreen | Builds the lines and pages of the statistics screen. |
| Models | `Exercise`, `StatisticsRecord`, `Config`, `Theme`. |

## 16. Messages

| Key | Text |
|---|---|
| Welcome | `WELCOME TO VOCABDRILL!` |
| MenuPrompt | `Enter a file name or number:` |
| FileNotFound | `File not found.` |
| DuplicateNames | `Several files are named "{name}": {numbers}. Enter the file number.` |
| NoFiles | `No files found. Add .txt files to the content folder.` |
| PageFirst | `{from}–{to} of {total}. Press → for the next page.` |
| PageMiddle | `{from}–{to} of {total}. Press ← for the previous page, → for the next page.` |
| PageLast | `{from}–{to} of {total}. Press ← for the previous page.` |
| TodayTime | `Today practice time: {time}` |
| WeekTime | `Week practice time: {time}` |
| TotalTime | `Total practice time: {time}` |
| StatisticsTitle | `STATISTICS` |
| NoPractice | `No practice yet.` |
| Earlier | `Earlier` |
| StatisticsReturn | `Press Esc or Enter to return to the menu.` |
| RepetitionsPrompt | `Enter repetitions per word ({default}):` |
| ShufflePrompt | `Shuffle the words? (Y/n)` |
| InvalidRepetitions | `Invalid input. Enter a number from 1 to 99.` |
| FileEmpty | `The file is empty.` |
| FileInvalidStructure | `Invalid file structure on line {line}. Each line must be: original<Tab>translation.` |
| FileInvalidEncoding | `The file must be UTF-8 encoded.` |
| FileAccessDenied | `Cannot read the file: permission denied.` |
| FileReadFailed | `Could not read the file: general error.` |
| NotesNotClosed | `Notes are not closed: "----" on line {line} has no closing "----".` |
| Vocabulary | `VOCABULARY` |
| TranslationPrompt | `Enter the translation:` |
| PronunciationPrompt | `Sounds good. Press Enter or Space for next word.` |
| Correct | `Great!` |
| Wrong | `Wrong. The correct answer is: {translation}` |
| Skipped | `The correct answer is: {translation}` |
| ExitSession | `End this session? (y/n)` |
| QuitApp | `Quit vocabdrill? (y/n)` |
| Congratulations | `CONGRATULATIONS!!!` |
| PracticeTime | `Practice time: {time}` |
| ReturnToMenu | `Press any key to return to the menu.` |
| ConfigInvalid | `The config file is invalid. Would you like to restore the default? (y/n)` |
| ConfigExit | `Fix configuration/config.json or restore the default to start vocabdrill. Press Enter to exit.` |
| ThemeInvalid | `Theme file {name}.json is invalid. Using Dark.` |
| VoiceUnavailable | `Voice is unavailable: no voice found for {voice}.` |
| NarrowWindow | `Please widen the window to at least 80 columns.` |

## 17. Examples

`→` separates the given input from the expected result. `⇥` is a tab.

### 17.1 FileReader

| File content | Result |
|---|---|
| `hello⇥bonjour` | 1 exercise: `hello` / `bonjour` |
| `  I have  a dog ⇥⇥ J'ai un  chien  ` | 1 exercise: `I have a dog` / `J'ai un chien` |
| `cat⇥chat`, blank, blank, `dog⇥chien` | 2 exercises |
| `# animals`, `cat⇥chat` | 1 exercise |
| `C# language⇥langage C#` | 1 exercise: `C# language` / `langage C#` |
| (0 bytes) | Empty |
| `# only a comment` | Empty |
| `cat⇥chat`, `dog chien` | Invalid structure, line 2 |
| `a⇥b⇥c` | Invalid structure, line 1 |
| `cat⇥` | Invalid structure, line 1 |
| BOM + `cat⇥chat` | 1 exercise: `cat` / `chat` |
| `cat⇥chat\r\ndog⇥chien\r\n` | 2 exercises |
| `# vocabdrill-id: 7f3a9c2e`, `cat⇥chat` | 1 exercise, File ID `7f3a9c2e` |
| `----`, `Some theory`, `----`, `a cat⇥un chat` | 1 exercise; file notes `Some theory` |
| `a cat⇥un chat`, `a window⇥une fenêtre`, `----`, `Window in a house`, `----` | 2 exercises; `a window` has the note `Window in a house` |
| `a cat⇥un chat`, `----`, `# not a comment`, (blank), `two⇥words`, `----` | 1 exercise with the note `# not a comment`, (blank), `two⇥words` |
| `a cat⇥un chat`, `----`, `A`, `----`, `----`, `B`, `----` | 1 exercise with the note `A`, (blank), `B` |
| `----`, `----`, `a cat⇥un chat` | 1 exercise; no file notes |
| `  ---- `, `Theory`, `----`, `a cat⇥un chat` | 1 exercise; file notes `Theory` |
| `---`, `a cat⇥un chat` | Invalid structure, line 1 |
| `----`, `Only theory`, `----` | Empty |
| `a cat⇥un chat`, `----`, `Window in a house` | Notes not closed, line 2 |
| `a b`, `----`, `Theory` | Invalid structure, line 1 |
| `cat⇥chat`, `# x`, `----`, `note`, `----`, `dog⇥chien` (in the menu) | Words: 2 |
| `cat⇥chat` | 1 exercise; spoken side `translation` |
| `# vocabdrill-id: 7f3a9c2e`, `# vocabdrill-speak: original`, `cat⇥chat` | 1 exercise; spoken side `original` |
| `  # vocabdrill-speak: original  `, `cat⇥chat` | spoken side `original` |
| `# vocabdrill-speak: original`, `# vocabdrill-speak: translation`, `cat⇥chat` | spoken side `translation` |
| `# vocabdrill-speak: Original`, `cat⇥chat` | spoken side `translation` |
| `# vocabdrill-speak: both`, `cat⇥chat` | spoken side `translation` |
| `cat⇥chat`, `# vocabdrill-speak: original` | spoken side `translation` |
| `----`, `# vocabdrill-speak: original`, `----`, `cat⇥chat` | spoken side `translation`; file notes `# vocabdrill-speak: original` |
| `# vocabdrill-audio: cat.wav`, `cat⇥chat` (file `content/French/cat/cat.txt`) | 1 exercise; recording `content/French/cat/cat.wav` |
| `# vocabdrill-audio: a.wav`, (blank), `# x`, `cat⇥chat`, `dog⇥chien` | `cat` has the recording `a.wav`; `dog` has none |
| `# vocabdrill-audio: a.wav`, `# vocabdrill-audio: b.wav`, `cat⇥chat` | recording `b.wav` |
| `  # vocabdrill-audio:   my cat.WAV  `, `cat⇥chat` | recording `my cat.WAV` |
| `cat⇥chat`, `----`, `Note`, `----`, `# vocabdrill-audio: dog.wav`, `----`, `Note`, `----`, `dog⇥chien` | `cat` has no recording; `dog` has the recording `dog.wav` |
| `# vocabdrill-audio: cat.wav`, `----`, `Theory`, `----`, `cat⇥chat` | recording `cat.wav`; file notes `Theory` |
| `# vocabdrill-audio: cat.mp3`, `cat⇥chat` | no recording |
| `# vocabdrill-audio: sounds/cat.wav`, `cat⇥chat` | no recording |
| `# vocabdrill-audio: ..\cat.wav`, `cat⇥chat` | no recording |
| `# vocabdrill-audio:`, `cat⇥chat` | no recording |
| `# Vocabdrill-Audio: cat.wav`, `cat⇥chat` | no recording |
| `cat⇥chat`, `# vocabdrill-audio: cat.wav` | `cat` has no recording |
| `----`, `# vocabdrill-audio: cat.wav`, `----`, `cat⇥chat` | no recording; file notes `# vocabdrill-audio: cat.wav` |
| `# vocabdrill-audio: cat.wav`, `cat⇥chat` (in the menu) | Words: 1 |

### 17.2 Answer comparison

| Translation | Answer | Result |
|---|---|---|
| `bonjour` | `Bonjour` | match |
| `J'ai un chien` | `  j'ai  un chien ` | match |
| `café` | `cafe` | wrong |
| `garçon` | `garcon` | wrong |
| `café` (NFD: `e` + U+0301) | `café` (NFC: U+00E9) | match |
| `bonjour` | (empty) | skipped |

### 17.3 Menu selection (files: 1 `12`, 2 `food`, 3 `irregular` in FRENCH, 4 `irregular` in SPANISH)

| Input | Result |
|---|---|
| `2` | file 2 `food` |
| `12` | file 1 `12` (only 4 files, so `12` is matched as a name) |
| `1` | file 1 `12` |
| `FOOD` | file 2 |
| `irregular` | `Several files are named "irregular": 3, 4. Enter the file number.` |
| `drinks` | `File not found.` |
| `0`, `02`, `+2` | `File not found.` |
| `-s`, `-S`, ` -statistics `, `-Statistics` | statistics screen |
| `-stat`, `s`, `--s`, `statistics` | `File not found.` |

### 17.4 Repetitions prompt (WordRepetitionsAmount = 5) and shuffle question

| Input | Result |
|---|---|
| (empty) | 5 |
| `3` | 3 |
| `99` | 99 |
| `0`, `-3`, `abc`, `100`, `2.5`, `+3`, `03` | `Invalid input. Enter a number from 1 to 99.` |

Shuffle question:

| Input | Result |
|---|---|
| Enter | Shuffle `y`; nothing echoed |
| `y`, `Y` | Shuffle `y`; the key echoed |
| `n`, `N` | Shuffle `n`; the key echoed |
| `x`, then `n` | `x` ignored; Shuffle `n` |
| Esc | `Enter a file name or number:` |

### 17.5 Practice

- Collection `[A, B]`, R = 2, last shown A, random returns A, A, B → B is shown.
- Collection `[A]`, last shown A → A is shown.
- A has SuccessAmount 1, R = 2, correct answer → `Great!`, A removed.
- A has SuccessAmount 1, R = 2, wrong answer → `Wrong. The correct answer is: …`, SuccessAmount stays 1.
- File of 3 exercises, A and B shown, Esc → y → time added, file completions unchanged.
- File of 3 exercises, A, B, C shown (C with empty input), Esc → y → time added, file completions + 1.
- Esc → n with `bonj` typed → the same exercise is printed again, input is empty.
- Shuffle `n`, file `cat`, `dog`, `sun` (A, B, C), R = 2, every answer correct → A, B, C, A, B, C, finish.
- Shuffle `n`, file A, B, R = 1: A wrong, A correct, B empty, B correct → A, A, B, B, finish.
- Shuffle `n`, file A, B, C, R = 1: A correct, B correct, C wrong, C correct → finish; C is not followed by A, which was removed.
- Shuffle `n` → the random is not used.
- AutoPlay `true`, PlayAtStart `false`, `cat` / `chat`: `chat` is spoken after `Great!`, after `Wrong. The correct answer is: chat`, and after `The correct answer is: chat`; not when `cat` appears, and not after Esc → `n`.
- AutoPlay `false`, PlayAtStart `false` → nothing is spoken except on `pp`.
- Spoken side `original`, `Vous avez (you have)` / `z`: `pp` speaks `Vous avez`; the screen shows `Vous avez (you have)`.
- Spoken side `translation`, `the lead (metal)` / `le plomb (Pb)`: `pp` speaks `le plomb`.
- Spoken text of `a (b) c (d) e` → `a c e`; of `(only a hint)` → nothing is spoken; of `a (b` → `a (b`.

### 17.6 Timer

| Key presses (seconds from start) | Finish | Practice time |
|---|---|---|
| 0 … 10 continuously | 10 | 10 s |
| 0 … 10, next at 69 | 80 | 80 s (idle 59 s counts) |
| 0 … 10, next at 400 | 410 | 20 s (idle 390 s excluded) |

### 17.7 Time formatting

| Seconds | Practice time | Total practice time |
|---|---|---|
| 5 | `0 minutes, 5 seconds` | `0 minutes` |
| 61 | `1 minute, 1 second` | `1 minute` |
| 845 | `14 minutes, 5 seconds` | `14 minutes` |
| 5730 | `95 minutes, 30 seconds` | `1 hour, 35 minutes` |
| 91200 | `1520 minutes, 0 seconds` | `25 hours, 20 minutes` |

Today and week practice time (today is Friday 2026-12-04, local time; the week is 2026-11-30 to 2026-12-06):

| Days | Today adds | Week adds |
|---|---|---|
| `{ "2026-11-29": 900, "2026-11-30": 300, "2026-12-04": 600 }` | 600 | 900 |
| `{ "2026-12-06": 60 }` | 0 | 60 |
| `{ "2026-11-29": 900 }` | 0 | 0 |
| absent | 0 | 0 |

Saving 120 s on 2026-12-04:

| Days before | Days after |
|---|---|
| `{ "2026-12-02": 50 }` | `{ "2026-12-02": 50, "2026-12-04": 120 }` |
| `{ "2026-12-04": 30 }` | `{ "2026-12-04": 150 }` |
| absent, or a new record | `{ "2026-12-04": 120 }` |
| absent, with `"LastPracticeDate": "2026-12-02", "DayPracticeSeconds": 50, "WeekPracticeSeconds": 50` | `{ "2026-12-04": 120 }`; the three fields are not written |

### 17.8 Category separator (W = 80)

`French` → 36 `=`, ` FRENCH `, 36 `=` (80 characters total).
`Verbs 1` → 35 `=`, ` VERBS 1 `, 36 `=`.

### 17.9 Menu order

```
content/zoo.txt
content/animals.txt
content/French/verbs.txt
content/French/a/basics.txt
content/French/b/food.txt
content/French/Advanced/subjunctive.txt
content/Archive/old.txt
content/Empty/
```
→ `1 animals`, `2 zoo`, `FRENCH`: `3 verbs`, `4 basics`, `5 subjunctive`, `6 food`. `Archive` and `Empty` are hidden.

### 17.10 File ID

- Files `a.txt` (no ID) → `# vocabdrill-id: <new>` inserted as line 1.
- `cat⇥chat`, `----`, `# vocabdrill-id: 7f3a9c2e`, `----` → no ID; `# vocabdrill-id: <new>` inserted as line 1; the note `# vocabdrill-id: 7f3a9c2e` is unchanged.
- `# animals`, `# vocabdrill-id: 7f3a9c2e`, `cat⇥chat` → no ID (the ID line is not line 1); a new ID line is inserted as line 1.
- `verbs.txt` (created Jan 1) and its copy `a-verbs.txt` (created Feb 1) both contain `# vocabdrill-id: 7f3a9c2e` → `verbs.txt` keeps it; `a-verbs.txt` gets a new ID.
- `French/verbs.txt` with ID `7f3a9c2e` moved to `Spanish/verbos.txt` → the menu shows the same Completions.

### 17.11 Config validation

| config.json | Result |
|---|---|
| Default content | valid |
| `WordRepetitionsAmount: 0` or `100` | invalid |
| `Theme: "Nord"` with `themes/Nord.json` deleted | valid; Nord.json recreated |
| `Theme: "Dark"`, `themes/` folder absent | valid; all ten built-in theme files created |
| `Theme: "Custom"`, `themes/Custom.json` absent | invalid |
| `TargetLanguage: "french"` | invalid |
| Missing `Voice` field | invalid |
| Missing `AutoPlay` field | valid; AutoPlay is `false` |
| `AutoPlay: "true"`, `1`, or `null` | invalid |
| Missing `PlayAtStart` field | valid; PlayAtStart is `true` |
| `PlayAtStart: "false"`, `0`, or `null` | invalid |
| Missing `DisplayVocabularyOnStart` field | valid; DisplayVocabularyOnStart is `true` |
| `DisplayVocabularyOnStart: "false"`, `0`, or `null` | invalid |
| The five required fields only (a 1.0.0 file) | valid; rewritten with `"AutoPlay": false`, `"PlayAtStart": true`, `"DisplayVocabularyOnStart": true`, and `"AutoTips": false` added at the end |
| Missing `AutoTips` field | valid; AutoTips is `false` |
| `AutoTips: "true"`, `1`, or `null` | invalid |
| All fields present | valid; the file is not written |
| Extra field `"Foo": 1` | valid |
| File absent or not JSON | invalid |

### 17.12 Vocabulary (W = 80)

`a sofa` → `un canapé`, `a chair` → `une chaise`:

```
================================== VOCABULARY ==================================
a sofa   un canapé
a chair  une chaise

```

### 17.13 Notes and tips on screen (DisplayVocabularyOnStart = `true`)

File: `----`, `Some theory about the practice`, `----`, `a cat⇥un chat`, `a window⇥une fenêtre`, `----`, `Window in a house`, `----`. Here `[…]` is the Notes color, `{…}` the Muted color, and `{/…/}` Muted italic; `Wrong.` is in the Error color and `Great!` in the Success color.

AutoTips `false`, the user types `tt` at `a window`:

```
[Some theory about the practice]

================================== VOCABULARY ==================================
a cat     un chat
a window  une fenêtre

a cat
{Enter the translation:} un chat
Great!

a window
{/  Window in a house/}
{Enter the translation:} une fenetre
Wrong. The correct answer is: une fenêtre

```

Before `tt`, the line under `a window` was `{Enter the translation:}`; `tt` replaced it with the tip and printed the prompt again. With AutoTips `true` the screen is the same, without typing `tt`. Without `tt`, after the answer `une fenetre` and Enter, the tip is inserted above the prompt line, and the screen is the same as well.

A notes line of 100 characters with a space at column 75 and none in columns 76–80 → a line of 74 characters, then a line of 25.

Muted for the Dark theme (Text `#FFFFFF`, Background `#1E1E1E`): `#9A9A9A`.

### 17.14 Statistics screen (W = 80)

Records `{ "2026-12-02": 30, "2026-12-04": 600 }` and `{ "2026-11-29": 0, "2026-12-04": 1200 }`, TotalPracticeSeconds 900 and 7200:

```
================================== STATISTICS ==================================
Date        Day        Practice time
________________________________________________________________________________
2026-12-04  Friday     30 minutes
2026-12-02  Wednesday  0 minutes
Earlier                1 hour, 44 minutes

Total practice time: 2 hours, 15 minutes
Press Esc or Enter to return to the menu.
```

`2026-11-29` has 0 seconds and is not shown. `Earlier` holds 8100 − 1830 = 6270 seconds. With TotalPracticeSeconds equal to the sum of the dates, there is no `Earlier` row. 35 dates with practice and no `Earlier` row → the first page shows the 30 newest and `1–30 of 35. Press → for the next page.`; → shows the 5 oldest and `31–35 of 35. Press ← for the previous page.` 30 dates and an `Earlier` row → 31 rows: the second page shows only `Earlier`. Only an `Earlier` row (no `Days` in any record, TotalPracticeSeconds above 0) → the list shows `Earlier` alone, not `No practice yet.`

### 17.15 Sound of an exercise

| Recording | Recording file exists | Voice | Sound on `pp` and AutoPlay |
|---|---|---|---|
| `cat.wav` | yes | available | the recording |
| `cat.wav` | yes | disabled | the recording |
| `cat.wav` | no | available | the spoken text |
| `cat.wav` | no | disabled | none; `pp` is ordinary input |
| none | — | available | the spoken text |
| none | — | disabled | none; `pp` is ordinary input |
