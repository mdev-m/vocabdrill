# Reference

- [Folder layout](#folder-layout)
- [Word list files](#word-list-files)
- [Menu](#menu)
- [Answer checking](#answer-checking)
- [Keys](#keys)
- [Configuration](#configuration)
- [Themes](#themes)
- [Voices](#voices)
- [Progress](#progress)
- [Messages](#messages)

## Folder layout

vocabdrill keeps everything in the folder that contains the `vocabdrill` executable (`vocabdrill.exe` on Windows), the app folder. It is laid out as follows, where `CATEGORY` is any folder name you choose:

```
vocabdrill              the executable (vocabdrill.exe on Windows)
content/                your word lists
  *.txt                 lists without a category
  CATEGORY/             a category: its lists and subfolders
  Archive/              lists hidden from the menu
configuration/
  config.json           settings
  themes/*.json         built-in and custom themes
.vocabdrill/            hidden on macOS; data you don't edit
  statistics.json       progress
```

When `content/` is missing, vocabdrill creates it. At every start, each missing or invalid built-in theme file is recreated, so all ten built-in themes are in `configuration/themes/`.

## Word list files

| Property | Rule |
|---|---|
| Location | Any `.txt` file in `content/` or its subfolders (the extension is case-insensitive), except in `content/Archive/` |
| Name in the menu | The file name without `.txt`; names longer than 53 characters are cut to 52 characters plus `…` |
| Encoding | UTF-8, with or without a BOM |
| Line endings | LF or CRLF |
| Exercise line | `original<Tab>translation` |
| Comment line | First non-blank character is `#`; skipped, except the [File ID](#file-id) and the [spoken side](#spoken-side) |
| Blank line | Empty or only spaces; skipped |
| Notes | Lines between two `----` lines; shown during a practice, see [Notes and tips](#notes-and-tips) |

An exercise line is split at Tabs. Each part is trimmed, empty parts are dropped, and exactly two parts must remain. Runs of spaces inside a part count as one space. A `#` inside an exercise line is part of the text.

| Line | Result |
|---|---|
| `hello⇥bonjour` | `hello` / `bonjour` |
| `  I have  a dog ⇥⇥ J'ai un  chien  ` | `I have a dog` / `J'ai un chien` |
| `C# language⇥langage C#` | `C# language` / `langage C#` |
| `dog chien` | invalid: no Tab |
| `a⇥b⇥c` | invalid: three parts |
| `cat⇥` | invalid: one part |

`⇥` is a Tab. A file with an invalid line cannot be practiced until the line is fixed.

### Notes and tips

A notes block is the text between two lines that are `----` (spaces around it are allowed). Above the first word it holds notes for the whole list, such as theory; below a word it is that word's tip, a hint you can ask for.

```
----
Some theory about the practice
----
a cat	un chat
a window	une fenêtre
----
Window in a house
----
```

- A block above the first exercise is shown once when the practice starts, before the vocabulary, followed by an empty line, in the theme's `Notes` color.
- A block below an exercise is that word's tip. With `"AutoTips": false` (the default) it is hidden until you type `tt` at an empty `Enter the translation:`; with `"AutoTips": true` it is shown under the word each time the word appears. When you answer without having seen the tip, it is shown after the answer, in the same place under the word, above your answer. A tip is indented by two spaces, in italics, in a muted color.
- Inside a block every line is text: `#` lines and Tabs are not special. Blank lines inside are kept; blank lines at the start and end of a block are dropped. Several blocks in the same place are shown one after another, separated by an empty line.
- Notes are wrapped at 80 columns between words (tips at 78, after the indent). Notes and tips are not spoken, not checked as answers, not counted in the Words column, and not shown in the vocabulary.
- A `----` without a closing `----` makes the file invalid. `---` and `-----` are ordinary lines.

### File ID

When the menu is shown, vocabdrill makes sure every listed file has a unique ID, a comment line `# vocabdrill-id: ID` on the first line of the file, where `ID` is 8 lowercase hexadecimal characters. The same text on another line, for example inside notes, is not an ID.

- A file without an ID gets a new ID line as its first line. The rest of the file is not changed.
- When two files have the same ID, for example after you copy a file, the older file keeps it and the other file gets a new one.

Progress is stored by ID, so it stays with a file when you rename it, move it to another category, or edit it. Deleting the ID line starts the file's progress from zero.

### Spoken side

By default the voice reads the translation. A comment line `# vocabdrill-speak: original` makes it read the original of every word in the file instead; `# vocabdrill-speak: translation` states the default.

```
# vocabdrill-id: d318536f
# vocabdrill-speak: original
Vous avez (you have)	z
Mon avis (my opinion)	n
```

- The line must be above the first exercise and outside notes. Spaces around it are allowed; the text itself must match exactly, in lower case.
- When there are several such lines, the last one counts. Any other value, a line below the first exercise, or a line inside notes is an ordinary comment or notes text.

### Recordings

A word can sound from a recording instead of the voice: a comment line `# vocabdrill-audio: NAME.wav` above it names a WAV file in the same folder as the list.

```
# vocabdrill-id: 3c9e1a7b
# vocabdrill-audio: gobez.wav
Vous gob[é] (you swallow)	vous gobez
# vocabdrill-audio: boulanger.wav
Un boulang[é] (a baker)	un boulanger
```

- The line sets the recording of the next word below it; blank lines, comments, and notes may stand between. When there are several before the same word, the last one counts.
- `NAME.wav` is a file name, not a path: it must end in `.wav` (any case) and must not contain `/` or `\`. The rest of the line is trimmed, so spaces around the name are ignored; spaces inside it are kept. Any other line, a line below the last word, or a line inside notes is an ordinary comment or notes text.
- The file is a WAV file with 16-bit PCM samples. Mono at 22,050 Hz is enough for speech; other WAV encodings may not play on Windows.
- When the word appears, vocabdrill checks that the file exists. If it does, `pp` and `AutoPlay` play it, even when no voice is available. If it does not, the voice reads the word as usual (see [Spoken side](#spoken-side) and [Voices](#voices)), and without a voice there is no sound.
- Recordings are not listed in the menu. Keep a list with recordings in a folder of its own inside a category, for example `content/Pronunciation/sound-e/sound-e.txt` with its `.wav` files; a folder directly in `content/` would show as a category of its own.

## Menu

The menu lists:

1. Files directly in `content/`, sorted by name.
2. Each category, sorted by name, under a line with the category name in capital letters. Inside a category: its own files, then each subfolder in order.

Sorting ignores case. Numbers continue across categories. Hidden files and folders (names starting with `.`) are skipped, and so are folders without word lists.

| Column | Content |
|---|---|
| No. | The number to type to select the file |
| File name | The name without `.txt` |
| Words | Number of exercise lines; 0 when the file cannot be read |
| Completions | How many times the file was completed |

A row is shown in the Success color when its completions reach `FileCompletionsForSuccess`. Below the list, three lines show the practice time of all files, including archived and deleted ones: today, this week (Monday to Sunday), and in total.

A page holds up to 100 files. With more files, a line under the list shows the page and which arrow keys switch pages.

The menu reads `content/` and progress again every time it is shown. Before it appears, the window and its scrollback are cleared, so earlier menus and practices do not pile up above it. Press F5 or Control-R at `Enter a file name or number:` to show it again from its first page, for example after adding a word list while vocabdrill is running.

### Selecting a file

At `Enter a file name or number:` the input is matched in this order:

1. A number from 1 to the number of files selects that file. Leading zeros and signs are not numbers: `02` and `+2` are treated as names.
2. Otherwise, `-s` or `-statistics` (in any case) opens the [statistics screen](#statistics-screen). A file named `-s` or `-statistics` is selected by its number.
3. Otherwise, the input is compared with file names by the rules of [Answer checking](#answer-checking). When several files have that name, vocabdrill lists their numbers and asks for a number.

### Repetitions

At `Enter repetitions per word (N):`, press Enter to use `N`, the value of `WordRepetitionsAmount`, or type a number from 1 to 99.

### Word order

At `Shuffle the words? (Y/n)`, press Enter or `y` to show the words in random order, or `n` to show them in the order of the file. The question is asked before every practice; the answer is not saved.

- Random order: a word is picked at random from those still in the practice, never the same word twice in a row while others remain.
- File order: the words follow the file from top to bottom. After a wrong or empty answer the same word is shown again until you answer it correctly; after the last word the practice starts again from the top with the words still in it.

## Answer checking

An answer is correct when it equals the translation after both are:

1. trimmed, with runs of spaces replaced by one space;
2. normalized to Unicode NFC, so an accented letter typed in any way matches;
3. compared without regard to case.

Accents count: `e`, `é`, `è`, and `ê` are different letters, as are `c` and `ç`.

| Translation | Answer | Result |
|---|---|---|
| `bonjour` | `Bonjour` | correct |
| `J'ai un chien` | `  j'ai  un chien ` | correct |
| `café` | `cafe` | wrong |
| `garçon` | `garcon` | wrong |
| `bonjour` | (empty) | the correct answer is shown |

## Keys

| Where | Key | Action |
|---|---|---|
| Menu | Enter | Selects the typed file name or number |
| Menu | ← / → | Previous or next page, when the input is empty |
| Menu | F5 or Control-R | Reads `content/` and progress again and shows the menu from its first page; clears the typed text. On a Mac keyboard F5 is fn-F5, unless the function keys are set as standard function keys |
| Menu | `-s` or `-statistics`, then Enter | Opens the statistics screen |
| Menu | Esc | Asks `Quit vocabdrill? (y/n)`: `y` quits, `n` shows the menu again from its first page |
| Statistics screen | ← / → | Previous or next page |
| Statistics screen | Esc or Enter | Returns to the menu, at its first page |
| Repetitions | Enter | Accepts the typed or suggested number |
| Repetitions | Esc | Returns to the file prompt |
| Shuffle question | Enter or `y` | Random order |
| Shuffle question | `n` | File order |
| Shuffle question | Esc | Returns to the file prompt |
| Practice | Enter | Checks the answer; on empty input, shows the correct answer |
| Practice | `p` `p` | On empty input: reads the translation aloud, or the original when the file says so (lower-case `p`, twice in a row) |
| Practice | `t` `t` | On empty input: shows the word's tip, when it has one and it is not shown yet (lower-case `t`, twice in a row) |
| Practice | Esc | Asks `End this session? (y/n)`: `y` saves and returns to the menu, `n` continues with the same word |
| After a wrong or empty answer, with `AutoPlay` | Enter or Space | Shows the next word; Esc asks `End this session? (y/n)`, and `n` shows the next word |
| End of practice | any key | Returns to the menu |
| Anywhere | Backspace | Deletes the last character |
| Anywhere | Control-C, or closing the window | Saves the current practice and quits without asking |

Other keys, such as Tab, ↑, and ↓, are ignored.

## Configuration

`configuration/config.json`:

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
  "AutoTips": false
}
```

| Setting | Value | Purpose |
|---|---|---|
| `WordRepetitionsAmount` | Integer, 1–99 | Correct answers a word needs before it leaves the practice; suggested before each practice |
| `FileCompletionsForSuccess` | Integer, 1–99 | Completions after which a menu row is shown in the Success color |
| `Theme` | A built-in theme name, or the name of a file in `configuration/themes/` without `.json`; case-sensitive | Colors |
| `TargetLanguage` | A locale such as `fr_FR`: two lower-case letters, `_`, two capital letters | Language of the translations, used to pick a voice |
| `Voice` | A voice name from the list of voices (see [Voices](#voices)), or `""` | Voice for `pp` and `AutoPlay`; `""` means the first voice for `TargetLanguage` |
| `AutoPlay` | `true` or `false`, without quotes; optional, `false` when missing | Speak each word (its [spoken side](#spoken-side)), and wait for Enter or Space after a wrong or empty answer |
| `PlayAtStart` | `true` or `false`, without quotes; optional, `true` when missing | With `AutoPlay`: `true` speaks when the word appears, `false` after you answer; no effect without `AutoPlay` |
| `DisplayVocabularyOnStart` | `true` or `false`, without quotes; optional, `true` when missing | Show every word of the list with its translation before the first word |
| `AutoTips` | `true` or `false`, without quotes; optional, `false` when missing | Show each word's tip as soon as the word appears, instead of on `tt` |

`AutoPlay`, `PlayAtStart`, `DisplayVocabularyOnStart`, and `AutoTips` are optional; the other five settings are required. Numbers must be whole numbers without quotes. Unknown settings are ignored.

vocabdrill reads the file at startup. It changes the file only when you ask it to restore the defaults, or when the file is valid but lacks optional settings: then it adds them at the end with their default values, keeps your settings, their order, and any settings it does not know, and rewrites the file with two-space indentation. The old file is replaced only after the new one is fully written, and a read-only file is left as it is. The defaults are the values shown above. The install script creates the file with `"TargetLanguage": "fr_FR"`, to match the French demo lists.

## Themes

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

A theme file `configuration/themes/NAME.json` has four required colors and one optional color, each a string `#RRGGBB`:

| Color | Used for |
|---|---|
| `Background` | The whole screen |
| `Text` | All regular text |
| `Success` | `Great!`, `CONGRATULATIONS!!!`, and menu rows of mastered lists |
| `Error` | `Wrong. The correct answer is: …` |
| `Notes` | Notes above the first word, see [Notes and tips](#notes-and-tips); optional. Without it, a built-in theme uses its color from the table above and a custom theme uses `Text`. |

Built-in theme files are recreated at every start when they are missing or invalid, whichever theme is selected. A built-in theme file written by an earlier version has no `Notes` and stays as it is.

During a practice, `Enter the translation:` and tips use a muted color that vocabdrill computes from the theme: 55 % of `Text` mixed with 45 % of `Background`. Only `Great!` and `Wrong.` are shown in color; the correct answer after `Wrong.` is regular text.

vocabdrill uses 24-bit color when the `COLORTERM` environment variable is `truecolor` or `24bit`, as in iTerm2, or when `WT_SESSION` is set, as in Windows Terminal. Otherwise it uses the nearest of the 256 standard terminal colors, as in Terminal.app.

## Voices

vocabdrill speaks with the voices of the system. At startup it reads the list of installed voices, each with its language:

- On macOS, from the `say` command, as `say -v '?'` lists them.
- On Windows, from System.Speech, the speech engine of Windows. The language is written as in `TargetLanguage`: `fr-FR` becomes `fr_FR`. Voices added in **Settings > Time & language > Speech** appear only when System.Speech lists them; see [Choose a voice](user-guide.md#choose-a-voice).

Then:

- When `Voice` is set, it must match a listed name, ignoring case. On macOS, names of newer voices include the language, for example `Eddy (French (France))`.
- When `Voice` is `""`, the first listed voice for `TargetLanguage` is used.
- When no voice matches, `pp` is typed as ordinary text, `AutoPlay` speaks nothing, and the menu shows `Voice is unavailable: no voice found for NAME.` Words with a [recording](#recordings) still play it.

The voice reads the translation, or the original in a file with `# vocabdrill-speak: original` (see [Spoken side](#spoken-side)). Text in parentheses is skipped, from each `(` to the next `)`: `Vous avez (you have)` is read as `Vous avez`. When nothing else remains, as in `(only a hint)`, nothing is spoken. The screen always shows the full text.

A word with a [recording](#recordings) whose file exists plays the recording instead: on macOS with `afplay`, on Windows with the system sound player. On Windows a new recording stops the one playing.

With `"AutoPlay": true` and `"PlayAtStart": true` (the default), the translation is spoken each time a word appears at `Enter the translation:`, including when it is shown again after Esc → `n`. `pp` still works. After a wrong or empty answer, the next word waits until you press Enter or Space, so it is not spoken while you read the correct answer. No hint is shown.

With `"AutoPlay": true` and `"PlayAtStart": false`, nothing is spoken when a word appears. The translation is spoken once after each answer, right after `Great!`, `Wrong. The correct answer is: …`, or `The correct answer is: …`. The pause after a wrong or empty answer stays.

Speech runs in the background; you can keep typing.

## Progress

Progress is stored in `.vocabdrill/statistics.json` and updated when a practice ends.

| Value | Meaning |
|---|---|
| Completions | Practices in which every word of the list was shown at least once |
| Today practice time | Practice time saved today; starts again from 0 after 23:59 |
| Week practice time | Practice time saved this week; starts again from 0 after Sunday 23:59 |
| Total practice time | Time spent in practices, without pauses of 1 minute or more |

A practice adds a completion when it finishes, or when you end it with Esc after every word was shown. The time is saved in both cases, and also when you press Control-C or close the window.

Each file's record keeps the practice time of every day it was practiced; today and this week are added up from these days. Time saved by vocabdrill 1.9 or earlier has no day and counts only in the total.

If the file is damaged, vocabdrill renames it to `statistics.corrupted-DATE.json`, where `DATE` is the local date and time as `yyyy-MM-dd-HHmmss`, and starts with empty progress.

See [How practice works](how-it-works.md) for details.

### Statistics screen

Type `-s` or `-statistics` at `Enter a file name or number:` and press Enter.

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

| Column | Content |
|---|---|
| Date | A day with practice, `yyyy-MM-dd`, newest first |
| Day | The weekday |
| Practice time | Practice time saved that day, of all files, including archived and deleted ones |
| `Earlier` | Time saved without a day, by vocabdrill 1.9 or earlier |

Time saved without a day, by vocabdrill 1.9 or earlier, is shown as a last line `Earlier`, so the lines add up to the total, which is the total of the menu. A page holds 30 lines; ← / → switch pages. Without practice the list shows `No practice yet.` Esc or Enter returns to the menu; other keys do nothing.

## Messages

In the messages, `NAME`, `NUMBERS`, and `N` stand for the name, the file numbers, and the line number that vocabdrill fills in.

| Message | Meaning |
|---|---|
| `File not found.` | No file has that name or number, or the file was moved or deleted after the menu was shown |
| `Several files are named "NAME": NUMBERS. Enter the file number.` | Type one of the listed numbers |
| `No files found. Add .txt files to the content folder.` | `content/` has no word lists |
| `The file is empty.` | The file has no exercise lines |
| `Invalid file structure on line N. Each line must be: original<Tab>translation.` | Line `N` does not have exactly two Tab-separated parts |
| `Notes are not closed: "----" on line N has no closing "----".` | Add the closing `----` for the notes that start on line `N` |
| `The file must be UTF-8 encoded.` | Save the file as UTF-8 |
| `Cannot read the file: permission denied.` | You don't have permission to read the file |
| `Could not read the file: general error.` | Another error occurred while reading the file |
| `Invalid input. Enter a number from 1 to 99.` | The repetitions must be a number from 1 to 99 |
| `The config file is invalid. Would you like to restore the default? (y/n)` | `config.json` is missing or invalid; `y` writes the defaults, `n` quits |
| `Theme file NAME.json is invalid. Using Dark.` | The custom theme has an error; Dark is used until you fix it |
| `Voice is unavailable: no voice found for NAME.` | No installed voice matches `Voice` or `TargetLanguage` |
| `Please widen the window to at least 80 columns.` | The window is narrower than the menu |
