using System.Xml.Linq;
namespace OpnCodex;

public partial class Main
{
    async Task TestNine()
    {
        var rev = (await Git("rev-parse", "HEAD")).Trim();
        var tmpTree = Path.Combine(home, "worktrees", "qa", "testtree");
        await Git("worktree", "add", "--detach", tmpTree, rev);
        var reference = await ArchiveTree(tmpTree, rev);
        Check(!Directory.Exists(tmpTree) && reference.StartsWith("refs/opncodex/recovery/"), "archive clean test worktree with recovery ref");
        await Git("worktree", "add", "--detach", tmpTree, reference);
        var testFile = Path.Combine(tmpTree, "probe.txt");
        Check(File.ReadAllText(testFile) == "Plum-842", "restore worktree from recovery ref");
        var initial = File.ReadAllBytes(testFile);
        ApplyWorkerEdit(tmpTree, "probe.txt", initial, "Changed");
        Check(File.ReadAllText(Path.Combine(s.Root, "probe.txt")) == "Plum-842" && File.ReadAllText(testFile) == "Changed", "worker copy isolated from source");
        try
        {
            ApplyWorkerEdit(tmpTree, "probe.txt", initial, "bad");
            throw new Exception("stale worker approval");
        }
        catch (IOException) { Check(true, "worker concurrent edit rejected"); }
        try
        {
            await ArchiveTree(tmpTree, rev);
            throw new Exception("dirty tree removed");
        }
        catch (IOException) { Check(Directory.Exists(tmpTree), "dirty tree removal blocked"); }
        try
        {
            ReplaceUnique("A A", "A", "B");
            throw new Exception("ambiguous edit");
        }
        catch (IOException) { Check(true, "ambiguous worker edit rejected"); }
        var html = SnapshotPage("<script>", [("QA", "Grüße </section><script>1</script>")]);
        Check(!html.Contains("<script>") && html.Contains("&lt;script&gt;"), "snapshot escapes active HTML");
        using var client = new HttpClient(new HttpClientHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(4) };
        using var link = new LocalSnapshot("Test", html, TimeSpan.FromSeconds(20));
        snapshots.Add(link);
        using (var response = await client.GetAsync(link.Address))
        {
            Check(link.Address.IsLoopback && await response.Content.ReadAsStringAsync() == html, "loopback share live");
            Check(response.Headers.CacheControl?.NoStore == true && response.Headers.Contains("Content-Security-Policy"), "snapshot privacy headers");
        }
        using (var denied = await client.GetAsync(new Uri(link.Address, "/invalid")))
            Check((int)denied.StatusCode == 404, "wrong link rejected");
        RevokeAll();
        try
        {
            await client.GetAsync(link.Address);
            throw new Exception("link not revoked");
        }
        catch (HttpRequestException) { Check(true, "link revocation"); }
        using var expire = new LocalSnapshot("Expiry", html, TimeSpan.FromMilliseconds(180));
        await Task.Delay(350);
        try
        {
            await client.GetAsync(expire.Address);
            throw new Exception("link not expired");
        }
        catch (HttpRequestException) { Check(true, "link expiry"); }
        var probe = Path.Combine(s.Root, "probe.txt");
        var path = PrepareSandbox(s.Root, [probe]);
        var settings = XDocument.Load(path);
        var folder = settings.Descendants("HostFolder").Single().Value;
        Check(settings.Descendants("Networking").Single().Value == "Disable" && settings.Descendants("ReadOnly").Single().Value == "true" && settings.Descendants("ClipboardRedirection").Single().Value == "Disable", "offline WSB restrictions");
        Check(Directory.GetFiles(folder).Length == 1 && File.ReadAllText(Path.Combine(folder, "probe.txt")) == "Plum-842", "only chosen sandbox input copied");
        try
        {
            PrepareSandbox(s.Root, [Path.Combine(s.Root, ".env")]);
            throw new Exception("secret allowed");
        }
        catch (IOException) { Check(true, "sandbox input filter"); }
        Set("mcpAgent", "1");
        SaveServer(Environment.ProcessPath!);
        var server = vault.All<ServerCard>(Scope("servers")).Single();
        Check(!OtherServers().Any(), "added MCP server manual only");
        vault.Put(Scope("servers"), server.Id, server with
        {
            Enabled = true
        });
        Check(JsonSerializer.Serialize(Tools()).Contains("mcp_list_" + server.Id), "namespaced MCP exposure");
        Check((await Execute("mcp_list_" + server.Id, new(), default)).Contains("sample"), "namespaced MCP dispatch");
        vault.Remove(Scope("servers"), server.Id);
        try
        {
            await Execute("mcp_list_" + server.Id, new(), default);
            throw new Exception("MCP still accessible");
        }
        catch (IOException) { Check(true, "MCP revocation"); }
        Set("mcpAgent", "0");
        Check(builtIns.Length >= 6 && builtIns.Select(x => ItemKey(x.Prompt)).Distinct().Count() == builtIns.Length, "bundled skills catalog");
        vault.Put(Scope("pulls"), "demo", new PullEntry("demo:latest", "Running"));
        vault.Put(Scope("pulls"), "cancel", new PullEntry("cancel:latest", "Cancelled"));
        vault.Put(Scope("pulls"), "installed", new PullEntry(ids[0], "Running"));
        Check(!PendingPulls().Any(), "automatic resume defaults off");
        Set("resumePull", "1");
        Check(PendingPulls().SequenceEqual(new[] { "demo:latest" }), "resume only unfinished missing tag");
        Set("pull", "0");
        Check(!PendingPulls().Any(), "download setting blocks resume");
        Set("resumePull", "0");
        Set("pull", "1");
        vault.Exec("DELETE FROM store WHERE section=@p0", Scope("pulls"));
        var job = new Job("isolated", "Test background draft", DateTime.UtcNow.AddMinutes(-2), ids[0], "", Auto: false);
        vault.Put(Scope("jobs"), job.Id, job);
        Check(!await BackgroundDot(vault, profile, default), "background Dots disabled by default");
        Set("worker", "1");
        Check(await BackgroundDot(vault, profile, default) && vault.All<Session>(Scope("chats")).Any(x => x.Draft == job.Task && x.NoTools), "background draft delivered");
        Check(ClaimJob(vault, profile, job) == null, "no duplicate scheduled claim");
        Set("worker", "0");
    }
    async Task LiveDot()
    {
        Set("scheduled", "1");
        Set("worker", "1");
        var job = new Job("auto-live", "Reply only OK.", DateTime.UtcNow.AddMinutes(-1), ids[0], "", Auto: true);
        vault.Put(Scope("jobs"), job.Id, job);
        Check(await BackgroundDot(vault, profile, default) && vault.All<Session>(Scope("chats")).Any(x => x.Name == "Scheduled · " + job.Task && x.NoTools && x.Lines.LastOrDefault()?.Role == "assistant"), "live text-only background Ollama task");
        Set("worker", "0");
        Set("scheduled", "0");
        if (Environment.GetEnvironmentVariable("OPN_PROFILE_TEST") == "1")
        {
            if (!s.Root.StartsWith(home + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(Path.Combine(s.Root, "probe.txt")))
                throw new Exception("Missing fixture root");
            Set("patchWorker", "1");
            var tick = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(160) };
            int approvals = 0;
            tick.Tick += (_, _) =>
            {
                var w = OwnedWindows.Cast<Window>().FirstOrDefault(w => w.IsVisible && w.Title is "New isolated edit" or "Apply only to isolated worktree?");
                if (w?.Content is DockPanel pane)
                {
                    var detail = pane.Children.OfType<TextBlock>().First().Text;
                    var ok = detail.StartsWith(home + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && detail.Contains("probe.txt");
                    if (ok)
                        approvals++;
                    w.DialogResult = ok;
                }
            };
            tick.Start();
            try
            {
                var status = await PatchWorker("probe.txt", "Change the exact text Plum-842 to Peach-925. Keep the rest unchanged.", default);
                var copy = history.Items.OfType<Session>().First(c => c.Name == "Worker · probe.txt");
                Check(approvals == 2 && status.Contains("isolated") && File.ReadAllText(Path.Combine(copy.Root, "probe.txt")).Contains("Peach-925") && File.ReadAllText(Path.Combine(s.Root, "probe.txt")) == "Plum-842", "live approved isolated Ollama edit");
            }
            finally { tick.Stop(); Set("patchWorker", "0"); }
        }
    }
}
