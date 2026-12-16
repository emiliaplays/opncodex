# OpnCodex test coverage and limitations

## Version 0.10.1 — English interface and documentation

This patch updates the Windows interface, model catalog, approval prompts, project documentation and offline guide. The language checks in `tests/EnglishUi.cs` use a separate test profile and require no downloaded model. They exercise the default English composer, example prompts, settings pages, catalog, preference compatibility and review buttons.

[All 47 interface checks passed](tests/english-ui.txt) on December 17, 2026. The earlier model and live desktop results below describe **0.10.0**. They are historical evidence for that build. The English patch has its own focused checks.

## Version 0.10.0 — original integration run

On December 16, 2026 the Windows x64 test machine ran WPF on .NET 10 with Ollama 0.40.6, an RTX 3060 with 12 GiB of VRAM and 32 GB of RAM. Sol and Astra refer to local Gemma profiles.

| Suite | Result | Record |
| --- | --- | --- |
| General integration | 200 checks passed, ending in `DONE` | [Sanitized results](tests/results.txt) |
| Notepad and Microsoft Edge | 12 checks passed across six tasks, ending in `REAL DONE` | [Sanitized results](tests/real-apps.txt) |

The tests use a separate database, a temporary project and dedicated test windows. A page check verifies that the view can render. It does not exercise every button or combination of settings.

## Feature coverage

| Phase | Included | Limits |
| --- | --- | --- |
| P0 | Standalone app and data folder, SQLite, JSON import with backups, ZIP import with rollback, source and license | Imports are manual. ZIP restores chat text without file links. The app uses a single WPF project with separate modules. |
| P1 | 34 views, profile and credits, model catalog, download state, command menu, 18 editable shortcuts, themes and zoom | Interrupted downloads can optionally resume. Windows Sandbox requires separate preparation and launch. |
| P2 | Chats, drafts, temporary sessions, archive, branching, side chat, metrics, export, event log, inference worker and local summaries | One main task and one side chat. Resume interrupted tasks manually. Sharing uses files or a temporary link on the same PC. |
| P3 | File tools, search, comparisons, undo, Git hunks, worktrees, recovery references, GitHub CLI, terminal, Computer Use, Appshots and two local reviewers | Reviewers have read-only tools. Git and PowerShell run as the Windows user. Isolated edits cover one file. Desktop input requires approval. |
| P4 | Local stdio MCP servers, six built-in skills, Markdown skills, post-task commands, browser search and quotes, notes, scheduled tasks and voice chat | No external marketplace. Start and review voice input individually. Optional background processing handles text and drafts. |
| P5 | Mini window, animated companion, Windows Credential Manager link, WSL, SSH, scaling, reduced motion and encrypted chat transfers | Pair devices on both sides. No inbound remote control or built-in password vault. |
| P6 | User-configured Ollama endpoints, remote text and diff review, local contact fields and Windows family settings | No hosted worker, cloud browser, family monitoring, emergency notifications, account linking, subscription billing or public sharing service. |

## Integration checks

