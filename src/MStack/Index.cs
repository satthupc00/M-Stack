using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Enumeration;
using System.Runtime.InteropServices;

namespace MStack;

/// Danh mục tên file của các ổ, nằm sẵn trong RAM nên gõ tới đâu ra tới đó. Lưu lại trên đĩa để lần sau dùng ngay.
public static class Index
{
    /// Ảnh chụp danh mục của 1 ổ: mọi tên nằm nối tiếp trong 1 mảng ký tự.
    sealed class Snap
    {
        public char[] Pool = new char[1 << 20]; public int PoolLen;
        public int[] Off = new int[1 << 16], Parent = new int[1 << 16]; public int Count;   // Parent: chỉ số thư mục cha * 2 + (1 nếu chính nó là thư mục)
        public string Root = "";
        public int Add(ReadOnlySpan<char> name, int parent, bool dir)
        {
            if (Count + 1 >= Off.Length) { Array.Resize(ref Off, Off.Length * 2); Array.Resize(ref Parent, Parent.Length * 2); }
            while (PoolLen + name.Length + 1 > Pool.Length) Array.Resize(ref Pool, Pool.Length * 2);
            Off[Count] = PoolLen; Parent[Count] = (parent + 1) * 2 + (dir ? 1 : 0);
            name.CopyTo(Pool.AsSpan(PoolLen)); PoolLen += name.Length; Pool[PoolLen++] = '\0';
            Off[Count + 1] = PoolLen;
            return Count++;
        }
        public ReadOnlySpan<char> Name(int i) => Pool.AsSpan(Off[i], Off[i + 1] - Off[i] - 1);
        public bool IsDir(int i) => (Parent[i] & 1) != 0;
        public int Up(int i) => (Parent[i] >> 1) - 1;
        public string Full(int i)
        {
            var parts = new List<string>();
            for (; i >= 0; i = Up(i)) parts.Add(Name(i).ToString());
            parts.Reverse(); return Root + string.Join('\\', parts);
        }
    }
    /// Thay đổi xảy ra sau lần quét gần nhất.
    sealed class Delta { public readonly ConcurrentDictionary<string, bool> Added = new(StringComparer.OrdinalIgnoreCase); public readonly ConcurrentDictionary<string, byte> Gone = new(StringComparer.OrdinalIgnoreCase); }
    sealed class Vol { public string Root = ""; public volatile Snap? Snap; public volatile Delta D = new(); public volatile Delta? Next; public FileSystemWatcher? W; public int Scanning; public volatile bool Dirty; public DateTime Saved; }

    static volatile Vol[] Vols = Array.Empty<Vol>();
    static readonly string[] Skip = { "$Recycle.Bin", "System Volume Information", "WinSxS", "$WinREAgent" };
    static string Dir => Path.Combine(Log.Dir, "index");
    public static string State { get; private set; } = "off";   // off | scan | ready
    public static long Count => Vols.Sum(v => (long)(v.Snap?.Count ?? 0));
    static bool _started;

