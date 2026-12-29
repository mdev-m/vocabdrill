# Changelog

All notable changes to vocabdrill are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [2.4.1] - 2026-12-29

### Changed

- A row of the smart menu is shown in the Success color from `SuccessRateForSuccess` and `RepetitionsForSuccess` on, the values themselves included: with the defaults, from 80 % and 3 repetitions. In 2.4.0 both had to be exceeded.

## [2.4.0] - 2026-12-28

### Added

- The smart menu has a new column, Reps (repetitions): how many times every word of the vocabulary was answered correctly. It is the smallest number among its words, so a list with some words at 2 and others at 3 shows 2.
- New setting in `configuration/config.json`: `RepetitionsForSuccess` (0–99, default `3`), added to your file at the next start.

### Changed

- A row of the smart menu is shown in the Success color only when its success rate is above `SuccessRateForSuccess` (80 by default) and its repetitions are above `RepetitionsForSuccess`. Before, a rate of 80 % was enough.
- The column Success of the smart menu is now called Rate. Names of vocabularies longer than 38 characters are cut, instead of 41, to make room for the new column.

## [2.3.0] - 2026-12-26

### Added

- Pronunciation lists: with the line `# vocabdrill-type: pronunciation` above the first word, a list is practiced by listening. The word appears with its tip and sound, and Enter or Space goes to the next word; nothing is typed. `pp` plays the sound again. Add the line after updating: in Smart mode, a list that an older version has already read with it stays a translation list until you save the file again.
- In Smart mode, when you have both translation and pronunciation words, a new practice first asks for the type: `Translation`, `Pronunciation`, or `Combined` with the share of each type, such as `1-70, 2-30`.

### Changed

- A new sound stops the one still playing, so sounds no longer overlap.

## [2.2.0] - 2026-12-24

### Added

- After criteria 1–6, a new practice asks `Enter category numbers (all):`. Press Enter to pick from all categories, as before, or type the numbers of categories from the smart menu, such as `1, 3`, to practice only them; several categories share the words evenly.

## [2.1.2] - 2026-12-24

### Fixed

- In Smart mode, a word's recording plays again when vocabdrill is started from a folder other than its own. Before, every recording was taken as missing and the voice spoke the word instead.

## [2.1.1] - 2026-12-24

### Changed

- The smart menu puts an empty line after the practice time lines, then the commands line and the prompt. The commands line reads `Commands: -s statistics, -t toggle category, -c new practice`, and the prompt reads `Enter a vocabulary name or number, or command:`.

## [2.1.0] - 2026-12-24

### Added

- A seventh criterion of a new practice, Chosen vocabularies: type the numbers of word lists from the smart menu, separated by commas, such as `1, 3`, and vocabdrill takes the same number of words from each, in random order. A number that is not a word list in the smart menu is skipped.
- The smart menu shows `Commands: -s statistics, -t category, -c new practice` above its prompt.
- `-combined` starts a new practice, as `-c` does.

### Changed

- A new practice no longer clears the screen: the smart menu stays above the criteria, so you can see the numbers and success rates of your word lists while you choose.

## [2.0.0] - 2026-12-24

### Added

- Smart mode. vocabdrill records every answer for its word and shows each word list as a vocabulary in the smart menu, with its number of words, its success rate, and the day it was last practiced. The success rate of a word is the share of correct answers over the last 30 days on which it was practiced; a row turns the Success color when its rate reaches `SuccessRateForSuccess`. Categories are numbered in the smart menu.
- A new practice: type `-c` at the smart menu, choose a criterion (Recommended, Weakest, Least practiced, Not practiced for long, New only, or Review known) and a number of words, and vocabdrill picks the words from all word lists that are not archived. At the end, `Save this vocabulary? (y/n)` saves the words as a combined vocabulary in the `COMBINED` category, named after the lists they come from, such as `fruit and rooms Combined 1`.
- At the smart menu, `-t NUMBER` or `-t NAME` collapses or expands a category, `-a NUMBER` archives a combined vocabulary, and `-s` shows the statistics screen.
- Smart mode keeps its data in a local SQLite database, `.vocabdrill/vocabdrill.db`, built into vocabdrill: nothing is installed and no internet connection is needed. Each day a copy goes to `.vocabdrill/backups/`, and the 5 newest copies are kept; a damaged database is set aside and replaced by the newest good copy.
- Word lists stay the source of the words: each time the smart menu is shown, vocabdrill updates the database from `content/`. A word keeps its statistics when you correct its original or its translation; a file moved into `content/Archive/` archives its vocabulary; a file that cannot be read keeps its last good words and shows its error above the smart menu.
- New settings in `configuration/config.json`: `Mode` (`"Simple"`, `"Smart"`, or `"Both"`, default `"Smart"`), `SessionWordsAmount` (the suggested number of words of a new practice, 1–999, default `20`), and `SuccessRateForSuccess` (0–100, default `80`). They are added at the end of the file when missing. With `"Mode": "Both"`, vocabdrill asks for a mode at every start, and Esc at either menu returns to that question.

