using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace MStack;

[StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
[StructLayout(LayoutKind.Sequential)] public struct SIZE { public int W, H; }

[ComImport, Guid("000214e4-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IContextMenu
{
    [PreserveSig] int QueryContextMenu(IntPtr hmenu, uint index, uint idFirst, uint idLast, uint flags);
    [PreserveSig] int InvokeCommand(ref CMINVOKECOMMANDINFOEX pici);
    [PreserveSig] int GetCommandString(UIntPtr idCmd, uint type, IntPtr reserved, IntPtr name, uint cch);
}

[ComImport, Guid("000214f4-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IContextMenu2
{
    [PreserveSig] int QueryContextMenu(IntPtr hmenu, uint index, uint idFirst, uint idLast, uint flags);
    [PreserveSig] int InvokeCommand(IntPtr pici);
    [PreserveSig] int GetCommandString(UIntPtr idCmd, uint type, IntPtr reserved, IntPtr name, uint cch);
    [PreserveSig] int HandleMenuMsg(uint msg, IntPtr wParam, IntPtr lParam);
}

[ComImport, Guid("bcfce0a0-ec17-11d0-8d10-00a0c90f2719"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IContextMenu3
{
    [PreserveSig] int QueryContextMenu(IntPtr hmenu, uint index, uint idFirst, uint idLast, uint flags);
    [PreserveSig] int InvokeCommand(IntPtr pici);
    [PreserveSig] int GetCommandString(UIntPtr idCmd, uint type, IntPtr reserved, IntPtr name, uint cch);
    [PreserveSig] int HandleMenuMsg(uint msg, IntPtr wParam, IntPtr lParam);
    [PreserveSig] int HandleMenuMsg2(uint msg, IntPtr wParam, IntPtr lParam, out IntPtr result);
}

[StructLayout(LayoutKind.Sequential)]
public struct CMINVOKECOMMANDINFOEX
{
    public int cbSize; public uint fMask; public IntPtr hwnd; public IntPtr lpVerb; public IntPtr lpParameters; public IntPtr lpDirectory;
    public int nShow; public uint dwHotKey; public IntPtr hIcon; public IntPtr lpTitle; public IntPtr lpVerbW; public IntPtr lpParametersW;
    public IntPtr lpDirectoryW; public IntPtr lpTitleW; public Point ptInvoke;
}

/// Dùng chung cho IShellItem và IShellItemArray: hàm đầu tiên của cả hai đều là BindToHandler.
[ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IShellItem { [PreserveSig] int BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv); }

[ComImport, Guid("b63ea76d-1f85-456f-a19c-48159efa858b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IShellItemArray { [PreserveSig] int BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv); }

[ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr hbm); }

public static class Native
{
    // ---- cửa sổ
    [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern bool ReleaseCapture();
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern int GetSystemMetricsForDpi(int index, uint dpi);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vKey);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int v, int size);
    [DllImport("uxtheme.dll", EntryPoint = "#135")] static extern int SetPreferredAppMode(int mode);
    [DllImport("uxtheme.dll", EntryPoint = "#136")] static extern void FlushMenuThemes();

    /// Menu gốc của Windows theo theme của app (2 = tối, 3 = sáng).
    public static void SetMenuTheme(bool dark)
    {
        try { if (Environment.OSVersion.Version.Build >= 18362) { SetPreferredAppMode(dark ? 2 : 3); FlushMenuThemes(); } } catch { }
    }

    public static IntPtr TopWindowAt(Point p, ICollection<IntPtr> skip)
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows((h, _) =>
        {
            if (skip.Contains(h) || !IsWindowVisible(h)) return true;
            if (DwmGetWindowAttribute(h, 14, out int c, 4) == 0 && c != 0) return true;
            if (GetWindowRect(h, out var r) && p.X >= r.Left && p.X < r.Right && p.Y >= r.Top && p.Y < r.Bottom) { found = h; return false; }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread();
    [DllImport("kernel32.dll")] static extern bool SetThreadPriority(IntPtr t, int p);
    public static void BackgroundIo() => SetThreadPriority(GetCurrentThread(), 0x10000);   // nhường ổ đĩa cho việc khác

    // ---- hook Win+E
    public delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern IntPtr SetWindowsHookEx(int id, HookProc cb, IntPtr mod, uint thread);
    [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string? name);
    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);

    // ---- copy
    public delegate uint CopyProgress(long total, long done, long streamSize, long streamDone, uint stream, uint reason, IntPtr src, IntPtr dst, IntPtr data);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool CopyFileEx(string src, string dst, CopyProgress? cb, IntPtr data, ref int cancel, uint flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool MoveFileEx(string src, string dst, uint flags);

    public static string Long(string p) => p.StartsWith(@"\\?\") ? p : p.StartsWith(@"\\") ? @"\\?\UNC\" + p[2..] : @"\\?\" + p;

    // ---- ổ HDD hay SSD
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sa, uint disp, uint flags, IntPtr tpl);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool DeviceIoControl(SafeFileHandle h, uint code, int[] inBuf, int inSize, byte[] outBuf, int outSize, out int ret, IntPtr ov);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct OPENAS { public string File; public string? Class; public int Flags; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHOpenWithDialog(IntPtr owner, ref OPENAS o);
    /// Bảng chọn app của Windows.
    public static void OpenWith(IntPtr owner, string file) { var o = new OPENAS { File = file, Flags = 1 | 4 }; int r = SHOpenWithDialog(owner, ref o); if (r < 0 && r != unchecked((int)0x800704C7)) throw new System.ComponentModel.Win32Exception(r); }

    static readonly Dictionary<char, bool> _hdd = new();
    static readonly Dictionary<char, int> _disk = new();
    /// Hai đường dẫn có nằm trên cùng 1 ổ cứng thật không (2 phân vùng của 1 HDD vẫn là cùng ổ).
    public static bool SameDisk(string a, string b)
    {
        int A = Disk(a), B = Disk(b); return A >= 0 && B >= 0 ? A == B : char.ToUpperInvariant(a[0]) == char.ToUpperInvariant(b[0]);
    }
    static int Disk(string p)
    {
        char c = char.ToUpperInvariant(p[0]);
        lock (_disk)
        {
            if (_disk.TryGetValue(c, out var v)) return v; v = -1;
            try { using var h = CreateFile(@"\\.\" + c + ":", 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero); var o = new byte[12]; if (!h.IsInvalid && DeviceIoControl(h, 0x2D1080, new int[1], 0, o, 12, out int n, IntPtr.Zero)) v = BitConverter.ToInt32(o, 4); } catch { }
            return _disk[c] = v;
        }
    }

    /// true = ổ đĩa quay (HDD): đọc/ghi song song nhiều file sẽ chậm đi.
    public static bool IsHdd(string path)
    {
        if (path.Length < 2 || path[1] != ':') return true;
        char c = char.ToUpperInvariant(path[0]);
        lock (_hdd)
        {
            if (_hdd.TryGetValue(c, out var v)) return v;
            bool hdd = true;
            try
            {
                using var h = CreateFile(@"\\.\" + c + ":", 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                var o = new byte[12];
                if (!h.IsInvalid && DeviceIoControl(h, 0x2D1400, new[] { 7, 0, 0 }, 12, o, 12, out int n, IntPtr.Zero) && n >= 9) hdd = o[8] != 0;
            }
            catch { }
            return _hdd[c] = hdd;
        }
    }

    // ---- thao tác file của Windows (Thùng rác, hỏi quyền Admin)
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct SHFILEOPSTRUCT
    {
        public IntPtr hwnd; public uint wFunc; public string pFrom; public string? pTo; public ushort fFlags;
        [MarshalAs(UnmanagedType.Bool)] public bool aborted; public IntPtr maps; public string? title;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref SHFILEOPSTRUCT op);

    public enum Op : uint { Move = 1, Copy = 2, Delete = 3 }

    /// Chạy trên luồng STA riêng. Trả về (mã lỗi, có bị huỷ không).
    public static Task<(int code, bool aborted)> ShellOp(IntPtr owner, Op op, IEnumerable<string> from, string? to, ushort flags)
    {
        var tcs = new TaskCompletionSource<(int, bool)>();
        var t = new Thread(() =>
        {
            try
            {
                var s = new SHFILEOPSTRUCT { hwnd = owner, wFunc = (uint)op, pFrom = string.Join('\0', from) + "\0", pTo = to == null ? null : to + "\0", fFlags = flags };
                int r = SHFileOperation(ref s);
                tcs.SetResult((r, s.aborted));
            }
            catch (Exception ex) { tcs.SetException(ex); }
        });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
        return tcs.Task;
    }

    // ---- shell item
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    public static extern int SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object? item);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern int SHParseDisplayName(string name, IntPtr pbc, out IntPtr pidl, uint sfgaoIn, out uint sfgaoOut);
    [DllImport("shell32.dll")]
    static extern int SHCreateShellItemArrayFromIDLists(uint n, IntPtr[] pidls, [MarshalAs(UnmanagedType.Interface)] out IShellItemArray? arr);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll")] static extern bool DestroyMenu(IntPtr h);
    [DllImport("user32.dll")] static extern int TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y, IntPtr hwnd, IntPtr tpm);

    static Guid _iidMenu = new("000214e4-0000-0000-c000-000000000046");
    static Guid _bhidUi = new("3981e225-f559-11d3-8e3a-00c04f6837d5"), _bhidView = new("3981e226-f559-11d3-8e3a-00c04f6837d5");

    public static IContextMenu2? Menu2; public static IContextMenu3? Menu3;

    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, System.Text.StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    /// Cho bài test: tên các bảng Windows mà chính app này đang mở, rồi đóng lại.
    public static string[] TestDialogs()
    {
        var o = new List<string>();
        EnumWindows((h, _) =>
        {
            GetWindowThreadProcessId(h, out var pid); var s = new System.Text.StringBuilder(256);
            if (pid != Environment.ProcessId || !IsWindowVisible(h) || GetClassName(h, s, 256) == 0 || s.ToString() != "#32770") return true;
            s.Clear(); GetWindowText(h, s, 256); o.Add(s.ToString()); PostMessage(h, 0x10, 0, 0); return true;
        }, 0);
        return o.ToArray();
    }

    static Guid _bhidData = new("b8c0bd9f-ed24-455c-83e6-d5390c4fe8c4"), _iidData = new("0000010e-0000-0000-c000-000000000046");
    [DllImport("shell32.dll")] static extern int SHMultiFileProperties(IntPtr data, uint flags);

    /// Mở bảng Properties của Windows cho file, thư mục, ổ đĩa. Chọn nhiều mục thì ra 1 bảng chung.
    public static bool Properties(IntPtr hwnd, string[] paths)
    {
        var pidls = new List<IntPtr>(); IntPtr p = IntPtr.Zero, va = IntPtr.Zero, vw = IntPtr.Zero; object? com = null; var menu = CreatePopupMenu();
        try
        {
            foreach (var f in paths) if (SHParseDisplayName(f, IntPtr.Zero, out var id, 0, out _) == 0) pidls.Add(id);
            if (pidls.Count == 0 || SHCreateShellItemArrayFromIDLists((uint)pidls.Count, pidls.ToArray(), out var arr) != 0 || arr == null) return false;
            int hr = arr.BindToHandler(IntPtr.Zero, ref _bhidUi, ref _iidMenu, out p);
            if (hr == 0)
            {
                com = Marshal.GetObjectForIUnknown(p); var cm = (IContextMenu)com;
                cm.QueryContextMenu(menu, 0, 1, 0x7FFF, 0);
                va = Marshal.StringToHGlobalAnsi("properties"); vw = Marshal.StringToHGlobalUni("properties");
                var ci = new CMINVOKECOMMANDINFOEX { cbSize = Marshal.SizeOf<CMINVOKECOMMANDINFOEX>(), fMask = 0x4000, hwnd = hwnd, nShow = 1, lpVerb = va, lpVerbW = vw };
                hr = cm.InvokeCommand(ref ci);
            }
            if (hr < 0 && paths.Length > 1)
            {
                // các file nằm ở nhiều thư mục khác nhau (kết quả tìm kiếm)
                IntPtr dat = IntPtr.Zero;
                try { if ((hr = arr.BindToHandler(IntPtr.Zero, ref _bhidData, ref _iidData, out dat)) == 0) hr = SHMultiFileProperties(dat, 0); }
                finally { if (dat != IntPtr.Zero) Marshal.Release(dat); }
            }
            if (hr < 0) Log.Write($"Properties 0x{hr:X8}");
            return hr >= 0;
        }
        catch (Exception ex) { Log.Write("Properties: " + ex.Message); return false; }
        finally
        {
            DestroyMenu(menu); Marshal.FreeHGlobal(va); Marshal.FreeHGlobal(vw);
            if (com != null) Marshal.FinalReleaseComObject(com);
            if (p != IntPtr.Zero) Marshal.Release(p);
            foreach (var i in pidls) Marshal.FreeCoTaskMem(i);
        }
    }

    /// Hiện menu chuột phải gốc của Windows cho các file, hoặc cho nền thư mục nếu không chọn file nào.
    public static void ShellMenu(IntPtr hwnd, string[] paths, string dir, Point at, bool extended)
    {
        var pidls = new List<IntPtr>(); IntPtr p = IntPtr.Zero; object? com = null;
        var menu = CreatePopupMenu();
        try
        {
            if (paths.Length > 0)
            {
                foreach (var f in paths) if (SHParseDisplayName(f, IntPtr.Zero, out var id, 0, out _) == 0) pidls.Add(id);
                if (pidls.Count == 0 || SHCreateShellItemArrayFromIDLists((uint)pidls.Count, pidls.ToArray(), out var arr) != 0 || arr == null) return;
                if (arr.BindToHandler(IntPtr.Zero, ref _bhidUi, ref _iidMenu, out p) != 0) return;
            }
            else
            {
                var iid = typeof(IShellItem).GUID;
                if (SHCreateItemFromParsingName(dir, IntPtr.Zero, ref iid, out var it) != 0 || it == null) return;
                if (((IShellItem)it).BindToHandler(IntPtr.Zero, ref _bhidView, ref _iidMenu, out p) != 0) return;
            }
            com = Marshal.GetObjectForIUnknown(p);
            var cm = (IContextMenu)com;
            cm.QueryContextMenu(menu, 0, 1, 0x7FFF, (uint)(extended ? 0x100 : 0));
            Menu3 = com as IContextMenu3; Menu2 = com as IContextMenu2;
            int id2 = TrackPopupMenuEx(menu, 0x100 | 0x2, at.X, at.Y, hwnd, IntPtr.Zero);
            if (id2 > 0)
            {
                var d = Marshal.StringToHGlobalUni(dir); var da = Marshal.StringToHGlobalAnsi(dir);
                var ci = new CMINVOKECOMMANDINFOEX
                {
                    cbSize = Marshal.SizeOf<CMINVOKECOMMANDINFOEX>(), fMask = 0x4000 | 0x20000000, hwnd = hwnd, nShow = 1,
                    lpVerb = (IntPtr)(id2 - 1), lpVerbW = (IntPtr)(id2 - 1), lpDirectory = da, lpDirectoryW = d, ptInvoke = at
                };
                int hr = cm.InvokeCommand(ref ci);
                if (hr < 0) Log.Write($"ShellMenu invoke 0x{hr:X8}");
                Marshal.FreeHGlobal(d); Marshal.FreeHGlobal(da);
            }
        }
        catch (Exception ex) { Log.Write("ShellMenu: " + ex.Message); }
        finally
        {
            Menu2 = null; Menu3 = null; DestroyMenu(menu);
            if (com != null) Marshal.FinalReleaseComObject(com);
            if (p != IntPtr.Zero) Marshal.Release(p);
            foreach (var i in pidls) Marshal.FreeCoTaskMem(i);
        }
    }
}

public static class Log
{
    static readonly object Gate = new();
    public static string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Guard.Dev ? "MStackDevData" : "MStackData");
    public static void Write(string line)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Dir);
                var f = Path.Combine(Dir, "log.txt");
                if (File.Exists(f) && new FileInfo(f).Length > 512 * 1024) File.Delete(f);
                File.AppendAllText(f, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}{Environment.NewLine}");
            }
        }
        catch { }
    }
}
