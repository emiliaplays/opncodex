<h1 align="center">OpnCodex</h1>

<p align="center">
  <strong>A Windows coding assistant powered by your local Ollama models</strong><br>
  Ask questions about a project, inspect file changes and guide desktop apps from one chat.
</p>

<p align="center">
  <a href="https://github.com/emiliaplays/opncodex/releases/download/v0.10.1/OpnCodex-0.10.1-win-x64.zip"><strong>Download for Windows x64</strong></a>
  &nbsp; · &nbsp; <a href="#installation">Installation</a>
  &nbsp; · &nbsp; <a href="#ollama-profiles">Model profiles</a>
  &nbsp; · &nbsp; <a href="https://github.com/emiliaplays/opncodex/releases/tag/v0.10.1">Release notes</a>
</p>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/workspace.png">
  <source media="(prefers-color-scheme: light)" srcset="docs/screenshots/workspace-light.png">
  <img src="docs/screenshots/workspace.png" width="100%" alt="OpnCodex showing a sample weather project, a request to add Fahrenheit support and a three-file change summary with View changes and Undo">
</picture>

*OpnCodex with a sample project. [Dark view](docs/screenshots/workspace.png) · [Light view](docs/screenshots/workspace-light.png)*

**English edition · Preview 0.10.1** · Windows x64 · WPF and .NET 10 · [Apache 2.0](LICENSE)

OpnCodex runs without an OpenAI account or API key. It is an independent open-source project with no affiliation with OpenAI. Astra and Sol are names for local Gemma presets. The download includes their configuration files and excludes model weights.

## Installation

### 1. Prepare Windows

