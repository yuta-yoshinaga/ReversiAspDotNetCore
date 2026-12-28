# Coverage gate

Run `scripts/coverage-gate.sh [base-ref]` before landing C# changes. The default base ref is `develop`.

The gate checks changed executable lines in `ReversiAspDotNetCore/**/*.cs`, excluding `Program.cs` and `Startup.cs`. It includes committed, staged, unstaged, and untracked changes. Each changed line with a Cobertura line entry must have at least 80% covered lines per file. Files without changed executable lines do not need a coverage threshold. The gate skips tests when no in-scope C# files changed.
