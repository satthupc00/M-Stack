using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Windows.Data.Pdf;
using Windows.Storage;
using Windows.Storage.Streams;

namespace MStack;

/// Thumbnail + icon + trang PDF + PSD, phục vụ cho giao diện qua địa chỉ https://img.mstack/...
public static class Thumbs
{
    /// Kích thước ảnh [rộng, cao], chỉ đọc phần đầu file nên nhanh cả với ảnh lớn.
    public static async Task<int[]?> Dim(string path)
    {
        try
        {
            using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var h = new byte[26]; var x = Path.GetExtension(path).ToLowerInvariant();
            if (x is ".psd" or ".psb") { f.ReadExactly(h); return new[] { h[18] << 24 | h[19] << 16 | h[20] << 8 | h[21], h[14] << 24 | h[15] << 16 | h[16] << 8 | h[17] }; }
            if (x == ".tga") { f.ReadExactly(h); return new[] { h[12] | h[13] << 8, h[14] | h[15] << 8 }; }
            var d = await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(f.AsRandomAccessStream());
            return new[] { (int)d.OrientedPixelWidth, (int)d.OrientedPixelHeight };
        }
        catch { return null; }
    }

    static readonly BlockingCollection<Action> Q = new(new ConcurrentStack<Action>());   // xem cái mới nhất trước
    static readonly ConcurrentDictionary<string, byte[]> Icons = new(StringComparer.OrdinalIgnoreCase);
    static readonly string[] ImageExt = { ".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp", ".psd", ".tif", ".tiff" };
    static readonly string[] OwnIcon = { ".exe", ".ico", ".lnk", ".cur", ".scr", ".url" };

    static Thumbs()
    {
        for (int i = 0; i < Math.Clamp(Environment.ProcessorCount / 2, 3, 8); i++)
        {
            var t = new Thread(() => { foreach (var a in Q.GetConsumingEnumerable()) try { a(); } catch (Exception ex) { Log.Write("Thumb: " + ex.Message); } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
            t.SetApartmentState(ApartmentState.STA); t.Start();
        }
    }

    static Task<byte[]?> Run(Func<byte[]?> f)
    {
        var tcs = new TaskCompletionSource<byte[]?>(TaskCreationOptions.RunContinuationsAsynchronously);
        Q.Add(() => { try { tcs.SetResult(f()); } catch { tcs.SetResult(null); } });
        return tcs.Task;
    }

    // ---- file đang được đọc để làm thumbnail. Trước khi xóa / đổi tên phải đợi đọc xong, không thì Windows báo "đang được dùng"
    static readonly ConcurrentDictionary<object, string> Reading = new();
    static readonly ConcurrentDictionary<object, string[]> Held = new();
    static bool Under(string p, string[] dirs) => dirs.Any(d => (p.TrimEnd('\\') + "\\").StartsWith(d, StringComparison.OrdinalIgnoreCase));
    static byte[]? Read(string path, Func<byte[]?> f)
    {
        var k = new object(); Reading[k] = path;
        try { return Held.Values.Any(h => Under(path, h)) ? null : f(); } finally { Reading.TryRemove(k, out _); }
    }
    static async Task<byte[]?> ReadAsync(string path, Func<Task<byte[]?>> f)
    {
        var k = new object(); Reading[k] = path;
        try { return Held.Values.Any(h => Under(path, h)) ? null : await f(); } finally { Reading.TryRemove(k, out _); }
    }
    sealed class Hold(object key) : IDisposable { public void Dispose() => Held.TryRemove(key, out _); }
    /// Tạm ngừng đọc các mục này cho tới khi Dispose, và đợi lượt đang đọc dở (tối đa 3 giây).
    public static async Task<IDisposable> Pause(IEnumerable<string> paths)
    {
        var k = new object(); var l = paths.Select(p => p.TrimEnd('\\') + "\\").ToArray(); Held[k] = l;
        for (int i = 0; i < 150 && Reading.Values.Any(p => Under(p, l)); i++) await Task.Delay(20);
        return new Hold(k);
    }

    public static Task<byte[]?> Get(string kind, string path, int size, int page) => kind switch
    {
        "t" => Run(() => Thumb(path, size)),
        "i" => Run(() => Read(path, () => Icon(path, size))),
        "peek" => Run(() => Peek(path, size)),
        "psd" => Run(() => Read(path, () => Encode(Psd.Read(path, 4096)))),
        "pdf" => ReadAsync(path, () => Pdf(path, page, size)),
        _ => Task.FromResult<byte[]?>(null)
    };

    static byte[]? Thumb(string path, int size) => Read(path, () => ThumbOf(path, size));
    static byte[]? ThumbOf(string path, int size)
    {
        if (path.EndsWith(".psd", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".psb", StringComparison.OrdinalIgnoreCase)) return Cached(path, size, () => Encode(Shrink(Psd.Read(path, size * 2), size)));
        return Shell(path, size, 0x8);   // THUMBNAILONLY, kho thumbnail của Windows tự nhớ
    }

    static byte[]? Icon(string path, int size)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant(); bool own = OwnIcon.Contains(ext); var key = (own ? path : ext) + size;
        if (Icons.TryGetValue(key, out var b)) return b;
        b = Shell(path, size, 0x4);
        if (b != null && Icons.Count < 3000) Icons[key] = b;
        return b;
    }

    /// Ảnh đầu tiên trong thư mục, để hiện ló ra trên icon thư mục.
    static byte[]? Peek(string dir, int size)
    {
        var f = Directory.EnumerateFiles(dir).Take(200).FirstOrDefault(x => ImageExt.Contains(Path.GetExtension(x).ToLowerInvariant()));
        return f == null ? null : Thumb(f, size);
    }

    static byte[]? Shell(string path, int size, int flags)
    {
        var iid = typeof(IShellItemImageFactory).GUID;
        if (Native.SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out var o) != 0 || o == null) return null;
        try
        {
            if (((IShellItemImageFactory)o).GetImage(new SIZE { W = size, H = size }, flags, out var h) != 0) return null;
            try { using var bmp = FromHbitmap(h); return Encode(bmp, false); } finally { Native.DeleteObject(h); }
        }
        finally { Marshal.ReleaseComObject(o); }
    }

