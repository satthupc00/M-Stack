using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;

namespace MStack;

/// Hoàn tác (Ctrl+Z): nhớ các thao tác gần nhất, dùng chung cho mọi cửa sổ, tới khi tắt hẳn app.
/// Không bao giờ ghi đè hay xóa hẳn: thứ vừa tạo ra thì bỏ vào Thùng rác, chỗ cũ có file trùng tên thì thêm số.
public static class Undo
{
    enum Do { Restore, Bin, MoveBack, Rename, Attr, Blocked }
    /// Restore: (chỗ cũ, file $R trong Thùng rác). Bin: (mục vừa tạo, ""). MoveBack, Rename: (chỗ cũ, chỗ mới). Attr: (file, thuộc tính vừa bật "+" / tắt "-").
    sealed record Step(Do What, string Title, List<(string a, string b)> Items);
    public sealed record Result(string Text, string[] Gone, string[] Back, string[][] Ren);

    static readonly List<Step> Steps = new();
    static bool _busy;
    /// Số lượt xóa đang chạy: chưa ghi nhớ xong thì chưa cho hoàn tác, kẻo lùi nhầm việc trước đó.
    public static int Deleting;
    static void Push(Step s) { lock (Steps) { Steps.Add(s); if (Steps.Count > 100) Steps.RemoveAt(0); } }
    static bool Has(string p) => File.Exists(p) || Directory.Exists(p);
    static string Name(List<(string a, string b)> l) => l.Count == 1 ? Path.GetFileName(l[0].a) : l.Count + " items";

    // ---- ghi nhớ
    public static void Block(string why) => Push(new(Do.Blocked, why, new()));
    public static void Made(string path) => Push(new(Do.Bin, "new folder", new() { (path, "") }));
    public static void Renamed(string from, string to) { if (from != to) Push(new(Do.Rename, "rename", new() { (from, to) })); }

    public static void Attr(string path, FileAttributes a, bool on) => Push(new(Do.Attr, "", new() { (path, (on ? "+" : "-") + a) }));

    public static void Deleted(string[] paths, DateTime since)
    {
        var gone = paths.Select(p => p.TrimEnd('\\')).Where(p => !Has(p)).ToArray(); if (gone.Length == 0) return;
        var l = InBin(gone, since);
        if (l.Count > 0) Push(new(Do.Restore, "delete", l)); else Block("Can't undo: the deleted item is not in the Recycle Bin");
    }

    public static void FromJob(Job j)
    {
        if (j.IsUndo) return;
        if (j.Locked != null) { Block(j.Locked); return; }
        List<(string a, string b)> l;
        if (j.Kind.Length > 0 || !j.Move)
        {
            lock (j.Created) l = j.Created.Where(Has).Select(p => (p, "")).ToList();
            if (l.Count > 0) Push(new(Do.Bin, j.Kind switch { "" => "copy", "extract" => "extract", _ => "compress" }, l));
            return;
        }
        var there = j.Fresh.Where(x => Has(x.dst)).ToList();
        l = there.Where(x => !Has(x.src)).Select(x => (x.src, x.dst)).ToList();
        if (l.Count > 0) Push(new(Do.MoveBack, "move", l)); else if (there.Count > 0) Block("Can't undo the last move because it didn't finish");
    }