### Changed

- vocabdrill 1.x is now Simple mode, unchanged: it keeps its progress in `.vocabdrill/statistics.json` and never opens the database.
- After an update, a configuration without `Mode` opens Smart mode. Set `"Mode": "Simple"` to keep the 1.x menu. The demo configuration of a first install sets `"Mode": "Both"`.
- In Smart mode, today, week, and total practice time add the practice time of Smart mode to the time in `statistics.json`; Smart mode never writes `statistics.json`.

## [1.14.0] - 2026-12-17

### Changed

- Each time the menu appears, the terminal's scrollback is cleared together with the window, so earlier menus and practices no longer pile up above it. This includes the menu at startup, so the terminal's earlier output is cleared when vocabdrill starts.

## [1.13.0] - 2026-12-16

### Added

- A word can play a recording of a real speaker instead of the voice: a line `# vocabdrill-audio: NAME.wav` above it names a WAV file (16-bit PCM; mono, 22,050 Hz is enough) in the folder of the list. `pp` and `AutoPlay` play it on macOS with `afplay` and on Windows with the system sound player, also when no voice is available. Words without a recording, or whose file is missing, are read by the voice as before; older versions ignore the line.

## [1.12.0] - 2026-12-13

### Added

- Two soft light themes: `Latte`, with a cool gray-blue background, and `Paper`, which looks like a book page. Set `"Theme": "Latte"` or `"Theme": "Paper"` in `configuration/config.json`.

### Changed

- At every start vocabdrill writes each missing or invalid built-in theme file, so all ten built-in themes are in `configuration/themes/`, not only the selected one.

## [1.11.0] - 2026-12-12

### Added

- vocabdrill runs on Windows 11 in Windows Terminal, as `vocabdrill.exe` for x64; Windows on Arm runs it through x64 emulation. Install it in PowerShell with `irm https://github.com/mdev-m/vocabdrill/releases/latest/download/install.ps1 | iex`: the script installs into `%USERPROFILE%\vocabdrill`, adds it to your user `PATH`, keeps your word lists, configuration, and progress on update, and tells you where to add a voice when none is installed for `TargetLanguage`. The release has `vocabdrill-win-x64.zip` and `install.ps1` next to the macOS archive.
- On Windows the voice comes from System.Speech; `Voice` takes a name from its list of installed voices, and `TargetLanguage` matches its languages written as `fr_FR`.
- Windows Terminal gets 24-bit color: vocabdrill also uses it when `WT_SESSION` is set.

## [1.10.2] - 2026-12-12

### Changed

- Enter also returns from the statistics screen to the menu, like Esc; the hint reads `Press Esc or Enter to return to the menu.`

## [1.10.1] - 2026-12-12

### Fixed

- The statistics screen no longer guesses days before 1.10 from the last practice of each word list, which showed them with only part of their practice time; a day that 1.10.0 already saved this way stays. Time saved without a day is shown as one `Earlier` line at the end, so the lines add up to the total practice time.

### Changed

- Today and week practice time are added up from the practice time of each day. `.vocabdrill/statistics.json` no longer has `LastPracticeDate`, `DayPracticeSeconds`, and `WeekPracticeSeconds`; they are removed at the next save. Time of the current week saved by 1.9 or earlier leaves the week practice time and stays in the total.

