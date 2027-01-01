using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace MStack;

/* App khác nhờ "mở thư mục và chọn file này". Có 2 kiểu:
   1. Gọi SHOpenFolderAndSelectItems (Chrome, Electron, M View…): Windows mở thư mục bằng app mặc định, rồi tìm cửa sổ đang mở thư mục đó trong danh sách ShellWindows để nhờ chọn file.
      Vì vậy mỗi lần được nhờ mở thư mục, M Stack ghi tên vào danh sách đó vài giây để nhận file cần chọn. Không ghi thì app kia phải chờ 20 giây rồi bỏ cuộc.
   2. Chạy "explorer.exe /select,<file>": Explorer luôn tự mở cửa sổ của nó. Cửa sổ Explorer vừa hiện mà đã có file chọn sẵn thì đóng lại, mở chỗ đó trong M Stack. */
public static class Reveal
{
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHParseDisplayName(string name, IntPtr bc, out IntPtr pidl, uint sfgao, out uint got);
    [DllImport("shell32.dll")] static extern IntPtr ILCombine(IntPtr a, IntPtr b);
    [DllImport("shell32.dll")] static extern uint ILGetSize(IntPtr pidl);
    [DllImport("shell32.dll")] static extern void ILFree(IntPtr pidl);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHGetNameFromIDList(IntPtr pidl, uint sigdn, [MarshalAs(UnmanagedType.LPWStr)] out string name);

    [DllImport("kernel32.dll")] static extern int GetCurrentThreadId();

    static IShellWindows? _list; static int _cookie, _pending; static View? _view; static int _turn;

    /// Gọi trên luồng giao diện, ngay sau khi được nhờ mở thư mục.
    public static async void Expect(string dir, IntPtr hwnd)
    {
        int my = ++_turn;
        try
        {
            var pidl = await Task.Run(() => Directory.Exists(dir) && SHParseDisplayName(dir, IntPtr.Zero, out var p, 0, out _) == 0 ? p : IntPtr.Zero);
            if (pidl == IntPtr.Zero) return;
            if (my != _turn) { ILFree(pidl); return; }
            Drop();
            var loc = new byte[ILGetSize(pidl)]; Marshal.Copy(pidl, loc, 0, loc.Length);
            _view = new View(pidl, hwnd);
            _list ??= (IShellWindows)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39"))!)!;
            object v = loc, none = null!;   // đúng thứ tự Windows chờ: báo sắp mở, rồi báo đã mở
            _list.RegisterPending(GetCurrentThreadId(), ref v, ref none, 1, out _pending);
            _list.Register(_view, (int)hwnd, 1, out _cookie); _list.OnNavigate(_cookie, ref v);
            await Task.Delay(8000);
        }
        catch (Exception ex) { Log.Write("Reveal: " + ex.Message); _list = null; }
        if (my == _turn) Drop();
    }
    static void Drop()
    {
        if (_cookie != 0) try { _list?.Revoke(_cookie); } catch (Exception ex) { Log.Write("Reveal: " + ex.Message); }
        if (_pending != 0 && _pending != _cookie) try { _list?.Revoke(_pending); } catch { }   // thường đã thành chính số trên
        _cookie = _pending = 0; _view?.Free(); _view = null;
    }

