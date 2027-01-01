using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace MStack;

/// Cửa sổ chính: khung Windows + giao diện web. Mọi thao tác file do C# làm, giao diện chỉ gửi yêu cầu.
public sealed class MainForm : Form
{
    static Color Chrome => App.Dark ? Color.FromArgb(0x1F, 0x21, 0x26) : Color.FromArgb(0xE4, 0xE7, 0xEC);
    readonly WebView2 _web = new() { Dock = DockStyle.Fill, DefaultBackgroundColor = Chrome };
    bool _spare, _ready, _begun;
    public bool Ready => _ready;
    public bool RealClose;
    JsonNode? _tabs; string? _open;
    FileSystemWatcher? _watch; System.Windows.Forms.Timer? _watchTimer;
    RectangleF _strip;
    static readonly JsonSerializerOptions J = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public MainForm(bool spare)
    {
        _spare = spare; Text = Guard.Title; BackColor = Chrome; MinimumSize = new Size(620, 400); StartPosition = FormStartPosition.Manual;
        if (App.AppIcon is { } ic) Icon = ic;
        Bounds = new Rectangle(-32000, -32000, App.Settings.W, App.Settings.H);
        Controls.Add(_web);
    }

    /// Dựng giao diện sẵn khi còn ẩn.
    public void Prewarm() { _ = Handle; _ = _web.Handle; _ = InitWeb(); }

    /// Đưa cửa sổ vào dùng. tabs = null: mở lại các tab lần trước.
    public void Begin(JsonNode? tabs, string? open, Rectangle? at = null)
    {
        Text = Guard.Title; _spare = false; _begun = true; _tabs = tabs; _open = open;
        if (at != null) Bounds = at.Value; else Place();
        App.Windows.Add(this);
        Prewarm();
        Show(); if (at == null && App.Settings.Max && App.TestScript == null) WindowState = FormWindowState.Maximized;
        BringUp();
        if (_ready) SendInit();
    }

    void SendInit() => Post(new { type = "init", tabs = _tabs, open = _open, ui = App.Settings.Ui, max = WindowState == FormWindowState.Maximized });

    void Place()
    {
        if (App.TestScript != null) { Bounds = new Rectangle(-20000, 0, 1440, 860); return; }
        var s = App.Settings; var r = new Rectangle(s.X, s.Y, Math.Max(s.W, 620), Math.Max(s.H, 400));
        if (App.Current is { } c && c.WindowState == FormWindowState.Normal) r = new Rectangle(c.Left + 28, c.Top + 28, c.Width, c.Height);
        if (s.X == int.MinValue || !Screen.AllScreens.Any(x => x.WorkingArea.IntersectsWith(new Rectangle(r.X + 40, r.Y, r.Width - 80, 40))))
        {
            var a = Screen.FromPoint(Cursor.Position).WorkingArea; r.Width = Math.Min(r.Width, a.Width); r.Height = Math.Min(r.Height, a.Height);
            r.X = a.X + (a.Width - r.Width) / 2; r.Y = a.Y + (a.Height - r.Height) / 2;
        }
        Bounds = r;
    }

