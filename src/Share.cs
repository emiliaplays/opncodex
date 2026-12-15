using System.Net;
using System.Net.Sockets;
namespace OpnCodex;

internal sealed class LocalSnapshot : IDisposable
{
    readonly TcpListener server = new(IPAddress.Loopback, 0);
    readonly CancellationTokenSource stop = new();
    readonly byte[] page;
    readonly string route = "/" + Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));
    public string Label
    {
        get;
    }
    public DateTime Until
    {
        get;
    }
    public Uri Address
    {
        get;
    }
    public LocalSnapshot(string label, string html, TimeSpan life)
    {
        Label = label;
        page = Encoding.UTF8.GetBytes(html);
        if (page.Length > 10000000)
            throw new IOException("Snapshot exceeds 10 MB.");
        server.Start(8);
        Address = new Uri("http://127.0.0.1:" + ((IPEndPoint)server.LocalEndpoint).Port + route);
        Until = DateTime.UtcNow.Add(life);
        stop.Token.Register(server.Stop);
        stop.CancelAfter(life);
        _ = Serve(stop.Token);
    }
    async Task Serve(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var client = await server.AcceptTcpClientAsync(ct);
                using var timer = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timer.CancelAfter(TimeSpan.FromSeconds(4));
                var stream = client.GetStream();
                var buf = new byte[8192];
                int count = 0;
                string request = "";
                while (count < buf.Length)
                {
                    var n = await stream.ReadAsync(buf.AsMemory(count), timer.Token);
                    if (n == 0)
                        break;
                    count += n;
                    request = Encoding.ASCII.GetString(buf, 0, count);
                    if (request.Contains("\r\n\r\n"))
                        break;
                }
                var lines = request.Split("\r\n");
                bool valid = DateTime.UtcNow < Until && request.Contains("\r\n\r\n") && lines[0] == "GET " + route + " HTTP/1.1" && lines.Count(l => l.StartsWith("Host:", StringComparison.OrdinalIgnoreCase)) == 1 && lines.Contains("Host: " + Address.Authority, StringComparer.OrdinalIgnoreCase);
                var head = "HTTP/1.1 " + (valid ? "200 OK" : "404 Not Found") + "\r\nConnection: close\r\nContent-Type: text/html; charset=utf-8\r\nContent-Security-Policy: default-src 'none'; style-src 'unsafe-inline'; frame-ancestors 'none'\r\nReferrer-Policy: no-referrer\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nContent-Length: " + (valid ? page.Length : 0) + "\r\n\r\n";
                await stream.WriteAsync(Encoding.ASCII.GetBytes(head), timer.Token);
                if (valid)
                    await stream.WriteAsync(page, timer.Token);
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException or InvalidOperationException) { if (ct.IsCancellationRequested) return; }
        }
    }
    bool disposed;
    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        stop.Cancel();
        stop.Dispose();
    }
}
public partial class Main
{
    readonly List<LocalSnapshot> snapshots = [];
    void RevokeAll()
    {
        foreach (var link in snapshots)
            link.Dispose();
        snapshots.Clear();
    }
    static string SnapshotPage(string title, IEnumerable<(string Author, string Text)> items)
    {
        string E(string x) => WebUtility.HtmlEncode(x);
        return "<!doctype html><meta charset=utf-8><meta name=viewport content='width=device-width, initial-scale=1'><title>" + E(title) + "</title><style>body{background:#181818;color:#eee;font:16px/1.65 system-ui;max-width:740px;margin:6vh auto;padding:0 6vw;overflow-wrap:anywhere}small,b{color:#92baff}section{white-space:pre-wrap;padding:20px 0;border-top:1px solid #444}h1{font-size:25px}p{margin:8px 0}</style><small>OpnCodex &nbsp; / &nbsp; Snapshot</small><h1>" + E(title) + "</h1>" + string.Concat(items.Select(x => "<section><b>" + E(x.Author) + "</b><p>" + E(x.Text) + "</p></section>"));
    }
    void ShareSnapshot(bool account)
    {
        if (!account && (s.Temp || s.Lines.Count == 0))
        {
            Alert("Open a saved conversation first.");
            return;
        }
        string label = account ? Nick : Shorten(s.Title, 80);
        var items = account ? new[] { ("@" + Handle, Pref("showcase")) } : s.Lines.Where(l => l.Role is "user" or "assistant").Select(x => (x.Role, x.Text)).ToArray();
        var text = string.Join("\n\n", items.Select(x => x.Item1 + "\n" + x.Item2));
        var html = SnapshotPage(label, items);
        var w = Child("Share snapshot", 750, 630);
        var layout = new DockPanel { Margin = new Thickness(20) };
        w.Content = layout;
        var note = Txt("Review all content. Text can include private details. Local links expire after 15 min and work only on this computer. HTML files are permanent.", 14, "#BBBBBB");
        DockPanel.SetDock(note, Dock.Top);
        layout.Children.Add(note);
        var buttons = Bar(Btn("Save HTML", () => { var d = new Microsoft.Win32.SaveFileDialog { FileName = "OpnCodex.html", Filter = "HTML|*.html" }; if (d.ShowDialog() == true) File.WriteAllText(d.FileName, html); }),
          Btn("Copy local link", () =>
          {
              if (snapshots.Count >= 10)
                  throw new IOException("Revoke old links first in Data controls.");
              var entry = new LocalSnapshot(label, html, TimeSpan.FromMinutes(15));
              snapshots.Add(entry);
              Clipboard.SetText(entry.Address.ToString());
              note.Text = "Copied · expires " + entry.Until.ToLocalTime().ToShortTimeString() + " · revoke in Data controls.";
          }, true));
        if (account)
            buttons.Children.Add(Btn("Save Markdown", ExportCard));
        DockPanel.SetDock(buttons, Dock.Bottom);
        layout.Children.Add(buttons);
        layout.Children.Add(Preview(text));
        w.ShowDialog();
    }
    void SnapshotSettings()
    {
        Section("Local links");
        foreach (var entry in snapshots.ToArray())
        {
            if (entry.Until <= DateTime.UtcNow)
            {
                entry.Dispose();
                snapshots.Remove(entry);
                continue;
            }
            Setting(entry.Label, "Until " + entry.Until.ToLocalTime().ToShortTimeString(), Bar(Btn("Copy", () => Clipboard.SetText(entry.Address.ToString())), Btn("Revoke", () => { entry.Dispose(); snapshots.Remove(entry); Page(current); })));
        }
        if (snapshots.Count == 0)
            Note("No active links. Create a snapshot from the conversation title or your profile.");
    }
}
