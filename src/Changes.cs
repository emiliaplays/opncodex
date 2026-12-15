namespace OpnCodex;

public partial class Main
{
    record Change(string Name, string Original, string Revised, byte[]? OldBytes, byte[] NewBytes)
    {
        public (int plus, int minus) Counts()
        {
            string[] Lines(string x) => x == "" ? [] : x.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
            var a = Lines(Original);
            var b = Lines(Revised);
            var count = a.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
            int same = 0;
            foreach (string line in b)
                if (count.GetValueOrDefault(line) > 0)
                {
                    count[line]--;
                    same++;
                }
            return (b.Length - same, a.Length - same);
        }
    }
    readonly Dictionary<string, List<Change>> edits = new();
    List<Change> Batch()
    {
        if (!edits.TryGetValue(s.Id, out var b))
            edits[s.Id] = b = vault.Get<List<Change>>(Scope("edits"), s.Id) ?? [];
        return b;
    }
    void Record(string path, string before, string after, byte[]? prev)
    {
        var lst = Batch();
        lst.Add(new Change(Path.GetRelativePath(s.Root, path), before, after, prev, File.ReadAllBytes(path)));
        KeepEdits();
    }
    void Compare(Change change)
    {
        var pair = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Margin = new Thickness(10) };
        pair.Children.Add(Preview(change.Original));
        pair.Children.Add(Preview(change.Revised));
        new Window { Owner = this, Width = Math.Min(1100, ActualWidth), Height = Math.Min(740, ActualHeight), Content = pair, WindowStartupLocation = WindowStartupLocation.CenterOwner, Title = change.Name + "    ·    Before / After", Background = ColorOf("#202020") }.ShowDialog();
    }
    void UndoEdit()
    {
        if (active != null)
            return;
        var b = Batch();
        if (b.Count == 0)
            return;
        var last = b.Last();
        if (MessageBox.Show(this, "Undo latest edit to " + last.Name + "?" + (last.OldBytes == null ? " This removes the newly created file." : ""), "Undo", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;
        try
        {
            RestoreLatest();
            Save();
            ShowChanges();
            status.Text = "Undone · " + last.Name;
        }
        catch (Exception ex) { status.Text = ex.Message; }
    }
    void RestoreLatest()
    {
        var b = Batch();
        var last = b.Last();
        string p = Safe(s.Root, last.Name);
        if (!File.ReadAllBytes(p).SequenceEqual(last.NewBytes))
            throw new IOException("File changed since the edit. Undo cancelled.");
        if (last.OldBytes == null)
        {
            File.Delete(p);
            s.Results.RemoveAll(x => x == p);
        }
        else
        {
            var tmp = p + "." + Guid.NewGuid().ToString("N");
            File.WriteAllBytes(tmp, last.OldBytes);
            File.Move(tmp, p, true);
        }
        b.RemoveAt(b.Count - 1);
        KeepEdits();
    }
    Border? card;
    void ShowChanges(bool full = false)
    {
        if (card != null)
            chat.Children.Remove(card);
        var b = Batch();
        if (b.Count == 0)
            return;
        var data = b.GroupBy(x => x.Name).Select(g => g.Last() with { Original = g.First().Original }).ToList();
        var list = new StackPanel();
        card = new Border { Child = list, Background = ColorOf("#1E1D1D"), BorderBrush = ColorOf("#373535"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 0, 18) };
        FrameworkElement Stats(int plus, int minus)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal };
            p.Children.Add(new TextBlock { Foreground = ColorOf("#35D986"), Text = "+" + plus, FontSize = 13 });
            p.Children.Add(new TextBlock { Foreground = ColorOf("#FF5D56"), Text = "  -" + minus, FontSize = 13 });
            return p;
        }
        var head = new DockPanel { Margin = new Thickness(12, 12, 12, 12) };
        var review = new Button { Content = "View changes", Background = ColorOf("#353333"), FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
        review.Click += (_, _) => { if (data.Count == 1) Compare(data[0]); else { MenuStart(review, "View changes", true); foreach (var file in data) Option(file.Name, () => Compare(file)); } };
        DockPanel.SetDock(review, Dock.Right);
        head.Children.Add(review);
        var undo = new Button { Content = "Undo ↶", FontSize = 13, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center, ToolTip = "Undo latest edit" };
        undo.Click += (_, _) => UndoEdit();
        DockPanel.SetDock(undo, Dock.Right);
        head.Children.Add(undo);
        head.Children.Add(new Border { Width = 40, Height = 40, Background = ColorOf("#171717"), CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 10, 0), Child = new TextBlock { Text = "\uE8A5", FontFamily = new FontFamily("Segoe Fluent Icons"), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, FontSize = 17 } });
        var title = new StackPanel();
        title.Children.Add(new TextBlock { Text = "Edited " + data.Count + (data.Count == 1 ? " file" : " files"), FontWeight = FontWeights.SemiBold });
        title.Children.Add(Stats(data.Sum(f => f.Counts().plus), data.Sum(f => f.Counts().minus)));
        head.Children.Add(title);
        list.Children.Add(new Border { Child = head, Background = ColorOf("#242222"), CornerRadius = new CornerRadius(10, 10, 0, 0), BorderBrush = ColorOf("#373535"), BorderThickness = new Thickness(0, 0, 0, 1) });
        foreach (var file in data.Take(full ? data.Count : 3))
        {
            var row = new DockPanel();
            var counts = file.Counts();
            var stats = Stats(counts.plus, counts.minus);
            DockPanel.SetDock(stats, Dock.Right);
            row.Children.Add(stats);
            row.Children.Add(new TextBlock { Text = file.Name, TextTrimming = TextTrimming.CharacterEllipsis });
            var button = new Button { HorizontalContentAlignment = HorizontalAlignment.Stretch, Content = row, Padding = new Thickness(12, 8, 12, 8) };
            button.Click += (_, _) => Compare(file);
            list.Children.Add(button);
        }
        if (data.Count > 3)
        {
            var more = new Button { Content = full ? "Show less   ⌃" : $"Show {data.Count - 3} more files   ⌄", HorizontalContentAlignment = HorizontalAlignment.Left, Background = ColorOf("#242222"), Padding = new Thickness(12, 8, 12, 8) };
            more.Click += (_, _) => ShowChanges(!full);
            list.Children.Add(more);
        }
        chat.Children.Add(card);
        scroll.ScrollToEnd();
    }
}