    public void BringUp()
    {
        if (App.TestScript != null) return;
        if (WindowState == FormWindowState.Minimized) Native.ShowWindow(Handle, 9);
        Native.SetForegroundWindow(Handle); Activate(); _web.Focus();
    }
    public void ApplyTheme() { BackColor = Chrome; _web.DefaultBackgroundColor = Chrome; }
    protected override bool ShowWithoutActivation => App.TestScript != null;
    protected override void OnActivated(EventArgs e) { base.OnActivated(e); if (App.Windows.Remove(this)) App.Windows.Add(this); if (_ready) _web.Focus(); }
    protected override void SetVisibleCore(bool v) => base.SetVisibleCore(v && !_spare);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x1 | 0x2 | 0x4 | 0x10 | 0x20);   // tính lại khung để bỏ thanh tiêu đề
    }

    protected override void WndProc(ref Message m)
    {
        // Giữ viền kéo giãn của Windows, bỏ thanh tiêu đề phía trên
        if (m.Msg == 0x83 && m.WParam != IntPtr.Zero)
        {
            int top = Marshal.PtrToStructure<RECT>(m.LParam).Top; base.WndProc(ref m); var r = Marshal.PtrToStructure<RECT>(m.LParam);
            r.Top = top + (Native.IsZoomed(Handle) ? Native.GetSystemMetricsForDpi(33, (uint)DeviceDpi) + Native.GetSystemMetricsForDpi(92, (uint)DeviceDpi) : 0);
            Marshal.StructureToPtr(r, m.LParam, false); m.Result = IntPtr.Zero; return;
        }
        // Menu gốc của Windows cần cửa sổ chuyển tiếp các thông điệp vẽ / đo menu con
        if (m.Msg is 0x117 or 0x2B or 0x2C or 0x120)
        {
            if (Native.Menu3 != null && Native.Menu3.HandleMenuMsg2((uint)m.Msg, m.WParam, m.LParam, out var res) == 0) { m.Result = res; return; }
            if (Native.Menu2 != null && Native.Menu2.HandleMenuMsg((uint)m.Msg, m.WParam, m.LParam) == 0) { m.Result = IntPtr.Zero; return; }
        }
        base.WndProc(ref m);
        if (m.Msg == 0x219 && _ready && (int)m.WParam is 0x8000 or 0x8004) App.Later(900, () => Post(new { type = "drives" }));   // cắm / rút ổ
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); if (_ready) Post(new { type = "window", max = WindowState == FormWindowState.Maximized }); }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_spare && App.TestScript == null)
        {
            var s = App.Settings; var b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            if (b.Width > 200 && b.X > -30000) { s.X = b.X; s.Y = b.Y; s.W = b.Width; s.H = b.Height; }
            if (WindowState != FormWindowState.Minimized) s.Max = WindowState == FormWindowState.Maximized;
            s.Save();
        }
        bool last = App.Windows.Count <= 1;
        if (last && !RealClose && !App.Settings.Background && e.CloseReason == CloseReason.UserClosing && App.TestScript == null)
        {
            if (Jobs.Busy) { Toast("Still copying / moving. Wait or cancel before closing"); e.Cancel = true; return; }
            if (!Guard.MayQuit(this)) { e.Cancel = true; return; }
            BeginInvoke(() => App.Quit(false));
        }
        base.OnFormClosing(e);
    }
    protected override void OnFormClosed(FormClosedEventArgs e) { _watch?.Dispose(); _watchTimer?.Dispose(); App.Windows.Remove(this); base.OnFormClosed(e); }

    // ------------------------------------------------------------ giao diện web
    Task? _init;
    Task InitWeb() => _init ??= InitWebCore();
    async Task InitWebCore()
    {
        try
        {
            await _web.EnsureCoreWebView2Async(await App.WebEnv());
            var c = _web.CoreWebView2; var s = c.Settings;
            s.AreDefaultContextMenusEnabled = false; s.IsStatusBarEnabled = false; s.IsZoomControlEnabled = false; s.AreBrowserAcceleratorKeysEnabled = false;
            s.IsNonClientRegionSupportEnabled = true; s.IsSwipeNavigationEnabled = false; s.AreDevToolsEnabled = false; s.IsGeneralAutofillEnabled = false;
            c.SetVirtualHostNameToFolderMapping("app.mstack", Path.Combine(AppContext.BaseDirectory, "wwwroot"), CoreWebView2HostResourceAccessKind.DenyCors);
            foreach (var d in DriveInfo.GetDrives()) if (d.DriveType != DriveType.NoRootDirectory) try { c.SetVirtualHostNameToFolderMapping(char.ToLower(d.Name[0]) + ".drive.mstack", d.Name, CoreWebView2HostResourceAccessKind.DenyCors); } catch { }
            c.AddWebResourceRequestedFilter("https://img.mstack/*", CoreWebView2WebResourceContext.All);
            c.WebResourceRequested += OnImage;
            c.WebMessageReceived += OnMessage;
            c.NewWindowRequested += (_, a) => a.Handled = true;
            c.NavigationStarting += (_, a) => { if (!a.Uri.StartsWith("https://app.mstack/")) a.Cancel = true; };
            c.ProcessFailed += (_, a) => { Log.Write("WebView: " + a.ProcessFailedKind); if (a.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited) BeginInvoke(() => { _ready = false; c.Reload(); }); };
            c.Navigate("https://app.mstack/index.html" + (App.Dark ? "" : "?light"));
        }
        catch (Exception ex)
        {
            Log.Write("InitWeb: " + ex);
            if (!_spare) MessageBox.Show("Couldn't open the interface (Microsoft Edge WebView2).\n\n" + ex.Message, "M Stack", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    async void OnImage(object? _, CoreWebView2WebResourceRequestedEventArgs a)
    {
        var def = a.GetDeferral(); var env = _web.CoreWebView2.Environment;
        try
        {
            var u = new Uri(a.Request.Uri); var q = System.Web.HttpUtility.ParseQueryString(u.Query);
            var b = await Thumbs.Get(u.AbsolutePath.Trim('/'), q["p"] ?? "", Math.Clamp(int.TryParse(q["s"], out var s) ? s : 96, 16, 4096), int.TryParse(q["n"], out var n) ? n : 1);
            if (IsDisposed) return;
            a.Response = b == null ? env.CreateWebResourceResponse(null, 404, "Not found", "Cache-Control: no-store")
                : env.CreateWebResourceResponse(new MemoryStream(b), 200, "OK", "Cache-Control: max-age=86400\r\nContent-Type: " + (b.Length > 2 && b[0] == 0xFF ? "image/jpeg" : "image/png"));
        }
        catch (Exception ex) { Log.Write("Image: " + ex.Message); }
        finally { try { def.Complete(); } catch { } }
    }

    public void Post(object o)
    {
        if (!_ready || IsDisposed) return;
        try { _web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(o, J)); } catch (Exception ex) { Log.Write("Post: " + ex.Message); }
    }
    void Toast(string t) => Post(new { type = "toast", text = t });

    void OnMessage(object? _, CoreWebView2WebMessageReceivedEventArgs a)
    {
        if (!a.Source.StartsWith("https://app.mstack/")) return;
        var m = JsonNode.Parse(a.WebMessageAsJson)!.AsObject();
        // file kéo từ app khác vào: WebView2 gửi kèm đối tượng file để lấy đường dẫn thật
        if (a.AdditionalObjects is { Count: > 0 } ob) m["paths"] = new JsonArray(ob.OfType<CoreWebView2File>().Select(f => (JsonNode)f.Path).ToArray());
        // chạy sau khi sự kiện của WebView2 kết thúc (menu Windows, kéo thả cần vòng lặp riêng)
        BeginInvoke(async () =>
        {
            int id = (int?)m["id"] ?? 0;
            try { var r = await Do((string)m["cmd"]!, m); if (id > 0) Post(new { id, r }); }
            catch (Exception ex) { if (id > 0) Post(new { id, err = Say(ex), locked = (ex as LockedException)?.Apps }); Log.Write($"{m["cmd"]}: {ex.Message}"); }
        });
    }
    static string Say(Exception e) => e switch { UnauthorizedAccessException => "Access denied", DirectoryNotFoundException => "Folder not found", _ => e.Message };

    async Task<object?> Do(string cmd, JsonObject m)
    {
        string S(string k) => (string?)m[k] ?? ""; bool B(string k) => (bool?)m[k] ?? false; int I(string k) => (int)((double?)m[k] ?? 0);
        string[] A(string k) => m[k] is JsonArray x ? x.Select(v => (string)v!).ToArray() : Array.Empty<string>();
        var st = App.Settings;
        switch (cmd)
        {
            case "ready":
                _ready = true;
                BeginInvoke(() => { if (_begun) SendInit(); });
                return new { rar = Pack.Rar != null, dev = Guard.Dev, devState = Guard.State, ui = st.Ui, version = App.Updater.Version, light = !App.Dark, set = SetView(), quick = Files.Quick(), drives = await Task.Run(Files.Drives), index = Index.State, indexCount = Index.Count, test = App.TestScript != null, jobs = Jobs.View() };
            case "shown":
#if DEBUG
                if (App.TestScript != null && !_tested) { _tested = true; await _web.CoreWebView2.ExecuteScriptAsync(File.ReadAllText(App.TestScript)); }
#endif
                return null;
            case "drives": return await Task.Run(Files.Drives);
            case "list": { var p = S("path"); var h = B("hidden"); return await Task.Run(() => Files.List(p, h)); }
            case "dirs": { var p = S("path"); var h = B("hidden"); return await Task.Run(() => Files.Dirs(p, h)); }
            case "stat": { var p = A("paths"); return await Task.Run(() => Files.Stat(p)); }
            case "search":
                {
                    var q = S("q"); var u = S("under"); bool only = B("only") && u.Length > 0, hid = B("hidden"); var off = A("noDrives");
                    _find?.Cancel(); var c = _find = new CancellationTokenSource();   // gõ tiếp thì bỏ lượt tìm cũ
                    try { var (hits, total, ms) = await Task.Run(() => only ? Index.SearchIn(q, u, 2000, hid, c.Token) : Index.Search(q, u, 2000, hid, off)); return new { hits, total, ms, state = only ? "ready" : Index.State, count = Index.Count }; }
                    catch (OperationCanceledException) { return null; }
                }
            case "text": { var p = S("path"); return await Task.Run(() => Files.Text(p)); }
            case "dim": { var p = S("path"); return await Task.Run(() => Thumbs.Dim(p)); }
            case "pdf": return await Thumbs.PdfPages(S("path"));
            case "open": return Files.Open(S("path"));
            case "rename": { var p = S("path"); var n = S("name"); var t0 = System.Diagnostics.Stopwatch.StartNew(); bool tell = B("tell"); if (tell) Release(new[] { p });   // đổi tên từ Tree: có thể là chính thư mục đang mở
                    // đổi luôn, chỉ khi vướng mới đợi app đọc xong thumbnail rồi thử lại
                    bool ok = await Task.Run(() => { try { Files.Rename(p, n); return true; } catch (Exception e) when (Locks.Is(e) || e is System.ComponentModel.Win32Exception { NativeErrorCode: 5 }) { return false; } });
                    if (!ok) { using var _ = await Thumbs.Pause(new[] { p }); await Task.Run(() => Locks.Try(p, () => Files.Rename(p, n))); }
                    Undo.Renamed(p, Path.Combine(Path.GetDirectoryName(p)!, n.Trim().TrimEnd('.')));
                    if (tell) App.Broadcast(new { type = "fs", gone = Array.Empty<string>(), back = Array.Empty<string>(), ren = new[] { new[] { p, Path.Combine(Path.GetDirectoryName(p)!, n.Trim().TrimEnd('.')) } } });
                    if (t0.ElapsedMilliseconds > 300) Log.Write($"Rename slow: {t0.ElapsedMilliseconds} ms{(ok ? "" : ", was busy")}");
                    return true;
                }
            case "lockFind": { var p = A("paths"); return await Task.Run(() => Locks.Find(p)); }
            case "lockGo": { var p = A("paths"); int pid = I("pid"); return await Task.Run(() => Locks.Switch(p, pid)); }
            case "lockEnd": { var p = A("paths"); int pid = I("pid"); var t = S("start"); await Task.Run(() => Locks.End(p, pid, t)); return true; }
            case "mkdir": { var p = S("path"); return await Task.Run(() => { var n = Files.NewFolder(p); Undo.Made(Path.Combine(p, n)); return n; }); }
            case "del":
                {
                    var p = A("paths"); bool forever = B("forever"); Release(p);
                    using (await Thumbs.Pause(p)) await Task.Run(() => { var k = Locks.Blocked(p); if (k.Length > 0) throw new LockedException(Locks.Find(k)); });
                    var t0 = DateTime.UtcNow; Undo.Deleting++;   // chỉ đổi trên luồng giao diện
                    try { using var _ = await Thumbs.Pause(p); return await Files.Delete(p, forever, Handle); }
                    finally
                    {
                        Log.Write($"Del {(DateTime.UtcNow - t0).TotalMilliseconds:0} ms");
                        string[] gone; try { gone = await Task.Run(() => { var g = p.Where(x => !File.Exists(x) && !Directory.Exists(x)).ToArray(); if (!forever) Undo.Deleted(p, t0); else if (g.Length > 0) Undo.Block("Can't undo: the item was permanently deleted"); return g; }); } finally { Undo.Deleting--; }
                        App.Broadcast(new { type = "fs", gone });
                    }
                }
            case "undo": { var r = await Undo.Run(Handle); App.Broadcast(new { type = "fs", gone = r.Gone, back = r.Back, ren = r.Ren }); return r.Text; }
            case "clip": Files.SetClip(A("paths"), B("cut")); return true;
            case "clipText": if (S("text").Length > 0) Clipboard.SetText(S("text")); return true;
            case "clipGet": { var (p, cut) = Files.GetClip(); return new { paths = p, cut }; }
            case "clash": { var p = A("paths"); var d = S("dest"); return await Task.Run(() => Files.Clash(p, d)); }
            case "job":
                {
                    Dictionary<string, (string, string)>? ch = null;
                    if (m["choice"] is JsonObject co) { ch = new(StringComparer.OrdinalIgnoreCase); foreach (var (k, v) in co) ch[k.TrimEnd('\\')] = ((string)v![0]!, (string)v[1]!); }
                    // bảng hỏi vừa hiện ảnh của file sắp bị ghi đè: ngừng đọc ảnh đó cho tới khi chép xong
                    var hold = await Thumbs.Pause(ch == null ? Array.Empty<string>() : ch.Where(x => x.Value.Item1 == "over").Select(x => Path.Combine(S("dest"), Path.GetFileName(x.Key))));
                    var j = Jobs.Add(A("paths"), S("dest"), B("move"), S("conflict"), Handle, choice: ch); _ = j.Task.ContinueWith(_ => hold.Dispose());
                }
                if (B("fromClip") && B("move")) Clipboard.Clear(); return true;
            case "pack": Jobs.Add(A("paths"), S("dest"), false, "both", Handle, S("kind"), S("pw") is { Length: > 0 } pw ? pw : null, S("tag")); return true;
            case "openWith": { var p = S("path"); BeginInvoke(() => { try { Native.OpenWith(Handle, p); } catch (Exception ex) { Toast(ex.Message); } }); return true; }
            case "jobAct": Jobs.Act(I("job"), S("act")); return true;
            case "dragPaths": return App.Dragging;
            case "dropped": return A("paths");
            case "dragOut": DragOut(A("paths")); return null;
            case "shellMenu": Native.ShellMenu(Handle, A("paths"), S("dir"), Cursor.Position, (ModifierKeys & Keys.Shift) != 0); return null;
            case "props": if (!Native.Properties(Handle, A("paths"))) { Toast("Windows could not open Properties for this"); return false; } return true;
            case "propInfo": { var p = S("path"); return await Task.Run(() => Files.Props(p)); }
            case "propStop": _size?.Cancel(); return null;
            case "propSize":
                {
                    _size?.Cancel(); var c = _size = new CancellationTokenSource(); var p = A("paths"); int id = I("tag");
                    try { var (size, files, dirs) = await Task.Run(() => Files.Measure(p, c.Token, (s, f, d) => App.Ui.Post(_ => Post(new { type = "propSize", tag = id, size = s, files = f, dirs = d }), null))); return new { size, files, dirs }; }
                    catch (OperationCanceledException) { return null; }
                }
            case "setAttr":
                {
                    var p = S("path"); var a = S("attr") == "hid" ? FileAttributes.Hidden : FileAttributes.ReadOnly; bool on = B("on");
                    await Task.Run(() => { if (Files.SetAttr(p, a, on) != on) { Undo.Attr(p, a, on); if (a == FileAttributes.Hidden) Index.Changed(p); } });
                    App.Broadcast(new { type = "fs", gone = Array.Empty<string>(), back = new[] { p }, ren = Array.Empty<string[]>() }); return true;
                }
            case "watch": Watch(S("path")); return null;
            case "strip": _strip = new RectangleF((float)(double)m["x"]!, (float)(double)m["y"]!, (float)(double)m["w"]!, (float)(double)m["h"]!); return null;
            case "tear": TabDrag.Start(this, m["tab"]!.DeepClone(), I("left")); return null;
            case "newWindow": App.Take().Begin(new JsonArray(m["tab"]!.DeepClone()), null); return null;
            case "win":
                switch (S("act"))
                {
                    case "min": WindowState = FormWindowState.Minimized; break;
                    case "max": WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; break;
                    case "close": Close(); break;
                    case "top": Native.ReleaseCapture(); Native.SendMessage(Handle, 0xA1, 12, 0); break;
                }
                return null;
            case "ui": st.Ui[S("key")] = m["value"]?.DeepClone(); SaveSoon(); if (B("share")) foreach (var w in App.Windows.Concat(App.Spare is { } sp ? new[] { sp } : Array.Empty<MainForm>()).Where(w => w != this).ToList()) w.Post(new { type = "ui", key = S("key"), value = m["value"] }); return null;
            case "set":
                switch (S("key"))
                {
                    case "theme": st.Theme = S("value"); App.ApplyTheme(); break;
                    case "winE": st.WinE = B("value"); Integration.WinE(st.WinE); break;
                    case "openFolders": st.OpenFolders = B("value"); Integration.Folders(st.OpenFolders); break;
                    case "startup": st.Startup = B("value"); Integration.Startup(st.Startup); break;
                    case "background": st.Background = B("value"); break;
                }
                st.Save(); App.Broadcast(new { type = "set", set = SetView() }); return null;
            case "update": if (App.Updater.Status == "available" && B("apply")) { if (Jobs.Busy) throw new IOException("Still copying / moving. Update after it finishes"); await App.Updater.Apply(); } else await App.Updater.Check(); return null;
            case "pickExe":
                { using var d = new OpenFileDialog { Title = "Choose an app to add to the right-click menu", Filter = "App (*.exe;*.bat;*.cmd;*.lnk)|*.exe;*.bat;*.cmd;*.lnk" }; return d.ShowDialog(this) == DialogResult.OK ? d.FileName : null; }
            case "runWith":
                {
                    var i = new System.Diagnostics.ProcessStartInfo(S("exe")) { UseShellExecute = false, WorkingDirectory = S("dir") };
                    if (!S("exe").EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) { i.UseShellExecute = true; i.Arguments = string.Join(' ', A("paths").Select(p => $"\"{p}\"")); } else foreach (var p in A("paths")) i.ArgumentList.Add(p);
                    System.Diagnostics.Process.Start(i); return true;
                }
            case "log": Log.Write("JS: " + S("text")); return null;
#if DEBUG
            case "testShot": { using var f = File.Create(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(App.TestScript!))!, S("name") + ".png")); await _web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, f); return true; }
            case "testOpen": App.OpenExternal(S("path")); return null;
            case "testWatch": Reveal.Watch(B("on")); return null;
            case "testAsk": return await Reveal.Ask(S("path"), A("paths"));
            case "testGuard": return new { blocked = Guard.TestQuery(), reason = Guard.LastReason };
            case "testMode": Jobs.Mode = I("m"); return null;
            case "testExplorer": { var w = System.Diagnostics.Stopwatch.StartNew(); await Native.ShellOp(Handle, Native.Op.Copy, A("paths"), S("dest"), 0x10 | 0x200 | 0x4); return w.ElapsedMilliseconds; }
            case "testSize": Size = new Size(I("w"), I("h")); return null;
            case "testLock":
                {
                    // app giả đang giữ file: bản sao PowerShell tên riêng, có hoặc không có cửa sổ, tự tắt sau 40 giây
                    var exe = Path.Combine(AppContext.BaseDirectory, "locktest.exe"); if (!File.Exists(exe)) File.Copy(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"), exe);
                    var q = S("path").Replace("'", "''"); var i = new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true };
                    i.ArgumentList.Add("-NoProfile"); i.ArgumentList.Add("-Command");
                    i.ArgumentList.Add($"$f=[IO.File]::Open('{q}','Open','Read','Read');" + (B("window") ? "Add-Type -A System.Windows.Forms;$w=New-Object Windows.Forms.Form;$w.Text='Lock test - a.png';$w.StartPosition='Manual';$w.Left=-9000;$w.WindowState='Minimized';$t=New-Object Windows.Forms.Timer;$t.Interval=40000;$t.Add_Tick({$w.Close()});$t.Start();[void]$w.ShowDialog()" : "Start-Sleep 40"));
                    var pr = System.Diagnostics.Process.Start(i)!; for (int k = 0; k < 400 && Locks.Blocked(new[] { S("path") }, 0).Length == 0; k++) await Task.Delay(100); return pr.Id;
                }
            case "testKill": try { using var pr = System.Diagnostics.Process.GetProcessById(I("pid")); if (pr.ProcessName == "locktest") pr.Kill(); } catch (ArgumentException) { } return null;
            case "testDialogs": return Native.TestDialogs();
            case "testDone": File.WriteAllText(Path.ChangeExtension(App.TestScript!, ".log"), S("text")); App.Tray?.Dispose(); Environment.Exit(0); return null;
#endif
        }
        throw new InvalidOperationException("Unknown command: " + cmd);
    }
