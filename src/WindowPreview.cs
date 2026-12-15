using System.Windows.Input;
namespace OpnCodex;

public partial class Main
{
    void InspectWindow(object sender, MouseButtonEventArgs e) => WindowPreview();
    void WindowPreview()
    {
        if (target == 0 || active != null)
            return;
        var w = Child("Computer Use · " + Shorten(Caption(target), 65), 1040, 750);
        var root = new DockPanel { Margin = new Thickness(16) };
        w.Content = root;
        var image = new Image { Stretch = Stretch.Uniform, Cursor = Cursors.Cross };
        var note = Txt("Loading window…", 13, "#BBBBBB");
        note.Margin = new Thickness(3, 10, 3, 10);
        var mode = "window_click";
        var bar = Bar();
        DockPanel.SetDock(bar, Dock.Top);
        root.Children.Add(bar);
        var command = Entry();
        command.Width = 300;
        var fields = new ComboBox { Width = 215, Margin = new Thickness(3), ToolTip = "Use Controls to find editable fields" };
        bool busy = false;
        using var quit = new CancellationTokenSource();
        async Task Run(string tool, JsonObject args)
        {
            if (busy || !w.IsVisible)
                return;
            try
            {
                busy = true;
                if (tool != "")
                {
                    var response = await WindowTask(tool, args, quit.Token);
                    if (tool == "window_controls")
                    {
                        fields.Items.Clear();
                        foreach (var f in knownFields)
                            fields.Items.Add(Shorten(f.Label, 45));
                        if (fields.Items.Count > 0)
                            fields.SelectedIndex = 0;
                        ViewText("Control centers", response);
                    }
                }
                var bitmap = await Capture(quit.Token);
                image.Source = bitmap;
                note.Text = mode + "    ·    " + bitmap.PixelWidth + " × " + bitmap.PixelHeight + "    ·    Select a point to review an action";
                if (tool == "window_fill")
                    fields.Items.Clear();
                if (tool is "window_type" or "window_fill")
                    command.Clear();
            }
            catch (OperationCanceledException) { note.Text = "Cancelled · refresh before continuing."; }
            catch (Exception ex) { note.Text = Shorten(ex.Message, 150); }
            finally { busy = false; }
        }
        bar.Children.Add(AsyncBtn("Refresh", () => Run("", new())));
        foreach (var pair in new[] { ("Click", "window_click"), ("Double", "window_double_click"), ("Right", "window_right_click"), ("Hover", "window_hover"), ("Scroll ↑", "up"), ("Scroll ↓", "down") })
            bar.Children.Add(Btn(pair.Item1, () => { mode = pair.Item2; note.Text = pair.Item1 + " · choose a point on the preview"; }));
        if (Enabled("uia"))
            bar.Children.Add(AsyncBtn("Controls", () => Run("window_controls", new())));
        bar.Children.Add(Btn("Disconnect", () => { Disconnect(); w.Close(); }));
        var footer = Bar(command, AsyncBtn("Type", () => Run("window_type", new() { ["text"] = command.Text })), AsyncBtn("Tab", () => Run("window_key", new() { ["key"] = "Tab" })), AsyncBtn("Enter", () => Run("window_key", new() { ["key"] = "Enter" })));
        if (Enabled("uia"))
        {
            footer.Children.Add(fields);
            footer.Children.Add(AsyncBtn("Fill field", async () =>
            {
                if (fields.SelectedIndex < 0)
                {
                    note.Text = "Choose Controls first to inspect editable fields.";
                    return;
                }
                await Run("window_fill", new()
                {
                    ["field"] = fields.SelectedIndex + 1,
                    ["text"] = command.Text
                });
            }));
        }
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);
        DockPanel.SetDock(note, Dock.Bottom);
        root.Children.Add(note);
        root.Children.Add(image);
        image.MouseLeftButtonUp += async (_, e) =>
        {
            if (image.Source is not System.Windows.Media.Imaging.BitmapSource pic || busy)
                return;
            var pt = e.GetPosition(image);
            var scale = Math.Min(image.ActualWidth / pic.PixelWidth, image.ActualHeight / pic.PixelHeight);
            var x = (int)Math.Floor((pt.X - image.ActualWidth / 2) / scale + pic.PixelWidth / 2);
            var y = (int)Math.Floor((pt.Y - image.ActualHeight / 2) / scale + pic.PixelHeight / 2);
            var args = new JsonObject { ["x"] = x, ["y"] = y };
            if (mode is "up" or "down")
                args["direction"] = mode;
            await Run(mode is "up" or "down" ? "window_scroll" : mode, args);
        };
        w.Loaded += async (_, _) => await Run("", new());
        w.Closed += (_, _) => quit.Cancel();
        w.ShowDialog();
    }
}
