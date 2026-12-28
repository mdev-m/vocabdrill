# vocabdrill — Smart mode specification

Smart mode keeps statistics for every exercise and builds practices from the exercises the user needs most. This file extends [spec.md](spec.md): every rule of spec.md holds unless a section here changes it. References like §9.4 point to spec.md; references like S6.2 point to this file.

## S1. Terms

| Term | Meaning |
|---|---|
| Mode | `Simple`, `Smart`, or `Both` (S2). |
| Simple mode | The application as described in spec.md: content files, the menu of §9, `statistics.json`. |
| Smart mode | The application as described in this file: vocabularies from the database, the smart menu, per-exercise statistics. |
| Database | `.vocabdrill/vocabdrill.db`, a SQLite file (S3). |
| Vocabulary | A named set of exercises in the database: a synced vocabulary (from one content file, S4) or a combined vocabulary (S11). |
| Synced vocabulary | A vocabulary that the sync (S4) keeps equal to one content file. |
| Combined vocabulary | A vocabulary saved after a new practice (S8): a list of references to exercises of synced vocabularies. |
| Live exercise | An exercise that is not removed (S4.4) and whose vocabulary is not missing (S4.5). |
| Exercise type | `Translation`, `Pronunciation`, `Writing`, `Reading`, or `Listening`, set by the content file (§5.10). `Writing`, `Reading`, and `Listening` are reserved: no file can set them. |
| Attempt | One answer to an exercise in Smart mode: correct, or wrong (a wrong or empty answer). |
| Success rate | The share of correct attempts of an exercise (S5). |
| New exercise | An exercise with success rate 0 %. |
| Known exercise | An exercise with success rate ≥ SuccessRateForSuccess. |
| Session | One practice in Smart mode, from the first exercise to the finish or Esc → y. |

## S2. Modes and startup

### S2.1 Startup

Steps 1–5 of §4 are unchanged. Step 6 depends on Mode (S14):

- `Simple` — show the menu (§9). The database is not opened. Simple mode writes nothing to the database.
- `Smart` — open the database (S3.3), then show the smart menu (S6).
- `Both` — show the mode screen (S2.2).

### S2.2 Mode screen

```
WELCOME TO VOCABDRILL!

1. Simple
2. Smart

Enter a mode number:
```

- Messages above the menu (§9.2: ThemeInvalid, NarrowWindow, VoiceUnavailable) are shown above the welcome line of the mode screen instead, and not on the menu or the smart menu reached from it. The screen and the scrollback are cleared before it, as before the menu (§9.5).
- The prompt accepts text, Backspace, Enter, and Esc (§9.5). On Enter the trimmed input `1` opens the menu (§9), `2` opens the database (S3.3) and the smart menu (S6). Any other input prints `Invalid input. Enter 1 or 2.` and prompts again.
- Esc prints `Quit vocabdrill? (y/n)`: `y` exits; `n` shows the mode screen again.
- In `Both`, Esc at `Enter a file name or number:` (§9.4) and at `Enter a vocabulary name or number, or command:` (S6.3) shows the mode screen without a question. In `Simple` and `Smart`, Esc at those prompts asks `Quit vocabdrill? (y/n)` as in §9.4.

## S3. Database

### S3.1 Location and access

- `.vocabdrill/vocabdrill.db` in the app folder, created on first use with the folder. The SQLite library is bundled in the executable; nothing is installed on the user's machine.
- The user and other tools (including AI assistants) do not edit the database; they edit content files (S4).
- When the database is locked by another vocabdrill process, an operation waits up to 5 seconds. A write that fails is skipped; the application keeps running. No message is shown, as in §11.2.

### S3.2 Model

```
Category
  int    Id
  string Name            // first-level folder of content/; "Combined" for the combined category
  bool   IsCombined
  bool   IsCollapsed     // true for the combined category when created

Vocabulary
  int    Id
  string FileId          // synced: the File ID (§5.5); combined: empty
  string Name            // synced: file name without .txt; combined: S11.2
  int?   CategoryId      // null: no category
  string Notes           // file notes (§5.7); combined: empty
  bool   IsCombined
  bool   IsArchived
  bool   IsMissing       // synced: the file was not found by the last sync
  string Path            // synced: path of the file relative to content/
  long   Size            // synced: file size at the last successful read
  long   Modified        // synced: last write time (UTC ticks) at the last successful read
  bool   ReadFailed      // synced: the last read of the file returned an error (§5.3)

Exercise
  int    Id
  int    VocabularyId    // a synced vocabulary
  int    Position        // order in the file, from 1
  string Original
  string Translation
  string Tip
  string Recording       // path relative to the app folder, resolved against the app folder when played; empty when none
  string SpokenSide      // "translation" or "original" (§5.8)
  string ExerciseType    // "Translation" or "Pronunciation" (§5.10)
  string Metadata        // empty; reserved
  bool   IsRemoved

CombinedExercise
  int    VocabularyId    // a combined vocabulary
  int    ExerciseId
  int    Position

ExerciseDay
  int    ExerciseId
  string Date            // local date, yyyy-MM-dd
  int    Correct
  int    Wrong

Session
  int    Id
  string SavedAt         // local date and time, yyyy-MM-ddTHH:mm:ss
  long   PracticeSeconds
  string ExerciseType    // the type of all exercises of the session, or "Combined"
  int?   VocabularyId    // the practiced vocabulary, or the combined vocabulary saved after it; null otherwise
```

