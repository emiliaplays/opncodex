using System.IO.Compression;
namespace OpnCodex;

public partial class Main
{
    bool exitRequested;
    static async Task<List<Line>> ContextLines(Session chat, int budget, bool compact, Func<string, Task<string>> summarize, CancellationToken ct)
    {
        var all = chat.Lines.Where(l => l.Role != "tool").ToList();
        if (all.Count == 0 || all[^1].Text.Length + 100 > budget)
            throw new IOException("Prompt too long for current context. Increase context or shorten the message.");
        int start = all.Count - 1, chars = all[start].Text.Length + 24;
        while (start > 0 && all.Count - start < 32 && chars + all[start - 1].Text.Length + 24 <= budget - 2300)
            chars += all[--start].Text.Length + 24;
        while (start < all.Count - 1 && all[start].Role != "user")
            start++;
        if (compact && chat.Covered <= start)
        {
            var notes = chat.Summary;
            int pos = chat.Covered;
            while (pos < start)
            {
                ct.ThrowIfCancellationRequested();
                var chunk = new StringBuilder("Previous notes:\n" + notes + "\nTranscript:\n");
                while (pos < start)
                {
                    var line = all[pos];
                    int max = Math.Min(24000, budget);
                    if (chunk.Length + line.Text.Length + 24 > max && chunk.Length > notes.Length + 100)
                        break;
                    var part = line.Text;
                    int limit = Math.Max(128, max - chunk.Length - 32);
                    if (part.Length > limit)
                        part = part[..(limit / 2)] + " […] " + part[^(limit / 2)..];
                    chunk.AppendLine(line.Role + ": " + part);
                    pos++;
                }
                var next = (await summarize(chunk.ToString())).Trim();
                if (next.Length == 0)
                    throw new IOException("No context summary returned. Retry or disable summarization in Configuration.");
                notes = Shorten(next, 2000);
            }
            chat.Summary = notes;
            chat.Covered = start;
        }
        else if (compact && chat.Covered > start)
        {
            chat.Summary = "";
            chat.Covered = 0;
            return await ContextLines(chat, budget, true, summarize, ct);
        }
        return all.GetRange(start, all.Count - start);
    }
    int MarkInterrupted()
    {
        int count = 0;
        foreach (var item in history.Items.OfType<Session>())
        {
            if (vault.Get<string>(Scope("running"), item.Id) == null)
                continue;
            item.Lines.Add(new("tool", "Run interrupted. Check the project and send a new message to continue. No action was replayed.", "Recovery"));
            vault.Exec("BEGIN IMMEDIATE");
            try
            {
                vault.Put(Scope("chats"), item.Id, item);
                vault.Remove(Scope("running"), item.Id);
                vault.Exec("COMMIT");
                count++;
            }
            catch { vault.Exec("ROLLBACK"); throw; }
        }
        return count;
    }
    void RecoverRuns()
    {
        if (active != null || MarkInterrupted() == 0)
            return;
        var item = history.Items.OfType<Session>().First(x => x.Lines.LastOrDefault()?.Label == "Recovery");
        if (Confirm("An earlier task stopped unexpectedly. Open the chat for review? No commands will run."))
        {
            Back();
            history.SelectedItem = item;
            ShowSession();
        }
        status.Text = "Interrupted tasks marked in history.";
    }
    void RestoreZip()
    {
        var f = new Microsoft.Win32.OpenFileDialog { Filter = "OpnCodex export|*.zip" };
        if (f.ShowDialog() != true || !Confirm("Import trusted conversations only? Existing chats will be skipped. Access to tools is disabled for imported chats."))
            return;
        Stash();
        var result = ImportArchive(f.FileName);
        LoadProfile();
        Page("Import");
        Alert(result);
    }
    string ImportArchive(string path)
    {
        using var archive = ZipFile.OpenRead(path);
        if (archive.Entries.Count > 10000 || archive.Entries.Sum(x => x.Length) > 128000000 || archive.Entries.Any(x => x.Length > 32000000))
            throw new InvalidDataException("Archive exceeds import limits.");
        using var meta = (archive.GetEntry("manifest.json") ?? throw new InvalidDataException("Manifest missing")).Open();
        if (JsonNode.Parse(meta)?["format"]?.GetValue<int>() != 1)
            throw new InvalidDataException("Unsupported archive.");
        int added = 0, skip = 0;
        vault.Exec("BEGIN IMMEDIATE");
        try
        {
            foreach (var entry in archive.Entries.Where(x => x.FullName.StartsWith("chats/", StringComparison.Ordinal)))
            {
                using var data = entry.Open();
                var x = JsonSerializer.Deserialize<Session>(data) ?? throw new InvalidDataException();
                if (entry.FullName != "chats/" + x.Id + ".json" || !Guid.TryParseExact(x.Id, "N", out _) || x.Lines == null || x.Lines.Any(l => l == null || l.Text == null || l.Label == null || l.Role is not ("user" or "assistant" or "tool")) || x.Name == null || x.Draft == null || x.Tag == null || x.Model is < 0 or > 2)
                    throw new InvalidDataException("Invalid chat in archive. Nothing imported.");
                if (vault.Get<Session>(Scope("chats"), x.Id) != null)
                {
                    skip++;
                    continue;
                }
                x.Root = "";
                x.Files = [];
                x.Results = [];
                x.Summary = "";
                x.Covered = 0;
                x.Imported = true;
                x.Temp = false;
                if (!inventory.ContainsKey(x.Tag))
                    x.Tag = DefaultTag;
                vault.Put(Scope("chats"), x.Id, x);
                added++;
            }
            vault.Exec("COMMIT");
        }
        catch { vault.Exec("ROLLBACK"); throw; }
        var report = $"{added} imported · {skip} duplicates";
        Set("lastImport", DateTime.Now + " · ZIP · " + report);
        return report;
    }
}
