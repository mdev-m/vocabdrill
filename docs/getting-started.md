# Getting started

In this tutorial you install vocabdrill, practice the demo list of fruit in French, try Smart mode, and add a word list of your own. It takes about fifteen minutes.

You need a Mac with Apple silicon (M1 or later) and Terminal.app or iTerm2, or a Windows 11 computer with Windows Terminal.

## Install vocabdrill

On macOS:

1. Open Terminal.
2. Run the install command:

   ```sh
   curl -fsSL https://github.com/mdev-m/vocabdrill/releases/latest/download/install.sh | bash
   ```

3. If the output asks you to add `~/.local/bin` to your `PATH`, run the command it shows, then open a new Terminal window.

vocabdrill is now in `~/vocabdrill`, with demo word lists for English speakers learning French.

On Windows:

1. Open Windows Terminal. Its default tab is PowerShell.
2. Run the install command:

   ```powershell
   irm https://github.com/mdev-m/vocabdrill/releases/latest/download/install.ps1 | iex
   ```

3. If the output says that no voice was found for `fr_FR`, vocabdrill will not read words aloud until you add a French voice in **Settings > Time & language > Speech > Add voices**, and only if Windows makes it available to System.Speech; see [Choose a voice](user-guide.md#choose-a-voice). You can do this later; the tutorial works without a voice.

vocabdrill is now in `%USERPROFILE%\vocabdrill`, with the same demo word lists. In this tutorial, read `~/vocabdrill` as `%USERPROFILE%\vocabdrill`.

## Open the menu

1. Make the terminal window at least 80 columns wide.
2. Start vocabdrill:

   ```sh
   vocabdrill
   ```

   vocabdrill asks which mode to use:

   ```
   WELCOME TO VOCABDRILL!

   1. Simple
   2. Smart

   Enter a mode number:
   ```

3. Type `1` and press Enter to open the menu of Simple mode. You will try Smart mode later.

The menu lists every word list with its number, the number of words, and how many times you completed it. Lists in a folder are grouped under the folder name, such as `HOME` and `NATURE`. Part of the menu looks like this:

```
No.    File name                                              Words  Completions
________________________________________________________________________________
1      body                                                   13     0
...
==================================== NATURE ====================================
11     farm animals                                           13     0
12     fruit                                                  13     0
```

## Practice the fruit list

1. At `Enter a file name or number:`, type `fruit` and press Enter. Typing its number, `12`, works too.
2. At `Enter repetitions per word (5):`, press Enter.

   Each word now has to be answered correctly 5 times before it leaves the practice.

   At `Shuffle the words? (Y/n)`, press Enter: the words come in random order.

3. vocabdrill lists every word of `fruit` with its translation under a `VOCABULARY` line, then shows an English word, for example `an apple`. Type `une pomme` and press Enter. vocabdrill shows:

   ```
   an apple
   Enter the translation: une pomme
   Great!
   ```

   Capital letters and extra spaces do not matter, but accents do: `peche` is not `pêche`.

4. Answer a word wrong on purpose. vocabdrill shows `Wrong.` in red, followed by the correct answer:

   ```
   a peach
   Enter the translation: une peche
   Wrong. The correct answer is: une pêche
   ```

5. When you don't know a word, press Enter without typing. vocabdrill shows the answer, and the word comes back later.
6. Type `pp` before answering. vocabdrill reads the translation aloud in French.
7. Keep answering until every word is done. vocabdrill then shows `CONGRATULATIONS!!!` and your practice time.
8. Press any key to return to the menu.

The `fruit` row now shows `1` under Completions, and the practice time lines for today, this week, and the total have grown. After 3 completions, the row turns green, the Success color of the default theme.

## Stop a practice early

1. Start another practice, for example `body`.
2. Press Esc. vocabdrill asks `End this session? (y/n)`.
3. Press `y`.

vocabdrill saves the time you practiced and returns to the menu. The practice counts as a completion only if every word of the list was shown at least once.

## Try Smart mode

Smart mode records every answer and shows how well you know each list.

1. At the menu, press Esc. vocabdrill returns to the mode screen.
2. Type `2` and press Enter. The smart menu lists the same word lists, now as vocabularies with a success rate and repetitions. Categories are numbered:

   ```
   No.    Vocabulary                              Words  Rate  Reps  Last practiced
   ________________________________________________________________________________
   1      body                                    13     0%    0
   ...
   ================================== 2. NATURE ===================================
   11     farm animals                            13     0%    0
   12     fruit                                   13     0%    0
   ```

   Every row shows `0%` and 0 repetitions: Smart mode counts only the answers you give in Smart mode. The practice time lines include the time you just practiced.

3. Type `fruit` and press Enter, then press Enter at the two questions, as before.
4. Answer a few words, some right and some wrong, then press Esc and `y`.

   The `fruit` row now shows a percent under Rate, the share of your answers that were correct, and today's date under Last practiced. Reps stays at 0 until you have answered every word of the list correctly at least once.

## Practice the words you need most

1. At `Enter a vocabulary name or number, or command:`, type `-c` and press Enter. vocabdrill lists seven ways to pick words below the smart menu.
2. At `Enter a criterion number (1):`, press Enter for `Recommended`: a mix of weak, long unpracticed, new, and well-known words. Then press Enter at `Enter category numbers (all):` to pick from all lists.
3. At `Enter the number of words (20):`, type `5` and press Enter.
4. At `Enter repetitions per word (5):`, type `1` and press Enter, then press Enter at `Shuffle the words? (Y/n)`.
5. Answer the five words. After your practice time, vocabdrill asks `Save this vocabulary? (y/n)`. Press `y`, then any key.

   The smart menu now ends with a `3. COMBINED` line. Your saved practice is in this category, which is collapsed.

6. Type `-t 3` and press Enter. The category opens and shows your combined vocabulary, named after the lists its words come from, for example `fruit and body Combined 1`. You can practice it like any other vocabulary.

To leave, press Esc at the smart menu to return to the mode screen, then Esc and `y` to quit.

## Add your own word list

Start vocabdrill again, choose a mode, and keep it open at the menu.

1. Create a file `colors.txt` in `~/vocabdrill/content`, and write each pair on its own line, with a Tab between the English word and the French translation:

   ```
   red	rouge
   blue	bleu
   green	vert
   ```

   Use a plain-text editor, and save the file as UTF-8. TextEdit works after you choose **Format > Make Plain Text**.

2. Go back to vocabdrill and press Control-R (or F5). The menu is shown again, and `colors` is in it.

## Next steps

- [User guide](user-guide.md): choose a mode, organize lists into categories, archive finished lists, practice another language, choose a voice and a theme.
- [How practice works](how-it-works.md): how the success rate is computed and how a new practice picks words.
- [Reference](reference.md): the full word list format, all settings, and all keys.
