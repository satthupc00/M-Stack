using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using Velopack;
using Velopack.Sources;

namespace MStack;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        VelopackApp.Build().OnBeforeUninstallFastCallback(_ => { Integration.WinE(false); Integration.Folders(false); Integration.Startup(false); }).Run();

        if (Guard.Dev && args.Contains("--quit")) { Single.QuitRunning(); return; }
        string? open = null; bool tray = false;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--tray") tray = true;
#if DEBUG
            else if (args[i] == "--test" && i + 1 < args.Length) { App.TestScript = args[++i]; Log.Dir = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(App.TestScript))!, "data"); }
#endif
            else if (!args[i].StartsWith("--")) open = args[i];
        }
        // chỗ không phải thư mục thật (Control Panel, Recycle Bin…): để Explorer mở
        if (open != null && (open.StartsWith("::") || open.StartsWith("shell:", StringComparison.OrdinalIgnoreCase))) { System.Diagnostics.Process.Start("explorer.exe", open); return; }
        if (App.TestScript == null && !Single.TryPrimary()) { Single.Send(open ?? ""); return; }

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Log.Write("UI: " + e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Write("Fatal: " + e.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, e) => { Log.Write("Task: " + e.Exception.InnerException?.Message); e.SetObserved(); };
        ApplicationConfiguration.Initialize();
        App.Start(open, tray);
        Application.Run();
        App.Tray?.Dispose();
    }
}

public static class App
{
    public static Settings Settings = new();
    public static Updater Updater = null!;
    public static readonly List<MainForm> Windows = new();
    public static MainForm? Spare;
    public static NotifyIcon? Tray;
    public static string? TestScript;
    public static SynchronizationContext Ui = null!;
    /// Các file đang được kéo ra từ M Stack (để nhận ra khi thả lại vào M Stack).
    public static string[]? Dragging;
    static Task<CoreWebView2Environment>? _env;

    public static Task<CoreWebView2Environment> WebEnv() => _env ??= CoreWebView2Environment.CreateAsync(null, Path.Combine(Log.Dir, "WebView2"));

