<!-- Adapted from obra/superpowers skills/test-driven-development/writing-good-tests.md (MIT, (c) 2025 Jesse Vincent).
     Changes: C#/xUnit examples, vocabdrill boundaries and spec. See .claude/THIRD_PARTY_NOTICES.md -->

# Writing Good Tests

**Load this reference when:** writing or changing tests, adding test doubles, or
adding cleanup/helper methods for tests.

## Overview

A test exists to catch a specific break. Two principles govern everything
here:

```
1. Every test names the break it catches
2. Every test exercises the real thing
```

Strict TDD produces both naturally: a test written first and watched
failing against real code has already proven it can fail, and only earns
a double when the real dependency proves slow, external, or nondeterministic.

## Principle 1: Name the Break

Before writing the test body, answer: **what production change should
make this test fail — and is that change a bug or a decision?** A test
earns its place by catching a wrong branch, missing side effect, wrong
argument, boundary case, or broken contract.

**Derive expectations independently.** Use literals and hand-checked
fixtures; table-driven tests (`[Theory]` + `[InlineData]`) with literal
expected values are the preferred shape. The rows of `docs/spec.md` §17
are ready-made fixtures. An expectation computed by the code under test —
or its helpers — passes no matter what that code does:

❌ Mirror assertion — the same code computes both sides, always true:

```csharp
var expected = Separator.Build("French");
Assert.Equal(expected, Separator.Build("French"));
```

✅ Hand-derived literal from spec §17.8:

```csharp
Assert.Equal(new string('=', 36) + " FRENCH " + new string('=', 36), Separator.Build("French"));
```

**Compare text ordinally.** vocabdrill's text rules (BOM, NFC vs NFD,
whitespace) live in invisible differences, so every text assertion must
be ordinal. `Assert.Equal(string, string)` is ordinal. Collections of
tuples or records that hold strings are not safe: xUnit may compare them
culture-sensitively, which treats NFD `"é"` as equal to NFC
`"é"` and ignores a leading `"﻿"`. Compare such collections with
an explicit comparer (`EqualityComparer<(string, string)>.Default`) or
element by element with `Assert.Equal(string, string)`. Write invisible or
combining characters as escapes (`́`, `﻿`), never as raw
characters.

**No change detectors.** If only intentional decisions can fail a test —
a constant's value, private structure — it fires on redesign and sleeps
through bugs. Test the behavior that depends on the decision: not
`Assert.Equal(180, Timer.IdleLimitSeconds)` but "a gap of 390 s between
key presses adds nothing to practice time" (§17.6).

**Exact user-facing text is a contract here, not a decision.** The messages in
spec §16 are specified word for word; asserting the exact text where a
module produces it is correct.

**Behavior, not text.** Asserting that a script, skill, or config
contains an exact line proves only that the source is the source. Run
code against controlled inputs and assert outputs, side effects, or
exit codes. Prose for humans earns no test at all.

**Your code, not the framework.** Test the contract your code makes at
its boundaries — the file you write, the arguments you pass to `say`, the
JSON you produce. .NET's own mechanics (`File.ReadAllText`,
`JsonSerializer`) are their maintainers' tests to write. When upstream
behavior genuinely surprised you, write one narrow characterization test
naming the assumption. The same boundary applies inside your code:
constructors, getters, constants, and trivial forwarding earn tests only
when they validate, normalize, default, derive, enforce, or cause side
effects — otherwise assert the first consumer-visible result that depends
on them.

### Gate Function

```
BEFORE writing the test body:
  Name the production change that would make this test fail.

  Cannot name one            → redesign around an observable behavior
  "The source text changed"  → run the code and assert its effects
  Only intentional decisions → change detector; test the behavior
                               that depends on the decision

  Confirm the expected value is derived without the code under test.
  IF it reuses the code's logic or helpers:
    Replace it with a literal or hand-checked fixture from the spec
```

## Principle 2: Exercise the Real Thing

**The double earns no assertions.** An assertion on a double passes when
the double is present and fails when it is absent — it says nothing about
the component. Assert the real component's behavior; if the double is what
you are checking, remove it or delete the assertion.