    /// Một cửa sổ "giống Explorer" vừa đủ để Windows nhờ chọn file.
    [ComVisible(true), ClassInterface(ClassInterfaceType.AutoDispatch)]
    public sealed class View : IWebBrowserApp, IServiceProvider, IShellBrowser, IShellView, IFolderView
    {
        IntPtr _dir; readonly IntPtr _hwnd; readonly List<string> _got = new(); bool _due;
        internal View(IntPtr dir, IntPtr hwnd) { _dir = dir; _hwnd = hwnd; }
        internal void Free() { lock (_got) { if (_dir != IntPtr.Zero) ILFree(_dir); _dir = IntPtr.Zero; } }
        /// Windows gọi vào từ luồng khác, nên chỉ đọc đường dẫn ở đây rồi chuyển về luồng giao diện.
        void Add(IntPtr child, bool clear)
        {
            string p;
            lock (_got)
            {
                if (child == IntPtr.Zero || _dir == IntPtr.Zero) return;
                var full = ILCombine(_dir, child); if (full == IntPtr.Zero) return;
                try { if (SHGetNameFromIDList(full, 0x80058000, out p) != 0) return; } finally { ILFree(full); }
            }
            App.Ui.Post(_ =>
            {
                if (clear) _got.Clear(); _got.Add(p); if (_due) return;
                _due = true; App.Later(60, () => { _due = false; var a = _got.ToArray(); _got.Clear(); App.Select(a, _hwnd); });   // gom các file được nhờ chọn cùng lúc
            }, null);
        }
        const int No = unchecked((int)0x80004001), NoFace = unchecked((int)0x80004002);

        int IServiceProvider.QueryService(ref Guid service, ref Guid riid, out IntPtr o)
        {
            var me = Marshal.GetIUnknownForObject(this); try { return Marshal.QueryInterface(me, in riid, out o); } finally { Marshal.Release(me); }
        }

        // Windows chỉ cần có mặt giao diện này, hầu hết không được gọi tới
        int IWebBrowserApp.GoBack() => No;
        int IWebBrowserApp.GoForward() => No;
        int IWebBrowserApp.GoHome() => No;
        int IWebBrowserApp.GoSearch() => No;
        int IWebBrowserApp.Navigate(IntPtr url, IntPtr a, IntPtr b, IntPtr c, IntPtr d) => No;
        int IWebBrowserApp.Refresh() => 0;
        int IWebBrowserApp.Refresh2(IntPtr l) => 0;
        int IWebBrowserApp.Stop() => 0;
        int IWebBrowserApp.get_Application(out object o) { o = this; return 0; }
        int IWebBrowserApp.get_Parent(out object o) { o = this; return 0; }
        int IWebBrowserApp.get_Container(out object o) { o = this; return 0; }
        int IWebBrowserApp.get_Document(out object o) { o = this; return 0; }
        int IWebBrowserApp.get_TopLevelContainer(out short v) { v = -1; return 0; }
        int IWebBrowserApp.get_Type(out string s) { s = "M Stack"; return 0; }
        int IWebBrowserApp.get_Left(out int v) { v = 0; return 0; }
        int IWebBrowserApp.put_Left(int v) => No;
        int IWebBrowserApp.get_Top(out int v) { v = 0; return 0; }
        int IWebBrowserApp.put_Top(int v) => No;
        int IWebBrowserApp.get_Width(out int v) { v = 0; return 0; }
        int IWebBrowserApp.put_Width(int v) => No;
        int IWebBrowserApp.get_Height(out int v) { v = 0; return 0; }
        int IWebBrowserApp.put_Height(int v) => No;
        int IWebBrowserApp.get_LocationName(out string s) { s = ""; return 0; }
        int IWebBrowserApp.get_LocationURL(out string s) { s = ""; return 0; }
        int IWebBrowserApp.get_Busy(out short v) { v = 0; return 0; }
        int IWebBrowserApp.Quit() => No;
        int IWebBrowserApp.ClientToWindow(IntPtr w, IntPtr h) => 0;
        int IWebBrowserApp.PutProperty(IntPtr n, object v) => No;
        int IWebBrowserApp.GetProperty(IntPtr n, IntPtr v) => No;
        int IWebBrowserApp.get_Name(out string s) { s = "M Stack"; return 0; }
        int IWebBrowserApp.get_HWND(out IntPtr h) { h = _hwnd; return 0; }
        int IWebBrowserApp.get_FullName(out string s) { s = Application.ExecutablePath; return 0; }
        int IWebBrowserApp.get_Path(out string s) { s = Application.StartupPath; return 0; }
        int IWebBrowserApp.get_Visible(out short v) { v = -1; return 0; }
        int IWebBrowserApp.put_Visible(short v) => No;
        int IWebBrowserApp.get_StatusBar(out short v) { v = 0; return 0; }
        int IWebBrowserApp.put_StatusBar(short v) => No;
        int IWebBrowserApp.get_StatusText(out string s) { s = ""; return 0; }
        int IWebBrowserApp.put_StatusText(IntPtr s) => No;
        int IWebBrowserApp.get_ToolBar(out int v) { v = 0; return 0; }
        int IWebBrowserApp.put_ToolBar(int v) => No;
        int IWebBrowserApp.get_MenuBar(out short v) { v = 0; return 0; }
        int IWebBrowserApp.put_MenuBar(short v) => No;
        int IWebBrowserApp.get_FullScreen(out short v) { v = 0; return 0; }
        int IWebBrowserApp.put_FullScreen(short v) => No;

