# Contributing to OpnCodex

OpnCodex is a WPF desktop client for local Ollama models. Bug reports, documentation fixes and small, focused code changes are welcome.

## Report a bug

1. Check the [known limitations](TESTS.md) and existing [issues](https://github.com/emiliaplays/opncodex/issues).
2. Describe the smallest example that reproduces the problem. Include the expected result and what actually happened.
3. Include your OpnCodex version, Windows version, display scale and, if relevant, your Ollama version and model tag. Use sample data and remove personal information.

Read the [security policy](SECURITY.md) before reporting a possible vulnerability. Keep credentials, private code, personal chats and unredacted screenshots out of public issues.

## Make a change

1. Fork the repository, clone your fork and create a branch for one change.
2. Install the .NET 10 SDK on Windows x64. Follow the [build and test guide](README.md#build-and-test).
3. Reproduce the issue with a small test fixture. For UI changes, check the minimum window width, a 1920 × 1032 desktop and increased display scaling. Check light and dark themes.
4. Exercise cancellation, missing permissions and saved state after a restart. Keep approval prompts explicit and describe any new network access.
5. Open a pull request against `main`. Explain what changed, how to verify it and which checks you ran. List any skipped tests. Use English for project documentation, default interface text and test descriptions.

## Source map

| Area | Files in `src/` |
| --- | --- |
| Window, chat and navigation | `Main.xaml`, `Main.cs`, `Shell.cs`, `SideChat.cs`, `Bindings.cs` |
| Preferences, accounts and appearance | `Preferences.cs`, `Sections.cs`, `Profile.cs`, `Appearance.cs` |
| SQLite, imports, summaries and sharing | `Storage.cs`, `Continuity.cs`, `Share.cs`, `Devices.cs` |
| Model catalog and inference | `Models.cs`, `catalog.json`, `Inference.cs`, `Ollama.cs` |
| Tools, Git, worktrees and reviews | `Agent.cs`, `Tools.cs`, `Coding.cs`, `Changes.cs`, `GitReview.cs`, `Reviewer.cs`, `PatchWorker.cs`, `Isolation.cs` |
| Computer Use and voice | `Desktop.cs`, `Fields.cs`, `WindowPreview.cs`, `Voice.cs` |
| Terminal, extensions and schedules | `ConPty.cs`, `TerminalAssets/`, `Extensions.cs`, `Plugins.cs`, `DotWorker.cs` |

The `profiles/` directory contains the three optional Ollama Modelfiles. Keep the model names in the catalog, documentation and tests in sync.

## Test and release boundaries

The project includes `tests/*.cs` only when built with `-p:Smoke=true`. The test harness uses its own database and temporary files. Use a disposable Windows session for desktop tests. Notepad may restore previous tabs. Use test documents and a separate browser profile.

Always build release packages without the smoke-test flag. Keep local databases, model weights, raw test logs, private screenshots and credentials out of Git and release archives. Include the [license](LICENSE), [third-party notices](NOTICE.md) and dependency license files when distributing the app.