    // ---- hoàn tác
    public static async Task<Result> Run(IntPtr owner)
    {
        if (Deleting > 0) throw new IOException("Still deleting, one moment");
        if (_busy) throw new IOException("Still undoing, one moment");
        Step s; lock (Steps) { if (Steps.Count == 0) throw new IOException("Nothing to undo"); s = Steps[^1]; Steps.RemoveAt(Steps.Count - 1); }
        _busy = true;
        try
        {
            switch (s.What)
            {
                case Do.Blocked: throw new IOException(s.Title);
                case Do.Restore:
                    {
                        var (back, err) = await Task.Run(() => Restore(s.Items));
                        if (back.Count == 0) throw new IOException(err ?? "Couldn't restore: the item is no longer in the Recycle Bin");
                        return new("Restored " + Name(back) + (back.Count < s.Items.Count ? $", {s.Items.Count - back.Count} couldn't be restored" : ""), Array.Empty<string>(), back.Select(x => x.a).ToArray(), Array.Empty<string[]>());
                    }
                case Do.Bin:
                    {
                        var l = s.Items.Where(x => Has(x.a)).ToList();
                        if (l.Count == 0) throw new IOException("Can't undo: the item is no longer where it was");
                        MainForm.Release(l.Select(x => x.a));
                        try { using var _ = await Thumbs.Pause(l.Select(x => x.a)); await Files.Delete(l.Select(x => x.a).ToArray(), false, owner); }
                        catch { if (l.Any(x => Has(x.a))) Push(s); throw; }
                        var gone = l.Where(x => !Has(x.a)).ToList();
                        if (gone.Count < l.Count) Push(s);
                        if (gone.Count == 0) throw new IOException("Nothing was undone");
                        return new($"Undid {s.Title}:  {Name(gone)}", gone.Select(x => x.a).ToArray(), Array.Empty<string>(), Array.Empty<string[]>());
                    }
                case Do.Rename:
                    {
                        var (old, now) = s.Items[0];
                        if (!Has(now)) throw new IOException("Can't undo: the item is no longer where it was");
                        MainForm.Release(new[] { now });
                        try { using var _ = await Thumbs.Pause(new[] { now }); await Task.Run(() => Files.Rename(now, Path.GetFileName(old))); } catch { Push(s); throw; }
                        return new("Name restored: " + Path.GetFileName(old), Array.Empty<string>(), Array.Empty<string>(), new[] { new[] { now, old } });
                    }
                case Do.Attr:
                    {
                        var (p, v) = s.Items[0]; var at = Enum.Parse<FileAttributes>(v[1..]);
                        if (!Has(p)) throw new IOException("Can't undo: the item is no longer where it was");
                        try { await Task.Run(() => { Files.SetAttr(p, at, v[0] == '-'); Index.Changed(p); }); } catch { Push(s); throw; }
                        return new($"{(at == FileAttributes.Hidden ? "Hidden" : "Read-only")} turned {(v[0] == '-' ? "on" : "off")}:  {Path.GetFileName(p)}", Array.Empty<string>(), new[] { p }, Array.Empty<string[]>());
                    }
                default:   // move về chỗ cũ: qua hàng chờ vì có thể khác ổ, lâu
                    {
                        var l = s.Items.Where(x => Has(x.b)).ToList();
                        if (l.Count == 0) throw new IOException("Can't undo: the item is no longer where it was");
                        MainForm.Release(l.Select(x => x.b));
                        foreach (var g in l.GroupBy(x => Path.GetDirectoryName(x.a)!, StringComparer.OrdinalIgnoreCase))
                            Jobs.Add(g.Select(x => x.b).ToArray(), g.Key, true, "both", owner, names: g.ToDictionary(x => x.b, x => Path.GetFileName(x.a), StringComparer.OrdinalIgnoreCase));
                        return new("", Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string[]>());
                    }
            }
        }
        finally { _busy = false; }
    }

    // ---- Thùng rác: mỗi mục là 1 cặp $Ixxxx (ghi chỗ cũ) và $Rxxxx (nội dung)
    static List<(string a, string b)> InBin(string[] paths, DateTime since)
    {
        var l = new List<(string a, string b)>(); var sid = WindowsIdentity.GetCurrent().User!.Value;
        foreach (var g in paths.GroupBy(p => Path.GetPathRoot(p)!, StringComparer.OrdinalIgnoreCase))
            try
            {
                var bin = new DirectoryInfo(Path.Combine(g.Key, "$Recycle.Bin", sid)); if (!bin.Exists) continue;
                var found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var f in bin.EnumerateFiles("$I*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = true }).Where(f => f.CreationTimeUtc >= since.AddSeconds(-3)).OrderBy(f => f.CreationTimeUtc))
                    if (Origin(f.FullName) is { } o) { var r = Path.Combine(bin.FullName, "$R" + f.Name[2..]); if (Has(r)) found[o] = r; }
                foreach (var p in g) if (found.TryGetValue(p, out var r)) l.Add((p, r));
            }
            catch (Exception ex) { Log.Write("Undo: " + ex.Message); }
        return l;
    }
    static string? Origin(string file)
    {
        try
        {
            var b = File.ReadAllBytes(file); if (b.Length < 28) return null;
            return (BitConverter.ToInt64(b, 0) == 2 ? Encoding.Unicode.GetString(b, 28, Math.Min(b.Length - 28, BitConverter.ToInt32(b, 24) * 2)) : Encoding.Unicode.GetString(b, 24, b.Length - 24)).Split('\0')[0];
        }
        catch { return null; }
    }
    static (List<(string a, string b)>, string?) Restore(List<(string a, string b)> items)
    {
        var ok = new List<(string a, string b)>(); string? err = null;
        foreach (var (old, r) in items)
            try
            {
                if (!Has(r)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(old)!);
                var to = Pack.Free(old, Directory.Exists(r));
                if (!Native.MoveFileEx(Native.Long(r), Native.Long(to), 0)) throw new System.ComponentModel.Win32Exception();
                try { File.Delete(Path.Combine(Path.GetDirectoryName(r)!, "$I" + Path.GetFileName(r)[2..])); } catch { }
                ok.Add((to, r));
            }
            catch (Exception ex) { err = ex.Message; Log.Write("Undo: " + ex.Message); }
        try { SHUpdateRecycleBinIcon(); } catch { }
        return (ok, err);
    }
    [DllImport("shell32.dll")] static extern void SHUpdateRecycleBinIcon();
}