        int IShellBrowser.GetWindow(out IntPtr h) { h = _hwnd; return 0; }
        int IShellBrowser.ContextSensitiveHelp(bool f) => No;
        int IShellBrowser.InsertMenusSB(IntPtr m, IntPtr w) => No;
        int IShellBrowser.SetMenuSB(IntPtr m, IntPtr r, IntPtr h) => No;
        int IShellBrowser.RemoveMenusSB(IntPtr m) => No;
        int IShellBrowser.SetStatusTextSB(IntPtr s) => No;
        int IShellBrowser.EnableModelessSB(bool f) => No;
        int IShellBrowser.TranslateAcceleratorSB(IntPtr m, ushort id) => No;
        int IShellBrowser.BrowseObject(IntPtr pidl, uint f) => No;
        int IShellBrowser.GetViewStateStream(uint mode, out IntPtr s) { s = IntPtr.Zero; return No; }
        int IShellBrowser.GetControlWindow(uint id, out IntPtr h) { h = IntPtr.Zero; return No; }
        int IShellBrowser.SendControlMsg(uint id, uint msg, IntPtr w, IntPtr l, out IntPtr r) { r = IntPtr.Zero; return No; }
        int IShellBrowser.QueryActiveShellView(out IShellView? v) { v = this; return 0; }
        int IShellBrowser.OnViewWindowActive(IntPtr v) => No;
        int IShellBrowser.SetToolbarItems(IntPtr b, uint n, uint f) => No;

        int IShellView.GetWindow(out IntPtr h) { h = _hwnd; return 0; }
        int IShellView.ContextSensitiveHelp(bool f) => No;
        int IShellView.TranslateAccelerator(IntPtr m) => No;
        int IShellView.EnableModeless(bool f) => No;
        int IShellView.UIActivate(uint s) => 0;
        int IShellView.Refresh() => 0;
        int IShellView.CreateViewWindow(IntPtr prev, IntPtr fs, IntPtr sb, IntPtr rc, out IntPtr h) { h = IntPtr.Zero; return No; }
        int IShellView.DestroyViewWindow() => No;
        int IShellView.GetCurrentInfo(IntPtr fs) => No;
        int IShellView.AddPropertySheetPages(uint r, IntPtr f, IntPtr l) => No;
        int IShellView.SaveViewState() => No;
        int IShellView.SelectItem(IntPtr child, uint flags) { if ((flags & 1) != 0) Add(child, (flags & 4) != 0); return 0; }   // 1 = chọn, 4 = bỏ chọn cái khác
        int IShellView.GetItemObject(uint item, ref Guid riid, out IntPtr o) { o = IntPtr.Zero; return NoFace; }

