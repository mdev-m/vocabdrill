# vocabdrill

Single-user console application for macOS and Windows for memorizing foreign words by typing translations. C# / .NET 10, distributed as a self-contained single-file executable for `osx-arm64` and `win-x64`.

## Sources of truth

- `docs/spec.md` — behavior, messages (§16), examples (§17), modules (§15); `docs/spec-smart.md` — Smart mode (S1–S17), which extends it. The single source of truth for code and tests. When the spec is silent or ambiguous, ask the user; do not invent behavior.
- `docs/decisions.md` — decisions and their reasons.
- Spec edits are pointwise and only for critical issues. Keep the existing style and structure; no large rewrites.
- `internal-notes/` is private and git-ignored. Never quote it in committed files, commits, or PRs.

## Commands

```bash
dotnet build                                          # warnings are errors
dotnet test                                           # whole suite
dotnet test --filter "FullyQualifiedName~<Class>"     # one test class
dotnet watch test --project tests/VocabDrill.Tests    # TDD loop
dotnet tool restore && (cd tests/VocabDrill.Tests && dotnet stryker --since:main --concurrency 8)   # mutation testing of the changes, report in StrykerOutput/
(cd tests/VocabDrill.Tests && dotnet stryker --concurrency 8)   # the whole project, before a minor or major release
dotnet publish src/VocabDrill -c Release -r osx-arm64 -o publish
dotnet publish src/VocabDrill -c Release -r win-x64 -o publish-win   # cross-publish from macOS
tests/e2e/pty-scenarios.sh publish/vocabdrill        # end-to-end scenarios in a pseudo-terminal (macOS, after publish)
.github/scripts/package-release.sh publish dist publish-win && tests/e2e/install-scenarios.sh dist   # release archives + install scenarios
```

## Layout

- `src/VocabDrill` — the application (assembly `vocabdrill`, namespace `VocabDrill`). `InternalsVisibleTo` the test project. `Program.cs` and `App.cs` at the root; one folder per spec §15 module (`Configuration`, `Themes`, `Content` for FileReader and FileIdentity, `Menu`, `Input`, `Practice`, `Voice`, `Statistics`) holding the module and its types; `Shared` for types used by several modules; `Smart/` for the Smart mode modules (spec-smart S15), one subfolder per area (`Storage`, `Sync`, `Menu`, `Selection`, `Combined`, `Statistics`). Every file keeps the single namespace `VocabDrill`.
- `tests/VocabDrill.Tests` — xUnit tests, `<Module>Tests.cs`, in the same folders as `src` (`App` for App and Program tests); shared helpers in `Support/`.
- `tests/e2e` — scenarios that drive the published binary in a pseudo-terminal (`script`) and the install script on a packaged archive; run in the CI job `Publish osx-arm64` (only on a PR with the label `publish` or one that changes build, packaging, install, e2e, release workflow, or example files; skipped otherwise) and in the release workflow. A change of only `<Version>` in a `.csproj` does not count, and a release PR gets no label: the release workflow runs the same checks before it publishes.
- `examples/` — demo word lists and the demo config (`TargetLanguage: fr_FR`) shipped in the release archive; English → French A1, every noun with `un`/`une`.
- `install.sh` (macOS) and `install.ps1` (Windows, ASCII only for Windows PowerShell 5.1) — the install scripts published with each release; `.github/scripts/package-release.sh` builds both archives and `SHA256SUMS`.
- Platform-specific code sits behind interfaces with one implementation per system, chosen in `Program` (decision 124): `ISpeechEngine` (`SayEngine` on macOS, `WindowsSpeechEngine` with System.Speech on Windows) and the console setup. Tests run on macOS and Linux only; the Windows implementations are excluded from mutation testing and checked by hand on Windows.
- User documentation: `README.md`, `docs/getting-started.md` (tutorial), `docs/user-guide.md` (how-to), `docs/reference.md` (reference), `docs/how-it-works.md` (explanation), `CHANGELOG.md` (Keep a Changelog). A change of behavior updates them with the spec.
- `Directory.Build.props` — nullable, warnings as errors, analyzers `latest-recommended`, code style enforced in build.
- `.claude/` — TDD agents, skill, and hook (see below); skill `word-lists` creates user word lists (from words, another dictionary, PDF pages, recordings, notes, images, a book with audio; grammar and pronunciation hints) and checks them with `scripts/check-list.sh`.