    [StructLayout(LayoutKind.Sequential)] struct BMI { public int Size, W, H; public short Planes, Bits; public int Comp, ImgSize, X, Y, Used, Imp; public int C0, C1, C2; }
    [StructLayout(LayoutKind.Sequential)] struct BITMAP { public int Type, W, H, WB; public short Planes, Bits; public IntPtr Ptr; }
    [DllImport("gdi32.dll")] static extern int GetObject(IntPtr h, int n, out BITMAP b);
    [DllImport("gdi32.dll")] static extern int GetDIBits(IntPtr dc, IntPtr bmp, uint start, uint lines, IntPtr bits, ref BMI bi, uint usage);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);

    static unsafe Bitmap FromHbitmap(IntPtr h)
    {
        GetObject(h, Marshal.SizeOf<BITMAP>(), out var b);
        var bmp = new Bitmap(b.W, b.H, PixelFormat.Format32bppPArgb); var d = bmp.LockBits(new(0, 0, b.W, b.H), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
        var bi = new BMI { Size = 40, W = b.W, H = -b.H, Planes = 1, Bits = 32 }; var dc = GetDC(IntPtr.Zero);
        GetDIBits(dc, h, 0, (uint)b.H, d.Scan0, ref bi, 0); ReleaseDC(IntPtr.Zero, dc);
        // ảnh không có kênh trong suốt thì alpha toàn 0 → coi là đặc
        uint* p = (uint*)d.Scan0; int n = b.W * b.H; bool any = false;
        for (int i = 0; i < n; i++) if (p[i] >> 24 != 0) { any = true; break; }
        if (!any) for (int i = 0; i < n; i++) p[i] |= 0xFF000000;
        bmp.UnlockBits(d); return bmp;
    }

    static readonly ImageCodecInfo Jpg = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
    static unsafe bool Opaque(Bitmap b)
    {
        if (b.PixelFormat == PixelFormat.Format24bppRgb) return true;
        var d = b.LockBits(new(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); bool ok = true;
        for (int y = 0; y < b.Height && ok; y++) { uint* p = (uint*)(d.Scan0 + y * d.Stride); for (int x = 0; x < b.Width; x++) if (p[x] >> 24 != 255) { ok = false; break; } }
        b.UnlockBits(d); return ok;
    }
    static byte[]? Encode(Bitmap? b, bool dispose = true)
    {
        if (b == null) return null;
        try
        {
            var ms = new MemoryStream();
            if (b.Width > 64 && Opaque(b)) { using var ep = new EncoderParameters(1); ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 90L); b.Save(ms, Jpg, ep); } else b.Save(ms, ImageFormat.Png);
            return ms.ToArray();
        }
        finally { if (dispose) b.Dispose(); }
    }
    static Bitmap? Shrink(Bitmap? b, int size)
    {
        if (b == null) return null;
        double k = Math.Min(1, (double)size / Math.Max(b.Width, b.Height)); if (k >= 1) return b;
        var r = new Bitmap(Math.Max(1, (int)(b.Width * k)), Math.Max(1, (int)(b.Height * k)), PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(r)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(b, 0, 0, r.Width, r.Height); }
        b.Dispose(); return r;
    }

    static byte[]? Cached(string path, int size, Func<byte[]?> make)
    {
        var fi = new FileInfo(path); var key = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes($"{path.ToLowerInvariant()}|{fi.Length}|{fi.LastWriteTimeUtc.Ticks}|{size}")));
        var f = Path.Combine(Log.Dir, "thumbs", key);
        try { if (File.Exists(f)) return File.ReadAllBytes(f); } catch { }
        var b = make();
        if (b != null) try { Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllBytes(f, b); } catch { }
        return b;
    }

    // ---- PDF (bộ đọc có sẵn của Windows 10)
    static (string path, long stamp, PdfDocument doc)? _pdf; static readonly SemaphoreSlim PdfGate = new(1);
    static async Task<PdfDocument> OpenPdf(string path)
    {
        long st = File.GetLastWriteTimeUtc(path).Ticks;
        if (_pdf is { } c && c.path == path && c.stamp == st) return c.doc;
        // đọc hết vào bộ nhớ rồi thả file ra, để không khoá file của người dùng
        using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var mem = new InMemoryRandomAccessStream(); var buf = new byte[f.Length]; await f.ReadExactlyAsync(buf); var dw = new DataWriter(mem); dw.WriteBytes(buf); await dw.StoreAsync(); dw.DetachStream(); mem.Seek(0);
        var d = await PdfDocument.LoadFromStreamAsync(mem); _pdf = (path, st, d); return d;
    }
    public static async Task<int> PdfPages(string path) { await PdfGate.WaitAsync(); try { return (int)(await OpenPdf(path)).PageCount; } finally { PdfGate.Release(); } }
    static async Task<byte[]?> Pdf(string path, int page, int width)
    {
        await PdfGate.WaitAsync();
        try
        {
            var d = await OpenPdf(path); using var p = d.GetPage((uint)Math.Clamp(page - 1, 0, (int)d.PageCount - 1));
            using var o = new InMemoryRandomAccessStream(); await p.RenderToStreamAsync(o, new PdfPageRenderOptions { DestinationWidth = (uint)width });
            var ms = new MemoryStream(); await o.AsStreamForRead().CopyToAsync(ms); return ms.ToArray();
        }
        catch (Exception ex) { Log.Write("Pdf: " + ex.Message); return null; }
        finally { PdfGate.Release(); }
    }
}

