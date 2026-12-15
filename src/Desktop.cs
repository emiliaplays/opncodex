using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
namespace OpnCodex;

public partial class Main
{
    readonly object captureToken = new();
    static string AccessibleNames(nint handle, int hiddenTop = 0)
    {
        if (!GetWindowRect(handle, out var bounds))
            throw new IOException("Window unavailable.");
        var scale = Math.Min(1, 1280d / Math.Max(bounds.W, bounds.H));
        var root = System.Windows.Automation.AutomationElement.FromHandle(handle);
        var walker = System.Windows.Automation.TreeWalker.ControlViewWalker;
        var result = new StringBuilder();
        int count = 0;
        void Visit(System.Windows.Automation.AutomationElement item, int depth)
        {
            if (depth > 10 || count++ >= 160)
                return;
            var info = item.Current;
            if (info.IsOffscreen || info.IsPassword)
                return;
            if (!string.IsNullOrWhiteSpace(info.Name))
            {
                var rect = info.BoundingRectangle;
                var x = (int)((rect.Left + rect.Width / 2 - bounds.x) * scale);
                var y = (int)((rect.Top + rect.Height / 2 - bounds.y) * scale);
                if (!rect.IsEmpty && x >= 0 && y >= hiddenTop && (hiddenTop == 0 || (rect.Top - bounds.y) * scale >= hiddenTop) && x < bounds.W * scale && y < bounds.H * scale)
                    result.AppendLine($"{info.LocalizedControlType} · {Shorten(info.Name, 100)} · center ({x},{y})" + (info.HasKeyboardFocus ? " · focused" : ""));
            }
            for (var next = walker.GetFirstChild(item); next != null && count < 160; next = walker.GetNextSibling(next))
                Visit(next, depth + 1);
        }
        Visit(root, 0);
        return Shorten(result.ToString(), 5000);
    }
    nint target;
    uint pid;
    BitmapSource? frame;
    record AppWindow(nint Handle, string Title);
    [StructLayout(LayoutKind.Sequential)]
    struct Box
    {
        public int x, y, r, b; public int W => r - x; public int H => b - y;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct XY
    {
        public int x, y;
    }
    delegate bool Visitor(nint h, nint param);
    const string U = "user32.dll", G = "gdi32.dll";
    [DllImport(U)] static extern bool EnumWindows(Visitor cb, nint data);
    [DllImport(U)] static extern bool IsWindowVisible(nint h);
    [DllImport(U)] static extern bool IsIconic(nint h);
    [DllImport(U)] static extern uint GetWindowThreadProcessId(nint h, out uint id);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern int GetWindowText(nint h, StringBuilder text, int max);
    [DllImport(U)] static extern bool GetWindowRect(nint h, out Box b);
    [DllImport(U)] static extern bool PrintWindow(nint h, nint dc, uint flags);
    [DllImport(U)] static extern nint GetDC(nint h);
    [DllImport(U)] static extern int ReleaseDC(nint h, nint dc);
    [DllImport(G)] static extern nint CreateCompatibleDC(nint dc);
    [DllImport(G)] static extern nint CreateCompatibleBitmap(nint dc, int w, int h);
    [DllImport(G)] static extern nint SelectObject(nint dc, nint o);
    [DllImport(G)] static extern bool DeleteObject(nint o);
    [DllImport(G)] static extern bool DeleteDC(nint dc);
    [DllImport(U)] static extern bool SetForegroundWindow(nint h);
    [DllImport(U)] static extern nint GetForegroundWindow();
    [DllImport(U)] static extern nint WindowFromPoint(XY xy);
    [DllImport(U)] static extern nint GetAncestor(nint h, uint mode);
    [DllImport(U)] static extern bool SetCursorPos(int x, int y);
    [DllImport(U)] static extern bool GetCursorPos(out XY p);
    [DllImport(U)] static extern short GetAsyncKeyState(int key);
    [DllImport(U)] static extern uint SendInput(uint count, InputEvent[] inputs, int size);
    [StructLayout(LayoutKind.Sequential)]
    struct InputEvent
    {
        public uint type; public Union u;
    }
    [StructLayout(LayoutKind.Explicit)]
    struct Union
    {
        [FieldOffset(0)] public MouseData m; [FieldOffset(0)] public KeyData k;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct MouseData
    {
        public int x, y, data; public uint flags, time; public nuint extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct KeyData
    {
        public ushort key, scan; public uint flags, time; public nuint extra;
    }
    static string Caption(nint h)
    {
        var text = new StringBuilder(512);
        GetWindowText(h, text, 512);
        return text.ToString();
    }
    void Disconnect()
    {
        knownFields.Clear();
        target = 0;
        frame = null;
        desktop.Text = "Computer Use";
        targetInfo.Text = "";
        targetInfo.Visibility = Visibility.Collapsed;
    }
    void SelectWindow(object sender, RoutedEventArgs e)
    {
        if (target != 0)
        {
            Disconnect();
            return;
        }
        if (!Enabled("control", true) && sender != captureToken)
        {
            Alert("Window control disabled.");
            return;
        }
        var list = new ListBox { DisplayMemberPath = "Title", Margin = new Thickness(3), Foreground = ColorOf("#EEEEEE"), Background = ColorOf("#242424"), BorderThickness = new Thickness(0) };
        EnumWindows((h, _) => { GetWindowThreadProcessId(h, out var p); if (p != Environment.ProcessId && IsWindowVisible(h) && !IsIconic(h) && Caption(h) is { Length: > 0 } name) list.Items.Add(new AppWindow(h, name)); return true; }, 0);
        var w = Child("Computer Use · Fenster auswählen", 650, 540);
        var panel = new DockPanel { Margin = new Thickness(16) };
        w.Content = panel;
        var note = new TextBlock { Text = "Das Modell erhält lokale Bilder dieses Fensters bei jeder Anfrage, bis du die Verbindung trennst oder den Chat wechselst. Keine sensiblen Inhalte öffnen. Klicks und Eingaben brauchen deine Freigabe.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 4, 4, 12) };
        DockPanel.SetDock(note, Dock.Top);
        panel.Children.Add(note);
        var ok = new Button { Content = "Fenster verbinden", Padding = new Thickness(10), Margin = new Thickness(3, 10, 3, 0) };
        ok.Click += (_, _) => { if (list.SelectedItem != null) w.DialogResult = true; };
        DockPanel.SetDock(ok, Dock.Bottom);
        panel.Children.Add(ok);
        var filter = Entry();
        filter.ToolTip = "Filter by window title";
        filter.Margin = new Thickness(3, 0, 3, 10);
        filter.TextChanged += (_, _) => list.Items.Filter = x => x is AppWindow item && item.Title.Contains(filter.Text, StringComparison.OrdinalIgnoreCase);
        DockPanel.SetDock(filter, Dock.Top);
        panel.Children.Add(filter);
        w.Loaded += (_, _) => filter.Focus();
        panel.Children.Add(list);
        if (w.ShowDialog() == true && list.SelectedItem is AppWindow app)
        {
            target = app.Handle;
            GetWindowThreadProcessId(target, out pid);
            desktop.Text = "Fenster trennen";
            targetInfo.Visibility = Visibility.Visible;
            targetInfo.Text = app.Title;
            targetInfo.ToolTip = app.Title;
        }
    }
    Box Validate()
    {
        GetWindowThreadProcessId(target, out var p);
        if (target == 0 || p != pid || !IsWindowVisible(target) || IsIconic(target) || !GetWindowRect(target, out var b) || b.W < 8 || b.H < 8 || b.W > 9000 || b.H > 9000)
            throw new IOException("Fenster nicht verfügbar. Bitte erneut verbinden.");
        return b;
    }
    static BitmapSource Grab(nint h, Box b)
    {
        nint screen = GetDC(0), dc = CreateCompatibleDC(screen), bmp = CreateCompatibleBitmap(screen, b.W, b.H), old = SelectObject(dc, bmp);
        try
        {
            if (bmp == 0 || dc == 0 || !PrintWindow(h, dc, 2))
                throw new IOException("Fensteraufnahme fehlgeschlagen.");
            var img = Imaging.CreateBitmapSourceFromHBitmap(bmp, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            double k = Math.Min(1, 1280d / Math.Max(b.W, b.H));
            BitmapSource result = new FormatConvertedBitmap(img, PixelFormats.Bgr24, null, 0);
            if (k < 1)
                result = new TransformedBitmap(result, new ScaleTransform(k, k));
            result.Freeze();
            return result;
        }
        finally { SelectObject(dc, old); DeleteObject(bmp); DeleteDC(dc); ReleaseDC(0, screen); }
    }
    int MaskTop => Pref("maskTop") switch { "48 px" => 48, "96 px" => 96, "144 px" => 144, _ => 0 };
    static BitmapSource HideHeader(BitmapSource pic, int rows)
    {
        if (rows <= 0)
            return pic;
        var copy = new WriteableBitmap(pic);
        var height = Math.Min(rows, copy.PixelHeight);
        var stride = (copy.PixelWidth * copy.Format.BitsPerPixel + 7) / 8;
        copy.WritePixels(new Int32Rect(0, 0, copy.PixelWidth, height), new byte[stride * height], stride, 0);
        copy.Freeze();
        return copy;
    }
    async Task<BitmapSource> Capture(CancellationToken ct)
    {
        var h = target;
        var b = Validate();
        var result = await Task.Run(() => Grab(h, b), ct).WaitAsync(TimeSpan.FromSeconds(6), ct);
        if (h != target || !Validate().Equals(b))
            throw new OperationCanceledException("Window changed during capture");
        frame = HideHeader(result, MaskTop);
        return frame;
    }
    static string Png(BitmapSource image)
    {
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(image));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return Convert.ToBase64String(ms.ToArray());
    }
    static InputEvent K(ushort v, bool up = false, bool unicode = false) => new() { type = 1, u = new() { k = new() { key = unicode ? (ushort)0 : v, scan = unicode ? v : (ushort)0, flags = (unicode ? 4u : 0) | (up ? 2u : 0) } } };
    static InputEvent M(uint flags, int data = 0) => new() { u = new() { m = new() { flags = flags, data = data } } };
    static InputEvent[] Keys(string str)
    {
        var key = str.ToLowerInvariant();
        ushort code = key switch
        {
            "enter" => 13,
            "tab" or "shift+tab" => 9,
            "space" => 32,
            "delete" => 46,
            "ctrl+z" => 90,
            "ctrl+y" => 89,
            "escape" => 27,
            "backspace" => 8,
            "left" => 37,
            "up" => 38,
            "right" => 39,
            "down" => 40,
            "pageup" => 33,
            "pagedown" => 34,
            "home" => 36,
            "end" => 35,
            "ctrl+a" => 65,
            "ctrl+s" => 83,
            "ctrl+f" => 70,
            _ => throw new IOException("Unsupported key")
        };
        if (key == "shift+tab")
            return [K(16), K(9), K(9, true), K(16, true)];
        return key.StartsWith("ctrl") ? [K(17), K(code), K(code, true), K(17, true)] : [K(code), K(code, true)];
    }
    async Task<string> WindowTask(string name, JsonObject a, CancellationToken ct, FieldTarget? guarded = null)
    {
        if (!Enabled("control", true))
            throw new IOException("Window control disabled.");
        if (name == "window_fill")
            return await FillField(a, ct);
        if (name == "window_controls" && Enabled("uia"))
        {
            var h = target;
            Validate();
            int hidden = MaskTop;
            var value = await Task.Run(() => AccessibleNames(h, hidden), ct).WaitAsync(TimeSpan.FromSeconds(5), ct);
            Validate();
            var available = await Fields(ct);
            value = FieldLabels(available) + "\n" + value;
            Review("Visible control names", "Send these control names to the local model?", Preview(value));
            knownFields = available;
            return value;
        }
        if (name == "window_view")
            return "Updated image follows.";
        var expected = target;
        var expectedPid = pid;
        var image = await Capture(ct);
        var b = Validate();
        var title = Caption(target);
        var reviewStart = Stopwatch.StartNew();
        var canvas = new Canvas { Width = image.PixelWidth, Height = image.PixelHeight, Background = new ImageBrush(image) };
        var display = new Viewbox { Child = canvas, Stretch = Stretch.Uniform };
        InputEvent[] events;
        XY pos = new();
        bool mouse = name is "window_click" or "window_scroll" or "window_double_click" or "window_right_click" or "window_hover";
        string action;
        if (mouse)
        {
            int x = int.Parse(a["x"]!.ToString()), y = int.Parse(a["y"]!.ToString());
            if (x < 0 || y < MaskTop || x >= image.PixelWidth || y >= image.PixelHeight)
                throw new IOException("Outside image");
            var dot = new Ellipse { Width = 34, Height = 34, Stroke = Brushes.Red, StrokeThickness = 4, Fill = ColorOf("#55FF3333") };
            Canvas.SetLeft(dot, x - 17);
            Canvas.SetTop(dot, y - 17);
            canvas.Children.Add(dot);
            pos = new()
            {
                x = b.x + (int)((x + .5) * b.W / image.PixelWidth),
                y = b.y + (int)((y + .5) * b.H / image.PixelHeight)
            };
            if (name == "window_click")
            {
                action = $"Klick auf Markierung ({x}, {y})";
                events = [M(2), M(4)];
            }
            else if (name == "window_double_click")
            {
                action = $"Doppelklick ({x}, {y})";
                events = [M(2), M(4), M(2), M(4)];
            }
            else if (name == "window_right_click")
            {
                action = $"Rechtsklick ({x}, {y})";
                events = [M(8), M(16)];
            }
            else if (name == "window_hover")
            {
                action = $"Maus bewegen ({x}, {y})";
                events = [];
            }
            else
            {
                var d = a["direction"]!.ToString();
                if (d is not ("up" or "down"))
                    throw new IOException("Expected up or down.");
                action = d == "up" ? "Nach oben scrollen" : "Nach unten scrollen";
                events = [M(0x800, d == "up" ? 360 : -360)];
            }
        }
        else if (name == "window_key")
        {
            string key = a["key"]!.ToString();
            action = "Taste  ·  " + key;
            events = Keys(key);
        }
        else if (name == "window_type")
        {
            string text = a["text"]!.ToString();
            if (text.Length is 0 or > 500 || text.Any(char.IsControl))
                throw new IOException("Single line up to 500 characters only");
            action = "Text eingeben";
            events = text.SelectMany(c => new[] { K(c, false, true), K(c, true, true) }).ToArray();
            var panel = new DockPanel();
            var box = Preview(text);
            box.Height = 96;
            DockPanel.SetDock(box, Dock.Bottom);
            panel.Children.Add(box);
            panel.Children.Add(display);
            Review(action, action + " in " + Shorten(title, 90), panel);
        }
        else
            throw new IOException("Unknown desktop tool");
        if (name != "window_type")
            Review("Computer Use", action + "\n" + Shorten(title, 90), display);
        ct.ThrowIfCancellationRequested();
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        ct.ThrowIfCancellationRequested();
        if (reviewStart.Elapsed > TimeSpan.FromSeconds(90) || target != expected || pid != expectedPid || !Enabled("control", true) || !Validate().Equals(b) || Caption(target) != title)
            throw new OperationCanceledException("Window changed before activation.");
        SetForegroundWindow(target);
        await Task.Delay(250, ct);
        if (!Validate().Equals(b) || Caption(target) != title)
            throw new OperationCanceledException("Window changed since approval.");
        if (GetForegroundWindow() != target)
            throw new OperationCanceledException("Window did not receive focus.");
        if (guarded != null)
            await CheckSelectedField(guarded, ct, !mouse);
        if (mouse && (!SetCursorPos(pos.x, pos.y) || !GetCursorPos(out var cur) || !cur.Equals(pos) || GetAncestor(WindowFromPoint(cur), 2) != target))
            throw new OperationCanceledException("Selected point is covered or unavailable.");
        if (new[] { 16, 17, 18, 91, 92, 27 }.Any(k => GetAsyncKeyState(k) < 0) || GetForegroundWindow() != target)
            throw new OperationCanceledException("Modifier held or window focus lost.");
        ct.ThrowIfCancellationRequested();
        if (events.Length > 0 && SendInput((uint)events.Length, events, Marshal.SizeOf<InputEvent>()) != events.Length)
            throw new IOException("Windows blocked input");
        await Task.Delay(500, ct);
        return action + " · Eingabe gesendet. Prüfe das Ergebnis im Bild.";
    }
}


