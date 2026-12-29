# Reference

- [Folder layout](#folder-layout)
- [Word list files](#word-list-files)
- [Modes](#modes)
- [Menu](#menu)
- [Smart menu](#smart-menu)
- [New practice](#new-practice)
- [Combined vocabularies](#combined-vocabularies)
- [Answer checking](#answer-checking)
- [Keys](#keys)
- [Configuration](#configuration)
- [Themes](#themes)
- [Voices](#voices)
- [Progress](#progress)
- [Smart mode progress](#smart-mode-progress)
- [Database](#database)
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
  statistics.json       progress of Simple mode
  vocabdrill.db         progress of Smart mode, see Database
  backups/              daily copies of vocabdrill.db
```

When `content/` is missing, vocabdrill creates it. `vocabdrill.db` and `backups/` are created the first time you use Smart mode. At every start, each missing or invalid built-in theme file is recreated, so all ten built-in themes are in `configuration/themes/`.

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

### Exercise type

A comment line `# vocabdrill-type: pronunciation` makes every word of the file a pronunciation exercise: you listen to it instead of typing its translation. `# vocabdrill-type: translation` states the default.

```
# vocabdrill-id: 5b7d20ce
# vocabdrill-type: pronunciation
un chat (a cat)	un chat (a cat)
----
un = nasal, t = silent
----
```

- The line must be above the first exercise and outside notes. Spaces around it are allowed; the text itself must match exactly, in lower case. When there are several such lines, the last one counts. Any other value is an ordinary comment.
- A line still needs two parts separated by a Tab. Write the same text twice: the word, with its meaning in parentheses, which are never read aloud.
- The word appears with its tip, whatever `AutoTips` is, and its sound plays at once, whatever `AutoPlay` and `PlayAtStart` are. Then `Sounds good. Press Enter or Space for next word.` waits for Enter or Space, which counts as a correct answer. Other keys, except `pp` and Esc, do nothing.
- Without a recording or a voice there is no sound, and the word is practiced the same way.
- Before the practice, the vocabulary shows the first part of each line only.

## Modes

`Mode` in `config.json` sets what vocabdrill shows after it starts:

| Mode | At startup |
|---|---|
| `Simple` | The [menu](#menu) of word lists, as in vocabdrill 1.x. Progress is kept in `statistics.json`; the database is not opened. |
| `Smart` (the default) | The [smart menu](#smart-menu) of vocabularies, with a success rate for every word, kept in the [database](#database). |
| `Both` | The mode screen, where you choose one of them. |

The mode screen:

```
WELCOME TO VOCABDRILL!

1. Simple
2. Smart

Enter a mode number:
```

Type `1` or `2` and press Enter. Any other input shows `Invalid input. Enter 1 or 2.` Esc asks `Quit vocabdrill? (y/n)`: `y` quits, `n` shows the mode screen again.

In `Both`, Esc at the menu or at the smart menu returns to the mode screen without a question. In `Simple` and `Smart`, Esc there asks `Quit vocabdrill? (y/n)`.

In `Both`, the messages about the theme, the window width, and the voice are shown above the mode screen, and not again on the menu.

## Menu

This is the menu of Simple mode. For Smart mode, see [Smart menu](#smart-menu).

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

## Smart menu

In Smart mode each word list is a vocabulary. The smart menu lists them with their success rates:

```
WELCOME TO VOCABDRILL!

No.    Vocabulary                              Words  Rate  Reps  Last practiced
________________________________________________________________________________
1      body                                    13     0%    0
2      clothes                                 12     85%   4     2026-12-20
=================================== 1. HOME ====================================
3      bathroom                                11     41%   2     2026-12-22
================================= 2. COMBINED ==================================

Today practice time: 35 minutes
Week practice time: 2 hours, 10 minutes
Total practice time: 25 hours, 20 minutes

Commands: -s statistics, -t toggle category, -c new practice
Enter a vocabulary name or number, or command:
```

Vocabularies are listed and numbered as in the [menu](#menu): lists directly in `content/` first, then each category. After them comes the `COMBINED` category with your [combined vocabularies](#combined-vocabularies), sorted by name. Each category line holds a category number, used by `-t` below. A category without vocabularies to show is hidden, and so are lists in `content/Archive/` and lists whose file was deleted.

| Column | Content |
|---|---|
| No. | The number to type to select the vocabulary |
| Vocabulary | The file name without `.txt`, or the name of a combined vocabulary; names longer than 38 characters are cut to 37 characters plus `…` |
| Words | Number of words |
| Rate | The [success rate](#smart-mode-progress) of the vocabulary, as a whole percent rounded down |
| Reps | Repetitions, how many times every word was answered correctly. This is the smallest number of correct answers among the words, over all practices in Smart mode. When some words have 2 and others 3, it is 2 |
| Last practiced | The last day any of its words was practiced, `yyyy-MM-dd`; empty when never |

A row is shown in the Success color when its success rate reaches `SuccessRateForSuccess` (80 % by default) and its repetitions reach `RepetitionsForSuccess` (3 by default). An answer counts for the word itself, so a practice of a combined vocabulary also changes the numbers of the lists its words come from. Without vocabularies the list shows `No vocabularies found. Add .txt files to the content folder.`

A collapsed category shows only its category line. Its vocabularies have no numbers and cannot be selected, by number or by name, until you expand it. The `COMBINED` category is collapsed when it is created.

Pages, the arrow keys, F5 or Control-R, and the practice time lines work as in the menu. The `Commands:` line above the prompt lists the short commands below. Each time the smart menu is shown, vocabdrill first reads `content/` and updates the database from your word lists, see [Database](#database).

### Selecting a vocabulary

At `Enter a vocabulary name or number, or command:` the input is matched in this order:

1. A number from 1 to the last vocabulary number selects that vocabulary.
2. Otherwise, a command, in any case:

   | Command | Action |
   |---|---|
   | `-s` or `-statistics` | Opens the [statistics screen](#statistics-screen) |
   | `-c` or `-combined` | Starts a [new practice](#new-practice) |
   | `-t NUMBER` or `-t NAME` | Collapses the category with that category number or name, or expands it when it is collapsed, and shows the smart menu from its first page |
   | `-a NUMBER` | Archives the combined vocabulary with that number and shows the smart menu from its first page |

   Put one or more spaces between a command and its argument. A number is tried before a name.
3. Otherwise, the input is compared with vocabulary names by the rules of [Answer checking](#answer-checking). When several vocabularies have that name, vocabdrill lists their numbers and asks for a number.

`-a` archives only combined vocabularies; for a word list, it shows `Only a combined vocabulary can be archived here. Move a file to content/Archive to archive it.` An archived combined vocabulary is not shown again.

### Practice of a vocabulary

After you select a vocabulary, `Enter repetitions per word (N):` and `Shuffle the words? (Y/n)` work as in Simple mode, and the practice runs as in Simple mode. The words of a word list come in file order when you answer `n`; the words of a combined vocabulary in its own order.

Every answer is recorded for its word, see [Smart mode progress](#smart-mode-progress). Smart mode has no completions. A vocabulary without words shows `No words to practice.`

## New practice

Type `-c` at `Enter a vocabulary name or number, or command:` to practice words picked from all your word lists by their statistics.

1. The type, only when your word lists hold both translation and [pronunciation](#exercise-type) words, see [Practice types](#practice-types).
2. The criterion: the smart menu stays on screen; under it vocabdrill lists the criteria of the table below and asks `Enter a criterion number (1):`. Press Enter for 1, or type a number from the list.
   With Chosen vocabularies, vocabdrill then asks `Enter vocabulary numbers:`, see [Chosen vocabularies](#chosen-vocabularies). With any other criterion, it asks `Enter category numbers (all):`, see [Categories](#categories).
3. The number of words: `Enter the number of words (N):`, where `N` is `SessionWordsAmount` (20 by default). Press Enter for `N`, or type a number from 1 to 999.
4. `Enter repetitions per word (N):` and `Shuffle the words? (Y/n)`, as in the [menu](#repetitions). With `n` the words come in the order they were picked.

Esc at any of these steps returns to the smart menu.

| No. | Criterion | Words picked |
|---|---|---|
| 1 | `Recommended: a mix of weak, long unpracticed, new, and well-known words` | 40 % of the words as by criterion 2, 30 % as by criterion 4, 20 % as by criterion 5, and 10 % known words in random order; when a group runs out, the other groups fill its places |
| 2 | `Weakest: words with the lowest success rate, new words excluded` | Words above 0 %, lowest success rate first |
| 3 | `Least practiced: words with the fewest answers, new words excluded` | Words above 0 %, fewest answers of all time first |
| 4 | `Not practiced for long: words with the oldest last practice, new words excluded` | Words above 0 %, oldest last practice first |
| 5 | `New only: words you do not know yet` | Words at 0 %, in random order |
| 6 | `Review known: well-known words not practiced for the longest time` | Known words, oldest last practice first |
| 7 | `Chosen vocabularies: words taken evenly from the vocabularies you list` | Words of the word lists you list, the same number from each, in random order within each list |

A new word is a word with a success rate of 0 %: one never answered, or never answered correctly in its last 30 days of practice. A known word has a success rate of at least `SuccessRateForSuccess`. Words with equal values come in random order.

- Every criterion except Chosen vocabularies picks words from every word list that is not in `content/Archive/`, including lists in collapsed categories. Combined vocabularies add no words of their own.
- A word whose translation equals the translation of a word already picked is skipped, so the same answer is not asked twice. A translation word and a pronunciation word never exclude each other.
- When fewer words match, all of them are practiced. When none match, vocabdrill shows `No words to practice.` and asks for the criterion again.

### Practice types

At `Enter a practice type number:`, type the number of the type:

```
1. Translation
2. Pronunciation
3. Combined
```

- `Translation` and `Pronunciation` pick only words of that type.
- For `Pronunciation` the list of criteria is shorter, because every answer is correct and the success rate says nothing: `1` New only, `2` Least practiced, `3` Not practiced for long, `4` Chosen vocabularies.
- `Combined` asks `Enter the share of each type:`. Type the number of a type, `-`, and its percent, separated by `,`, `;`, `/`, or `&`, for example `1-70, 2-30`. The last type may stand alone and takes the rest: `1-70, 2`. When the percents add up to less than 100, the last type gets the rest; above 100, the extra is cut. Input in another format shows `Invalid input. Example: 1-30, 2-70.` and asks again.
- Each type picks its share by the criterion. A type with fewer words gives what it has. The words come grouped by type; answer `y` to the shuffle question to mix them.

### Categories

At `Enter category numbers (all):`, press Enter to pick from every category, as one pool. To leave some categories out, type the numbers of the categories to practice, from the category lines of the smart menu, in the format of [Chosen vocabularies](#chosen-vocabularies), for example `1, 3`.

- A collapsed category can be chosen. The number of `COMBINED` is skipped, and so is a number that is not a category in the smart menu. Word lists directly in `content/` are picked only when you press Enter.
- With one category, the criterion picks only from its word lists.
- With several categories, the number of words is split evenly between them in the order you typed them, and each category gives its share by the criterion. When a category has fewer words, the categories in the order you typed them fill its places. The words come grouped by category, in that order. For example, 20 of the weakest words from `1, 2` are 10 and 10; when category 2 has only 4 practiced words, they are 16 and 4.
- Input in another format, or a list where every number is skipped, shows `Invalid input. Enter category numbers from the list, separated by commas.` and asks again.

### Chosen vocabularies

At `Enter vocabulary numbers:`, type the numbers of word lists in the smart menu, separated by `,` or `;`, for example `1, 3` or `3;1`.

- Spaces before and after a number are allowed; a space between two numbers is not. One `,` or `;` after the last number is allowed. `-` is not a separator.
- A number that is not a word list shown in the smart menu, such as a combined vocabulary, `0`, `01`, or a number past the last one, is skipped. A number typed twice counts once.
- Any other input, or a list where every number is skipped, shows `Invalid input. Enter vocabulary numbers from the list, separated by commas.` and asks again.

The number of words is split evenly between the lists in the order you typed them; the first lists get the extra words. When a list has fewer words than its share, the lists in the order you typed them fill its places. The words come grouped by list, in that order. For example, 20 words from `1, 2, 3` are 7, 7, and 6; when list 2 has only 4 words, they are 10, 4, and 6.

After `Practice time` at the end of the practice, or after you end it with Esc and `y`, vocabdrill asks `Save this vocabulary? (y/n)`. `y` saves the picked words as a [combined vocabulary](#combined-vocabularies); `n` saves nothing. Then the practice ends as usual.

## Combined vocabularies

A combined vocabulary is a saved new practice. It is listed in the `COMBINED` category of the smart menu and practiced like any other vocabulary.

- It refers to words of your word lists; it does not copy them. An answer in its practice counts for the word in its word list, and a word you change in the file changes in the combined vocabulary too.
- A word removed from its file, or whose file is deleted, is not shown and not counted; it comes back when the word or the file comes back. A word list moved to `content/Archive/` stays in it.
- A combined vocabulary without any words left is hidden.
- In 2.0 it cannot be renamed or deleted; `-a NUMBER` archives it.

Its name is chosen when it is saved, from the word lists its words come from:

| Words of the saved practice | Name |
|---|---|
| 75 % or more from one list | `rooms Combined 1` |
| Less than 25 % from every list | `Combined 1` |
| Otherwise | `fruit and rooms Combined 1`, after the two lists with the most words |

The number is one more than the highest number already used with the same name, archived combined vocabularies included.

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
| Menu | Esc | Asks `Quit vocabdrill? (y/n)`: `y` quits, `n` shows the menu again from its first page; with `"Mode": "Both"`, returns to the mode screen |
| Mode screen | Enter | Opens the menu for `1` or the smart menu for `2` |
| Mode screen | Esc | Asks `Quit vocabdrill? (y/n)`: `y` quits, `n` shows the mode screen again |
| Smart menu | Enter, ← / →, F5 or Control-R, Esc | As at the menu |
| Smart menu | `-c`, `-t`, `-a`, `-s`, then Enter | See [Selecting a vocabulary](#selecting-a-vocabulary) |
| New practice | Esc | At the type, the shares, the criterion, the category or vocabulary numbers, or the number of words, returns to the smart menu |
| Save question | `y` or `n` | Saves the new practice as a combined vocabulary, or not |
| Statistics screen | ← / → | Previous or next page |
| Statistics screen | Esc or Enter | Returns to the menu or the smart menu, at its first page |
| Repetitions | Enter | Accepts the typed or suggested number |
| Repetitions | Esc | Returns to the file or vocabulary prompt; in a new practice, to the smart menu |
| Shuffle question | Enter or `y` | Random order |
| Shuffle question | `n` | File order |
| Shuffle question | Esc | Returns to the file or vocabulary prompt; in a new practice, to the smart menu |
| Practice | Enter | Checks the answer; on empty input, shows the correct answer |
| Practice | `p` `p` | On empty input: reads the translation aloud, or the original when the file says so (lower-case `p`, twice in a row) |
| Practice | `t` `t` | On empty input: shows the word's tip, when it has one and it is not shown yet (lower-case `t`, twice in a row) |
| Practice of a pronunciation word | Enter or Space | Counts the word as practiced and shows the next one; `p` `p` plays the sound again |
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
  "AutoTips": false,
  "Mode": "Smart",
  "SessionWordsAmount": 20,
  "SuccessRateForSuccess": 80,
  "RepetitionsForSuccess": 3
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
| `Mode` | `"Simple"`, `"Smart"`, or `"Both"`; case-sensitive; optional, `"Smart"` when missing | What vocabdrill shows at startup, see [Modes](#modes) |
| `SessionWordsAmount` | Integer, 1–999; optional, `20` when missing | Number of words suggested for a [new practice](#new-practice) |
| `SuccessRateForSuccess` | Integer, 0–100; optional, `80` when missing | Success rate, in percent, from which a word is known; a smart menu row needs it, together with `RepetitionsForSuccess`, to be shown in the Success color |
| `RepetitionsForSuccess` | Integer, 0–99; optional, `3` when missing | Repetitions a smart menu row needs, together with `SuccessRateForSuccess`, to be shown in the Success color |

`AutoPlay`, `PlayAtStart`, `DisplayVocabularyOnStart`, `AutoTips`, `Mode`, `SessionWordsAmount`, `SuccessRateForSuccess`, and `RepetitionsForSuccess` are optional; the other five settings are required. Numbers must be whole numbers without quotes. Unknown settings are ignored.

vocabdrill reads the file at startup. It changes the file only when you ask it to restore the defaults, or when the file is valid but lacks optional settings: then it adds them at the end with their default values, keeps your settings, their order, and any settings it does not know, and rewrites the file with two-space indentation. The old file is replaced only after the new one is fully written, and a read-only file is left as it is. The defaults are the values shown above. The install script creates the file with `"TargetLanguage": "fr_FR"`, to match the French demo lists, and `"Mode": "Both"`. A file from vocabdrill 1.x has no `Mode`, so after an update it gets `"Mode": "Smart"`.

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
| `Success` | `Great!`, `CONGRATULATIONS!!!`, menu rows of mastered lists, and smart menu rows that reach `SuccessRateForSuccess` and `RepetitionsForSuccess` |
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

In Simple mode, progress is stored in `.vocabdrill/statistics.json` and updated when a practice ends. Smart mode reads this file but never writes it; see [Smart mode progress](#smart-mode-progress).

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

Type `-s` or `-statistics` at `Enter a file name or number:` or at `Enter a vocabulary name or number, or command:` and press Enter.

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

In Smart mode the screen also counts the time of Smart mode practices, as the smart menu does; see [Smart mode progress](#smart-mode-progress).

## Smart mode progress

Smart mode stores its progress in the [database](#database).

| Value | Meaning |
|---|---|
| Answer | Every answer counts for its word on the day it is given: correct, or wrong. An empty answer is wrong. It is saved right away |
| Success rate of a word | Correct answers divided by all answers, over the last 30 days on which the word was practiced; 0 % for a word without answers |
| Success rate of a vocabulary | The average success rate of its words; 0 % for a vocabulary without words |
| Repetitions of a word | Its correct answers, over all days |
| Repetitions of a vocabulary | The smallest repetitions of its words; 0 for a vocabulary without words |
| Today, week, and total practice time | The time of Smart mode practices plus the time in `statistics.json` |

| Answers of a word | Success rate |
|---|---|
| None | `0%` |
| 5 correct, 1 wrong | `83%` |
| 0 correct, 5 wrong | `0%` |

The time of a practice is saved when it ends: when it finishes, when you end it with Esc and `y`, and when you press Control-C or close the window. It is counted as in Simple mode, without pauses of 1 minute or more. Simple mode does not read the database, so its menu and statistics screen show only the time in `statistics.json`.

## Database

Smart mode keeps its data in `.vocabdrill/vocabdrill.db`, a SQLite file in the app folder: the vocabularies, the answers of every word, the practice times, and the combined vocabularies. It is created the first time you use Smart mode. Nothing needs to be installed and no internet connection is needed. Don't edit the database; edit your word lists.

Your word lists stay the source of the words. Each time the smart menu is shown, vocabdrill reads `content/`, including `content/Archive/`, and updates the database:

- A word list is a vocabulary, found by its [File ID](#file-id), so it keeps its statistics when you rename or move it. A new file adds a vocabulary.
- The vocabulary takes the name, category, and notes of the file. A file moved into `content/Archive/` archives the vocabulary, which keeps its category; moved out, it is shown again.
- The words of the file are matched to the words of the vocabulary: first by the same original and translation, then by the same original, then by the same translation. A matched word keeps its answers and takes the new text, tip, and recording. So you can fix a typo on one side of a word and keep its statistics.
- A word no longer in the file is removed: it is not shown, not picked, and not counted, and its answers are kept. When you add it back, it returns with them. A word moved to another file starts there as a new word.
- A deleted file hides its vocabulary; its data is kept, and the vocabulary is shown again when the file comes back with its ID.
- When a file cannot be read, for example after an edit that breaks a line, the vocabulary keeps the words of the last good read, and the smart menu shows `PATH: MESSAGE` above `WELCOME TO VOCABDRILL!`, where `PATH` is the path of the file in `content/` and `MESSAGE` is one of the file [messages](#messages).

Backups and recovery:

- The first time you use Smart mode each day, vocabdrill copies the database to `.vocabdrill/backups/vocabdrill-DATE.db`, where `DATE` is `yyyy-MM-dd`. The 5 newest copies are kept.
- When the database is damaged, vocabdrill renames it to `vocabdrill.corrupted-DATE.db`, where `DATE` is the local date and time as `yyyy-MM-dd-HHmmss`, and continues with the newest good backup, or with an empty database when there is none. A damaged file is never backed up.
- When the database cannot be opened, created, or checked, for example because `.vocabdrill/` is read-only or another vocabdrill is using it, the file is left as it is, and Smart mode works with an empty database for this run: nothing is kept after you quit.
- A database written by a newer version of vocabdrill is not changed: vocabdrill shows `The database was created by a newer version of vocabdrill. Press Enter to exit.`

Backup and recovery show no messages.

## Messages

In the messages, `NAME`, `NUMBERS`, `N`, `PATH`, and `MESSAGE` stand for the name, the file or vocabulary numbers, the line number, the file path, and the file message that vocabdrill fills in.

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
| `Invalid input. Enter 1 or 2.` | At the mode screen, type `1` or `2` |
| `Vocabulary not found.` | No vocabulary has that name or number; `-a` without a number |
| `Several vocabularies are named "NAME": NUMBERS. Enter the vocabulary number.` | Type one of the listed numbers |
| `No vocabularies found. Add .txt files to the content folder.` | `content/` has no word lists to show |
| `Category not found.` | No shown category has that number or name; `-t` without a category |
| `Several categories are named "NAME": NUMBERS. Enter the category number.` | Type `-t` with one of the listed category numbers |
| `Only a combined vocabulary can be archived here. Move a file to content/Archive to archive it.` | `-a` was used with the number of a word list |
| `Invalid input. Enter a number from 1 to 7.` | The practice type or the criterion must be a number from the list; the last number depends on the list |
| `Invalid input. Example: 1-30, 2-70.` | Type the share of each type as in the example |
| `Invalid input. Enter category numbers from the list, separated by commas.` | Type numbers of categories in the smart menu, separated by `,` or `;`, or press Enter for all |
| `Invalid input. Enter vocabulary numbers from the list, separated by commas.` | Type numbers of word lists in the smart menu, separated by `,` or `;` |
| `Invalid input. Enter a number from 1 to 999.` | The number of words must be a number from 1 to 999 |
| `No words to practice.` | The vocabulary has no words, or no word matches the criterion |
| `PATH: MESSAGE` | Above the smart menu: the file `PATH` in `content/` cannot be read; its vocabulary keeps its last good words |
| `The database was created by a newer version of vocabdrill. Press Enter to exit.` | Update vocabdrill; the database is not changed |
