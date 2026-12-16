namespace OpnCodex;

public partial class Main
{
    // This suite only renders the test client's own UI. It never runs approved commands.
    void EnglishUi()
    {
        Check(pages.Length == 34 && catalog.Length == 14, "page and model counts");
        Check(new Session().Title == "New chat", "empty conversation title");
        Check(questionTitle.Text == "What are we working on?" && hint.Text == "Ask OpnCodex anything", "English composer defaults");
        foreach (var row in pages)
        {
            Page(row.page);
            UpdateLayout();
            Check(current == row.page && body.Children.Count > 2, "render " + row.page);
        }

        find.Text = "offline chat transfers";
        Check(links.ContainsKey("Connections"), "English settings search");
        find.Clear();
        tab = "Discover";
        Page("Models");
        Check(modelRows?.Children.Count == catalog.Length, "render model catalog");
        Check(catalog.Count(c => c.statusAtReview == "Deferred") == 2, "high-memory catalog warnings");
        Back();

        foreach (var (label, prefix) in new[] {
            ("Explain project", "Explain the architecture"),
            ("Review code", "Review the code"),
            ("Add tests", "Find an important function")
        })
        {
            var button = LogicalTreeHelper.GetChildren(welcome).OfType<WrapPanel>()
                .SelectMany(p => p.Children.OfType<Button>()).Single(b => b.Content.ToString() == label);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(input.Text.StartsWith(prefix, StringComparison.Ordinal), label);
        }
        input.Clear();

        Set("language", "Deutsch");
        LoadProfile();
        Check(Pref("language") == "German" && hint.Text != "Ask OpnCodex anything", "preserve explicit legacy composer preference");
        Set("language", "English");
        ApplyPrefs();
        Check(hint.Text == "Ask OpnCodex anything", "restore English composer");

        foreach (var accept in new[] { false, true })
        {
            const string title = "English UI test";
            bool matched = false;
            Dispatcher.BeginInvoke(() =>
            {
                var dialog = OwnedWindows.OfType<Window>().Single(w => w.Title == title && w.IsVisible);
                try
                {
                    var buttons = ((DockPanel)dialog.Content).Children.OfType<StackPanel>()
                        .SelectMany(p => p.Children.OfType<Button>()).ToList();
                    var cancel = buttons.SingleOrDefault(b => b.Content.ToString() == "Cancel");
                    var allow = buttons.SingleOrDefault(b => b.Content.ToString() == "Allow once");
                    if (cancel == null || allow == null || !cancel.IsCancel || !cancel.IsDefault)
                        return;
                    matched = true;
                    (accept ? allow : cancel).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }
                finally
                {
                    if (dialog.IsVisible)
                        dialog.DialogResult = false;
                }
            });
            bool accepted = false;
            try
            {
                Review(title, "Test preview only", Preview("Example text"));
                accepted = true;
            }
            catch (OperationCanceledException) { }
            Check(matched && accepted == accept, accept ? "Allow once closes the sample preview" : "Cancel is the safe default");
        }
    }
}
