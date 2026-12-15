using System.Windows.Input;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Text.RegularExpressions;
namespace OpnCodex;

public partial class Main
{
    static readonly string[] levels = ["Minimal", "Low", "High", "Very high", "Max"];
    static readonly int[] limits = [1024, 3072, 8192, 12288, 16384];
    int Level => s.Level is >= 0 and <= 4 ? s.Level : Tag == ids[0] ? 1 : 2;
    bool syncing;
    bool? panelVisible;
    readonly List<string> pending = [];
    void ChromeSize()
    {
        shell.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
        max.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
    }
    void ResizeUI(object? sender, SizeChangedEventArgs? e)
    {
        if (panel == null)
            return;
        var space = ActualWidth / uiScale - (sidebar.Visibility == Visibility.Visible ? sidebar.Width : 0);
        panel.Visibility = (panelVisible ?? space >= 1390) ? Visibility.Visible : Visibility.Collapsed;
        chatTitle.MaxWidth = Math.Clamp(space - 180, 140, 430);
        panel.MaxHeight = Math.Max(180, ActualHeight / uiScale - 270);
    }
    void TogglePanel(object? sender, RoutedEventArgs? e)
    {
        panelVisible = panel.Visibility != Visibility.Visible;
        ResizeUI(null, null);
    }
    void ToggleSidebar(object? sender, RoutedEventArgs? e)
    {
        sidebar.Visibility = sidebar.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        ResizeUI(null, null);
    }
    void Win(object sender, RoutedEventArgs e)
    {
        switch (((Button)sender).Tag)
        {
            case "min":
                WindowState = WindowState.Minimized;
                break;
            case "close":
                Close();
                break;
            default:
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                break;
        }
    }
    void Hint(object sender, TextChangedEventArgs e)
    {
        hint.Visibility = input.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
    }
    void UpdateHeader()
    {
        project.Text = s.Root == "" ? "Open project" : Path.GetFileName(Path.TrimEndingDirectorySeparator(s.Root));
        project.ToolTip = s.Root;
        agent.IsEnabled = s.Root != "" && active == null;
        RefreshLists();
        UpdateLevel();
    }
    void UpdateLevel()
    {
        syncing = true;
        slider.Value = Level;
        syncing = false;
        effort.Text = levelName.Text = levels[Level];
        which.Content = Display(Tag) + "  ›";
        modelName.Text = Display(Tag);
        fill.Width = 14 + 50.5 * Level;
        fill.CornerRadius = Level == 4 ? new CornerRadius(12) : new CornerRadius(12, 0, 0, 12);
        slider.ToolTip = $"{(Level >= 2 ? "Thinking" : "Direct")} · {limits[Level]} tokens max";
        model.ToolTip = Tag + " · Ollama" + " · " + slider.ToolTip;
    }
    void LevelChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (syncing || !IsLoaded)
            return;
        s.Level = (int)Math.Round(e.NewValue);
        UpdateLevel();
    }
    void Fast(object o, RoutedEventArgs e)
    {
        s.Level = 0;
        UpdateLevel();
    }
    void Reset(object o, RoutedEventArgs e)
    {
        s.Level = -1;
        UpdateLevel();
    }
    void Choose(object sender, RoutedEventArgs e)
    {
        UpdateLevel();
        tune.HorizontalOffset = model.ActualWidth - 260;
        tune.IsOpen = true;
    }
    void ListModels(object sender, RoutedEventArgs e)
    {
        tune.IsOpen = false;
        MenuStart(model, "Select model", true);
        Option("Default", () => Use(DefaultTag));
        Sub("Recommended local profiles");
        foreach (var id in ids.Reverse())
            Option(Display(id) + (inventory.ContainsKey(id) ? "" : "   ↓"), () => Use(id), Tag == id);
        Option("Manage models…", () => Page("Models"));
        Sub("Ollama · installed");
        foreach (var id in inventory.Keys.Where(k => !ids.Contains(k) && !k.Contains("embed")).OrderByDescending(k => k == Tag || Enabled("fav:" + k)).ThenBy(k => k))
            Option(id, () => Use(id), Tag == id);
        Sub("Download");
        foreach (var x in catalog.Where(x => x.statusAtReview == "Download" && !inventory.ContainsKey(x.id)))
            Option("↓   " + x.id, () => { modelFilter = x.id; tab = "Discover"; Page("Models"); });
    }
    void MenuStart(Button source, string title = "", bool top = false)
    {
        fly.IsOpen = false;
        items.Children.Clear();
        fly.PlacementTarget = source;
        fly.Placement = top ? PlacementMode.Top : PlacementMode.Bottom;
        fly.HorizontalOffset = source == model ? source.ActualWidth - 260 : 0;
        if (title != "")
            Sub(title);
        fly.IsOpen = true;
    }
    void Sub(string text) => items.Children.Add(new TextBlock { Text = text, Foreground = ColorOf("#A3A1A1"), FontSize = 12, Margin = new Thickness(7, 3, 7, 5) });
    void Option(string text, Action action, bool selected = false)
    {
        var line = new DockPanel();
        if (selected)
        {
            var check = new TextBlock { Text = "✓", Margin = new Thickness(6, 0, 6, 0) };
            DockPanel.SetDock(check, Dock.Right);
            line.Children.Add(check);
        }
        line.Children.Add(new TextBlock { Text = text, TextTrimming = TextTrimming.CharacterEllipsis });
        var btn = new Button { Content = line, Foreground = ColorOf("#F4F4F4"), HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(7, 5, 7, 5), FontSize = 13.5 };
        btn.Click += (_, _) => { fly.IsOpen = false; try { action(); } catch (Exception ex) { Alert(ex.Message); } };
        items.Children.Add(btn);
    }
    void TopMenu(object sender, RoutedEventArgs e)
    {
        if (active != null)
            return;
        var btn = (Button)sender;
        string? key = (btn.Tag ?? btn.Content).ToString();
        MenuStart(btn, "", key is "Plus" or "Local" && btn.TranslatePoint(new Point(), this).Y > 200);
        if (settings.IsVisible && key == "File")
        {
            Option("Back to app", () => Back());
            Option("Exit", () => { exitRequested = true; Close(); exitRequested = false; });
            return;
        }
        switch (key)
        {
            case "File":
                Option("Temporary chat", Temporary);
                Option("Standalone chat", Standalone);
                Option("Settings      " + KeyText(BindingFor("Settings")), () => OpenPrefs(btn, e));
                Option("New chat     " + KeyText(BindingFor("New chat")), () => NewChat(null, null));
                Option("Open project…", () => Folder(btn, e));
                Option("Export chat…", () => Export(btn, e));
                Option("Exit", () => { exitRequested = true; Close(); exitRequested = false; });
                break;
            case "Edit":
                Option("Undo", () => input.Undo());
                Option("Cut", input.Cut);
                Option("Copy", input.Copy);
                Option("Paste", input.Paste);
                Option("Select all", input.SelectAll);
                break;
            case "View":
                Option("Commands…   " + KeyText(BindingFor("Command menu")), Palette);
                Option("Terminal", Terminal);
                Option("Single command", RunCommand);
                Option("Browser", Browser);
                Option("Git", GitPage);
                Option("Models", () => Page("Models"));
                Option("Sidebar     " + KeyText(BindingFor("Sidebar")), () => ToggleSidebar(null, null));
                Option("Outputs and sources", () => TogglePanel(null, null));
                Option("Search chats     " + KeyText(BindingFor("Find chat")), () => Search(btn, e));
                break;
            case "Chat":
                Option("Share snapshot", () => ShareSnapshot(false));
                Option("Side chat", () => SideChat(this, new()));
                Option("Activity", EventLog);
                if (s.Covered > 0)
                    Option("Context summary", () => ViewText($"First {s.Covered} messages", s.Summary));
                Option("Rename", Rename);
                Option("Branch chat", Branch);
                Option(s.Pinned ? "Unpin" : "Pin", () => { s.Pinned = !s.Pinned; Save(); });
                Option("Archive", () => Archive(true));
                Option("Export chat…", () => Export(btn, e));
                Option("OpenCode", () => OpenCode(btn, e));
                Option("Delete chat", () => DeleteChat(btn, e));
                break;
            case "Plus":
                Option("Appshot", Appshot);
                Option("Open browser", Browser);
                Option("Web search", SearchWeb);
                Option("Voice chat", VoiceChat);
                Option("Select skill", PickSkill);
                Option("Review changes", ReviewDiff);
                Option("Attach text, images or code…", () => Attach(btn, e));
                Option("Open project…", () => Folder(btn, e));
                if (target != 0)
                    Option("Preview window", WindowPreview);
                Option(desktop.Text, () => SelectWindow(btn, e));
                Option("OpenCode", () => OpenCode(btn, e));
                break;
            case "Help":
                Option("Guide", Guide);
                Option("About OpnCodex", About);
                break;
            default:
                Sub(Nick + "   ·   Local");
                Option(pet == null ? "Show Pet" : "Hide Pet", TogglePet);
                Option("Mini window", Mini);
                Option("Invite a friend", () => Alert("No public project link configured. Use the local distribution ZIP."));
                Option("Personalization", () => Page("Personalization"));
                Option("Profile", () => Page("Profile"));
                Option("Settings             " + KeyText(BindingFor("Settings")), () => OpenPrefs(btn, e));
                Option("Help", Guide);
                Option("About OpnCodex", About);
                Option("Switch profile", () => Page("Account"));
                break;
        }
    }
    void About() => Page("About OpnCodex");
    void Guide()
    {
        var f = Path.Combine(AppContext.BaseDirectory, "Start.md");
        if (File.Exists(f))
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "notepad.exe")) { ArgumentList = { f } });
        else
            About();
    }
    void Navigate(object sender, RoutedEventArgs e)
    {
        if (active != null || history.Items.Count == 0)
            return;
        history.SelectedIndex = Math.Clamp(history.SelectedIndex + int.Parse(((Button)sender).Tag.ToString()!), 0, history.Items.Count - 1);
    }
    void Hotkey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && active != null)
        {
            active.Cancel();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.J && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && !settings.IsVisible)
        {
            SideChat(this, new());
            e.Handled = true;
            return;
        }
        if (RunShortcut(e))
            return;
        if (settings.IsVisible)
        {
            if (e.Key == Key.Escape)
            {
                if (fly.IsOpen)
                    fly.IsOpen = false;
                else
                    Back();
                e.Handled = true;
            }
            return;
        }
        if (e.Key == Key.Escape)
        {
            fly.IsOpen = tune.IsOpen = false;
            if (query.Visibility == Visibility.Visible)
                Search(this, e);
            return;
        }
        if (Keyboard.Modifiers != ModifierKeys.Control || active != null)
            return;
        if (e.Key == Key.V && input.IsKeyboardFocused && Clipboard.ContainsImage())
        {
            var im = Clipboard.GetImage();
            if (im != null)
            {
                appshot = Png(im);
                RefreshLists();
                e.Handled = true;
            }
            return;
        }
    }
    void Search(object sender, RoutedEventArgs e)
    {
        if (active != null)
            return;
        if (sidebar.Visibility != Visibility.Visible)
            ToggleSidebar(null, null);
        if (query.Visibility == Visibility.Visible)
        {
            query.Clear();
            query.Visibility = Visibility.Collapsed;
            input.Focus();
        }
        else
        {
            query.Visibility = Visibility.Visible;
            query.Focus();
        }
    }
    void FilterChanged(object sender, TextChangedEventArgs e)
    {
        string term = query.Text.Trim();
        history.Items.Filter = term == "" ? null : item => item is Session a && (a.Title.Contains(term, StringComparison.OrdinalIgnoreCase) || a.Root.Contains(term, StringComparison.OrdinalIgnoreCase) || a.Draft.Contains(term, StringComparison.OrdinalIgnoreCase) || a.Lines.Any(l => l.Text.Contains(term, StringComparison.OrdinalIgnoreCase)));
    }
    void Filter(object sender, RoutedEventArgs e)
    {
        MenuStart((Button)sender, "Filter chats");
        Option("All chats", () => { query.Clear(); history.Items.Filter = null; });
        Option("Current project", () => { query.Clear(); string root = s.Root; history.Items.Filter = item => item is Session a && a.Root == root; });
    }
    void RefreshLists()
    {
        Resources["accessLabel"] = ReadOnlyMode ? "Read only" : "Ask before edits";
        agent.ToolTip = ReadOnlyMode ? "Read-only project access" : "Project tools · Changes require approval";
        chatTitle.Text = s.Temp ? "Temporary chat" : s.Lines.Count == 0 ? "New chat" : s.Title;
        projects.Children.Clear();
        foreach (var group in history.Items.OfType<Session>().Where(a => a.Root != "").GroupBy(a => a.Root).Take(5))
        {
            var path = group.Key;
            if (path != s.Root)
                Row(projects, "▱   " + Path.GetFileName(path), () => { NewChat(null, null); s.Root = path; UpdateHeader(); }, path);
            foreach (var a in group.Take(3))
                Row(projects, "      " + a.Title, () => history.SelectedItem = a, a.Title);
        }
        outputs.Children.Clear();
        sources.Children.Clear();
        attachments.Children.Clear();
        if (s.Results.Count == 0)
            Row(outputs, "Create an output", () => Export(this, new()), "Export as Markdown");
        foreach (string path in s.Results.Distinct().Reverse())
            FileRow(outputs, path);
        foreach (string path in s.Files.Concat(pending).Distinct().Reverse())
            FileRow(sources, path);
        if (s.Files.Count + pending.Count == 0)
            Row(sources, "＋    Add source", () => Attach(this, new()), "Attach a text file");
        if (appshot != null)
            attachments.Children.Add(Btn("Appshot  ×", () => { appshot = null; RefreshLists(); }));
        foreach (string path in pending)
        {
            var b = new Button { Content = Shorten(Path.GetFileName(path), 28) + "  ×", Background = ColorOf("#484747"), Margin = new Thickness(0, 0, 6, 7), FontSize = 12 };
            b.Click += (_, _) => { pending.Remove(path); RefreshLists(); };
            attachments.Children.Add(b);
        }
    }
    void FileRow(StackPanel list, string path) => Row(list, "▤    " + Path.GetFileName(path), () =>
    {
        if (!File.Exists(path))
            return;
        if (Pref("editor") == "Notepad")
        {
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "notepad.exe")) { ArgumentList = { path } });
            return;
        }
        if (Pref("editor") == "VS Code")
        {
            var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Microsoft VS Code", "Code.exe");
            if (File.Exists(exe))
            {
                Process.Start(new ProcessStartInfo(exe) { ArgumentList = { path } });
                return;
            }
        }
        Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe")) { Arguments = "/select,\"" + path.Replace("\"", "") + "\"" });
    }, path);
    void Row(StackPanel list, string title, Action action, string tip)
    {
        var b = new Button { Content = new TextBlock { Text = title, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 235 }, Padding = new Thickness(list == projects ? 7 : 0, 5, 0, 5), HorizontalContentAlignment = HorizontalAlignment.Left, ToolTip = tip, FontSize = list == projects ? 14 : 13, Foreground = ColorOf(list == projects ? "#D3D1D1" : "#ADAAAA") };
        b.Click += (_, _) => action();
        list.Children.Add(b);
    }
    void Attach(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Multiselect = true, Title = "Attach text or code" };
        if (dlg.ShowDialog() != true)
            return;
        foreach (string path in dlg.FileNames)
            if (!pending.Contains(path))
                pending.Add(path);
        RefreshLists();
        input.Focus();
    }
    bool AddFiles(ref string q)
    {
        try
        {
            PrepareImages();
            foreach (string path in pending.Where(p => !Picture(p)))
            {
                q += "\n\n--- Attached data: " + Path.GetFileName(path) + " ---\n" + Read(path);
                if (q.Length > 30000)
                    throw new IOException("Prompt and attachments exceed 30,000 characters.");
            }
            appshot = null;
            s.Files.AddRange(pending.Except(s.Files).ToList());
            pending.Clear();
            RefreshLists();
            return true;
        }
        catch (Exception e) { status.Text = e.Message; return false; }
    }
    void Export(object sender, RoutedEventArgs e)
    {
        if (active != null)
            return;
        var d = new Microsoft.Win32.SaveFileDialog { InitialDirectory = Pref("folder"), Filter = "Markdown|*.md", FileName = "Chat.md" };
        if (d.ShowDialog() != true)
            return;
        try
        {
            File.WriteAllText(d.FileName, string.Join("\n\n", s.Lines.Select(l => "## " + l.Label + "\n\n" + l.Text)));
            s.Results.Add(d.FileName);
            RefreshLists();
            Save();
        }
        catch (Exception ex) { status.Text = ex.Message; }
    }
    async void Dictate(object sender, RoutedEventArgs e)
    {
        input.Focus();
        await Task.Delay(150);
        if (!IsActive || !input.IsKeyboardFocused)
            return;
        var keys = new[] { K(91), K(72), K(72, true), K(91, true) };
        SendInput(4, keys, System.Runtime.InteropServices.Marshal.SizeOf<InputEvent>());
    }
    static RichTextBox Markdown(string part)
    {
        var doc = new FlowDocument { PagePadding = new Thickness(0), FontFamily = new FontFamily("Segoe UI"), FontSize = 14, Foreground = ColorOf("#F5F5F5") };
        foreach (var line in part.ReplaceLineEndings("\n").Split('\n'))
        {
            var str = line.TrimEnd();
            var h = Regex.Match(str, @"^(#{1,6})\s+");
            var p = new Paragraph { Margin = new Thickness(0), LineHeight = 22 };
            if (str == "")
            {
                p.LineHeight = 9;
                p.FontSize = 4;
            }
            if (h.Success)
            {
                str = str[h.Length..];
                p.FontWeight = FontWeights.SemiBold;
                p.FontSize = h.Groups[1].Length < 3 ? 18 : 16;
                p.Margin = new Thickness(0, 5, 0, 3);
            }
            if (str.StartsWith("- ") || str.StartsWith("* "))
            {
                str = "•     " + str[2..];
                p.Margin = new Thickness(7, 0, 0, 0);
            }
            foreach (string bit in Regex.Split(str, @"(\*\*[^*]+\*\*|\x60[^\x60]+\x60)"))
            {
                if (bit.StartsWith("**") && bit.EndsWith("**") && bit.Length > 4)
                    p.Inlines.Add(new Bold(new Run(bit[2..^2])));
                else if (bit.Length > 2 && bit[0] == 96 && bit[^1] == 96)
                    p.Inlines.Add(new Run(bit[1..^1]) { FontFamily = new FontFamily("Consolas"), Background = ColorOf("#343333") });
                else
                    p.Inlines.Add(new Run(bit));
            }
            doc.Blocks.Add(p);
        }
        return new RichTextBox(doc) { IsReadOnly = true, BorderThickness = new Thickness(0), Padding = new Thickness(0), Background = Brushes.Transparent, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    }
}


