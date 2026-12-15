using System.Xml.Linq;
namespace OpnCodex;

public partial class Main
{
    static string SandboxExe => Path.Combine(Environment.SystemDirectory, "WindowsSandbox.exe");
    static string SandboxXml(string folder)
    {
        var xml = new XElement("Configuration", new XElement("Networking", "Disable"), new XElement("ClipboardRedirection", "Disable"), new XElement("AudioInput", "Disable"), new XElement("VideoInput", "Disable"), new XElement("PrinterRedirection", "Disable"), new XElement("vGPU", "Disable"),
         new XElement("MappedFolders", new XElement("MappedFolder", new XElement("HostFolder", folder), new XElement("SandboxFolder", @"C:\Work"), new XElement("ReadOnly", "true"))));
        return xml.ToString();
    }
    string PrepareSandbox(string root, IEnumerable<string> files)
    {
        var folder = Path.Combine(home, "sandbox", Guid.NewGuid().ToString("N"));
        var source = Path.Combine(folder, "input");
        long size = 0;
        var batch = new List<(string Original, string Copy)>();
        foreach (var file in files)
        {
            var rel = Path.GetRelativePath(root, file);
            var path = Safe(root, rel);
            var info = new FileInfo(path);
            if (!info.Exists || batch.Count >= 150 || (size += info.Length) > 100000000)
                throw new IOException("Use up to 150 project files and 100 MB.");
            batch.Add((path, Path.Combine(source, rel)));
        }
        if (batch.Count == 0)
            throw new IOException("Select project files first.");
        foreach (var pair in batch)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(pair.Copy)!);
            File.Copy(pair.Original, pair.Copy);
        }
        var name = Path.Combine(folder, "Session.wsb");
        File.WriteAllText(name, SandboxXml(source));
        return name;
    }
    void OpenSandbox()
    {
        if (!ProjectReady())
            return;
        var dialog = new Microsoft.Win32.OpenFileDialog { InitialDirectory = s.Root, Multiselect = true, Title = "Select project files to copy into Windows Sandbox" };
        if (dialog.ShowDialog() != true)
            return;
        Review("Prepare Windows Sandbox", "Read-only snapshot. No network or clipboard. The copies remain in the local app data folder.", Preview(string.Join("\n", dialog.FileNames)));
        var config = PrepareSandbox(s.Root, dialog.FileNames);
        if (File.Exists(SandboxExe) && Confirm("Open this snapshot in Windows Sandbox? Files will be available under C:\\Work."))
        {
            Process.Start(new ProcessStartInfo(SandboxExe) { UseShellExecute = true, ArgumentList = { config } });
        }
        else
            ViewText("Sandbox configuration saved", config + "\n\n" + File.ReadAllText(config));
    }
}
