# vocabdrill

[![CI](https://github.com/mdev-m/vocabdrill/actions/workflows/ci.yml/badge.svg?event=pull_request)](https://github.com/mdev-m/vocabdrill/actions/workflows/ci.yml?query=event%3Apull_request)
[![Release](https://img.shields.io/github/v/release/mdev-m/vocabdrill)](https://github.com/mdev-m/vocabdrill/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

Memorize foreign words and phrases in the terminal on macOS or Windows by typing their translations until they stick.

vocabdrill drills words and phrases from your own plain-text word lists. It shows a word, you type the translation, and it tells you right away whether you got it. Each word repeats until you answer it correctly a set number of times. The menu tracks how often you finished each list and how much time you practiced, and it can read each translation aloud with a voice of your system, on request, as soon as a word appears, or after you answer; a list can ask for its originals to be read instead, or give words recordings of a real speaker.

Word lists are `.txt` files with one `word<Tab>translation` pair per line, grouped into folders as categories. Notes between `----` lines add theory for a list or a tip for a word, which you show with `tt` when you need a hint, or see after you answer. The app runs offline, with no account. Your word lists and progress stay in one folder on your computer.

The start of the menu with the demo word lists looks like this:

```
WELCOME TO VOCABDRILL!

No.    File name                                              Words  Completions
________________________________________________________________________________
1      body                                                   13     0
2      clothes                                                12     2
3      family                                                 13     0
4      people                                                 12     1
5      school                                                 13     3
===================================== HOME =====================================
6      bathroom                                               11     0
7      furniture                                              12     1
...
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

- macOS on Apple silicon (M1 or later), with Terminal.app or iTerm2; or Windows 11 (x64, or Arm through x64 emulation), with Windows Terminal.
- A terminal window at least 80 columns wide.

The .NET runtime is not needed: vocabdrill is a single self-contained executable.

### Quick install

On macOS, run the following command in Terminal:

```sh
curl -fsSL https://github.com/mdev-m/vocabdrill/releases/latest/download/install.sh | bash
```

The script does the following:

1. Downloads the latest release and checks its SHA-256 checksum.
2. Installs vocabdrill into `~/vocabdrill`. On a first install, it also adds 15 English–French demo word lists and a configuration for French.
3. Links the `vocabdrill` command into `~/.local/bin`.

The script does not use `sudo` and changes nothing outside these two folders. To read it before running it, download [install.sh](https://github.com/mdev-m/vocabdrill/releases/latest/download/install.sh) from the latest release.

If the script reports that `~/.local/bin` is not in your `PATH`, add it and open a new Terminal window:

```sh
echo 'export PATH="$HOME/.local/bin:$PATH"' >> ~/.zshrc
```

On Windows, run the following command in PowerShell, in Windows Terminal:

```powershell
irm https://github.com/mdev-m/vocabdrill/releases/latest/download/install.ps1 | iex
```

The script does the following:

1. Downloads the latest release and checks its SHA-256 checksum.
2. Installs vocabdrill into `%USERPROFILE%\vocabdrill`. On a first install, it also adds the same demo word lists and configuration as on macOS.
3. Adds `%USERPROFILE%\vocabdrill` to your user `PATH`, so `vocabdrill` runs from any folder. In PowerShell windows that were already open, open a new tab first.
4. Checks that a voice for the configured language is installed. If none is, it tells you where to add one: **Settings > Time & language > Speech > Add voices**. vocabdrill can use only the voices that System.Speech lists, and some voices added in Settings are not among them; see [Choose a voice](docs/user-guide.md#choose-a-voice). vocabdrill works without a voice; it just does not speak.

The script does not need administrator rights and changes nothing outside the vocabdrill folder and your user `PATH`. To read it before running it, download [install.ps1](https://github.com/mdev-m/vocabdrill/releases/latest/download/install.ps1) from the latest release.

### Manual install

On macOS:

1. Download `vocabdrill-osx-arm64.tar.gz` and `SHA256SUMS` from the [latest release](https://github.com/mdev-m/vocabdrill/releases/latest).
2. In the download folder, check the archive:

   ```sh
   shasum -a 256 -c SHA256SUMS --ignore-missing
   ```

3. Unpack the archive. It contains a `vocabdrill` folder; move it where you want to keep vocabdrill, for example to your home folder.
4. If you downloaded the archive with a browser, allow macOS to open vocabdrill. In the vocabdrill folder, run the following command:

   ```sh
   xattr -d com.apple.quarantine vocabdrill
   ```

   macOS quarantines files downloaded with a browser and refuses to open them, because vocabdrill is not notarized by Apple. The quick install does not need this step, because `curl` does not quarantine files.

5. Run `./vocabdrill` in the vocabdrill folder.

On Windows:

1. Download `vocabdrill-win-x64.zip` and `SHA256SUMS` from the [latest release](https://github.com/mdev-m/vocabdrill/releases/latest).
2. In PowerShell, in the download folder, print the checksum of the archive and compare it with the line for `vocabdrill-win-x64.zip` in `SHA256SUMS`:

   ```powershell
   (Get-FileHash vocabdrill-win-x64.zip).Hash.ToLower()
   ```

3. Unpack the archive. It contains a `vocabdrill` folder; move it where you want to keep vocabdrill, for example to your user folder.
4. Run `.\vocabdrill.exe` in the vocabdrill folder. vocabdrill is not code-signed, so when you start a file downloaded with a browser, Windows SmartScreen may warn you: click **More info**, then **Run anyway**. The quick install does not need this step, because files downloaded by PowerShell are not marked as downloaded.

Optional: to check that a release archive was built by this repository's GitHub workflow, use the [GitHub CLI](https://cli.github.com/):

```sh
gh attestation verify vocabdrill-osx-arm64.tar.gz --repo mdev-m/vocabdrill
gh attestation verify vocabdrill-win-x64.zip --repo mdev-m/vocabdrill
```

### Update

Run the quick install command again. It replaces the executable and the license file. Your word lists, configuration, and progress stay as they are. At its next start, vocabdrill adds settings introduced by the new version to your configuration, with their default values. On Windows, quit vocabdrill first: a running `vocabdrill.exe` cannot be replaced, and the script tells you so.

### Uninstall

On macOS, delete the app folder and the command link:

```sh
rm -rf ~/vocabdrill ~/.local/bin/vocabdrill
```

On Windows, delete the app folder and remove it from your user `PATH` in PowerShell:

```powershell
Remove-Item -Recurse -Force "$env:USERPROFILE\vocabdrill"
$key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey('Environment')
$path = $key.GetValue('Path', '', 'DoNotExpandEnvironmentNames') -split ';' -ne "$env:USERPROFILE\vocabdrill" -join ';'
$key.SetValue('Path', $path, 'ExpandString'); $key.Close()
```

This also deletes your word lists, settings, and progress. To keep them, first copy the folders `content`, `configuration`, and `.vocabdrill` from the vocabdrill folder somewhere else.

## Usage

Start vocabdrill from any folder:

```sh
vocabdrill
```

1. Type a file name or number from the menu, for example `fruit`, and press Enter.
2. Press Enter to accept the suggested number of repetitions per word, or type another number from 1 to 99.
3. Press Enter to shuffle the words, or `n` to practice them in the order of the file.
4. Type the translation of each word and press Enter.

| Key | Action |
|---|---|
| Enter on empty input | Shows the correct answer |
| `p` `p` on empty input | Reads the translation aloud, or the original in a list with `# vocabdrill-speak: original`; plays the word's recording instead when it has one and the file exists |
| Esc | Asks whether to end the practice; at the menu, asks whether to quit |
| ← / → | Switches menu pages when there are more than 100 files |
| F5 or Control-R | At the menu, shows word lists added while vocabdrill is running |
| `-s` and Enter | At the menu, shows your practice time day by day; Esc or Enter returns |

To add your own words, create a `.txt` file in `~/vocabdrill/content` (on Windows, `%USERPROFILE%\vocabdrill\content`) with one pair per line, separated by a Tab:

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
dotnet publish src/VocabDrill -c Release -r win-x64 -o publish-win
```

## License

[MIT](LICENSE) © 2026 mdev-m