Counts, repetitions, last practice dates, and success rates are computed from `ExerciseDay`; they are not stored.

### S3.3 Opening, backup, recovery

When Smart mode is entered for the first time in a run:

1. **Check.** A database that SQLite reports as not a database or as corrupt, or whose quick check reports a problem, is invalid: rename it to `vocabdrill.corrupted-{yyyy-MM-dd-HHmmss}.db` (local time), copy the newest backup that passes the check to `vocabdrill.db`, or start an empty database when there is none. The check opens the database normally, so SQLite first rolls back or applies its journal (`-journal`, `-wal`); no journal file of the invalid database remains beside the restored one. Any other error while checking (for example, the file is locked by another vocabdrill or cannot be read) leaves the file untouched, and Smart mode runs in memory for this run, as below.
2. **Backup.** When the database is valid and `.vocabdrill/backups/` has no file of today's local date, copy it to `.vocabdrill/backups/vocabdrill-{yyyy-MM-dd}.db` (a consistent copy, made with SQLite). The copy is written under a temporary name and renamed when complete, so a failed copy leaves no backup of today. Keep the 5 newest backups; delete older ones. An invalid database is never backed up, so it cannot push a valid copy out. When the backup fails, it is skipped and the database is used as it is.
3. **Schema.** The schema version is `PRAGMA user_version`. An older version is migrated in one transaction. A newer version (written by a newer vocabdrill) prints `The database was created by a newer version of vocabdrill. Press Enter to exit.` and exits on Enter; the file is not changed.

When the database can be neither opened nor created (for example, `.vocabdrill/` is not writable), Smart mode runs for this run with an empty database in memory: nothing is kept after exit.

Backup, recovery, and migration print nothing. When a step fails, Smart mode continues with what it has.

## S4. Sync

### S4.1 When

Every time the smart menu is shown (S6), before it is drawn, the database is synced with `content/`. Content files stay the source of every vocabulary's content; the database adds statistics, flags, and combined vocabularies.

### S4.2 Scan

- Files are found as in §9.1, and also inside `content/Archive/`.
- File IDs are ensured as in §5.5 for files outside `Archive/`. Files inside `Archive/` are not changed: their ID is only read.
- A file without an ID after this step (for example a read-only file, decision 45) is not synced.
- A vocabulary is found by its File ID. A file whose ID has no vocabulary creates one. A file renamed or moved keeps its vocabulary.
- When a file outside `Archive/` and a file inside it have the same ID, the file outside owns the vocabulary; the file inside is not synced.
- A file whose ID cannot be read (§5.5: not readable or not UTF-8) keeps the vocabulary whose `Path` is its path: that vocabulary is not missing, no other file with its File ID takes it over, and the file is reported as a failed read (S4.3).

### S4.3 Vocabulary fields

- `Name` — the file name without `.txt`. `Path` — the path relative to `content/`, with `/` between folders on every system.
- `CategoryId` — the category of the first-level folder (§9.1), matched by name under §5.6 among categories that are not combined, created when missing; a folder named `Combined` is an ordinary category. The category takes the folder's current spelling as its `Name`. Categories left without vocabularies are kept and hidden (S6.1). Files directly in `content/` have none. A file in `Archive/` keeps the category it had; a new file found first in `Archive/` has none.
- `IsArchived` — `true` while the file is inside `content/Archive/`, `false` otherwise.
- `Notes` — the file notes.
- `Size` is the file size in bytes; `Modified` is its last write time in UTC ticks.
- When `Path`, `Size`, and `Modified` equal the stored values and `ReadFailed` is `false`, the file is not read again. Otherwise it is read (§5.3). On success the exercises are synced (S4.4) and the three values are stored; on any other result the notes, the exercises, `Size`, and `Modified` stay as they are (`Name`, `Path`, `CategoryId`, and `IsArchived` still follow the file), `ReadFailed` becomes `true`, and the smart menu shows `{path}: {message}` above the welcome line, after the messages of §9.2 (one line per file, files outside `Archive/` in the order of §9.1, then files inside it), where `{path}` is the path relative to `content/` and `{message}` is the message of §5.3.

