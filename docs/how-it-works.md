# How practice works

This page explains the ideas behind a vocabdrill practice: why words repeat, what a completion means, how time is counted, how progress stays with your files, and how Smart mode decides which words you need.

## Two modes

Simple mode drills one word list at a time, and its measure of progress is the list: how many times you completed it. That works well while you learn a list, but it hides the few words of a known list that you still get wrong.

Smart mode measures each word instead. It records every answer, shows how well you know each list as a success rate, and can build a practice from words of all your lists: the weakest, the ones you have not seen for a while, the new ones. Simple mode stays exactly as it was in vocabdrill 1.x, and you can use both: `"Mode": "Both"` asks at every start.

## Learning by typing

vocabdrill asks you to type each translation instead of choosing it or flipping a card. Typing makes you recall the word, spell it, and write its accents, which is closer to using the language than recognizing a word you see. That is also why accents count as part of the answer while capital letters and extra spaces don't: `pêche` and `peche` are different words, `Pêche` and `pêche` are not.

## Repetitions

Before a practice you choose the repetitions per word, `R`. Each correct answer moves a word one step closer to `R`; when it reaches `R`, the word leaves the practice. A wrong or skipped answer does not move it back, but the word stays until you get it right `R` times.

Words are picked at random from those still in the practice, and the same word is never shown twice in a row while others remain. So the words you already know drop out first, and the practice ends with the ones you found hard.

When you answer `n` to `Shuffle the words? (Y/n)`, the words follow the file instead, and a missed word comes back at once until you get it right. Every pass through the file then moves each word one step, so the practice takes exactly `R` passes. This suits lists whose order carries meaning, such as a verb's conjugation, where recalling the forms in sequence is the goal.

A higher `R` makes a longer practice and fixes the words more firmly. A value from 3 to 5 suits most lists.

## Completions

A completion means you worked through the whole list once: every word was shown at least once. Finishing a practice always counts. Ending it early with Esc counts too, but only if every word had already appeared.

The Completions column is a simple measure of how well you know a list. When it reaches `FileCompletionsForSuccess` (3 by default), the row turns the Success color, and the list counts as mastered. You can keep practicing it, or move it to `content/Archive/`.

## Practice time

The timer starts when the first word appears and stops when the practice ends. If you don't press a key for 1 minute, the time after your last key press does not count, so a break or an interruption does not inflate your practice time. The timer resumes with your next key press.

Each practice adds its time to the three lines under the menu: today, this week, and the total. All three include archived and deleted lists, so the total is the time you spent with vocabdrill overall.

Today and this week follow your computer's clock: today starts again from 0 after 23:59, and the week runs from Monday to Sunday, starting again from 0 after Sunday 23:59. A practice counts for the day it ends, so a practice that runs past midnight counts for the new day. Today and this week are added up from the days kept for each word list, described below; time saved by vocabdrill 1.9 or earlier counts only in the total.

Smart mode keeps the time of each practice in its database and never writes `statistics.json`. Its menu and statistics screen add both together, so the time you practiced before 2.0, or in Simple mode, is part of the total. Simple mode does not read the database, so its times show only Simple mode practices.

vocabdrill keeps the practice time of each day, per word list. The statistics screen (`-s` at the menu) adds these up over all lists, including archived and deleted ones, and shows one line per day with practice. Time saved before vocabdrill kept days, by version 1.9 or earlier, has no day: it is shown as one `Earlier` line at the end, so the lines add up to the total.

## Success rate

In Smart mode every answer counts for its word on the day you give it: correct, or wrong, and an empty answer is wrong. The success rate of a word is the share of correct answers over the last 30 days on which you practiced it. Old mistakes therefore fade as you keep practicing, without a formula that depends on the calendar: a word you practiced on 30 days since your early mistakes is judged only by those 30 days.

A word you have never answered has a rate of 0 %, and so does a word you have never answered correctly in those days. Both count as new: you do not know them yet. A word whose rate reaches `SuccessRateForSuccess` (80 % by default) counts as known. The rate of a list is the average of its words, so one well-known list can still show 85 % while a few of its words sit at 0 %.

The Reps column shows the repetitions of a list, which the average hides: the smallest number of correct answers among the words of the list, counted over all your practices in Smart mode. A list with 4 repetitions is one where you answered every word correctly at least 4 times, and one new word brings it back to 0. A row of the smart menu turns the Success color only when both numbers are high enough: a rate of at least `SuccessRateForSuccess` (80 %) and at least `RepetitionsForSuccess` repetitions (3).

A combined vocabulary refers to the words of your lists and does not copy them. An answer in its practice therefore counts for the word everywhere: in its own list and in every combined vocabulary that has it.

## How a new practice picks words

