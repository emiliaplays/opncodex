using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.ComponentModel;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Web.WebView2.Core;
namespace OpnCodex;

internal sealed class ConsoleSession : IDisposable
{
    const string Kernel = "kernel32.dll";
    [StructLayout(LayoutKind.Sequential)]
    struct Coord
    {
        public short X, Y;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Startup
    {
        public int Size;
        public nint Reserved, Desktop, Title;
        public int X, Y, Width, Height, CharsX, CharsY, Attributes, Flags;
        public short Show, ReservedCount;
        public nint ReservedPtr, Input, Output, Error, AttributeList;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Proc
    {
        public nint Process, Thread; public uint Pid, Tid;
    }
    [DllImport(Kernel, SetLastError = true)] static extern bool CreatePipe(out SafeFileHandle read, out SafeFileHandle write, nint security, int size);
    [DllImport(Kernel)] static extern int CreatePseudoConsole(Coord size, SafeFileHandle input, SafeFileHandle output, uint flags, out nint console);
    [DllImport(Kernel)] static extern void ClosePseudoConsole(nint console);
    [DllImport(Kernel)] static extern int ResizePseudoConsole(nint console, Coord size);
    [DllImport(Kernel, SetLastError = true)] static extern bool InitializeProcThreadAttributeList(nint list, int count, int flags, ref nuint size);
    [DllImport(Kernel, SetLastError = true)] static extern bool UpdateProcThreadAttribute(nint list, uint flags, nuint attr, nint value, nuint size, nint previous, nint returned);
    [DllImport(Kernel)] static extern void DeleteProcThreadAttributeList(nint list);
    [DllImport(Kernel, CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CreateProcessW(string exe, StringBuilder line, nint sa, nint ta, bool inherit, uint flags, nint env, string cwd, ref Startup si, out Proc pi);
    [DllImport(Kernel)] static extern uint WaitForSingleObject(nint handle, uint timeout);
    [DllImport(Kernel)] static extern bool CloseHandle(nint handle);
    nint console;
    readonly FileStream writer;
    readonly StreamReader reader;
    readonly SemaphoreSlim mutex = new(1, 1);
    static Coord Size(int x, int y) => new() { X = (short)Math.Clamp(x, 10, 500), Y = (short)Math.Clamp(y, 3, 200) };
    static void Ok(bool ok)
    {
        if (!ok)
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }
    public ConsoleSession(string cwd, bool cmd, int width, int height)
    {
        Ok(CreatePipe(out var input, out var toConsole, 0, 0));
        using var i = input;
        writer = new FileStream(toConsole, FileAccess.Write);
        Ok(CreatePipe(out var fromConsole, out var output, 0, 0));
        using var o = output;
        reader = new StreamReader(new FileStream(fromConsole, FileAccess.Read), new UTF8Encoding(false));
        try
        {
            Marshal.ThrowExceptionForHR(CreatePseudoConsole(Size(width, height), input, output, 0, out console));
            nuint size = 0;
            InitializeProcThreadAttributeList(0, 1, 0, ref size);
            var list = Marshal.AllocHGlobal((int)size);
            bool initialized = false;
            try
            {
                Ok(InitializeProcThreadAttributeList(list, 1, 0, ref size));
                initialized = true;
                Ok(UpdateProcThreadAttribute(list, 0, 0x00020016, console, (nuint)IntPtr.Size, 0, 0));
                var si = new Startup { Size = Marshal.SizeOf<Startup>(), AttributeList = list };
                string exe = Path.Combine(Environment.SystemDirectory, cmd ? "cmd.exe" : @"WindowsPowerShell\v1.0\powershell.exe");
                Ok(CreateProcessW(exe, new StringBuilder("\"" + exe + "\" " + (cmd ? "/d /q" : "-NoProfile -NoLogo")), 0, 0, false, 0x80000, 0, cwd, ref si, out var pi));
                CloseHandle(pi.Thread);
                Task.Run(() => { WaitForSingleObject(pi.Process, uint.MaxValue); CloseHandle(pi.Process); CloseHost(); });
            }
            finally { if (initialized) DeleteProcThreadAttributeList(list); Marshal.FreeHGlobal(list); }
        }
        catch { Dispose(); throw; }
    }
    public void Resize(int x, int y)
    {
        if (console != 0)
            ResizePseudoConsole(console, Size(x, y));
    }
    public async Task Input(string keys)
    {
        await mutex.WaitAsync();
        try
        {
            if (console != 0)
            {
                await writer.WriteAsync(Encoding.UTF8.GetBytes(keys));
                await writer.FlushAsync();
            }
        }
        finally { mutex.Release(); }
    }
    public Task Pump(Action<string> output) => Task.Run(() =>
    {
        var bytes = new char[4096];
        int read;
        try
        {
            while ((read = reader.Read(bytes, 0, bytes.Length)) > 0)
                output(new string(bytes, 0, read));
        }
        catch (IOException) { }
        catch (ObjectDisposedException) { }
        finally { reader.Dispose(); }
    });
    void CloseHost()
    {
        var h = Interlocked.Exchange(ref console, 0);
        if (h != 0)
            ClosePseudoConsole(h);
    }
    public void Dispose()
    {
        writer.Dispose();
        Task.Run(CloseHost);
    }
}

public partial class Main
{
    static string TerminalHtml()
    {
        string Asset(string name)
        {
            using var rd = new StreamReader(typeof(Main).Assembly.GetManifestResourceStream("OpnCodex.TerminalAssets." + name)!);
            return rd.ReadToEnd();
        }
        return """
  <!doctype html><meta charset="utf-8"><meta http-equiv="Content-Security-Policy" content="default-src 'none'; script-src 'unsafe-inline';style-src 'unsafe-inline'">
  <style>body{background:#181818;margin:0;padding:8px;overflow:hidden}#term{height:calc(100vh - 16px)}
  """ + Asset("xterm.css") + "</style><div id='term'></div><script>" + Asset("xterm.js") + "\n" + Asset("addon-fit.js") + "\n" + """
  const t=new Terminal({cursorBlink:true,scrollback:5000,fontFamily:'Cascadia Mono, Consolas, monospace',fontSize:14,theme:{background:'#181818',foreground:'#e8e8e8',cursor:'#64a9ff'}}),f=new FitAddon.FitAddon();
  t.loadAddon(f);t.open(document.querySelector('#term'));f.fit();
  const post=msg=>window.chrome.webview.postMessage(msg);
  t.onData(keys=>post({keys}));t.onResize(({cols,rows})=>post({cols,rows}));
  window.addEventListener('resize',()=>f.fit());window.chrome.webview.addEventListener('message',e=>t.write(e.data));
  t.focus();post({cols:t.cols,rows:t.rows,ready:true});
  </script>
  """;
    }
    void Terminal()
    {
        if (!ProjectReady())
            return;
        var root = s.Root;
        var w = Child("Terminal · " + root, 1020, 610);
        var view = new WebView2();
        var panel = new DockPanel();
        w.Content = panel;
        var footer = Txt("  " + Pref("shell", "PowerShell") + "    ·    " + root + "     ·    Local Windows permissions   /   Ctrl+C stops the foreground command", 12, "#AAA");
        footer.Margin = new Thickness(10, 4, 10, 8);
        DockPanel.SetDock(footer, Dock.Bottom);
        panel.Children.Add(footer);
        panel.Children.Add(view);
        ConsoleSession? shellSession = null;
        w.Closed += (_, _) => { shellSession?.Dispose(); view.Dispose(); };
        w.Loaded += async (_, _) =>
        {
            try
            {
                var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(home, "terminal-view"));
                if (!w.IsVisible)
                    return;
                await view.EnsureCoreWebView2Async(env);
                if (!w.IsVisible)
                    return;
                var core = view.CoreWebView2;
                core.Settings.AreDevToolsEnabled = false;
                core.Settings.AreDefaultContextMenusEnabled = false;
                core.Settings.AreHostObjectsAllowed = false;
                core.Settings.AreBrowserAcceleratorKeysEnabled = false;
                core.NewWindowRequested += (_, e) => e.Handled = true;
                core.NavigationStarting += (_, e) => { if (e.Uri != "about:blank" && !e.Uri.StartsWith("data:text/html", StringComparison.OrdinalIgnoreCase)) e.Cancel = true; };
                core.WebMessageReceived += async (_, e) =>
                {
                    if (!w.IsVisible || e.Source != "about:blank")
                        return;
                    try
                    {
                        var msg = JsonNode.Parse(e.WebMessageAsJson)!;
                        if (msg["keys"] != null && shellSession != null)
                        {
                            await shellSession.Input(msg["keys"]!.ToString());
                            return;
                        }
                        int x = msg["cols"]!.GetValue<int>(), y = msg["rows"]!.GetValue<int>();
                        if (shellSession != null)
                        {
                            shellSession.Resize(x, y);
                            return;
                        }
                        if (msg["ready"] == null)
                            return;
                        shellSession = new ConsoleSession(root, Pref("shell") == "cmd.exe", x, y);
                        await shellSession.Pump(str => Dispatcher.BeginInvoke(() => { if (w.IsVisible) core.PostWebMessageAsString(str); }));
                        if (w.IsVisible)
                            footer.Text = "Session ended";
                    }
                    catch (Exception ex) { if (w.IsVisible) footer.Text = ex.Message; }
                };
                core.NavigateToString(TerminalHtml());
            }
            catch (Exception ex) { if (w.IsVisible) footer.Text = "WebView2 unavailable · " + ex.Message; }
        };
        w.ShowDialog();
    }
}
