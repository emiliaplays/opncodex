using Microsoft.Data.Sqlite;
namespace OpnCodex;

public sealed class Vault : IDisposable
{
    readonly SqliteConnection db;
    public Vault(string path)
    {
        Directory.CreateDirectory(path);
        db = new(new SqliteConnectionStringBuilder { DataSource = Path.Combine(path, "opncodex.db"), Pooling = false }.ToString());
        db.Open();
        Exec("PRAGMA journal_mode=WAL; PRAGMA secure_delete=ON; PRAGMA busy_timeout=3000; CREATE TABLE IF NOT EXISTS store(section TEXT, id TEXT, body TEXT, changed INTEGER,PRIMARY KEY(section,id)); PRAGMA user_version=1;");
    }
    SqliteCommand Command(string sql, params object[] args)
    {
        var c = db.CreateCommand();
        c.CommandText = sql;
        for (int i = 0; i < args.Length; i++)
            c.Parameters.AddWithValue("@p" + i, args[i]);
        return c;
    }
    public void Exec(string sql, params object[] args)
    {
        using var c = Command(sql, args);
        c.ExecuteNonQuery();
    }
    public void Put<T>(string section, string id, T item) => Exec("INSERT OR REPLACE INTO store VALUES(@p0,@p1,@p2,@p3)", section, id, JsonSerializer.Serialize(item), DateTime.UtcNow.Ticks);
    public void Remove(string section, string id) => Exec("DELETE FROM store WHERE section=@p0 AND id=@p1", section, id);
    public T? Get<T>(string section, string id)
    {
        using var c = Command("SELECT body FROM store WHERE section=@p0 AND id=@p1", section, id);
        return c.ExecuteScalar() is string json ? JsonSerializer.Deserialize<T>(json) : default;
    }
    public List<T> All<T>(string section)
    {
        using var cmd = Command("SELECT body FROM store WHERE section=@p0 ORDER BY changed DESC", section);
        using var reader = cmd.ExecuteReader();
        List<T> list = [];
        while (reader.Read())
            if (JsonSerializer.Deserialize<T>(reader.GetString(0)) is T obj)
                list.Add(obj);
        return list;
    }
    public void Dispose() => db.Dispose();
}

