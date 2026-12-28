# ReversiAspDotNetCore

## Overview

ReversiAspDotNetCore is an ASP.NET Core 3.1 web application for playing Reversi. The C# application is in `ReversiAspDotNetCore/`; its static HTML, CSS, and JavaScript files are under `ReversiAspDotNetCore/wwwroot/`. The server stores game state in an ASP.NET Core session.

## Required tools

- Docker, or a host .NET SDK 3.1. `scripts/dotnet.sh` uses the host only when `dotnet --list-sdks` reports a 3.1 SDK; otherwise it runs the SDK 3.1 Docker image.
- Bash, Python 3, jq, and git for repository scripts and hooks.
- Docker and curl to build and smoke test the application image.
- GNU Make is optional. Its targets only wrap the scripts and the Docker commands; `make run` serves the game on port 8080.

## Commands

```sh
bash scripts/dotnet.sh build ReversiAspDotNetCore.sln
bash scripts/lint.sh
bash scripts/test.sh
bash .claude/skills/coverage-gate/scripts/coverage-gate.sh
bash scripts/hooks-test.sh
docker build -t reversiaspdotnetcore .
scripts/smoke-image.sh reversiaspdotnetcore
make build
make run
make test
make lint
make coverage
make hooks-test
```

## Architecture

- `ReversiAspDotNetCore/ReversiController.cs` exposes the `setSetting`, `reset`, and `reversiPlay` operations used by the browser. It serializes replies as JSON and saves `ReversiPlay` in the session with Newtonsoft.Json.
- `ReversiAspDotNetCore/Model/` contains game state and rules (`ReversiPlay`, `MyReversi`, and `ReversiAnz`), settings, board points and history, constants, and JSON callback/response types.
- `Startup.cs` configures session storage with a 10 second `IdleTimeout`.
- `ReversiAspDotNetCore/wwwroot/` contains the served page and its browser assets.

## Testing

Tests use xUnit in `ReversiAspDotNetCore.Tests/`. `scripts/test.sh` fails when no tests run. The coverage gate requires 80% coverage of changed executable lines in each changed in-scope C# file.

Keep tests deterministic. Do not rely on `Random` used during reset or on CPU move selection. `ReversiConst` is internal to the application, so tests write the expected values directly instead of referencing those constants.

## Self-review checklist

1. Run `bash scripts/lint.sh` and `bash scripts/test.sh` for backend changes.
2. Run `bash scripts/hooks-test.sh` for hook, workflow, or repository instruction changes.
3. Run the coverage gate for C# changes and review its changed-line result.
4. Build the Docker image and run `scripts/smoke-image.sh <image>` when Docker is available.
5. Review the diff for unintended files and confirm documented paths and commands exist.

## Git workflow

- `develop` is the default branch and the target for pull requests.
- Pushing to `master` triggers `release-tag.yml`, which creates a version tag and a GitHub Release.
- README.md lists the Render production and dev URLs. Which branch deploys to each URL has not been verified.
- Pushes and pull request merges require an explicit instruction from the user in that session.

## Known issues

- `docker-compose.yml` points to the nonexistent `ReversiAspDotNetCore/Dockerfile`. `docker compose build` therefore fails; use the root `Dockerfile` directly.
- `MyReversi.checkPara` includes the upper boundary, so it accepts a location one cell beyond the board. On a 20x20 board a move at (20,0) reads outside the array and the server answers 500. reversigo has already fixed this.
- .NET Core 3.1 is out of support. Upgrade it in a separate change with approval.

## Commit message format

Use Conventional Commits: `<type>[optional scope]: <description>`. Use a lowercase imperative description without a trailing period. Common types are `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, and `chore`. Mark breaking changes with `!` or a `BREAKING CHANGE:` footer.

## Core principles

- Find the root cause and keep changes focused.
- Add or update a unit test with implementation changes.
- Keep tests deterministic and make failures easy to understand.
- Preserve existing file encoding, byte order mark, line endings, tabs, and spacing when editing legacy files.

## Skill routing

- Coverage analysis and coverage improvement: `.claude/skills/coverage-gate/SKILL.md`.
- Preparing and landing a pull request: `.claude/skills/land-pr/SKILL.md`. Merge only after an explicit instruction in the current session.
- Demonstrating that a test catches a regression: `.claude/skills/mutation-proof/SKILL.md`.
- Reviewing tests for assertions that pass without checking behavior: `vacuous-test-hunter` agent.
- C#-specific development rules: `.claude/rules/csharp.md`.
- Repository acceptance check: run `.claude/receipt-check.sh` directly.
