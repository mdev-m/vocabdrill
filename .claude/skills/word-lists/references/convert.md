# Mode b: convert an existing dictionary

Input: a file or pasted text with words and their translations from another source, often with extra data: CSV/TSV columns, Anki or Quizlet exports, tables, glossary lines like `chat (n. m.) — cat; tomcat`.

1. Read the whole input. Identify the record structure: separator (Tab, `;`, `,`, `—`, `=`, `:`), header row, and which columns hold the two languages.
2. Keep only the two language fields. Drop everything else: IDs, tags, scheduling fields, sound and image references (`[sound:…]`, `<img…>`), HTML tags, transcriptions (`/ʃa/`, `[kæt]`), part-of-speech and gender marks, example sentences, numbering.
3. Turn removed grammar marks into the format's conventions instead of losing them: a gender mark becomes the article (`chat (m.)` → `un chat`), a verb mark becomes `to …` on the English side.
4. When a field holds several translations (`cat; tomcat`), keep the first one on the translation side; on the original side, keep the first one too unless a hint is needed (SKILL.md, Pair rules).
5. Assign sides with Language detection: the field in the target language is the translation.
6. Records with one side missing or unreadable: skip them and count them in the report.
7. Do not retranslate pairs that are already correct; only fix obvious typos and missing diacritics, and list those fixes in the report.
