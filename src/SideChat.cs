namespace OpnCodex;

public partial class Main
{
    Window? side;
    void SideChat(object sender, RoutedEventArgs e)
    {
        if (side != null)
        {
            side.Activate();
            return;
        }
        if (settings.IsVisible)
            return;
        var w = Child("Side chat", 550, 640);
        side = w;
        var session = new Session { Tag = Tag, NoTools = true, Name = "Side chat", Temp = s.Temp };
        var layout = new DockPanel { Margin = new Thickness(18) };
        w.Content = layout;
        var info = Txt(Display(session.Tag) + " · separate context · text only" + (session.Temp ? " · temporary" : ""), 13, "#AAAAAA");
        DockPanel.SetDock(info, Dock.Top);
        layout.Children.Add(info);
        var transcript = Preview("");
        var prompt = Entry("", true);
        CancellationTokenSource? op = null;
        var state = Txt("Ctrl+Enter to send", 13, "#999999");
        var run = AsyncBtn("Send", async () =>
        {
            string q = prompt.Text.Trim();
            if (op != null || q.Length == 0)
                return;
            if (q.Length > 8000)
                throw new IOException("Please shorten your message.");
            op = new();
            var ct = op.Token;
            state.Text = "Waiting for Ollama…";
            prompt.IsReadOnly = true;
            try
            {
                if (!(await Probe(session.Tag, ct)).Contains("completion"))
                    throw new IOException("Select a chat model.");
                var messages = session.Lines.TakeLast(12).Append(new("user", q, "You")).Select(x => new { role = x.Role, content = x.Text }).ToArray();
                var result = await Request("api/chat", new
                {
                    model = session.Tag,
                    messages,
                    stream = false,
                    options = new
                    {
                        num_predict = 1800,
                        num_ctx = int.Parse(Pref("context", "65536"))
                    }
                }, ct);
                ct.ThrowIfCancellationRequested();
                var answer = result["message"]?["content"]?.ToString();
                if (string.IsNullOrWhiteSpace(answer))
                    throw new IOException("No response.");
                session.Lines.Add(new("user", q, "You"));
                session.Lines.Add(new("assistant", answer, Display(session.Tag)));
                if (session.Lines.Count == 2)
                    session.Name = "Side · " + Shorten(q.Split('\n')[0], 45);
                UsageEvent(result, session);
                transcript.AppendText("You\n" + q + "\n\n" + Display(session.Tag) + "\n" + answer + "\n\n");
                transcript.ScrollToEnd();
                prompt.Clear();
                state.Text = session.Temp ? "Temporary" : "Saved · appears in Recents on close";
                if (!session.Temp)
                    vault.Put(Scope("chats"), session.Id, session);
            }
            catch (OperationCanceledException) { state.Text = "Stopped"; }
            catch (Exception ex) { state.Text = Shorten(ex.Message, 150); }
            finally { op.Dispose(); op = null; prompt.IsReadOnly = false; }
        }, true);
        var bar = Bar(run, Btn("Stop", () => op?.Cancel()), state);
        DockPanel.SetDock(bar, Dock.Bottom);
        layout.Children.Add(bar);
        DockPanel.SetDock(prompt, Dock.Bottom);
        layout.Children.Add(prompt);
        layout.Children.Add(transcript);
        prompt.PreviewKeyDown += (_, key) => { if (key.Key == System.Windows.Input.Key.Enter && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control) { key.Handled = true; if (run.IsEnabled) run.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); } };
        w.Closed += (_, _) =>
        {
            op?.Cancel();
            side = null;
            if (IsVisible && !session.Temp && (prompt.Text != "" || session.Lines.Count > 0))
            {
                session.Draft = prompt.Text;
                vault.Put(Scope("chats"), session.Id, session);
                history.Items.Insert(0, session);
                RefreshLists();
            }
        };
        w.Show();
        prompt.Focus();
    }
}
