# Mode g: a book with audio recordings

Input: a course book (usually a PDF) and the folder of its recordings, one file per section or track (`Track 12.mp3`, `Listening 3 - Sounds.mp3`). The user names a page, a lesson, or a section.

1. **Find the page.** Printed page numbers often differ from the PDF page index (index 9 printed as "5"). Find the page with the Read tool and its `pages` parameter, and say which index you used. Text in two columns may come out joined in one line: split it by the headings of the page.
2. **Find the recording of the section.** Recordings are usually named after the section or numbered like it; names are often uneven, so search by the number: `ls "<folder>" | grep -i 'listening 3\b'`. Take only the section the user asked for, not recordings of other pages.
3. **Build the pairs** from the page as in [from-pdf.md](from-pdf.md) from step 2. Keep the order of the book. Fix obvious errors of the book (a missing accent, a wrong article) and list each fix in the report.
4. **Match the recording to the pairs** before cutting: count the spoken pieces and compare with the number of pairs. A section often says a syllable and then the word, or each word twice; the number of pieces per pair must be explained by the page. If it is not, or the page and the recording disagree (a word printed but not spoken), stop and report the difference instead of guessing.
5. **Cut, convert, name, and link** as in [recordings.md](recordings.md), keeping only the piece with the word when the section also speaks syllables.
6. **Hints**: a book page with a rule gives the theory for the file notes, and its examples give one note per pair, as in [hints.md](hints.md).

When a page has no recording, make the list without one; vocabdrill reads the words with the voice.
