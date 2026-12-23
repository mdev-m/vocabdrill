---
name: test-driven-development
description: Use when implementing any feature or bugfix in vocabdrill, before writing implementation code. Defines the red-green-refactor discipline that the test-writer, implementer, and reviewer agents follow.
---

<!-- Adapted from obra/superpowers skills/test-driven-development (MIT, (c) 2025 Jesse Vincent).
     Changes: C#/xUnit examples, dotnet commands, vocabdrill spec and commit rules. See .claude/THIRD_PARTY_NOTICES.md -->

# Test-Driven Development (TDD)

## Overview

Write the test first. Watch it fail. Write minimal code to pass.

**Core principle:** If you didn't watch the test fail, you don't know if it tests the right thing.

**Violating the letter of the rules is violating the spirit of the rules.**

In vocabdrill the behavior to test comes from `docs/spec.md` and, for Smart mode, `docs/spec-smart.md`. Every test traces to a spec section or a row of §17 Examples. When the spec is silent or ambiguous, stop and ask the user — do not invent behavior.

## When to Use

**Always:**
- New features
- Bug fixes
- Refactoring
- Behavior changes

**Exceptions (ask the user):**
- Throwaway prototypes
- Generated code
- Configuration files (`.csproj`, CI, `.editorconfig`)

Thinking "skip TDD just this once"? Stop. That's rationalization.

## The Iron Law

```
NO PRODUCTION CODE WITHOUT A FAILING TEST FIRST
```

Write code before the test? Delete it. Start over.

**No exceptions:**
- Don't keep it as "reference"
- Don't "adapt" it while writing tests
- Don't look at it
- Delete means delete

Implement fresh from tests. Period.

## Roles and commits in this repository

The cycle is split between agents (`.claude/agents/`). Each phase ends with its own commit, made by the main session after it has verified the phase (see "Autonomous mode" in `CLAUDE.md`). Agents never commit.

| Phase | Agent | May change | Commit (Conventional Commits) |
|---|---|---|---|
| RED | `test-writer` | `tests/`; in `src/` only API stubs that throw `NotImplementedException` | `test(<scope>): …` |
| GREEN | `implementer` | `src/` only — writes to `tests/` are blocked by a hook and by CI | `feat(<scope>): …` or `fix(<scope>): …` |
| Review | `reviewer` | nothing (read-only) | — |
| REFACTOR | `implementer` (src) / `test-writer` (tests) | as above, behavior unchanged | `refactor(<scope>): …` |

The red → green → refactor history stays visible in `main` (rebase merge, no squash).

## Red-Green-Refactor

```dot
digraph tdd_cycle {
    rankdir=LR;
    red [label="RED\nWrite failing test", shape=box, style=filled, fillcolor="#ffcccc"];
    verify_red [label="Verify fails\ncorrectly", shape=diamond];
    green [label="GREEN\nMinimal code", shape=box, style=filled, fillcolor="#ccffcc"];
    verify_green [label="Verify passes\nAll green", shape=diamond];
    refactor [label="REFACTOR\nClean up", shape=box, style=filled, fillcolor="#ccccff"];
    next [label="Next", shape=ellipse];

    red -> verify_red;
    verify_red -> green [label="yes"];
    verify_red -> red [label="wrong\nfailure"];
    green -> verify_green;
    verify_green -> refactor [label="yes"];
    verify_green -> green [label="no"];
    refactor -> verify_green [label="stay\ngreen"];
    verify_green -> next;
    next -> red;
}
```

### RED - Write Failing Test

Write one minimal test showing what should happen.

<Good>
```csharp
[Theory]
[InlineData(5, "0 minutes, 5 seconds")]
[InlineData(61, "1 minute, 1 second")]
[InlineData(5730, "95 minutes, 30 seconds")]
public void FormatPracticeTime_Seconds_ReturnsMinutesAndSeconds(int seconds, string expected)
{
    var result = TimeFormatter.FormatPracticeTime(TimeSpan.FromSeconds(seconds));

    Assert.Equal(expected, result);
}
```
Clear name, literal values from the spec, real code, one behavior
</Good>

