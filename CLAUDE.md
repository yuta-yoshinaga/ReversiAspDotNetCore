# ReversiAspDotNetCore

## Overview

ReversiAspDotNetCore is an ASP.NET Core 10 web application for playing Reversi. The C# application is in `ReversiAspDotNetCore/`; its static HTML, CSS, and JavaScript files are under `ReversiAspDotNetCore/wwwroot/`. The server stores game state in an ASP.NET Core session.

## Required tools

- Docker, or a host .NET SDK 10. `scripts/dotnet.sh` uses the host only when `dotnet --list-sdks` reports a 10.0 SDK; otherwise it runs the SDK 10.0 Docker image.
- Bash, Python 3, jq, git, and Node.js for repository scripts and hooks (`.claude/hooks/check-setting.test.sh`).
- Docker and curl to build and smoke test the application image.
- GNU Make is optional. Its targets only wrap the scripts and the Docker commands; `make run` serves the game on port 8080.

## Commands

```sh
bash scripts/dotnet.sh build ReversiAspDotNetCore.sln
bash scripts/lint.sh
bash scripts/test.sh
bash .claude/skills/coverage-gate/scripts/coverage-gate.sh
bash scripts/hooks-test.sh
scripts/shared-page.sh check # requires network access
scripts/shared-hooks.sh check # requires network access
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

- `ReversiController.cs`: the page sends every operation (`setSetting`, `reset`, `reversiPlay`, `resume`, `redraw`, `undo`) as a form to `POST /FrontController`. With no game the response is 409, invalid settings return 400, and requests from other sites return 403. `resume` continues an unfinished game when `mMode`, `mType`, `mPlayer`, and `mMasuCnt` match, and applies the other settings to it.
- `ReversiAspDotNetCore/Model/` contains game state and rules (`ReversiPlay`, `MyReversi`, and `ReversiSearch`), settings, board points and history, constants, and JSON callback/response types.
- A session stores only the settings and the moves (`SavedGame`), and the board is rebuilt from them for each command. State added to `ReversiPlay` or `MyReversi` must be restored by `SavedGame.ToPlay()`.
- An unfinished game is also stored in the `reversi-game` cookie and read only when the server has no game. `GameCookie.Decode` distrusts the value and replays every move to validate it. When changing cookie fields, use a new format number and continue reading earlier formats. Add any setting or state that affects a game to the cookie too.
- `Startup.cs` configures session storage with a 30 minute `IdleTimeout` and serves static files with `Cache-Control: no-cache`. It adds `X-Content-Type-Options: nosniff` and `Referrer-Policy: same-origin` to every response. Requests with `X-Forwarded-Proto: https` are treated as HTTPS, so both cookies have the `Secure` attribute.
- Hook command reading is centralized in `.claude/hooks/lib/shell_segments.py` `commands()`. The files in `.claude/hooks/shared-hooks.manifest` are copies from repo-standards at the commit in `scripts/shared-hooks.conf`: make changes in repo-standards first, then run `scripts/shared-hooks.sh sync <commit>` with a commit of its `main`. CI fails when a copy differs. `csharp-build-guard.sh` is specific to this repository.
- `ReversiAspDotNetCore/wwwroot/` is a copy of reversigo's `public/`. Make page changes in reversigo, then update this directory with `scripts/shared-page.sh sync <tag>`. The version is recorded in `scripts/shared-page.version`. The only page file specific to this repository is `check-setting.js`. The page uses `dialect: 'legacy'` for the older response format and supports the `resume`, `redraw`, `undo`, `changeSettings`, `Moves`, `GameResult`, and `Type3` features.
- `.github/workflows/api-docs.yml` generates the API documentation from the comments with `Doxygen/Doxyfile.doxy` and publishes it to https://yuta-yoshinaga.github.io/ReversiAspDotNetCore/ on every push to `develop`. Pull requests only generate it. A class, member, parameter, or return value without a description makes the generation fail. Do not commit `Doxygen/html/`.
- `ReversiSearch` is a port of reversigo's `internal/domain/ReversiSearch.go`, used by the levels 3 (fairly strong) and 2 (strong). Its budget counts the squares it looks at, not time. The tests compare its moves with those of reversigo in `ReversiAspDotNetCore.Tests/TestData/search-moves.txt`, so change both together.

## Testing

Tests use xUnit v3 in `ReversiAspDotNetCore.Tests/`. `scripts/test.sh` fails when no tests run. The coverage gate requires 80% coverage of changed executable lines in each changed in-scope C# file.

`RepliesTest` plays nine games and the refused commands on the real server with a fixed sequence of numbers, and compares the status, the cookies and the bytes of every reply with `TestData/replies.txt`.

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
- `master` deploys to the production URL listed in README.md. `develop` is not deployed anywhere: check a change locally with `make run` before a release.
- The Render service deploys only when a push changes one of its Build Filter paths: `Dockerfile`, `.dockerignore`, or `ReversiAspDotNetCore/**`. When the image build starts to use another file, add its path to the service too. Otherwise a change to that file alone is not deployed, and nothing reports it.
- The Render service uses `/` as the health check path. `render services update` clears the Build Filter when it is not given, so pass every `--build-filter-path` with each update and compare the service JSON before and after.
- `GET /version` returns `RENDER_GIT_COMMIT` as plain text, or `unknown` when unset. `scripts/verify-deploy.sh` and the Verify Deploy workflow compare production with `master`; keep its site file list aligned with the Render Build Filter. CI runs reversigo's browser test against the built image with `scripts/browser-test.sh`.
- `develop` and `master` require the five jobs of `ci.yml` and the three CodeQL checks (two `Analyze` jobs and `CodeQL`) to pass; `develop` also requires `Build API Docs`, which does not run for `master`. When a job is renamed, change the required checks in the branch protection too. Administrators can still bypass them; do not do that without an explicit instruction. The weekly shared page pull request comes from `GITHUB_TOKEN`, which may not start CI: close and reopen it to run the checks.
- The default `GITHUB_TOKEN` permission is read-only. A workflow that writes must declare its own `permissions`.
- Pushes and pull request merges require an explicit instruction from the user in that session.
- Renovate (`renovate.json`) opens dependency updates against `develop` every Monday from 00:00 to 09:00 Asia/Tokyo, seven days after a release at the earliest (except .NET image digests, which arrive without waiting because their release dates are unavailable), and never merges. Dependabot opens only security fixes. No pull request check tries the "release actions" group. Renovate tracks Doxygen from `DOXYGEN_TAG` in `.github/workflows/api-docs.yml`; its pull request changes the release and `DOXYGEN_SHA256` together. Only .NET versions with long-term support (even numbers) are offered; one pull request changes `TargetFramework`, both images in `Dockerfile`, and `scripts/dotnet.sh`, and the documents are changed by hand.

## Commit message format

Use Conventional Commits: `<type>[optional scope]: <description>`. Use a lowercase imperative description without a trailing period. Common types are `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, and `chore`. Mark breaking changes with `!` or a `BREAKING CHANGE:` footer. The hooks refuse `git commit -a`, `-p`, `--interactive`, and a commit with paths: add the files with `git add <file>` first.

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