    public static void Start(string? open, bool tray)
    {
        using (new Control()) { }   // tạo WindowsFormsSynchronizationContext
        Ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        Settings = Settings.Load();
        Updater = new Updater();
        Updater.Changed += () => Ui.Post(_ => Broadcast(new { type = "update", status = Updater.Status, version = Updater.NewVersion, progress = Updater.Progress }), null);
        Jobs.Changed += () => Ui.Post(_ => Broadcast(new { type = "jobs", jobs = Jobs.View() }), null);
        Native.SetMenuTheme(Dark);
        if (TestScript == null)
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Open M Stack", null, (_, _) => OpenExternal(""));
            menu.Items.Add("Exit", null, (_, _) => Quit());
            Tray = new NotifyIcon { Text = Guard.Dev ? "M Stack DEV" : "M Stack", Icon = AppIcon ?? SystemIcons.Application, ContextMenuStrip = menu, Visible = true };
            Tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) OpenExternal(""); };
            Integration.Apply();
            Single.Listen(p => Ui.Post(_ => OpenExternal(p), null));
            SystemEvents.UserPreferenceChanged += (_, e) => { if (e.Category == UserPreferenceCategory.General && Settings.Theme == "system") Ui.Post(_ => ApplyTheme(), null); };
        }
        Guard.Start();
        if (tray) PrepareSpare(); else { var w = new MainForm(false); w.Begin(null, string.IsNullOrWhiteSpace(open) ? null : Clean(open)); Later(1500, PrepareSpare); }
        Later(4000, Index.Start);
    }

    static Icon? _icon; static bool _iconTried;
    public static Icon? AppIcon
    {
        get
        {
            if (!_iconTried) { _iconTried = true; try { var f = Path.Combine(AppContext.BaseDirectory, "wwwroot", "app.ico"); if (File.Exists(f)) _icon = new Icon(f); } catch { } }
            return _icon;
        }
    }

    public static void Later(int ms, Action a)
    {
        var t = new System.Windows.Forms.Timer { Interval = ms };
        t.Tick += (_, _) => { t.Stop(); t.Dispose(); a(); };
        t.Start();
    }

    public static void Quit() => Quit(true);
    public static void Quit(bool ask)
    {
        if (ask && !Guard.MayQuit(Current)) return;
        if (Jobs.Busy && MessageBox.Show("Files are still being copied / moved. Exiting will stop midway (the originals are kept).\nExit anyway?", "M Stack", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Jobs.CancelAll();
        if (Tray != null) Tray.Visible = false;
        foreach (var w in Windows.ToList()) { w.RealClose = true; w.Close(); }
        Spare?.Dispose();
        Settings.Save();
        Application.Exit();
    }

    public static void PrepareSpare()
    {
        if (Spare != null) return;
        try { Spare = new MainForm(true); Spare.Prewarm(); } catch (Exception ex) { Log.Write("Spare: " + ex.Message); Spare = null; }
    }

    /// Lấy cửa sổ đã dựng sẵn để hiện ra ngay.
    public static MainForm Take()
    {
        var w = Spare is { IsDisposed: false } ? Spare : new MainForm(false);
        Spare = null;
        Later(1200, PrepareSpare);
        return w;
    }

    public static MainForm? Current => Windows.LastOrDefault();

    public static string Clean(string p)
    {
        p = p.Trim().Trim('"');
        if (p.Length == 2 && p[1] == ':') p += "\\";
        return p;
    }

    /// Win+E, shortcut, app khác nhờ mở thư mục.
    public static void OpenExternal(string path)
    {
        if (path == Single.QuitWord) { Quit(false); return; }
        path = Clean(path);
        var w = Current;
        if (w == null) (w = Take()).Begin(null, path.Length == 0 ? null : path); else { w.BringUp(); w.Post(new { type = "openPath", path }); }
        if (path.Length > 0) Reveal.Expect(path, w.Handle);
    }
    /// Chọn sẵn các file trong thư mục vừa được nhờ mở (xem Reveal.cs). Cửa sổ chưa dựng xong thì đợi.
    public static void Select(string[] paths, IntPtr hwnd, int tries = 100)
    {
        var w = Windows.FirstOrDefault(x => x.Handle == hwnd) ?? Current;
        if (paths.Length == 0 || tries == 0) return;
        if (w is not { Ready: true }) { Later(100, () => Select(paths, hwnd, tries - 1)); return; }
        w.BringUp(); w.Post(new { type = "select", paths });
    }

    public static void Broadcast(object o) { foreach (var w in Windows.ToList()) w.Post(o); Spare?.Post(o); }

    public static bool Dark => Settings.Theme switch { "light" => false, "system" => SystemDark(), _ => true };
    static bool SystemDark()
    {
        try { using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"); return k?.GetValue("AppsUseLightTheme") is int v && v == 0; }
        catch { return false; }
    }
    public static void ApplyTheme()
    {
        Native.SetMenuTheme(Dark);
        foreach (var w in Windows.ToList()) w.ApplyTheme();
        Spare?.ApplyTheme();
        Broadcast(new { type = "theme", light = !Dark });
    }
}

/// Chỉ chạy 1 M Stack, lần mở sau gửi đường dẫn sang app đang chạy.
public static class Single
{
    static Mutex? _m;
    static string Name => (Guard.Dev ? "MStackDev-" : "MStack-") + new string(Environment.UserName.Where(char.IsLetterOrDigit).ToArray());
    public static bool TryPrimary() { _m = new Mutex(true, @"Local\" + Name, out bool created); return created; }
    public const string QuitWord = "::quit";
    /// M Stack DEV.bat nhờ bản DEV đang chạy thoát ra để build lại; chờ tới khi thoát xong.
    public static void QuitRunning()
    {
        if (TryPrimary()) return;
        Send(QuitWord);
        try { _m!.WaitOne(15_000); } catch (AbandonedMutexException) { }
    }
    public static void Send(string path)
    {
        try
        {
            Native.AllowSetForegroundWindow(-1);
            using var c = new NamedPipeClientStream(".", Name, PipeDirection.Out);
            c.Connect(2500); c.Write(Encoding.UTF8.GetBytes(path));
        }
        catch (Exception ex) { Log.Write("Send: " + ex.Message); }
    }
    public static void Listen(Action<string> on) => new Thread(() =>
    {
        while (true)
            try
            {
                using var s = new NamedPipeServerStream(Name, PipeDirection.In, 1);
                s.WaitForConnection();
                using var r = new StreamReader(s, Encoding.UTF8);
                on(r.ReadToEnd());
            }
            catch (Exception ex) { Log.Write("Pipe: " + ex.Message); Thread.Sleep(500); }
    }) { IsBackground = true }.Start();
}

public sealed class Settings
{
    public int X { get; set; } = int.MinValue;
    public int Y { get; set; }
    public int W { get; set; } = 1280;
    public int H { get; set; } = 780;
    public bool Max { get; set; }
    public string Theme { get; set; } = "dark";
    public bool WinE { get; set; } = Updater.Installed;
    public bool OpenFolders { get; set; } = Updater.Installed;
    public bool Startup { get; set; } = Updater.Installed;
    public bool Background { get; set; } = true;
    /// Phần giao diện tự quản lý (bookmark, menu, cỡ thumbnail, tab lần trước…)
    public JsonObject Ui { get; set; } = new();

    static string FilePath => Path.Combine(Log.Dir, "settings.json");
    public static Settings Load()
    {
        try { if (File.Exists(FilePath)) return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new(); }
        catch (Exception ex) { Log.Write("Settings: " + ex.Message); try { File.Copy(FilePath, FilePath + ".bad", true); } catch { } }
        return new();
    }
    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Log.Dir);
            using (var f = File.Create(FilePath + ".tmp")) { JsonSerializer.Serialize(f, this, new JsonSerializerOptions { WriteIndented = true }); f.Flush(true); }   // ghi hẳn xuống ổ, mất điện cũng không hỏng file
            File.Move(FilePath + ".tmp", FilePath, true);
        }
        catch (Exception ex) { Log.Write("Settings.Save: " + ex.Message); }
    }
}

/// Gắn vào Windows, chỉ ghi trong registry của người dùng hiện tại, tắt là trả lại như cũ.
public static class Integration
{
    const string Mark = Guard.Dev ? "MStackDev" : "MStack";   // bản DEV không đụng tới phần của bản cài
    static string Exe => Environment.ProcessPath ?? Application.ExecutablePath;
    public static void Apply() { var s = App.Settings; WinE(s.WinE); Folders(s.OpenFolders); Startup(s.Startup); }
    /// Thư mục trên máy này đang mở bằng chính app này (khi bản cài và bản DEV cùng chạy thì chỉ 1 bên đúng).
    public static bool Mine { get { try { using var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\Directory\shell\open\command"); return k?.GetValue("") is string c && c.Length > 0 && ExeOf(c).Equals(Exe, StringComparison.OrdinalIgnoreCase); } catch { return false; } } }

    public static void WinE(bool on)
    {
        Command(@"Software\Classes\CLSID\{52205fd8-5dfb-447d-801a-d0b52f2e83e1}", @"\shell\opennewwindow\command", on, $"\"{Exe}\"");
        KeyHook.Set(on);
    }
    public static void Folders(bool on)
    {
        Reveal.Watch(on);
        // app làm bằng Electron / Chrome mở thư mục bằng lệnh "explore" của loại "Folder", không qua "Directory" ở dưới
        const string any = @"Software\Classes\Folder\shell\explore";
        Command(any, @"\command", on, $"\"{Exe}\" \"%1\"");
        if (on) try { using var k = Registry.CurrentUser.CreateSubKey(any); k.SetValue("ProgrammaticAccessOnly", ""); } catch (Exception e) { Log.Write("Verb: " + e.Message); }   // không hiện thành mục thừa trong menu chuột phải
        foreach (var c in new[] { "Directory", "Drive" })
        {
            Command($@"Software\Classes\{c}\shell\open", @"\command", on, $"\"{Exe}\" \"%1\"");
            try
            {
                using var k = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{c}\shell");
                bool ours = k.GetValue(Mark) != null;
                if (on && (ours || k.GetValue("") == null)) { k.SetValue("", "open"); k.SetValue(Mark, 1); }
                else if (!on && ours) { k.DeleteValue("", false); k.DeleteValue(Mark, false); }
            }
            catch (Exception ex) { Log.Write("Verb: " + ex.Message); }
        }
    }
    public static void Startup(bool on)
    {
        try
        {
            using var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            if (on) k.SetValue(Mark, $"\"{Exe}\" --tray"); else k.DeleteValue(Mark, false);
        }
        catch (Exception ex) { Log.Write("Startup: " + ex.Message); }
    }
    static string ExeOf(string cmd) => cmd.StartsWith('"') ? cmd.Split('"')[1] : cmd.Split(' ')[0];
    static void Command(string root, string sub, bool on, string cmd)
    {
        try
        {
            if (on)
            {
                using var k = Registry.CurrentUser.CreateSubKey(root + sub);
                // app khác (vd M-Explorer) đang giữ: nhớ lại lệnh cũ để trả về khi tắt
                if (k.GetValue(Mark) == null && k.GetValue("") is string old && old.Length > 0) k.SetValue(Mark + "Prev", old);
                k.SetValue("", cmd); k.SetValue("DelegateExecute", ""); k.SetValue(Mark, 1);
            }
            else
            {
                using (var k = Registry.CurrentUser.OpenSubKey(root + sub, true))
                {
                    if (k?.GetValue(Mark) == null) return;
                    // chỉ trả lại nếu app cũ vẫn còn trên máy, nếu không thư mục sẽ không mở được
                    if (k.GetValue(Mark + "Prev") is string old && File.Exists(ExeOf(old))) { k.SetValue("", old); k.DeleteValue(Mark + "Prev", false); k.DeleteValue(Mark, false); return; }
                }
                Registry.CurrentUser.DeleteSubKeyTree(root, false);
            }
        }
        catch (Exception ex) { Log.Write("Integration: " + ex.Message); }
    }
}

/// Bắt Win+E ngay trong app đang chạy ngầm, khỏi phải chờ Windows khởi động thêm 1 tiến trình.
public static class KeyHook
{
    static IntPtr _h; static Native.HookProc? _cb; static bool _eaten;
    public static void Set(bool on)
    {
        if (on == (_h != IntPtr.Zero)) return;
        if (!on) { Native.UnhookWindowsHookEx(_h); _h = IntPtr.Zero; return; }
        _cb = Proc;
        _h = Native.SetWindowsHookEx(13, _cb, Native.GetModuleHandle(null), 0);
    }
    static IntPtr Proc(int code, IntPtr w, IntPtr l)
    {
        if (code >= 0 && Marshal.ReadInt32(l) == 0x45)
        {
            bool down = w == 0x100 || w == 0x104;
            if (down && !_eaten && Held(0x5B, 0x5C) && !Held(0x10, 0x11, 0x12))
            {
                _eaten = true;
                Native.keybd_event(0xFF, 0, 2, UIntPtr.Zero);   // để Windows không tưởng chỉ bấm phím Win mà mở Start
                App.Ui.Post(_ => App.OpenExternal(""), null);
                return 1;
            }
            if (_eaten) { if (!down) _eaten = false; return 1; }
        }
        return Native.CallNextHookEx(_h, code, w, l);
    }
    static bool Held(params int[] k) => k.Any(x => (Native.GetAsyncKeyState(x) & 0x8000) != 0);
}

/// Cập nhật qua GitHub Releases, chỉ kiểm tra khi người dùng bấm nút.
public sealed class Updater
{
    const string Repo = "https://github.com/satthupc00/M-Stack";
    public string Status { get; private set; } = "idle";
    public string NewVersion { get; private set; } = "";
    public int Progress { get; private set; }
    public event Action? Changed;
    static readonly UpdateManager? Mgr = Make();
    static UpdateManager? Make() { try { return new UpdateManager(new GithubSource(Repo, null, false)); } catch { return null; } }
    public static bool Installed { get { try { return Mgr?.IsInstalled == true; } catch { return false; } } }
    UpdateInfo? _info;
    public string Version
    {
        get { try { if (Installed && Mgr!.CurrentVersion != null) return Mgr.CurrentVersion.ToString(); } catch { } return typeof(Updater).Assembly.GetName().Version!.ToString(3); }
    }
    void Set(string s) { Status = s; Changed?.Invoke(); }
    public async Task Check()
    {
        if (Status is "checking" or "downloading") return;
        if (!Installed) { Set("dev"); return; }
        Set("checking");
        try
        {
            _info = await Mgr!.CheckForUpdatesAsync();
            if (_info == null) { Set("latest"); return; }
            NewVersion = _info.TargetFullRelease.Version.ToString(); Set("available");
        }
        catch (Exception ex) { Log.Write("Update: " + ex.Message); Set("error"); }
    }
    public async Task Apply()
    {
        if (_info == null || Status != "available") return;
        Set("downloading");
        try { await Mgr!.DownloadUpdatesAsync(_info, p => { Progress = p; Changed?.Invoke(); }); App.Settings.Save(); Mgr.ApplyUpdatesAndRestart(_info); }
        catch (Exception ex) { Log.Write("Update: " + ex.Message); Set("error"); }
    }
}