        int IFolderView.GetCurrentViewMode(out uint m) { m = 1; return 0; }
        int IFolderView.SetCurrentViewMode(uint m) => No;
        int IFolderView.GetFolder(ref Guid riid, out IntPtr o) { o = IntPtr.Zero; return NoFace; }
        int IFolderView.Item(int i, out IntPtr pidl) { pidl = IntPtr.Zero; return No; }
        int IFolderView.ItemCount(uint f, out int n) { n = 0; return No; }
        int IFolderView.Items(uint f, ref Guid riid, out IntPtr o) { o = IntPtr.Zero; return No; }
        int IFolderView.GetSelectionMarkedItem(out int i) { i = -1; return No; }
        int IFolderView.GetFocusedItem(out int i) { i = -1; return No; }
        int IFolderView.GetItemPosition(IntPtr pidl, out long pt) { pt = 0; return No; }
        int IFolderView.GetSpacing(IntPtr pt) => No;
        int IFolderView.GetDefaultSpacing(out long pt) { pt = 0; return No; }
        int IFolderView.GetAutoArrange() => No;
        int IFolderView.SelectItem(int i, uint f) => No;
        int IFolderView.SelectAndPositionItems(uint n, IntPtr list, IntPtr pts, uint flags)
        {

            for (int i = 0; i < n; i++) Add(Marshal.ReadIntPtr(list, i * IntPtr.Size), i == 0 && (flags & 4) != 0);
            return 0;
        }
    }

    // ---- kiểu 2
    delegate void WinEvent(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEvent cb, uint pid, uint thread, uint flags);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, char[] s, int n);
    static IntPtr _hook; static readonly WinEvent _cb = Shown; static readonly HashSet<IntPtr> _busy = new();

    public static void Watch(bool on)
    {
        if (on == (_hook != IntPtr.Zero)) return;
        if (on) _hook = SetWinEventHook(0x8002, 0x8002, IntPtr.Zero, _cb, 0, 0, 2); else { UnhookWinEvent(_hook); _hook = IntPtr.Zero; }
    }
    static void Shown(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time)
    {
        if (obj != 0 || child != 0 || h == IntPtr.Zero) return;
        var s = new char[32]; int n = GetClassName(h, s, 32); if (new string(s, 0, n) != "CabinetWClass") return;
        if (!(Integration.Mine || App.TestScript != null) || !_busy.Add(h)) return;
        var t = new Thread(() =>
        {
            string[]? got = null; try { got = Peek(h); } catch (Exception ex) { Log.Write("Reveal /select: " + ex.Message); }
            App.Ui.Post(_ => { App.Later(3000, () => _busy.Remove(h)); if (got != null) { App.OpenExternal(Path.GetDirectoryName(got[0])!); App.Select(got, IntPtr.Zero); } }, null);
        }) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    /// File chọn sẵn trong cửa sổ Explorer vừa mở; có thì đóng cửa sổ đó. Người dùng tự mở Explorer thì không có gì được chọn: để yên.
    static string[]? Peek(IntPtr h)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
        for (var until = Environment.TickCount64 + 1500; Environment.TickCount64 < until; Thread.Sleep(30))
            foreach (object? o in shell.Windows())
                try
                {
                    dynamic? w = o; if (w is null || (long)w.HWND != (long)h) continue;
                    var l = new List<string>(); foreach (dynamic? i in w.Document.SelectedItems()) if (i?.Path is string { Length: > 3 } p && Path.IsPathFullyQualified(p) && Path.Exists(p)) l.Add(p);
                    if (l.Count > 0) { w.Quit(); return l.ToArray(); }
                }
                catch (Exception ex) when (ex is COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException) { }   // cửa sổ chưa dựng xong
        return null;
    }

