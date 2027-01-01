using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MStack;

/// Một lượt copy / move trong hàng chờ.
public sealed class Job
{
    static int _n;
    public readonly int Id = Interlocked.Increment(ref _n);
    public required string[] Items; public required string Dest; public required bool Move;
    /// over = ghi đè / gộp, both = giữ cả hai, skip = bỏ qua
    public string Conflict = "both";
    public string State = "wait";   // wait | scan | run | pause | done | cancel | error
    public long Total, Done; public int Files, FilesDone;
    public readonly ConcurrentQueue<string> Errors = new();
    public readonly List<string> Created = new();
    public IntPtr Owner;
    public readonly ManualResetEventSlim Gate = new(true);
    public readonly CancellationTokenSource Cts = new();
    public Task Task = Task.CompletedTask;
    public double Speed; long _lastDone; long _lastTick;

    public string Title => Items.Length == 1 ? Path.GetFileName(Items[0].TrimEnd('\\')) : Items.Length + " mục";
    public void Tick()
    {
        long now = Stopwatch.GetTimestamp(), d = Interlocked.Read(ref Done);
        if (_lastTick != 0)
        {
            double s = (d - _lastDone) / Math.Max(.001, Stopwatch.GetElapsedTime(_lastTick, now).TotalSeconds);
            Speed = Speed == 0 ? s : Speed * .7 + s * .3;
        }
        _lastTick = now; _lastDone = d;
    }
}

public static class Jobs
{
    static readonly List<Job> All = new();
    static readonly SemaphoreSlim Slots = new(2);
    public static event Action? Changed;
    static System.Threading.Timer? _timer;
    public static bool Busy { get { lock (All) return All.Any(j => j.State is "wait" or "scan" or "run" or "pause"); } }

    public static object[] View()
    {
        lock (All) return All.Select(j => (object)new
        {
            id = j.Id, title = j.Title, dest = j.Dest, move = j.Move, state = j.State, total = j.Total, done = Interlocked.Read(ref j.Done),
            files = j.Files, filesDone = j.FilesDone, speed = j.State == "run" ? j.Speed : 0, errors = j.Errors.Take(20).ToArray(), errorCount = j.Errors.Count
        }).ToArray();
    }

    static void Raise() => Changed?.Invoke();

    public static Job Add(string[] items, string dest, bool move, string conflict, IntPtr owner)
    {
        var j = new Job { Items = items, Dest = dest, Move = move, Conflict = conflict, Owner = owner };
        lock (All) { All.RemoveAll(x => x.State is "done" or "cancel" && x.Errors.IsEmpty); All.Add(j); }
        _timer ??= new System.Threading.Timer(_ =>
        {
            bool any = false;
            lock (All) foreach (var x in All) if (x.State is "run" or "scan") { x.Tick(); any = true; }
            if (any) Raise();
        }, null, 200, 200);
        Raise();
        j.Task = Task.Factory.StartNew(() => Run(j), TaskCreationOptions.LongRunning);
        return j;
    }

    public static void Act(int id, string act)
    {
        Job? j; lock (All) j = All.FirstOrDefault(x => x.Id == id);
        if (j == null) return;
        if (act == "pause" && j.State == "run") { j.State = "pause"; j.Gate.Reset(); }
        else if (act == "resume" && j.State == "pause") { j.State = "run"; j.Gate.Set(); }
        else if (act == "cancel") { j.Cts.Cancel(); j.Gate.Set(); }
        else if (act == "clear") lock (All) All.RemoveAll(x => x.Id == id && x.State is "done" or "cancel" or "error");
        Raise();
    }
    public static void CancelAll() { Job[] a; lock (All) a = All.ToArray(); foreach (var j in a) { j.Cts.Cancel(); j.Gate.Set(); } Task.WaitAll(a.Select(j => j.Task).ToArray(), 3000); }

    sealed record Item(string Src, string Dst, long Size, bool Replace);