## Code conventions

- No comments in code (`src/`, `tests/`), including spec references (`// spec §5.4`) and XML doc comments. Names carry the meaning; spec traceability lives in agent reports and PR descriptions.
- Test data is English ↔ French, as in the spec: original in English, translation in French (`cat` / `chat`, `summer` / `été`). No other languages.
- One module per spec §15 entry; `Program` only orchestrates.
- File system, clock (`TimeProvider`), random, console, and process launch are injected abstractions (decision 31).
- Comparisons follow spec §5.6 (trim + collapse whitespace, NFC, `OrdinalIgnoreCase`). Sorting is culture-invariant.
- User-facing strings are exactly the texts of spec §16.
- No new NuGet packages without the user's approval. Approved: `System.Speech`, `Microsoft.Data.Sqlite`.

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

- **Mutation testing:** Stryker.NET (`tests/VocabDrill.Tests/stryker-config.json`) breaks below 80 %. It runs locally only, not in CI: before pushing a PR branch that changes `*.cs`, `stryker-config.json`, or `dotnet-tools.json`, the main session runs `dotnet stryker --since:main --concurrency 8` (only mutants in files changed since `main` or covered by changed tests) on a clean tree (no edits while it runs) and puts the score in the PR description. Before a minor or major release it runs the full `dotnet stryker --concurrency 8` instead, unless the user asks for the short run: the short run does not see a change that weakens the tests of an unchanged file. CI runs only on pull requests (not on pushes to `main`). Surviving mutants go to `test-writer`; equivalent mutants (no observable difference) are listed in the PR instead.
- **Verify, don't trust:** after every agent run, the main session runs `dotnet test` itself and checks the diff (scope, no comments, en ↔ fr data).
- **Spec gaps:** decide the most conservative option, edit the spec pointwise in a `docs(spec):` commit, add an entry to `docs/decisions.md`, and list it in the PR description. Do not stop. Non-critical decisions are approved by default ("Decided by the agent; approved by default."); only a critical one (data loss, compatibility break, security, a large behavior change nobody asked for) is marked *(decided by agent, pending review)* and raised with the user.
- **Stop and ask the user only** when CI stays red after two fix attempts, an action is blocked by permissions, or a change would rewrite `main` history or weaken protections.
- **Report** to the user after each merged PR: what was built, spec gaps decided, mutation score, PR link.

## Git rules

- Commits, pushes, and merges follow the autonomous mode above. Never force-push `main` and never bypass required checks.
- Branches: `feature/<name>` from `main`, for every kind of change.
- Conventional Commits; one commit per TDD step.
- `main` is protected: PRs only, required checks, rebase merge only (no squash). Branches are deleted after merge.
- One PR = one whole feature, split into commits (one per TDD step, several cycles on one branch). Push a PR branch once, when it is complete: every push runs the whole CI. When a release follows a feature, the version change is the last commit of the feature PR.
- Releases follow Semantic Versioning, as tags `vX.Y.Z` on `main`. A release needs the user's explicit approval; it is not part of autonomous mode. Merging a PR that changes `<Version>` is the release: the workflow tags it.
- Release steps: in a PR, set `<Version>` in `src/VocabDrill/VocabDrill.csproj` and move `CHANGELOG.md` `[Unreleased]` into a dated `## [X.Y.Z] - YYYY-MM-DD` section; after the merge, the workflow `Release` (on the push to `main`) tags `vX.Y.Z` when the version has no tag, checks the version, tests, packages, attests, and publishes the GitHub release with notes from `CHANGELOG.md`. Pushing the tag by hand still works; a manual run of `Release` is a dry run. The PR can be merged with `gh pr merge --auto --rebase`. The workflow `Auto-retry` re-runs CI and Release jobs that got no runner, up to 8 attempts.