### S4.4 Exercises

The exercises of the file, in file order, are matched to the exercises of the vocabulary (removed ones included), live exercises first, then removed ones, each in `Position` order:

1. An exercise with the same `Original` and the same `Translation` (§5.6) that is not matched yet.
2. Otherwise an exercise with the same `Original` (§5.6) that is not matched yet.
3. Otherwise an exercise with the same `Translation` (§5.6) that is not matched yet.
4. Otherwise a new exercise.

All lines are matched by step 1 first, then the remaining lines by step 2, then by step 3. A matched exercise takes the line's `Original`, `Translation`, tip, recording, spoken side, type, and position, and is no longer removed. An exercise left unmatched becomes removed: it is not shown, not selected, and not counted, and its attempts are kept. An exercise that moves to another file is a new exercise there.

### S4.5 Missing files

A vocabulary whose file was not found is missing: hidden from the menu, its exercises are not live. Its data is kept; when the file appears again, the vocabulary is shown again.

## S5. Success rate

- The success rate of an exercise is `Correct / (Correct + Wrong)` over its last 30 dates in `ExerciseDay` (the 30 newest days on which it was practiced). An exercise without attempts has 0 %.
- The success rate of a vocabulary is the mean success rate of its live exercises; a vocabulary without live exercises has 0 %.
- A pronunciation exercise (§10.7) has only correct attempts, so its rate is 100 % after the first one.
- The repetitions of an exercise are its correct attempts over all dates in `ExerciseDay`. The repetitions of a vocabulary are the smallest repetitions of its live exercises; a vocabulary without live exercises has 0.
- On screen a rate is a whole percent, rounded down (`79.6` → `79%`); comparisons use the exact value, except the color of a smart menu row (S6.2).
- Every answer in Smart mode adds 1 to `Correct` or `Wrong` of the exercise for today's local date right after the result line is printed. An answer after midnight counts for the new date.

## S6. Smart menu

### S6.1 Content

- Synced vocabularies that are not archived and not missing, grouped and ordered as in §9.1 by their path; then the combined category, with combined vocabularies that are not archived and have at least one live exercise, ordered by name as in §9.1.
- A category without shown vocabularies is hidden.
- A collapsed category shows only its separator; its vocabularies have no numbers and cannot be selected by name until the category is expanded.

### S6.2 Layout

```
WELCOME TO VOCABDRILL!

No.    Vocabulary                              Words  Rate  Reps  Last practiced
________________________________________________________________________________
1      greetings                               24     85%   4     2026-12-20
2      numbers                                 40     0%    0
================================== 1. FRENCH ===================================
3      irregular verbs                         112    41%   2     2026-12-22
================================= 2. COMBINED ==================================

Today practice time: 35 minutes
Week practice time: 2 hours, 10 minutes
Total practice time: 25 hours, 20 minutes

Commands: -s statistics, -t toggle category, -c new practice
Enter a vocabulary name or number, or command:
```

| Column | Width | Content |
|---|---|---|
| No. | 5 | Vocabulary number |
| Vocabulary | 38 | Vocabulary name, cut to 37 characters plus `…` |
| Words | 5 | Number of live exercises |
| Rate | 4 | Success rate of the vocabulary (S5) |
| Reps | 4 | Repetitions of the vocabulary (S5) |
| Last practiced | 14 | The newest date in `ExerciseDay` of its live exercises; empty when none |

- The separator of a category holds `{n}. {NAME}`, where `{n}` numbers the shown categories from 1 in menu order; otherwise it is the separator of §9.2, with the whole `{n}. {NAME}` cut as the name is there. The combined category is named `COMBINED`.
- Pages split by vocabulary number (§9.3). The separator of a collapsed category stays on the page of the vocabulary before it (page 1 when there is none).
- A row is drawn in the Success color when its success rate, as the whole percent shown, > SuccessRateForSuccess and its repetitions > RepetitionsForSuccess.
- The line `Commands: -s statistics, -t toggle category, -c new practice` follows the practice time lines after an empty line, directly above the prompt.
- No vocabularies: the list area shows `No vocabularies found. Add .txt files to the content folder.`
- Today, week, and total practice time follow S12. Pages, F5 / Ctrl+R, and the other rules of §9.2, §9.3, and §9.5 hold.