    static void Run(Job j)
    {
        try { Slots.Wait(j.Cts.Token); } catch { j.State = "cancel"; Raise(); return; }
        try
        {
            j.State = "scan"; Raise();
            Directory.CreateDirectory(j.Dest);
            var files = new List<Item>(); var srcDirs = new List<string>(); var dirTimes = new List<(string src, string dst)>();
            foreach (var raw in j.Items)
            {
                if (j.Cts.IsCancellationRequested) break;
                var src = raw.Length > 3 ? raw.TrimEnd('\\') : raw;
                bool dir = Directory.Exists(src);
                if (!dir && !File.Exists(src)) { j.Errors.Enqueue("Không còn: " + src); continue; }
                if (dir && (j.Dest + "\\").StartsWith(src + "\\", StringComparison.OrdinalIgnoreCase)) { j.Errors.Enqueue("Không thể chép thư mục vào chính nó: " + src); continue; }
                var dst = Path.Combine(j.Dest, Path.GetFileName(src));
                bool same = string.Equals(src, dst, StringComparison.OrdinalIgnoreCase);
                if (same && j.Move) continue;
                bool exists = File.Exists(dst) || Directory.Exists(dst), typeClash = exists && dir != Directory.Exists(dst);
                if (exists && !same && j.Conflict == "skip") continue;
                if (exists && (same || typeClash || j.Conflict == "both")) { dst = Files.Unique(dst, dir); exists = false; }
                lock (j.Created) j.Created.Add(dst);

                // Cùng ổ đĩa: chỉ đổi chỗ, gần như tức thì
                if (j.Move && !exists && SameVolume(src, dst) && Native.MoveFileEx(Native.Long(src), Native.Long(dst), 0)) continue;
                if (!dir) { Add(j, files, src, dst, new FileInfo(src).Length, exists); continue; }
                bool link = (File.GetAttributes(src) & FileAttributes.ReparsePoint) != 0;
                if (link) { j.Errors.Enqueue("Bỏ qua thư mục liên kết: " + src); continue; }
                Scan(j, src, dst, files, srcDirs, dirTimes);
            }
            if (!j.Cts.IsCancellationRequested) { if (j.State == "scan") j.State = "run"; Raise(); CopyAll(j, files); }
            if (!j.Cts.IsCancellationRequested)
            {
                foreach (var (s, d) in Enumerable.Reverse(dirTimes)) try { Directory.SetLastWriteTimeUtc(d, Directory.GetLastWriteTimeUtc(s)); } catch { }
                // Move khác ổ: thư mục gốc chỉ xoá khi đã trống (nghĩa là mọi file đã chép xong)
                if (j.Move) foreach (var d in Enumerable.Reverse(srcDirs)) try { if (!Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d); } catch { }
            }
            j.State = j.Cts.IsCancellationRequested ? "cancel" : j.Errors.IsEmpty ? "done" : "error";
        }
        catch (UnauthorizedAccessException) { Elevated(j); }
        catch (Exception ex) { j.Errors.Enqueue(ex.Message); j.State = "error"; Log.Write("Job: " + ex); }
        finally { Slots.Release(); Raise(); App.Ui.Post(_ => App.Broadcast(new { type = "jobDone", id = j.Id, move = j.Move, title = j.Title, state = j.State, dest = j.Dest, created = j.Created, errors = j.Errors.Count }), null); }
    }

    /// Nơi cần quyền Admin (vd Program Files): nhờ Windows làm, Windows sẽ tự hỏi quyền.
    static void Elevated(Job j)
    {
        try
        {
            ushort f = (ushort)(0x40 | 0x200 | (j.Conflict == "both" ? 0x8 : 0));
            var (code, ab) = Native.ShellOp(j.Owner, j.Move ? Native.Op.Move : Native.Op.Copy, j.Items, j.Dest, f).Result;
            j.State = ab || code == 1223 ? "cancel" : code == 0 ? "done" : "error";
            if (j.State == "error") j.Errors.Enqueue("Windows báo lỗi " + code);
        }
        catch (Exception ex) { j.State = "error"; j.Errors.Enqueue(ex.Message); }
    }

    static bool SameVolume(string a, string b) => string.Equals(Path.GetPathRoot(a), Path.GetPathRoot(b), StringComparison.OrdinalIgnoreCase);
    static void Add(Job j, List<Item> l, string s, string d, long size, bool rep) { l.Add(new(s, d, size, rep)); j.Files++; j.Total += size; }

