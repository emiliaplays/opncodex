global using System.Net.Http;
global using System.Net.Http.Json;
using System.Reflection;
namespace OpnCodex;

public record CatalogItem(string role, string id, string @base, string gbApprox, string statusAtReview, string use, string kind, string pullTag, string source);
public record LocalModel(string Name, string Digest, long Bytes, string Quant, string Family, bool Loaded);
public partial class Main
{
    static readonly CatalogItem[] catalog = JsonSerializer.Deserialize<CatalogItem[]>(JsonNode.Parse(Assembly.GetExecutingAssembly().GetManifestResourceStream("OpnCodex.catalog.json")!)!["items"]!.ToJsonString())!;
    readonly Dictionary<string, LocalModel> inventory = new();
    readonly Dictionary<string, CancellationTokenSource> downloads = new();
    readonly Dictionary<string, string> log = new();
    readonly Dictionary<string, string[]> capabilities = new();
    bool online; string serverVersion = ""; string tab = "Installed", modelFilter = "";
    StackPanel? modelRows;
    string DefaultTag => Pref("default", ids[1]);
    new string Tag => s.Tag == "" ? ids[Math.Clamp(s.Model, 0, 2)] : s.Tag;
    static string Display(string tag) => Array.IndexOf(ids, tag) is int i && i >= 0 ? labels[i] : tag;
    static string Gb(long bytes) => $"{bytes / 1e9:0.00} GB";
    static string Norm(string name) => name.Contains(':') ? name : name + ":latest";
    static bool ValidId(string tag) => System.Text.RegularExpressions.Regex.IsMatch(tag, @"^[a-zA-Z0-9][a-zA-Z0-9_.-]*(/[a-zA-Z0-9][a-zA-Z0-9_.-]*)?(:[a-zA-Z0-9_.-]+)?$") && !tag.Contains("cloud", StringComparison.OrdinalIgnoreCase);
    async Task Inventory()
    {
        try
        {
            using var cts = new CancellationTokenSource(4500);
            var ct = cts.Token;
            serverVersion = (await http.GetFromJsonAsync<JsonObject>("api/version", ct))!["version"]!.ToString();
            var installed = (await http.GetFromJsonAsync<JsonObject>("api/tags", ct))!["models"]!.AsArray();
            var live = (await http.GetFromJsonAsync<JsonObject>("api/ps", ct))!["models"]!.AsArray().Select(x => x!["name"]!.ToString()).ToHashSet();
            inventory.Clear();
            capabilities.Clear();
            foreach (var node in installed)
            {
                var n = node!;
                string tag = n["name"]!.ToString();
                inventory[tag] = new(tag, n["digest"]!.ToString(), n["size"]!.GetValue<long>(), n["details"]?["quantization_level"]?.ToString() ?? "", n["details"]?["family"]?.ToString() ?? "", live.Contains(tag));
            }
            online = true;
        }
        catch { online = false; }
        Identity();
        UpdateLevel();
    }
    static async Task<JsonObject> Request(string url, object payload, CancellationToken ct, HttpMethod? method = null)
    {
        using var request = new HttpRequestMessage(method ?? HttpMethod.Post, url) { Content = JsonContent.Create(payload) };
        using var resp = await http.SendAsync(request, ct);
        var text = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
            throw new IOException(Shorten(text, 500));
        return string.IsNullOrWhiteSpace(text) ? new() : JsonNode.Parse(text)!.AsObject();
    }
    async Task<string[]> Probe(string name, CancellationToken ct)
    {
        if (capabilities.TryGetValue(name, out var cached))
            return cached;
        var info = await Request("api/show", new
        {
            model = name
        }, ct);
        if (info["remote_host"] != null || info["remote_model"] != null || name.Contains("cloud", StringComparison.OrdinalIgnoreCase))
            throw new IOException("Cloud models are disabled in local mode.");
        return capabilities[name] = info["capabilities"]?.AsArray().Select(v => v!.ToString()).ToArray() ?? [];
    }
    void Use(string tag)
    {
        if (active != null)
            return;
        if (!inventory.ContainsKey(tag))
        {
            tab = "Discover";
            modelFilter = tag;
            Page("Models");
            return;
        }
        if (tag.Contains("embed", StringComparison.OrdinalIgnoreCase))
        {
            Alert("Embedding model · use a chat model.");
            return;
        }
        s.Tag = tag;
        s.Level = -1;
        UpdateLevel();
        Save();
        Back();
        status.Text = Display(tag) + " · " + tag;
    }
    void ModelsPage()
    {
        Title("Models", "Ollama   /   " + (online ? serverVersion + "     ·     " + inventory.Count + " installed     ·     " + downloads.Count + " running" : "Offline · start Ollama and refresh"));
        var bar = Bar();
        foreach (var t in new[] { "Installed", "Discover", "Downloads", "Profiles" })
            bar.Children.Add(Btn(t, () => { tab = t; modelFilter = ""; Page("Models"); }, t == tab));
        bar.Children.Add(AsyncBtn("Refresh", async () => { await Inventory(); if (current == "Models") Page(current); }));
        bar.Children.Add(Btn("＋ Tag", () => { var custom = Ask("Download Ollama model", "", false, "Enter a library tag, for example qwen3.5:4b"); if (!string.IsNullOrWhiteSpace(custom) && ValidId(custom)) BeginPull(Norm(custom)); else if (custom != null) Alert("Invalid local tag"); }));
        body.Children.Add(bar);
        var search = Entry(modelFilter);
        search.Margin = new Thickness(0, 20, 0, 8);
        search.ToolTip = "Filter model list";
        search.TextChanged += (_, _) => { modelFilter = search.Text; DrawModels(); };
        body.Children.Add(search);
        var hint = Txt("Filter by name or family   ·   Local profile labels are aliases. Sizes include shared layers.", 12, "#AAA");
        body.Children.Add(hint);
        modelRows = new StackPanel { Margin = new Thickness(0, 15, 0, 0) };
        body.Children.Add(modelRows);
        DrawModels();
    }
    void DrawModels()
    {
        if (current != "Models" || modelRows == null)
            return;
        var rows = modelRows;
        rows.Children.Clear();
        IEnumerable<string> names = tab switch
        {
            "Installed" => inventory.Keys.OrderByDescending(n => n == DefaultTag).ThenByDescending(n => Enabled("fav:" + n)).ThenBy(n => n),
            "Profiles" => ids.Reverse().Concat(inventory.Keys.Where(k => k.StartsWith("opn-"))),
            "Downloads" => log.Keys.Reverse(),
            _ => catalog.Select(x => x.id)
        };
        foreach (var name in names.ToArray())
        {
            var c = catalog.FirstOrDefault(x => x.id == name);
            var lm = inventory.GetValueOrDefault(name);
            if (!(name + " " + c?.role + " " + lm?.Family + " " + c?.use).Contains(modelFilter, StringComparison.OrdinalIgnoreCase))
                continue;
            string head = ids.Contains(name) ? Display(name) + "   ·   " + name : name;
            if (name == DefaultTag)
                head += "   ✓";
            if (Enabled("fav:" + name))
                head = "★   " + head;
            string desc = lm != null ? Gb(lm.Bytes) + "  ·  " + lm.Quant + "  ·  " + lm.Family + (lm.Loaded ? "  ·  Loaded" : "") : "≈ " + (c?.gbApprox ?? "?") + " GB   ·   " + (c?.statusAtReview == "Zurückstellen" ? "High memory requirement" : "Not installed");
            if (c != null && tab != "Installed")
                desc += "\n" + c.use;
            if (log.TryGetValue(name, out var note))
                desc += "\n" + note;
            var actions = Bar();
            if (downloads.TryGetValue(name, out var cancel))
                actions.Children.Add(Btn("Cancel", () => cancel.Cancel()));
            else if (lm != null)
            {
                if (c?.kind != "embedding" && !name.Contains("embed"))
                    actions.Children.Add(Btn("Use", () => Use(name), name == Tag));
                var more = Btn("•••", () => { });
                more.Click += (_, _) => ModelMenu(more, lm);
                actions.Children.Add(more);
            }
            else if (c?.kind == "derived")
            {
                if (inventory.ContainsKey(c.@base))
                    actions.Children.Add(Btn("Create profile", () => CreateProfile(name, c.@base), true));
                else
                    actions.Children.Add(Btn("Download base", () => BeginPull(c.@base), true));
            }
            else
                actions.Children.Add(Btn("Download", () => BeginPull(name), true));
            if (tab == "Downloads" && !downloads.ContainsKey(name) && lm != null && log[name] != "Completed" && vault.Get<PullEntry>(Scope("pulls"), name) != null)
                actions.Children.Add(Btn("Retry", () => BeginPull(name)));
            Setting(head, desc, actions, rows);
        }
        if (rows.Children.Count == 0)
            rows.Children.Add(Tile(Txt(tab == "Downloads" ? "No downloads yet. Open Discover to start one." : "No matches. Try Discover or refresh Ollama.", 14, "#BBBBBB")));
    }
    void ModelMenu(Button b, LocalModel m)
    {
        string n = m.Name;
        MenuStart(b, Shorten(n, 28), b.TranslatePoint(new Point(), this).Y > ActualHeight / 2);
        Option("Model information", async () => { try { var caps = await Probe(n, default); Alert($"{n}\n{m.Digest}\n{m.Quant} · {Gb(m.Bytes)}\n{string.Join(", ", caps)}"); } catch (Exception ex) { Alert(ex.Message); } });
        if (!n.Contains("embed"))
            Option("Set as default", () => { Set("default", n); DrawModels(); }, DefaultTag == n);
        Option("Favorite", () => { Set("fav:" + n, Enabled("fav:" + n) ? "0" : "1"); DrawModels(); }, Enabled("fav:" + n));
        if (!n.Contains("embed"))
            Option("Create profile…", () => { var alias = Ask("New profile", "opn-coding:latest"); if (alias != null && ValidId(alias) && alias.StartsWith("opn-")) CreateProfile(Norm(alias), n); else if (alias != null) Alert("Start with opn- and use a valid tag."); });
        if (m.Loaded)
            Option("Unload", () => StartOperation(n, async ct => { await Request("api/generate", new { model = n, keep_alive = 0, stream = false }, ct); }));
        if (catalog.Any(x => x.id == n && x.kind != "derived"))
            Option("Update from library", () => BeginPull(n));
        if (n != DefaultTag && n != Tag)
            Option("Remove tag…", () =>
            {
                if (downloads.Count > 0)
                {
                    Alert("Wait for downloads to finish.");
                    return;
                }
                if (Confirm("Remove " + n + " from Ollama for ALL local clients? Profiles may still reference this model. Shared layers may remain."))
                    StartOperation(n, async ct => { await Request("api/delete", new { model = n }, ct, HttpMethod.Delete); });
            });
    }
    void CreateProfile(string name, string parent)
    {
        if (inventory.ContainsKey(name))
        {
            Alert("Choose an unused profile name.");
            return;
        }
        string? sys = Ask("Profile instructions", "You are a local coding assistant using " + parent + ". Inspect relevant files, verify changes and reply in the user's language.", true);
        if (string.IsNullOrWhiteSpace(sys))
            return;
        StartOperation(name, ct => Transfer("api/create", new { model = name, from = parent, system = sys, parameters = new { num_ctx = 65536, temperature = name == ids[0] ? 0.35 : 0.55 }, stream = true }, name, ct));
    }
    record PullEntry(string Tag, string State);
    void ReadDownloads()
    {
        log.Clear();
        foreach (var previous in vault.All<PullEntry>(Scope("pulls")))
        {
            log[previous.Tag] = previous.State == "Running" ? "Interrupted · retry to resume" : previous.State;
        }
    }
    static bool EnoughSpace(long free, long size) => size <= 0 || free >= size + 512000000;
    IEnumerable<string> PendingPulls()
    {
        if (!Enabled("pull", true) || !Enabled("resumePull") || !online)
            yield break;
        foreach (var pull in vault.All<PullEntry>(Scope("pulls")))
            if (pull.State == "Running" && ValidId(pull.Tag) && !downloads.ContainsKey(pull.Tag) && !inventory.ContainsKey(pull.Tag) && !catalog.Any(x => x.id == pull.Tag && x.kind == "derived"))
                yield return pull.Tag;
    }
    void ResumePulls()
    {
        foreach (var name in PendingPulls().ToArray())
            StartPull(name, false);
    }
    void BeginPull(string name)
    {
        if (!ValidId(name) || !Enabled("pull", true))
        {
            Alert("Downloads disabled or invalid tag.");
            return;
        }
        var item = catalog.FirstOrDefault(x => x.id == name);
        string volume = "unknown";
        try
        {
            var location = Environment.GetEnvironmentVariable("OLLAMA_MODELS") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ollama", "models");
            var drive = new DriveInfo(Path.GetPathRoot(location)!);
            if (!inventory.ContainsKey(name) && long.TryParse(System.Text.RegularExpressions.Regex.Match(item?.gbApprox ?? "", @"\d+").Value, out var gb) && !EnoughSpace(drive.AvailableFreeSpace, gb * 1000000000L) && !Confirm("Available storage may be insufficient. Continue only if this model shares layers or uses a different drive."))
                return;
            volume = drive.Name + " · " + Gb(drive.AvailableFreeSpace) + " available (estimated model location)";
        }
        catch { }
        if (!Confirm($"Ollama library · {name}\nEstimated size: {item?.gbApprox ?? "unknown"} GB\n{volume}\nCheck available storage and the model license at ollama.com/library/{name.Split(':')[0]}.\nThis contacts the registry. An existing tag can change. Continue?"))
            return;
        tab = "Downloads";
        modelFilter = "";
        Page("Models");
        bool backup = inventory.ContainsKey(name) && Confirm("Create a rollback tag before updating " + name + "?");
        StartPull(name, backup);
    }
    void StartPull(string name, bool backup)
    {
        StartOperation(name, async ct =>
        {
            if (backup)
                await Request("api/copy", new
                {
                    source = name,
                    destination = "opn-backup-" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + ":latest"
                }, ct);
            await Transfer("api/pull", new
            {
                model = name,
                stream = true
            }, name, ct);
            await Inventory();
            if (!inventory.ContainsKey(name))
                throw new IOException("Model not listed after transfer. Refresh Ollama.");
            await Probe(name, ct);
        }, true);
    }
    async void StartOperation(string name, Func<CancellationToken, Task> job, bool pull = false)
    {
        if (downloads.ContainsKey(name))
            return;
        using var stop = new CancellationTokenSource();
        if (pull)
            vault.Put(Scope("pulls"), name, new PullEntry(name, "Running"));
        downloads[name] = stop;
        log[name] = "Starting…";
        DrawModels();
        try
        {
            await job(stop.Token);
            log[name] = "Completed";
        }
        catch (OperationCanceledException) { log[name] = "Cancelled · pull again to resume"; }
        catch (Exception e) { log[name] = "Error · " + Shorten(e.Message, 240); }
        finally { if (pull && IsVisible) vault.Put(Scope("pulls"), name, new PullEntry(name, log[name])); downloads.Remove(name); await Inventory(); if (current == "Models" && settings.IsVisible) Page("Models"); }
    }
    async Task Transfer(string path, object payload, string name, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(payload) };
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode)
            throw new IOException(Shorten(await response.Content.ReadAsStringAsync(ct), 300));
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(ct));
        var watch = Stopwatch.StartNew();
        Dictionary<string, long> seen = [];
        while (await reader.ReadLineAsync(ct) is string line)
        {
            if (line == "")
                continue;
            var n = JsonNode.Parse(line)!;
            if (n["error"] != null)
                throw new IOException(n["error"]!.ToString());
            var step = n["status"]?.ToString() ?? "Waiting";
            if (step == "success")
                return;
            if (n["digest"] != null && n["completed"] != null)
            {
                var count = n["completed"]!.GetValue<long>();
                var total = n["total"]?.GetValue<long>() ?? 0;
                seen[n["digest"]!.ToString()] = count;
                step = "Layer " + (total > 0 ? $"{100.0 * count / total:0}%" : "…") + "   ·   " + Gb(seen.Values.Sum()) + " processed";
            }
            if (watch.ElapsedMilliseconds >= 450)
            {
                log[name] = step;
                DrawModels();
                watch.Restart();
            }
        }
        throw new IOException("Stream ended without confirmation. Refresh and retry.");
    }
}