### S6.3 Input

The prompt `Enter a vocabulary name or number, or command:` accepts the keys of §9.4. On Enter the trimmed input is resolved in this order:

1. A vocabulary number (as in §9.4 step 1).
2. A command, compared under §5.6:
   - `-s` or `-statistics` — the smart statistics screen (S12.2).
   - `-c` or `-combined` — a new practice (S8).
   - `-t {category}` — collapse or expand a category. `{category}` is a category number of S6.2 or a category name (§5.6). One match: toggle it, then clear the screen and show the menu at its first page. Several categories with the name: `Several categories are named "{name}": {numbers}. Enter the category number.` No match: `Category not found.`
   - `-a {number}` — archive the combined vocabulary with that number; the screen is cleared and the menu shown at its first page. A number of a synced vocabulary: `Only a combined vocabulary can be archived here. Move a file to content/Archive to archive it.` Another value: `Vocabulary not found.` An archived combined vocabulary is not shown again in 2.0.
   - A command and its argument are separated by one or more spaces. A number argument is tried as a number before it is tried as a name; `{name}` is the trimmed argument. `-t` without an argument prints `Category not found.`; `-a` without one prints `Vocabulary not found.`
3. A vocabulary name, as file names in §9.4 step 3, with the messages `Several vocabularies are named "{name}": {numbers}. Enter the vocabulary number.` and `Vocabulary not found.`

A selected vocabulary is practiced as in S7.

## S7. Practice of a vocabulary

- A vocabulary without live exercises (for example, a file whose read failed on its first sync) prints `No words to practice.` and the prompt again; no session is saved.
- `Enter repetitions per word ({default}):` and `Shuffle the words? (Y/n)` as in §9.4, then the practice of §10 with the live exercises in `Position` order (a combined vocabulary: its own order).
- File notes: the vocabulary's notes; a combined vocabulary has none. Tips, recordings, and the spoken side are those of each exercise.
- Every answer adds an attempt (S5). There are no file completions.
- At the finish or Esc → y the session is saved (S12.1). On a signal (§13) the session is saved as for Esc → y.

## S8. New practice

### S8.1 Steps

Esc at any step clears the screen and shows the smart menu at its first page.

1. **Type** — a type is visible when the pool of S9.2, before any narrowing, has an exercise of it. With at least two visible types: the smart menu stays above, and after an empty line the visible types are listed in the order of S1 with numbers, one per line as `{n}. {type}`, then `Combined`, followed by an empty line; `Enter a practice type number:`. The input is trimmed. With one visible type the steps start at 3 with that type; with none, with `Translation`. A number of a type or of `Combined` is accepted; other input prints `Invalid input. Enter a number from 1 to {n}.`
2. **Shares** — only after `Combined`: the list of step 1 stays on screen; `Enter the share of each type:`; the input follows S10.
3. **Criterion** — the screen is not cleared: the smart menu stays above, and after an empty line the list of S9.1 is shown with numbers, one per line as `{n}. {text}`, followed by an empty line; `Enter a criterion number (1):`. The input is trimmed. Enter on empty input selects 1. A number of the list is accepted; other input prints `Invalid input. Enter a number from 1 to {n}.` For the type `Pronunciation`, whose success rate says nothing, the list has only New only, Least practiced, Not practiced for long, and Chosen vocabularies, in this order, numbered from 1; for other types and for `Combined` it has all seven.
   - **Vocabularies** — only after Chosen vocabularies: `Enter vocabulary numbers:`; the input follows S9.4.
   - **Categories** — only after the other criteria: `Enter category numbers (all):`; the input follows S9.5.
4. **Words** — `Enter the number of words ({default}):`, default SessionWordsAmount. The input is trimmed. Enter on empty input uses the default; ASCII digits without a leading zero, 1 to 999, are accepted; other input prints `Invalid input. Enter a number from 1 to 999.`
5. **Repetitions** and **Shuffle** — as in §9.4.

Then the exercises are selected (S9). None: print `No words to practice.` and show the prompt of step 3 again. Otherwise the practice of §10 runs with the selected exercises, as in S7, in selection order. Shuffle `n` keeps that order.

### S8.2 Save

After `Practice time: {time}` at the finish, and after Esc → y, print `Save this vocabulary? (y/n)`. `y` saves a combined vocabulary (S11) with all selected exercises in selection order; `n` saves nothing. Then the finish continues with `Press any key to return to the menu.`, and Esc → y with the menu. On a signal nothing is asked and nothing is saved.

