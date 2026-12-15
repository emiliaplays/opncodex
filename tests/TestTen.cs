using System.Security.Cryptography;
using System.Windows.Media.Imaging;
using System.Net;
namespace OpnCodex;

public partial class Main
{
    async Task TestTen()
    {
        using var alice = LocalKey(vault, "qa-one");
        using var bob = LocalKey(vault, "qa-two");
        using var restored = LocalKey(vault, "qa-two");
        Check(Own(bob).Id == Own(restored).Id && Own(alice).Id != Own(bob).Id, "device key stored per profile");
        var card = Own(alice);
        var packet = Wrap(alice, Own(bob), "text only: Größen");
        var copy = JsonSerializer.Deserialize<Packet>(JsonSerializer.Serialize(packet))!;
        Check(Unwrap(restored, [card], copy) == "text only: Größen", "two-profile encrypted handoff");
        try
        {
            Unwrap(bob, [], copy);
            throw new Exception("Unpaired sender accepted.");
        }
        catch (InvalidDataException) { Check(true, "revoked peer rejected"); }
        try
        {
            Unwrap(alice, [card], copy);
            throw new Exception("Wrong destination accepted.");
        }
        catch (InvalidDataException) { Check(true, "wrong handoff recipient rejected"); }
        copy.Cipher[0] ^= 42;
        try
        {
            Unwrap(bob, [card], copy);
            throw new Exception("Modified package accepted.");
        }
        catch (CryptographicException) { Check(true, "tampered handoff rejected"); }
        var pixel = new byte[3000];
        Array.Fill<byte>(pixel, 150);
        var image = BitmapSource.Create(10, 100, 96, 96, PixelFormats.Bgr24, null, pixel, 30);
        var hidden = HideHeader(image, 48);
        var bytes = new byte[3000];
        hidden.CopyPixels(bytes, 30, 0);
        Check(bytes.Take(48 * 30).All(x => x == 0) && bytes.Skip(48 * 30).All(x => x == 150), "window top masked, coordinates intact");
        Check(HideHeader(image, 0) == image, "mask off preserves capture");
        Set("uia", "1");
        knownFields.Clear();
        try
        {
            await FillField(new JsonObject { ["field"] = 1, ["text"] = "test" }, default);
            throw new Exception("stale field accepted");
        }
        catch (IOException) { Check(true, "uninspected fields rejected"); }
        Set("uia", "0");
        foreach (var invalid in new[] { "http://example.invalid", "https://user@example.invalid", "https://example.invalid/?access=demo" })
        {
            try
            {
                ProviderUrl(invalid);
                throw new Exception("Address accepted");
            }
            catch (IOException) { Check(true, "provider URL rejected " + invalid.Split(':')[0]); }
        }
        string prefix = "http://127.0.0.1:" + Random.Shared.Next(36000, 41000) + "/";
        using var fixture = new HttpListener();
        fixture.Prefixes.Add(prefix);
        fixture.Start();
        var pending = ExternalText(prefix, "qa", "Reviewed text only", default);
        var ctx = await fixture.GetContextAsync().WaitAsync(TimeSpan.FromSeconds(5));
        using var reader = new StreamReader(ctx.Request.InputStream);
        var body = JsonNode.Parse(await reader.ReadToEndAsync())!.AsObject();
        Check(ctx.Request.RawUrl == "/api/chat" && body.Count == 3 && body["messages"]!.AsArray().Count == 1 && body["messages"]![0]!["content"]!.ToString() == "Reviewed text only", "review gateway sends only selected text to loopback");
        var response = Encoding.UTF8.GetBytes("{\"message\":{\"content\":\"QA review\"}}");
        ctx.Response.ContentLength64 = response.Length;
        await ctx.Response.OutputStream.WriteAsync(response);
        ctx.Response.Close();
        Check(await pending == "QA review", "review gateway live response");
    }
}