A new practice (`-c` in the smart menu) does not ask which lists to practice, except with its last criterion. The point is that a list you believe you know can still hold weak words, so it picks from all your lists that are not archived, or from the categories you choose, by the criterion you choose. Only the last criterion, Chosen vocabularies, takes the lists you name, the same number of words from each, in random order: the weakest words already have a criterion of their own.

The default, Recommended, mixes four groups: 40 % of the words are the weakest, 30 % are the ones not practiced for the longest time, 20 % are new, and 10 % are known words, picked at random so that they stay fresh. When a group runs short, for example when you have no new words left, the other groups fill the places. New words have a criterion of their own and are kept out of the weakest and least practiced ones, so a long list you have never opened does not flood every practice.

Two words with the same translation, such as `the summer` and `summer` both answered `l'été`, would make you type the same answer twice, so only the first one is taken.

## Combined vocabularies

A new practice you liked can be saved as a combined vocabulary. It holds references to the words of your lists, not copies, so every word keeps one history: an answer in the combined vocabulary improves the word in its own list, and a typo you fix in the file is fixed in the combined vocabulary too. Its name tells where its words come from, such as `fruit and rooms Combined 1`.

## Word lists stay the source

In Smart mode the words also live in a database, but your `.txt` files stay the source: each time the smart menu is shown, vocabdrill reads them and updates the database. So you keep editing plain text, by hand or with any tool, and both modes see the same words.

A word is recognized by its content, without an ID of its own. When you change only the original or only the translation, the word is the same word and keeps its answers. When you change both at once, it is a new word, because nothing tells vocabdrill it is the old one. A word you delete is hidden but keeps its answers, and returns with them when you add it back.

Moving a file into `content/Archive/` archives its list in both modes. A file that breaks after an edit keeps the words of its last good read in Smart mode, so a typo never loses your statistics.

## How progress stays with a file

Progress is not stored by file name. The first time a file appears in the menu, vocabdrill writes an ID line such as `# vocabdrill-id: 7f3a9c2e` into it, and stores the completions and time under that ID. As a result:

- you can rename a file, move it to another category, or add and fix words, and keep its progress;
- a copy of a file starts its own progress, because vocabdrill gives the copy a new ID;
- deleting the ID line is a way to start a file from zero.

Progress is saved when a practice ends, by finishing, by Esc, by Control-C, or by closing the window. If vocabdrill is stopped abruptly, the progress file is never left half-written.

Smart mode uses the same ID: a list keeps its success rate when you rename or move the file. Its answers are saved one by one, as you give them, so they are kept even when a practice is cut short; the practice time is saved when the practice ends, as in Simple mode. Control-C or closing the window during a new practice keeps the answers and the time, but does not save the practice as a combined vocabulary.

## What the voice reads

Usually you see a word in your language and type it in the language you learn, so the voice reads the translation. Some lists turn this around: the phrase you study is the original, and you type something about it, such as the link sound in `Vous avez`. A list says this itself with a `# vocabdrill-speak: original` line, because one folder can hold both kinds of list. The line is a comment, so older versions of vocabdrill read the file as before. Hints in parentheses are often in another language, and a French voice would mispronounce them, so they are never read aloud.

## Recordings before the voice

A synthetic voice cannot replace a real speaker when the point is the sound itself, such as the spellings of one sound in French (`gobez`, `boulanger`, `j'aurai`). A word can therefore name a recording, and vocabdrill plays it instead of the voice. The recording is per word, not per list, so one list can mix recorded and spoken words; when a file is missing, the voice takes over, so a list never stops working because a recording was lost. A recording is a file name next to the list rather than a path, so the list and its recordings move together. WAV is played by tools built into both macOS and Windows and keeps the quality of the source; the price is size, about 44 KB per second, which is small for single words.

## Listening instead of typing

Typing a word teaches its spelling. To remember how a word sounds, typing only slows you down, so a list can say `# vocabdrill-type: pronunciation`, and its words are practiced by listening. There is no wrong answer: a word you heard is a word practiced. Its success rate is therefore 100 % after the first time, and a new practice picks such words by how often and how long ago you heard them. The type belongs to the file and not to equal text on both sides, because a translation can look like its original, as `table` does.

A new sound stops the one still playing: going through words quickly, you always hear the word on screen.

## Everything in one folder

vocabdrill has no account or server. Your lists, settings, and progress are files in one folder, next to the executable. You can back them up, sync them, and edit your lists and settings with any tool, and moving the folder moves everything.

Smart mode keeps its progress in one database file in that folder, `.vocabdrill/vocabdrill.db`. A database suits it: it keeps the answers of every word for every day, and finds the words a new practice needs. It is SQLite, built into vocabdrill, so nothing is installed and no internet connection is needed. Its statistics and combined vocabularies exist only there, so vocabdrill copies it once a day into `.vocabdrill/backups/` and keeps the 5 newest copies. When the database is damaged, vocabdrill sets it aside and continues with the newest good copy, so at worst you lose the answers since that copy.