## S9. Selection

### S9.1 Criteria

| No. | Shown as | Rule |
|---|---|---|
| 1 | `Recommended: a mix of weak, long unpracticed, new, and well-known words` | S9.3 |
| 2 | `Weakest: words with the lowest success rate, new words excluded` | Practiced exercises (rate above 0 %), rate ascending |
| 3 | `Least practiced: words with the fewest answers, new words excluded` | Practiced exercises, total attempts of all dates ascending |
| 4 | `Not practiced for long: words with the oldest last practice, new words excluded` | Practiced exercises, last practice date ascending |
| 5 | `New only: words you do not know yet` | New exercises, random order |
| 6 | `Review known: well-known words not practiced for the longest time` | Known exercises, last practice date ascending |
| 7 | `Chosen vocabularies: words taken evenly from the vocabularies you list` | S9.4 |

Ties are ordered at random. By last practice date, an exercise never practiced counts as the oldest.

### S9.2 Pool and duplicates

- The pool: live exercises of the chosen type in synced vocabularies that are not archived, narrowed by the chosen categories (S9.5). Combined vocabularies add nothing.
- Exercises are taken in the order of the criterion until the number of words is reached. An exercise whose `Translation` equals (§5.6) the translation of an exercise already taken is skipped.
- When the pool has fewer exercises, all of them are taken.

### S9.3 Recommended

The number of words `N` is split into four quotas of 40 %, 30 %, 20 %, and 10 % by the largest remainder (S10.3): weakest (criterion 2), not practiced for long (criterion 4), new (criterion 5), and known exercises in random order. The groups are filled in this order; an exercise already taken is skipped. When a group runs out, the remaining places are filled from the groups in the same order until `N` is reached or every group is exhausted.

### S9.4 Chosen vocabularies

- The input is a list of vocabulary numbers of the smart menu (S6.2), as shown when `-c` was entered, separated by `,` or `;`. A number is ASCII digits. Spaces before and after a number are allowed; a space between two numbers is not. One separator after the last number is allowed.
- A number that is not the number of a shown synced vocabulary (a combined vocabulary, `0`, a leading zero, a number beyond the list) is skipped. A repeated number counts once.
- Any other input (another character, an empty item, empty input), or a list where every number is skipped, prints `Invalid input. Enter vocabulary numbers from the list, separated by commas.` and asks again.
- The pool: live exercises of the chosen type in the chosen vocabularies. `N` is split evenly between them in input order by the largest remainder (S10.3); a tie gives the extra word to the earlier vocabulary. Each vocabulary gives its quota in random order; an exercise whose translation was already taken is skipped (S9.2). When a vocabulary runs out, the remaining places are filled from the vocabularies in input order until `N` is reached or every one is exhausted.
- The selection order is by vocabulary in input order.

### S9.5 Categories

- Empty input, or input of spaces only, keeps every category: the pool of S9.2, vocabularies without a category included, selected as one pool.
- Other input follows the format of S9.4, with category numbers of the smart menu (S6.2) as shown when `-c` was entered. A number that is not the number of a shown category other than the combined category is skipped; a collapsed category can be chosen. A repeated number counts once.
- Any other input, or a list where every number is skipped, prints `Invalid input. Enter category numbers from the list, separated by commas.` and asks again.
- One category: the criterion selects from the vocabularies of that category only.
- Several categories: `N` is split evenly between them in input order, as in S9.4. Each category gives its quota by the criterion from its own vocabularies (S9.1, S9.3); an exercise whose translation was already taken is skipped (S9.2). When a category runs out, the remaining places are filled from the categories in input order, each in the order its criterion gives with no limit on the number of words (Recommended: its four groups one after another, in the order of S9.3), until `N` is reached or every one is exhausted. The selection order is by category in input order.

## S10. Type shares

Used only in step 2 of S8.1.

### S10.1 Format

- A list of pairs `{type}-{percent}`, where `{type}` is the number of a type of step 1 (not `Combined`) and `{percent}` an integer from 1 to 100, written in ASCII digits.
- Pairs are separated by one of `,`, `;`, `/`, `&`; different separators may be mixed. Spaces around `-` and around separators are allowed. One separator after the last pair is allowed.
- The last pair may be a type number alone: it takes the rest (S10.2). A type alone in any other place is invalid.
- Invalid: an empty input, letters or other characters, a missing separator between pairs, a type without a percent after `-` (`1-`, `1-,`), an unknown type number, a percent outside 1–100. Invalid input prints `Invalid input. Example: 1-30, 2-70.` and prompts again.