## [1.10.0] - 2026-12-11

### Added

- See your practice time day by day: type `-s` or `-statistics` at the menu and press Enter. The statistics screen lists each day you practiced, newest first, with its weekday and practice time, 30 days per page (← / → switch pages), and the total practice time. Esc returns to the menu.
- Progress keeps the practice time of each day per word list (`Days` in `.vocabdrill/statistics.json`). The day of your last practice before this version is kept; earlier days count only in the total.

## [1.9.0] - 2026-12-11

### Changed

- Practice time leaves out pauses of 1 minute or more instead of 3 minutes; a shorter pause still counts in full.

## [1.8.0] - 2026-12-07

### Added

- A word list can choose which side is read aloud: a line `# vocabdrill-speak: original` above the first word makes `pp` and `AutoPlay` speak the original instead of the translation, for lists drilled the other way round, such as typing the link sound of a French phrase. `# vocabdrill-speak: translation`, or no such line, keeps the translation.

### Changed

- Text in parentheses is not read aloud, so a hint such as `(you have)` is not spoken by a French voice; the screen still shows it. When nothing else remains, nothing is spoken.

## [1.7.0] - 2026-12-07

### Added

- Refresh the menu with F5 or Control-R: word lists added, renamed, or moved while vocabdrill is running appear without a restart; the menu is shown again from its first page. On a Mac keyboard F5 is fn-F5, unless the function keys are set as standard function keys.

### Changed

- A word's tip is shown after you answer when you did not ask for it with `tt`, in the same place under the word, above your answer.

## [1.6.0] - 2026-12-05

### Added

- `Shuffle the words? (Y/n)` before each practice, after the repetitions. Enter or `y` keeps the random order; `n` shows the words in the order of the file and repeats a missed word until it is answered correctly, which suits lists such as the conjugations of être, avoir, and aller.
- `PlayAtStart` setting (optional, `true` by default): with `AutoPlay` on, set it to `false` to hear each translation after you answer instead of when the word appears. Existing configs get the line added at the next start.

## [1.5.0] - 2026-12-04

### Added

- Today and week practice time: the menu shows `Today practice time` and `Week practice time` above `Total practice time`. Today starts again from 0 after 23:59, the week (Monday to Sunday) after Sunday 23:59, both by the local clock. Earlier progress stays in the total.

## [1.4.0] - 2026-12-01

### Added

- Tips: notes below a word are that word's tip. Type `tt` at an empty `Enter the translation:` to show it; with the new optional `AutoTips` setting (`false` by default) set to `true`, tips are shown as soon as the word appears.

### Changed

- Calmer practice screen: `Enter the translation:` and tips are shown in a muted color computed from the theme, tips in italics; only `Great!` and `Wrong.` are colored, and the correct answer after `Wrong.` is regular text.
- Notes below a word are no longer shown automatically; they are tips (see above). Notes above the first word are shown as before.

## [1.3.1] - 2026-12-01

### Changed

- The file ID (`# vocabdrill-id: …`) is read only from the first line of a word list. The same text on another line, for example inside notes, is ordinary text and is never changed.

## [1.3.0] - 2026-12-01

### Added

- Notes in word lists: text between two `----` lines is shown during a practice in a contrasting color, wrapped at 80 columns. Notes above the first word are shown once at the start, before the vocabulary; notes below a word are shown under it each time it appears. Notes are not spoken, checked, or counted as words.
- Optional `Notes` color in themes; each built-in theme has its own. Existing theme files stay valid.
- Message `Notes are not closed: "----" on line N has no closing "----".` for a notes block without its closing line.

## [1.2.0] - 2026-11-30

### Added

- `DisplayVocabularyOnStart` setting, on by default: a practice starts with the list of words and translations under a `VOCABULARY` line. This also applies to existing configuration files without the setting; set it to `false` to turn it off.

### Changed

- At startup, vocabdrill adds settings that are missing from a valid `configuration/config.json` (for example `AutoPlay` and `DisplayVocabularyOnStart` after an update from 1.0.0), with their default values. Your settings are kept.
- With `AutoPlay` on, a wrong or empty answer waits for Enter or Space before the next word, so its speech does not start while you read the correct answer.