#if DEBUG
    bool _tested;
#endif
    CancellationTokenSource? _find, _size;
    static object SetView() { var s = App.Settings; return new { theme = s.Theme, winE = s.WinE, openFolders = s.OpenFolders, startup = s.Startup, background = s.Background }; }
    static System.Windows.Forms.Timer? _save;
    static void SaveSoon() { if (_save == null) { _save = new() { Interval = 800 }; _save.Tick += (_, _) => { _save!.Stop(); App.Settings.Save(); }; } _save.Stop(); _save.Start(); }

    /// Ngừng theo dõi những thư mục sắp bị xóa / đổi tên: còn theo dõi thì Windows coi là đang được dùng và chặn lại.
    public static void Release(IEnumerable<string> paths)
    {
        var l = paths.Select(p => p.TrimEnd('\\') + "\\").ToArray();
        foreach (var w in App.Windows.ToList()) if (w._watch is { } x && l.Any(p => (x.Path.TrimEnd('\\') + "\\").StartsWith(p, StringComparison.OrdinalIgnoreCase))) { x.Dispose(); w._watch = null; }
    }

    /// Theo dõi thư mục đang xem để tự làm mới khi có thay đổi.
    void Watch(string path)
    {
        _watch?.Dispose(); _watch = null;
        if (path.Length == 0 || !Directory.Exists(path)) return;
        try
        {
            _watchTimer ??= MakeTimer();
            var w = new FileSystemWatcher(path) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size, SynchronizingObject = this };
            void Hit(object? _, EventArgs __) { if (!_watchTimer!.Enabled) _watchTimer.Start(); }
            w.Created += Hit; w.Deleted += Hit; w.Renamed += Hit; w.Changed += Hit; w.EnableRaisingEvents = true; _watch = w;
        }
        catch (Exception ex) { Log.Write("Watch: " + ex.Message); }
    }
    System.Windows.Forms.Timer MakeTimer() { var t = new System.Windows.Forms.Timer { Interval = 250 }; t.Tick += (_, _) => { t.Stop(); Post(new { type = "changed", path = _watch?.Path ?? "" }); }; return t; }

    void DragOut(string[] paths)
    {
        if (paths.Length == 0 || (Native.GetAsyncKeyState(1) & 0x8000) == 0) { Post(new { type = "dragOver" }); return; }
        var d = new DataObject(); d.SetData(DataFormats.FileDrop, paths);
        App.Dragging = paths; App.Broadcast(new { type = "dragging", paths });
        try { DoDragDrop(d, DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link); }
        finally { App.Dragging = null; App.Later(300, () => App.Broadcast(new { type = "dragOver" })); }
    }

    // ---- phần dùng cho kéo tab
    public bool InStrip(Point p)
    {
        if (!Visible || WindowState == FormWindowState.Minimized) return false;
        double k = DeviceDpi / 96.0; var c = _web.PointToClient(p);
        return c.X >= _strip.X * k && c.X <= _strip.Right * k && c.Y >= -4 && c.Y <= _strip.Bottom * k + 6;
    }
    public double CssX(Point p) => _web.PointToClient(p).X / (DeviceDpi / 96.0);
    public Bitmap Snapshot()
    {
        var r = new Rectangle(_web.PointToScreen(Point.Empty), _web.Size); var b = new Bitmap(Math.Max(1, r.Width), Math.Max(1, r.Height));
        try { using var g = Graphics.FromImage(b); g.CopyFromScreen(r.Location, Point.Empty, r.Size); } catch { }
        return b;
    }
}

