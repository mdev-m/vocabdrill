# Decisions

Each entry: decision — reason. Details live in [spec.md](spec.md).

## Platform and build

1. **C# / .NET, self-contained single-file executable for `osx-arm64`.** Runs without an installed .NET runtime; Apple Silicon covers current Macs.
2. **Paths resolve from the executable's folder.** The app folder is portable; the working directory does not matter.
3. **UTF-8 everywhere; NFC normalization and `OrdinalIgnoreCase` for comparison.** Accented letters typed on the keyboard and stored in files may use different Unicode forms; ordinal comparison is predictable.
4. **Hosted publicly on GitHub, MIT license.**
5. **`WordRepetitionsAmount` for correct answers per exercise; `FileCompletions` for finished passes over a file; `TotalPracticeSeconds` for time.** One word, "repetitions", previously named both concepts.

## Content and identity

6. **File ID stored inside the content file as `# vocabdrill-id: <id>`.** Survives renames, moves, content edits, and git. Path, content hash, inode, and xattr each break in at least one of these cases.
7. **Duplicate IDs: the file with the earliest creation time keeps the ID, others get new ones.** Copying a file duplicates its ID; a copy sorted before the original would otherwise take its statistics.
8. **Lenient line parsing: blank lines skipped, extra tabs and whitespace collapsed.** Hand-edited files often have stray whitespace.
9. **Archive is a folder the user manages manually.** No `IsArchived` flag; the folder location is the state.
10. **Number takes priority over name in menu input; duplicate names list their numbers.** Removes ambiguity for files named with digits and for equal names in different categories.

## Statistics

11. **One JSON file, `statistics.json`, keyed by File ID.** Thousands of records load in milliseconds; SQLite adds a dependency without benefit.
12. **Atomic writes (temp file + rename).** The file stays intact on crash or SIGKILL.
13. **Records of deleted files are kept.** Total practice time never decreases when a file is deleted.
14. **Corrupted statistics are backed up and reset.** The user's history is never overwritten silently.
15. **A killed process loses the current practice.** Accepted trade-off; signals SIGINT, SIGTERM, SIGHUP save it on a best-effort basis.

## Practice

16. **Remember the last shown exercise, not its index.** Indexes shift after removals.
17. **Empty answer shows the correct answer without "Wrong"; it counts as practiced.** An empty answer means "I don't know", a different case from a mistake.
18. **No synonyms.** Exact match after normalization keeps behavior predictable.
19. **Esc exits with time saved; a file completion counts only when every exercise was shown.**
20. **Idle 180 seconds or more adds nothing to practice time.** Keeps statistics honest when a session is left open.

## Console and UI

21. **Key-by-key input built on `Console.ReadKey`, without cursor movement inside the line.** Esc, arrows on empty input, and `pp` need single-key handling; in-line editing adds complexity with little value.
22. **Esc in the menu exits the application.** No reserved exit word that could clash with a file name.
23. **Fixed layout width of 80 columns; resize requested at startup.** Terminal.app and iTerm2 honor the resize sequence; other terminals get a warning.
24. **No font size setting.** A console application cannot set the terminal font.
25. **Themes are JSON files with four hex colors, eight built-in themes restored silently.** Error color added for wrong answers. 24-bit color with a 256-color fallback.
26. **Terminal colors reset on every exit path.** Prevents leaving the user's terminal recolored.
27. **Invalid config: ask to restore; on refusal, exit after Enter.** The application cannot run with an invalid config.

## Voice

28. **macOS `say` run without a shell; voice from `Voice`, or the system default voice for `TargetLanguage`.** Built into macOS, no dependencies; an argument list keeps quotes and `$` in translations safe. Unavailable voice disables playback without failing.
29. **`pp` on empty input plays the translation.** Translations starting with `pp` are rare enough to accept the clash.

## Testing and process

