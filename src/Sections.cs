namespace OpnCodex;

public partial class Main
{
    void BuildPage(string page)
    {
        var sub = page switch
        {
            "General" => "Set your composer language and other preferences",
            "Configuration" => "Defaults for tasks that run on this computer",
            "Appearance" => "Choose the colors and fonts you see in the app",
            "Computer use" => "Manage how OpnCodex uses applications on your computer",
            "Worktrees" => "Manage separate working copies of your projects",
            "Account" => "Review your local account details",
            "Usage & billing" => "Track local inference without a subscription",
            "Model Providers" => "Ollama and optional remote connections",
            "Notifications" => "Choose which notifications you get",
            "Automations" => "Prepare scheduled prompts for review",
            _ => pages.First(x => x.page == page).keywords
        };
        Title(page, sub);
        switch (page)
        {
            case "Account":
                Accounts();
                break;
            case "Parental controls":
                Note("No linked family service. A local profile is not a security boundary. Use separate Windows accounts for supervised use.");
                Setting("Family settings", "Open Windows family options", Btn("Windows settings", () => Process.Start(new ProcessStartInfo("ms-settings:family-group") { UseShellExecute = true })));
                Setting("Local restrictions", "Changes project permissions for this profile.", Btn("General", () => Page("General")));
                break;
            case "Trusted contact":
                Note("Private address book entry only. OpnCodex does not monitor conversations or send notifications to another person.");
                Field("trustedName", "Contact name");
                Field("trustedInfo", "Contact details");
                Setting("Remove contact", "Delete the local entry", Btn("Clear", () => { Set("trustedName", ""); Set("trustedInfo", ""); Page(page); }));
                break;
            case "Safety & wellbeing":
                Note("Local instructions only. Their effectiveness depends on the selected model.");
                Switch("sensitive", "Reduce sensitive content", "Include a request for non-graphic responses in model instructions.");
                Switch("allowShell", "Allow proposed commands", "Commands still require review. Does not sandbox Windows.", true);
                Switch("control", "Allow window actions", "Disable click, scroll and keyboard tools.", true, () => { if (!Enabled("control", true)) Disconnect(); });
                break;
            case "Usage & billing":
                Metrics();
                Heatmap();
                Section("Local model calls");
                foreach (var group in vault.All<Usage>(Scope("usage")).GroupBy(x => x.Tag))
                    Setting(group.Key, $"{group.Count()} calls · {group.Sum(x => x.Input):N0} input · {group.Sum(x => x.Output):N0} output · {group.Sum(x => x.Seconds):0.0} s");
                Note("Local counters come from Ollama. External bills, credits and OpenAI subscriptions are not connected.");
                break;
            case "General":
                Section("Permissions");
                Pick("access", "Default permissions", "Whenever a new project is opened.", "Ask before edits", "Read only", "Chat only");
                Switch("allowShell", "PowerShell tool", "Review every command. Approved processes run with your Windows account and can access files outside the project.", true);
                Setting("Windows Sandbox", File.Exists(SandboxExe) ? "Open selected project files in an offline Windows Sandbox." : "Windows Sandbox absent. Export an offline .wsb and selected files. Host tools remain separate.", Btn(File.Exists(SandboxExe) ? "Prepare" : "Export", OpenSandbox));
                Setting("Full access", "Unattended elevation is unavailable. Files and commands require approval.");
                Section("General");
                Setting("Folder for chats outside projects", Pref("folder", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "OpnCodex")), Btn("Change", () => { var d = new Microsoft.Win32.OpenFolderDialog(); if (d.ShowDialog() == true) { Set("folder", d.FolderName); Page(page); } }));
                Pick("editor", "Default file open destination", "Open files from Outputs and Sources", "Explorer", "Notepad", "VS Code");
                Pick("shell", "Integrated terminal shell", "The interactive shell preserves its directory and variables.", "PowerShell", "cmd.exe");
                Pick("language", "Composer language", "Chat welcome and placeholder. Other UI is English.", "English", "German");
                Switch("background", "Keep tasks running", "Minimize on close during tasks, downloads or while schedules exist. File → Exit always quits.");
                Switch("restore", "Last item", "Restore the most recent chat when starting.", true);
                Switch("sidePanel", "Always show outputs", "Show the right sidebar even when space is limited.", false, () => { panelVisible = Enabled("sidePanel") ? true : null; ResizeUI(null, null); });
                Setting("Launch at login", "Windows startup preferences", Btn("Open Startup Apps", () => Process.Start(new ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true })));
                Pick("autoarchive", "Automatically archive inactive chats", "Unpinned chats when reopening this profile.", "Never", "30 days", "90 days");
                break;
            case "Appearance":
                Section("Visual style");
                Pick("theme", "Surface", "Change chat and settings background.", "Graphite", "Black", "Midnight", "Light", "System");
                Pick("accent", "Accent", "Effort slider color", "Blue", "Green", "Violet");
                Pick("font", "Interface font", "", "Segoe UI", "Arial", "Calibri");
                Pick("fontSize", "Base text", "", "Normal", "Small", "Large");
                Pick("zoom", "Interface scale", "Adjust controls and text together.", "100%", "110%", "125%", "90%");
                Switch("reduceMotion", "Reduce motion", "Pause companion animation and popup transitions.", false, ApplyPrefs);
                Setting("Restore defaults", "Reset appearance for this profile", Btn("Reset", () => { foreach (var key in new[] { "theme", "accent", "font", "fontSize", "zoom", "reduceMotion" }) prefs.Remove(key); Set("theme", "Graphite"); ApplyPrefs(); Page(page); }));
                break;
            case "Notifications":
                Section("Desktop notifications");
                Switch("notify", "Taskbar notification", "Mark the window on completion when unfocused.", true);
                Switch("sound", "Completion sound", "Play the Windows notification sound on completion.");
                Setting("Test", "Try the current sound and notification settings", Btn("Test", () => Notify("Notification test")));
                break;
            case "Voice":
                Section("Dictation");
                Setting("Voice chat", "Temporary text and speech with your local model. No tools. Microphone starts with Listen.", Btn("Open", VoiceChat));
                Pick("voice", "Read aloud voice", "Windows speech synthesis", ["System default", .. Voices()]);
                Pick("recognizer", "Offline recognition", "Installed Windows language packs", ["System default", .. Languages().Select(x => x.Culture.Name).Distinct()]);
                Setting("Windows voice typing", "The microphone button uses Win+H. Windows may use an online service.", Btn("Speech settings", () => Process.Start(new ProcessStartInfo("ms-settings:speech") { UseShellExecute = true })));
                Setting("Read aloud", "Use the Windows speech synthesizer for the latest answer.", Btn("Play", Speak));
                break;
            case "Configuration":
                Section("Agent defaults");
                Pick("context", "Context limit", "Requested number of tokens. A larger value needs more memory.", "65536", "32768", "16384", "8192");
                Pick("keep", "Keep model loaded", "Release memory after inactivity.", "8m", "2m", "30m", "0s");
                Switch("compact", "Summarize older messages", "Use local inference to compress older context. Keep the entire transcript.", true);
                Switch("questions", "Follow-up questions", "Let the model ask for missing project requirements during a run.");
                Switch("adviser", "Independent reviewer", "Allow a separate local agent to check the task using read-only project tools.");
                Switch("patchWorker", "Isolated edits", "Allow an additional model to propose one change in its own Git worktree. Review creation and file contents separately.");
                Switch("parallel", "Parallel checks", "Run a code reviewer and a test reviewer together when consulted. Ollama may serialize requests.");
                Field("style", "Output instructions", "Respond in the language of the user.", true);
                Section("Runtime");
                Setting("Configuration scope", "Local profile · SQLite", Btn("Inspect", () => ViewText("Configuration", JsonSerializer.Serialize(prefs, new JsonSerializerOptions { WriteIndented = true }))));
                Setting("Tool diagnostics", "Installed command locations", Btn("Check", () => ViewText("Tools", string.Join("\n", new[] { "git.exe", "python.exe", "node.exe", "ollama.exe", "opencode.cmd", "wsl.exe" }.Select(n => n + "    " + (Environment.GetEnvironmentVariable("PATH")!.Split(';').Where(Path.IsPathFullyQualified).Select(p => Path.Combine(p, n)).FirstOrDefault(File.Exists) ?? "missing"))))));
                break;
            case "Personalization":
                Field("instructions", "Custom instructions", "", true);
                Switch("memory", "Use local notes", "Include your explicit notes in regular chats. Temporary chats exclude notes.");
                Field("notes", "Saved memories", "", true);
                Setting("Clear memories", "Your chat history is retained.", Btn("Clear", () => { if (Confirm("Clear saved notes?")) { Set("notes", ""); Page(page); } }));
                break;
            case "Mini & Pets":
                Setting("Mini", "Compose a prompt in a compact window.", Btn("Open mini", () => { Back(); Mini(); }));
                Pick("companion", "Companion", "An animated companion shows task state.", "◕‿◕", "ʕ•ᴥ•ʔ", "≧◡≦", "•ᴗ•");
                Setting("Pet", "Click the companion to return to the app.", Btn(pet == null ? "Show" : "Hide", () => { TogglePet(); Page(page); }));
                break;
            case "Keyboard shortcuts":
                Pick("enter", "Send message", "Shift+Enter inserts a new line.", "Enter", "Ctrl+Enter");
                BindingsPanel();
                break;
            case "Import":
                Setting("OpnCodex archive", "Import chats from a trusted ZIP. Existing IDs and usage counters stay unchanged.", Btn("Choose ZIP", RestoreZip));
                Setting("Last import", Pref("lastImport", "No imports yet."));
                Setting("Lokalwerk", Legacy, Btn("Import", () => { if (Confirm("Copy previous local chats? Existing IDs will be skipped.")) { var note = ImportLegacy(Legacy); LoadProfile(); Page(page); Alert(note); } }));
                Setting("Chat directory", "Read JSON chats in the previous local format. Only import trusted files.", Btn("Choose…", () => { var d = new Microsoft.Win32.OpenFolderDialog(); if (d.ShowDialog() == true) { var note = ImportLegacy(d.FolderName); LoadProfile(); Page(page); Alert(note); } }));
                Setting("Imported chats", "Remove imported copies only, including any subsequent edits to those chats.", Btn("Remove", () => { if (Confirm("Remove every imported chat from this profile?")) { foreach (var x in vault.All<Session>(Scope("chats")).Where(x => x.Imported)) Forget(x); LoadProfile(); Page(page); } }));
                break;
            case "Archived chats":
                var archives = vault.All<Session>(Scope("chats")).Where(x => x.Archived).ToList();
                if (archives.Count == 0)
                    Note("No archived chats.");
                foreach (var c in archives)
                    Setting(Shorten(c.Title, 60), c.Root, Bar(Btn("Restore", () => { c.Archived = false; vault.Put(Scope("chats"), c.Id, c); LoadProfile(); Page(page); }), Btn("Delete", () => { if (Confirm("Permanently remove this chat?")) { Forget(c); Page(page); } })));
                break;
            case "Device storage":
                Setting("Local backups", "Legacy import copies and sandbox snapshots", Btn("Browse", () => Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { home } })));
                Setting("Database and journal", Gb(new DirectoryInfo(home).GetFiles("opncodex.db*").Sum(f => f.Length)), Btn("Browse", () => Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { home } })));
                Setting("Chats", vault.All<Session>(Scope("chats")).Count + " stored locally", Btn("Archive", () => Page("Archived chats")));
                Setting("Ollama", inventory.Count + " model tags. Shared layers are not counted as separate disk usage.", Btn("Manage", () => Page("Models")));
                Setting("Worktrees", "Review project copies in Git.", Btn("Manage", () => Page("Worktrees")));
                break;
            case "Data controls":
                SnapshotSettings();
                Note("No OpenAI login or analytics. Ollama runs locally. Approved programs, MCP servers, Git, Windows speech and the browser may contact other services.");
                Switch("resumePull", "Resume interrupted downloads", "Retry previously confirmed, unfinished new downloads on launch if the tag is still missing. Cancelled downloads stay stopped.");
                Switch("pull", "Library downloads", "Allow explicit model downloads and updates.", true);
                Switch("web", "External browser requests", "Allow opening non-local websites in the integrated browser.");
                Switch("external", "Remote Ollama", "Allow manual requests to your configured server.");
                Setting("Export data", "ZIP with chat content, attachment paths and local metrics. May contain private data.", Btn("Export", ExportProfile));
                Setting("Archive all chats", "You can restore them individually.", Btn("Archive", () => { if (Confirm("Archive all active chats?")) { foreach (var c in vault.All<Session>(Scope("chats"))) { c.Archived = true; vault.Put(Scope("chats"), c.Id, c); } LoadProfile(); Page(page); } }));
                Setting("Delete all chats", "Permanent. Project files and Ollama remain in place.", Btn("Delete…", () => { if (Ask("Type DELETE to remove all chats") == "DELETE") { foreach (var c in vault.All<Session>(Scope("chats"))) Forget(c); LoadProfile(); Page(page); } }));
                break;
            case "Plugins":
                Gallery();
                Section("Installed skills");
                Setting("Add a skill", "Import Markdown instructions and insert them from +.", Btn("Add", InstallSkill));
                foreach (var text in vault.All<string>(Scope("skills")))
                    Setting(Shorten(text.Split('\n')[0], 55), "Local prompt", Bar(Btn("Use", () => { Back(); input.Text = text + "\n" + input.Text; }), Btn("Remove", () => { vault.Remove(Scope("skills"), Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(text)))); Page(page); })));
                Section("MCP · stdio");
                Setting("Local MCP server", Pref("mcp", "Select a trusted standalone executable."), Bar(Btn("Choose", () => PickExe("mcp")), AsyncBtn("Tools", () => Mcp(false)), AsyncBtn("Call", () => Mcp(true))));
                Switch("mcpAgent", "Allow agent requests", "Review the executable and arguments before each call. Only for projects with edit permission.");
                Setting("Disconnect", "Remove this profile’s configured MCP server.", Btn("Disconnect", () => { Set("mcp", ""); Set("mcpAgent", "0"); Page(page); }));
                ServerDirectory();
                Note("The server runs outside a sandbox. No automatic plugin installation.");
                break;
            case "Passwords":
                Note("Windows manages credentials. OpnCodex does not read or store website passwords. Use manual sign-in in your browser.");
                Setting("Credential Manager", "Open the Windows control panel", Btn("Open", OpenCredentialManager));
                break;
            case "Computer use":
                Switch("control", "Allow window actions", "Each input requires approval. Turn off to disconnect.", true, () => { if (!Enabled("control", true)) Disconnect(); });
                Pick("maskTop", "Hide top of capture", "Cover the top of window screenshots and block pointer actions there. The number refers to scaled image pixels. Check the preview first.", "Off", "48 px", "96 px", "144 px");
                Setting("Active window", target == 0 ? "No window connected" : Caption(target), Btn(target == 0 ? "Select" : "Disconnect", () => { Back(); SelectWindow(this, new()); }));
                if (target != 0)
                    Setting("Window preview", "View the screenshot or send individual approved actions.", Btn("Preview", WindowPreview));
                Setting("Always allowed apps", "None. Input stops if the target loses focus.");
                Switch("uia", "Accessible text", "Inspect control names and let the model target numbered text fields. Click and typing still require separate approval.");
                break;
            case "Appshots":
                Switch("capture", "Appshots", "Attach a single image from a selected window.", true);
                Switch("captureSound", "Play sound", "Play a confirmation sound after capture.");
                Setting("Destination", "Next message in the current chat", Btn("Capture", () => { Back(); Appshot(); }));
                break;
            case "Browser":
                Switch("browser", "Built-in browser", "WebView2 with a separate data folder per local profile.", true);
                Switch("web", "Allow external sites", "Otherwise only loopback pages are allowed by the navigation filter.");
                Setting("Web search", "Search DuckDuckGo and attach a reviewed excerpt from the browser.", Btn("Search", SearchWeb));
                Field("homepage", "Start address", "http://localhost:3000");
                Setting("Browser data", "Use Clear data inside the browser to remove its history and cookies.", Btn("Open", Browser));
                break;
            case "Cloud computer":
                Note("No hosted desktop or managed cloud browser is connected. Local browser data stays separate. You can connect to your own SSH host in Connections.");
                Setting("Connections", "Manual access to devices you control", Btn("Open", () => Page("Connections")));
                break;
            case "Hooks":
                Field("hook", "Post-task command", "", true, "A manual approval is required after each successful task.");
                Switch("hooks", "Offer after completion", "Show a command preview after successful project tasks. Never automatic.");
                break;
            case "Model Providers":
                Setting("Ollama", online ? "Local · " + serverVersion + " · 127.0.0.1:11434" : "Offline · start Ollama", Bar(AsyncBtn("Check", async () => { await Inventory(); Page(page); }), Btn("Models", () => Page("Models"), true)));
                Setting("Remote Ollama", "Optional text-only request to a server you control", Btn("Configure", () => Page("Codex Cloud")));
                break;
            case "Connections":
                Setting("WSL", "Open a local Windows Subsystem for Linux terminal.", Btn("Open", () => LocalShell(false)));
                Setting("SSH", "Launch Windows SSH. Sign in directly in the terminal.", Btn("Connect", () => LocalShell(true)));
                DeviceSettings();
                break;
            case "Codex Cloud":
                Note("Independent remote inference only. OpenAI Codex Cloud, remote workspaces and hosted repository workers are not connected.");
                Switch("external", "Remote Ollama", "Send only manually confirmed text to the configured endpoint.");
                Field("remoteModel", "Default remote model", Tag);
                Field("remote", "Server URL", "", false, "HTTPS or loopback. Never put credentials in the address.");
                Setting("Server", "No chat history, tool calls or automatic fallback.", Bar(AsyncBtn("Check", () => Remote(false)), AsyncBtn("Send prompt", () => Remote(true))));
                Environments();
                break;
            case "Code Review":
                Field("prGuide", "Draft pull request description", "", true);
                Setting("GitHub pull requests", "List open PRs, prepare reviews or publish a confirmed draft via gh.", AsyncBtn("Open", PullRequests));
                Field("review", "Review instructions", "Focus on correctness, regressions and missing tests.", true);
                Setting("Own Ollama reviewer", "Preview and edit a tracked diff before sending it to the selected server. No local tool access.", AsyncBtn("Review diff", ProviderReview));
                Setting("Local review", "Load changes against HEAD into the composer. Inspect before sending.", Btn("Prepare", ReviewDiff));
                break;
            case "Git":
                Field("prefix", "Branch prefix", "opncodex/");
                Setting("Repository", "Status, diff, branches, stage, commit, fetch and normal push.", Btn("Open Git", GitPage));
                Setting("Pull requests", "Use the repository host to publish and merge. Force pushes are not offered.");
                break;
            case "Worktrees":
                Setting("Worktree root", Path.Combine(home, "worktrees"));
                Setting("Current repository", s.Root == "" ? "Open a project first." : s.Root, Btn("Manage", GitPage));
                Setting("Recovery", "Only clean, unlinked, managed worktrees are eligible for removal.", AsyncBtn("Review", ManageTrees));
                break;
            case "Automations":
                SchedulePage();
                break;
        }
    }
}