/// Kéo tab ra ngoài: thả chỗ trống → cửa sổ mới, thả lên hàng tab của cửa sổ nào → gộp vào đó, Esc → huỷ.
public static class TabDrag
{
    static System.Windows.Forms.Timer? _t; static Ghost? _ghost; static MainForm _src = null!; static MainForm? _over; static JsonNode _tab = null!; static bool _whole; static Point _grab; static Size _size;

    public static void Start(MainForm src, JsonNode tab, int left)
    {
        if (_t != null) return;
        _src = src; _tab = tab; _over = null; _whole = left == 0; double k = src.DeviceDpi / 96.0; var c = Cursor.Position;
        _size = src.WindowState == FormWindowState.Normal ? src.Size : src.RestoreBounds.Size;
        if (_whole)
        {
            if (src.WindowState == FormWindowState.Maximized) { src.WindowState = FormWindowState.Normal; src.Bounds = new Rectangle(c.X - (int)(200 * k), c.Y - (int)(36 * k), _size.Width, _size.Height); }
            _grab = new Point(c.X - src.Left, c.Y - src.Top);
        }
        else { _grab = new Point((int)(200 * k), (int)(36 * k)); _ghost = new Ghost(src.Snapshot(), k); }
        _t = new() { Interval = 10 }; _t.Tick += (_, _) => Tick(); _t.Start(); Tick();
    }

