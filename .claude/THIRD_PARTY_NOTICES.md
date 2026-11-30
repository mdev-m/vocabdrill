# Third-party notices

The agent and skill definitions in `.claude/` are adapted from the following projects. Each adapted file names its source in a header comment. The full license texts are in [`licenses/`](licenses/).

| File in this repository | Source | Version | License |
|---|---|---|---|
| `skills/test-driven-development/SKILL.md` | [obra/superpowers](https://github.com/obra/superpowers) `skills/test-driven-development/SKILL.md` | `22f0b46` | MIT, Copyright (c) 2025 Jesse Vincent — [`licenses/superpowers-MIT.txt`](licenses/superpowers-MIT.txt) |
| `skills/test-driven-development/writing-good-tests.md` | [obra/superpowers](https://github.com/obra/superpowers) `skills/test-driven-development/writing-good-tests.md` | `22f0b46` | MIT, as above |
| `agents/test-writer.md` | [wshobson/agents](https://github.com/wshobson/agents) `plugins/tdd-workflows/commands/tdd-red.md` | `c96b5f6` | MIT, Copyright (c) 2024 Seth Hobson — [`licenses/wshobson-agents-MIT.txt`](licenses/wshobson-agents-MIT.txt) |
| `agents/implementer.md` | [wshobson/agents](https://github.com/wshobson/agents) `plugins/tdd-workflows/commands/tdd-green.md`, `tdd-refactor.md` | `c96b5f6` | MIT, as above |
| `agents/reviewer.md` | [anthropics/claude-plugins-official](https://github.com/anthropics/claude-plugins-official) `plugins/pr-review-toolkit/agents/code-reviewer.md`, `pr-test-analyzer.md` | `0fbfda5` | Apache License 2.0 — [`licenses/claude-plugins-official-Apache-2.0.txt`](licenses/claude-plugins-official-Apache-2.0.txt) |
| `skills/word-lists/` (layout: `SKILL.md`, `references/`, `scripts/`) | [anthropics/skills](https://github.com/anthropics/skills) `skills/skill-creator/SKILL.md`, sections "Anatomy of a Skill" and "Domain organization" | `e4bb5d9` | Apache License 2.0 — [`licenses/anthropic-skills-Apache-2.0.txt`](licenses/anthropic-skills-Apache-2.0.txt) |

## Modifications

All adapted files were modified for this project: examples rewritten in C# with xUnit, commands changed to `dotnet`, rules tied to `docs/spec.md` and the repository's commit workflow, and the TDD roles split into separate agents with write protection for `tests/`. The header comment of each file lists its specific changes.