public record Usage(string Id, DateTime At, string Tag, long Input, long Output, double Seconds, string Digest, string Thread);
public record Job(string Id, string Task, DateTime Due, string Model, string Root, int Interval = 0, bool Paused = false, bool? Auto = null, string Zone = "", bool NotifyUser = true);
public partial class Main
{
#if SMOKE
 static readonly string home=Path.Combine(Path.GetTempPath(),"OpnTests",Guid.NewGuid().ToString("N"));
#else
    static readonly string home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpnCodex");
#endif
    readonly Vault vault = new(home);
    Dictionary<string, string> prefs = [];
    string profile = "primary";
    string Scope(string table) => profile + "/" + table;
    string Pref(string key, string def = "") => prefs.GetValueOrDefault(key, def);
    bool Enabled(string key, bool def = false) => Pref(key, def ? "1" : "0") == "1";
    void Set(string key, string value)
    {
        prefs[key] = value;
        vault.Put("settings", profile, prefs);
    }
    static string Legacy => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Lokalwerk", "Chats");
    string Nick => Pref("name", Environment.UserName);
    string Handle => Pref("handle", Environment.UserName.ToLowerInvariant());
    void Identity()
    {
        DotState();
        health.Text = Nick;
        avatar.Text = Nick.Length > 0 ? Nick[..1].ToUpper() : "O";
        health.ToolTip = online ? "Ollama · local" : "Ollama offline";
    }
    void LoadProfile()
    {
        ReadDownloads();
        prefs = vault.Get<Dictionary<string, string>>("settings", profile) ?? [];
        if (Pref("language") == "Deutsch")
            prefs["language"] = "German";
        if (!prefs.ContainsKey("name"))
            Set("name", profile == "primary" ? Environment.UserName : "New profile");
        guard = true;
        query.Clear();
        history.Items.Filter = null;
        history.Items.Clear();
        edits.Clear();
        if (Pref("autoarchive") is "30 days" or "90 days")
        {
            var cutoff = DateTime.UtcNow.AddDays(Pref("autoarchive") == "30 days" ? -30 : -90).Ticks;
            vault.Exec("UPDATE store SET body=json_set(body,'$.Archived',json('true')) WHERE section=@p0 AND changed<@p1 AND json_extract(body,'$.Pinned')=0", Scope("chats"), cutoff);
        }
        foreach (var chat in vault.All<Session>(Scope("chats")).Where(x => !x.Archived).OrderByDescending(x => x.Pinned))
            history.Items.Add(chat);
        guard = false;
        Identity();
        if (history.Items.Count > 0 && Enabled("restore", true))
            history.SelectedIndex = 0;
        else
        {
            s = new()
            {
                Tag = DefaultTag
            };
            ShowSession();
        }
        ApplyPrefs();
    }
    string ImportLegacy(string path)
    {
        int added = 0, skip = 0, bad = 0;
        if (!Directory.Exists(path))
            return "No legacy folder found.";
        foreach (var file in Directory.EnumerateFiles(path, "*.json").OrderBy(File.GetLastWriteTimeUtc))
        {
            try
            {
                if (new FileInfo(file).Length > 32_000_000)
                    throw new IOException();
                var old = JsonSerializer.Deserialize<Session>(File.ReadAllText(file))!;
                if (!Guid.TryParseExact(old.Id, "N", out _) || old.Lines == null || old.Root == null || old.Model is < 0 or > 2 || old.Lines.Any(x => x.Text == null || x.Label == null || x.Role is not ("user" or "assistant" or "tool")))
                    throw new InvalidDataException();
                if (vault.Get<Session>(Scope("chats"), old.Id) != null)
                {
                    skip++;
                    continue;
                }
                var backup = Directory.CreateDirectory(Path.Combine(home, "legacy-backups", profile)).FullName;
                File.Copy(file, Path.Combine(backup, old.Id + "-" + Guid.NewGuid().ToString("N") + ".json"));
                old.Summary = "";
                old.Covered = 0;
                old.Tag = ids[old.Model];
                old.Temp = false;
                old.Imported = true;
                old.Files ??= [];
                old.Results ??= [];
                vault.Put(Scope("chats"), old.Id, old);
                added++;
            }
            catch { bad++; }
        }
        var report = $"{added} imported · {skip} duplicates · {bad} invalid";
        Set("lastImport", DateTime.Now + " · JSON · " + report);
        return report;
    }
    void Forget(Session item)
    {
        foreach (string tab in new[] { "chats", "edits", "drafts", "running" })
            vault.Remove(Scope(tab), item.Id);
        edits.Remove(item.Id);
        vault.Exec("DELETE FROM store WHERE section=@p0 AND json_extract(body,'$.Thread')=@p1", Scope("events"), item.Id);
    }
    void Stash()
    {
        if (s.Temp || input.Text == s.Draft)
            return;
        s.Draft = input.Text;
        vault.Put(Scope("chats"), s.Id, s);
        if (!history.Items.Contains(s) && history.Items.Filter == null)
            history.Items.Insert(0, s);
    }
    void Archive(bool archived)
    {
        if (s.Temp || s.Lines.Count == 0)
            return;
        s.Archived = archived;
        vault.Put(Scope("chats"), s.Id, s);
        LoadProfile();
    }
    void Branch() => BranchAt(s.Lines.Count);
    void BranchAt(int count, bool retry = false)
    {
        if (active != null || count < 1 || count > s.Lines.Count)
            return;
        Stash();
        var clone = JsonSerializer.Deserialize<Session>(JsonSerializer.Serialize(s))!;
        clone.Lines = clone.Lines.Take(count).ToList();
        clone.Covered = 0;
        clone.Summary = "";
        clone.Draft = "";
        if (retry)
        {
            int index = clone.Lines.FindLastIndex(l => l.Role == "user");
            if (index < 0)
                return;
            clone.Draft = clone.Lines[index].Text;
            clone.Lines = clone.Lines.Take(index).ToList();
        }
        clone.Id = Guid.NewGuid().ToString("N");
        clone.Name = "Branch · " + Shorten(s.Title, 55);
        clone.Pinned = false;
        history.SelectedIndex = -1;
        s = clone;
        ShowSession();
        Save();
    }
    void ExportProfile()
    {
        var f = new Microsoft.Win32.SaveFileDialog { FileName = "OpnCodex-export.zip", Filter = "ZIP|*.zip" };
        if (f.ShowDialog() != true)
            return;
        WriteExport(f.FileName);
    }
    void WriteExport(string location)
    {
        using var file = File.Create(location);
        using var zip = new System.IO.Compression.ZipArchive(file, System.IO.Compression.ZipArchiveMode.Create);
        void Write(string path, object obj)
        {
            using var w = new StreamWriter(zip.CreateEntry(path).Open());
            w.Write(JsonSerializer.Serialize(obj));
        }
        Write("manifest.json", new
        {
            format = 1,
            created = DateTime.UtcNow,
            Nick,
            Handle
        });
        foreach (var x in vault.All<Session>(Scope("chats")))
            Write("chats/" + x.Id + ".json", x);
        Write("usage.json", vault.All<Usage>(Scope("usage")));
    }
    void UsageEvent(JsonNode chunk, Session? thread = null)
    {
        thread ??= s;
        var billingTag = thread.Tag == "" ? Tag : thread.Tag;
        var ev = new Usage(Guid.NewGuid().ToString("N"), DateTime.Now, billingTag, chunk["prompt_eval_count"]?.GetValue<long>() ?? 0, chunk["eval_count"]?.GetValue<long>() ?? 0, (chunk["total_duration"]?.GetValue<long>() ?? 0) / 1e9, inventory.GetValueOrDefault(billingTag)?.Digest ?? "", thread.Id);
        if (!thread.Temp)
            vault.Put(Scope("usage"), ev.Id, ev);
    }
    string turnId = "";
    void TraceTurn(string state, string tool)
    {
        if (s.Temp || turnId == "")
            return;
        vault.Put(Scope("events"), Guid.NewGuid().ToString("N"), new TurnEvent(s.Id, turnId, DateTime.Now, state, tool, Tag, inventory.GetValueOrDefault(Tag)?.Digest ?? ""));
    }
    void EventLog()
    {
        var ev = vault.All<TurnEvent>(Scope("events")).Where(x => x.Thread == s.Id).Take(100).Reverse();
        ViewText("Activity · " + s.Title, string.Join("\n", ev.Select(x => $"{x.Time:g}  {x.Turn[..6]}  {x.State}  {x.Tool}   {x.Model}")));
    }
    record TurnEvent(string Thread, string Turn, DateTime Time, string State, string Tool, string Model, string Digest);
    void KeepEdits()
    {
        if (!s.Temp)
            vault.Put(Scope("edits"), s.Id, Batch());
    }
}
