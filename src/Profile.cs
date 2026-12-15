using System.Windows.Media.Imaging;
using System.Windows.Controls.Primitives;
namespace OpnCodex;

public partial class Main
{
    string graphMode = "Daily";
    void ProfilePage()
    {
        var bar = new DockPanel();
        var buttons = Bar(Btn("Edit", () => Page("Account")), Btn("Private", () => Alert("Local profile · no public URL. Nothing is uploaded.")), Btn("Share", () => ShareSnapshot(true)));
        DockPanel.SetDock(buttons, Dock.Right);
        bar.Children.Add(buttons);
        bar.Children.Add(Bar(Btn("←   Back", () => Back()), Btn("Switch profile", () => Page("Account"))));
        body.Children.Add(bar);
        var col = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 62, 0, 42) };
        var badge = new Border { Width = 112, Height = 112, CornerRadius = new CornerRadius(56), Background = new LinearGradientBrush(Color.FromRgb(90, 145, 250), Color.FromRgb(89, 52, 170), 45), HorizontalAlignment = HorizontalAlignment.Center };
        var initial = Txt(avatar.Text, 42, "White", true);
        initial.HorizontalAlignment = HorizontalAlignment.Center;
        badge.Child = initial;
        try
        {
            if (File.Exists(Pref("picture")))
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.DecodePixelWidth = 224;
                bi.UriSource = new Uri(Pref("picture"));
                bi.EndInit();
                badge.Background = new ImageBrush(bi) { Stretch = Stretch.UniformToFill };
                badge.Child = null;
            }
        }
        catch { }
        col.Children.Add(badge);
        var nick = Txt(Nick, 24, "#F5F5F5", true);
        nick.HorizontalAlignment = HorizontalAlignment.Center;
        nick.Margin = new Thickness(0, 10, 0, 5);
        col.Children.Add(nick);
        var handle = Txt("@" + Handle, 14, "#999999");
        handle.HorizontalAlignment = HorizontalAlignment.Center;
        col.Children.Add(handle);
        body.Children.Add(col);
        Metrics();
        Section("Showcase");
        var card = new StackPanel { Margin = new Thickness(12, 46, 12, 46), HorizontalAlignment = HorizontalAlignment.Center };
        var label = Txt(Pref("showcase", "Feature a local project on your profile"), 14, "#B9B7B7");
        label.Margin = new Thickness(0, 5, 0, 12);
        card.Children.Add(label);
        card.Children.Add(Btn("Choose project", () => { var d = new Microsoft.Win32.OpenFolderDialog(); if (d.ShowDialog() == true) { Set("showcase", Path.GetFileName(d.FolderName)); Page(current); } }));
        body.Children.Add(Tile(card, 14, "#2D2C2C"));
        Heatmap();
    }
    void ExportCard()
    {
        var d = new Microsoft.Win32.SaveFileDialog { FileName = "OpnCodex-profile.md", Filter = "Markdown|*.md" };
        if (d.ShowDialog() == true)
            File.WriteAllText(d.FileName, "# " + Nick + "\n@" + Handle + "\n\n" + Pref("showcase"));
    }
    void Metrics()
    {
        var events = vault.All<Usage>(Scope("usage"));
        var totals = events.GroupBy(x => x.At.Date).ToDictionary(g => g.Key, g => g.Sum(x => x.Input + x.Output));
        int longest = 0, streak = 0;
        var prior = DateTime.MinValue;
        foreach (var date in totals.Keys.Order())
        {
            streak = (date - prior).Days == 1 ? streak + 1 : 1;
            longest = Math.Max(streak, longest);
            prior = date;
        }
        if (prior < DateTime.Today.AddDays(-1))
            streak = 0;
        var grid = new UniformGrid { Columns = 5 };
        void Stat(string label, string value)
        {
            var p = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            var t = Txt(value, 14, "#EFEFEF", true);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            p.Children.Add(t);
            p.Children.Add(Txt(label, 13, "#ADA9A9"));
            grid.Children.Add(p);
        }
        Stat("Lifetime tokens", totals.Values.Sum().ToString("N0"));
        Stat("Peak tokens", totals.Values.DefaultIfEmpty().Max().ToString("N0"));
        var secs = events.Select(x => x.Seconds).DefaultIfEmpty().Max();
        Stat("Longest call", TimeSpan.FromSeconds(secs).ToString(@"hh\:mm\:ss"));
        Stat("Longest streak", longest + " days");
        Stat("Current streak", streak + " days");
        var tile = Tile(grid, 12, "#1C1C1C");
        tile.BorderBrush = ColorOf("#323232");
        tile.BorderThickness = new Thickness(1);
        body.Children.Add(tile);
    }
    void Heatmap()
    {
        Section("Token activity");
        var controls = Bar();
        foreach (var mode in new[] { "Daily", "Weekly", "Cumulative" })
            controls.Children.Add(Btn(mode, () => { graphMode = mode; Page(current); }, mode == graphMode));
        body.Children.Add(controls);
        var daily = vault.All<Usage>(Scope("usage")).GroupBy(x => x.At.Date).ToDictionary(g => g.Key, g => g.Sum(x => x.Input + x.Output));
        var first = DateTime.Today.AddDays(-363);
        var grid = new UniformGrid { Rows = 7, Columns = 52, Margin = new Thickness(0, 14, 0, 0) };
        double Score(DateTime d) => graphMode == "Daily" ? daily.GetValueOrDefault(d) : daily.Where(x => x.Key <= d && (graphMode == "Cumulative" || x.Key > d.AddDays(-7))).Sum(x => x.Value);
        double maxValue = Math.Max(1, Enumerable.Range(0, 364).Max(n => Score(first.AddDays(n))));
        for (int row = 0; row < 7; row++)
            for (int col = 0; col < 52; col++)
            {
                var day = first.AddDays(col * 7 + row);
                double value = Score(day);
                grid.Children.Add(new Border { Height = 12, Margin = new Thickness(1), CornerRadius = new CornerRadius(3), ToolTip = day.ToString("d MMM yyyy") + " · " + value.ToString("N0") + " tokens", Background = value == 0 ? ColorOf("#303030") : new SolidColorBrush(Color.FromRgb(14, (byte)(70 + 110 * value / maxValue), (byte)(135 + 120 * value / maxValue))) });
            }
        body.Children.Add(grid);
        body.Children.Add(Txt(first.ToString("dd MMM yyyy") + "   →   Today     ·     Local calls since installation. Weekly = trailing 7 days.", 12, "#9D9D9D"));
    }
    void ChangeProfile(string id)
    {
        if (side != null)
        {
            Alert("Close the side chat before switching profiles.");
            return;
        }
        if (downloads.Count > 0)
        {
            Alert("Finish or cancel downloads first.");
            return;
        }
        Stash();
        pet?.Close();
        RevokeAll();
        profile = id;
        vault.Put("app", "profile", profile);
        queue.Clear();
        find.Clear();
        LoadProfile();
        Page("Account");
    }
    void Accounts()
    {
        Field("name", "Name", Nick);
        Field("handle", "Username", Handle);
        Field("email", "Email (optional)");
        Setting("Avatar", "Local image", Btn("Choose…", () => { var d = new Microsoft.Win32.OpenFileDialog { Filter = "Image|*.jpg;*.jpeg;*.png" }; if (d.ShowDialog() == true) { Set("picture", d.FileName); Page("Profile"); } }));
        Setting("Profile", "Local · private", Btn("View profile", () => Page("Profile")));
        Section("Local profiles");
        Note("Profiles organize data under this Windows account. They are not authentication or parental controls.");
        foreach (var id in vault.All<string>("accounts").Append("primary").Distinct())
        {
            var local = id;
            var title = vault.Get<Dictionary<string, string>>("settings", id)?.GetValueOrDefault("name") ?? "Primary";
            Setting(title, local == profile ? "Active" : "Local profile", local == profile ? null : Btn("Switch", () => ChangeProfile(local)));
        }
        Setting("New profile", "Separate local chats and preferences", Btn("Create", () => { if (Ask("Profile name") is { Length: > 0 } name) { var id = Guid.NewGuid().ToString("N"); vault.Put("accounts", id, id); vault.Put("settings", id, new Dictionary<string, string> { { "name", name }, { "handle", name.Replace(" ", "").ToLowerInvariant() } }); ChangeProfile(id); } }));
        if (profile != "primary")
            Setting("Delete current profile", "Removes its chats, usage and preferences", Btn("Delete", () => { if (downloads.Count == 0 && Confirm("Permanently delete this local profile and its data?")) { var old = profile; ChangeProfile("primary"); vault.Exec("DELETE FROM store WHERE section LIKE @p0 OR (section IN ('settings','accounts') AND id=@p1)", old + "/%", old); Page("Account"); } }));
    }
    void OpenDoc(string name)
    {
        var f = Path.Combine(AppContext.BaseDirectory, name);
        if (File.Exists(f))
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "notepad.exe")) { ArgumentList = { f } });
        else
            Alert("See " + name + " in the source package.");
    }
}
