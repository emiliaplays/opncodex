using System.IO.Pipes;
using System.Runtime.CompilerServices;
namespace OpnCodex;

// A worker receives a single model request. It cannot change the URL or
// execute proposed tools. Approval and execution remain in the desktop host.
static class Inference
{
    static readonly UTF8Encoding utf8 = new(false);
    public static async Task Worker(string name)
    {
        if (!Guid.TryParseExact(name, "N", out _))
            return;
        using var pipe = new NamedPipeClientStream(".", "opncodex-" + name, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        await pipe.ConnectAsync(10000);
        using var input = new StreamReader(pipe, utf8, leaveOpen: true);
        using var writer = new StreamWriter(pipe, utf8, leaveOpen: true) { AutoFlush = true };
        var line = await input.ReadLineAsync();
        if (string.IsNullOrEmpty(line))
            return;
        try
        {
            using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false });
            using var req = new HttpRequestMessage(HttpMethod.Post, "http://127.0.0.1:11434/api/chat") { Content = new StringContent(line, utf8, "application/json") };
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(30));
            var ct = timeout.Token;
            using var res = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!res.IsSuccessStatusCode)
                throw new IOException(await res.Content.ReadAsStringAsync(ct));
            using var body = new StreamReader(await res.Content.ReadAsStreamAsync(ct));
            while (await body.ReadLineAsync(ct) is string s)
                if (s.Length > 0)
                    await writer.WriteLineAsync(s);
        }
        catch (Exception e) { await writer.WriteLineAsync(JsonSerializer.Serialize(new { error = e.Message })); }
    }
    public static async IAsyncEnumerable<string> Stream(object body, [EnumeratorCancellation] CancellationToken ct)
    {
        var token = Guid.NewGuid().ToString("N");
        using var pipe = new NamedPipeServerStream("opncodex-" + token, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true };
        if (Path.GetFileNameWithoutExtension(Environment.ProcessPath) == "dotnet")
            start.ArgumentList.Add(typeof(Inference).Assembly.Location);
        start.ArgumentList.Add("--inference");
        start.ArgumentList.Add(token);
        using var p = Process.Start(start)!;
        try
        {
            using var startTimeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            startTimeout.CancelAfter(15000);
            try
            {
                await pipe.WaitForConnectionAsync(startTimeout.Token);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new IOException("Local inference worker could not start."); }
            using var writer = new StreamWriter(pipe, utf8, leaveOpen: true) { AutoFlush = true };
            using var reader = new StreamReader(pipe, utf8, leaveOpen: true);
            await writer.WriteLineAsync(JsonSerializer.Serialize(body).AsMemory(), ct);
            while (await reader.ReadLineAsync(ct) is string line)
                yield return line;
        }
        finally { if (!p.HasExited) { try { p.Kill(); } catch (InvalidOperationException) { } } }
    }
}
