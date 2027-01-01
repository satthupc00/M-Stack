using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MStack;

/// File đang bị app khác giữ nên không đổi tên / xóa được. Apps: các app đang giữ (rỗng nếu Windows không cho biết).
public sealed class LockedException(object[] apps) : IOException("This file is in use by another app") { public object[] Apps => apps; }

/// Tìm app đang giữ file (hỏi Restart Manager của Windows), chuyển qua app đó, hoặc tắt app chạy ngầm còn sót lại.
public static class Locks
{
    public static bool Is(Exception e) => e is Win32Exception { NativeErrorCode: 32 or 33 } || e.HResult is unchecked((int)0x80070020) or unchecked((int)0x80070021);

    /// Gọi a; nếu hỏng vì file đang bị giữ thì báo LockedException kèm tên app.
    /// Phần mềm diệt virus, thumbnail của Windows… hay giữ file trong chốc lát: thử lại khoảng 1,2 giây trước khi báo.
    public static void Try(string path, Action a)
    {
        for (int i = 0; i < 6; i++) try { a(); return; } catch (Exception e) when (Is(e) || e is Win32Exception { NativeErrorCode: 5 } && Directory.Exists(path)) { Thread.Sleep(200); }
        try { a(); }
        catch (Exception e) when (Is(e)) { throw new LockedException(Find(new[] { path })); }
        // đổi tên thư mục có file bên trong đang mở thì Windows báo "Access denied"
        catch (Win32Exception e) when (e.NativeErrorCode == 5 && Directory.Exists(path)) { var l = Find(new[] { path }); if (l.Length > 0) throw new LockedException(l); throw; }
    }
    /// Các file đang bị giữ tới mức không xóa được. Thư mục thì để Windows tự báo.
    public static string[] Blocked(string[] paths, int tries = 6)
    {
        var l = Held(paths.Take(500));
        for (int i = 0; i < tries && l.Length > 0; i++) { Thread.Sleep(200); l = Held(l); }
        return l;
    }
    static string[] Held(IEnumerable<string> paths) => paths.Where(p =>
    {
        var h = CreateFile(Native.Long(p), 0x10000, 7, IntPtr.Zero, 3, 0x02200000, IntPtr.Zero);
        if (h != new IntPtr(-1)) { CloseHandle(h); return false; }
        return Marshal.GetLastWin32Error() is 32 or 33;
    }).ToArray();

    sealed record App(int Pid, long Start, string Name, string Exe, bool Safe);
    static List<App> Holders(string[] paths)
    {
        var o = new List<App>();
        var files = paths.SelectMany(p => Directory.Exists(p) ? Directory.EnumerateFiles(p, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true }) : new[] { p }).Take(5000).ToArray();
        if (files.Length == 0 || RmStartSession(out var s, 0, Guid.NewGuid().ToString("N")) != 0) return o;
        try
        {
            if (RmRegisterResources(s, (uint)files.Length, files, 0, IntPtr.Zero, 0, IntPtr.Zero) != 0) return o;
            uint n = 0; RM_PROCESS_INFO[] a = Array.Empty<RM_PROCESS_INFO>(); int r;
            for (int i = 0; (r = RmGetList(s, out uint need, ref n, a, out _)) == 234 && i < 5; i++) { a = new RM_PROCESS_INFO[need + 4]; n = (uint)a.Length; }
            if (r != 0) return o;
            foreach (var x in a.Take((int)n))
                try
                {
                    using var p = Process.GetProcessById(x.pid); string exe = p.ProcessName, name = x.app;
                    try { if (p.MainModule?.FileVersionInfo.FileDescription is { Length: > 0 } d) name = d; } catch { }
                    // type: 3 = dịch vụ, 4 = Explorer, 1000 = tiến trình sống còn của Windows
                    o.Add(new(x.pid, x.start, string.IsNullOrWhiteSpace(name) ? exe : name.Trim(), exe, x.type is not (3 or 4 or 1000) && x.pid != Environment.ProcessId && p.SessionId == Process.GetCurrentProcess().SessionId));
                }
                catch (ArgumentException) { }   // vừa tắt xong
        }
        finally { RmEndSession(s); }
        return o;
    }
    public static object[] Find(string[] paths)
    {
        try { return Holders(paths).Select(a => { var w = Window(a); return (object)new { pid = a.Pid, start = a.Start.ToString(), name = a.Pid == Environment.ProcessId ? "M Stack" : a.Name, title = w == 0 ? "" : Title(w), window = w != 0 && a.Pid != Environment.ProcessId, end = w == 0 && a.Safe }; }).ToArray(); }
        catch (Exception e) { Log.Write("Locks: " + e.Message); return Array.Empty<object>(); }
    }
    /// Tên app đang giữ file, để ghi thêm vào báo lỗi copy / move.
    public static string Who(string path) { try { var l = Holders(new[] { path }).Select(a => a.Name).Distinct().ToArray(); return l.Length > 0 ? " (open in " + string.Join(", ", l) + ")" : ""; } catch { return ""; } }

    /// Cửa sổ của app: của chính tiến trình đó, hoặc của tiến trình cùng tên (app chia làm nhiều tiến trình).
    static IntPtr Window(App a)
    {
        IntPtr own = 0, same = 0; var pids = Process.GetProcessesByName(a.Exe).Select(p => { using (p) return p.Id; }).ToHashSet();
        EnumWindows((h, _) =>
        {
            if (!IsWindowVisible(h) || GetWindow(h, 4) != 0 || GetWindowTextLength(h) == 0) return true;
            GetWindowThreadProcessId(h, out int pid); if (pid == a.Pid) { own = h; return false; }
            if (same == 0 && pids.Contains(pid)) same = h; return true;
        }, 0);
        return own != 0 ? own : same;
    }
    static string Title(IntPtr h) { var s = new System.Text.StringBuilder(300); GetWindowText(h, s, 300); return s.ToString(); }

    public static bool Switch(string[] paths, int pid)
    {
        if (Holders(paths).FirstOrDefault(a => a.Pid == pid) is not { } a || Window(a) is var h && h == 0) return false;
        if (IsIconic(h)) Native.ShowWindow(h, 9); Native.SetForegroundWindow(h); return true;
    }
    /// Chỉ tắt app không còn cửa sổ nào, đúng tiến trình đã hiện trong bảng và vẫn đang giữ file.
    public static void End(string[] paths, int pid, string start)
    {
        if (Holders(paths).FirstOrDefault(a => a.Pid == pid && a.Start.ToString() == start) is not { } a) return;
        if (!a.Safe || Window(a) != 0) throw new IOException(a.Name + " can't be ended from here");
        using var p = Process.GetProcessById(pid); p.Kill(); p.WaitForExit(3000);
        Log.Write("Locks: ended " + a.Exe);
    }

    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint c);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextLength(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, System.Text.StringBuilder s, int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CreateFileW")] static extern IntPtr CreateFile(string n, uint acc, uint share, IntPtr sec, uint mode, uint flags, IntPtr t);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 4)]
    struct RM_PROCESS_INFO { public int pid; public long start; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string app; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string svc; public int type; public uint status, session; public int restart; }
    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmStartSession(out uint s, int flags, string key);
    [DllImport("rstrtmgr.dll")] static extern int RmEndSession(uint s);
    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmRegisterResources(uint s, uint nf, string[] files, uint na, IntPtr apps, uint ns, IntPtr svcs);
    [DllImport("rstrtmgr.dll")] static extern int RmGetList(uint s, out uint need, ref uint n, [In, Out] RM_PROCESS_INFO[] a, out uint reason);
}
