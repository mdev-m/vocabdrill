# Changelog

All notable changes to vocabdrill are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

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

[Unreleased]: https://github.com/mdev-m/vocabdrill/compare/v1.13.0...HEAD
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