<Bad>
```csharp
[Fact]
public void Formatter_Works()
{
    var clock = new Mock<IClock>();
    clock.Setup(c => c.Now).Returns(DateTime.MinValue);
    new TimeFormatter(clock.Object).FormatPracticeTime(TimeSpan.Zero);
    clock.Verify(c => c.Now, Times.Once);
}
```
Vague name, tests the mock, not the formatting
</Bad>

**Requirements:**
- One behavior
- Clear name: `<Unit>_<Scenario>_<ExpectedResult>`
- Real code (test doubles only for the injected boundaries: file system, `TimeProvider`, random, console, process)

**Compiling is not failing.** C# tests that reference missing types are a build error, not a red test. The test-writer adds the smallest public API the tests need, with bodies that `throw new NotImplementedException()`, so the suite builds and the new tests fail at run time.

### Verify RED - Watch It Fail

**MANDATORY. Never skip.**

```bash
dotnet test --filter "FullyQualifiedName~VocabDrill.Tests.TimeFormatterTests"
```

Confirm:
- The build succeeds (warnings are errors here)
- The test fails (not a build error, not a crash in test setup)
- The failure message is expected (`NotImplementedException` or an assertion mismatch)
- It fails because the feature is missing (not typos)

**Test passes?** You're testing existing behavior. Fix the test.

**Test errors?** Fix the error, re-run until it fails correctly.

### GREEN - Minimal Code

Write the simplest code to pass the test.

<Good>
```csharp
internal static string FormatPracticeTime(TimeSpan time)
{
    var minutes = (int)time.TotalMinutes;
    var seconds = time.Seconds;
    return $"{minutes} {Plural(minutes, "minute")}, {seconds} {Plural(seconds, "second")}";
}
```
Just enough to pass
</Good>

<Bad>
```csharp
internal static string FormatPracticeTime(TimeSpan time, CultureInfo? culture = null,
    bool showHours = false, IPluralizer? pluralizer = null)
{
    ...
}
```
Over-engineered (YAGNI)
</Bad>

Don't add features, refactor other code, or "improve" beyond the test.

### Verify GREEN - Watch It Pass

**MANDATORY.**

```bash
dotnet test
```

Confirm:
- The test passes
- Other tests still pass
- Output pristine (no errors, no warnings — the build treats warnings as errors)

**Test fails?** Fix code, not test.

**Other tests fail?** Fix now.

**"Other tests" means the project's suite, not just your file.** A green run of the test you wrote is not a green suite. Before you call the change done, run `dotnet test` for the whole solution even when your task named only one test class. A scope statement in your task bounds the deliverable, not your verification. Any failure that run shows — including one you didn't cause — goes in your report by name; a red test you watched scroll past and didn't mention is a report falsified by omission.

### REFACTOR - Clean Up

After green only:
- Remove duplication
- Improve names
- Extract helpers

Keep tests green. Don't add behavior.

### Repeat

Next failing test for next feature.

## Good Tests

| Quality | Good | Bad |
|---------|------|-----|
| **Minimal** | One thing. "And" in name? Split it. | `Read_ValidatesEncodingAndStructureAndBom` |
| **Clear** | Name describes behavior | `Test1` |
| **Shows intent** | Demonstrates desired API | Obscures what code should do |
| **Traceable** | §17 rows as `[InlineData]`; test → spec section listed in the report | Expected values invented by the author |

No comments in code — not in tests, not in production code, including spec references and XML doc comments. Names carry the meaning.

When writing or changing any test, read [writing-good-tests.md](writing-good-tests.md) for the rules that keep tests honest:
- Name the production change that would make the test fail — before writing it
- Assert on real behavior, never on mock behavior
- Keep test-only code in test utilities, out of production classes
- Understand a dependency's side effects before replacing it

## Common Rationalizations