### S10.2 Percents

Pairs are taken in input order, starting with 0 % used:

- A pair takes `min(percent, 100 − used)`.
- A type alone at the end takes `100 − used`.
- When the total is below 100 after the last pair, the type of the last pair gets the rest.
- A type that appears several times gets the sum of its pairs. A type with 0 % adds no exercises.

### S10.3 Number of words

The share of each type becomes `N × percent / 100` exercises by the largest remainder method: each type gets the whole part, and the places left go to the largest fractional parts; on a tie, to the type earlier in the list of step 1. Each type is selected by the criterion within its own exercises (S9), the chosen vocabularies or categories included; duplicates (S9.2) are skipped within a type only. The selection order is by type in the order of the list. A type with fewer exercises than its share gives what it has; the shortfall is not moved to other types.

## S11. Combined vocabularies

### S11.1 Content

- A combined vocabulary refers to exercises; it does not copy them. Attempts in its practice are attempts of those exercises.
- An exercise of it that is removed (S4.4) or whose vocabulary is missing (S4.5) is not shown and not counted; it comes back with the exercise. An archived source vocabulary does not affect it.
- A combined vocabulary without live exercises is hidden.
- Its name is fixed when it is saved. It is renamed or deleted only through the database; in 2.0 it can only be archived (S6.3).

### S11.2 Name

The share of a source vocabulary is the part of the saved exercises that belong to it. The sources are ordered by share, descending; on equal shares, by name under §9.1.

- The largest share ≥ 75 %: `{A} Combined {N}`.
- The largest share < 25 %: `Combined {N}`.
- Otherwise: `{A} and {B} Combined {N}`, with the two first sources.

`{A}` and `{B}` are the current names of the sources. `{N}` is 1 more than the largest number of an existing combined vocabulary (archived ones included) with the same name before the number (§5.6), or 1.

## S12. Statistics in Smart mode

### S12.1 Session

When a session ends (finish, Esc → y, or a signal), a `Session` row is added: the local date and time, the practice time of §10.5, the type (the exercise type when all exercises of the session have one type, `Combined` otherwise), and the vocabulary (the practiced vocabulary; for a new practice, the saved combined vocabulary, or none).

### S12.2 Time and the statistics screen

- In Smart mode the day practice time of a date is the sum of the `Session` rows of that local date plus the seconds of that date in `Days` of `statistics.json` (§11.1). The total practice time is the sum of all `Session` rows plus the total practice time of §11.3. Today, week, and total follow §11.3 with these sums.
- `statistics.json` is read as in §11.1 and §11.2 every time, whatever the Mode; Smart mode never writes it.
- The smart statistics screen is the screen of §11.4 with these sums, the `Earlier` row included. Esc or Enter returns to the smart menu.
- Simple mode does not read the database: its menu and statistics screen stay as in spec.md.
- The exercise type and the vocabulary of `Session` rows are stored and not shown.

## S13. Signals

As §13: during a session, the session is saved as for Esc → y; a new practice is not saved as a combined vocabulary. Attempts are already in the database.

## S14. Configuration

New optional fields of `config.json` (§6.1), added at the end when missing:

| Field | Rule | Default | Purpose |
|---|---|---|---|
| Mode | `"Simple"`, `"Smart"`, or `"Both"`, case-sensitive | `"Smart"` | S2 |
| SessionWordsAmount | integer, 1–999 | `20` | Default number of words of a new practice (S8.1) |
| SuccessRateForSuccess | integer, 0–100 | `80` | An exercise is known when its success rate ≥ this percent; a smart menu row is shown in the Success color when its success rate > this percent and its repetitions > RepetitionsForSuccess, so with `100` no row is |
| RepetitionsForSuccess | integer, 0–99 | `3` | A smart menu row is shown in the Success color when its repetitions > this value and its success rate > SuccessRateForSuccess |

The demo config of the release archive sets `"Mode": "Both"`.

## S15. Modules

| Module | Responsibility |
|---|---|
| ModeScreen | The mode screen and its input (S2.2). |
| Database | Opens, checks, backs up, recovers, and migrates the database; repositories for its tables (S3). |
| ContentSync | Syncs content files into the database (S4). |
| SuccessRates | Success rates and repetitions of exercises and vocabularies (S5). |
| SmartMenuBuilder | Rows, categories, pages, and input resolution of the smart menu (S6). |
| ExerciseSelector | Criteria for each type and selection of a new practice (S9). |
| TypeShares | Visible types; parses type shares and splits words by type (S10). |
| CombinedVocabularies | Saving and naming of combined vocabularies (S11). |
| SmartStatistics | Sessions and the sums of S12. |

