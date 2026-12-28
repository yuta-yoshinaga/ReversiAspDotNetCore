---
trigger: always_on
---
# C# Rules

- Preserve existing tabs, spaces, byte order marks, and line endings. Do not reformat legacy files as a whole.
- Run `bash scripts/lint.sh` and `bash scripts/test.sh` after C# changes.
- Use TDD: write a failing test, make it pass, then refactor.
- Keep tests deterministic. Do not depend on reset randomness or CPU move selection.
- `ReversiConst` is internal; repeat expected values in tests instead of making it public.
- Run the changed-line coverage gate for C# changes.