30. **TDD for every module.** Test-writer, implementer, and reviewer agents follow red → green → refactor.
31. **Unit tests with injected abstractions (file system, clock, random, console, process); integration tests on temporary folders for FileReader, MenuBuilder, and statistics.** The clock and random make the practice loop deterministic.
32. **`spec.md` is the single source of truth for agents.** The original Russian notes stay private and read-only.
33. **TDD agents adapted from widely used open-source definitions** (obra/superpowers, wshobson/agents, Anthropic's pr-review-toolkit), not written from scratch. Proven prompts; sources and licenses in `.claude/THIRD_PARTY_NOTICES.md`.
34. **The implementer cannot change `tests/`: a hook blocks it locally, and CI rejects `feat:`/`fix:` commits that touch `tests/`.** An agent that can edit the tests it must pass can make them pass by weakening them.
35. **Content text is kept as in the file; NFC is applied only when comparing answers.** The file stays the source of truth; normalization belongs to comparison (§5.6).
36. **"Whitespace" in exercise parsing means `char.IsWhiteSpace`, including the non-breaking space.** Text copied from web pages often contains U+00A0.
37. **Encoding is checked before structure.** Lines cannot be parsed reliably before the file is decoded.
38. **A file that exists but cannot be read gets its own messages: permission denied, or a general error.** "File not found" would mislead when the file is visible in Finder.
39. **Errors are shown with two recognized causes and one general one: not found (`FileNotFoundException`, `DirectoryNotFoundException`) and permission denied (`UnauthorizedAccessException`); any other error is `general error`.** System messages are long, contain paths, and differ between macOS versions; other causes, such as a full disk, are too rare to name.
40. **Mutation testing with Stryker.NET, locally and in CI, failing below 80 %.** Coverage shows what ran, not what is checked; the culture-sensitive tuple comparison in the FileReader tests passed line coverage and was caught only by mutations.
41. **An ID line is exactly `# vocabdrill-id: ` plus 8 characters `[0-9a-f]` after trimming whitespace; any other similar line is ignored and the next valid ID line wins.** A malformed line must never attach a file to another file's statistics.
42. **A file that is not valid UTF-8 or cannot be read gets no ID and is never written to; its statistics show as absent.** Writing an ID line into a file the reader rejects could corrupt it further; the reader's message already tells the user what is wrong.
43. **The inserted ID line ends with the file's first line ending (CRLF or LF); a file without any line ending gets LF.** Matches §5.5 "existing line ending style" for files that have one; LF is the macOS default otherwise.
44. **An ID is written through a temporary file `.<file name>.vocabdrill-tmp` in the same folder, an atomic rename, and a restore of the original creation time; a leftover temporary file from a crash is overwritten.** Writing in place truncates first, so a failure mid-write would destroy the user's file; the rename alone would reset the creation time that deduplication (§5.5) relies on.
45. **When the ID cannot be written (for example, a read-only folder), the file stays without an ID and is retried on the next scan; nothing is shown to the user.** The menu keeps working; statistics for that file show as absent until the ID can be written.
46. **A duplicate ID is fixed by replacing only the 8 ID characters of the file's first valid ID line; every other byte stays.** The smallest possible edit to a user's file.
47. **A new ID never equals an ID present among the scanned files or assigned earlier in the same scan; the generator is called again until it yields an unused one.** Otherwise a fix for one duplicate could create another.
48. **Deduplication skips unreadable files, and a failed write leaves that file as it was while the others are still processed.** Consistent with decisions 42 and 45.
49. **An ID is never written to a content file that its owner cannot write or that is a symbolic link; a written file keeps its Unix mode. Extended attributes (for example, Finder tags) are not preserved.** The rename only checks the folder's permissions, so without this a read-only file would silently become writable and a link would become a plain file. Copying extended attributes is not available in .NET.
50. **A valid `statistics.json` is an array of records with a §5.5 File ID, non-negative integer counters, and no repeated File ID; unknown fields are ignored.** A record that can never match a file, or two records for one file, mean the file was damaged; the backup keeps the data for the user. Unknown fields follow config (§6.1).
51. **A save reads `statistics.json` again and changes only the practiced file's record.** The menu's copy may be stale; a second window or a hand edit must not be overwritten.
52. **A save never replaces a file it could not read or parse; that practice is not saved.** Overwriting would lose history (decision 14); the next menu backs the invalid file up.
53. **A `statistics.json` that cannot be read, or an invalid one that cannot be renamed, gives empty statistics for that menu.** Both are rare; decision 52 keeps the file safe.
54. **The backup name uses local time; the temporary file is `.statistics.json.vocabdrill-tmp`, overwritten when left over.** The user reads the backup name in Finder; the temporary file follows decision 44.
55. **Unknown fields in `statistics.json` records are dropped when the file is written.** The application writes only its own fields; keeping foreign data would need a second model of the file for a case that does not occur in practice.
56. **`FileCompletions` is at most 2147483647 and `TotalPracticeSeconds` at most 9223372036854775807; a larger value makes `statistics.json` invalid.** The limits of 32- and 64-bit integers are far beyond real use; a larger value means the file was damaged, and the backup keeps it.
57. **`statistics.json` with a UTF-8 BOM is read as valid; it is written without a BOM.** Some editors add a BOM on save; treating it as corruption would reset the user's statistics. Content files accept a BOM too (§5.1).
58. **Files the application needs but the user does not edit live in a hidden `.vocabdrill/` folder in the app folder; statistics are the first of them.** They stay out of sight of `content/` and `configuration/`; inside the app folder they move with it (decision 2). Temporary files of atomic writes stay next to their target, because a rename is atomic only within one folder.
59. **Nothing is shown to the user about files in `.vocabdrill/`: no reset, backup, or save failure messages.** Messages are only for files the user edits (content, configuration, themes); the user can do nothing useful about application files.
60. **config.json types are strict (`5.0`, a number as a string, and `null` are invalid); a UTF-8 BOM is accepted.** Same rules as `statistics.json` (decisions 50, 57); a wrong type is a typo the user should fix or restore.
61. **The Theme name is matched case-sensitively, and a name containing `/` is invalid.** Built-in names are exact; `/` would let the name point outside `configuration/themes/`.
62. **Restore writes the §6.1 text exactly and creates `configuration/` when missing; if the write fails, the default config is used for this run and the question returns at the next start.** The user already chose the default; the application can run with it, and no new message is needed.
63. **A theme file is a JSON object with the four colors as `#RRGGBB` strings, hex digits in either case; unknown fields are ignored, a BOM is accepted, and an unreadable custom file is invalid.** Editors and color pickers write both cases; the other rules follow config.json (decision 60).
64. **A recreated built-in theme file uses the §7.1 layout with upper-case hex; if it cannot be written, the hard-coded theme is used silently. The fallback for an invalid custom theme is the hard-coded Dark, not `Dark.json`.** The hard-coded definitions are always valid; a failed write of a file the user did not ask for needs no message.
65. **256-color fallback: nearest of palette entries 16–255 by squared RGB distance, lowest index on a tie; entries 0–15 are skipped. Colors are written as standard SGR sequences.** Entries 0–15 are redefined by terminal color schemes, so their RGB values are unknown; 16–255 are fixed in xterm-compatible terminals, including Terminal.app and iTerm2.
66. **Menu scan: `Archive` is matched case-insensitively; hidden files and folders are skipped; symbolic links to folders are not followed, links to files are listed; a subfolder that cannot be read is skipped.** APFS is case-insensitive by default, so `archive/` is the same folder to the user; hidden entries include macOS metadata such as `._file.txt` on external drives; a link to a parent folder would make the scan endless; one unreadable folder must not hide the rest of the menu.
67. **Names equal under case-insensitive comparison are ordered ordinally.** The order stays deterministic on case-sensitive volumes.
68. **A missing `content/` folder is created; Words is 0 for a file that cannot be read or is not valid UTF-8.** The NoFiles message tells the user to add files to that folder; the file's own error appears when it is selected (§5.3).
69. **Menu widths count user-perceived characters, lines carry no trailing spaces, upper case uses the invariant culture, and a long category name keeps `W − 7` characters plus `…`.** macOS file names often use decomposed accents, which take one column but two `char`s; trailing spaces add nothing on screen.
70. **Screen order: messages above the menu in startup order (ThemeInvalid, NarrowWindow, VoiceUnavailable), welcome, blank line, header, underline, list, page line, blank line, total time, prompt.** The spec placed each element relative to the list or the header but not to each other; startup order matches when each problem is found.
71. **DuplicateNames shows the trimmed input as `{name}` and the numbers in ascending order; the repetitions input is trimmed like the file input.** The user recognizes what they typed; matching files may differ in case or accents, so no single file name is right. A stray space before Enter should not make `5` invalid.
72. **Key input: printable keys are echoed; Backspace removes one user-perceived character; unlisted keys are ignored; Esc echoes nothing; a `(y/n)` answer is echoed with a new line; `pp` uses lower-case `p` only, as two consecutive key presses.** The spec named the keys but not their echo; ignoring the rest keeps input predictable (decision 21), and `P` stays ordinary text.
73. **An empty Voice uses the first listed voice with the TargetLanguage locale; the system default voice is not looked up.** Current macOS offers no command-line way to read the default voice for a language (`com.apple.speech.voice.prefs` no longer exists); `say` lists voices of a locale in a stable order.
74. **`say -v '?'` lines are parsed as "name, then locale as the last word before `#`"; Voice matches case-insensitively; each `pp` starts its own `say`, and start failures are ignored.** Voice names contain spaces (`Bad News`); speech is short, so overlapping playback is acceptable and simpler than tracking a running process.
75. **An answer that is only whitespace counts as empty: it shows the correct answer without "Wrong".** §5.6 already trims answers before comparing; a stray space is not a mistake.
76. **Practice time is the sum of gaps shorter than 180 s between the first exercise, each key press, and the stop, truncated to whole seconds.** This is the §10.5 rule stated as a formula, matching every §17.6 row; truncation matches the time formats of §11.3.
77. **A prompt is followed by one space before the input; `End this session? (y/n)` starts on a new line; clearing writes `ESC[2J ESC[H` with the theme colors active, and colored lines switch back to the Text color.** The §10.2 example shows the space; the theme background then fills the cleared screen.
78. **A practice records its statistics at most once, whether it ends by finishing, Esc → y, or a signal.** A signal can arrive while the practice is already saving; recording twice would double the time and the completion.
79. **The Program module is split into the entry point `Program.cs` (real console, processes, clock, random, signals) and an `App` class with the orchestration, which receives them injected.** The menu loop, the config dialog, and the practice flow need tests (decision 30); `Program.cs` stays a thin, untested wiring layer.
80. **The window width is checked every time the menu is shown; the resize sequence is sent once at startup without waiting.** Terminals apply the resize asynchronously; checking at each menu render shows the warning only while the window is really too narrow.
81. **Menu messages are printed below the input with the prompt repeated, without redrawing; Esc at the repetitions prompt returns to the file prompt the same way; arrows at the first or last page are ignored; switching pages clears the screen and redraws the menu; after a practice the menu starts at its first page.** Redrawing would push the message off screen; the first page is a predictable place to return to.
82. **The file's ID is read when the practice starts; without an ID the practice runs but statistics are not updated.** Statistics are keyed by ID (decision 11); decision 45 already leaves such files without statistics.
83. **An empty line follows every practice result line.** Without it the exercises run together and are hard to tell apart on screen.
84. **Esc at the menu asks `Quit vocabdrill? (y/n)`: `y` exits, `n` clears the screen and shows the menu at its first page, as at startup.** A stray Esc should not end the application; the question follows the style of `End this session? (y/n)`, and "Quit" is the macOS term for leaving an application. Decided by the user.
85. **`AutoPlay` (default `false`) speaks the translation when an exercise appears; `pp` stays available.** French spelling differs strongly from its sound; hearing the word while typing it trains the link between the two. Off by default, so v1.0.0 behavior is unchanged.
86. **New config fields are optional with a default equal to the earlier behavior unless a later decision says otherwise (89); a missing `AutoPlay` is `false`, a non-boolean value is invalid; AutoPlay speaks again when the exercise is printed again after Esc → `n`.** A required field would make every existing config invalid after an update; the reprinted exercise is a new appearance.
87. **With AutoPlay on, a wrong or empty answer waits for Enter or Space before the next exercise; no hint is printed; Esc asks `End this session? (y/n)`.** Otherwise the next word is spoken while the correct answer is still being read. Without AutoPlay the next word appears at once, as before.
88. **The pause depends only on AutoPlay, also while voice is disabled; `n` after Esc in the pause goes on to the next exercise without reprinting the result.** One setting, one rule; the result is already on screen above the question.
89. **`DisplayVocabularyOnStart` (default `true`, also when the field is missing) prints the file's originals and translations as a table under a `VOCABULARY` separator before the first exercise.** Seeing the whole list once before the drill helps to recall it; on by default, also in configs without the field, because the user wants it for every file; an exception to decision 86.
90. **The vocabulary table reuses the category separator of the menu; the original column is as wide as the longest original plus two spaces; nothing is cut; rows follow file order.** The same look as the menu, one alignment rule, and no lost text on long phrases (the terminal wraps them).
91. **At startup the application adds missing optional fields to a valid `config.json`, with their default values, keeping the user's values.** Updates do not touch the configuration (the install script keeps it), so new settings would otherwise stay invisible; the application knows its own fields and defaults, and works the same however it was updated.
92. **The rewritten file keeps existing fields, their order, and unknown fields, appends the missing ones in default order, uses the default formatting, and is written only when something is missing; a write failure is silent.** The user's values and extra notes stay; a complete file is never touched; the configuration is not a service file the user must be told about, and the next start retries.
93. **The completed config replaces the file atomically through one shared helper, also used for file IDs and statistics; a read-only config is left as it is; characters outside the BMP are written escaped.** This is the only automatic write of a file the user wrote, so a failure mid-write must not lose it (decision 44); one helper instead of three copies of temp-file-and-rename; escaping emoji keeps the writer standard and the meaning unchanged.
94. **CI runs mutation testing only when a pull request changes C# code, the Stryker configuration, or the tool manifest; not on pushes to `main`; the label `mutation` or a manual run forces it.** Mutants live only in C# code, and `main` receives exactly the tree already tested in the pull request (rebase merge of an up-to-date branch); the job always reports, so the required check still passes or fails.
95. **Notes are blocks between two `----` lines in a content file; a block above the first exercise belongs to the file, a block below an exercise belongs to the nearest exercise above it. Notes are shown but not drilled: not spoken, not compared, not counted as words, not in the vocabulary.** Theory and hints live next to the words they explain, in the same file; the drill stays about typing translations. Decided by the user.
96. **The delimiter is exactly `----` after trimming; inside a block every line is text (`#` and tabs are not parsed), trailing whitespace is trimmed, blank lines are kept except at the edges, and several blocks of the same place are joined by one empty line. A file with only notes is Empty; an opening `----` without a closing one is reported with its line.** One fixed delimiter avoids mistaking `---` or longer rules for notes; notes are free text, so exercise and comment rules must not touch them; an unclosed block would otherwise silently swallow the rest of the file. Decided by the user.
97. **The File ID is read only from the first line of the file; the same text on another line is a comment or, inside a notes block, notes text.** The application always writes the ID on line 1, so the first line is the one place to look; a note that quotes an ID line must stay text and must not be rewritten. Decided by the user; replaces the earlier rule "anywhere in the file".
98. **Notes are printed in a new theme color, `Notes`: each built-in theme uses its own yellow (a dark amber on Light, where yellow is unreadable); the field is optional, a missing one falls back to the built-in color for a built-in name and to `Text` for a custom theme.** Notes must stand apart from the drill text; built-in theme files already written by earlier versions and users' custom themes stay valid (decision 86). Proposed by the agent, approved by the user.
99. **File notes are followed by one empty line and come before the vocabulary; an exercise note sits between the original and the prompt with no empty lines, and is printed every time the exercise is.** The theory reads first, then the words; a hint belongs to its word and must stay next to it. Proposed by the agent, approved by the user.
100. **Notes lines are wrapped by words at `W` = 80 columns, not at the window width; notes are not shown in the vocabulary.** All output keeps the §8 layout width; breaking inside words, as the terminal does, makes theory hard to read; the vocabulary stays a list of pairs. Proposed by the agent, approved by the user.