✅ Real behavior — the practice time the timer reports:

```csharp
time.Advance(TimeSpan.FromSeconds(10));
Assert.Equal(TimeSpan.FromSeconds(10), timer.Elapsed);
```

❌ Double existence — proves only that the fake was called:

```csharp
Assert.True(fakeTime.GetUtcNowWasCalled);
```

**Replace at the right level.** In vocabdrill the replaceable boundaries are
fixed (decision 31): file system, clock (`TimeProvider`, with
`FakeTimeProvider` in tests), random, console, process launch. Keep
everything above them real. For FileReader, MenuBuilder, and
StatisticsModule prefer integration tests on a real temporary folder over
a faked file system.

**Make doubles specific.** When arguments, call counts, or ordering are
part of the contract, assert them — the arguments passed to
`/usr/bin/say` (§12.2) are a contract. A fake that accepts anything
verifies nothing. Give each branch (success, error, malformed) its own
fixture, so the wrong branch cannot satisfy the expectation.

**Mirror real data completely.** Fake data has the complete structure as it
exists in reality — a fake `say -v '?'` output has real lines with name
and locale, not just the field your code reads today.

**Production classes carry production methods only.** Cleanup that only
tests need lives in test utilities (a temp-folder fixture implementing
`IDisposable`), never as a method on a production class. Ask: is this
method called only from tests? Does this class own this resource's
lifecycle? Wrong answers → test utility.

**Prefer real components over complex doubles.** When double setup outgrows
the test logic, switch to an integration test with real components and a
temporary folder.

### Gate Function

```
BEFORE adding a test double or test helper:
  Is the dependency one of the injected boundaries?
    No → use the real component.

  Double responses mirror the complete real structure.

  A method only tests call lives in test utilities, not production.

  About to assert on the double itself?
    Remove it or delete the assertion.
```

## Tests Ship With the Implementation

The TDD cycle — failing test, minimal implementation, refactor — is what
"complete" means. Ship the tests the behavior needs and only those:
trivial code and human prose earn none, and a test written to satisfy
process costs maintenance forever.

## The Mutation Check

Before finishing, mentally mutate the production code; at least one test
should fail for each realistic mutation:

- Wrong constant or argument (79 vs 80 columns, `<` vs `<=` at 180 s)
- Wrong branch handler (Empty vs Invalid structure)
- Missing state change or side effect (statistics not saved, ID line not written)
- Empty or default return
- Missing validation for zero, empty, null, or malformed input
- Text left unstripped or altered invisibly (BOM kept, `.Normalize()` added)

A mutation nothing catches marks the behavior as unprotected — or the
test as tautological.

## Quick Reference

| When you... | Do |
|-------------|-----|
| Write any test | Name the break it catches — a bug, not a decision |
| Build an expected value | Take it from the spec or derive it by hand; never with the code under test |
| Assert on text | Ordinal: `Assert.Equal(string, string)` or an explicit comparer; escapes for invisible characters |
| Test a script or document | Run it; never grep its text |
| Reach for a dependency test | Test your boundary contract, not .NET's documented mechanics |
| Want to assert on a double | Test the real component, or remove the double |
| Are about to add a double | Only at an injected boundary; otherwise use the real thing |
| Build fake data | Mirror the real structure completely |
| Need cleanup only tests use | Put it in test utilities |
| Watch double setup balloon | Switch to an integration test on a temp folder |
| Finish a test class | Run the mutation check |

## Warning Signs

- Setup and assertion share the same object, guaranteeing equality
- Strings compared inside tuples, records, or collections without an explicit ordinal comparer
- A mutation that leaves a BOM, changes Unicode normalization, or adds a zero-width character passes the tests
- The test can fail only through an exception in setup
- The test fails on every intentional change, never on accidental breakage
- Expected values are hidden behind loops, builders, or helpers
- The test greps source text, or asserts a removed symbol stays removed
- The test would still matter if only the framework remained
- The test exists for coverage, checking no side effect or outcome
- An assertion fails if you remove the double
- A method is called only from test files
- Double setup is more than half the test, or you can't explain why the double is needed
- Faking "just to be safe"
