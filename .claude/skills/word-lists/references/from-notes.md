# Mode e: words from free-form notes

Input: the user's own notes, as text or a file: lesson notes, a chat with a teacher, a list mixed with comments, words underlined in a text. Notes are not a dictionary: the vocabulary has to be found in them.

1. Read the whole input. Find the items the notes mark as vocabulary to learn: lines with a word and its translation, words in bold, quotes or lists, `word - meaning` and `word = meaning` lines, corrections (`not X but Y` → learn `Y`).
2. Ignore what is not vocabulary: dates, headings, to-dos, explanations, the user's questions. A whole sentence is an item only when the notes mark it as a phrase to learn.
3. When it is unclear what to take, show the items you found and the ones you are unsure about, and ask once before writing.
4. Items with translations → continue as in [convert.md](convert.md) from step 2. Items without → as in [from-words.md](from-words.md) from step 2.
5. Explanations in the notes that belong to one word (a gender, an irregular form, a usage tip) can become a note below its pair, as in [hints.md](hints.md), when the user wants hints.

Do not add words that are not in the notes.
