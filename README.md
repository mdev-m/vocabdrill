# vocabdrill

[![CI](https://github.com/mdev-m/vocabdrill/actions/workflows/ci.yml/badge.svg)](https://github.com/mdev-m/vocabdrill/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/mdev-m/vocabdrill)](https://github.com/mdev-m/vocabdrill/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

Memorize foreign words and phrases in the macOS terminal by typing their translations until they stick.

vocabdrill drills words and phrases from your own plain-text word lists. It shows a word, you type the translation, and it tells you right away whether you got it. Each word repeats until you answer it correctly a set number of times. The menu tracks how often you finished each list and how much time you practiced, and it can read each translation aloud with a macOS voice.

Word lists are `.txt` files with one `word<Tab>translation` pair per line, grouped into folders as categories. The app runs offline, with no account. Your word lists and progress stay in one folder on your Mac.

```
WELCOME TO VOCABDRILL!

No.    File name                                              Words  Completions
________________________________________________________________________________
1      body                                                   13     0
2      clothes                                                12     2
===================================== HOME =====================================
3      furniture                                              12     3
4      kitchen                                                13     1

Total practice time: 1 hour, 5 minutes
Enter a file name or number:
```

## Table of Contents

- [Install](#install)
  - [Requirements](#requirements)
  - [Quick install](#quick-install)
  - [Manual install](#manual-install)
  - [Update](#update)
  - [Uninstall](#uninstall)
- [Usage](#usage)
- [Documentation](#documentation)
- [Contributing](#contributing)
- [License](#license)

## Install

### Requirements

- macOS on Apple silicon (M1 or later).
- Terminal.app or iTerm2, at least 80 columns wide.

The .NET runtime is not needed: vocabdrill is a single self-contained executable.

### Quick install

Run the following command in Terminal:

```sh
curl -fsSL https://github.com/mdev-m/vocabdrill/releases/latest/download/install.sh | bash
```

The script does the following:

1. Downloads the latest release and checks its SHA-256 checksum.
2. Installs vocabdrill into `~/vocabdrill`, with 15 English–French demo word lists.
3. Links the `vocabdrill` command into `~/.local/bin`.

The script does not use `sudo` and changes nothing outside these two folders. To read it before running it, open [install.sh](install.sh).

If the script reports that `~/.local/bin` is not in your `PATH`, add it and open a new Terminal window:

```sh
echo 'export PATH="$HOME/.local/bin:$PATH"' >> ~/.zshrc
```

### Manual install

1. Download `vocabdrill-osx-arm64.tar.gz` and `SHA256SUMS` from the [latest release](https://github.com/mdev-m/vocabdrill/releases/latest).
2. In the download folder, check the archive:

   ```sh
   shasum -a 256 -c SHA256SUMS --ignore-missing
   ```

3. Unpack the archive. It contains a `vocabdrill` folder; move it where you want to keep vocabdrill, for example to your home folder.
4. Run `./vocabdrill` in that folder.

A file downloaded with a browser is quarantined by macOS. Because vocabdrill is not notarized by Apple, macOS then refuses to open it. To allow it, run the following command in the vocabdrill folder:

```sh
xattr -d com.apple.quarantine vocabdrill
```

The quick install does not need this step, because `curl` does not quarantine files.

Optional: to check that a release archive was built by this repository's GitHub workflow, use the [GitHub CLI](https://cli.github.com/):

```sh
gh attestation verify vocabdrill-osx-arm64.tar.gz --repo mdev-m/vocabdrill
```

### Update

Run the quick install command again. It replaces only the executable. Your word lists, configuration, and progress stay as they are.

### Uninstall

Delete the app folder and the command link:

```sh
rm -rf ~/vocabdrill ~/.local/bin/vocabdrill
```

This also deletes your word lists and progress. To keep them, first copy `~/vocabdrill/content` somewhere else.

## Usage

Start vocabdrill from any folder:

```sh
vocabdrill
```

1. Type a file name or number from the menu, for example `fruit`, and press Enter.
2. Press Enter to accept the suggested number of repetitions per word, or type another number from 1 to 99.
3. Type the translation of each word and press Enter.

| Key | Action |
|---|---|
| Enter on empty input | Shows the correct answer |
| `p` `p` on empty input | Reads the translation aloud |
| Esc | Ends the practice (asks first); at the menu, quits |
| ← / → | Switches menu pages when there are more than 100 files |

To add your own words, create a `.txt` file in `~/vocabdrill/content` with one pair per line, separated by a Tab:

```
a cat	un chat
a dog	un chien
```

For a guided first session, see [Getting started](docs/getting-started.md).

## Documentation

- [Getting started](docs/getting-started.md): install vocabdrill and finish your first practice.
- [User guide](docs/user-guide.md): add word lists, organize categories, choose a voice and a theme, reset progress, fix common problems.
- [Reference](docs/reference.md): word list format, configuration, themes, keys, folder layout, and messages.
- [How practice works](docs/how-it-works.md): repetitions, completions, practice time, and how progress follows your files.
- [Changelog](CHANGELOG.md)

For developers:

- [Specification](docs/spec.md): the exact behavior the code and tests implement.
- [Design decisions](docs/decisions.md): what was decided and why.

## Contributing

Questions, bug reports, and ideas are welcome in [GitHub Issues](https://github.com/mdev-m/vocabdrill/issues).

Pull requests are welcome. Every change is built test-first (red, green, refactor), uses [Conventional Commits](https://www.conventionalcommits.org/), and must pass the required CI checks. Behavior follows [the specification](docs/spec.md); a change of behavior starts with a change of the specification. The workflow is described in [CLAUDE.md](CLAUDE.md).

To build and test locally, install the .NET SDK version from [global.json](global.json), then run:

```sh
dotnet test
dotnet publish src/VocabDrill -c Release -r osx-arm64 -o publish
```

## License

[MIT](LICENSE) © 2026 mdev-m