## [1.1.0] - 2026-11-30

### Added

- `AutoPlay` setting: speaks the translation when a word appears, to practice spelling from sound. Off by default; existing configuration files stay valid.

## [1.0.0] - 2026-11-29

First release.

### Added

- Practice of word lists by typing translations, with a set number of correct answers per word, random order, and immediate feedback.
- Word lists as UTF-8 `.txt` files with `original<Tab>translation` lines, comments, and blank lines.
- Menu with categories from folders, an `Archive` folder, pages of 100 files, and selection by number or name.
- Progress per file (completions and practice time) that follows a file through renames, moves, and edits, and total practice time.
- Practice time that leaves out pauses of 3 minutes or more.
- Spoken translations with macOS voices (`pp`).
- Eight built-in color themes and custom themes, in 24-bit or 256 colors.
- Settings in `configuration/config.json`, with an offer to restore the defaults when the file is invalid.
- Saving of the current practice on Esc, Control-C, and closing the terminal window.
- Confirmation questions before ending a practice (`End this session? (y/n)`) and before quitting from the menu (`Quit vocabdrill? (y/n)`).
- Install script for macOS on Apple silicon, with 15 English–French demo word lists.

[Unreleased]: https://github.com/mdev-m/vocabdrill/compare/v2.4.1...HEAD
[2.4.1]: https://github.com/mdev-m/vocabdrill/compare/v2.4.0...v2.4.1
[2.4.0]: https://github.com/mdev-m/vocabdrill/compare/v2.3.0...v2.4.0
[2.3.0]: https://github.com/mdev-m/vocabdrill/compare/v2.2.0...v2.3.0
[2.2.0]: https://github.com/mdev-m/vocabdrill/compare/v2.1.2...v2.2.0
[2.1.2]: https://github.com/mdev-m/vocabdrill/compare/v2.1.1...v2.1.2
[2.1.1]: https://github.com/mdev-m/vocabdrill/compare/v2.1.0...v2.1.1
[2.1.0]: https://github.com/mdev-m/vocabdrill/compare/v2.0.0...v2.1.0
[2.0.0]: https://github.com/mdev-m/vocabdrill/compare/v1.14.0...v2.0.0
[1.14.0]: https://github.com/mdev-m/vocabdrill/compare/v1.13.0...v1.14.0
[1.13.0]: https://github.com/mdev-m/vocabdrill/compare/v1.12.0...v1.13.0
[1.12.0]: https://github.com/mdev-m/vocabdrill/compare/v1.11.0...v1.12.0
[1.11.0]: https://github.com/mdev-m/vocabdrill/compare/v1.10.2...v1.11.0
[1.10.2]: https://github.com/mdev-m/vocabdrill/compare/v1.10.1...v1.10.2
[1.10.1]: https://github.com/mdev-m/vocabdrill/compare/v1.10.0...v1.10.1
[1.10.0]: https://github.com/mdev-m/vocabdrill/compare/v1.9.0...v1.10.0
[1.9.0]: https://github.com/mdev-m/vocabdrill/compare/v1.8.0...v1.9.0
[1.8.0]: https://github.com/mdev-m/vocabdrill/compare/v1.7.0...v1.8.0
[1.7.0]: https://github.com/mdev-m/vocabdrill/compare/v1.6.0...v1.7.0
[1.6.0]: https://github.com/mdev-m/vocabdrill/compare/v1.5.0...v1.6.0
[1.5.0]: https://github.com/mdev-m/vocabdrill/compare/v1.4.0...v1.5.0
[1.4.0]: https://github.com/mdev-m/vocabdrill/compare/v1.3.1...v1.4.0
[1.3.1]: https://github.com/mdev-m/vocabdrill/compare/v1.3.0...v1.3.1
[1.3.0]: https://github.com/mdev-m/vocabdrill/compare/v1.2.0...v1.3.0
[1.2.0]: https://github.com/mdev-m/vocabdrill/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/mdev-m/vocabdrill/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/mdev-m/vocabdrill/releases/tag/v1.0.0
