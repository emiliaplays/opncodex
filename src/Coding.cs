namespace OpnCodex;

public partial class Main
{
    static async Task<(int Exit, string Output)> ProcessText(string path, string command, string[] args, CancellationToken cancel = default, string? stdin = null)
    {
        var si = new ProcessStartInfo(command) { WorkingDirectory = path, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true, StandardInputEncoding = new UTF8Encoding(false) };
        foreach (var a in args)
            si.ArgumentList.Add(a);
        si.Environment["GIT_TERMINAL_PROMPT"] = "0";
        using var p = Process.Start(si)!;
        using var ct = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        ct.CancelAfter(TimeSpan.FromMinutes(2));
        using var reg = ct.Token.Register(() => { try { if (!p.HasExited) p.Kill(true); } catch { } });
        async Task<string> Drain(StreamReader r)
        {
            char[] buf = new char[4096];
            var text = new StringBuilder();
            int n;
            while ((n = await r.ReadAsync(buf, ct.Token)) > 0)
                if (text.Length < 300000)
                    text.Append(buf, 0, n);
            if (text.Length >= 300000)
                text.Append("\n[output truncated]");
            return text.ToString();
        }
        var stdout = Drain(p.StandardOutput);
        var err = Drain(p.StandardError);
        if (stdin != null)
            await p.StandardInput.WriteAsync(stdin);
        p.StandardInput.Close();
        await p.WaitForExitAsync(ct.Token);
        return (p.ExitCode, await stdout + await err);
    }
    bool ProjectReady()
    {
        if (active != null)
            return false;
        if (Directory.Exists(s.Root))
            return true;
        Alert("Open a trusted project first.");
        return false;
    }
    static string GitExe => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Git", "cmd", "git.exe");
    async Task<string> Git(params string[] args)
    {
        if (!Directory.Exists(s.Root))
            throw new IOException("No project");
        var r = await ProcessText(s.Root, GitExe, ["--no-pager", .. args]);
        if (r.Exit != 0)
            throw new IOException(Shorten(r.Output, 1800));
        return r.Output;
    }
    Window Child(string title, double width = 910, double height = 640) => new() { Title = "OpnCodex   /   " + title, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner, Width = Math.Min(ActualWidth, width), Height = Math.Min(ActualHeight, height), Background = ColorOf("#181818"), Foreground = ColorOf("#FFFFFF"), Resources = Resources };
    void ShowTerminal(object sender, RoutedEventArgs e) => Terminal();
    void ShowGit(object sender, RoutedEventArgs e) => GitPage();
    void RunCommand()
    {
        if (!ProjectReady())
            return;
        var w = Child("Terminal · " + s.Root);
        var p = new DockPanel { Margin = new Thickness(16) };
        w.Content = p;
        var entry = Entry();
        entry.FontFamily = new("Consolas");
        var output = Preview("One command per process · " + s.Root + "\n");
        var row = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        DockPanel.SetDock(row, Dock.Bottom);
        p.Children.Add(row);
        CancellationTokenSource? op = null;
        var stop = Btn("Stop", () => op?.Cancel());
        var run = AsyncBtn("Run", async () =>
        {
            if (entry.Text.Trim() == "" || op != null)
                return;
            var text = entry.Text;
            entry.Clear();
            output.AppendText("\n> " + text + "\n");
            output.ScrollToEnd();
            bool cmd = Pref("shell") == "cmd.exe";
            op = new();
            try
            {
                var result = await ProcessText(s.Root, Path.Combine(Environment.SystemDirectory, cmd ? "cmd.exe" : @"WindowsPowerShell\v1.0\powershell.exe"), cmd ? ["/d", "/c", text] : ["-NoProfile", "-NonInteractive", "-Command", text], op.Token);
                output.AppendText(result.Output + "\nExit " + result.Exit + "\n");
                output.ScrollToEnd();
            }
            finally { op.Dispose(); op = null; }
        }, true);
        foreach (var b in new[] { stop, run })
        {
            DockPanel.SetDock(b, Dock.Right);
            row.Children.Add(b);
        }
        row.Children.Add(entry);
        p.Children.Add(output);
        entry.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter && run.IsEnabled) run.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); };
        w.Closed += (_, _) => op?.Cancel();
        w.Loaded += (_, _) => entry.Focus();
        w.ShowDialog();
    }
    void GitPage()
    {
        if (!ProjectReady())
            return;
        var w = Child("Git · " + s.Root, 1070, 720);
        var p = new DockPanel { Margin = new Thickness(12) };
        w.Content = p;
        var tools = Bar();
        DockPanel.SetDock(tools, Dock.Top);
        p.Children.Add(tools);
        var output = Preview("");
        p.Children.Add(output);
        async Task Show(params string[] args)
        {
            output.Text = await Git(args);
        }
        void ToolButton(string text, Func<Task> run) => tools.Children.Add(AsyncBtn(text, run));
        ToolButton("Hunks", Hunks);
        ToolButton("Pull requests", PullRequests);
        ToolButton("Manage trees", ManageTrees);
        ToolButton("Status", () => Show("status", "--short", "--branch"));
        ToolButton("Diff", () => Show("diff", "--no-ext-diff", "--no-textconv"));
        ToolButton("Staged", () => Show("diff", "--cached", "--no-ext-diff", "--no-textconv"));
        ToolButton("Branches", () => Show("branch", "-v"));
        ToolButton("New branch", async () => { if (Ask("New branch", Pref("prefix", "opncodex/")) is { Length: > 0 } name && !name.StartsWith("-")) await Show("switch", "-c", name); });
        ToolButton("Stage file", async () => { var d = new Microsoft.Win32.OpenFileDialog { InitialDirectory = s.Root }; if (d.ShowDialog() != true) return; var path = Safe(s.Root, Path.GetRelativePath(s.Root, d.FileName)); if (Confirm("Stage " + path + "?")) await Show("--literal-pathspecs", "add", "--", path); });
        ToolButton("Commit", async () => { output.Text = await Git("diff", "--cached", "--stat"); if (output.Text.Length > 0 && Ask("Commit staged files", "", true, Shorten(output.Text, 350)) is { Length: > 0 } message) await Show("commit", "-m", message); });
        ToolButton("Fetch", async () => { if (Confirm("Fetch from the configured remote?")) await Show("fetch"); });
        ToolButton("Push", async () => { var remote = await Git("remote", "get-url", "--push", "origin"); var branch = (await Git("branch", "--show-current")).Trim(); if (branch != "" && Confirm("Push " + branch + " to " + remote.Trim() + "?")) await Show("push", "origin", "HEAD:refs/heads/" + branch); });
        ToolButton("Worktrees", () => Show("worktree", "list"));
        ToolButton("New worktree", async () =>
        {
            var name = Ask("Worktree branch", Pref("prefix", "opncodex/"));
            if (string.IsNullOrEmpty(name) || name.StartsWith("-"))
                return;
            var destination = Path.Combine(home, "worktrees", Guid.NewGuid().ToString("N")[..10], new DirectoryInfo(s.Root).Name);
            if (!Confirm("Create " + name + " in " + destination + "?"))
                return;
            await Git("worktree", "add", "-b", name, destination, "HEAD");
            output.Text = destination;
            if (Confirm("Open worktree in new chat?"))
            {
                w.Close();
                Back();
                NewChat(null, null);
                s.Root = destination;
                UpdateHeader();
            }
        });
        w.Loaded += async (_, _) => { try { await Show("status", "--short", "--branch"); } catch (Exception ex) { output.Text = ex.Message; } };
        w.ShowDialog();
    }
    async void ReviewDiff()
    {
        if (!ProjectReady())
            return;
        try
        {
            var id = s.Id;
            var diff = await Git("diff", "--no-ext-diff", "--no-textconv", "HEAD", "--");
            if (s.Id != id || active != null)
                return;
            if (diff == "")
            {
                Alert("No tracked changes against HEAD.");
                return;
            }
            Back();
            input.Text = "Review the following tracked changes without editing files. Report specific file paths, severity, reasons, and tests. " + Pref("review") + "\n" + Shorten(diff, 25500);
            agent.IsChecked = false;
            input.Focus();
        }
        catch (Exception e) { Alert(e.Message); }
    }
    async Task<string> SearchFiles(string text, CancellationToken ct)
    {
        if (text.Length < 2)
            throw new IOException("Search for at least 2 characters.");
        string root = s.Root;
        return await Task.Run(() =>
        {
            var res = new StringBuilder();
            var dirs = new Stack<string>();
            dirs.Push(root);
            int inspected = 0;
            while (dirs.Count > 0 && inspected < 1800)
            {
                var d = dirs.Pop();
                foreach (var f in Directory.EnumerateFileSystemEntries(d))
                {
                    ct.ThrowIfCancellationRequested();
                    if (HiddenPath(Path.GetFileName(f)) || File.GetAttributes(f).HasFlag(FileAttributes.ReparsePoint))
                        continue;
                    if (Directory.Exists(f))
                    {
                        dirs.Push(f);
                        continue;
                    }
                    if (++inspected > 1800)
                        break;
                    try
                    {
                        var relative = Path.GetRelativePath(root, f);
                        int i = 0;
                        foreach (var line in Read(Safe(root, relative)).Split('\n'))
                        {
                            i++;
                            if (line.Contains(text, StringComparison.OrdinalIgnoreCase))
                                res.AppendLine($"{relative}:{i}  {Shorten(line, 220)}");
                            if (res.Length >= 14000)
                                return res.ToString();
                        }
                    }
                    catch (IOException) { }
                    catch (DecoderFallbackException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            return res.Length > 0 ? res.ToString() : $"No matches in {inspected} files";
        }, ct);
    }
}