    static void Tick()
    {
        try
        {
            if ((Native.GetAsyncKeyState(0x1B) & 0x8000) != 0) { End(); _src.Show(); _src.Post(new { type = "adopt", tab = _tab, back = true }); return; }
            var p = Cursor.Position; var skip = new List<IntPtr>(); if (_ghost != null) skip.Add(_ghost.Handle); if (_whole) skip.Add(_src.Handle);
            var top = Native.TopWindowAt(p, skip); var w = App.Windows.FirstOrDefault(x => x.IsHandleCreated && ((Control)x).Handle == top && x.InStrip(p));
            if (w != _over) { _over?.Post(new { type = "tabOver" }); _over = w; }
            if (w != null) { w.Post(new { type = "tabOver", tab = _tab, x = w.CssX(p) }); _ghost?.Hide(); if (_whole && _src.Opacity > .5) _src.Opacity = .35; }
            else
            {
                if (_ghost != null) { _ghost.Location = new Point(p.X + 14, p.Y + 10); if (!_ghost.Visible) _ghost.Show(); }
                if (_whole) { if (_src.Opacity < 1) _src.Opacity = 1; _src.Location = new Point(p.X - _grab.X, p.Y - _grab.Y); }
            }
            if ((Native.GetAsyncKeyState(1) & 0x8000) != 0) return;
            bool whole = _whole; End();
            if (w != null) { w.Post(new { type = "adopt", tab = _tab, x = w.CssX(p) }); if (whole) { _src.Hide(); _src.Close(); } w.BringUp(); }
            else if (whole) _src.Post(new { type = "adopt", tab = _tab, back = true });
            else App.Take().Begin(new JsonArray(_tab.DeepClone()), null, new Rectangle(new Point(p.X - _grab.X, p.Y - _grab.Y), _size));
        }
        catch (Exception ex) { Log.Write("TabDrag: " + ex); End(); _src.Post(new { type = "adopt", tab = _tab, back = true }); }
    }
    static void End() { _t?.Dispose(); _t = null; _ghost?.Dispose(); _ghost = null; if (!_src.IsDisposed && _src.Opacity < 1) _src.Opacity = 1; _over?.Post(new { type = "tabOver" }); }

    sealed class Ghost : Form
    {
        public Ghost(Bitmap shot, double k)
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Opacity = .85;
            int w = (int)(300 * k); Size = new Size(w, Math.Max(40, shot.Height * w / Math.Max(1, shot.Width))); BackgroundImage = new Bitmap(shot, Size); shot.Dispose(); Location = new Point(-32000, -32000);
        }
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x20 | 0x80 | 0x80000 | 0x08000000; return c; } }
        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); using var p = new Pen(Color.FromArgb(0xE5, 0x38, 0x3B), 2); e.Graphics.DrawRectangle(p, 1, 1, Width - 2, Height - 2); }
    }
}
