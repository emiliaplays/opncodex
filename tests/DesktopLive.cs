using System.Windows.Automation;
using System.Windows.Threading;
using System.Windows.Input;
namespace OpnCodex;

public partial class Main
{
    internal static void TestDesktop(string token)
    {
        var app = new Application();
        var window = new Window { Title = "OpnCodex · Input QA " + token, Width = 740, Height = 520, WindowStartupLocation = WindowStartupLocation.CenterScreen, Background = ColorOf("#181818"), Foreground = Brushes.White, ResizeMode = ResizeMode.NoResize };
        var p = new StackPanel { Margin = new Thickness(44, 34, 44, 0) };
        window.Content = p;
        p.Children.Add(Txt("Computer Use   /   Live test", 25, "#FFFFFF", true));
        p.Children.Add(Txt("Isolated test window   ·   Local Windows input", 14, "#BBBBBB"));
        var edit = Entry("Ready");
        edit.FontSize = 19;
        edit.Margin = new Thickness(0, 30, 0, 20);
        edit.MaxHeight = 60;
        AutomationProperties.SetAutomationId(edit, "input");
        AutomationProperties.SetName(edit, "Test input");
        p.Children.Add(edit);
        var output = Txt("Waiting for input", 18, "#78DDA2");
        var btn = Btn("Verify", () => output.Text = "Verified   ·   " + edit.Text, true);
        btn.Height = 58;
        btn.FontSize = 18;
        AutomationProperties.SetAutomationId(btn, "verify");
        AutomationProperties.SetAutomationId(output, "result");
        p.Children.Add(btn);
        var stats = Txt("", 15, "#CCCCCC");
        AutomationProperties.SetAutomationId(stats, "events");
        int clicks = 0, keys = 0, wheel = 0, right = 0, doubles = 0;
        void Show()
        {
            stats.Text = $"Clicks {clicks}    Keys {keys}    Wheel {wheel}    Right {right}    Double {doubles}";
        }
        window.PreviewMouseDown += (_, e) => { if (e.ChangedButton == MouseButton.Left) clicks++; else if (e.ChangedButton == MouseButton.Right) right++; if (e.ClickCount == 2) doubles++; Show(); };
        window.PreviewKeyDown += (_, _) => { keys++; Show(); };
        window.PreviewMouseWheel += (_, e) => { wheel += e.Delta; Show(); };
        Show();
        output.Margin = new Thickness(0, 25, 0, 20);
        p.Children.Add(output);
        p.Children.Add(stats);
        var timeout = new DispatcherTimer { Interval = TimeSpan.FromMinutes(4) };
        timeout.Tick += (_, _) => window.Close();
        timeout.Start();
        app.Run(window);
    }
    async Task DesktopLive()
    {
        base.Title = "OpnCodex Input Test Runner";
        var mainId = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        for (int tries = 0; tries < 900 && GetForegroundWindow() != mainId; tries++)
            await Task.Delay(100);
        if (GetForegroundWindow() != mainId)
            throw new IOException("Activate test runner before testing.");
        await Task.Delay(750);
        var nonce = Guid.NewGuid().ToString("N");
        var title = "OpnCodex · Input QA " + nonce;
        GetCursorPos(out var orig);
        using var fixture = Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, ArgumentList = { "--desktop-fixture", nonce } })!;
        try
        {
            for (int i = 0; i < 80; i++)
            {
                fixture.Refresh();
                if (fixture.MainWindowHandle != 0 && fixture.MainWindowTitle == title)
                    break;
                await Task.Delay(100);
            }
            target = fixture.MainWindowHandle;
            GetWindowThreadProcessId(target, out pid);
            bool Ours() => target != 0 && !fixture.HasExited && pid == fixture.Id && Caption(target) == title && fixture.MainWindowHandle == target;
            Check(Ours(), "live separate Windows test process");
            await Task.Delay(420);
            var hwnd = target;
            AutomationElement Find(string id) => AutomationElement.FromHandle(hwnd).FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, id)) ?? throw new IOException("Missing QA control " + id);
            async Task<string> Status(string id) => await Task.Run(() => Find(id).Current.Name);
            async Task<string> Value() => await Task.Run(() => ((ValuePattern)Find("input").GetCurrentPattern(ValuePattern.Pattern)).Current.Value);
            async Task<JsonObject> PointFor(string id)
            {
                var image = await Capture(default);
                var b = Validate();
                var r = await Task.Run(() => Find(id).Current.BoundingRectangle);
                if (!Ours() || r.IsEmpty)
                    throw new IOException("Test window changed");
                return new JsonObject { ["x"] = (int)((r.X + r.Width / 2 - b.x) * image.PixelWidth / b.W), ["y"] = (int)((r.Y + r.Height / 2 - b.y) * image.PixelHeight / b.H) };
            }
            async Task<string> Act(string name, JsonObject args, bool accept = true, Action? onApprove = null)
            {
                if (!Ours())
                    throw new IOException("Lost QA window");
                var tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
                tick.Tick += (_, _) =>
                {
                    var modal = OwnedWindows.Cast<Window>().FirstOrDefault(w => w.IsVisible && w.Title is "Computer Use" or "Text eingeben" or "Visible control names");
                    if (modal?.Content is not DockPanel box)
                        return;
                    var detail = box.Children.OfType<TextBlock>().First().Text;
                    var approved = accept && Ours() && (detail.Contains(nonce) || name == "window_controls");
                    var button = box.Children.OfType<StackPanel>().Single().Children.OfType<Button>().Single(b => b.Content.ToString() == (approved ? "Einmal erlauben" : "Abbrechen"));
                    Log("Approval " + name + " foreground=" + GetForegroundWindow() + " dlg=" + new System.Windows.Interop.WindowInteropHelper(modal).Handle + " expected=" + target);
                    tick.Stop();
                    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if (approved)
                        onApprove?.Invoke();
                };
                tick.Start();
                try
                {
                    return await Execute(name, args, default);
                }
                finally { tick.Stop(); Log("After approval foreground=" + GetForegroundWindow()); }
            }
            var inputPoint = await PointFor("input");
            var verify = await PointFor("verify");
            Set("uia", "1");
            var controls = await Act("window_controls", new());
            Check(controls.Contains("Verify") && controls.Contains("center ("), "live Windows accessibility names");
            try
            {
                await Act("window_click", verify, false);
                throw new IOException("Unexpected input");
            }
            catch (OperationCanceledException) { Check((await Status("events")).Contains("Clicks 0"), "declined click reaches no target"); }
            await Act("window_click", inputPoint);
            Check((await Status("events")).Contains("Clicks 1"), "live Windows mouse left click");
            await Act("window_key", new()
            {
                ["key"] = "Ctrl+A"
            });
            await Act("window_type", new()
            {
                ["text"] = "Grüße 742!"
            });
            Check(await Value() == "Grüße 742!", "live Unicode typing and Ctrl+A");
            await Act("window_key", new()
            {
                ["key"] = "Backspace"
            });
            Check(await Value() == "Grüße 742", "live Windows key event Backspace");
            await Act("window_click", verify);
            Check((await Status("result")).Contains("Verified   ·   Grüße 742"), "live mouse submits typed value");
            var scroll = verify.DeepClone().AsObject();
            scroll["direction"] = "down";
            await Act("window_scroll", scroll);
            Check((await Status("events")).Contains("Wheel -360"), "live wheel events");
            await Act("window_right_click", verify);
            Check((await Status("events")).Contains("Right 1"), "live Windows right click");
            await Act("window_double_click", verify);
            Check((await Status("events")).Contains("Double 1"), "live Windows double click");
            await Act("window_hover", inputPoint);
            GetCursorPos(out var cursor);
            Check(GetAncestor(WindowFromPoint(cursor), 2) == target, "live hover within target");
            File.WriteAllBytes(Path.Combine(outdir, "opn-Live.png"), Convert.FromBase64String(Png(await Capture(default))));
            if (Environment.GetEnvironmentVariable("OPN_VISION") == "1")
            {
                var vision = await Capture(default);
                var info = await Act("window_controls", new());
                var caps = await Probe(ids[0], default);
                Check(caps.Contains("vision") && caps.Contains("tools"), "Sol supports vision and tools");
                var available = Tools().Where(t => JsonSerializer.SerializeToNode(t)!["function"]!["name"]!.ToString() == "window_click").ToArray();
                var result = await Request("api/chat", new
                {
                    model = ids[0],
                    stream = false,
                    think = false,
                    tools = available,
                    messages = new[] { new { role = "user", content = "This is an isolated QA form. Call window_click once to press the blue Verify button. Use its exact center from the accessible control list. Image is " + vision.PixelWidth + "x" + vision.PixelHeight + ".\n" + info, images = new[] { Png(vision) } } },
                    options = new
                    {
                        temperature = 0,
                        num_ctx = 65536,
                        num_predict = 250
                    }
                }, default);
                var fn = result["message"]?["tool_calls"]?[0]?["function"] ?? throw new IOException("Missing model call: " + result["message"]?["content"]);
                var point = fn["arguments"]!.AsObject();
                Check(fn["name"]!.ToString() == "window_click" && Math.Abs(int.Parse(point["x"]!.ToString()) - verify["x"]!.GetValue<int>()) < 30 && Math.Abs(int.Parse(point["y"]!.ToString()) - verify["y"]!.GetValue<int>()) < 16, "live Sol image and accessibility target selection");
                await Act("window_click", point);
                Check((await Status("events")).Contains("Clicks 5"), "live Sol requested click received");
                File.WriteAllBytes(Path.Combine(outdir, "opn-Live.png"), Convert.FromBase64String(Png(await Capture(default))));
            }
            var previous = await Status("events");
            try
            {
                await Act("window_click", verify, true, Disconnect);
                throw new Exception("Disconnected target accepted");
            }
            catch (OperationCanceledException) { Check(await Status("events") == previous, "disconnect after approval blocks injection"); }
            Set("uia", "0");
        }
        finally { Disconnect(); if (!fixture.HasExited) fixture.CloseMainWindow(); SetCursorPos(orig.x, orig.y); Activate(); }
    }
}