#if DEBUG
    [DllImport("shell32.dll")] static extern int SHOpenFolderAndSelectItems(IntPtr dir, uint n, IntPtr[] items, uint flags);
    [DllImport("shell32.dll")] static extern IntPtr ILFindLastID(IntPtr pidl);
    /// Giả làm app khác nhờ chọn file (gọi sau Expect nên Windows không phải mở app mặc định).
    public static Task<int> Ask(string dir, string[] files)
    {
        var r = new TaskCompletionSource<int>();
        var t = new Thread(() =>
        {
            SHParseDisplayName(dir, IntPtr.Zero, out var d, 0, out _); var a = files.Select(f => { SHParseDisplayName(f, IntPtr.Zero, out var p, 0, out _); return ILFindLastID(p); }).ToArray();
            r.SetResult(SHOpenFolderAndSelectItems(d, (uint)a.Length, a, 0));
        }) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA); t.Start(); return r.Task;
    }
#endif
}

[ComImport, Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
public interface IShellWindows
{
    int Count { get; }
    [return: MarshalAs(UnmanagedType.IDispatch)] object Item(object index);
    [return: MarshalAs(UnmanagedType.IUnknown)] object NewEnum();
    void Register([MarshalAs(UnmanagedType.IDispatch)] object window, int hwnd, int kind, out int cookie);
    void RegisterPending(int thread, ref object loc, ref object root, int kind, out int cookie);
    void Revoke(int cookie);
    void OnNavigate(int cookie, ref object loc);
}
[ComImport, Guid("6d5140c1-7436-11ce-8034-00aa006009fa"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IServiceProvider { [PreserveSig] int QueryService(ref Guid service, ref Guid riid, out IntPtr o); }
[ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IShellBrowser
{
    [PreserveSig] int GetWindow(out IntPtr h);
    [PreserveSig] int ContextSensitiveHelp(bool f);
    [PreserveSig] int InsertMenusSB(IntPtr m, IntPtr w);
    [PreserveSig] int SetMenuSB(IntPtr m, IntPtr r, IntPtr h);
    [PreserveSig] int RemoveMenusSB(IntPtr m);
    [PreserveSig] int SetStatusTextSB(IntPtr s);
    [PreserveSig] int EnableModelessSB(bool f);
    [PreserveSig] int TranslateAcceleratorSB(IntPtr m, ushort id);
    [PreserveSig] int BrowseObject(IntPtr pidl, uint f);
    [PreserveSig] int GetViewStateStream(uint mode, out IntPtr s);
    [PreserveSig] int GetControlWindow(uint id, out IntPtr h);
    [PreserveSig] int SendControlMsg(uint id, uint msg, IntPtr w, IntPtr l, out IntPtr r);
    [PreserveSig] int QueryActiveShellView(out IShellView? v);
    [PreserveSig] int OnViewWindowActive(IntPtr v);
    [PreserveSig] int SetToolbarItems(IntPtr b, uint n, uint f);
}
[ComImport, Guid("000214E3-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IShellView
{
    [PreserveSig] int GetWindow(out IntPtr h);
    [PreserveSig] int ContextSensitiveHelp(bool f);
    [PreserveSig] int TranslateAccelerator(IntPtr m);
    [PreserveSig] int EnableModeless(bool f);
    [PreserveSig] int UIActivate(uint s);
    [PreserveSig] int Refresh();
    [PreserveSig] int CreateViewWindow(IntPtr prev, IntPtr fs, IntPtr sb, IntPtr rc, out IntPtr h);
    [PreserveSig] int DestroyViewWindow();
    [PreserveSig] int GetCurrentInfo(IntPtr fs);
    [PreserveSig] int AddPropertySheetPages(uint r, IntPtr f, IntPtr l);
    [PreserveSig] int SaveViewState();
    [PreserveSig] int SelectItem(IntPtr child, uint flags);
    [PreserveSig] int GetItemObject(uint item, ref Guid riid, out IntPtr o);
}
[ComImport, Guid("cde725b0-ccc9-4519-917e-325d72fab4ce"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IFolderView
{
    [PreserveSig] int GetCurrentViewMode(out uint m);
    [PreserveSig] int SetCurrentViewMode(uint m);
    [PreserveSig] int GetFolder(ref Guid riid, out IntPtr o);
    [PreserveSig] int Item(int i, out IntPtr pidl);
    [PreserveSig] int ItemCount(uint f, out int n);
    [PreserveSig] int Items(uint f, ref Guid riid, out IntPtr o);
    [PreserveSig] int GetSelectionMarkedItem(out int i);
    [PreserveSig] int GetFocusedItem(out int i);
    [PreserveSig] int GetItemPosition(IntPtr pidl, out long pt);
    [PreserveSig] int GetSpacing(IntPtr pt);
    [PreserveSig] int GetDefaultSpacing(out long pt);
    [PreserveSig] int GetAutoArrange();
    [PreserveSig] int SelectItem(int i, uint f);
    [PreserveSig] int SelectAndPositionItems(uint n, IntPtr list, IntPtr pts, uint flags);
}
[ComImport, Guid("0002DF05-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
public interface IWebBrowserApp   // giữ đúng thứ tự
{
    [PreserveSig] int GoBack();
    [PreserveSig] int GoForward();
    [PreserveSig] int GoHome();
    [PreserveSig] int GoSearch();
    [PreserveSig] int Navigate(IntPtr url, IntPtr a, IntPtr b, IntPtr c, IntPtr d);
    [PreserveSig] int Refresh();
    [PreserveSig] int Refresh2(IntPtr l);
    [PreserveSig] int Stop();
    [PreserveSig] int get_Application([MarshalAs(UnmanagedType.IDispatch)] out object o);
    [PreserveSig] int get_Parent([MarshalAs(UnmanagedType.IDispatch)] out object o);
    [PreserveSig] int get_Container([MarshalAs(UnmanagedType.IDispatch)] out object o);
    [PreserveSig] int get_Document([MarshalAs(UnmanagedType.IDispatch)] out object o);
    [PreserveSig] int get_TopLevelContainer(out short v);
    [PreserveSig] int get_Type([MarshalAs(UnmanagedType.BStr)] out string s);
    [PreserveSig] int get_Left(out int v);
    [PreserveSig] int put_Left(int v);
    [PreserveSig] int get_Top(out int v);
    [PreserveSig] int put_Top(int v);
    [PreserveSig] int get_Width(out int v);
    [PreserveSig] int put_Width(int v);
    [PreserveSig] int get_Height(out int v);
    [PreserveSig] int put_Height(int v);
    [PreserveSig] int get_LocationName([MarshalAs(UnmanagedType.BStr)] out string s);
    [PreserveSig] int get_LocationURL([MarshalAs(UnmanagedType.BStr)] out string s);
    [PreserveSig] int get_Busy(out short v);
    [PreserveSig] int Quit();
    [PreserveSig] int ClientToWindow(IntPtr w, IntPtr h);
    [PreserveSig] int PutProperty(IntPtr n, [MarshalAs(UnmanagedType.Struct)] object v);
    [PreserveSig] int GetProperty(IntPtr n, IntPtr v);
    [PreserveSig] int get_Name([MarshalAs(UnmanagedType.BStr)] out string s);
    [PreserveSig] int get_HWND(out IntPtr h);
    [PreserveSig] int get_FullName([MarshalAs(UnmanagedType.BStr)] out string s);
    [PreserveSig] int get_Path([MarshalAs(UnmanagedType.BStr)] out string s);
    [PreserveSig] int get_Visible(out short v);
    [PreserveSig] int put_Visible(short v);
    [PreserveSig] int get_StatusBar(out short v);
    [PreserveSig] int put_StatusBar(short v);
    [PreserveSig] int get_StatusText([MarshalAs(UnmanagedType.BStr)] out string s);
    [PreserveSig] int put_StatusText(IntPtr s);
    [PreserveSig] int get_ToolBar(out int v);
    [PreserveSig] int put_ToolBar(int v);
    [PreserveSig] int get_MenuBar(out short v);
    [PreserveSig] int put_MenuBar(short v);
    [PreserveSig] int get_FullScreen(out short v);
    [PreserveSig] int put_FullScreen(short v);
}