The practice loop of §10 (PracticeModule) is shared by both modes; Smart mode passes it an attempt recorder. `Program` composes the modules by hand, without a container.

## S16. Messages

| Key | Text |
|---|---|
| ModePrompt | `Enter a mode number:` |
| ModeSimple | `1. Simple` |
| ModeSmart | `2. Smart` |
| InvalidMode | `Invalid input. Enter 1 or 2.` |
| DatabaseNewer | `The database was created by a newer version of vocabdrill. Press Enter to exit.` |
| SyncFileError | `{path}: {message}` |
| SmartMenuPrompt | `Enter a vocabulary name or number, or command:` |
| NoVocabularies | `No vocabularies found. Add .txt files to the content folder.` |
| VocabularyNotFound | `Vocabulary not found.` |
| DuplicateVocabularies | `Several vocabularies are named "{name}": {numbers}. Enter the vocabulary number.` |
| CategoryNotFound | `Category not found.` |
| DuplicateCategories | `Several categories are named "{name}": {numbers}. Enter the category number.` |
| ArchiveOnlyCombined | `Only a combined vocabulary can be archived here. Move a file to content/Archive to archive it.` |
| CombinedCategory | `COMBINED` |
| TypePrompt | `Enter a practice type number:` |
| InvalidType | `Invalid input. Enter a number from 1 to {n}.` |
| SharesPrompt | `Enter the share of each type:` |
| InvalidShares | `Invalid input. Example: 1-30, 2-70.` |
| CriterionPrompt | `Enter a criterion number (1):` |
| InvalidCriterion | `Invalid input. Enter a number from 1 to {n}.` |
| VocabulariesPrompt | `Enter vocabulary numbers:` |
| InvalidVocabularies | `Invalid input. Enter vocabulary numbers from the list, separated by commas.` |
| CategoriesPrompt | `Enter category numbers (all):` |
| InvalidCategories | `Invalid input. Enter category numbers from the list, separated by commas.` |
| MenuCommands | `Commands: -s statistics, -t toggle category, -c new practice` |
| WordsPrompt | `Enter the number of words ({default}):` |
| InvalidWords | `Invalid input. Enter a number from 1 to 999.` |
| Types | `Translation`, `Pronunciation`, `Combined` |
| NoWords | `No words to practice.` |
| SaveCombined | `Save this vocabulary? (y/n)` |
| Criteria 1–7 | the texts of S9.1 |

## S17. Examples

### S17.1 Sync of exercises

| Stored (Position: Original / Translation) | File | Result |
|---|---|---|
| 1 `cat` / `chat` | `cat⇥un chat` | exercise 1, translation `un chat` |
| 1 `cat` / `chat` | `a cat⇥chat` | exercise 1, original `a cat` |
| 1 `cat` / `chat` | `a cat⇥un chat` | exercise 1 removed; a new exercise |
| 1 `cat` / `chat`, 2 `dog` / `chien` | `dog⇥chien` | exercise 2 at position 1; exercise 1 removed |
| 1 `cat` / `chat` (removed) | `cat⇥chat` | exercise 1 live again, with its attempts |
| 1 `summer` / `été`, 2 `summer` / `l'été` | `summer⇥été`, `summer⇥l'été` | exercises 1 and 2 in that order |
| 1 `summer` / `été`, 2 `summer` / `l'été` | `summer⇥l'été`, `summer⇥été` | exercise 2 at position 1, exercise 1 at position 2 |
| 1 `summer` / `été` (removed), 2 `summer` / `l'été` at position 1 | `summer⇥en été` | exercise 2, translation `en été`; exercise 1 stays removed |
| — | file `content/French/food.txt` with a broken line 3, already synced | old exercises kept; `French/food.txt: Invalid file structure on line 3. Each line must be: original<Tab>translation.` above the menu |
| `food` in `French/` | file moved to `content/Archive/food.txt` | archived; category stays FRENCH |

### S17.2 Success rate

| ExerciseDay | Rate | Shown |
|---|---|---|
| none | 0 | `0%` |
| one date: Correct 5, Wrong 1 | 0.833 | `83%` |
| 31 dates: the oldest Correct 0, Wrong 50; each of the 30 newest Correct 1, Wrong 0 | 1 | `100%` |
| one date: Correct 0, Wrong 5 | 0 (new) | `0%` |

Vocabulary of three live exercises with rates 1, 0.5, 0 → `50%`.

