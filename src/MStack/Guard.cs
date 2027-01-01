using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MStack;

/// Chặn tắt máy khi đang copy dở. Riêng bản DEV (mở bằng M Stack DEV.bat) còn canh thư mục code của chính nó: còn thay đổi chưa đẩy lên GitHub thì cũng chặn.
/// Windows sẽ dừng ở màn hình "app đang chặn tắt máy", người dùng vẫn bấm "Shut down anyway" được.
public sealed class Guard : Form
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool ShutdownBlockReasonCreate(IntPtr h, string reason);
    [DllImport("user32.dll")] static extern bool ShutdownBlockReasonDestroy(IntPtr h);
    [DllImport("kernel32.dll")] static extern bool SetProcessShutdownParameters(uint level, uint flags);

    static Guard? _me;
    public static string LastReason = "";
#if DEBUG
    public const bool Dev = true;
#else
    public const bool Dev = false;
#endif
    /// Thư mục code chứa bản DEV đang chạy; rỗng ở bản cài chính thức.
    static readonly string Code = Dev ? FindCode() : "";
    static string FindCode()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent) if (Path.Exists(Path.Combine(d.FullName, ".git"))) return d.FullName;
        return "";
    }
    /// "" = đã lên GitHub hết, "push" = còn thay đổi chưa đẩy, "pull" = GitHub có bản mới hơn trên máy này.
    public static string State { get; private set; } = "";
    public static string Title => !Dev ? "M Stack" : State switch { "push" => "M Stack DEV – Changes not on GitHub yet", "pull" => "M Stack DEV – GitHub has a newer version", _ => "M Stack DEV" };

    public static void Start()
    {
        if (_me != null) return;
        SetProcessShutdownParameters(0x3FF, 0);   // được hỏi trước các app khác
        _me = new Guard(); _me.Show();
        if (Code.Length > 0) _ = Task.Run(async () =>
        {
            for (int i = 0; ; i++)
            {
                try { if (i % 20 == 0) Git("fetch", "--quiet", "--no-tags"); Look(); } catch (Exception ex) { Log.Write("Guard: " + ex.Message); }   // hỏi thẳng GitHub mỗi 10 phút
                await Task.Delay(30_000);
            }
        });
    }

    Guard()
    {
        // Windows bỏ qua app không có cửa sổ nào đang hiện, nên cửa sổ này hiện ở ngoài màn hình
        Text = "M Stack"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
        Bounds = new Rectangle(-32000, -32000, 1, 1);
        if (App.AppIcon is { } i) Icon = i;
    }
    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80 | 0x08000000; return c; } }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x11)   // WM_QUERYENDSESSION
        {
            LastReason = Reason();
            if (LastReason.Length > 0) { ShutdownBlockReasonCreate(Handle, LastReason); m.Result = IntPtr.Zero; } else m.Result = 1;
            return;
        }
        if (m.Msg == 0x16) { ShutdownBlockReasonDestroy(Handle); if (m.WParam != IntPtr.Zero) App.Settings.Save(); m.Result = IntPtr.Zero; return; }
        base.WndProc(ref m);
    }
    public static bool TestQuery() => _me != null && Native.SendMessage(_me.Handle, 0x11, 0, 0) == IntPtr.Zero;

    static string Reason()
    {
        if (Jobs.Busy) return "Files are still being copied / moved. Wait until it finishes before shutting down.";
        if (Code.Length == 0) return "";
        try { Task.Run(Look).Wait(3500); } catch (Exception ex) { Log.Write("Guard: " + ex.Message); }   // Windows chỉ chờ khoảng 5 giây; chậm quá thì dùng kết quả lần xem gần nhất
        return State == "push" ? "Some changes are not on GitHub yet. Go back and ask Claude to push them before shutting down." : "";
    }

    static void Look()
    {
        var s = Git("status", "--porcelain") || Git("log", "--branches", "--not", "--remotes", "--oneline", "-n1") ? "push" : Git("log", "HEAD..@{upstream}", "--oneline", "-n1") ? "pull" : "";
        if (s == State) return;
        State = s;
        App.Ui.Post(_ => { foreach (var w in App.Windows.ToList()) w.Text = Title; App.Broadcast(new { type = "dev", state = State }); }, null);
    }

    /// Trước khi thoát hẳn bản DEV.
    public static bool MayQuit(IWin32Window? owner)
    {
        if (Code.Length == 0 || App.TestScript != null) return true;
        try { if (!Task.Run(Look).Wait(5000)) return true; } catch { return true; }
        if (State != "push") return true;
        var no = new TaskDialogButton("Go back"); var yes = new TaskDialogButton("Close anyway");
        var p = new TaskDialogPage { Caption = "M Stack DEV", Heading = "Some changes are not on GitHub yet", Text = "If you close now, your other computers won't have the latest changes, and you won't be reminded at shutdown.", Icon = TaskDialogIcon.Warning, AllowCancel = true, DefaultButton = no };
        p.Buttons.Add(no); p.Buttons.Add(yes);
        return (owner == null ? TaskDialog.ShowDialog(p) : TaskDialog.ShowDialog(owner, p)) == yes;
    }

    /// Chạy git trong thư mục code. true nếu lệnh thành công và có in ra gì đó.
    static bool Git(params string[] args)
    {
        var i = new ProcessStartInfo("git") { WorkingDirectory = Code, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
        i.Environment["GIT_TERMINAL_PROMPT"] = "0"; i.Environment["GCM_INTERACTIVE"] = "never";
        i.ArgumentList.Add("--no-optional-locks"); foreach (var a in args) i.ArgumentList.Add(a);
        using var p = Process.Start(i)!; var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return p.ExitCode == 0 && o.Trim().Length > 0;
    }
}
