using System.Windows.Interop;
using System.Net;
namespace OpnCodex;

public partial class Main
{
    static string outdir = Environment.GetEnvironmentVariable("OPN_TEST_DIR") ?? Path.GetTempPath();
    static void Log(string text) => File.AppendAllText(Path.Combine(outdir, "opn-tests.log"), text + Environment.NewLine);
    static void Check(bool ok, string name)
    {
        if (!ok)
            throw new Exception("FAILED: " + name);
        Log("PASS " + name);
    }
    async Task Shot(string name)
    {
        await Task.Delay(260);
        var hwnd = new WindowInteropHelper(this).Handle;
        GetWindowRect(hwnd, out var rect);
        var pic = await Task.Run(() => Grab(hwnd, rect));
        File.WriteAllBytes(Path.Combine(outdir, "opn-" + name + ".png"), Convert.FromBase64String(Png(pic)));
    }
    async void Smoke(object sender, RoutedEventArgs args)
    {
        File.WriteAllText(Path.Combine(outdir, "opn-tests.log"), "OpnCodex " + DateTime.Now + "\n");
        try
        {
            timer.Stop();
            if (Environment.GetEnvironmentVariable("OPN_ENGLISH_UI") == "1")
            {
                EnglishUi();
                Log("ENGLISH UI DONE");
                return;
            }
            if (Environment.GetEnvironmentVariable("OPN_REAL_APPS") == "1")
            {
                await RealApps();
                Log("REAL DONE");
                return;
            }
            if (Environment.GetEnvironmentVariable("OPN_DESKTOP") == "1")
            {
                await DesktopLive();
                if (Environment.GetEnvironmentVariable("OPN_DESKTOP_ONLY") == "1")
                {
                    Log("DESKTOP DONE");
                    return;
                }
            }
            await Inventory();
            Check(online && ids.All(k => inventory.ContainsKey(k)), "Ollama + three local profiles");
            foreach (var pair in bindings)
                Check(Conflicting(pair.Name, pair.Default) == null, "binding " + pair.Name);
            Check(Conflicting("Models", "Ctrl+N") == "New chat", "key conflict");
            Check(catalog.Length == 14, "catalog");
            foreach (var row in pages)
            {
                Page(row.page);
                UpdateLayout();
                Check(body.Children.Count > 2 && current == row.page, row.page);
                if (row.page is "General" or "Profile" or "Models" or "About OpnCodex")
                    await Shot(row.page);
            }
            Set("theme", "Light");
            Set("zoom", "125%");
            ApplyPrefs();
            Page("Appearance");
            await Shot("Light");
            Check(daylight && uiScale == 1.25 && ColorOf("#181818").Color.R > 230, "light theme and 125 percent interface");
            Set("theme", "Graphite");
            Set("zoom", "100%");
            ApplyPrefs();
            Check(!daylight && ColorOf("#181818").Color.R == 24, "dark theme restored");
            Check(SearchUrl("x & y").EndsWith("x%20%26%20y"), "web query encoding");
            Check(Voices().Count > 0, "installed speech synthesis");
            Log("Recognition packs " + Languages().Count);
            find.Text = "Worktrees";
            Check(links.ContainsKey("Worktrees") && links.Count < pages.Length, "setting filter");
            find.Clear();
            tab = "Discover";
            Page("Models");
            Check(modelRows!.Children.Count == 14, "discover all");
            modelFilter = "qwen3-coder:30b";
            DrawModels();
            Check(modelRows.Children.Count == 1, "model filter");
            modelFilter = "";
            Back();
            NewChat(null, null);
            var sample = Path.Combine(home, "legacy");
            Directory.CreateDirectory(sample);
            var old = new Session { Model = 0, Lines = [new("user", "Test", "You")] };
            File.WriteAllText(Path.Combine(sample, "old.json"), JsonSerializer.Serialize(old));
            File.WriteAllText(Path.Combine(sample, "broken.json"), "{");
            Check(ImportLegacy(sample) == "1 imported · 0 duplicates · 1 invalid", "legacy import");
            Check(ImportLegacy(sample) == "0 imported · 1 duplicates · 1 invalid", "duplicate");
            LoadProfile();
            Check(Tag == ids[0], "model migration");
            Branch();
            Check(history.Items.Count == 2, "branch");
            var savedBranch = s.Id;
            s.Lines.Add(new("assistant", "first", "QA"));
            s.Lines.Add(new("user", "second", "QA"));
            Save();
            BranchAt(2);
            Check(s.Lines.Count == 2 && vault.Get<Session>(Scope("chats"), savedBranch)?.Lines.Count == 3, "branch from earlier response");
            var remove = s;
            Forget(remove);
            history.Items.Remove(remove);
            history.SelectedItem = history.Items.OfType<Session>().First(c => c.Id == savedBranch);
            Archive(true);
            Check(history.Items.Count == 1, "archive");
            var snapshot = Path.Combine(home, "backup.zip");
            WriteExport(snapshot);
            Check(Directory.GetFiles(Path.Combine(home, "legacy-backups", profile)).Length == 1, "one legacy backup");
            ChangeProfile("secondary");
            Check(history.Items.Count == 0, "profile separation");
            Check(ImportArchive(snapshot).StartsWith("2 imported"), "archive restore");
            Check(ImportArchive(snapshot).StartsWith("0 imported"), "archive deduplication");
            var chats = vault.All<Session>(Scope("chats"));
            Check(chats.All(c => c.Imported && c.Root == ""), "restore detaches paths");
            LoadProfile();
            vault.Put(Scope("running"), s.Id, Tag);
            Check(MarkInterrupted() == 1 && MarkInterrupted() == 0, "interruption marked once");
            ChangeProfile("third");
            using (var zip = System.IO.Compression.ZipFile.Open(snapshot, System.IO.Compression.ZipArchiveMode.Update))
            {
                using var w = new StreamWriter(zip.CreateEntry("chats/../bad.json").Open());
                w.Write("{}");
            }
            try
            {
                ImportArchive(snapshot);
                throw new Exception("import accepted");
            }
            catch (InvalidDataException) { Check(vault.All<Session>(Scope("chats")).Count == 0, "corrupt archive rollback"); }
            ChangeProfile("primary");
            Back();
            Temporary();
            Add(new("user", "temp", "Test"));
            Save();
            Check(vault.Get<Session>(Scope("chats"), s.Id) == null, "temporary");
            NewChat(null, null);
            s.Root = Path.Combine(home, "repo");
            Directory.CreateDirectory(s.Root);
            UpdateHeader();
            await Git("init");
            File.WriteAllText(Path.Combine(s.Root, "probe.txt"), "Plum-842");
            await Git("add", "probe.txt");
            await Git("-c", "user.name=Test", "-c", "user.email=test@example.invalid", "commit", "-m", "fixture");
            Check((await Git("status", "--short")).Trim() == "", "git commit");
            await Git("worktree", "add", "-b", "test-edit", Path.Combine(home, "tree"), "HEAD");
            Check((await Git("worktree", "list")).Contains("test-edit"), "worktree");
            Check((await SearchFiles("Plum", default)).Contains("probe.txt"), "search");
            try
            {
                Safe(s.Root, "../outside");
                throw new Exception("escape");
            }
            catch (IOException) { Check(true, "parent blocked"); }
            try
            {
                Safe(s.Root, ".env");
                throw new Exception("dotenv");
            }
            catch (IOException) { Check(true, "dotenv blocked"); }
            Record(Path.Combine(s.Root, "probe.txt"), "before", "Plum-842", Encoding.UTF8.GetBytes("before"));
            edits.Clear();
            Check(Batch().Count == 1, "stored undo");
            var now = DateTime.Now.AddMinutes(-1);
            Set("scheduled", "1");
            var j = new Job("test", "Check status", now, ids[0], s.Root);
            vault.Put(Scope("jobs"), j.Id, j);
            CheckJobs();
            Check(vault.All<Job>(Scope("jobs")).Count == 0, "scheduled draft");
            var past = j with
            {
                Due = DateTime.UtcNow.AddMinutes(-125),
                Interval = 30
            };
            var nextDue = NextDue(past);
            Check(nextDue > DateTime.UtcNow && nextDue < DateTime.UtcNow.AddMinutes(30) && (nextDue - past.Due).TotalMinutes == 150, "coalesce missed Dots");
            vault.Put(Scope("jobs"), j.Id, past with
            {
                Paused = true
            });
            CheckJobs();
            Check(vault.All<Job>(Scope("jobs")).Count == 1, "pause scheduled Dot");
            vault.Remove(Scope("jobs"), j.Id);
            SideChat(this, new());
            Check(side!.IsVisible, "side chat opens");
            side.Close();
            Check(side == null, "side chat closes");
            await TestRelease();
            await TestNine();
            await TestTen();
            await DownloadTests();
            await VerifyManager();
            var env = new EnvironmentCard("t", "Local test", "http://127.0.0.1:11434/", ids[0]);
            vault.Put(Scope("remote"), "t", env);
            Check(vault.All<EnvironmentCard>(Scope("remote")).First() == env, "remote environment storage");
            Set("remote", env.Url);
            Check(!Enabled("external"), "remote disabled");
            try
            {
                await Remote(false);
                throw new Exception("remote allowed unexpectedly");
            }
            catch (IOException ex) { Check(ex.Message.Contains("disabled"), "remote gate"); }
            var oldName = Nick;
            Set("name", "Test");
            Check(Nick == "Test", "profile edit");
            Set("name", oldName);
            var prev = s;
            var originalInput = input.Text;
            input.Text = "draft test";
            NewChat(null, null);
            Check(vault.Get<Session>(Scope("chats"), prev.Id)?.Draft == "draft test", "draft");
            s = prev;
            ShowSession();
            input.Text = originalInput;
            var powershell = await ProcessText(s.Root, Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"), ["-NoProfile", "-Command", "Get-Content probe.txt"]);
            Check(powershell.Exit == 0 && powershell.Output.Contains("Plum-842"), "terminal");
            Set("access", "Read only");
            Check(!JsonSerializer.Serialize(Tools()).Contains("write_file"), "read-only exposure");
            try
            {
                await Execute("write_file", new JsonObject { ["path"] = "probe.txt", ["content"] = "bad" }, default);
                throw new IOException("unexpected permission");
            }
            catch (IOException ex) { Check(ex.Message == "Read only", "read-only enforcement"); }
            Set("access", "Ask before edits");
            await CheckFileReview();
            var testWindow = Child("QA");
            testWindow.Content = new TextBox { Text = "OpnCodex TEST", FontSize = 30 };
            testWindow.Show();
            await Task.Delay(350);
            var testHandle = new WindowInteropHelper(testWindow).Handle;
            GetWindowRect(testHandle, out var dimensions);
            var shot = await Task.Run(() => Grab(testHandle, dimensions));
            Check(Png(shot).Length > 500, "appshot");
            target = testHandle;
            GetWindowThreadProcessId(target, out pid);
            Check(Validate().W > 10, "validate test window");
            testWindow.Close();
            try
            {
                Validate();
                throw new Exception("stale handle accepted");
            }
            catch (IOException) { Check(true, "closed target rejected"); }
            Disconnect();
            var host = new Microsoft.Web.WebView2.Wpf.WebView2();
            var web = Child("WebView test");
            web.Content = host;
            web.Show();
            try
            {
                var environment = await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null, Path.Combine(home, "browser"));
                await host.EnsureCoreWebView2Async(environment);
                var loaded = new TaskCompletionSource<bool>();
                host.NavigationCompleted += (_, e) => loaded.TrySetResult(e.IsSuccess);
                host.NavigateToString("<html><title>OpnTest</title><body>Browser OK</body></html>");
                Check(await loaded.Task.WaitAsync(TimeSpan.FromSeconds(15)) && host.CoreWebView2.DocumentTitle == "OpnTest", "WebView2 local HTML");
                var ready = new TaskCompletionSource<string>();
                host.CoreWebView2.WebMessageReceived += (_, e) => { if (e.WebMessageAsJson.Contains("ready")) ready.TrySetResult(e.Source); };
                host.NavigateToString(TerminalHtml());
                Check(await ready.Task.WaitAsync(TimeSpan.FromSeconds(8)) == "about:blank", "xterm web channel ready");
            }
            finally { web.Close(); host.Dispose(); }
            TogglePet();
            Check(pet?.IsVisible == true, "pet");
            TogglePet();
            var originalRoot = s.Root;
            Set("scheduled", "0");
            using (var stop = new CancellationTokenSource())
            {
                stop.Cancel();
                try
                {
                    await foreach (var line in Inference.Stream(new
                    {
                        model = ids[1]
                    }, stop.Token))
                    {
                    }
                    throw new Exception("cancel failed");
                }
                catch (OperationCanceledException) { Check(true, "worker cancellation"); }
            }
            await Inventory();
            Check(!Enabled("external") && !Enabled("web"), "remote and browser default off");
            if (Environment.GetEnvironmentVariable("OPN_NO_MODEL") == "1")
            {
                Log("LOCAL DONE");
                return;
            }
            foreach (var name in ids)
            {
                if (Environment.GetEnvironmentVariable("OPN_QUICK") == "1" && name != ids[0])
                    continue;
                NewChat(null, null);
                Use(name);
                agent.IsChecked = true;
                input.Text = "Read probe.txt with read_file and answer only its contents.";
                Send(this, new());
                if (name == ids[0])
                {
                    SideChat(this, new());
                    Check(active != null && side!.IsVisible, "secondary conversation during active run");
                    var layout = (DockPanel)side!.Content;
                    var editor = layout.Children.OfType<TextBox>().First();
                    editor.Text = "Answer only with the word Peaches.";
                    var row = layout.Children.OfType<WrapPanel>().Single();
                    row.Children.OfType<Button>().First().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    while (editor.IsReadOnly)
                        await Task.Delay(150);
                    Check(editor.Text == "" && layout.Children.OfType<TextBox>().Last().Text.Contains(Display(Tag)), "side chat live inference");
                    side.Close();
                }
                while (active != null)
                    await Task.Delay(180);
                Log(JsonSerializer.Serialize(s.Lines).Substring(0, Math.Min(500, JsonSerializer.Serialize(s.Lines).Length)));
                Check(s.Lines.Any(l => l.Role == "assistant" && l.Text.Contains("Plum-842")) && s.Lines.Any(l => l.Role == "tool" && l.Label.Contains("read_file")), "agent " + name);
            }
            NewChat(null, null);
            Use(ids[0]);
            agent.IsChecked = true;
            s.Lines.AddRange(Enumerable.Range(0, 34).Select(i => new Line(i % 2 == 0 ? "user" : "assistant", "The test project uses blue.", "")));
            input.Text = "Respond only OK.";
            Send(this, new());
            while (active != null)
                await Task.Delay(180);
            Check(s.Covered > 0 && s.Summary.Length > 0 && s.Lines.Last().Role == "assistant", "live context compression");
            Set("parallel", "1");
            var reviews = await Adviser("Read probe.txt to verify whether it contains Plum-842 and respond in one short sentence.", default);
            Check(reviews.Contains("Correctness and regressions") && reviews.Contains("Test coverage and edge cases") && reviews.Contains("Plum"), "live parallel reviewers");
            Check(vault.All<TurnEvent>(Scope("events")).Any(x => x.State == "completed"), "event log");
            Check(vault.All<Usage>(Scope("usage")).Count > 0, "metrics");
            await Shot("Chat");
            await LiveDot();
            Page("Profile");
            await Shot("Usage");
            Log("DONE");
        }
        catch (Exception ex) { Log(ex.ToString()); }
        finally { Close(); }
    }
    internal static void TestServer()
    {
        while (Console.ReadLine() is string line)
        {
            var obj = JsonNode.Parse(line)!;
            if (obj["id"] == null)
                continue;
            if (obj["params"]?["name"]?.ToString() == "crash")
                return;
            object result = obj["method"]?.ToString() switch
            {
                "initialize" => new { protocolVersion = "2025-06-18" },
                "tools/list" => new { tools = new[] { new { name = "sample" }, new { name = "crash" } } },
                _ => new { content = new[] { new { type = "text", text = "mcp-reply" } } }
            };
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                jsonrpc = "2.0",
                id = obj["id"],
                result
            }));
            Console.Out.Flush();
        }
    }
    async Task TestRelease()
    {
        var historyTest = new Session { Lines = Enumerable.Range(0, 51).Select(i => new Line(i % 2 == 0 ? "user" : "assistant", "message-" + i, "")).ToList() };
        var recent = await ContextLines(historyTest, 8000, true, x => Task.FromResult(x.Contains("message-0") ? "remembered" : ""), default);
        Check(historyTest.Covered == 20 && historyTest.Summary == "remembered" && recent[^1].Text == "message-50" && historyTest.Lines.Count == 51, "context summary preserves transcript");
        await ContextLines(historyTest, 8000, true, x => throw new Exception("summary recomputed"), default);
        Check(true, "summary reused");
        Set("mcp", Environment.ProcessPath!);
        Set("mcpAgent", "1");
        agent.IsChecked = true;
        Check(JsonSerializer.Serialize(Tools()).Contains("mcp_call"), "MCP agent enabled");
        Check((await Execute("mcp_list", new(), default)).Contains("sample"), "MCP tools/list");
        Check((await Execute("mcp_call", new JsonObject { ["name"] = "sample", ["arguments"] = "{}" }, default)).Contains("mcp-reply"), "MCP tools/call");
        try
        {
            await Execute("mcp_call", new JsonObject { ["name"] = "crash", ["arguments"] = "{}" }, default);
            throw new Exception("crash ignored");
        }
        catch (IOException ex) { Check(ex.Message.Contains("disconnected"), "MCP crash recovery"); }
        Set("access", "Read only");
        Check(!JsonSerializer.Serialize(Tools()).Contains("mcp_call"), "MCP read-only block");
        Set("access", "Ask before edits");
        Set("mcpAgent", "0");
        Set("mcp", "");
        Check(!readonlyTools.Contains("write_file") && !readonlyTools.Contains("powershell"), "reviewer tool isolation");
        var text = string.Join('\n', Enumerable.Range(1, 30).Select(i => "line-" + i.ToString("00"))) + "\n";
        var path = Path.Combine(s.Root, "patch.txt");
        File.WriteAllText(path, text);
        await Git("add", "patch.txt");
        await Git("-c", "user.name=Test", "-c", "user.email=test@example.invalid", "commit", "-m", "patch fixture");
        File.WriteAllText(path, text.Replace("line-02", "updated-a").Replace("line-27", "updated-b"));
        var hunks = SplitDiff(await Git("diff", "--no-color"));
        Check(hunks.Count == 2, "two diff hunks");
        await StagePatch(hunks[0].Patch, false);
        var diff = await Git("diff", "--cached");
        Check(diff.Contains("updated-a") && !diff.Contains("updated-b"), "selective stage");
        await StagePatch(SplitDiff(diff)[0].Patch, true);
        Check((await Git("diff", "--cached")).Length == 0, "selective unstage");
        Check(ReadTrees(await Git("worktree", "list", "--porcelain", "-z")).Count == 2, "worktree parsing");
        Check(await IsClean(Path.Combine(home, "tree")) && !await IsClean(s.Root), "worktree cleanup guard");
        using var pty = new ConsoleSession(s.Root, true, 100, 30);
        var done = new TaskCompletionSource<bool>();
        string result = "";
        var pump = pty.Pump(str => { result += str; if (result.Contains("abc-3157")) done.TrySetResult(true); });
        await pty.Input("set OPN_VALUE=3157\r");
        await Task.Delay(180);
        pty.Resize(99, 28);
        await pty.Input("echo abc-%OPN_VALUE%\r");
        await done.Task.WaitAsync(TimeSpan.FromSeconds(8));
        Check(true, "ConPTY session state");
        await pty.Input("exit\r");
        await pump.WaitAsync(TimeSpan.FromSeconds(8));
        Check(true, "ConPTY exit");
        Check(TerminalHtml().Contains("FitAddon"), "terminal assets");
    }
    async Task CheckFileReview()
    {
        var path = Path.Combine(s.Root, "review-test.txt");
        if (!path.StartsWith(home + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || File.Exists(path))
            throw new IOException("Fixture location");
        agent.IsChecked = true;
        void Decide(bool value)
        {
            Dispatcher.BeginInvoke(() => { var modal = OwnedWindows.Cast<Window>().Single(w => w.Title == "Write file" && w.IsVisible); modal.DialogResult = value; });
        }
        var a = new JsonObject { ["path"] = "review-test.txt", ["content"] = "original" };
        Decide(false);
        try
        {
            await Execute("write_file", a, default);
            throw new IOException("denied write");
        }
        catch (OperationCanceledException) { Check(!File.Exists(path), "refused edit"); }
        Decide(true);
        await Execute("write_file", a, default);
        Check(File.ReadAllText(path) == "original", "approved write");
        Decide(true);
        await Execute("replace_text", new JsonObject { ["path"] = "review-test.txt", ["before"] = "original", ["after"] = "changed" }, default);
        Check(File.ReadAllText(path) == "changed", "approved replace");
        edits.Clear();
        var entry = Batch().Last();
        Check(entry.Original == "original" && entry.Revised == "changed", "persistent before and after");
        edits.Clear();
        File.WriteAllText(path, "outside change");
        try
        {
            RestoreLatest();
            throw new Exception("undo overwrite");
        }
        catch (IOException) { Check(File.ReadAllText(path) == "outside change", "undo blocks external edits"); }
        File.WriteAllText(path, "changed");
        RestoreLatest();
        Check(File.ReadAllText(path) == "original", "restore original bytes from database");
    }
    async Task VerifyManager()
    {
        if (Environment.GetEnvironmentVariable("OPN_PROFILE_TEST") != "1")
            return;
        var id = "opn-qa-" + Guid.NewGuid().ToString("N") + ":latest";
        if (inventory.ContainsKey(id))
            throw new Exception("collision");
        try
        {
            await Transfer("api/create", new
            {
                model = id,
                from = "gemma4:26b",
                system = "QA",
                stream = true
            }, id, default);
            await Inventory();
            Check(inventory.ContainsKey(id), "create temporary profile");
            Check((await Probe(id, default)).Contains("tools"), "profile probe");
        }
        finally
        {
            await Inventory();
            if (inventory.ContainsKey(id))
                await Request("api/delete", new
                {
                    model = id
                }, default, HttpMethod.Delete);
            await Inventory();
            Check(!inventory.ContainsKey(id) && inventory.ContainsKey("gemma4:26b"), "remove temporary profile only");
        }
    }
    async Task DownloadTests()
    {
        Check(!EnoughSpace(1000, 1234567) && EnoughSpace(1000000000, 1234567), "storage guard");
        vault.Put(Scope("pulls"), "test", new PullEntry("test", "Running"));
        ReadDownloads();
        Check(log["test"].StartsWith("Interrupted"), "interrupted pull journal");
        var gate = new TaskCompletionSource();
        int starts = 0;
        StartOperation("fixture", ct => { starts++; return gate.Task; });
        StartOperation("fixture", ct => { starts++; return gate.Task; });
        Check(starts == 1, "download double start");
        gate.SetResult();
        var prefix = "http://127.0.0.1:" + Random.Shared.Next(20000, 32000) + "/";
        using var server = new HttpListener();
        server.Prefixes.Add(prefix);
        server.Start();
        async Task Serve(string line)
        {
            var ctx = await server.GetContextAsync();
            using var reader = new StreamReader(ctx.Request.InputStream);
            await reader.ReadToEndAsync();
            var bytes = Encoding.UTF8.GetBytes(line);
            ctx.Response.ContentLength64 = bytes.Length;
            await ctx.Response.OutputStream.WriteAsync(bytes);
            ctx.Response.Close();
        }
        var job = Serve("{\"status\":\"pulling\",\"digest\":\"abc\",\"total\":100,\"completed\":42}\n{\"status\":\"success\"}\n");
        await Transfer(prefix, new
        {
            model = "fake"
        }, "test", default);
        await job;
        Check(true, "download stream success");
        job = Serve("{\"error\":\"test failure\"}\n");
        try
        {
            await Transfer(prefix, new
            {
            }, "test", default);
            throw new Exception("stream error ignored");
        }
        catch (IOException e) { Check(e.Message.Contains("test failure"), "download stream error"); }
        await job;
        job = Serve("{bad json}\n");
        try
        {
            await Transfer(prefix, new
            {
            }, "test", default);
            throw new Exception("malformed response accepted");
        }
        catch (JsonException) { Check(true, "malformed transfer"); }
        await job;
        using var cts = new CancellationTokenSource(100);
        try
        {
            await Transfer(prefix, new
            {
            }, "test", cts.Token);
            throw new Exception("cancel failed");
        }
        catch (OperationCanceledException) { Check(true, "download cancel"); }
    }
}
