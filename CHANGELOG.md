# Changelog

All notable changes to vocabdrill are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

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

[Unreleased]: https://github.com/mdev-m/vocabdrill/compare/v1.2.0...HEAD
[1.2.0]: https://github.com/mdev-m/vocabdrill/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/mdev-m/vocabdrill/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/mdev-m/vocabdrill/releases/tag/v1.0.0
