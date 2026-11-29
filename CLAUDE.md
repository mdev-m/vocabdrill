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
dotnet tool restore && (cd tests/VocabDrill.Tests && dotnet stryker)   # mutation testing, report in StrykerOutput/
dotnet publish src/VocabDrill -c Release -r osx-arm64 -o publish
tests/e2e/pty-scenarios.sh publish/vocabdrill        # end-to-end scenarios in a pseudo-terminal (macOS, after publish)
```

## Layout

- `src/VocabDrill` — the application (assembly `vocabdrill`, namespace `VocabDrill`). `InternalsVisibleTo` the test project. `Program.cs` and `App.cs` at the root; one folder per spec §15 module (`Configuration`, `Themes`, `Content` for FileReader and FileIdentity, `Menu`, `Input`, `Practice`, `Voice`, `Statistics`) holding the module and its types; `Shared` for types used by several modules. Every file keeps the single namespace `VocabDrill`.
- `tests/VocabDrill.Tests` — xUnit tests, `<Module>Tests.cs`, in the same folders as `src` (`App` for App and Program tests); shared helpers in `Support/`.
- `tests/e2e` — scenarios that drive the published binary in a pseudo-terminal (`script`); run in the CI job `Publish osx-arm64`.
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
- The history keeps red → green → refactor visible.

## Autonomous mode

The user has authorized the main session to implement the spec module by module without confirmations: run the agents, run tests, commit, push, open PRs, rebase, and rebase-merge after all required GitHub checks pass.

Per cycle: `test-writer` (red) → verify red → commit → `implementer` (green) → verify green → commit → `reviewer` → refactor (`implementer` / `test-writer`) → commit → coverage hardening → mutation testing (Stryker.NET); surviving mutants go back to `test-writer`.

- **Mutation testing:** Stryker.NET (`tests/VocabDrill.Tests/stryker-config.json`) breaks below 80 %. Surviving mutants go to `test-writer`; equivalent mutants (no observable difference) are listed in the PR instead.
- **Verify, don't trust:** after every agent run, the main session runs `dotnet test` itself and checks the diff (scope, no comments, en ↔ fr data).
- **Spec gaps:** decide the most conservative option, edit the spec pointwise in a `docs(spec):` commit, add an entry to `docs/decisions.md` marked *(decided by agent, pending review)*, and list it in the PR description. Do not stop.
- **Stop and ask the user only** when CI stays red after two fix attempts, an action is blocked by permissions, or a change would rewrite `main` history or weaken protections.
- **Report** to the user after each merged PR: what was built, spec gaps decided, mutation score, PR link.

## Git rules

- Commits, pushes, and merges follow the autonomous mode above. Never force-push `main` and never bypass required checks.
- Branches: `feature/<name>` from `main`, for every kind of change.
- Conventional Commits; one commit per TDD step.
- `main` is protected: PRs only, required checks, rebase merge only (no squash). Branches are deleted after merge.
- One PR ≈ one module; large modules (MenuBuilder, InputReader, PracticeModule) are split so each PR reviews in 15–20 minutes.
- Releases are tags `v0.x.y` on `main`.
