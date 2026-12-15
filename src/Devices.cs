using System.Security.Cryptography;
namespace OpnCodex;

public partial class Main
{
    internal record Peer(string Label, string Public)
    {
        public string Id => Convert.ToHexString(SHA256.HashData(Convert.FromBase64String(Public)))[..32];
    }
    internal record Packet(int Version, string Sender, string Recipient, byte[] Iv, byte[] Cipher, byte[] Tag);
    static ECDiffieHellman LocalKey(Vault db, string owner)
    {
        var stored = db.Get<byte[]>(owner + "/pairing", "private");
        var key = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        if (stored == null)
        {
            var bytes = key.ExportPkcs8PrivateKey();
            try
            {
                db.Put(owner + "/pairing", "private", ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser));
            }
            finally { CryptographicOperations.ZeroMemory(bytes); }
        }
        else
        {
            var bytes = ProtectedData.Unprotect(stored, null, DataProtectionScope.CurrentUser);
            try
            {
                key.ImportPkcs8PrivateKey(bytes, out _);
            }
            finally { CryptographicOperations.ZeroMemory(bytes); }
        }
        return key;
    }
    static Peer Own(ECDiffieHellman key) => new("Local device", Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()));
    static byte[] PairSecret(ECDiffieHellman mine, Peer remote)
    {
        using var other = ECDiffieHellman.Create();
        var encoded = Convert.FromBase64String(remote.Public);
        other.ImportSubjectPublicKeyInfo(encoded, out int used);
        if (used != encoded.Length || other.KeySize != 256 || Own(mine).Id == remote.Id)
            throw new InvalidDataException("Choose the other device's public card.");
        return mine.DeriveKeyFromHash(other.PublicKey, HashAlgorithmName.SHA256, Encoding.ASCII.GetBytes("OpnCodex/transfer/1"), null);
    }
    static Packet Wrap(ECDiffieHellman key, Peer to, string text)
    {
        var sender = Own(key).Id;
        var secret = PairSecret(key, to);
        try
        {
            var data = Encoding.UTF8.GetBytes(text);
            if (data.Length > 4000000)
                throw new IOException("Maximum 4 MB.");
            var p = new Packet(1, sender, to.Id, RandomNumberGenerator.GetBytes(12), new byte[data.Length], new byte[16]);
            using var aes = new AesGcm(secret, 16);
            aes.Encrypt(p.Iv, data, p.Cipher, p.Tag, Encoding.ASCII.GetBytes(sender + to.Id));
            return p;
        }
        finally { CryptographicOperations.ZeroMemory(secret); }
    }
    static string Unwrap(ECDiffieHellman key, IEnumerable<Peer> peers, Packet p)
    {
        if (p.Version != 1 || p.Recipient != Own(key).Id || p.Cipher.Length > 4000000 || p.Tag.Length != 16 || p.Iv.Length != 12)
            throw new InvalidDataException("Invalid package or recipient.");
        var from = peers.SingleOrDefault(x => x.Id == p.Sender) ?? throw new InvalidDataException("Sender is not paired.");
        var secret = PairSecret(key, from);
        try
        {
            var bytes = new byte[p.Cipher.Length];
            using var aes = new AesGcm(secret, 16);
            aes.Decrypt(p.Iv, p.Cipher, p.Tag, bytes, Encoding.ASCII.GetBytes(p.Sender + p.Recipient));
            return Encoding.UTF8.GetString(bytes);
        }
        finally { CryptographicOperations.ZeroMemory(secret); }
    }
    static T ReadCard<T>(string file, int max) where T : class
    {
        if (new FileInfo(file).Length > max)
            throw new IOException("File too large.");
        return JsonSerializer.Deserialize<T>(File.ReadAllText(file)) ?? throw new IOException("Invalid file.");
    }
    void DeviceSettings()
    {
        Section("Paired devices");
        Note("Offline handoff · Exchange public cards on both PCs and compare fingerprints before pairing. Only reviewed text moves via a file that you transfer yourself. No incoming network access.");
        Setting("This profile", "The device key stays in this Windows account.", Bar(Btn("Export public card", () =>
        {
            using var key = LocalKey(vault, profile);
            var me = Own(key);
            var file = new Microsoft.Win32.SaveFileDialog { FileName = "OpnCodex-device.opnkey", Filter = "Public device card|*.opnkey" };
            if (file.ShowDialog() != true)
                return;
            File.WriteAllText(file.FileName, JsonSerializer.Serialize(me));
            Alert("Compare this fingerprint on the other device:\n" + me.Id);
        }), Btn("Pair", () =>
        {
            var file = new Microsoft.Win32.OpenFileDialog { Filter = "Public device card|*.opnkey" };
            if (file.ShowDialog() != true)
                return;
            var other = ReadCard<Peer>(file.FileName, 4000);
            using var key = LocalKey(vault, profile);
            CryptographicOperations.ZeroMemory(PairSecret(key, other));
            var label = Ask("Pair another PC", "", false, "Verify this fingerprint on the other PC before entering a local name.\n" + other.Id);
            if (string.IsNullOrWhiteSpace(label))
                return;
            vault.Put(Scope("peers"), other.Id, other with
            {
                Label = Shorten(label, 48)
            });
            Page(current);
        })));
        var peers = vault.All<Peer>(Scope("peers"));
        foreach (var peer in peers)
            Setting(peer.Label, peer.Id, Bar(Btn("Export chat", () =>
            {
                if (s.Temp || s.Lines.Count == 0)
                {
                    Alert("Select a saved conversation first.");
                    return;
                }
                var text = string.Join("\n\n", s.Lines.Where(l => l.Role is "user" or "assistant").Select(l => l.Role + "\n" + l.Text));
                Review("Export for " + peer.Label, "Only the visible text below will be packaged. This can include private information.", Preview(text));
                using var key = LocalKey(vault, profile);
                var packet = Wrap(key, peer, text);
                var file = new Microsoft.Win32.SaveFileDialog { FileName = "Conversation.opnchat", Filter = "Encrypted conversation|*.opnchat" };
                if (file.ShowDialog() == true)
                    File.WriteAllText(file.FileName, JsonSerializer.Serialize(packet));
            }), Btn("Unpair", () => { if (Confirm("Stop accepting this device's packages? Files already exported remain with their recipients.")) { vault.Remove(Scope("peers"), peer.Id); Page(current); } })));
        if (peers.Count > 0)
            Setting("Open handoff", "Read as text only. No project, instructions or tools are activated.", Btn("Open file", () =>
            {
                var file = new Microsoft.Win32.OpenFileDialog { Filter = "Encrypted conversation|*.opnchat" };
                if (file.ShowDialog() != true)
                    return;
                var packet = ReadCard<Packet>(file.FileName, 6000000);
                using var key = LocalKey(vault, profile);
                var text = Unwrap(key, peers, packet);
                ViewText("Received from " + peers.Single(x => x.Id == packet.Sender).Label, text);
            }));
    }
}
