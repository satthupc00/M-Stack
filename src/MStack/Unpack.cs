using SharpCompress.Archives;
using SharpCompress.Common;
using SharpCompress.Readers;

namespace MStack;

public sealed class NeedPassword : Exception { public NeedPassword(bool wrong) : base(wrong ? "Wrong password" : "This file is password protected") { } }

/// Đọc .zip .7z .tar .rar không cần cài thêm app nào.
public static class Unpack
{
    /// step(đã xong, tổng) trả về false để dừng. Trả về false nếu bị dừng.
    public static bool Run(string file, string root, string? pw, Func<long, long, bool> step, Action<string> error)
    {
        root = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar; Directory.CreateDirectory(root);
        try
        {
            using var a = ArchiveFactory.OpenArchive(file, new ReaderOptions { Password = pw });
            if (pw == null && a.Entries.Any(e => e.IsEncrypted)) throw new NeedPassword(false);
            long total = a.Entries.Sum(e => Math.Max(0, e.Size)), done = 0; var buf = new byte[1 << 20];
            bool One(IEntry e, Func<Stream> open)
            {
                if ((e.Key ?? "").Trim((char)46, (char)47, (char)92).Length == 0 && !(e.Key ?? "").Contains("..")) return true;   // "." là chính thư mục gốc
                if (Target(root, e.Key) is not { } to) { error("Skipped an item with an unsafe path: " + e.Key); return true; }
                if (e.IsDirectory) { Directory.CreateDirectory(to); return true; }
                if (!string.IsNullOrEmpty(e.LinkTarget)) { error("Skipped link: " + e.Key); return true; }
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                using (var r = open())
                using (var w = new FileStream(to, FileMode.Create, FileAccess.Write, FileShare.None, 1))
                    for (int n; (n = r.Read(buf, 0, buf.Length)) > 0;) { w.Write(buf, 0, n); done += n; if (!step(done, total)) return false; }
                if (e.LastModifiedTime is { Year: >= 1980 and < 2107 } t) try { File.SetLastWriteTime(to, t); } catch { }
                return true;
            }
            if (a.IsSolid || a.Type == ArchiveType.SevenZip)
            {
                using var r = a.ExtractAllEntries();
                while (r.MoveToNextEntry()) if (!One(r.Entry, r.OpenEntryStream)) return false;
            }
            else foreach (var e in a.Entries) if (!One(e, e.OpenEntryStream)) return false;
            return true;
        }
        catch (NeedPassword) { throw; }
        catch (Exception ex) when (ex is CryptographicException or System.Security.Cryptography.CryptographicException || pw != null && ex is not (IOException or UnauthorizedAccessException) || pw != null && ex is InvalidFormatException or InvalidDataException) { throw new NeedPassword(pw != null); }
    }

    /// Nơi ghi 1 mục, null nếu nó trỏ ra ngoài thư mục giải nén.
    static string? Target(string root, string? key)
    {
        var parts = (key ?? "").Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || parts.Contains("..")) return null;
        const string bad = "<>:\"|?*";
        var p = Path.GetFullPath(Path.Combine(root, string.Join(Path.DirectorySeparatorChar, parts.Where(x => x != ".").Select(x => string.Concat(x.Select(c => c < 32 || bad.Contains(c) ? '_' : c)).TrimEnd(' ', '.') is { Length: > 0 } s ? s : "_"))));
        return p.StartsWith(root, StringComparison.Ordinal) && p.Length > root.Length ? p : null;
    }
}
