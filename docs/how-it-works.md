# How practice works

This page explains the ideas behind a vocabdrill practice: why words repeat, what a completion means, how time is counted, and how progress stays with your files.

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

vocabdrill keeps the practice time of each day, per word list. The statistics screen (`-s` at the menu) adds these up over all lists, including archived and deleted ones, and shows one line per day with practice. Time saved before vocabdrill kept days, by version 1.9 or earlier, has no day: it is shown as one `Earlier` line at the end, so the lines add up to the total.

## How progress stays with a file

Progress is not stored by file name. The first time a file appears in the menu, vocabdrill writes an ID line such as `# vocabdrill-id: 7f3a9c2e` into it, and stores the completions and time under that ID. As a result:

- you can rename a file, move it to another category, or add and fix words, and keep its progress;
- a copy of a file starts its own progress, because vocabdrill gives the copy a new ID;
- deleting the ID line is a way to start a file from zero.

Progress is saved when a practice ends, by finishing, by Esc, by Control-C, or by closing the window. If vocabdrill is stopped abruptly, the progress file is never left half-written.

## What the voice reads

Usually you see a word in your language and type it in the language you learn, so the voice reads the translation. Some lists turn this around: the phrase you study is the original, and you type something about it, such as the link sound in `Vous avez`. A list says this itself with a `# vocabdrill-speak: original` line, because one folder can hold both kinds of list. The line is a comment, so older versions of vocabdrill read the file as before. Hints in parentheses are often in another language, and a French voice would mispronounce them, so they are never read aloud.

## Recordings before the voice

A synthetic voice cannot replace a real speaker when the point is the sound itself, such as the spellings of one sound in French (`gobez`, `boulanger`, `j'aurai`). A word can therefore name a recording, and vocabdrill plays it instead of the voice. The recording is per word, not per list, so one list can mix recorded and spoken words; when a file is missing, the voice takes over, so a list never stops working because a recording was lost. A recording is a file name next to the list rather than a path, so the list and its recordings move together. WAV is played by tools built into both macOS and Windows and keeps the quality of the source; the price is size, about 44 KB per second, which is small for single words.

## Everything in one folder

vocabdrill has no account, server, or database. Your lists, settings, and progress are plain files in one folder, next to the executable. You can back them up, sync them, or edit them with any tool, and moving the folder moves everything.
