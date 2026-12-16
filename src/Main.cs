global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Media;
global using System.Text;
global using System.Text.Json;
global using System.Text.Json.Nodes;
global using System.Diagnostics;
global using System.IO;
using System.Windows.Input;

namespace OpnCodex;

public record Line(string Role, string Text, string Label);
public class Session
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Root { get; set; } = "";
    public int Model { get; set; } = 1;
    public string Tag { get; set; } = ""; public string Draft { get; set; } = ""; public string Name { get; set; } = "";
    public bool Archived
    {
        get; set;
    }
    public bool Temp
    {
        get; set;
    }
    public bool Pinned
    {
        get; set;
    }
    public bool NoTools
    {
        get; set;
    }
    public bool Imported
    {
        get; set;
    }
    public string Summary { get; set; } = "";
    public int Covered
    {
        get; set;
    }
    public int Level { get; set; } = -1;
    public List<string> Files { get; set; } = [];
    public List<string> Results { get; set; } = [];
    public List<Line> Lines { get; set; } = [];
    public string Title => Name != "" ? Name : Lines.FirstOrDefault()?.Text.Split('\n')[0] ?? "New chat";
}
public partial class Main : Window
{
    static readonly string[] ids = ["local-sol:6.2", "local-astra:6.2", "local-astra:6.3"];
    static readonly string[] labels = ["GPT-6.2 Sol", "GPT-6.2 Astra", "GPT-6.3 Astra"];
    Session s = new();
    CancellationTokenSource? active;
    bool guard;
    [STAThread]
    public static void MainEntry()
    {
        var app = new Application();
        app.Run(new Main());
    }
    public Main()
    {
        InitializeComponent();
        originalBackground = Background;
        StateChanged += (_, _) => ChromeSize();
        ChromeSize();
        tune.Closed += (_, _) => { if (active == null) Save(); };
        profile = vault.Get<string>("app", "profile") ?? "primary";
        LoadProfile();
        Loaded += async (_, _) => { input.Focus(); StartClock(); await Inventory(); if (!IsVisible) return; Identity(); if (Environment.GetCommandLineArgs().Contains("--about")) About(); RecoverRuns(); ResumePulls(); };
#if SMOKE
  Loaded+=Smoke;
#endif
        Closing += (_, ev) => { if (!exitRequested && Enabled("background") && (active != null || computing || downloads.Count > 0 || vault.All<Job>(Scope("jobs")).Count > 0)) { ev.Cancel = true; WindowState = WindowState.Minimized; return; } if ((active != null || downloads.Count > 0) && !Confirm("Cancel running operations and exit?")) { ev.Cancel = true; return; } active?.Cancel(); foreach (var op in downloads.Values) op.Cancel(); Stash(); timer.Stop(); side?.Close(); pet?.Close(); };
        Closed += (_, _) => { StartDotsIfEnabled(); RevokeAll(); vault.Dispose(); Application.Current.Shutdown(); };
    }
    void Save()
    {
        if (s.Temp || s.Lines.Count == 0)
            return;
        try
        {
            s.Draft = input.Text;
            vault.Put(Scope("chats"), s.Id, s);
            guard = true;
            history.Items.Filter = null;
            query.Clear();
            history.Items.Remove(s);
            history.Items.Insert(s.Pinned ? 0 : history.Items.OfType<Session>().Count(x => x.Pinned), s);
            history.SelectedItem = s;
            RefreshLists();
        }
        catch (Exception e) { status.Text = e.Message; }
        finally { guard = false; }
    }
    void ShowSession()
    {
        Disconnect();
        pending.Clear();
        appshot = null;
        UpdateHeader();
        chat.Children.Clear();
        input.Text = s.Draft;
        status.Text = s.Temp ? "Temporary chat · not saved" : "";
        agent.IsChecked = !s.Imported && !s.NoTools && Pref("access") != "Chat only";
        welcome.Visibility = s.Lines.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        scroll.Visibility = s.Lines.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var l in s.Lines)
            Bubble(l);
        ShowChanges();
        scroll.ScrollToEnd();
        input.Focus();
    }
    void NewChat(object? sender, RoutedEventArgs? e)
    {
        if (active != null)
            return;
        Stash();
        history.SelectedIndex = -1;
        s = new()
        {
            Root = s.Root,
            Tag = DefaultTag
        };
        ShowSession();
    }
    void Folder(object sender, RoutedEventArgs e)
    {
        var d = new Microsoft.Win32.OpenFolderDialog();
        if (d.ShowDialog() == true)
        {
            NewChat(null, null);
            s.Root = d.FolderName;
            UpdateHeader();
        }
    }
    void DeleteChat(object sender, RoutedEventArgs e)
    {
        if (s.Lines.Count == 0 || MessageBox.Show(this, "Permanently delete this chat?", "OpnCodex", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            return;
        try
        {
            Forget(s);
            s.Draft = "";
            input.Clear();
            guard = true;
            history.Items.Remove(s);
            guard = false;
            NewChat(null, null);
        }
        catch (Exception ex) { status.Text = ex.Message; }
    }
    void PickChat(object sender, SelectionChangedEventArgs e)
    {
        if (active == null && !guard && history.SelectedItem is Session a)
        {
            Stash();
            s = a;
            ShowSession();
        }
    }
    void OpenCode(object sender, RoutedEventArgs e)
    {
        if (!ids.Contains(Tag))
        {
            status.Text = "OpenCode is configured for the three local presets.";
            return;
        }
        if (!Directory.Exists(s.Root))
        {
            status.Text = "Open a project first.";
            return;
        }
        try
        {
            var path = Environment.GetEnvironmentVariable("PATH")!.Split(';').Where(Path.IsPathFullyQualified).Select(x => Path.Combine(x, "opencode.cmd")).First(File.Exists);
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/d /k \"\"" + path + "\" -m ollama/" + Tag + "\"") { WorkingDirectory = s.Root, UseShellExecute = true });
        }
        catch { status.Text = "Could not start OpenCode."; }
    }
    void Suggest(object sender, RoutedEventArgs e)
    {
        input.Text = ((Button)sender).Content.ToString() switch
        {
            "Explain project" => "Explain the architecture and show me the main entry points.",
            "Review code" => "Review the code for bugs. For each issue, identify the file, explain the cause and suggest a fix.",
            _ => "Find an important function that lacks test coverage and add tests for it."
        };
        input.Focus();
        input.CaretIndex = input.Text.Length;
    }
    void KeyInput(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && (active == null ? Keyboard.Modifiers == (Pref("enter") == "Ctrl+Enter" ? ModifierKeys.Control : ModifierKeys.None) : Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Control))
        {
            e.Handled = true;
            if (active == null)
                Send(sender, e);
            else
                QueuePrompt();
        }
    }

    TextBox Bubble(Line l)
    {
        welcome.Visibility = Visibility.Collapsed;
        scroll.Visibility = Visibility.Visible;
        var box = new StackPanel();
        if (l.Role == "tool")
            box.Children.Add(new TextBlock { Text = l.Label, Foreground = ColorOf("#B6B4B4"), FontSize = 12, Margin = new Thickness(0, 0, 0, 4) });
        var t = new TextBox { Text = l.Text, IsReadOnly = true, Background = Brushes.Transparent, BorderThickness = new Thickness(0), TextWrapping = TextWrapping.Wrap, Foreground = ColorOf(l.Role == "tool" ? "#A5A4A4" : "#F5F5F5"), FontSize = l.Role == "tool" ? 13 : 14 };
        box.Children.Add(t);
        bool user = l.Role == "user";
        if (l.Role == "assistant")
            box.Tag = l.Label;
        chat.Children.Add(new Border { Child = box, CornerRadius = new CornerRadius(17), Padding = user ? new Thickness(14, 9, 14, 9) : new Thickness(0), Margin = new Thickness(0, 5, 0, 16), MaxWidth = user ? 595 : 736, HorizontalAlignment = user ? HorizontalAlignment.Right : HorizontalAlignment.Stretch, Background = user ? ColorOf("#303030") : Brushes.Transparent });
        if (l.Role == "assistant" && l.Text.Length > 0)
            FormatAnswer(t);
        scroll.ScrollToEnd();
        return t;
    }
    void FormatAnswer(TextBox t)
    {
        if (t.Parent is not StackPanel box)
            return;
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-5, 9, 0, 0) };
        var copyAll = new Button { Content = "\uE8C8", FontFamily = new FontFamily("Segoe Fluent Icons"), Foreground = ColorOf("#989696"), FontSize = 12, ToolTip = "Copy response" };
        copyAll.Click += async (_, _) => { try { Clipboard.SetText(t.Text); copyAll.Content = "\uE73E"; } catch { } await Task.Delay(1300); copyAll.Content = "\uE8C8"; };
        actions.Children.Add(copyAll);
        var info = new Button { Content = "\uE712", FontFamily = copyAll.FontFamily, Foreground = copyAll.Foreground, FontSize = 12, ToolTip = box.Tag };
        int cutoff = chat.Children.OfType<Border>().TakeWhile(x => x != box.Parent).Count(x => x != card) + 1;
        var share = new Button { Content = "\uE72D", FontFamily = copyAll.FontFamily, Foreground = copyAll.Foreground, FontSize = 12, ToolTip = "Save response" };
        share.Click += (_, _) => { try { var dlg = new Microsoft.Win32.SaveFileDialog { FileName = "Response.md", Filter = "Markdown|*.md" }; if (dlg.ShowDialog() == true) File.WriteAllText(dlg.FileName, t.Text); } catch (Exception ex) { Alert(ex.Message); } };
        actions.Children.Add(share);
        var speak = new Button { Content = "\uE767", FontFamily = copyAll.FontFamily, Foreground = copyAll.Foreground, FontSize = 12, ToolTip = "Read aloud" };
        speak.Click += (_, _) => { try { ReadAnswer(t.Text); } catch (Exception ex) { Alert(ex.Message); } };
        actions.Children.Add(speak);
        info.Click += (_, _) =>
        {
            if (active != null)
                return;
            MenuStart(info, "Response", true);
            Option("Branch from here", () => BranchAt(cutoff));
            Option("Retry in a new branch", () => BranchAt(cutoff, true));
            Option("Model information", () => Alert(info.ToolTip + " · via Ollama"));
        };
        actions.Children.Add(info);
        box.Tag = actions;

        string[] parts = t.Text.Split("```");

        box.Children.Remove(t);
        for (int i = 0; i < parts.Length; i++)
        {
            string part = parts[i].Trim('\r', '\n');
            if (part.Length == 0)
                continue;
            if (i % 2 == 0)
            {
                box.Children.Add(Markdown(part));
                continue;
            }
            int nl = part.IndexOf('\n');
            string lang = !parts[i].StartsWith("\n") && !parts[i].StartsWith("\r") && nl is > 0 and < 30 ? part[..nl].Trim() : "";
            string code = lang == "" ? part : part[(nl + 1)..];
            var row = new DockPanel { Margin = new Thickness(4, 10, 4, 0) };
            var copy = new Button { Content = "Copy", Padding = new Thickness(9, 4, 9, 4), FontSize = 12 };
            copy.Click += async (_, _) => { try { Clipboard.SetText(code); copy.Content = "Copied"; } catch { copy.Content = "Error"; } await Task.Delay(1300); copy.Content = "Copy"; };
            DockPanel.SetDock(copy, Dock.Right);
            row.Children.Add(copy);
            row.Children.Add(new TextBlock { Text = lang, Foreground = ColorOf("#B6B6B6"), VerticalAlignment = VerticalAlignment.Center });
            box.Children.Add(row);
            var content = Preview(code);
            content.MaxHeight = 440;
            content.Background = ColorOf("#232222");
            content.BorderThickness = new Thickness(0);
            box.Children.Add(content);
        }
        box.Children.Add(actions);
    }
    void Add(Line l)
    {
        s.Lines.Add(l);
        Bubble(l);
    }
    async void Send(object sender, RoutedEventArgs e)
    {
        if (active != null)
        {
            active.Cancel();
            return;
        }
        if (computing)
        {
            status.Text = "Scheduled request running. Please wait.";
            return;
        }
        var q = input.Text.Trim();
        if (q == "" && (appshot != null || pending.Count > 0))
            q = "Describe the attached content.";
        if (q == "")
            return;
        if (q.Length > 30000)
        {
            status.Text = "Shorten your message to 30,000 characters or fewer.";
            return;
        }
        if (settings.IsVisible)
            return;
        if (!AddFiles(ref q))
            return;
        if (!s.Temp)
            vault.Put(Scope("running"), s.Id, Tag);
        turnId = Guid.NewGuid().ToString("N");
        TraceTurn("started", Tag);
        if (card != null)
            chat.Children.Remove(card);
        active = new();
        sidebar.IsEnabled = controls.IsEnabled = agent.IsEnabled = plus.IsEnabled = panel.IsEnabled = titleButton.IsEnabled = false;
        input.Clear();
        send.Content = "■";
        send.ToolTip = "Stop";
        Add(new("user", q, "You"));
        Save();
        try
        {
            await Run(active.Token);
            if (Enabled("hooks") && Pref("hook") != "" && !ReadOnlyMode && Enabled("allowShell", true) && agent.IsChecked == true && Directory.Exists(s.Root))
            {
                var result = await Execute("powershell", new JsonObject { ["command"] = Pref("hook") }, active.Token);
                Add(new("tool", Shorten(result, 1000), "Post-task command"));
            }
            TraceTurn("completed", Tag);
            Notify("Task completed");
        }
        catch (OperationCanceledException) { TraceTurn("cancelled", ""); status.Text = "Stopped"; queue.Clear(); steering = null; }
        catch (Exception ex) { TraceTurn("failed", ex.GetType().Name); queue.Clear(); steering = null; Add(new("tool", ex.Message, "Notice")); status.Text = "Task interrupted. Check Ollama and your model profile."; }
        finally { turnImages.Clear(); if (!s.Temp) vault.Remove(Scope("running"), s.Id); Save(); ShowChanges(); active.Dispose(); active = null; sidebar.IsEnabled = controls.IsEnabled = plus.IsEnabled = panel.IsEnabled = titleButton.IsEnabled = true; UpdateHeader(); send.Content = "↑"; send.ToolTip = "Send"; input.Focus(); ContinueQueue(); }
    }
}
public class Start
{
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ShowWindow(nint h, int cmd);
    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SetForegroundWindow")] static extern bool ActivateWindow(nint h);
    [STAThread]
    public static void Main(string[] args)
    {
#if SMOKE
        if(args is ["--desktop-fixture",var token]&&Guid.TryParseExact(token,"N",out _)){OpnCodex.Main.TestDesktop(token);return;}
        if(args is ["--fixture"]){OpnCodex.Main.TestServer();return;}
#endif
        if (args is ["--dots", var owner])
        {
            try
            {
                OpnCodex.Main.DotLoop(owner).GetAwaiter().GetResult();
            }
            catch { Environment.ExitCode = 1; }
            return;
        }
        if (args is ["--inference", var pipe])
        {
            try
            {
                Inference.Worker(pipe).GetAwaiter().GetResult();
            }
            catch (IOException) { }
            catch (TimeoutException) { }
            return;
        }
        using var single = new Mutex(true, "Local\\OpnCodex-" + (Environment.GetEnvironmentVariable("OPN_TEST_DIR") == null ? "Session" : "Tests"), out bool first);
        if (!first)
        {
            foreach (var other in Process.GetProcessesByName("OpnCodex"))
            {
                if (other.Id != Environment.ProcessId && other.MainWindowHandle != 0)
                {
                    ShowWindow(other.MainWindowHandle, 9);
                    ActivateWindow(other.MainWindowHandle);
                    return;
                }
            }
            return;
        }
        OpnCodex.Main.MainEntry();
    }
}



