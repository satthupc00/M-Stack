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
        if (!Directory.Exists(path)) throw new DirectoryNotFoundException("Không tìm thấy thư mục");
        return new FileSystemEnumerable<object[]>(path,
            (ref FileSystemEntry e) => new object[] { e.FileName.ToString(), e.IsDirectory ? 1 : 0, e.IsDirectory ? 0L : e.Length, Ms(e.LastWriteTimeUtc), (e.Attributes & FileAttributes.Hidden) != 0 ? 1 : 0 },
            new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false, BufferSize = 65536 })
        { ShouldIncludePredicate = (ref FileSystemEntry e) => Show(e.Attributes, hidden) }.ToList();
    }
    static bool Show(FileAttributes a, bool hidden) => hidden ? (a & HiddenSys) != HiddenSys : (a & FileAttributes.Hidden) == 0;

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
        try { return (object)new { path = d.Name, name = $"{(d.VolumeLabel.Length > 0 ? d.VolumeLabel : d.DriveType == DriveType.Removable ? "USB" : "Ổ đĩa")} ({d.Name[..2]})", total = d.TotalSize, free = d.AvailableFreeSpace }; }
        catch { return new { path = d.Name, name = $"Ổ đĩa ({d.Name[..2]})", total = 0L, free = 0L }; }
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

    /// [là thư mục, dung lượng, sửa lần cuối] hoặc null nếu không còn
    public static object?[] Stat(string[] paths) => paths.Select(p =>
    {
        try
        {
            var i = new FileInfo(p); if (i.Exists) return new object[] { 0, i.Length, Ms(i.LastWriteTimeUtc) };
            var d = new DirectoryInfo(p); return d.Exists ? new object[] { 1, 0L, Ms(d.LastWriteTimeUtc) } : null;
        }
        catch { return null; }
    }).ToArray();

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

    public static void Rename(string path, string name)
    {
        name = name.Trim().TrimEnd('.');
        if (name.Length == 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) throw new IOException("Tên không được chứa \\ / : * ? \" < > |");
        var to = Path.Combine(Path.GetDirectoryName(path)!, name);
        if (path == to) return;
        bool caseOnly = string.Equals(path, to, StringComparison.OrdinalIgnoreCase);
        if (!caseOnly && (File.Exists(to) || Directory.Exists(to))) throw new IOException("Đã có mục tên \"" + name + "\" ở đây");
        if (!Native.MoveFileEx(Native.Long(path), Native.Long(to), 0)) throw new System.ComponentModel.Win32Exception();
    }

    /// Xóa: mặc định vào Thùng rác. Nếu Windows không cho vào Thùng rác được thì sẽ tự hỏi trước khi xóa hẳn.
    public static async Task<bool> Delete(string[] paths, bool forever, IntPtr owner)
    {
        ushort f = forever ? (ushort)0 : (ushort)(0x40 | 0x10 | 0x4000);
        var (code, ab) = await Native.ShellOp(owner, Native.Op.Delete, paths, null, f);
        if (code != 0 && code != 1223 && !ab) throw new IOException("Không xóa được (mã " + code + ")");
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
        if (b.AsSpan(0, Math.Min(n, 4000)).IndexOf((byte)0) >= 0 && !(n > 1 && b[0] == 0xFF && b[1] == 0xFE)) throw new IOException("Không phải file chữ");
        using var r = new StreamReader(new MemoryStream(b, 0, n), Encoding.UTF8, true);
        return r.ReadToEnd();
    }
}
