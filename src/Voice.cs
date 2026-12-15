using System.Speech.Recognition;
using System.Speech.Synthesis;
namespace OpnCodex;

public partial class Main
{
    static List<string> Voices()
    {
        try
        {
            using var t = new SpeechSynthesizer();
            return t.GetInstalledVoices().Where(x => x.Enabled).Select(x => x.VoiceInfo.Name).ToList();
        }
        catch { return []; }
    }
    static List<RecognizerInfo> Languages()
    {
        try
        {
            return SpeechRecognitionEngine.InstalledRecognizers().ToList();
        }
        catch { return []; }
    }
    SpeechSynthesizer NewSpeaker()
    {
        var t = new SpeechSynthesizer();
        if (Voices().Contains(Pref("voice")))
            t.SelectVoice(Pref("voice"));
        return t;
    }
    void VoiceChat()
    {
        if (active != null || computing)
            return;
        var lang = Languages().OrderByDescending(l => l.Culture.Name == Pref("recognizer")).FirstOrDefault();
        var w = Child("Voice chat · " + Display(Tag), 650, 540);
        using var cancel = new CancellationTokenSource();
        using var speaker = NewSpeaker();
        using var mic = lang == null ? null : new SpeechRecognitionEngine(lang);
        var panel = new DockPanel { Margin = new Thickness(22) };
        w.Content = panel;
        var note = Txt(lang == null ? "No offline recognition pack. Type a message below." : "Press Listen to capture one message. Review before sending. " + lang.Culture.Name, 13, "#AAAAAA");
        DockPanel.SetDock(note, Dock.Top);
        panel.Children.Add(note);
        var text = Entry("", true);
        var transcript = Preview("");
        var chat = new JsonArray();
        bool busy = false, listening = false;
        var listen = Btn("Listen", () =>
        {
            if (mic == null || busy || listening)
                return;
            speaker.SpeakAsyncCancelAll();
            mic.SetInputToDefaultAudioDevice();
            mic.RecognizeAsync(RecognizeMode.Single);
            listening = true;
            note.Text = "Listening…";
        });
        listen.IsEnabled = mic != null;
        if (mic != null)
        {
            mic.LoadGrammar(new DictationGrammar());
            mic.RecognizeCompleted += (_, args) => Dispatcher.BeginInvoke(() =>
            {
                if (!w.IsVisible)
                    return;
                listening = false;
                mic.SetInputToNull();
                if (args.Error != null)
                {
                    note.Text = args.Error.Message;
                    return;
                }
                if (!args.Cancelled && args.Result != null)
                    text.Text = args.Result.Text;
                note.Text = "Review and send, or listen again.";
            });
        }
        var sendVoice = AsyncBtn("Send", async () =>
        {
            if (busy || listening || string.IsNullOrWhiteSpace(text.Text))
                return;
            if (text.Text.Length > 4000)
                throw new IOException("Maximum 4,000 characters.");
            busy = true;
            speaker.SpeakAsyncCancelAll();
            note.Text = "Thinking…";
            try
            {
                var ct = cancel.Token;
                if (!(await Probe(Tag, ct)).Contains("completion"))
                    throw new IOException("Select a chat model.");
                var next = chat.DeepClone().AsArray();
                next.Add(new JsonObject { ["role"] = "user", ["content"] = text.Text });
                var result = await Request("api/chat", new
                {
                    model = Tag,
                    stream = false,
                    messages = next,
                    options = new
                    {
                        num_predict = 1000,
                        num_ctx = int.Parse(Pref("context", "65536"))
                    }
                }, ct);
                ct.ThrowIfCancellationRequested();
                var answer = result["message"]?["content"]?.ToString();
                if (string.IsNullOrEmpty(answer))
                    throw new IOException("No spoken response.");
                next.Add(new JsonObject { ["role"] = "assistant", ["content"] = answer });
                chat = next;
                while (chat.Count > 10)
                {
                    chat.RemoveAt(0);
                    chat.RemoveAt(0);
                }
                transcript.AppendText("You\n" + text.Text + "\n\n" + Display(Tag) + "\n" + answer + "\n\n");
                transcript.ScrollToEnd();
                text.Clear();
                speaker.SpeakAsync(Shorten(answer, 4000));
            }
            finally { busy = false; note.Text = "Temporary · no project access or tools"; }
        }, true);
        var row = Bar(listen, sendVoice, Btn("Stop audio", () => { speaker.SpeakAsyncCancelAll(); if (listening) mic?.RecognizeAsyncCancel(); }), Btn("End chat", w.Close));
        DockPanel.SetDock(row, Dock.Bottom);
        panel.Children.Add(row);
        DockPanel.SetDock(text, Dock.Bottom);
        panel.Children.Add(text);
        panel.Children.Add(transcript);
        w.Deactivated += (_, _) => { if (listening) mic?.RecognizeAsyncCancel(); };
        w.Closed += (_, _) => { cancel.Cancel(); if (listening) mic?.RecognizeAsyncCancel(); speaker.SpeakAsyncCancelAll(); };
        w.ShowDialog();
    }
}
