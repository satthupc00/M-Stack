using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace MStack;

/// Chép file lớn: đọc / ghi từng khối to (đã đo: nhanh hơn CopyFileEx khoảng 7% trên cùng 1 HDD).
/// Cùng 1 ổ HDD: đọc hẳn 1 khối lớn rồi mới ghi, để đầu từ không phải chạy qua chạy lại liên tục.
/// Khác ổ: vừa đọc khối sau vừa ghi khối trước.
public static unsafe class BigCopy
{
    const int Align = 4096;
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct STREAM { public long Size; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 296)] public string Name; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr FindFirstStreamW(string f, int level, out STREAM s, int flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool FindNextStreamW(IntPtr h, out STREAM s);
    [DllImport("kernel32.dll")] static extern bool FindClose(IntPtr h);

    /// File có dữ liệu phụ / kiểu đặc biệt thì để Windows tự chép cho đủ.
    public static bool Can(string src, string dst)
    {
        try
        {
            if (dst.StartsWith(@"\\") || src.StartsWith(@"\\")) return false;
            if ((File.GetAttributes(src) & (FileAttributes.Encrypted | FileAttributes.Compressed | FileAttributes.SparseFile | FileAttributes.ReparsePoint | FileAttributes.Offline)) != 0) return false;
            var h = FindFirstStreamW(Native.Long(src), 0, out var s, 0); if (h == -1) return false;
            try { do { if (s.Name != "::$DATA" && s.Name != ":Zone.Identifier:$DATA") return false; } while (FindNextStreamW(h, out s)); } finally { FindClose(h); }
            return new DriveInfo(dst[..1]).DriveFormat == "NTFS";
        }
        catch { return false; }
    }

    /// step(n): báo đã chép thêm n byte, trả về false để dừng. Trả về false nếu bị dừng; lỗi thì ném ra.
    public static bool Run(string src, string dst, long size, bool replace, bool sameHdd, Func<long, bool> step)
    {
        int block = sameHdd ? 64 << 20 : 8 << 20;
        byte* a = (byte*)NativeMemory.AlignedAlloc((nuint)block, Align), b = sameHdd ? null : (byte*)NativeMemory.AlignedAlloc((nuint)block, Align);
        string S = Native.Long(src), D = Native.Long(dst); bool made = false, whole = false;
        try
        {
            using (var r = File.OpenHandle(S, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, FileOptions.SequentialScan))
            using (var w = File.OpenHandle(D, replace ? FileMode.Create : FileMode.CreateNew, FileAccess.Write, FileShare.None, FileOptions.None, (size + Align - 1) / Align * Align))
            {
                made = true;   // file đích do chính mình vừa tạo
                byte* cur = a, next = b; long pos = 0; int n = Read(r, cur, block, 0, size);
                while (pos < size)
                {
                    if (n <= 0) throw new EndOfStreamException("The source file changed while it was being copied");
                    Task<int>? ahead = null; long np = pos + n; byte* nx = next;
                    if (b != null && np < size) { ahead = Task.Run(() => Read(r, nx, block, np, size)); }
                    try { Write(w, cur, (n + Align - 1) / Align * Align, pos); }
                    catch { try { ahead?.Wait(); } catch { } throw; }
                    pos = np;
                    bool go = step(n);
                    if (b != null) { if (ahead != null) n = ahead.GetAwaiter().GetResult(); byte* t = cur; cur = next; next = t; }
                    else if (go && pos < size) n = Read(r, cur, block, pos, size);
                    if (!go) return false;
                }
            }
            using (var t = File.OpenHandle(D, FileMode.Open, FileAccess.Write, FileShare.None)) RandomAccess.SetLength(t, size);
            try { if (File.Exists(S + ":Zone.Identifier")) File.WriteAllBytes(D + ":Zone.Identifier", File.ReadAllBytes(S + ":Zone.Identifier")); } catch { }
            File.SetLastWriteTimeUtc(D, File.GetLastWriteTimeUtc(S));
            File.SetAttributes(D, File.GetAttributes(S));
            return whole = true;
        }
        finally
        {
            if (made && !whole) try { File.Delete(D); } catch { }
            NativeMemory.AlignedFree(a); if (b != null) NativeMemory.AlignedFree(b);
        }
    }

    static int Read(SafeFileHandle h, byte* p, int n, long pos, long size)
    {
        int got = 0;
        while (got < n && pos + got < size)
        {
            int k = RandomAccess.Read(h, new Span<byte>(p + got, n - got), pos + got); if (k == 0) break;
            got += k; if (k % Align != 0) break;
        }
        return (int)Math.Min(got, size - pos);
    }
    static void Write(SafeFileHandle h, byte* p, int n, long pos) => RandomAccess.Write(h, new ReadOnlySpan<byte>(p, n), pos);
}
