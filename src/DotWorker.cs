namespace OpnCodex;

public partial class Main
{
    static Job? DueJob(Vault v, string owner) => v.All<Job>(owner + "/jobs").Where(x => !x.Paused && x.Due <= (x.Due.Kind == DateTimeKind.Utc ? DateTime.UtcNow : DateTime.Now)).MinBy(x => x.Due.ToUniversalTime());
    static Session? ClaimJob(Vault v, string owner, Job job)
    {
        string jobs = owner + "/jobs";
        v.Exec("BEGIN IMMEDIATE");
        try
        {
            if (v.Get<Job>(jobs, job.Id) != job || job.Paused)
            {
                v.Exec("ROLLBACK");
                return null;
            }
            if (job.Interval > 0)
                v.Put(jobs, job.Id, job with
                {
                    Due = NextDue(job)
                });
            else
                v.Remove(jobs, job.Id);
            var chat = new Session { Name = "Scheduled · " + Shorten(job.Task, 40), Tag = job.Model, Root = job.Root, Draft = job.Task, NoTools = true };
            v.Put(owner + "/chats", chat.Id, chat);
            v.Exec("COMMIT");
            return chat;
        }
        catch { v.Exec("ROLLBACK"); throw; }
    }
    static bool DotAllowed(Vault v, string owner)
    {
        var prefs = v.Get<Dictionary<string, string>>("settings", owner);
        return prefs?.GetValueOrDefault("worker") == "1" && prefs.GetValueOrDefault("scheduled") == "1" && (v.Get<string>("app", "profile") ?? "primary") == owner;
    }
    static async Task<bool> BackgroundDot(Vault v, string owner, CancellationToken token)
    {
        if (!DotAllowed(v, owner))
            return false;
        var job = DueJob(v, owner);
        if (job == null)
            return false;
        var chat = ClaimJob(v, owner, job);
        if (chat == null)
            return false;
        var prefs = v.Get<Dictionary<string, string>>("settings", owner)!;
        if (!(job.Auto ?? (prefs.GetValueOrDefault("runText") == "1")))
            return true;
        if (!ValidId(job.Model))
            return true;
        var info = await Request("api/show", new
        {
            model = job.Model
        }, token);
        if (info["remote_host"] != null || info["remote_model"] != null || info["capabilities"]?.AsArray().Any(t => t?.ToString() == "completion") != true)
            return true;
        if (!DotAllowed(v, owner))
            return true;
        var result = await Request("api/chat", new
        {
            model = job.Model,
            stream = false,
            messages = new[] { new { role = "user", content = job.Task } },
            options = new
            {
                num_predict = 1500
            }
        }, token);
        var answer = result["message"]?["content"]?.ToString();
        if (string.IsNullOrWhiteSpace(answer))
            return true;
        v.Exec("BEGIN IMMEDIATE");
        try
        {
            var saved = v.Get<Session>(owner + "/chats", chat.Id);
            if (saved?.Draft == chat.Draft && saved.Lines.Count == 0 && DotAllowed(v, owner))
            {
                saved.Lines = [new("user", job.Task, "Scheduled"), new("assistant", answer, job.Model)];
                saved.Draft = "";
                v.Put(owner + "/chats", chat.Id, saved);
                var usage = new Usage(Guid.NewGuid().ToString("N"), DateTime.Now, job.Model, result["prompt_eval_count"]?.GetValue<long>() ?? 0, result["eval_count"]?.GetValue<long>() ?? 0, (result["total_duration"]?.GetValue<long>() ?? 0) / 1e9, "", chat.Id);
                v.Put(owner + "/usage", usage.Id, usage);
            }
            v.Exec("COMMIT");
        }
        catch { v.Exec("ROLLBACK"); throw; }
        return true;
    }
    static bool DesktopOpen()
    {
        if (!Mutex.TryOpenExisting(@"Local\OpnCodex-Session", out var mutex))
            return false;
        mutex.Dispose();
        return true;
    }
    internal static async Task DotLoop(string owner)
    {
        if (owner != "primary" && !Guid.TryParseExact(owner, "N", out _))
            return;
        using var single = new Mutex(false, @"Local\OpnCodex-Dots-" + owner, out bool first);
        if (!first)
            return;
        await Task.Delay(2500);
        using var v = new Vault(home);
        while (!DesktopOpen() && DotAllowed(v, owner) && v.All<Job>(owner + "/jobs").Any(x => !x.Paused))
        {
            try
            {
                using var expiry = new CancellationTokenSource(TimeSpan.FromMinutes(8));
                var work = BackgroundDot(v, owner, expiry.Token);
                while (!work.IsCompleted)
                {
                    await Task.WhenAny(work, Task.Delay(1000));
                    if (DesktopOpen() || !DotAllowed(v, owner))
                        expiry.Cancel();
                }
                await work;
            }
            catch (Exception ex) { v.Put(owner + "/worker", "status", DateTime.Now + " · " + ex.GetType().Name + " · check scheduled drafts"); }
            for (int i = 0; i < 10 && !DesktopOpen(); i++)
                await Task.Delay(1000);
        }
    }
    void StartDotsIfEnabled()
    {
#if !SMOKE
        if (!DotAllowed(vault, profile) || !vault.All<Job>(Scope("jobs")).Any(j => !j.Paused))
            return;
        try
        {
            Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true, ArgumentList = { "--dots", profile } });
        }
        catch (Exception e) { Alert("Could not start scheduled worker. " + e.Message); }
#endif
    }
}
