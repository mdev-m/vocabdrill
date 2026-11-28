# vocabdrill

Single-user macOS console application for memorizing foreign words by typing translations. C# / .NET 10, distributed as a self-contained single-file executable for `osx-arm64`.

## Sources of truth

- `docs/spec.md` — behavior, messages (§16), examples (§17), modules (§15). The single source of truth for code and tests. When the spec is silent or ambiguous, ask the user; do not invent behavior.
- `docs/decisions.md` — decisions and their reasons.
- Spec edits are pointwise and only for critical issues. Keep the existing style and structure; no large rewrites.
- `internal-notes/` is private and git-ignored. Never quote it in committed files, commits, or PRs.

## Commands

```bash
dotnet build                                          # warnings are errors
dotnet test                                           # whole suite
dotnet test --filter "FullyQualifiedName~<Class>"     # one test class
dotnet watch test --project tests/VocabDrill.Tests    # TDD loop
dotnet publish src/VocabDrill -c Release -r osx-arm64 -o publish
```

## Layout

- `src/VocabDrill` — the application (assembly `vocabdrill`, namespace `VocabDrill`). `InternalsVisibleTo` the test project.
- `tests/VocabDrill.Tests` — xUnit tests, `<Module>Tests.cs`; shared helpers in `Support/`.
- `Directory.Build.props` — nullable, warnings as errors, analyzers `latest-recommended`, code style enforced in build.
- `.claude/` — TDD agents, skill, and hook (see below).

## Code conventions

- No comments in code (`src/`, `tests/`), including spec references (`// spec §5.4`) and XML doc comments. Names carry the meaning; spec traceability lives in agent reports and PR descriptions.
- Test data is English ↔ French, as in the spec: original in English, translation in French (`cat` / `chat`, `summer` / `été`). No other languages.
- One module per spec §15 entry; `Program` only orchestrates.
- File system, clock (`TimeProvider`), random, console, and process launch are injected abstractions (decision 31).
- Comparisons follow spec §5.6 (trim + collapse whitespace, NFC, `OrdinalIgnoreCase`). Sorting is culture-invariant.
- User-facing strings are exactly the texts of spec §16.
- No new NuGet packages without the user's approval.

## TDD workflow

Every module is built test-first (decision 30). Discipline: the `test-driven-development` skill. Roles are subagents in `.claude/agents/`:

| Step | Agent | Changes | Commit |
|---|---|---|---|
| RED | `test-writer` | `tests/` + API stubs throwing `NotImplementedException` | `test(<scope>): …` |
| GREEN | `implementer` | `src/` only | `feat(<scope>): …` / `fix(<scope>): …` |
| Review | `reviewer` | nothing | — |
| REFACTOR | `implementer` (src) or `test-writer` (tests) | no behavior change | `refactor(<scope>): …` |

- One cycle covers one small slice of a module (a spec subsection or a few §17 rows).
- The implementer cannot write to `tests/`: a PreToolUse hook (`.claude/hooks/protect-tests.sh`) blocks it, and the CI job `TDD guard` (`.github/scripts/check-tdd-commits.sh`) fails any `feat:`/`fix:` commit that touches `tests/`. If a test is wrong, the implementer stops and reports.
- After each step the user reviews and commits; the history keeps red → green → refactor visible.

## Git rules

- **Never commit or push without the user's explicit command.** A step of an agreed plan is not a command.
- Branches: `feature/<name>` from `main`, for every kind of change.
- Conventional Commits; one commit per TDD step.
- `main` is protected: PRs only, required checks, rebase merge only (no squash). Branches are deleted after merge.
- One PR ≈ one module; large modules (MenuBuilder, InputReader, PracticeModule) are split so each PR reviews in 15–20 minutes.
- Releases are tags `v0.x.y` on `main`.