    static void Scan(Job j, string src, string dst, List<Item> files, List<string> srcDirs, List<(string, string)> times)
    {
        var st = new Stack<(string, string)>(); st.Push((src, dst));
        while (st.Count > 0 && !j.Cts.IsCancellationRequested)
        {
            var (s, d) = st.Pop();
            bool had = Directory.Exists(d);
            Directory.CreateDirectory(d); srcDirs.Add(s); times.Add((s, d));
            try
            {
                foreach (var e in new DirectoryInfo(s).EnumerateFileSystemInfos("*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false }))
                {
                    var t = Path.Combine(d, e.Name);
                    if (e is FileInfo f) { bool x = had && File.Exists(t); if (x && j.Conflict == "skip") continue; Add(j, files, f.FullName, t, f.Length, x); }
                    else if ((e.Attributes & FileAttributes.ReparsePoint) != 0) j.Errors.Enqueue("Bỏ qua thư mục liên kết: " + e.FullName);
                    else st.Push((e.FullName, t));
                }
            }
            catch (Exception ex) { j.Errors.Enqueue(s + ": " + ex.Message); }
        }
    }

    const long Big = 32L << 20;

    static void CopyAll(Job j, List<Item> files)
    {
        if (files.Count == 0) return;
        bool hdd = Native.IsHdd(files[0].Src) || Native.IsHdd(files[0].Dst);
        // File nhỏ: nhiều luồng cùng lúc (SSD). File lớn: từng file một, bỏ qua bộ nhớ đệm để đạt tốc độ tối đa của ổ.
        var small = files.Where(f => f.Size < Big); var big = files.Where(f => f.Size >= Big);
        var po = new ParallelOptions { MaxDegreeOfParallelism = hdd ? 2 : Math.Clamp(Environment.ProcessorCount, 4, 12) };
        if (Parallel.ForEach(Partitioner.Create(small, EnumerablePartitionerOptions.NoBuffering), po, (f, s) => { if (j.Cts.IsCancellationRequested) s.Stop(); else CopyOne(j, f); }).IsCompleted)
            foreach (var f in big) { if (j.Cts.IsCancellationRequested) return; CopyOne(j, f); }
    }

    static void CopyOne(Job j, Item f)
    {
        try { j.Gate.Wait(j.Cts.Token); } catch { return; }
        // Gộp thư mục trên cùng ổ: chỉ đổi chỗ từng file
        if (j.Move && SameVolume(f.Src, f.Dst) && Native.MoveFileEx(Native.Long(f.Src), Native.Long(f.Dst), f.Replace ? 1u : 0u)) { Interlocked.Add(ref j.Done, f.Size); Interlocked.Increment(ref j.FilesDone); return; }
        // Ghi đè: chép ra file tạm trước, xong xuôi mới thay file cũ, lỡ lỗi giữa chừng thì file cũ vẫn nguyên
        var target = f.Replace ? f.Dst + ".mstack-tmp" : f.Dst;
        long counted = 0; int cancel = 0;
#if DEBUG
        if (Mode == 0)
#endif
        if (f.Size >= Big && BigCopy.Can(f.Src, f.Dst))
        {
            string? fail = null; bool done = false;
            try { done = BigCopy.Run(f.Src, target, f.Size, f.Replace, Native.IsHdd(f.Src) && Native.SameDisk(f.Src, f.Dst), n => { Interlocked.Add(ref j.Done, n); counted += n; if (!j.Gate.IsSet) try { j.Gate.Wait(j.Cts.Token); } catch { } return !j.Cts.IsCancellationRequested; }); }
            catch (Exception ex) { fail = ex.Message; }
            if (done) try { Commit(j, f, target, counted); return; } catch (Exception ex) { fail = ex.Message; }
            if (f.Replace) try { File.Delete(target); } catch { }
            if (fail != null && !j.Cts.IsCancellationRequested) { Interlocked.Add(ref j.Done, f.Size - counted); j.Errors.Enqueue(f.Src + ": " + fail); }
            return;
        }
        uint unbuf = f.Size >= 256L << 20 ? 0x1000u : 0u;
#if DEBUG
        if (Mode == 2) unbuf = 0;
#endif
        Native.CopyProgress cb = (total, done, _, _, _, _, _, _, _) =>
        {
            Interlocked.Add(ref j.Done, done - counted); counted = done;
            if (!j.Gate.IsSet) try { j.Gate.Wait(j.Cts.Token); } catch { }
            return j.Cts.IsCancellationRequested ? 1u : 0u;
        };
        bool ok = Native.CopyFileEx(Native.Long(f.Src), Native.Long(target), cb, IntPtr.Zero, ref cancel, (f.Replace ? 0u : 1u) | unbuf);
        int err = ok ? 0 : Marshal.GetLastWin32Error();
        if (ok) try { Commit(j, f, target, counted); return; } catch (Win32Exception ex) { err = ex.NativeErrorCode; }
        if (f.Replace) try { File.Delete(target); } catch { }
        if (!j.Cts.IsCancellationRequested) { Interlocked.Add(ref j.Done, f.Size - counted); j.Errors.Enqueue(f.Src + ": " + new Win32Exception(err).Message); }
    }

#if DEBUG
    public static int Mode;   // để đo: 0 = bộ copy của M Stack, 1 = CopyFileEx không đệm, 2 = CopyFileEx thường
#endif

    /// Bản sao đã đủ: thay file cũ (nếu ghi đè), rồi xoá file gốc (nếu là move).
    static void Commit(Job j, Item f, string target, long counted)
    {
        if (f.Replace)
        {
            try { var a = File.GetAttributes(f.Dst); if ((a & FileAttributes.ReadOnly) != 0) File.SetAttributes(f.Dst, a & ~FileAttributes.ReadOnly); } catch { }
            if (!Native.MoveFileEx(Native.Long(target), Native.Long(f.Dst), 1)) throw new Win32Exception();
        }
        Interlocked.Add(ref j.Done, f.Size - counted); Interlocked.Increment(ref j.FilesDone);
        if (j.Move)
            try
            {
                // chỉ xoá file gốc khi bản mới đã đủ dung lượng
                if (new FileInfo(f.Dst).Length != new FileInfo(f.Src).Length) throw new IOException("dung lượng bản sao không khớp, giữ lại file gốc");
                var a = File.GetAttributes(f.Src); if ((a & FileAttributes.ReadOnly) != 0) File.SetAttributes(f.Src, a & ~FileAttributes.ReadOnly);
                File.Delete(f.Src);
            }
            catch (Exception ex) { j.Errors.Enqueue(f.Src + ": " + ex.Message); }
    }
}
