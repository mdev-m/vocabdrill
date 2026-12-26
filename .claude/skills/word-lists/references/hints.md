# Hints in notes: grammar and pronunciation

Notes are free text between two `----` lines. A block above the first pair is the theory of the file; a block right below a pair is the tip of that pair. vocabdrill never reads notes aloud and never checks them. The user opens a tip with `tt` when they do not remember the answer, or sees it after answering (`AutoTips`). So write a tip as a hint: short, plain text, never the whole answer.

Use this file when the user asks for hints, or for a grammar or pronunciation list. Do not add notes to ordinary word lists unless asked.

## File theory

- Above the first pair: the rule of the lesson in a few lines of plain text, no Markdown (`**`, `#`, `|` tables show as typed).
- Tables of forms are aligned with spaces, one form per line:

  ```
  ----
  The verb être (to be) in the present:
  I am          je suis
  you are       tu es
  he/she is     il/elle est
  we are        nous sommes
  you are       vous êtes
  they are      ils/elles sont
  ----
  ```

- Theory comes from the source (the book page, the notes). Anything you add yourself, list in the report.

## Grammar tips

- Below each pair, the forms of the rule that the pair uses, in the order of the sentence, separated by commas: `she is = elle est`.
- The answer must stay unambiguous: when the original allows two answers (English `you`, `they`), put the choice in the original as a short hint in parentheses, `You are (informal) tired`, `They (f) are busy`, and repeat it in the tip: `you are (informal) = tu es`.
- A list made from grammar exercises takes only the forms used in those exercises, not every form of the theory. Nouns keep the article that shows their gender; before `l'`, mark the gender in the original: `the tree (m)` → `l'arbre`.
- Keep the order of the source (by verb, then person); the user shuffles at practice time.

```
She is tired	Elle est fatiguée
----
she is = elle est
----
They (f) are busy	Elles sont occupées
----
they are (f) = elles sont
----
```

## Pronunciation lists

When the user wants to learn how words sound and not how they are spelled, make a pronunciation list:

- `# vocabdrill-type: pronunciation` above the first pair.
- Both sides hold the same text: the word in normal spelling with its translation in parentheses, in the languages of the other lists of the user. The rules for the translation side in SKILL.md (no parentheses, no final `?`) do not apply, because nothing is typed. One pair of parentheses only, none nested: the rest would be read aloud.
- No brackets in place of a sound (`gob[é]`): the word is shown as it is written.
- The tip of every pair explains its sounds as below; it is always shown.

```
# vocabdrill-type: pronunciation
une chaise (a chair)	une chaise (a chair)
----
ch = sh, ai = eh, se = z
----
```

## Pronunciation tips

- Below each pair, every letter or group of letters of the word that is not read as written, in the order of the word, lower case, separated by commas: silent letters, letter groups, and nasal vowels. Not only the rule of the lesson: all of them.
- Do not analyse the article, only the word itself.
- Describe a sound with a simple, common spelling, and nasal vowels with a tilde and `(nasal)`. For French, for example:

  | Spelling | Tip |
  |---|---|
  | `ou` | `ou = oo` |
  | `au`, `eau` | `eau = o` |
  | `ai`, `ei` | `ai = eh` |
  | `oi` | `oi = wa` |
  | `ch` | `ch = sh` |
  | `qu` | `qu = k` |
  | `gn` | `gn = ny` |
  | final `-er`, `-ez` | `er = é` |
  | `s` between vowels | `se = z` |
  | `an`, `en`, `am`, `em` | `an = ã (nasal)` |
  | `on`, `om` | `on = õ (nasal)` |
  | `in`, `ain`, `un` | `ain = ẽ (nasal)` |
  | a silent final letter | `t = silent` |

```
a chair	une chaise
----
ai = eh, se = z
----
a lot	beaucoup
----
eau = o, ou = oo, p = silent
----
```

- Liaison and other links between words: the answer is the phrase in normal spelling; the link goes only in the tip, for example `les amis: s = z`. When the answer itself is a sound and not a word (`z`, `t`), the list needs `# vocabdrill-speak: original` so that the voice reads the phrase (SKILL.md, Original).
- When a sound has several spellings and the lesson practices choosing one, the original may show the sound in brackets in place of the letters: `Vous aval[é] (you swallow)` → `vous avalez`. The brackets hold only the letters of the sound; the rest of the word stays visible. The tip gives the spelling rule: `verb with vous → -ez`.