    public static void Start()
    {
        if (_started) return; _started = true;
        Task.Factory.StartNew(() =>
        {
            Vols = DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady).Select(d => new Vol { Root = d.Name }).ToArray();
            foreach (var v in Vols) { Load(v); Watch(v); }
            State = Vols.All(v => v.Snap != null) ? "ready" : "scan"; Tell();
            // quét lại ở chế độ nền để bắt những thay đổi lúc app không chạy
            // HDD quét lâu và làm chậm ổ, nên danh mục còn mới (dưới 12 giờ) thì dùng luôn; file mất rồi sẽ tự bị loại khi hiện kết quả
            Parallel.ForEach(Vols.Where(v => v.Snap == null || !Native.IsHdd(v.Root) || DateTime.Now - v.Saved > TimeSpan.FromHours(12)).OrderBy(v => Native.IsHdd(v.Root)), new ParallelOptions { MaxDegreeOfParallelism = 4 }, Scan);
            State = "ready"; Tell();
            while (true) { Thread.Sleep(60_000); foreach (var v in Vols) if (v.Dirty) { v.Dirty = false; Scan(v); } }
        }, TaskCreationOptions.LongRunning);
    }
    static void Tell() => App.Ui.Post(_ => App.Broadcast(new { type = "index", state = State, count = Count }), null);

    static void Scan(Vol v)
    {
        if (Interlocked.Exchange(ref v.Scanning, 1) == 1) return;
        var sw = Stopwatch.StartNew();
        try
        {
            v.Next = new Delta();
            var s = new Snap { Root = v.Root }; var gate = new object();
            var q = new BlockingCollection<(string path, int id)>(new ConcurrentStack<(string, int)>()); int pending = 1; q.Add((v.Root, -1));
            int n = Native.IsHdd(v.Root) ? 2 : Math.Clamp(Environment.ProcessorCount / 2, 2, 8);
            var opt = new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = true, BufferSize = 65536 };
            var ths = Enumerable.Range(0, n).Select(_ =>
            {
                var t = new Thread(() =>
                {
                    if (v.Snap != null) Native.BackgroundIo();   // đã có danh mục cũ để dùng: quét lại thật nhẹ nhàng
                    var batch = new List<(string name, bool dir, bool walk)>();
                    foreach (var (path, id) in q.GetConsumingEnumerable())
                    {
                        batch.Clear();
                        try
                        {
                            foreach (var e in new FileSystemEnumerable<(string, bool, bool)>(path, (ref FileSystemEntry e) => (e.FileName.ToString(), e.IsDirectory, e.IsDirectory && (e.Attributes & FileAttributes.ReparsePoint) == 0), opt)) batch.Add(e);
                        }
                        catch { }
                        int first;
                        lock (gate) { first = s.Count; foreach (var (name, dir, _) in batch) s.Add(name, id, dir); }
                        for (int i = 0; i < batch.Count; i++)
                            if (batch[i].walk && !Skip.Contains(batch[i].name, StringComparer.OrdinalIgnoreCase)) { Interlocked.Increment(ref pending); q.Add((Path.Combine(path, batch[i].name), first + i)); }
                        if (Interlocked.Decrement(ref pending) == 0) q.CompleteAdding();
                    }
                }) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
                t.Start(); return t;
            }).ToArray();
            foreach (var t in ths) t.Join();
            v.Snap = s; v.D = v.Next!; v.Next = null;
            Log.Write($"Index {v.Root} {s.Count:n0} mục, {sw.Elapsed.TotalSeconds:0.0}s");
            Save(v, s); Tell();
        }
        catch (Exception ex) { v.Next = null; Log.Write("Index: " + ex); }
        finally { v.Scanning = 0; GC.Collect(2, GCCollectionMode.Optimized, false, true); }
    }

    static void Save(Vol v, Snap s)
    {
        try
        {
            Directory.CreateDirectory(Dir); var f = Path.Combine(Dir, v.Root[0] + ".idx");
            using (var w = new FileStream(f + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
            {
                w.Write(MemoryMarshal.AsBytes<int>(new[] { 0x4D535431, s.Count, s.PoolLen }));
                w.Write(MemoryMarshal.AsBytes(s.Off.AsSpan(0, s.Count + 1))); w.Write(MemoryMarshal.AsBytes(s.Parent.AsSpan(0, s.Count))); w.Write(MemoryMarshal.AsBytes(s.Pool.AsSpan(0, s.PoolLen)));
            }
            File.Move(f + ".tmp", f, true);
        }
        catch (Exception ex) { Log.Write("Index.Save: " + ex.Message); }
    }
    static void Load(Vol v)
    {
        try
        {
            var f = Path.Combine(Dir, v.Root[0] + ".idx"); if (!File.Exists(f)) return;
            using var r = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20);
            var h = new int[3]; r.ReadExactly(MemoryMarshal.AsBytes<int>(h)); if (h[0] != 0x4D535431) return;
            var s = new Snap { Root = v.Root, Count = h[1], PoolLen = h[2], Off = new int[h[1] + 1], Parent = new int[h[1]], Pool = new char[h[2]] };
            r.ReadExactly(MemoryMarshal.AsBytes<int>(s.Off)); r.ReadExactly(MemoryMarshal.AsBytes<int>(s.Parent)); r.ReadExactly(MemoryMarshal.AsBytes<char>(s.Pool));
            v.Snap = s; v.Saved = File.GetLastWriteTime(f);
        }
        catch (Exception ex) { Log.Write("Index.Load: " + ex.Message); }
    }

    static void Watch(Vol v)
    {
        try
        {
            var w = new FileSystemWatcher(v.Root) { IncludeSubdirectories = true, InternalBufferSize = 65536, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName };
            w.Created += (_, e) => Added(v, e.FullPath);
            w.Deleted += (_, e) => Removed(v, e.FullPath);
            w.Renamed += (_, e) => { Removed(v, e.OldFullPath); Added(v, e.FullPath); };
            w.Error += (_, _) => v.Dirty = true;
            w.EnableRaisingEvents = true; v.W = w;
        }
        catch (Exception ex) { Log.Write("Watch: " + ex.Message); }
    }
    static bool Noise(string p) => p.Contains(@"\$Recycle.Bin\", StringComparison.OrdinalIgnoreCase) || p.StartsWith(Log.Dir, StringComparison.OrdinalIgnoreCase);
    static void Each(Vol v, Action<Delta> a) { a(v.D); if (v.Next is { } n) a(n); }
    static void Added(Vol v, string p)
    {
        if (Noise(p)) return;
        bool dir = Directory.Exists(p);
        Each(v, d => { d.Added[p] = dir; d.Gone.TryRemove(p, out _); if (d.Added.Count > 300_000) v.Dirty = true; });
        // cả thư mục được chuyển tới: ghi nhận luôn các mục bên trong
        if (dir) Task.Run(() => { try { foreach (var e in new DirectoryInfo(p).EnumerateFileSystemInfos("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint }).Take(100_000)) { bool x = e is DirectoryInfo; Each(v, d => d.Added[e.FullName] = x); } } catch { } });
    }
    static void Removed(Vol v, string p)
    {
        if (Noise(p)) return;
        Each(v, d => { d.Gone[p] = 0; if (d.Added.TryRemove(p, out var dir) && dir) foreach (var k in d.Added.Keys) if (k.StartsWith(p + "\\", StringComparison.OrdinalIgnoreCase)) d.Added.TryRemove(k, out _); });
    }
    static bool IsGone(Delta d, string p)
    {
        if (d.Gone.IsEmpty) return false;
        for (var x = p; x != null && x.Length > 3; x = Path.GetDirectoryName(x)) { if (d.Added.ContainsKey(x)) return false; if (d.Gone.ContainsKey(x)) return true; }
        return false;
    }

    /// Tìm vị trí của 1 thư mục trong danh mục. -1 = gốc ổ đĩa, -2 = danh mục chưa có thư mục này.
    static int Find(Snap s, string dir)
    {
        int cur = -1;
        foreach (var part in dir[s.Root.Length..].Split('\\', StringSplitOptions.RemoveEmptyEntries))
        {
            int want = (cur + 1) * 2 + 1, i = cur + 1;   // mục con luôn nằm sau thư mục cha
            for (; ; i++)
            {
                int k = Array.IndexOf(s.Parent, want, i, s.Count - i); if (k < 0) return -2;
                i = k; if (s.Name(i).Equals(part, StringComparison.OrdinalIgnoreCase)) break;
            }
            cur = i;
        }
        return cur;
    }
    static bool Within(Snap s, int i, int top) { while (i > top) i = s.Up(i); return i == top; }

    /// Chỉ tìm trong 1 thư mục và các thư mục con. Dùng danh mục nếu có; thư mục chưa có trong danh mục (ổ mạng, USB, vừa chép tới…) thì đọc thẳng trên ổ.
    public static (object[][] hits, int total, double ms) SearchIn(string q, string dir, int limit, CancellationToken stop)
    {
        var sw = Stopwatch.StartNew();
        var toks = q.Split(' ', StringSplitOptions.RemoveEmptyEntries).OrderByDescending(t => t.Length).ToArray();
        if (toks.Length == 0) return (Array.Empty<object[]>(), 0, 0);
        string pre = dir.EndsWith('\\') ? dir : dir + "\\";
        var found = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        void Walk(bool deep)
        {
            var opt = new EnumerationOptions { RecurseSubdirectories = deep, AttributesToSkip = deep ? FileAttributes.ReparsePoint : 0, IgnoreInaccessible = true, BufferSize = 65536 };
            try
            {
                foreach (var (p, d) in new FileSystemEnumerable<(string, bool)>(dir, (ref FileSystemEntry e) => (e.ToFullPath(), e.IsDirectory), opt) { ShouldIncludePredicate = (ref FileSystemEntry e) => { stop.ThrowIfCancellationRequested(); return All(e.FileName, toks); } }) found[p] = d;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { Log.Write("SearchIn: " + ex.Message); }
        }
        var v = Vols.FirstOrDefault(x => pre.StartsWith(x.Root, StringComparison.OrdinalIgnoreCase)); var s = v?.Snap; var dl = v?.D;
        int top = s == null || s.Count == 0 || IsGone(dl!, dir) || dl!.Added.ContainsKey(dir) ? -2 : Find(s, dir);
        if (top == -2) Walk(true);
        else
        {
            foreach (var e in Hits(s!, toks)) if (e != top && Within(s!, e, top)) { var p = s!.Full(e); if (!IsGone(dl!, p)) found[p] = s.IsDir(e); }
            foreach (var (p, d) in dl!.Added) if (p.StartsWith(pre, StringComparison.OrdinalIgnoreCase) && All(Path.GetFileName(p.AsSpan()), toks)) found[p] = d;
            Walk(false);   // ngay trong thư mục đang mở thì luôn đúng với thực tế
        }
        var o = found.Select(f => (f.Key, f.Value, score: Score(Path.GetFileName(f.Key.AsSpan()), f.Value, toks), near: f.Key.AsSpan(pre.Length).Contains('\\') ? 1 : 0))
            .OrderBy(x => x.near).ThenBy(x => x.score).ThenBy(x => x.Key, StringComparer.OrdinalIgnoreCase).Take(limit).Select(x => new object[] { x.Key, x.Value ? 1 : 0 }).ToArray();
        return (o, found.Count, sw.Elapsed.TotalMilliseconds);
    }

    static int Score(ReadOnlySpan<char> n, bool dir, string[] toks)
    {
        int s = n.Length + (dir ? 0 : 20);
        if (n.StartsWith(toks[^1], StringComparison.OrdinalIgnoreCase) || n.StartsWith(toks[0], StringComparison.OrdinalIgnoreCase)) s -= 200;
        return s;
    }

    /// Mọi mục trong danh mục có tên chứa đủ các từ.
    static List<int> Hits(Snap s, string[] toks)
    {
        int parts = Math.Max(1, Math.Min(Environment.ProcessorCount, s.Count / 20000 + 1)); var res = new List<int>[parts];
        Parallel.For(0, parts, k =>
        {
            var l = res[k] = new(); int a = (int)((long)s.Count * k / parts), b = (int)((long)s.Count * (k + 1) / parts); int pos = s.Off[a], end = s.Off[b];
            while (pos < end)
            {
                int i = ((ReadOnlySpan<char>)s.Pool.AsSpan(pos, end - pos)).IndexOf(toks[0], StringComparison.OrdinalIgnoreCase); if (i < 0) break;
                int e = Array.BinarySearch(s.Off, a, b - a, pos + i); if (e < 0) e = ~e - 1;
                if (toks.Length == 1 || All(s.Name(e), toks)) l.Add(e);
                pos = s.Off[e + 1];
            }
        });
        return res.SelectMany(x => x).ToList();
    }

    /// Tìm trên mọi ổ. Kết quả: [đường dẫn, là thư mục]. Gõ nhiều từ = phải có đủ các từ.
    public static (object[][] hits, int total, double ms) Search(string q, string under, int limit)
    {
        var sw = Stopwatch.StartNew();
        var toks = q.Split(' ', StringSplitOptions.RemoveEmptyEntries).OrderByDescending(t => t.Length).ToArray();
        if (toks.Length == 0) return (Array.Empty<object[]>(), 0, 0);
        var bag = new List<(string path, bool dir, int score)>(); int total = 0;
        foreach (var v in Vols)
        {
            var s = v.Snap; var d = v.D; var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (p, dir) in d.Added) { var n = Path.GetFileName(p.AsSpan()); if (All(n, toks)) { seen.Add(p); bag.Add((p, dir, Score(n, dir, toks))); total++; } }
            if (s == null || s.Count == 0) continue;
            var hit = Hits(s, toks).Select(e => (e, Score(s.Name(e), s.IsDir(e), toks))).ToList(); total += hit.Count;
            foreach (var (e, sc) in hit.OrderBy(x => x.Item2).Take(limit)) { var p = s.Full(e); if (!seen.Contains(p) && !IsGone(d, p)) bag.Add((p, s.IsDir(e), sc)); else total--; }
        }
        var outp = bag.Select(b => (b, near: under.Length > 0 && b.path.StartsWith(under, StringComparison.OrdinalIgnoreCase) ? 0 : 1)).OrderBy(x => x.near).ThenBy(x => x.b.score).ThenBy(x => x.b.path, StringComparer.OrdinalIgnoreCase)
            .Take(limit).Select(x => new object[] { x.b.path, x.b.dir ? 1 : 0 }).ToArray();
        return (outp, total, sw.Elapsed.TotalMilliseconds);
    }
    static bool All(ReadOnlySpan<char> n, string[] toks) { foreach (var t in toks) if (n.IndexOf(t, StringComparison.OrdinalIgnoreCase) < 0) return false; return true; }
}
