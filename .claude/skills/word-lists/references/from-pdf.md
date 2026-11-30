# Mode c: words from PDF pages

Input: a PDF path and the pages to use (for example "pages 34–36"). The page numbers the user gives are usually the printed ones; if the printed number differs from the PDF page index, find the right page and say which index you used.

1. Read the pages with the Read tool and its `pages` parameter (at most 20 pages per call). Scanned pages arrive as images; read them the same way. No OCR tool is needed.
2. Find the vocabulary on the page: a word list, glossary, table, or highlighted (bold, colored) words in a lesson. If the page has no obvious vocabulary block, ask the user what to take instead of extracting every word.
3. Extract the items exactly as printed, skipping page headers, footers, exercise instructions, and numbering. Reading a scan: double-check diacritics and letters that scans confuse (`é`/`e`, `l`/`I`, `rn`/`m`).
4. Items with translations printed next to them → continue as in [convert.md](convert.md) from step 2.
   Items without translations → continue as in [from-words.md](from-words.md) from step 2.
5. When several pages cover different topics, propose one file per topic.
