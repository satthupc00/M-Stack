using System.IO.Compression;

namespace MStack;

/// Nén các mục đang chọn thành 1 file .zip, mở được bằng Windows và mọi app giải nén.
public static class Zip
{
    // những loại đã nén sẵn: nén thêm không nhỏ hơn mà chỉ mất thời gian
    static readonly HashSet<string> Packed = new(".png .jpg .jpeg .webp .gif .heic .avif .mp4 .mov .mkv .webm .avi .mp3 .m4a .ogg .aac .flac .zip .rar .7z .gz .apk .docx .xlsx .pptx .kra .unitypackage".Split(' '), StringComparer.OrdinalIgnoreCase);

    /// Tên file zip: 1 mục thì theo tên mục đó, nhiều mục thì theo tên thư mục chứa.
    public static string NameFor(string[] items)
    {
        var p = items[0].TrimEnd('\\');
        if (items.Length > 1 && Path.GetFileName(Path.GetDirectoryName(p)) is { Length: > 0 } n) return n;
        return Directory.Exists(p) || Path.GetFileNameWithoutExtension(p).Length == 0 ? Path.GetFileName(p) : Path.GetFileNameWithoutExtension(p);
    }

    public static void Run(Job j, Action raise)
    {
        string dest = Path.Combine(j.Dest, NameFor(j.Items) + ".zip"), tmp = Pack.Free(dest + ".mstack-tmp");
        var todo = new List<(string path, string name, long size)>(); var tops = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in j.Items)
        {
            if (j.Cts.IsCancellationRequested) break;
            var p = raw.TrimEnd('\\'); var top = Path.GetFileName(p);
            for (int i = 2; !tops.Add(top); i++) top = Path.GetFileNameWithoutExtension(p) + " (" + i + ")" + Path.GetExtension(p);
            if (File.Exists(p)) todo.Add((p, top, new FileInfo(p).Length));
            else if (Directory.Exists(p)) Scan(j, p, top, todo);
            else j.Errors.Enqueue("No longer there: " + p);
        }
        j.Files = todo.Count(t => t.size >= 0); j.Total = todo.Sum(t => Math.Max(0, t.size));
        if (j.State == "scan") j.State = "run"; raise();
        bool made = false, ok = false;
        try
        {
            using (var f = new FileStream(tmp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 1 << 20))
            {
                made = true;
                using var z = new ZipArchive(f, ZipArchiveMode.Create);
                var buf = new byte[1 << 20];
                foreach (var (path, name, size) in todo)
                {
                    if (j.Cts.IsCancellationRequested) break;
                    if (size < 0) { z.CreateEntry(name + "/").LastWriteTime = Time(Directory.GetLastWriteTime(path)); continue; }
                    FileStream r;
                    try { r = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.SequentialScan); }
                    catch (Exception ex) { j.Errors.Enqueue(path + ": " + ex.Message); Interlocked.Add(ref j.Done, size); continue; }
                    using (r)
                    {
                        var e = z.CreateEntry(name, Packed.Contains(Path.GetExtension(path)) ? CompressionLevel.NoCompression : size > 64 << 20 ? CompressionLevel.Fastest : CompressionLevel.Optimal);
                        e.LastWriteTime = Time(File.GetLastWriteTime(path));
                        using var w = e.Open();
                        for (int n; (n = r.Read(buf)) > 0;)
                        {
                            w.Write(buf, 0, n); Interlocked.Add(ref j.Done, n);
                            if (!j.Gate.IsSet) try { j.Gate.Wait(j.Cts.Token); } catch { }
                            if (j.Cts.IsCancellationRequested) break;
                        }
                    }
                    Interlocked.Increment(ref j.FilesDone);
                }
            }
            if (j.Cts.IsCancellationRequested) return;
            if (j.FilesDone == 0 && !j.Errors.IsEmpty) return;   // không đọc được gì thì không để lại file zip rỗng
            dest = Pack.Free(dest);
            File.Move(tmp, dest); ok = true;
            lock (j.Created) j.Created.Add(dest);
        }
        catch (UnauthorizedAccessException) { j.Errors.Enqueue("No permission to create files here: " + j.Dest); }
        finally { if (made && !ok) try { File.Delete(tmp); } catch { } }
    }

    static void Scan(Job j, string dir, string name, List<(string, string, long)> todo)
    {
        todo.Add((dir, name, -1));
        try
        {
            foreach (var e in new DirectoryInfo(dir).EnumerateFileSystemInfos("*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false }))
            {
                if (j.Cts.IsCancellationRequested) return;
                if (e is FileInfo f) { if (!f.Name.EndsWith(".mstack-tmp", StringComparison.OrdinalIgnoreCase)) todo.Add((f.FullName, name + "/" + f.Name, f.Length)); }
                else if ((e.Attributes & FileAttributes.ReparsePoint) != 0) j.Errors.Enqueue("Skipped linked folder: " + e.FullName);
                else Scan(j, e.FullName, name + "/" + e.Name, todo);
            }
        }
        catch (Exception ex) { j.Errors.Enqueue(dir + ": " + ex.Message); }
    }
    /// Định dạng zip chỉ ghi được ngày từ 1980 tới 2107.
    static DateTimeOffset Time(DateTime t) => t.Year < 1980 ? new DateTime(1980, 1, 1) : t.Year > 2107 ? new DateTime(2107, 12, 31) : t;
}
