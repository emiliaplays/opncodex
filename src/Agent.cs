using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace OpnCodex;

public partial class Main
{
    readonly Queue<string> queue = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(15) };
    Window? pet;
    string? appshot;
    string? steering;
    readonly List<string> turnImages = [];
    bool ReadOnlyMode => Pref("access") == "Read only";
    void StartClock()
    {
        timer.Tick += (_, _) => CheckJobs();
        timer.Start();
        Activated += (_, _) => TaskbarItemInfo = null;
    }
    void CheckJobs()
    {
        if (computing || !Enabled("scheduled") || active != null || settings.IsVisible || !IsEnabled)
            return;
        var job = DueJob(vault, profile);
        if (job == null)
            return;
        var task = ClaimJob(vault, profile, job);
        if (task == null)
            return;
        history.Items.Insert(0, task);
        DotState();
        if (job.Auto ?? Enabled("runText"))
            RunSchedule(task, job.NotifyUser);
        else if (job.NotifyUser)
            Notify("Scheduled prompt ready · review before sending");
    }
    bool computing;
    async void RunSchedule(Session draft, bool notifyUser)
    {
        computing = true;
        var targetProfile = profile;
        try
        {
            var caps = await Probe(draft.Tag, default);
            if (!caps.Contains("completion"))
                return;
            var content = draft.Draft;
            var result = await Request("api/chat", new
            {
                model = draft.Tag,
                stream = false,
                messages = new[] { new { role = "user", content } },
                options = new
                {
                    num_predict = 1500
                }
            }, default);
            string text = result["message"]?["content"]?.ToString() ?? "";
            if (text == "" || !IsVisible || !Enabled("scheduled") || profile != targetProfile)
                return;
            var saved = vault.Get<Session>(Scope("chats"), draft.Id);
            if (saved?.Draft != content || saved.Lines.Count > 0 || s.Id == draft.Id)
                return;
            draft.Lines.Add(new("user", content, "Scheduled"));
            draft.Lines.Add(new("assistant", text, draft.Tag));
            draft.Draft = "";
            vault.Put(Scope("chats"), draft.Id, draft);
            UsageEvent(result, draft);
            if (notifyUser)
                Notify("Scheduled response ready");
            status.Text = "Scheduled response ready · " + draft.Name;
        }
        catch (Exception e) { if (IsVisible) status.Text = "Schedule paused · " + Shorten(e.Message, 130); }
        finally { computing = false; }
    }
    void Notify(string msg)
    {
        if (Enabled("sound"))
            System.Media.SystemSounds.Asterisk.Play();
        if (pet != null)
            pet.Title = "OpnCodex · " + msg;
        if (!IsActive && Enabled("notify", true))
        {
            TaskbarItemInfo = new()
            {
                ProgressState = System.Windows.Shell.TaskbarItemProgressState.Normal,
                ProgressValue = 1,
                Description = msg
            };
        }
    }
    void Temporary()
    {
        NewChat(null, null);
        s.Temp = true;
        ShowSession();
    }
    void Standalone()
    {
        NewChat(null, null);
        s.Root = "";
        UpdateHeader();
    }
    void Rename()
    {
        if (Ask("Rename chat", s.Title) is { Length: > 0 } name)
        {
            s.Name = name;
            Save();
        }
    }
    void QueuePrompt()
    {
        if (input.Text.Trim() == "" || active == null)
            return;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            steering = input.Text;
            status.Text = "Will steer at the next step";
        }
        else
        {
            queue.Enqueue(input.Text);
            status.Text = $"{queue.Count} queued";
        }
        input.Clear();
    }
    void ContinueQueue()
    {
        if (steering != null)
        {
            queue.Enqueue(steering);
            steering = null;
        }
        if (queue.Count < 1 || !IsVisible)
            return;
        var id = s.Id;
        var next = queue.Dequeue();
        Dispatcher.BeginInvoke(() => { if (active == null && s.Id == id && !settings.IsVisible) { var draft = input.Text; input.Text = next; Send(this, new()); input.Text = draft; } });
    }
    void FileHover(object o, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
        }
    }
    void FileDrop(object o, DragEventArgs e)
    {
        if (active != null)
            return;
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            foreach (var path in files.Where(File.Exists))
                if (!pending.Contains(path))
                    pending.Add(path);
            RefreshLists();
            e.Handled = true;
        }
    }
    static bool Picture(string file) => new[] { ".png", ".jpg", ".jpeg", ".bmp", ".webp" }.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase);
    void PrepareImages()
    {
        turnImages.Clear();
        if (appshot != null)
            turnImages.Add(appshot);
        foreach (var path in pending.Where(Picture))
        {
            if (new FileInfo(path).Length > 12_000_000 || turnImages.Count >= 4)
                throw new IOException("Maximum 4 images, 12 MB each.");
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.DecodePixelWidth = 1280;
            bi.UriSource = new Uri(path);
            bi.EndInit();
            turnImages.Add(Png(bi));
        }
    }
    async void Appshot()
    {
        if (!Enabled("capture", true))
        {
            Alert("Enable Appshots in Settings.");
            return;
        }
        bool once = target == 0;
        if (once)
            SelectWindow(captureToken, new());
        if (target == 0)
            return;
        try
        {
            var id = s.Id;
            var image = await Capture(default);
            if (id != s.Id)
                return;
            Review("Appshot", "Attach this image to the next message?", new Image { Source = image, Stretch = Stretch.Uniform });
            if (Enabled("captureSound"))
                System.Media.SystemSounds.Beep.Play();
            appshot = Png(image);
            RefreshLists();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Alert(ex.Message); }
        finally { if (once) Disconnect(); }
    }
    void TogglePet()
    {
        if (pet != null)
        {
            pet.Close();
            return;
        }
        var w = Child("Mini", 172, 154);
        pet = w;
        w.Topmost = true;
        w.ResizeMode = ResizeMode.NoResize;
        var button = Btn("", () => { WindowState = WindowState.Maximized; Activate(); if (active == null) input.Focus(); });
        var t = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, FontSize = 18 };
        var panel = new StackPanel();
        var face = new TextBlock { TextAlignment = TextAlignment.Center, FontWeight = FontWeights.SemiBold, FontSize = 21 };
        var shape = new Border { Child = face, Width = 102, Height = 54, CornerRadius = new CornerRadius(19), Padding = new Thickness(0, 11, 0, 0), Margin = new Thickness(3, 8, 3, 7) };
        var transform = new TranslateTransform();
        shape.RenderTransform = transform;
        panel.Children.Add(shape);
        panel.Children.Add(t);
        button.Content = panel;
        t.FontSize = 13;
        if (!Enabled("reduceMotion"))
            transform.BeginAnimation(TranslateTransform.YProperty, new System.Windows.Media.Animation.DoubleAnimation(-3, 3, TimeSpan.FromSeconds(.85)) { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever });
        int frame = 0;
        void AnimatePet()
        {
            face.Text = frame++ % 7 == 6 && !Enabled("reduceMotion") ? "– ᴗ –" : Pref("companion", "◕‿◕");
            face.Foreground = Brushes.White;
            shape.Background = new SolidColorBrush(active == null ? Color.FromRgb(63, 103, 179) : Color.FromRgb(129, 84, 171));
            t.Text = active == null ? "Ready" : "Working…";
        }
        AnimatePet();
        w.Content = button;
        var tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        tick.Tick += (_, _) => AnimatePet();
        tick.Start();
        w.Closed += (_, _) => { tick.Stop(); pet = null; };
        w.Show();
    }
    void Mini()
    {
        var w = Child("Quick prompt", 510, 235);
        w.Topmost = true;
        var t = Entry("", true);
        var p = new StackPanel { Margin = new Thickness(10) };
        p.Children.Add(t);
        p.Children.Add(Btn("Insert into chat", () => { input.Text = t.Text; w.Close(); Activate(); input.Focus(); }, true));
        w.Content = p;
        w.ShowDialog();
    }
    void PickSkill()
    {
        var skills = vault.All<string>(Scope("skills"));
        if (skills.Count == 0)
        {
            Page("Plugins");
            return;
        }
        MenuStart(plus, "Insert instructions", true);
        foreach (var skill in skills)
            Option(Shorten(skill.Split('\n')[0], 28), () => input.Text = skill + "\n" + input.Text);
    }
    async Task<string> Adviser(string prompt, CancellationToken ct)
    {
        var roles = Enabled("parallel") ? new[] { "Correctness and regressions", "Test coverage and edge cases" } : new[] { "Correctness, regressions and missing tests" };
        var results = await Task.WhenAll(roles.Select(role => ReviewAgent(role, prompt, ct)));
        return string.Join("\n\n", results);
    }
    void SchedulePage()
    {
        Switch("scheduled", "Run schedule", "Process due tasks while the chat screen is open. Missed intervals are combined.", false, DotState);
        Switch("runText", "Generate text automatically", "Only sends the scheduled prompt to the chosen local model. No attachments, project files or tools. ");
        Switch("worker", "Continue Dots after exit", "Optional local background process until the app reopens or schedules finish. No login startup. Drafts and text only. Turn off to stop after reopening.");
        if (vault.Get<string>(Scope("worker"), "status") is string report)
            Setting("Last worker error", report);
        Setting("New reminder", "Uses the current project and model.", Btn("Add", () =>
        {
            string? task = Ask("Scheduled prompt", "", true);
            if (string.IsNullOrEmpty(task))
                return;
            if (!DateTime.TryParse(Ask("Local date and time", DateTime.Now.AddMinutes(30).ToString("g")), out var date))
                return;
            if (!int.TryParse(Ask("Repeat every N minutes · 0 for once", "0"), out int minutes) || minutes < 0)
                return;
            if (minutes > 525600)
                throw new IOException("Maximum one year.");
            var zone = TimeZoneInfo.Local;
            if (zone.IsInvalidTime(date) || zone.IsAmbiguousTime(date))
                throw new IOException("Choose a local time outside the daylight-saving transition.");
            var job = new Job(Guid.NewGuid().ToString("N"), task, date.ToUniversalTime(), Tag, s.Root, minutes, false, Enabled("runText"), zone.Id);
            if (!Confirm("Create Dot?\n" + SummaryFor(job) + "\n" + task))
                return;
            vault.Put(Scope("jobs"), job.Id, job);
            Page(current);
        }, true));
        DotState();
        foreach (var j in vault.All<Job>(Scope("jobs")).OrderBy(j => j.Due))
        {
            void Update(Job job)
            {
                vault.Put(Scope("jobs"), j.Id, job);
                Page(current);
            }
            Setting(Shorten(j.Task, 65), SummaryFor(j), Bar(
                Btn(j.Paused ? "Resume" : "Pause", () => Update(j with { Paused = !j.Paused })),
                Btn("Run now", () => { if (!Enabled("scheduled")) { Alert("Enable Run schedule first."); return; } if (Confirm("Run once now? The schedule will stay unchanged.\n" + SummaryFor(j) + "\n" + j.Task)) { var once = j with { Id = Guid.NewGuid().ToString("N"), Paused = false, Due = DateTime.UtcNow, Interval = 0 }; vault.Put(Scope("jobs"), once.Id, once); Back(); CheckJobs(); } }),
                Btn("More", () => { var changed = Ask("Edit task", j.Task, true); if (!string.IsNullOrWhiteSpace(changed)) Update(j with { Task = changed }); }),
                Btn(j.NotifyUser ? "Mute" : "Notify", () => Update(j with { NotifyUser = !j.NotifyUser })),
                Btn("Remove", () => { if (Confirm("Remove this schedule?")) { vault.Remove(Scope("jobs"), j.Id); Page(current); } })));
        }
        Section("Recent results");
        foreach (var chat in history.Items.OfType<Session>().Where(x => x.Name.StartsWith("Scheduled · ")).Take(10))
            Setting(chat.Name, chat.Lines.Count == 0 ? "Draft" : "Completed", Btn("Open", () => { Back(); history.SelectedItem = chat; }));
    }
    void OpenDots(object sender, RoutedEventArgs e) => Page("Automations");
    void DotState()
    {
        var n = vault.All<Job>(Scope("jobs")).Count(x => !x.Paused);
        dotCount.Text = Enabled("scheduled") && n > 0 ? "\uE768" : "\uE769";
        dotCount.ToolTip = n + " active schedules";
    }
    string SummaryFor(Job j) => j.Due.ToLocalTime().ToString("g") + " · " + (j.Zone == "" ? TimeZoneInfo.Local.Id : j.Zone) + " · " + (j.Interval == 0 ? "once" : "every " + j.Interval + " min") + "\n" + j.Model + " · " + ((j.Auto ?? Enabled("runText")) ? "auto text" : "draft") + " · no tools · results in Recents\n" + j.Root;
    static DateTime NextDue(Job job)
    {
        var delta = TimeSpan.FromMinutes(Math.Clamp(job.Interval, 1, 525600)).Ticks;
        var now = job.Due.Kind == DateTimeKind.Utc ? DateTime.UtcNow : DateTime.Now;
        return job.Due.AddTicks((Math.Max(0, now.Ticks - job.Due.Ticks) / delta + 1) * delta);
    }
}
