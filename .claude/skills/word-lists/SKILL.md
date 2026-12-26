---
name: word-lists
description: Create vocabdrill word lists (content .txt files with original<Tab>translation lines) and write them into the app's content folder. Use when the user wants a new word list from (a) a plain list of words to translate, (b) an existing dictionary or vocabulary export from another source to convert, (c) pages of a PDF (text or scanned) to extract words from, (d) exercises with recorded audio to cut and link to each word, (e) the user's free-form notes, (f) screenshots, photos, or scans, or (g) a course book with audio recordings; and when the user wants grammar or pronunciation hints in the notes of a list.
---

<!-- Layout follows anthropics/skills skills/skill-creator/SKILL.md, "Anatomy of a Skill" and
     "Domain organization" (Apache-2.0). Content written for vocabdrill from docs/spec.md §5.
     See .claude/THIRD_PARTY_NOTICES.md -->

# Word lists for vocabdrill

A word list is a `.txt` file in the app's `content/` folder. vocabdrill shows the **original** and the user types the **translation**, which must match exactly (accents count, case does not). The translation is in the configured `TargetLanguage` and is also what the macOS voice reads aloud, unless the file has the line `# vocabdrill-speak: original` above the first pair; then the original is read. Text in parentheses is never read aloud. A pair with a line `# vocabdrill-audio: <name>.wav` above it plays that recording instead of the voice. With the line `# vocabdrill-type: pronunciation` above the first pair the user types nothing: the word, its tip, and its sound appear, and Enter goes on (see [Pronunciation lists](references/hints.md#pronunciation-lists)). Every rule below exists so that the typed answer is unambiguous and the file opens without errors.

## Workflow

1. **Find the app folder and target language.**
   - App folder: the directory of `readlink ~/.local/bin/vocabdrill`; if there is no link, `~/vocabdrill`; if neither has `configuration/config.json`, ask the user.
   - Target language: `TargetLanguage` in `configuration/config.json` (for example `fr_FR` → French).
2. **Pick the mode and read its reference file.** Only that one; for grammar or pronunciation hints also read [references/hints.md](references/hints.md).

   | Source | Mode | Read |
   |---|---|---|
   | Words or phrases without translations | a | [references/from-words.md](references/from-words.md) |
   | Pairs with translations from another app, book, or file (CSV, Anki, Quizlet, a table, a pasted glossary) | b | [references/convert.md](references/convert.md) |
   | Pages of a PDF, text or scanned | c | [references/from-pdf.md](references/from-pdf.md) |
   | Exercises with recorded audio (one recording per word or one long recording to cut) | d | [references/recordings.md](references/recordings.md) |
| The user's own notes: lesson notes, a chat, a list mixed with comments | e | [references/from-notes.md](references/from-notes.md) |
| Screenshots, photos, or scans (image files) | f | [references/from-images.md](references/from-images.md) |
| A course book with a folder of recordings per section | g | [references/book-with-audio.md](references/book-with-audio.md) |

