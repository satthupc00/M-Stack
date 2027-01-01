using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MStack;

/// Chặn tắt máy khi đang copy dở, hoặc khi còn code chưa đẩy lên GitHub trong thư mục người dùng chọn.
/// Windows sẽ dừng ở màn hình "app đang chặn tắt máy", người dùng vẫn bấm "Shut down anyway" được.
public sealed class Guard : Form
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool ShutdownBlockReasonCreate(IntPtr h, string reason);
    [DllImport("user32.dll")] static extern bool ShutdownBlockReasonDestroy(IntPtr h);
    [DllImport("kernel32.dll")] static extern bool SetProcessShutdownParameters(uint level, uint flags);

    static Guard? _me;
    public static string LastReason = "";

    public static void Start()
    {
        if (_me != null) return;
        SetProcessShutdownParameters(0x3FF, 0);   // được hỏi trước các app khác
        _me = new Guard(); _me.Show();
        _ = Task.Run(async () => { await Task.Delay(20_000); while (true) { Refresh(App.Settings.GuardDir); await Task.Delay(TimeSpan.FromMinutes(10)); } });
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
        if (Jobs.Busy) return "Đang copy / move file, chờ xong rồi hãy tắt máy.";
        var left = Unpushed(App.Settings.GuardDir);
        return left.Length == 0 ? "" : "Còn code chưa đẩy lên GitHub: " + string.Join(", ", left);
    }

    static bool Repo(string d) => Directory.Exists(Path.Combine(d, ".git")) || File.Exists(Path.Combine(d, ".git"));
    static string[] Repos(string dir) => dir.Length == 0 || !Directory.Exists(dir) ? Array.Empty<string>() : Repo(dir) ? new[] { dir } : Directory.GetDirectories(dir).Where(Repo).ToArray();

    /// Hỏi GitHub trạng thái mới nhất, để so đúng cả khi vừa đẩy từ máy khác. Chỉ cập nhật thông tin, không đụng vào file.
    public static new void Refresh(string dir)
    {
        try { Parallel.ForEach(Repos(dir), new ParallelOptions { MaxDegreeOfParallelism = 3 }, r => { try { Git(r, "fetch", "--quiet", "--no-tags"); } catch { } }); } catch (Exception ex) { Log.Write("Guard: " + ex.Message); }
    }

    /// Tên các dự án còn thay đổi chưa commit hoặc commit chưa đẩy.
    public static string[] Unpushed(string dir)
    {
        if (dir.Length == 0 || !Directory.Exists(dir)) return Array.Empty<string>();
        try
        {
            var repos = Repos(dir);
            var bad = new List<string>();
            var work = Task.WhenAll(repos.Select(r => Task.Run(() => { if (Git(r, "status", "--porcelain") || Git(r, "log", "--branches", "--not", "--remotes", "--oneline", "-n1")) lock (bad) bad.Add(Path.GetFileName(r.TrimEnd('\\'))); })));
            work.Wait(3500);   // Windows chỉ chờ khoảng 5 giây
            lock (bad) return bad.OrderBy(x => x).ToArray();
        }
        catch (Exception ex) { Log.Write("Guard: " + ex.Message); return Array.Empty<string>(); }
    }
    static bool Git(string repo, params string[] args)
    {
        var i = new ProcessStartInfo("git") { WorkingDirectory = repo, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
        i.Environment["GIT_TERMINAL_PROMPT"] = "0"; i.Environment["GCM_INTERACTIVE"] = "never";
        i.ArgumentList.Add("--no-optional-locks"); foreach (var a in args) i.ArgumentList.Add(a);
        using var p = Process.Start(i)!; var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return p.ExitCode == 0 && o.Trim().Length > 0;
    }
}