- **Interface.** Rendered all 34 views, filtered settings, checked conflicts across 18 shortcuts, switched themes and tested 125% zoom. Inspected screenshots of the app and About page.
- **Storage.** Imported valid and broken JSON, checked backup and duplicate detection, restored a ZIP and rolled back a partially read archive. Tested separate profiles, interrupted-run markers, branching, archiving, drafts and temporary chat.
- **Git and terminal.** Created a repository, commit, worktree and two separate changes. Staged and unstaged a single hunk. Checked clean and modified directories, PowerShell, ConPTY session state and shutdown, and xterm in WebView2.
- **File tools.** Checked project boundaries, denied and approved writes, reloaded edits, refused undo after an external edit and restored original bytes. Captured a test window and rejected a closed target.
- **Extensions.** Used a local stdio MCP server to list and call tools, simulate a crash and check read-only restrictions. Tested multiple server entries, tool routing and revocation. Checked local HTML, search query encoding, installed speech synthesis and the desktop companion.
- **Models.** Streamed downloads from a local HTTP fixture with success, failure, malformed JSON and cancellation. Tested duplicate starts, simulated disk space, interrupted jobs and retry. Created, inspected and removed a temporary Gemma 4 tag.
- **Inference.** Each profile used `read_file` to retrieve unknown text from a fixture. Tests also covered a side chat during a main run, a long synthetic history, local summaries, two reviewers, event records and usage counters. These checks do not establish parity with any hosted GPT model.
- **Sharing.** Checked escaped HTML, real IPv4 loopback requests, invalid paths, response headers, expiry and revocation. Tested two profiles, key reopening, encrypted exchange, a wrong recipient, a revoked sender and a modified file on one PC.
- **Remote requests.** Blocked disabled connections and unsuitable server addresses. Saved a local endpoint and verified the JSON received by a loopback test server. No external accounts were used.
- **Isolation.** Checked the generated WSB file, network and clipboard settings, read-only mapping and selected files. Windows Sandbox was unavailable on the test PC. Removed and restored a clean temporary worktree using a recovery reference, protected a modified copy and rejected ambiguous replacements. A model edited only the test worktree after two approvals.
- **Scheduling.** Tested due, paused and missed schedules, cancelled worker startup, background mode on and off, duplicate claims and direct local generation through the worker routine.

## Computer Use in Notepad and Edge

Each profile completed one Notepad task and one Edge task. Each task had two checks. The first verified the exact target and text in the proposed tool call. The second checked what the application received.

| Profile | Saved Notepad text | Edge field and value |
| --- | --- | --- |
| `local-sol:6.2` | Test-Lime-721 | Lime · Test-Lime-721 |
| `local-astra:6.2` | Test-Pear-722 | Pear · Test-Pear-722 |
| `local-astra:6.3` | Test-Mint-723 | Mint · Test-Mint-723 |

Edge used an isolated profile in app mode with a local form and no external submission. Notepad opened three empty files and also restored previous tabs. The records exclude screenshots of Notepad.

Each model received a window image, a list of editable controls and a prescribed text value. It selected a field and supplied the text through `window_fill`. The test harness accepted only the expected application, window, field index and exact text. It handled test confirmations and received help activating windows during application switches.

OpnCodex moved the pointer, clicked, checked the UI Automation identifier and keyboard focus, and sent Windows keyboard events. The test harness pressed Ctrl+S in Notepad and compared the saved file. The Edge form reported the selected field and value through its window title.

These tests demonstrate targeted input. The models did not plan the save step or navigate freely. Capture masking and rejection of unapproved field numbers were checked separately.

## Additional desktop fixture

A separate Windows process hosted a target with a random identifier. An initial attempt stopped safely when the window lacked focus. The runner was then brought to the foreground. The test harness verified the process, window and target identifier before answering test dialogs. The release build excludes this harness.

- The production input routine sent Windows mouse and keyboard events. The test checked Unicode typing, Ctrl+A, Backspace, submission, scrolling, right-click, double-click and hover. Windows UI Automation verified the final field value.
- Sol 6.2 received the window image and accessible controls with coordinates. The test allowed one model-requested click inside the known Verify button area. The counter reached five. Other actions were scripted. Image-only target recognition was outside the test scope.
- A denied action and a disconnect immediately after approval left the count unchanged. No real password or sign-in forms were used.

## Outside the live test scope

The original run did not cover large registry downloads across a restart, a physically full disk, production model updates, real Git pushes from the app, remote pull requests, cleanup outside the test repository, third-party MCP servers, SSH, WSL, external Ollama, web search, microphone input, additional desktop apps, background worker startup on exit, a live Sandbox guest, a second Windows account, multiple monitors or Windows DPI changes.

See the [build and test instructions](README.md#build-and-test) to reproduce the checks.