/// Đọc ảnh gộp (composite) trong file PSD / PSB, không cần cài Photoshop.
public static class Psd
{
    public static Bitmap? Read(string path, int max)
    {
        using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16);
        var h = new byte[26]; f.ReadExactly(h); if (h[0] != '8' || h[1] != 'B' || h[2] != 'P' || h[3] != 'S') return null;
        bool big = h[5] == 2; int ch = BinaryPrimitives.ReadUInt16BigEndian(h.AsSpan(12)), H = I32(h, 14), W = I32(h, 18), depth = BinaryPrimitives.ReadUInt16BigEndian(h.AsSpan(22)), mode = BinaryPrimitives.ReadUInt16BigEndian(h.AsSpan(24));
        if (W <= 0 || H <= 0 || depth is not (8 or 16) || mode is not (1 or 3 or 4)) return null;
        f.Seek(U32(f), SeekOrigin.Current); f.Seek(U32(f), SeekOrigin.Current); f.Seek(big ? U64(f) : U32(f), SeekOrigin.Current);
        int comp = U16(f); if (comp > 1) return null;
        int cols = mode switch { 1 => 1, 3 => 3, _ => 4 }, use = Math.Min(ch, cols + (mode == 4 ? 0 : 1)), bpc = depth / 8, rowBytes = W * bpc;
        // bỏ bớt dòng/cột ngay khi đọc để ảnh rất lớn vẫn nhanh và không tốn RAM
        int step = Math.Max(1, (int)Math.Floor((double)Math.Max(W, H) / max)), w = (W + step - 1) / step, hh = (H + step - 1) / step;
        var px = new byte[use][]; for (int c = 0; c < use; c++) px[c] = new byte[w * hh];
        int[]? len = null;
        if (comp == 1) { var t = new byte[ch * H * (big ? 4 : 2)]; f.ReadExactly(t); len = new int[ch * H]; for (int i = 0; i < len.Length; i++) len[i] = big ? I32(t, i * 4) : BinaryPrimitives.ReadUInt16BigEndian(t.AsSpan(i * 2)); }
        var row = new byte[rowBytes]; var pack = new byte[rowBytes * 2 + 64];
        for (int c = 0; c < use; c++)
        {
            long skip = 0;
            for (int y = 0; y < H; y++)
            {
                int n = len == null ? rowBytes : len[c * H + y];
                if (y % step != 0) { skip += n; continue; }
                if (skip > 0) { f.Seek(skip, SeekOrigin.Current); skip = 0; }
                if (len == null) f.ReadExactly(row);
                else { if (n > pack.Length) return null; f.ReadExactly(pack, 0, n); Unpack(pack.AsSpan(0, n), row); }
                int o = y / step * w; for (int x = 0, s = 0; x < w; x++, s += step * bpc) px[c][o + x] = row[s];
            }
            if (skip > 0) f.Seek(skip, SeekOrigin.Current);
        }
        var bmp = new Bitmap(w, hh, PixelFormat.Format32bppArgb); var d = bmp.LockBits(new(0, 0, w, hh), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); var buf = new byte[w * 4];
        for (int y = 0; y < hh; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x; byte r, g, b, a = 255;
                if (mode == 1) { r = g = b = px[0][i]; if (use > 1) a = px[1][i]; }
                else if (mode == 3) { r = px[0][i]; g = use > 1 ? px[1][i] : r; b = use > 2 ? px[2][i] : r; if (use > 3) a = px[3][i]; }
                else { int k = px[3][i]; r = (byte)(px[0][i] * k / 255); g = (byte)(px[1][i] * k / 255); b = (byte)(px[2][i] * k / 255); }
                buf[x * 4] = b; buf[x * 4 + 1] = g; buf[x * 4 + 2] = r; buf[x * 4 + 3] = a;
            }
            Marshal.Copy(buf, 0, d.Scan0 + y * d.Stride, buf.Length);
        }
        bmp.UnlockBits(d); return bmp;
    }
    static void Unpack(ReadOnlySpan<byte> s, Span<byte> d)
    {
        int i = 0, o = 0;
        while (i < s.Length && o < d.Length)
        {
            int n = (sbyte)s[i++];
            if (n >= 0) { n = Math.Min(n + 1, Math.Min(d.Length - o, s.Length - i)); s.Slice(i, n).CopyTo(d[o..]); i += n; o += n; }
            else if (n != -128 && i < s.Length) { int m = Math.Min(1 - n, d.Length - o); d.Slice(o, m).Fill(s[i++]); o += m; }
        }
    }
    static int I32(byte[] b, int o) => BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(o));
    static int U16(Stream f) { Span<byte> b = stackalloc byte[2]; f.ReadExactly(b); return BinaryPrimitives.ReadUInt16BigEndian(b); }
    static long U32(Stream f) { Span<byte> b = stackalloc byte[4]; f.ReadExactly(b); return BinaryPrimitives.ReadUInt32BigEndian(b); }
    static long U64(Stream f) { Span<byte> b = stackalloc byte[8]; f.ReadExactly(b); return BinaryPrimitives.ReadInt64BigEndian(b); }
}
