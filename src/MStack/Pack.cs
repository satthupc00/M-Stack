using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace MStack;

/// Nén .rar bằng WinRAR có trên máy (app khác không được phép tự tạo .rar), và giải nén .zip .rar .7z .tar.
public static class Pack
{
    public static readonly string? Rar = FindRar();
    static string? FindRar()
    {
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WinRAR");
            if ((k?.GetValue("exe64") ?? k?.GetValue("exe32")) is string p && Path.Combine(Path.GetDirectoryName(p)!, "Rar.exe") is var r && File.Exists(r)) return r;
        }
        catch { }
        return null;
    }

    /// Tên tạm đã phát cho việc khác thì không phát lại, kể cả khi file chưa kịp tạo.
    static readonly HashSet<string> _given = new(StringComparer.OrdinalIgnoreCase);
    static bool Mark(string p) { lock (_given) return _given.Add(p); }
    /// Đưa kết quả về tên chính thức. Việc khác vừa lấy mất tên đó thì chọn tên kế tiếp.
    public static string Put(string from, string to, bool dir = false)
    {
        for (int i = 0; ; i++)
        {
            var p = Free(to, dir);
            try { if (dir) Directory.Move(from, p); else File.Move(from, p); return p; }
            catch (IOException) when (i < 50 && (File.Exists(p) || Directory.Exists(p))) { }
        }
    }
    /// Tên chưa có ai dùng: "ten", "ten (2)", "ten (3)"…
    public static string Free(string path, bool dir = false)
    {
        string d = Path.GetDirectoryName(path)!, ext = dir ? "" : Path.GetExtension(path), n = Path.GetFileName(path)[..^ext.Length];
        for (int i = 2; File.Exists(path) || Directory.Exists(path) || path.Contains(".mstack-tmp") && !Mark(path); i++) path = Path.Combine(d, n + " (" + i + ")" + ext);
        return path;
    }

    public static void RunRar(Job j, Action raise)
    {
        if (Rar == null) { j.Errors.Enqueue("WinRAR is not installed on this computer"); return; }
        var items = new List<string>();
        foreach (var p in j.Items.Select(p => p.TrimEnd('\\'))) if (File.Exists(p) || Directory.Exists(p)) items.Add(p); else j.Errors.Enqueue("No longer there: " + p);
        if (items.Count == 0) return;
        foreach (var p in items) { if (j.Cts.IsCancellationRequested) return; try { j.Total += File.Exists(p) ? new FileInfo(p).Length : new DirectoryInfo(p).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint }).Sum(f => f.Length); } catch { } }
        string dest = Path.Combine(j.Dest, Zip.NameFor(j.Items) + ".rar"), tmp = Free(Path.Combine(j.Dest, Zip.NameFor(j.Items) + ".mstack-tmp.rar")), list = Path.GetTempFileName();
        if (j.State == "scan") j.State = "run"; raise();
        bool ok = false;
        try
        {
            File.WriteAllLines(list, items, Encoding.Unicode);
            var (code, msg) = Proc(j, new[] { "a", "-ep1", "-r", "-y", "-m3", "-cfg-", "-scul", "-x*.mstack-tmp*", "--", tmp, "@" + list });
            if (j.Cts.IsCancellationRequested) return;
            if (code is not (0 or 1) || !File.Exists(tmp)) { j.Errors.Enqueue("WinRAR reported error " + code + (msg.Length > 0 ? ": " + msg : "")); return; }
            if (code == 1) j.Errors.Enqueue("WinRAR skipped some files it couldn't read" + (msg.Length > 0 ? ": " + msg : ""));
            dest = Put(tmp, dest); ok = true; j.Done = j.Total;
            lock (j.Created) j.Created.Add(dest);
        }
        finally { try { File.Delete(list); } catch { } if (!ok) try { File.Delete(tmp); } catch { } }
    }

    static readonly Regex Part = new(@"\.part0*(\d+)\.rar$", RegexOptions.IgnoreCase);
    static readonly string[] Risky = { ".exe", ".msi", ".bat", ".cmd", ".ps1", ".vbs", ".js", ".lnk", ".scr", ".hta", ".com" };

    public static void Extract(Job j, Action raise)
    {
        var items = j.Items.Where(p => !(Part.Match(p) is { Success: true } m && m.Groups[1].Value != "1")).ToArray();   // .rar nhiều phần: chỉ cần mở phần 1
        if (items.Length == 0) { j.Errors.Enqueue("Select part 1 (part1) to extract"); return; }
        long all = 0; foreach (var p in items) try { all += new FileInfo(p).Length; } catch { }
        j.Total = Math.Max(1, all); j.Files = items.Length; if (j.State == "scan") j.State = "run"; raise();
        long before = 0;
        foreach (var p in items)
        {
            if (j.Cts.IsCancellationRequested) return;
            long size = 0; try { size = new FileInfo(p).Length; } catch { }
            One(j, p, before, size); before += size; j.Done = before; j.FilesDone++;
        }
    }

    static void One(Job j, string file, long before, long size)
    {
        var name = Part.Replace(file, ".rar"); name = Path.GetFileNameWithoutExtension(name); if (name.EndsWith(".tar", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
        var tmp = Free(Path.Combine(j.Dest, name + ".mstack-tmp"), true); bool made = false;
        void At(double k) => Interlocked.Exchange(ref j.Done, before + (long)(size * Math.Clamp(k, 0, 1)));
        try
        {
            Directory.CreateDirectory(tmp); made = true;
            if (Rar != null && file.EndsWith(".rar", StringComparison.OrdinalIgnoreCase))
            {
                var (code, msg) = Proc(j, new[] { "x", "-y", "-cfg-", j.Password == null ? "-p-" : "-p" + j.Password, "--", file, tmp + "\\" }, At);
                if (j.Cts.IsCancellationRequested) return;
                if (code == 11 || code != 0 && msg.Contains("password", StringComparison.OrdinalIgnoreCase)) throw new NeedPassword(j.Password != null);
                if (code != 0) j.Errors.Enqueue(Path.GetFileName(file) + ": WinRAR reported error " + code + (msg.Length > 0 ? ": " + msg : ""));
            }
            else if (!Unpack.Run(file, tmp, j.Password, (d, t) => { At(t > 0 ? (double)d / t : 0); if (!j.Gate.IsSet) try { j.Gate.Wait(j.Cts.Token); } catch { } return !j.Cts.IsCancellationRequested; }, j.Errors.Enqueue)) return;

            Mark(file, tmp);
            var top = Directory.GetFileSystemEntries(tmp); if (top.Length == 0) return;
            // bên trong chỉ có 1 mục thì đưa thẳng ra, khỏi lồng 2 lớp thư mục
            bool one = top.Length == 1, dir = !one || Directory.Exists(top[0]);
            var to = Path.Combine(j.Dest, one ? Path.GetFileName(top[0]) : name);
            to = Put(one ? top[0] : tmp, to, dir);
            lock (j.Created) j.Created.Add(to);
        }
        catch (NeedPassword ex) { j.AskPassword.Add(file); j.Errors.Enqueue(Path.GetFileName(file) + ": " + ex.Message); }
        catch (UnauthorizedAccessException) { j.Errors.Enqueue("No permission to write here: " + j.Dest); }
        catch (Exception ex) { Log.Write("Extract: " + ex); j.Errors.Enqueue(Path.GetFileName(file) + ": couldn't be read, the file may be damaged"); }
        finally { if (made) try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { } }
    }

    /// File nén tải từ mạng: giữ cảnh báo của Windows cho các file chạy được bên trong.
    static void Mark(string file, string dir)
    {
        try
        {
            if (!File.Exists(file + ":Zone.Identifier")) return; var z = File.ReadAllBytes(file + ":Zone.Identifier");
            foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories)) if (Risky.Contains(Path.GetExtension(f).ToLowerInvariant())) File.WriteAllBytes(f + ":Zone.Identifier", z);
        }
        catch { }
    }

    [DllImport("ntdll.dll")] static extern int NtSuspendProcess(IntPtr h);
    [DllImport("ntdll.dll")] static extern int NtResumeProcess(IntPtr h);

    /// Chạy Rar.exe ẩn, đọc % nó in ra, tạm dừng / hủy theo hàng chờ.
    static (int code, string msg) Proc(Job j, string[] args, Action<double>? at = null)
    {
        at ??= k => Interlocked.Exchange(ref j.Done, (long)(j.Total * Math.Clamp(k, 0, 1)));
        var i = new ProcessStartInfo(Rar!) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true };
        foreach (var a in args) i.ArgumentList.Add(a);
        using var p = Process.Start(i)!; p.StandardInput.Close();
        try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
        var err = new StringBuilder();
        var e = Task.Run(() => { string? l; while ((l = p.StandardError.ReadLine()) != null) if (l.Trim().Length > 0 && err.Length < 400) err.Append(l.Trim()).Append(' '); });
        var o = Task.Run(() =>
        {
            var b = new char[4096]; string tail = ""; double max = 0;
            for (int n; (n = p.StandardOutput.Read(b, 0, b.Length)) > 0;)
            {
                tail += new string(b, 0, n);
                foreach (Match m in Regex.Matches(tail, @"(?<!\d)(\d{1,3})%")) { double k = int.Parse(m.Groups[1].Value) / 100.0; if (k > max && k <= 1) max = k; }
                at(max); if (tail.Length > 8) tail = tail[^8..];
            }
        });
        bool held = false;
        while (!p.WaitForExit(100))
        {
            if (j.Cts.IsCancellationRequested) { try { p.Kill(true); } catch { } p.WaitForExit(5000); break; }
            if (j.Gate.IsSet == held) { held = !held; try { _ = held ? NtSuspendProcess(p.Handle) : NtResumeProcess(p.Handle); } catch { } }
        }
        Task.WaitAll(new[] { o, e }, 3000);
        return (p.HasExited ? p.ExitCode : 255, err.ToString().Trim());
    }
}
