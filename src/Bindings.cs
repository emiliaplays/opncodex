using System.Windows.Input;
namespace OpnCodex;

public partial class Main
{
    static readonly (string Name, string Default)[] bindings = [
    ("New chat","Ctrl+N"),("Temporary chat","Ctrl+Shift+N"),("Standalone chat","Ctrl+Alt+N"),
 ("Open project","Ctrl+O"),("Branch chat","Ctrl+Alt+B"),("Find chat","Ctrl+K"),("Sidebar","Ctrl+B"),
 ("Settings","Ctrl+OemComma"),("Models","Ctrl+M"),("Profile","Ctrl+Shift+P"),("Outputs","Ctrl+Alt+O"),
 ("Terminal","Ctrl+Oem3"),("Git","Ctrl+Shift+G"),("Browser","Ctrl+Shift+B"),
 ("Appshot","Ctrl+Shift+I"),("Mini","Ctrl+Alt+M"),("Pet","Ctrl+Alt+P"),("Command menu","Ctrl+Shift+K")];
    string BindingFor(string key) => Pref("key." + key, bindings.First(x => x.Name == key).Default);
    static string KeyText(string value) => value.Replace("OemComma", ",").Replace("Oem3", "~");
    static string Chord(Key k, ModifierKeys mods) => new KeyGestureConverter().ConvertToInvariantString(new KeyGesture(k, mods))!;
    static KeyGesture ParseChord(string key) => (KeyGesture)new KeyGestureConverter().ConvertFromInvariantString(key)!;
    string? Conflicting(string action, string key)
    {
        var g = ParseChord(key);
        if (g.Key == Key.J && g.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            return "Side chat";
        if (g.Key is Key.Return or Key.Escape or Key.Tab || g.Modifiers == ModifierKeys.Control && g.Key is Key.A or Key.C or Key.V or Key.X or Key.Z or Key.Y)
            return "Editing";
        foreach (var pair in bindings)
        {
            if (action == pair.Name)
                continue;
            var other = ParseChord(BindingFor(pair.Name));
            if (g.Modifiers == other.Modifiers && g.Key == other.Key)
                return pair.Name;
        }
        return null;
    }
    bool RunShortcut(KeyEventArgs evt)
    {
        if (active != null)
            return false;
        foreach (var pair in bindings)
        {
            var gesture = ParseChord(BindingFor(pair.Name));
            if (!gesture.Matches(this, evt))
                continue;
            if (settings.IsVisible && pair.Name != "Settings")
                return false;
            evt.Handled = true;
            DispatchCommand(pair.Name);
            return true;
        }
        return false;
    }
    void DispatchCommand(string action)
    {
        switch (action)
        {
            case "Settings":
                if (settings.IsVisible)
                    Back();
                else
                    OpenPrefs(this, new());
                break;
            case "New chat":
                NewChat(null, null);
                break;
            case "Temporary chat":
                Temporary();
                break;
            case "Standalone chat":
                Standalone();
                break;
            case "Open project":
                Folder(this, new());
                break;
            case "Branch chat":
                Branch();
                break;
            case "Find chat":
                Search(this, new());
                break;
            case "Sidebar":
                ToggleSidebar(null, null);
                break;
            case "Models":
                Page("Models");
                break;
            case "Profile":
                Page("Profile");
                break;
            case "Terminal":
                Terminal();
                break;
            case "Git":
                GitPage();
                break;
            case "Browser":
                Browser();
                break;
            case "Outputs":
                TogglePanel(null, null);
                break;
            case "Appshot":
                Appshot();
                break;
            case "Mini":
                Mini();
                break;
            case "Pet":
                TogglePet();
                break;
            case "Command menu":
                Palette();
                break;
        }
    }
    void Palette()
    {
        var w = Child("Commands", 560, 500);
        var p = new DockPanel { Margin = new Thickness(16) };
        w.Content = p;
        var q = Entry();
        DockPanel.SetDock(q, Dock.Top);
        p.Children.Add(q);
        var list = new ListBox { Background = Brushes.Transparent, Foreground = ColorOf("#FFFFFF"), BorderThickness = new Thickness(0), Margin = new Thickness(0, 12, 0, 0) };
        p.Children.Add(list);
        Dictionary<string, Action> choices = new();
        foreach (var pair in bindings.Where(x => x.Name != "Command menu"))
            choices[pair.Name + "     " + KeyText(BindingFor(pair.Name))] = () => DispatchCommand(pair.Name);
        foreach (var page in pages)
            choices["Settings   /   " + page.page] = () => Page(page.page);
        void Refine()
        {
            list.Items.Clear();
            foreach (var name in choices.Keys.Where(k => k.Contains(q.Text, StringComparison.OrdinalIgnoreCase)))
                list.Items.Add(name);
            list.SelectedIndex = 0;
        }
        void PickOne()
        {
            if (list.SelectedItem is string name)
            {
                w.Close();
                choices[name]();
            }
        }
        q.TextChanged += (_, _) => Refine();
        Refine();
        w.Loaded += (_, _) => q.Focus();
        list.MouseDoubleClick += (_, _) => PickOne();
        w.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) w.Close(); else if (e.Key == Key.Enter) PickOne(); else if (e.Key is Key.Down or Key.Up) { if (list.Items.Count > 0) { list.SelectedIndex = Math.Clamp(list.SelectedIndex + (e.Key == Key.Up ? -1 : 1), 0, list.Items.Count - 1); list.ScrollIntoView(list.SelectedItem); } e.Handled = true; } };
        w.ShowDialog();
    }
    void EditKey(string action)
    {
        var w = Child("Change shortcut", 480, 210);
        var stack = new StackPanel { Margin = new Thickness(26) };
        stack.Children.Add(Txt(action, 19, "#FFFFFF", true));
        stack.Children.Add(Txt("Press Ctrl or Alt and another key. Esc cancels.", 14, "#BBBBBB"));
        var error = Txt("", 14, "#F3BB77");
        stack.Children.Add(error);
        w.Content = stack;
        w.PreviewKeyDown += (_, e) =>
        {
            e.Handled = true;
            if (e.Key == Key.Escape)
            {
                w.Close();
                return;
            }
            var k = e.Key == Key.System ? e.SystemKey : e.Key;
            if (k is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift)
                return;
            if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt)) == 0)
                return;
            try
            {
                var value = Chord(k, Keyboard.Modifiers);
                string? conflict = Conflicting(action, value);
                if (conflict != null)
                {
                    error.Text = "Already assigned to " + conflict;
                    return;
                }
                Set("key." + action, value);
                w.Close();
            }
            catch { error.Text = "Choose another shortcut."; }
        };
        w.ShowDialog();
        Page(current);
    }
    void BindingsPanel()
    {
        Setting("Custom shortcuts", "Click a shortcut to change it. Changes are local to this profile.", Btn("Reset all", () => { foreach (var pair in bindings) prefs.Remove("key." + pair.Name); Set("keysUpdated", "1"); Page(current); }));
        var box = Entry();
        box.ToolTip = "Filter shortcuts";
        body.Children.Add(box);
        var results = new StackPanel { Margin = new Thickness(0, 9, 0, 0) };
        body.Children.Add(results);
        void FilterKeys()
        {
            results.Children.Clear();
            foreach (var pair in bindings)
                if ((pair.Name + " " + BindingFor(pair.Name)).Contains(box.Text, StringComparison.OrdinalIgnoreCase))
                    Setting(pair.Name, "", Btn(KeyText(BindingFor(pair.Name)), () => EditKey(pair.Name)), results);
        }
        box.TextChanged += (_, _) => FilterKeys();
        FilterKeys();
        Section("Fixed actions");
        Setting("Side chat", "", Txt("Ctrl+Shift+J"));
        Setting("Queue / steer", "During generation", Txt("Enter  /  Ctrl+Enter"));
        Setting("Stop or back", "", Txt("Esc"));
        Setting("Paste image", "", Txt("Ctrl+V"));
    }
}