| Component | When you need it |
| --- | --- |
| [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) | Required to run the app. Under **.NET Desktop Runtime**, choose the **Windows x64** installer. |
| [Ollama for Windows](https://ollama.com/download/windows) | Required for local chat. Install it and start Ollama. |
| [WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) | Required for the embedded browser and interactive terminal. If missing, use the Evergreen Bootstrapper. |
| [Git for Windows](https://git-scm.com/download/win) | Required for Git operations, diffs and worktrees. Pull requests also require an authenticated [GitHub CLI](https://cli.github.com/). |

### 2. Download and launch

1. Download **[OpnCodex-0.10.1-win-x64.zip](https://github.com/emiliaplays/opncodex/releases/download/v0.10.1/OpnCodex-0.10.1-win-x64.zip)**. Choose the Windows ZIP under **Assets** if you are on the release page.
2. In File Explorer, right-click the ZIP and choose **Extract All**. Keep the DLLs and subfolders together.
3. Open the extracted **OpnCodex-Windows** folder and run **OpnCodex.exe**. The offline guide is in [Start.md](Start.md).

Upgrading from 0.10.0? Exit the old app and extract the new archive into a fresh folder. Existing chats and preferences stay in your Windows profile.

<details>
<summary>Verify the download with SHA-256</summary>

Open PowerShell in the folder containing the downloaded ZIP and run

```powershell
Get-FileHash .\OpnCodex-0.10.1-win-x64.zip -Algorithm SHA256
```

Compare the full hash with the Windows entry in [OpnCodex-0.10.1-SHA256.txt](https://github.com/emiliaplays/opncodex/releases/download/v0.10.1/OpnCodex-0.10.1-SHA256.txt). The other entry covers the separately packaged source ZIP. GitHub also generates its own source archives.

</details>

### 3. Choose a model

Press **Ctrl+M** to open **Settings → Coding → Models**.

- **Already have a model?** Open **Installed** and click **Use** next to a chat model.
- **Starting from scratch?** Pick a model in **Discover** and click **Download**. You can also use **+ Tag** to enter a library tag such as `gemma4:e4b`. Check the model license, size and available memory first. Follow progress under **Downloads**, then return to **Installed**.
- **Want the tested presets?** Follow the [Ollama profile instructions](#ollama-profiles) below. Other local chat models work without these profiles.

Use **••• → Set as default** for new chats. Existing chats remember their own selection. Choose a tool-capable model for project tasks. For Computer Use, choose one that also supports images.

### 4. Try your first task

Press **Ctrl+O** and choose a trusted project folder. Start with a question that leaves your files untouched.

> Find the entry point, explain how to run this project and tell me which file to read first. Leave the files unchanged.

Then try a small edit with **Ask before edits** enabled. Review the request before approving it. Select **View changes** in the response to compare the files. **Undo** applies to the most recent built-in file edit. Shell commands and Git operations have separate effects.

## Inside the app

| [![Computer Use settings showing input approval, capture masking and accessible text](docs/screenshots/computer-use.png)](docs/screenshots/computer-use.png) | [![Appearance settings showing the light theme, accent, font, interface scale and reduced motion](docs/screenshots/appearance.png)](docs/screenshots/appearance.png) |
| --- | --- |
| **Computer Use** · Pick one window, mask the top of its preview and review input requests. | **Appearance** · Choose a theme, change the font and scale, or reduce motion. |

| Task | Where to start |
| --- | --- |
| Explore a codebase | Open a project, attach files or paste an image. Use **Read only** for investigation or **Chat only** to keep project tools off. |
| Review a change | Open **Git** for status, diffs, individual hunks, branches and worktrees. **Configuration → Independent reviewer** enables a second local review with read-only project tools. |
| Try an isolated edit | Enable **Configuration → Isolated edits**. Ask for one tracked file to be changed in a separate Git worktree. Review the proposal and decide whether to merge it. |
| Run a command | Open **View → Terminal** for an interactive PowerShell or Command Prompt session. **Single command** runs one command. |
| Keep a second conversation | Open a side chat, branch from an answer, search history or save a response as Markdown. |
| Extend a workflow | **Plugins** supports built-in skills, your own Markdown instructions and local stdio MCP servers. **Dot** schedules prompts. |
| Share a conversation | Export an HTML snapshot, create a 15-minute link on this PC or exchange an encrypted chat file with a paired Windows device. |

## Ollama profiles

The three optional [Modelfiles](profiles/) define instructions and generation settings. The GPT labels in the interface are aliases. You can inspect the underlying Ollama tag in the model picker.

| Profile | Ollama tag | Base model | Suggested use |
| --- | --- | --- | --- |
| **Astra 6.2** | `local-astra:6.2` | `gemma4:26b` | The default preset for multi-file edits and tests |
| **Sol 6.2** | `local-sol:6.2` | `gemma4:26b` | Focused changes and short iterations |
| **Astra 6.3** | `local-astra:6.3` | `gemma4:31b` | Larger reviews and debugging when more memory is available |

The two 6.2 profiles share base weights. On the test PC with a 12 GB RTX 3060 and 32 GB of RAM, Astra 6.3 was slower. Hardware requirements vary by model. Check [Gemma 4 sizes and terms](https://ollama.com/library/gemma4) before downloading.

Open PowerShell in **OpnCodex-Windows** or the repository root. Run `ollama list` first. Creating an existing tag can replace its configuration for every local Ollama client.

**Astra 6.2 and Sol 6.2**

```powershell
ollama pull gemma4:26b
ollama create local-astra:6.2 -f .\profiles\local-astra-6.2.Modelfile
ollama create local-sol:6.2 -f .\profiles\local-sol-6.2.Modelfile
```

**Astra 6.3**

```powershell
ollama pull gemma4:31b
ollama create local-astra:6.3 -f .\profiles\local-astra-6.3.Modelfile
```

Return to **Models → Refresh → Installed** and click **Use**. The app also supports **Download base → Create profile** with your own instructions. Use the commands above to reproduce the bundled settings.

<details>
<summary>Model controls, downloads and updates</summary>

Click the model name in the composer to adjust effort. Click the name inside the popover to switch models. Minimal and Low disable thinking on supported models with a boolean thinking switch. Higher levels increase the output budget. The app limits output to half the context window.

Retry interrupted transfers from **Downloads**. Ollama handles reuse of partial layers. **Data controls** can resume interrupted downloads on startup. You can create a backup tag before an update. **Unload** releases memory. **Remove tag** affects all local Ollama clients. If you also use OpenCode, configure its Ollama provider and tags separately.

</details>

## Computer Use

Start with an empty Notepad document. Use a test window without private tabs or sensitive text.

1. Open **Settings → Integrations → Computer use**. Enable **Allow window actions** and **Accessible text**.
2. Next to **Active window**, choose **Select** and pick the test document. Click its name in the sidebar to preview the captured window.
3. Select **Controls** to inspect accessible fields. Choose the editor, enter a short line and select **Fill field**. Review the click and typing separately.
4. You can also ask the model to perform the same task in chat. Select **Disconnect** when you finish.

> Find the editable field in the connected document and type “Hello from OpnCodex”. Leave the document unsaved.

The preview supports pointer movement, clicks, scrolling and single-line input. Field entry is limited to 500 characters. If the window changes, refresh the preview and inspect the controls again. **Hide top of capture** masks the selected strip and blocks clicks there. Window titles and accessible names can still contain private information.

> [!IMPORTANT]
> While a window is connected, requests can include its screenshots. Disconnect before entering secrets. Use **Appshot** for a single capture. Shell commands run under your Windows account. Review each action and use trusted projects only.

## Keyboard shortcuts

| Shortcut | Action | Shortcut | Action |
| --- | --- | --- | --- |
| **Ctrl+N** | New chat | **Ctrl+Shift+N** | Temporary chat |
| **Ctrl+O** | Open project | **Ctrl+M** | Models |
| **Ctrl+K** | Find a chat | **Ctrl+Shift+K** | Command menu |
| **Ctrl+,** | Settings | **Ctrl+Shift+G** | Git |
| **Ctrl+Shift+J** | Side chat | **Ctrl+Shift+I** | Appshot |
| **Shift+Enter** | Insert a line break | **Esc** | Stop the current task |

During a response, **Enter** queues a follow-up. **Ctrl+Enter** sends a correction at the next tool step or as a follow-up. Stopping a task leaves completed changes in place. Customize bindings under **Keyboard shortcuts**.

## Local data and optional connections

OpnCodex connects to Ollama at `http://127.0.0.1:11434`. The app stores chats, attachment paths, usage records and edit backups in an **unencrypted** SQLite database at `%LOCALAPPDATA%\OpnCodex\opncodex.db`. Profiles share your Windows account. Exit the app fully and back up the entire data folder before moving or resetting it.

<details>
<summary>Sharing, imports and paired devices</summary>

A snapshot link is available on this PC for 15 minutes. Anyone on the PC with the link can read the snapshot until it expires or is revoked. Review HTML files and ZIP exports before sharing them. Imported ZIP chats open without project access. A chat export is only a partial backup.

For offline transfers, export a public profile card from **Connections** on each Windows PC. Exchange the cards, choose **Pair** on each device and compare fingerprints through a separate trusted channel. Select a saved chat, review **Export chat** and transfer the encrypted `.opnchat` file manually. Use **Open file** on the receiving device. Unpairing cannot recall existing copies.

</details>

<details>
<summary>Network access, tools and background work</summary>

Model downloads contact the Ollama registry. Web search sends queries to DuckDuckGo. External browser navigation, Windows dictation, Git remotes and third-party tools can contact external services. Use trusted MCP programs and review arguments before allowing a tool to run.

**Codex Cloud** is the settings page for a server you control. **Code Review → Own Ollama reviewer** lets you inspect and edit up to 25,500 characters of tracked changes against HEAD before you confirm submission. Regular local chats stay on the local provider.

**Dot** normally prepares drafts while the app is open. Automatic generation and **Continue Dots after exit** are optional. Background text tasks run without project tools. **General → Windows Sandbox** can prepare a separate, read-only project copy for a manual guest session. Ordinary commands still run on the host.

</details>

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| Ollama appears offline | Start Ollama, run `ollama list` in PowerShell, then open **Model Providers → Check**. Verify that the local service listens on port 11434. |
| The default model is missing | Press **Ctrl+M**, select an installed chat model and set it as the default, or create the bundled profiles above. |
| The app asks for a runtime | Install the **x64 Desktop Runtime** for .NET 10. Extract the full ZIP again if files are missing. |
| The browser or terminal is blank | Check the WebView2 Runtime installation. |
| A connected window stops accepting input | Restore the window, check focus, refresh the preview and inspect the fields again. Protected windows may block capture. |
| A model runs slowly | Unload unused models and try a smaller model or a lower effort setting. |

## Build and test

Install the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) on Windows. Run these commands in PowerShell from the repository root.

```powershell
dotnet publish src/OpnCodex.csproj -c Release -r win-x64 --self-contained false -o build/app
Copy-Item README.md, Start.md build/app/
Copy-Item docs build/app/ -Recurse -Force
New-Item -ItemType Directory -Force build/app/tests | Out-Null
Copy-Item tests/*.txt build/app/tests/
Copy-Item profiles build/app/ -Recurse -Force
Copy-Item src/TerminalAssets/*-LICENSE.txt build/app
Copy-Item LICENSE, NOTICE.md, TESTS.md, SECURITY.md, CONTRIBUTING.md, WebView2-LICENSE.txt, WebView2-NOTICE.txt build/app
```

Run `build\app\OpnCodex.exe`. Version 0.10.1 passed [47 English interface checks](tests/english-ui.txt). The original 0.10.0 preview passed [200 integration checks](tests/results.txt) and [12 checks in Notepad and Edge](tests/real-apps.txt) across the three profiles. See [test coverage and limitations](TESTS.md) for the scope of the original run.

<details>
<summary>Run the Windows integration suite</summary>

Use a disposable test session with Git for Windows in its default location, Ollama running and all three profiles installed. Test builds use a separate data directory under `%TEMP%\OpnTests` and a temporary Git repository. Keep the test build separate from the release build.

```powershell
dotnet publish src/OpnCodex.csproj -p:Smoke=true -c Release -r win-x64 --self-contained false -o build/test
$env:OPN_TEST_DIR = (Resolve-Path build/test).Path
Start-Process build/test/OpnCodex.exe -Wait
Get-Content build/test/opn-tests.log
```

For the 0.10.1 interface checks alone, set `$env:OPN_ENGLISH_UI = '1'` before starting the test app. This mode works without downloaded models and ends with `ENGLISH UI DONE`. Remove that variable before running the other suites.

The standard run ends with `DONE`. Set `OPN_QUICK=1` for a Sol-only agent run. `OPN_PROFILE_TEST=1` creates and removes a temporary Ollama tag and tests isolated edits.

For desktop input tests, set `OPN_DESKTOP=1` and optionally `OPN_VISION=1`. Activate the OpnCodex Input Test Runner within 90 seconds and leave the mouse and keyboard idle.

For the separate real-app suite, use `OPN_REAL_APPS=1` alone alongside `OPN_TEST_DIR`. Use an unlocked test desktop with no private documents. Notepad may restore old tabs. The test creates new files and a separate Edge profile. Follow the runner's focus prompts and look for `REAL DONE` in the log. Only the test build includes automatic approvals restricted to test targets.

</details>

## Project

- **glitchbyemilia (Emilia Blau)** — Project lead and developer
- **codex (GPT-6.3 Astra)** — AI development assistance

[Contributing](CONTRIBUTING.md) · [Security notes](SECURITY.md) · [Third-party notices](NOTICE.md) · [Apache License 2.0](LICENSE)