3. **Detect the original language** (see below) and build the raw pairs as the mode file describes.
4. **Normalize** every pair with the rules in [Pair rules](#pair-rules).
5. **Choose the category and file name** with the user (see [Where to write](#where-to-write)).
6. **Write** the file and run the check:

   ```bash
   .claude/skills/word-lists/scripts/check-list.sh "<app folder>/content/<Category>/<name>.txt"
   ```

   Fix every error it reports and run it again until it prints `OK`.
7. **Report**: the path, the number of pairs, and a short list of pairs you were unsure about (unusual meaning, regional word, a choice between synonyms), so the user can edit them.

## Language detection

The target language is fixed by the config. Detect the language of the input from articles, spelling, and diacritics (`un`/`une`/`le`/`la`, `é`, `ç`, `œ` → French; `a`/`an`/`the`, no diacritics → English).

- Input not in the target language → it is the original side; translate it into the target language.
- Input in the target language → it is the translation side. The original language is the one the user already uses: take it from the original column of the existing files in `content/` (most common language there). If `content/` has no files, ask.
- Input mixes two languages per line (modes b and c) → the side in the target language is the translation, the other side is the original.

State the detected direction in one line before writing, for example `English → French (fr_FR)`.

## Pair rules

**Translation (what the user types)**

- Exactly one answer. Pick the most common, neutral word for the meaning. No synonyms (`chat, matou`), no slashes, no parentheses, no notes, no abbreviations like `qch`, `m.`, `f.`.
- Correct spelling with all diacritics and ligatures (`été`, `garçon`, `sœur`).
- Plain ASCII apostrophe `'`, never `’`: the user types `'` and the comparison is exact.
- No final `.`, `!`, `?` (and no space before them, as French writes it): the user would have to type them exactly.

**Original (what the user sees)**

- May carry a short hint in parentheses when one word has several meanings that translate differently: `a glass (for drinking)`, `a glass (material)`. Use a hint only when the same file needs it or the meaning would otherwise be a guess.
- When the original is the target-language text to hear (reverse drills, such as `Vous avez (you have)⇥z`), write `# vocabdrill-speak: original` as a line above the first pair. Do not write a `# vocabdrill-id` line: vocabdrill adds it.
- Original strings are unique within a file. If two pairs share an original, add hints or keep one pair.

**Both sides**

- Nouns take the indefinite article when the language has one, so gender is learned with the word: `a cat` → `un chat`, `an apple` → `une pomme`. Use the plural article for plural-only nouns (`des lunettes`).
- Verbs in the infinitive: `to eat` → `manger`.
- Phrases and sentences keep sentence case; the original may keep its final punctuation.
- Lower case otherwise, except proper nouns and languages that capitalize nouns (German).
- No Tab inside a side; whitespace runs become one space.

**File**

- UTF-8 without BOM, LF line endings, one `original<Tab>translation` per line, no header.
- Do not write a `# vocabdrill-id:` line; vocabdrill adds it.
- Recordings: only in modes d and g, as `# vocabdrill-audio: <name>.wav` right above the pair, with the file in the same folder.
- Notes (theory, hints) go between two `----` lines: above the first pair for the whole file, or right below the pair they explain. Add them only when the user asks or the source has them; inside a block, lines are free text. Grammar and pronunciation hints follow [references/hints.md](references/hints.md).
- Keep the source order. 10–25 pairs per file practice well; for a longer list propose splitting it into several files in one category (`food 1`, `food 2` or by topic).

Example (English → French):

```
a head	une tête
an eye	un œil
to eat	manger
a tree	un arbre
See you tomorrow!	À demain
```

## Where to write

- Categories are the first-level folders of `content/`. List the existing ones (skip `Archive` and names starting with `.`).
- Suggest a category from the topic of the words: an existing one when it fits, otherwise a new short name in the user's language of the existing categories. Suggest a file name the same way.
- Ask once with AskUserQuestion: the suggested category first, then up to two existing ones and "No category" (file directly in `content/`); the user can type their own name through "Other". Ask the file name in the same call.
- Never overwrite. If `<name>.txt` exists, ask whether to append the new pairs (skipping originals already in the file) or use another name.

## Smart mode

vocabdrill 2.0 also keeps statistics in a database, `.vocabdrill/vocabdrill.db`, synced from the `.txt` files every time its smart menu is shown. Never read, write, or delete anything in `.vocabdrill/`: the word lists are the only thing to edit.

- Statistics follow the `# vocabdrill-id:` line of a file, so a file may be renamed or moved between categories; never remove or change that line.
- A word keeps its statistics when only its original or only its translation changes. Changing both sides at once, or moving a pair to another file, makes it a new word. When fixing an existing list, say which pairs will start over.
- A file moved into `content/Archive/` is archived; it is not deleted.