### S17.3 Type shares (step 1 lists 1 Translation, 2 Writing, 3 Reading, 4 Listening, 5 Combined)

| Input | Shares |
|---|---|
| `1 - 30, 3 - 20; 4 - 50;` | 1: 30, 3: 20, 4: 50 |
| `2 - 70, 1` | 2: 70, 1: 30 |
| `4 - 80` | 4: 100 |
| `4` | 4: 100 |
| `1-50` , `1- 50`, `1 -50 ,` | 1: 100 |
| `1-80, 2-15, 3-10, 4-5` | 1: 80, 2: 15, 3: 5, 4: 0 |
| `2-40, 3-50` | 2: 40, 3: 60 |
| `1-30, 1-20, 2-20` | 1: 50, 2: 50 |
| `1-100, 2` | 1: 100, 2: 0 |
| `1-30 & 2-30 / 3-40` | 1: 30, 2: 30, 3: 40 |
| `1, 2-50`, `1-50 2-50`, `1-`, `1-,`, `5-50`, `6-50`, `1-0`, `1-101`, `a-50`, `1-50%`, (empty) | `Invalid input. Example: 1-30, 2-70.` |

`N` = 20, shares 33, 33, 34 → 6.6, 6.6, 6.8 → whole parts 6, 6, 6; the 2 places left go to the third (0.8) and then the first (0.6, earlier in the list) → 7, 6, 7.

With the visible types 1 Translation and 2 Pronunciation (3 Combined): `1-70, 2` and `N` = 20 → 14 translation exercises, then 6 pronunciation exercises.

### S17.4 Recommended (N = 20)

Quotas: 8 weakest, 6 not practiced for long, 4 new, 2 known. The pool has 2 new exercises → 8, 6, 2, 2, and the 2 places left go to further weakest exercises → 10, 6, 2, 2.

### S17.5 Chosen vocabularies (the menu numbers 1–3 synced vocabularies, 4 a combined one)

| Input | Vocabularies |
|---|---|
| `1, 3` | 1, 3 |
| `3;1;` | 3, 1 |
| `1 ,3 ,` | 1, 3 |
| `1, 1, 3` | 1, 3 |
| `1, 4, 9`, `01, 1` | 1 |
| `1 3`, `1-3`, `1,,3`, `,1`, `a`, `1.`, (empty), `4`, `9, 0` | `Invalid input. Enter vocabulary numbers from the list, separated by commas.` |

`N` = 20, `1, 2, 3` → quotas 7, 7, 6. Vocabulary 2 has 4 words → 7, 4, 6, and the 3 places left go to vocabulary 1 → 10, 4, 6.

### S17.6 Categories (the menu numbers 1. FRENCH, 2. PRONUNCIATION, 3. COMBINED)

| Input | Categories |
|---|---|
| (empty), `   ` | every category, one pool |
| `1` | FRENCH |
| `2; 1,` | PRONUNCIATION, FRENCH |
| `1, 3, 9` | FRENCH |
| `3`, `1 2`, `1-2`, `a` | `Invalid input. Enter category numbers from the list, separated by commas.` |

`N` = 20, `1, 2`, criterion Weakest → 10 weakest of FRENCH, then 10 weakest of PRONUNCIATION. PRONUNCIATION has 4 practiced words → 10, 4, and the 6 places left go to the next weakest of FRENCH → 16, 4.

### S17.7 Combined name

| Saved exercises by source | Name |
|---|---|
| 10 Fruits, 5 Rooms, 3 Days | `Fruits and Rooms Combined 1` |
| 17 Rooms, 3 Fruits | `Rooms Combined 1` |
| 15 Rooms, 5 Fruits (75 %) | `Rooms Combined 1` |
| 4 Days, 4 Fruits, 2 Rooms | `Days and Fruits Combined 1` |
| 2 each from 10 vocabularies (10 % each) | `Combined 1` |
| `Rooms Combined 1` and `Rooms Combined 3` exist; 17 Rooms, 3 Fruits | `Rooms Combined 4` |

### S17.8 Repetitions and the Success color (SuccessRateForSuccess = 80, RepetitionsForSuccess = 3)

| Correct attempts of the live exercises | Success rate | Repetitions | Success color |
|---|---|---|---|
| 2, 3, 2 | 100 % | 2 | no |
| 4, 4, 4 | 100 % | 4 | yes |
| 3, 3, 3 | 100 % | 3 | no |
| 4, 4, 4 | 80 % | 4 | no |
| 5, 5, 4 | 81 % | 4 | yes |
| 5, 5, 0 (a word added to the file) | 66 % | 0 | no |
