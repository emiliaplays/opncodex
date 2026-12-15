using System.Windows.Input;
using System.Windows.Media.Imaging;
namespace OpnCodex;

public partial class Main
{
    static readonly (string group, string page, string keywords)[] pages = [
     ("Profile","Profile","name avatar usage activity showcase"),
  ("Account","Account","Name, Nutzerkennung, E-Mail, Plan, Altersgruppe, Builder-Profil, Löschen."),
  ("Account","Parental controls","Familienkonten verknüpfen, Mitglieder hinzufügen und Regeln setzen."),
  ("Account","Trusted contact","Kontakt hinzufügen, Einwilligung und mögliche Benachrichtigung."),
  ("Account","Safety & wellbeing","Zusätzlichen Schutz für sensible Inhalte aktivieren."),
  ("Account","Usage & billing","Verbrauch, Plan, Limits, Verlauf, Reset und Planwechsel."),
  ("App","General","Standardrechte, Vollzugriff, Chatordner, Editor, Shell, Sprache, Startseite, Vollansicht, Autostart und Autoarchiv."),
  ("App","Appearance","Darstellungsstil, System, Hell, Dunkel, Preset, Akzent, Hintergrund, Text, App-Schrift und erweiterte Werte."),
  ("App","Notifications","Abschluss, Freigabe, Rückfrage, Dot, Ton und dienstbezogene Benachrichtigungen zu Aufgaben, Gruppen, Gesundheit, Bibliothek und Neuigkeiten."),
  ("App","Voice","Mikrofon, Sprache, Stimme, Chat-Hotkey, Diktat, globaler Hotkey, Einzeltipp, Live-Text, Lautstärkeabsenkung und Verlauf."),
  ("App","Configuration","Lokal oder Cloud, Geltungsbereich, config.toml, Freigaben, Sandbox, Websuche, Ausgabedetail, Zusammenfassung, Laufzeitwerkzeuge und Diagnose."),
  ("App","Personalization","Chat- und Codex-Erinnerungen, Übersicht, Werkzeug-Chats, Löschung, Schreibstil, Anweisungen und Referenzfoto."),
  ("App","Mini & Pets","Mini-Fenster, Begleiter anzeigen, Galerie, Erstellen, Alt+Win+P."),
  ("App","Keyboard shortcuts","Suche, Kategorien, Enter-Verhalten, neuer oder temporärer Chat, eigener Chat, Seitenchat, Verzweigen, Senden, Hintergrund, Warteschlange und Steuern."),
  ("Data & Privacy","Import","Andere KI-Apps, Inhalt auswählen, Import anpassen und automatischen Abgleich pausieren."),
  ("Data & Privacy","Archived chats","Leere Archivansicht und Wiederherstellen."),
  ("Data & Privacy","Device storage","Gerätespeicher, Chats, Worktrees, Visualisierungen, sonstige Daten, Ordner, Unteragenten und Bereinigung."),
  ("Data & Privacy","Data controls","Freigabelinks, Modellverbesserung, Netzwerk, Umgebung zurücksetzen, Kontaktdaten, Archiv, alle Chats löschen und Export."),
  ("Integrations","Plugins","Apps, MCPs, Skills, Suche, Verzeichnis, Hinzufügen und installierte Einträge."),
  ("Integrations","Passwords","Standardspeicher, Suche, 1Password einrichten, aktualisieren und gespeicherte Anmeldungen."),
  ("Integrations","Computer use","Dauerhaft erlaubte Apps, Chrome, Edge, Excel, Word und allgemeine App-Steuerung."),
  ("Integrations","Appshots","Aktives Fenster, Bild und Text, beide Alt-Tasten, Ziel und Aufnahmeton."),
  ("Integrations","Browser","Integrierter Browser, Web- und lokale Links, vollständige URL, Verlauf, Cache, Anmerkungen, CAPTCHA, Autofill und Import."),
  ("Integrations","Cloud computer","Arbeits-Cookies, Websitefreigaben, Vorgaben und Ausnahmen."),
  ("Coding","Hooks","Ereignisaktionen aus Konfiguration und Plugins, Leerzustand."),
  ("Coding","Model Providers","Integrierter Provider und weitere Gateways hinzufügen."),
  ("Coding","Connections","Diesen PC kontrollieren, andere Geräte, SSH, WSL, erlaubte Geräte, Kopplung und Wachhalten."),
  ("Coding","Codex Cloud","Umgebung suchen, anlegen, Repository, Werkzeuge, Einstellungen und persönlicher Tresor."),
  ("Coding","Code Review","Voreinstellungen, Review-Agent, Navigation, Repository-Auswahl, automatischer PR-Start, gründlicher Durchlauf und Credits."),
  ("Coding","Git","Branch-Präfix, Merge-Methode, Force-with-lease, Entwurfs-PR, Inline- oder separater Review, Commit- und PR-Vorgaben."),
  ("Coding","Worktrees","Allgemein, Umgebungen, Wurzel, vorheriges Fetch, automatische Bereinigung, Sicherung, Anzahl und Rückfrage."),
  ("Coding","Models","models ollama download install delete profile standard"),
  ("Coding","Automations","schedule tasks reminders"),
  ("Info","About OpnCodex","credits developers version info glitchbyemilia")
    ];
    string current = "General";
    readonly Dictionary<string, Button> links = [];
    static TextBlock Txt(string text, int size = 14, string color = "#EFEFEF", bool bold = false) => new() { Text = text, Foreground = ColorOf(color), FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    static Button Btn(string label, Action action, bool blue = false)
    {
        var button = new Button { Content = label, FontSize = 13, Background = ColorOf(blue ? "#2767BE" : "#282828"), Foreground = blue ? Brushes.White : ColorOf("#FFFFFF"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0, 0, 0), Padding = new Thickness(11, 6, 11, 6) };
        button.Click += (_, _) => { try { action(); } catch (Exception ex) { MessageBox.Show(ex.Message, "OpnCodex"); } };
        return button;
    }
    Button AsyncBtn(string label, Func<Task> run, bool blue = false)
    {
        var btn = Btn(label, () => { }, blue);
        btn.Click += async (_, _) => { btn.IsEnabled = false; try { await run(); } catch (OperationCanceledException) { } catch (Exception ex) { Alert(ex.Message); } finally { btn.IsEnabled = true; } };
        return btn;
    }
    static WrapPanel Bar(params UIElement[] controls)
    {
        var row = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        foreach (var c in controls)
            row.Children.Add(c);
        return row;
    }
    static Border Tile(UIElement child, int pad = 14, string bg = "#242424") => new() { Child = child, Padding = new Thickness(pad), CornerRadius = new CornerRadius(14), Background = ColorOf(bg), Margin = new Thickness(0, 8, 0, 6) };
    new void Title(string title, string sub)
    {
        body.Children.Add(Txt(title, 24, "#F7F7F7", true));
        var d = Txt(sub, 14, "#B2B0B0");
        d.Margin = new Thickness(0, 6, 0, 14);
        body.Children.Add(d);
    }
    void Section(string title)
    {
        var t = Txt(title, 14, "#F4F4F4", true);
        t.Margin = new Thickness(0, 32, 0, 15);
        body.Children.Add(t);
    }
    void Note(string text) => body.Children.Add(Tile(Txt(text, 13, "#C5CCDA"), 14, "#222830"));
    void Setting(string name, string hint, FrameworkElement? widget = null, Panel? into = null)
    {
        var row = new DockPanel { Margin = new Thickness(0, 13, 0, 13) };
        if (widget != null)
        {
            widget.VerticalAlignment = VerticalAlignment.Center;
            widget.MaxWidth = Math.Min(widget.MaxWidth, Math.Clamp((ActualWidth - 350) * .52, 185, 390));
            DockPanel.SetDock(widget, Dock.Right);
            row.Children.Add(widget);
        }
        var col = new StackPanel { Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
        col.Children.Add(Txt(name, 14, "#F2F1F1", true));
        if (hint != "")
        {
            var d = Txt(hint, 13, "#B5B3B3");
            d.Margin = new Thickness(0, 3, 0, 0);
            col.Children.Add(d);
        }
        row.Children.Add(col);
        (into ?? body).Children.Add(new Border { BorderBrush = ColorOf("#2D2C2C"), BorderThickness = new Thickness(0, 1, 0, 0), Child = row });
    }
    void Switch(string key, string name, string desc, bool def = false, Action? apply = null)
    {
        var dot = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(8), Background = Brushes.White };
        var pill = new Border { Width = 33, Height = 20, Padding = new Thickness(2), Child = dot, CornerRadius = new CornerRadius(10) };
        void Refresh()
        {
            bool on = Enabled(key, def);
            pill.Background = ColorOf(on ? "#306ACC" : "#383838");
            dot.HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        }
        Refresh();
        var btn = Btn("", () => { Set(key, Enabled(key, def) ? "0" : "1"); Refresh(); apply?.Invoke(); });
        btn.Content = pill;
        btn.Padding = new Thickness(0);
        btn.ToolTip = name;
        Setting(name, desc, btn);
    }
    void Pick(string key, string name, string desc, params string[] values)
    {
        var b = Btn(Pref(key, values[0]) + "   ⌄", () => { });
        b.Click += (_, _) => { MenuStart(b, name, b.TranslatePoint(new Point(), this).Y > ActualHeight / 2); foreach (var v in values) Option(v, () => { Set(key, v); ApplyPrefs(); if (key == "access") RefreshLists(); b.Content = v + "   ⌄"; if (key == "access") agent.IsChecked = v != "Chat only"; }, Pref(key, values[0]) == v); };
        Setting(name, desc, b);
    }
    static TextBox Entry(string value = "", bool multi = false) => new() { Text = value, Background = ColorOf("#242424"), Foreground = ColorOf("#FFFFFF"), BorderBrush = ColorOf("#434343"), CaretBrush = ColorOf("#FFFFFF"), Padding = new Thickness(9, 7, 9, 7), AcceptsReturn = multi, TextWrapping = multi ? TextWrapping.Wrap : TextWrapping.NoWrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MinHeight = multi ? 115 : 32, MaxHeight = multi ? 350 : 42 };
    string? Ask(string title, string value = "", bool multi = false, string help = "")
    {
        var w = new Window { Title = title, Owner = this, Width = 540, SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = ColorOf("#191919"), ResizeMode = ResizeMode.NoResize };
        var p = new StackPanel { Margin = new Thickness(23) };
        w.Content = p;
        p.Children.Add(Txt(title, 18, "#FFFFFF", true));
        if (help != "")
            p.Children.Add(Txt(help, 13, "#BBBBBB"));
        var t = Entry(value, multi);
        t.Margin = new Thickness(0, 15, 0, 14);
        p.Children.Add(t);
        var yes = Btn("OK", () => w.DialogResult = true, true);
        yes.IsDefault = !multi;
        var no = Btn("Cancel", () => w.DialogResult = false);
        no.IsCancel = true;
        var r = Bar(no, yes);
        r.HorizontalAlignment = HorizontalAlignment.Right;
        p.Children.Add(r);
        w.Loaded += (_, _) => { t.Focus(); t.SelectAll(); };
        return w.ShowDialog() == true ? t.Text.Trim() : null;
    }
    void Field(string key, string name, string def = "", bool multi = false, string help = "")
    {
        Setting(name, Shorten(Pref(key, def), 135), Btn("Edit", () => { if (Ask(name, Pref(key, def), multi, help) is string v) { Set(key, v); Identity(); Page(current); } }));
    }
    bool Confirm(string msg) => MessageBox.Show(this, msg, "OpnCodex", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    void Alert(string msg) => MessageBox.Show(this, msg, "OpnCodex");
    void ApplyPrefs()
    {
        ApplyPalette();
        panelVisible = Enabled("sidePanel") ? true : null;
        ResizeUI(null, null);
        FontFamily = new FontFamily(Pref("font", "Segoe UI"));
        FontSize = Pref("fontSize") switch
        {
            "Large" => 16,
            "Small" => 13,
            _ => 14
        };
        pageSurface.Background = ColorOf(Pref("theme", "Graphite") switch
        {
            "Midnight" => "#101721",
            "Black" => "#0B0B0B",
            _ => "#181818"
        });
        chatSurface.Background = pageSurface.Background;
        fill.Background = ColorOf(Pref("accent") switch
        {
            "Violet" => "#915BEB",
            "Green" => "#24956A",
            _ => "#0089FF"
        });
        questionTitle.Text = Pref("language") == "Deutsch" ? "Woran arbeiten wir?" : "What are we working on?";
        hint.Text = Pref("language") == "Deutsch" ? "Frag OpnCodex …" : "Ask OpnCodex anything";
    }
    void OpenPrefs(object sender, RoutedEventArgs e) => Page(Pref("lastPage", "General"));
    void Back(object? sender = null, RoutedEventArgs? e = null)
    {
        settings.Visibility = Visibility.Collapsed;
        conversation.Visibility = Visibility.Visible;
        fly.IsOpen = false;
        input.Focus();
    }
    void FindPage(object sender, TextChangedEventArgs e)
    {
        if (nav != null)
            BuildNav();
    }
    void BuildNav()
    {
        var keyword = find.Text.Trim();
        findHint.Visibility = keyword == "" ? Visibility.Visible : Visibility.Collapsed;
        nav.Children.Clear();
        links.Clear();
        string last = "";
        foreach (var (group, name, terms) in pages)
        {
            if (!(name + " " + terms + " " + group).Contains(keyword, StringComparison.OrdinalIgnoreCase))
                continue;
            if (group != last)
            {
                var header = Txt(group, 14, "#969696", true);
                header.Margin = new Thickness(8, 15, 0, 8);
                nav.Children.Add(header);
                last = group;
            }
            var b = Btn(name, () => Page(name));
            b.Background = name == current ? ColorOf("#31302F") : Brushes.Transparent;
            b.HorizontalContentAlignment = HorizontalAlignment.Left;
            b.Height = 31;
            b.Padding = new Thickness(9, 4, 8, 4);
            b.Margin = new Thickness(0);
            var icon = group switch
            {
                "Profile" => "\uE77B",
                "Account" => "\uE716",
                "App" => "\uE713",
                "Data & Privacy" => "\uE7B8",
                "Coding" => "\uE943",
                "Integrations" => "\uE774",
                _ => "\uE946"
            };
            icon = name switch
            {
                "Parental controls" => "\uE716",
                "Trusted contact" => "\uE77B",
                "Safety & wellbeing" => "\uEA18",
                "Usage & billing" => "\uE9D2",
                "Appearance" => "\uE790",
                "Notifications" => "\uEA8F",
                "Voice" => "\uE720",
                "Configuration" => "\uE9D9",
                "Personalization" => "\uE70F",
                "Mini & Pets" => "\uE899",
                "Keyboard shortcuts" => "\uE765",
                "Import" => "\uE896",
                "Archived chats" => "\uE7B8",
                "Device storage" => "\uEDA2",
                "Data controls" => "\uE72E",
                "Passwords" => "\uE8D7",
                "Computer use" => "\uE7F4",
                "Appshots" => "\uE722",
                "Browser" => "\uE774",
                "Cloud computer" => "\uE753",
                "Hooks" => "\uE71B",
                "Model Providers" => "\uE8A1",
                "Connections" => "\uE703",
                "Codex Cloud" => "\uE753",
                "Code Review" => "\uE8FD",
                "Worktrees" => "\uE8B7",
                "Models" => "\uE896",
                "Automations" => "\uE823",
                _ => icon
            };
            var glyph = Txt(icon, 13);
            glyph.FontFamily = new("Segoe Fluent Icons");
            glyph.Margin = new Thickness(0, 0, 10, 0);
            b.Content = Bar(glyph, Txt(name == "Profile" ? Nick : name));
            nav.Children.Add(b);
            links[name] = b;
        }
        if (links.Count == 0)
            nav.Children.Add(Txt("No matching settings", 14, "#A6A6A6"));
    }
    void Page(string name)
    {
        if (active != null)
            return;
        if (!pages.Any(p => p.page == name))
            name = "General";
        current = name;
        tune.IsOpen = fly.IsOpen = false;
        if (side != null)
        {
            side.Activate();
            Alert("Finish or close the side chat to change settings.");
            return;
        }
        settings.Visibility = Visibility.Visible;
        conversation.Visibility = Visibility.Collapsed;
        body.Children.Clear();
        settingsScroll.ScrollToTop();
        settingsMenu.Visibility = name == "Profile" ? Visibility.Collapsed : Visibility.Visible;
        settings.ColumnDefinitions[0].Width = new GridLength(name == "Profile" ? 0 : 290);
        body.MaxWidth = name == "Profile" ? 736 : 768;
        Set("lastPage", name);
        BuildNav();
        if (find.Text == "" && links.TryGetValue(name, out var b))
            b.BringIntoView();
        if (name == "About OpnCodex")
        {
            Info();
            return;
        }
        if (name == "Profile")
        {
            ProfilePage();
            return;
        }
        if (name == "Models")
        {
            ModelsPage();
            return;
        }
        BuildPage(name);
    }
    void Info()
    {
        Title("About OpnCodex", "Independent Windows desktop client for local AI");
        var badge = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 20, 0, 20) };
        badge.Children.Add(new Image { Source = new BitmapImage(new Uri("pack://application:,,,/app.ico")), Height = 64, Width = 64 });
        var title = Txt("OpnCodex", 30, "#FAFAFA", true);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        badge.Children.Add(title);
        badge.Children.Add(Txt("0.10.0    ·    Windows x64    ·    Ollama", 13, "#BDBDBD"));
        body.Children.Add(Tile(badge));
        Section("Developers");
        Setting("glitchbyemilia (Emilia Blau)", "Developer  ·  Project lead");
        Setting("codex (GPT-6.3 Astra)", "AI development assistant");
        Section("Project");
        Setting("Local inference", online ? "Ollama " + serverVersion + "  ·  " + inventory.Count + " model tags" : "Ollama offline", Btn("Manage models", () => Page("Models")));
        Setting("Documentation", "Local guide, tests and known limitations", Btn("Open", Guide));
        Setting("Open source", "Apache-2.0  ·  Third-party packages and model weights have separate licenses.", Btn("Notices", () => OpenDoc("NOTICE.md")));
        Note("Independent project. No OpenAI sign-in. Model aliases describe local presets. The actual engine is shown in Models.");
    }
}