| Excuse | Reality |
|--------|---------|
| "Too simple to test" | Simple code breaks. Test takes 30 seconds. |
| "I'll test after" | Tests written after pass immediately — which proves nothing. They may test the wrong thing, test the implementation instead of the behavior, or miss the edge case you forgot. You never watched it fail, so you never proved it can catch the bug. Test-first forces that failure. |
| "Tests after achieve same goals (spirit not ritual)" | Tests-after answer "what does this do?"; tests-first answer "what should this do?" Tests written after are biased by the code you already wrote — you verify the cases you remembered, not the ones you'd have discovered. Coverage without proof the tests work. |
| "Already manually tested" | Manual testing is ad-hoc: no record of what you covered, no way to re-run it when the code changes, easy to forget cases under pressure. "Worked when I tried it" ≠ comprehensive. Automated tests run the same way every time. |
| "Deleting X hours is wasteful" | Sunk cost fallacy — that time is already spent either way. The real choice: rewrite with TDD (high confidence) vs. keep it and bolt tests on after (low confidence, likely bugs). Keeping code you can't trust is the waste. |
| "Keep as reference, write tests first" | You'll adapt it. That's testing after. Delete means delete. |
| "Need to explore first" | Fine. Throw away exploration, start with TDD. |
| "Test hard = design unclear" | Listen to test. Hard to test = hard to use. |
| "TDD will slow me down" | TDD IS the pragmatic path: catches bugs before commit, prevents regressions, lets you refactor without fear. "Pragmatic" shortcuts mean debugging in production — slower, not faster. |
| "Manual test faster" | Manual doesn't prove edge cases. You'll re-test every change. |
| "The test is wrong, I'll just adjust it" (implementer) | Not your call. Stop and report it. Tests change only in a RED or REFACTOR step. |

## Red Flags - STOP and Start Over

- Code before test
- Test after implementation
- Test passes immediately
- Can't explain why test failed
- Tests added "later"
- Rationalizing "just this once"
- "I already manually tested it"
- "Tests after achieve the same purpose"
- "It's about spirit not ritual"
- "Keep as reference" or "adapt existing code"
- "Already spent X hours, deleting is wasteful"
- "TDD is dogmatic, I'm being pragmatic"
- "This is different because..."
- Implementer editing anything under `tests/`

**All of these mean: Delete code. Start over with TDD.**

## Example: Bug Fix

**Bug:** a line with a trailing tab (`cat⇥`) is accepted as an exercise. Spec §5.2, §17.1 say it is an invalid structure.

**RED**
```csharp
[Fact]
public void Read_LineWithTrailingTabOnly_ReturnsInvalidStructureOnLine1()
{
    var path = _folder.CreateFile("cat\t");

    var result = FileReader.Read(path);

    var invalid = Assert.IsType<ReadResult.InvalidStructure>(result);
    Assert.Equal(1, invalid.Line);
}
```

**Verify RED**
```bash
$ dotnet test --filter "FullyQualifiedName~FileReaderTests"
Failed: Assert.IsType() Failure: Expected InvalidStructure, Actual Exercises
```

**GREEN** — drop empty parts after trimming and require exactly two (§5.2 steps 2–3).

**Verify GREEN**
```bash
$ dotnet test
Passed!
```

**REFACTOR** — extract the line parser if both reader and ID scanner need it.

## Verification Checklist

Before marking work complete:

- [ ] Every new behavior has a test that traces to the spec
- [ ] Watched each test fail before implementing
- [ ] Each test failed for expected reason (feature missing, not typo)
- [ ] Wrote minimal code to pass each test
- [ ] `dotnet test` passes for the whole solution
- [ ] Build output pristine (no errors, no warnings)
- [ ] Tests use real code (doubles only at injected boundaries)
- [ ] Edge cases and errors from the spec covered

Can't check all boxes? You skipped TDD. Start over.

## When Stuck

| Problem | Solution |
|---------|----------|
| Don't know how to test | Write wished-for API. Write assertion first. Ask the user. |
| Test too complicated | Design too complicated. Simplify interface. |
| Must mock everything | Code too coupled. Inject the boundary (file system, `TimeProvider`, random, console, process). |
| Test setup huge | Extract helpers. Still complex? Simplify design. |
| Spec unclear | Stop. Ask the user. Don't guess. |

## Debugging Integration

Bug found? Write failing test reproducing it. Follow TDD cycle. Test proves fix and prevents regression.

Never fix bugs without a test.

## Final Rule

```
Production code → test exists and failed first
Otherwise → not TDD
```

No exceptions without the user's permission.
