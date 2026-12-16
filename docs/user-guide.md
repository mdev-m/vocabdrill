# User guide

Each section below shows how to do one task. For the exact rules behind them, see the [Reference](reference.md).

All paths are relative to the vocabdrill folder: after a [quick install](../README.md#quick-install), `~/vocabdrill` on macOS and `%USERPROFILE%\vocabdrill` on Windows.

- [Add a word list](#add-a-word-list)
- [Add notes and tips to a word list](#add-notes-and-tips-to-a-word-list)
- [Show tips without asking](#show-tips-without-asking)
- [Organize word lists into categories](#organize-word-lists-into-categories)
- [Archive a word list](#archive-a-word-list)
- [Practice another language](#practice-another-language)
- [Choose a voice](#choose-a-voice)
- [Hear each word as it appears](#hear-each-word-as-it-appears)
- [Hear each word after you answer](#hear-each-word-after-you-answer)
- [Hear the original instead of the translation](#hear-the-original-instead-of-the-translation)
- [Use recordings of a speaker](#use-recordings-of-a-speaker)
- [Practice words in file order](#practice-words-in-file-order)
- [Hide the word list before a practice](#hide-the-word-list-before-a-practice)
- [Change the theme](#change-the-theme)
- [Create your own theme](#create-your-own-theme)
- [Change the default number of repetitions](#change-the-default-number-of-repetitions)
- [Reset progress](#reset-progress)
- [Move vocabdrill to another folder or computer](#move-vocabdrill-to-another-folder-or-computer)
- [Fix common problems](#fix-common-problems)

## Add a word list

1. Create a text file with the `.txt` extension in `content/`, for example `content/colors.txt`.
2. Write one exercise per line: the original, a Tab, and the translation.

   ```
   # Colors, lesson 1
   red	rouge
   dark blue	bleu foncé
   ```

   Lines that start with `#` are comments, and blank lines are skipped.

3. Save the file as plain text in UTF-8.

The file name, without `.txt`, is the name shown in the menu. The menu reads `content/` every time it is shown, so you can add files while vocabdrill is running: press F5 or Control-R at the menu to show them. On a Mac keyboard F5 is fn-F5, unless the function keys are set as standard function keys in System Settings > Keyboard.

vocabdrill adds a line such as `# vocabdrill-id: 7f3a9c2e` at the top of each file. Keep it: it links your progress to the file, even after you rename or move it.

## Add notes and tips to a word list

Put text between two `----` lines. Above the first word it is a note for the whole list, shown once when the practice starts. Below a word it is that word's tip: a hint you see only when you ask for it.

```
----
French nouns are masculine (un) or feminine (une).
----
a cat	un chat
a window	une fenêtre
----
Window in a house
----
```

During the practice, when `a window` appears, type `tt` before answering: the tip `Window in a house` appears under the word, and you can answer. If you answer without `tt`, the tip appears in the same place right after you press Enter, so you see the hint together with the result. Notes appear in a contrasting color, tips in muted italics; neither is spoken or checked. If vocabdrill shows `Notes are not closed: "----" on line N has no closing "----".`, add the missing `----` below the notes that start on line `N`. See [Notes and tips](reference.md#notes-and-tips) for all rules.

## Show tips without asking

To see each word's tip as soon as the word appears:

1. In `configuration/config.json`, set `"AutoTips": true`.
2. Restart vocabdrill.

`tt` is then not needed. Set `"AutoTips": false`, or remove the line, to go back to tips on request.

## Organize word lists into categories

Each folder directly inside `content/` is a category. The menu shows its files under a line with the folder name in capital letters. For example, with these files:

```
content/
  greetings.txt
  French/
    verbs.txt
    food/
      fruit.txt
```

Files in deeper folders, such as `French/food/fruit.txt`, belong to the top-level category, here `FRENCH`. Files directly in `content/` come first, without a category.

A folder without word lists is not shown.

## Archive a word list

Move the file into `content/Archive/`. Files in `Archive/` are not shown in the menu, and their progress is kept. To bring a file back, move it out of `Archive/`.

## Practice another language

1. Open `configuration/config.json`.
2. Set `TargetLanguage` to the language of your translations, for example `de_DE` for German or `es_ES` for Spanish.
3. Set `Voice` to `""`, or to a voice for that language (see [Choose a voice](#choose-a-voice)).
4. Create word lists with translations in that language.

`TargetLanguage` is used only to pick a voice. Word lists can be in any language.

## Choose a voice

On macOS:

1. List the voices installed on your Mac:

   ```sh
   say -v '?'
   ```

   Each line shows a voice name and its language:

   ```
   Amélie (French (Canada)) fr_CA    # Bonjour! Je m’appelle Amélie.
   Thomas              fr_FR    # Bonjour, je m’appelle Thomas.
   ```

2. Copy the voice name exactly as listed, with everything before the language code, for example `Amélie (French (Canada))` or `Thomas`.
3. In `configuration/config.json`, set `Voice` to that name:

   ```json
   "Voice": "Amélie (French (Canada))"
   ```

4. Restart vocabdrill.

With `"Voice": ""`, vocabdrill uses the first listed voice for `TargetLanguage`.

To install more voices, open **System Settings > Accessibility > Spoken Content**, click the info button next to **System voice**, and download the voices you want.

On Windows:

1. List the installed voices in Windows PowerShell, the default tab of Windows Terminal:

   ```powershell
   Add-Type -AssemblyName System.Speech; (New-Object System.Speech.Synthesis.SpeechSynthesizer).GetInstalledVoices().VoiceInfo | Select-Object Name, Culture
   ```

   Each line shows a voice name and its language; vocabdrill writes the language as `fr_FR` for `fr-FR`:

   ```
   Name                       Culture
   ----                       -------
   Microsoft Hortense Desktop fr-FR
   Microsoft Zira Desktop     en-US
   ```

2. Copy the voice name exactly as listed, for example `Microsoft Hortense Desktop`.
3. In `configuration\config.json`, set `Voice` to that name, and restart vocabdrill.

To install more voices, open **Settings > Time & language > Speech > Add voices**. vocabdrill sees only the voices in the list above; a voice added in Settings that does not appear there cannot be used yet.

## Hear each word as it appears

To practice spelling from sound, let vocabdrill speak the translation as soon as a word appears, then type what you hear:

1. In `configuration/config.json`, set `AutoPlay` to `true`:

   ```json
   "Voice": "",
   "AutoPlay": true
   ```

   If your file has no `AutoPlay` line, start vocabdrill once: it adds the line with `false`. Keep `PlayAtStart` at `true`, its default.

2. Restart vocabdrill.

After a wrong or empty answer, read the correct answer, then press Enter or Space for the next word.

Set `"AutoPlay": false`, or remove the line, to go back to recalling words without hearing them first. `pp` works in both modes.

## Hear each word after you answer

To recall the spelling first and then hear how the word sounds, let vocabdrill speak the translation after each answer instead of when the word appears:

1. In `configuration/config.json`, set `AutoPlay` to `true` and `PlayAtStart` to `false`:

   ```json
   "AutoPlay": true,
   "PlayAtStart": false,
   ```

   If your file has no `PlayAtStart` line, start vocabdrill once: it adds the line with `true`.

2. Restart vocabdrill.

The translation is spoken right after `Great!` or the correct answer, whether your answer was right, wrong, or empty. Set `"PlayAtStart": true` to hear words as they appear again. Without `AutoPlay`, `PlayAtStart` changes nothing.

## Hear the original instead of the translation

In some lists the original is the word to hear, for example a French phrase whose link sound you type:

```
# vocabdrill-speak: original
Vous avez (you have)	z
Mon avis (my opinion)	n
```

Add the line `# vocabdrill-speak: original` above the first word. `pp` and `AutoPlay` then read `Vous avez` and `Mon avis`: text in parentheses is never read aloud, so keep hints in another language there. Other lists keep reading the translation. If the file has a `# vocabdrill-id` line, keep it as the first line. See [Spoken side](reference.md#spoken-side).

## Use recordings of a speaker

When a word must be heard as a real speaker says it, for example in a list on the spellings of one sound, give it a recording:

1. Create a folder for the list inside a category, for example `content/Pronunciation/sound-e/`, and put the list there: `sound-e.txt`.
2. Convert each recording to WAV, mono, 16-bit, 22,050 Hz, and put it next to the list. On macOS, `afconvert` does this:

   ```bash
   afconvert -f WAVE -d LEI16@22050 -c 1 gobez.m4a gobez.wav
   ```

3. Above each word, add a line with the name of its recording:

   ```
   # vocabdrill-audio: gobez.wav
   Vous gob[é] (you swallow)	vous gobez
   # vocabdrill-audio: boulanger.wav
   Un boulang[é] (a baker)	un boulanger
   ```

`pp` and `AutoPlay` now play the recordings, also without a voice. Words without a line, or whose file is missing, are read by the voice as before. Move or archive the folder as a whole, so the recordings stay next to the list. See [Recordings](reference.md#recordings).

## Practice words in file order

Some lists are easier to learn in sequence, for example the conjugation of être, avoir, or aller in the order je, tu, il, nous, vous, ils:

1. Select the file and enter the repetitions as usual.
2. At `Shuffle the words? (Y/n)`, press `n`.

The words follow the file from top to bottom. A word you answer wrongly or leave empty is shown again until you get it right, then the next word follows. After the last word the list starts again from the top, until every word is answered correctly the chosen number of times.

Press Enter at the question to keep the random order. The question is asked before every practice.

## Hide the word list before a practice

When a practice starts, vocabdrill first shows every word of the list with its translation under a `VOCABULARY` line, then the first word. To start with the first word right away:

1. In `configuration/config.json`, set `"DisplayVocabularyOnStart": false`.
2. Restart vocabdrill.

## Change the theme

1. In `configuration/config.json`, set `Theme` to one of the built-in themes: `Dark` (the default), `Light`, `Blue`, `SolarizedDark`, `Nord`, `Gruvbox`, `Dracula`, `Monokai`, `Latte`, or `Paper`. `Latte` and `Paper` are soft light themes: `Latte` has a cool gray-blue background, `Paper` looks like a book page.
2. Restart vocabdrill.

Theme names are case-sensitive. Every built-in theme has its file in `configuration/themes/` after the first start.

## Create your own theme

1. Create a file in `configuration/themes/`, for example `configuration/themes/Ocean.json`:

   ```json
   {
     "Background": "#0B2239",
     "Text": "#E6F1FF",
     "Success": "#5FD38D",
     "Error": "#FF7A7A",
     "Notes": "#FFD866"
   }
   ```

   Each color is `#RRGGBB`. Create a custom theme rather than editing a built-in one: a built-in theme file is recreated at every start when it is missing or invalid, whichever theme is selected. Success is used for correct answers and for lists you have mastered; Error is used for wrong answers; Notes is used for notes and is optional (without it, notes use Text).

2. In `configuration/config.json`, set `"Theme": "Ocean"`.
3. Restart vocabdrill.

If the file has an error, vocabdrill uses the Dark theme and shows `Theme file Ocean.json is invalid. Using Dark.` above the menu.

## Change the default number of repetitions

In `configuration/config.json`, set `WordRepetitionsAmount` to a number from 1 to 99. It is the number suggested at `Enter repetitions per word`; you can still type another number before each practice.

To change after how many completions a list is shown in the Success color, set `FileCompletionsForSuccess` to a number from 1 to 99.

## See your practice time by day

At `Enter a file name or number:`, type `-s` (or `-statistics`) and press Enter. The statistics screen lists every day you practiced, newest first, with its weekday, so you can see your rhythm: an hour every weekday, or three hours on Saturday. Press → and ← to see older days, 30 per page, and Esc or Enter to return to the menu.

## Reset progress

To reset all progress, quit vocabdrill and delete `.vocabdrill/statistics.json`:

```sh
rm ~/vocabdrill/.vocabdrill/statistics.json
```

To reset one word list, delete its `# vocabdrill-id:` line. vocabdrill then treats it as a new file and gives it a new ID.

## Move vocabdrill to another folder or computer

Copy the whole vocabdrill folder, including the `.vocabdrill` folder (hidden on macOS). vocabdrill finds everything relative to its own location. The folder works the same on macOS and Windows, apart from the executable: copy word lists, `configuration`, and `.vocabdrill` into a vocabdrill folder installed on the other system.

If you installed with the install script, `~/.local/bin/vocabdrill` still points to the old folder. Link it again:

```sh
ln -sf NEW_FOLDER/vocabdrill ~/.local/bin/vocabdrill
```

Replace `NEW_FOLDER` with the full path of the new folder. On Windows, the install script added `%USERPROFILE%\vocabdrill` to your `PATH`; run `.\vocabdrill.exe` in the new folder, or add the new folder to your `PATH` in **Settings > System > About > Advanced system settings > Environment Variables**.

## Fix common problems

### `zsh: command not found: vocabdrill`

`~/.local/bin` is not in your `PATH`. Run `echo 'export PATH="$HOME/.local/bin:$PATH"' >> ~/.zshrc` and open a new Terminal window.

### `vocabdrill : The term 'vocabdrill' is not recognized` on Windows

The PowerShell window was opened before the install. Open a new tab or window. If the message stays, run the install command again: it adds `%USERPROFILE%\vocabdrill` to your user `PATH`.

### `vocabdrill install: vocabdrill is running.` on Windows

A running `vocabdrill.exe` cannot be replaced. Quit vocabdrill in every window, then run the install command again.

### macOS says "vocabdrill" cannot be opened because Apple cannot check it for malicious software

The file was downloaded with a browser. In the vocabdrill folder, run `xattr -d com.apple.quarantine vocabdrill`.

### `The config file is invalid. Would you like to restore the default? (y/n)`

`configuration/config.json` is missing or has an error. Press `y` to write the default settings, or `n` to quit and fix the file. The rules for each setting are in the [Reference](reference.md#configuration).

### `Please widen the window to at least 80 columns.`

Make the terminal window wider. The message disappears the next time the menu is shown.

### `Voice is unavailable: no voice found for NAME.`

`NAME` is the `Voice` setting, or `TargetLanguage` when `Voice` is empty.

- If `NAME` is a voice name, it does not match an installed voice. Copy the full name from the list of voices; see [Choose a voice](#choose-a-voice).
- If `NAME` is a language code such as `fr_FR`, no voice for that language is installed. Install one, see [Choose a voice](#choose-a-voice), or set `Voice` to an installed voice.
- On Windows, a voice added in Settings may still be missing from the list that vocabdrill reads; see [Choose a voice](#choose-a-voice).

### `Invalid file structure on line N. Each line must be: original<Tab>translation.`

Line `N` of the file does not have exactly two parts separated by a Tab: an original and a translation. Some editors replace Tabs with spaces; check that the separator is a real Tab.

### `The file must be UTF-8 encoded.`

Save the file again as UTF-8.
