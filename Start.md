# OpnCodex 0.10.1 for Windows x64

OpnCodex is an independent desktop app for local Ollama models. You can use it without an OpenAI account or API key. Model weights are downloaded separately.

## 1. Install the requirements

- Install the .NET 10 Desktop Runtime for Windows x64.
  https://dotnet.microsoft.com/en-us/download/dotnet/10.0
- Install Ollama for Windows and start it.
  https://ollama.com/download/windows
- The interactive terminal and built-in browser need the WebView2 Runtime.
  https://developer.microsoft.com/en-us/microsoft-edge/webview2/
- Install Git for Windows if you want to use Git reviews and worktrees.
  https://git-scm.com/download/win

## 2. Open the app

Extract the entire Windows ZIP with Extract All. Open OpnCodex-Windows and run OpnCodex.exe. Keep all files together, including the DLLs and subfolders.

If you are upgrading, exit the previous app and use a fresh folder. Existing chats and preferences stay in your Windows profile.

## 3. Choose a local model

Press Ctrl+M to open Models. Choose Installed and click Use next to a chat model. To download a model, open Discover and select Download. You can also use + Tag to enter a library tag such as gemma4:e4b. Check size, memory requirements and licensing before downloading.

Select Set as default from the model's three-dot menu to use it for new chats. Existing chats remember their own model. Choose a tool-capable model for project tasks. For Computer Use, choose a model with both vision and tools.

If Ollama appears offline, run "ollama list" in PowerShell, check that Ollama is running at http://127.0.0.1:11434 and select Model Providers, then Check.

## 4. Try a project

Press Ctrl+O and choose a trusted project folder. Use Read only to explore a codebase. Try asking "Where does this application start, and how do I run it?"

Switch to Ask before edits when you want to make changes. Check the proposed contents before approving. View changes compares files. Undo applies to the most recent built-in edit. Shell and Git commands run under your Windows account and have separate effects.

## Optional Astra and Sol profiles

Astra and Sol are local names for Gemma 4 profiles. The two 6.2 profiles share the 26B base. Astra 6.3 uses the larger 31B model. To reproduce them, open PowerShell in the folder containing OpnCodex.exe and the profiles directory.

Run "ollama list" first. Creating an existing tag may replace its configuration for every Ollama client on this PC.

For Astra 6.2 and Sol 6.2, run

    ollama pull gemma4:26b
    ollama create local-astra:6.2 -f .\profiles\local-astra-6.2.Modelfile
    ollama create local-sol:6.2 -f .\profiles\local-sol-6.2.Modelfile

For Astra 6.3, run

    ollama pull gemma4:31b
    ollama create local-astra:6.3 -f .\profiles\local-astra-6.3.Modelfile

Return to Models, click Refresh, open Installed and select Use.

## Computer Use

Start with a blank Notepad document. In Settings, open Computer use. Enable Allow window actions and Accessible text. Select the test window and click its name in the sidebar to inspect the preview. Use Controls to choose an editable field, then try Fill field with one short line. Review the click and keyboard input separately.

Each request can include the connected window image. Disconnect before entering secrets. Window titles and accessible names may still reveal private information even when the top of the capture is hidden.

## Data and help

Chat history is stored unencrypted in %LOCALAPPDATA%\OpnCodex\opncodex.db. Exit the app fully and back up the entire data folder before moving or resetting it.

Press Ctrl+, for settings, Ctrl+Shift+K for the command menu and Esc to stop a task. Completed changes remain in place.

See README.md for screenshots and the full guide, SECURITY.md for precautions, TESTS.md for checks and limitations, and NOTICE.md for third-party licenses.

https://github.com/emiliaplays/opncodex
