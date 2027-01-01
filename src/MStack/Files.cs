using System.Collections.Specialized;
using System.Diagnostics;
using System.IO.Enumeration;
using System.Text;

namespace MStack;

public static class Files
{
    const FileAttributes HiddenSys = FileAttributes.Hidden | FileAttributes.System;
    static long Ms(DateTimeOffset t) => t.ToUnixTimeMilliseconds();

    /// Mỗi mục: [tên, là thư mục, dung lượng, sửa lần cuối (ms), ẩn]
    public static List<object[]> List(string path, bool hidden)
    {
        if (!Directory.Exists(path)) throw new DirectoryNotFoundException("Folder not found");
        return new FileSystemEnumerable<object[]>(path,
            (ref FileSystemEntry e) => new object[] { e.FileName.ToString(), e.IsDirectory ? 1 : 0, e.IsDirectory ? 0L : e.Length, Ms(e.LastWriteTimeUtc), (e.Attributes & FileAttributes.Hidden) != 0 ? 1 : 0 },
            new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false, BufferSize = 65536 })
        { ShouldIncludePredicate = (ref FileSystemEntry e) => Show(e.Attributes, hidden) }.ToList();
    }
    public static bool Show(FileAttributes a, bool hidden) => hidden ? (a & HiddenSys) != HiddenSys : (a & FileAttributes.Hidden) == 0;

    /// Thư mục con cho Tree: [tên, có thư mục con]
    public static object[][] Dirs(string path, bool hidden)
    {
        var l = new FileSystemEnumerable<string>(path, (ref FileSystemEntry e) => e.FileName.ToString(), new EnumerationOptions { AttributesToSkip = 0 })
        { ShouldIncludePredicate = (ref FileSystemEntry e) => e.IsDirectory && Show(e.Attributes, hidden) }.ToArray();
        return l.AsParallel().AsOrdered().WithDegreeOfParallelism(Native.IsHdd(path) ? 2 : 8).Select(n => new object[] { n, HasDir(Path.Combine(path, n), hidden) ? 1 : 0 }).ToArray();
    }
    static bool HasDir(string p, bool hidden)
    {
        try
        {
            return new FileSystemEnumerable<int>(p, (ref FileSystemEntry e) => 1, new EnumerationOptions { AttributesToSkip = 0 })
            { ShouldIncludePredicate = (ref FileSystemEntry e) => e.IsDirectory && Show(e.Attributes, hidden) }.Any();
        }
        catch { return false; }
    }

    public static object[] Drives() => DriveInfo.GetDrives().Where(d => d.DriveType != DriveType.NoRootDirectory).Select(d =>
    {
        try { return (object)new { path = d.Name, name = $"{(d.VolumeLabel.Length > 0 ? d.VolumeLabel : d.DriveType == DriveType.Removable ? "USB" : "Local Disk")} ({d.Name[..2]})", total = d.TotalSize, free = d.AvailableFreeSpace }; }
        catch { return new { path = d.Name, name = $"Local Disk ({d.Name[..2]})", total = 0L, free = 0L }; }
    }).ToArray();

    public static object[] Quick()
    {
        var l = new List<object>();
        void Add(string n, string p) { if (!string.IsNullOrEmpty(p) && Directory.Exists(p)) l.Add(new { name = n, path = p }); }
        Add("Desktop", Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
        Add("Downloads", DownloadsPath());
        Add("Documents", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        Add("Pictures", Environment.GetFolderPath(Environment.SpecialFolder.MyPictures));
        return l.ToArray();
    }
    static string DownloadsPath()
    {
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders");
            if (k?.GetValue("{374DE290-123F-4565-9164-39C4925E467B}") is string s) return Environment.ExpandEnvironmentVariables(s);
        }
        catch { }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    }

    /// 0 = thường, 1 = ẩn, 2 = file hệ thống ẩn (không bao giờ hiện)
    static int Hid(FileAttributes a) => (a & HiddenSys) == HiddenSys ? 2 : (a & FileAttributes.Hidden) != 0 ? 1 : 0;
    /// [là thư mục, dung lượng, sửa lần cuối, ẩn] hoặc null nếu không còn
    /// Thông tin cho bảng Properties của 1 mục.
    public static object Props(string p)
    {
        FileSystemInfo i = Directory.Exists(p) ? new DirectoryInfo(p) : new FileInfo(p); if (!i.Exists) throw new FileNotFoundException("This item no longer exists");
        return new { dir = i is DirectoryInfo, size = i is FileInfo f ? f.Length : 0L, created = Ms(i.CreationTimeUtc), modified = Ms(i.LastWriteTimeUtc), ro = (i.Attributes & FileAttributes.ReadOnly) != 0, hid = (i.Attributes & FileAttributes.Hidden) != 0 };
    }
    /// Cộng dung lượng, đếm file và thư mục bên trong (không tính chính thư mục được chọn). Không đi theo lối tắt thư mục để khỏi đếm trùng.
    public static (long size, long files, long dirs) Measure(string[] paths, CancellationToken stop, Action<long, long, long> tell)
    {
        long size = 0, files = 0, dirs = 0; var t = System.Diagnostics.Stopwatch.StartNew();
        var opt = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0, IgnoreInaccessible = true, BufferSize = 65536 };
        foreach (var p in paths)
        {
            if (!Directory.Exists(p)) { var f = new FileInfo(p); if (f.Exists) { size += f.Length; files++; } continue; }
            foreach (var (d, n) in new FileSystemEnumerable<(bool, long)>(p, (ref FileSystemEntry e) => (e.IsDirectory, e.IsDirectory ? 0 : e.Length), opt) { ShouldRecursePredicate = (ref FileSystemEntry e) => (e.Attributes & FileAttributes.ReparsePoint) == 0 })
            {
                stop.ThrowIfCancellationRequested();
                if (d) dirs++; else { files++; size += n; }
                if (t.ElapsedMilliseconds > 250) { t.Restart(); tell(size, files, dirs); }
            }
        }
        return (size, files, dirs);
    }
    /// Bật / tắt 1 thuộc tính, trả về giá trị cũ.
    public static bool SetAttr(string p, FileAttributes a, bool on)
    {
        var old = File.GetAttributes(p); bool was = (old & a) != 0;
        if (was != on) File.SetAttributes(p, on ? old | a : old & ~a);
        return was;
    }

    public static object?[] Stat(string[] paths) => paths.Select(p =>
    {
        try
        {
            var i = new FileInfo(p); if (i.Exists) return new object[] { 0, i.Length, Ms(i.LastWriteTimeUtc), Hid(i.Attributes) };
            var d = new DirectoryInfo(p); return d.Exists ? new object[] { 1, 0L, Ms(d.LastWriteTimeUtc), Hid(d.Attributes) } : null;
        }
        catch { return null; }
    }).ToArray();

    /// Trùng tên ở nơi đến: thêm _1, số nào đã có thì qua số kế tiếp (_2, … _10, … _100). taken = những tên đã dành cho mục khác trong cùng lượt.
    public static string Numbered(string path, bool dir, HashSet<string>? taken = null)
    {
        var d = Path.GetDirectoryName(path)!; var ext = dir ? "" : Path.GetExtension(path); var n = Path.GetFileName(path)[..^ext.Length];
        if (n.Length == 0) { n = ext; ext = ""; }   // tên kiểu .gitignore
        for (int i = 1; ; i++)
        {
            var p = Path.Combine(d, n + "_" + i + ext);
            if (!File.Exists(p) && !Directory.Exists(p) && taken?.Contains(p) != true) return p;
        }
    }

    /// [đường dẫn, là thư mục, dung lượng, sửa lần cuối] cho bảng hỏi trùng tên
    static object[] Brief(string p) { try { if (Directory.Exists(p)) return new object[] { p, 1, 0L, Ms(Directory.GetLastWriteTimeUtc(p)) }; var f = new FileInfo(p); return new object[] { p, 0, f.Length, Ms(f.LastWriteTimeUtc) }; } catch { return new object[] { p, 0, 0L, 0L }; } }
    /// Những mục trùng tên ở nơi đến, kèm tên mới nếu chọn đổi tên. Đặt tên theo đúng thứ tự mà hàng chờ sẽ làm.
    public static object[] Clash(string[] paths, string dest)
    {
        var l = new List<object>(); var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in paths)
        {
            var p = raw.TrimEnd('\\'); var n = Path.GetFileName(p); if (n.Length == 0 || string.Equals(Path.GetDirectoryName(p), dest.Length > 3 ? dest.TrimEnd('\\') : dest, StringComparison.OrdinalIgnoreCase)) continue;
            var to = Path.Combine(dest, n); var old = to; bool dir = Directory.Exists(p), on = File.Exists(to) || Directory.Exists(to);
            if (on || taken.Contains(to)) { to = Numbered(to, dir, taken); if (on) l.Add(new { name = n, to = Path.GetFileName(to), dir, src = Brief(p), old = Brief(old) }); }
            taken.Add(to);
        }
        return l.ToArray();
    }

    /// Copy ngay tại chỗ: "ten - Copy"
    public static string Unique(string path, bool dir)
    {
        var d = Path.GetDirectoryName(path)!; var ext = dir ? "" : Path.GetExtension(path); var n = Path.GetFileName(path)[..^ext.Length];
        for (int i = 1; ; i++)
        {
            var p = Path.Combine(d, n + " - Copy" + (i > 1 ? $" ({i})" : "") + ext);
            if (!File.Exists(p) && !Directory.Exists(p)) return p;
        }
    }

    public static string NewFolder(string dir)
    {
        for (int i = 1; ; i++)
        {
            var n = "New folder" + (i > 1 ? $" ({i})" : ""); var p = Path.Combine(dir, n);
            if (File.Exists(p) || Directory.Exists(p)) continue;
            Directory.CreateDirectory(p); return n;
        }
    }

    /// Tên Windows giữ riêng cho thiết bị (con, nul, com1…, kể cả "con.txt"): đặt được nhưng sau đó không app nào mở hay xóa nổi.
    public static bool Reserved(string name) => System.Text.RegularExpressions.Regex.IsMatch(name, @"^(con|prn|aux|nul|conin\$|conout\$|(com|lpt)[1-9¹²³])\s*(\.|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    public static void Rename(string path, string name)
    {
        name = name.Trim().TrimEnd('.');
        if (name.Length == 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) throw new IOException("A name can't contain \\ / : * ? \" < > |");
        if (Reserved(name)) throw new IOException("Windows doesn't allow the name \"" + name + "\"");
        var to = Path.Combine(Path.GetDirectoryName(path)!, name);
        if (path == to) return;
        bool caseOnly = string.Equals(path, to, StringComparison.OrdinalIgnoreCase);
        if (!caseOnly && (File.Exists(to) || Directory.Exists(to))) throw new IOException("There is already an item named \"" + name + "\" here");
        if (!Native.MoveFileEx(Native.Long(path), Native.Long(to), 0)) throw new System.ComponentModel.Win32Exception();
    }

    /// Xóa: mặc định vào Thùng rác. Nếu Windows không cho vào Thùng rác được thì sẽ tự hỏi trước khi xóa hẳn.
    public static async Task<bool> Delete(string[] paths, bool forever, IntPtr owner)
    {
        ushort f = forever ? (ushort)0 : (ushort)(0x40 | 0x10 | 0x4000);
        var (code, ab) = await Native.ShellOp(owner, Native.Op.Delete, paths, null, f);
        if (code != 0 && code != 1223 && !ab) throw new IOException("Couldn't delete (code " + code + ")");
        return !ab && code == 0;
    }

    /// Mở file. Trả về đường dẫn thư mục nếu là shortcut tới thư mục.
    public static string? Open(string path)
    {
        if (path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
            try
            {
                dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
                string t = sh.CreateShortcut(path).TargetPath;
                if (Directory.Exists(t)) return t;
            }
            catch { }
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(path) ?? "" });
        return null;
    }

    // ---- clipboard dùng chung với Explorer của Windows
    public static void SetClip(string[] paths, bool cut)
    {
        var d = new DataObject(); var c = new StringCollection(); c.AddRange(paths);
        d.SetFileDropList(c);
        d.SetData("Preferred DropEffect", new MemoryStream(new byte[] { (byte)(cut ? 2 : 5), 0, 0, 0 }));
        Clipboard.SetDataObject(d, true, 5, 60);
    }
    public static (string[] paths, bool cut) GetClip()
    {
        var o = Clipboard.GetDataObject();
        var p = o?.GetData(DataFormats.FileDrop) as string[] ?? Array.Empty<string>();
        bool cut = o?.GetData("Preferred DropEffect") is MemoryStream m && m.ReadByte() is var b && (b & 2) != 0 && (b & 1) == 0;
        return (p, cut);
    }

    public static string Text(string path)
    {
        using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var b = new byte[Math.Min(f.Length, 200_000)]; int n = f.ReadAtLeast(b, b.Length, false);
        if (b.AsSpan(0, Math.Min(n, 4000)).IndexOf((byte)0) >= 0 && !(n > 1 && b[0] == 0xFF && b[1] == 0xFE)) throw new IOException("Not a text file");
        using var r = new StreamReader(new MemoryStream(b, 0, n), Encoding.UTF8, true);
        return r.ReadToEnd();
    }
}
