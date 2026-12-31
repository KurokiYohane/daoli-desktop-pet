// 说的道理桌宠的画图底层：读动画、挑哪一档图、缩放旋转上色一遍过
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

// 一张图的像素，预乘透明度，每个 int 是 ARGB
class Pix
{
    public readonly int W, H; public readonly int[] P, L, R;   // L R：每行有东西的那一段，画的时候两边直接跳过
    public Pix(int w, int h) { W = w; H = h; P = new int[w * h]; L = new int[h]; R = new int[h]; }
    public Pix(Bitmap b) : this(b.Width, b.Height)
    {
        BitmapData d = b.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        for (int y = 0; y < H; y++) Marshal.Copy(d.Scan0 + y * d.Stride, P, y * W, W);
        b.UnlockBits(d); for (int y = 0; y < H; y++) Trim(y);
    }
    public void Trim(int y) { int l = y * W, e = l + W, r = e; while (l < e && P[l] == 0) l++; while (r > l && P[r - 1] == 0) r--; L[y] = l - y * W; R[y] = r - y * W; if (l == e) { L[y] = W; R[y] = 0; } }
    public Bitmap ToBitmap()
    {
        Bitmap b = new Bitmap(W, H, PixelFormat.Format32bppPArgb); BitmapData d = b.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        for (int y = 0; y < H; y++) Marshal.Copy(P, y * W, d.Scan0 + y * d.Stride, W);
        b.UnlockBits(d); return b;
    }

    static unsafe void Clear(int* o, int n) { while (n > 1) { *(long*)o = 0; o += 2; n -= 2; } if (n > 0) *o = 0; }
    static void Span(double from, double step, int size, ref double lo, ref double hi)   // from + step*x 落在图里的那段 x
    {
        double a = -65536 - from, b = size * 65536.0 - from; if (step == 0) { if (a > 0 || b < 0) hi = lo - 1; return; }
        a /= step; b /= step; lo = Math.Max(lo, Math.Min(a, b)); hi = Math.Min(hi, Math.Max(a, b));
    }

    static void Inner(double from, double step, int last, ref double lo, ref double hi)   // from + step*x 落在 [0, last) 里的那段 x
    {
        double a = 1 - from, b = last * 65536.0 - 2 - from; if (step == 0) { if (a > 0 || b < 0) hi = lo - 1; return; } a /= step; b /= step; lo = Math.Max(lo, Math.Min(a, b)); hi = Math.Min(hi, Math.Max(a, b));
    }
    unsafe int Edge(int* src, long u, long v)   // 边上的一个点：出了图的算透明
    {
        int ix = (int)(u >> 16), iy = (int)(v >> 16), W1 = W - 1, H1 = H - 1; if (ix < -1 || iy < -1 || ix > W1 || iy > H1) return 0; bool l = ix >= 0, n = ix < W1, t = iy >= 0, q = iy < H1; int i = iy * W + ix;
        uint a = l && t ? (uint)src[i] : 0, b = n && t ? (uint)src[i + 1] : 0, d = l && q ? (uint)src[i + W] : 0, e = n && q ? (uint)src[i + W + 1] : 0, fx = (uint)(u >> 8) & 255, fy = (uint)(v >> 8) & 255, gx = 256 - fx, gy = 256 - fy;
        uint rb = (((a & 0xFF00FF) * gx + (b & 0xFF00FF) * fx) >> 8 & 0xFF00FF) * gy + (((d & 0xFF00FF) * gx + (e & 0xFF00FF) * fx) >> 8 & 0xFF00FF) * fy;
        uint ag = ((((a >> 8) & 0xFF00FF) * gx + ((b >> 8) & 0xFF00FF) * fx) >> 8 & 0xFF00FF) * gy + ((((d >> 8) & 0xFF00FF) * gx + ((e >> 8) & 0xFF00FF) * fx) >> 8 & 0xFF00FF) * fy; return (int)(rb >> 8 & 0xFF00FF | ag & 0xFF00FF00);
    }

    // 轻量模式下小图要放大一倍多才够大：一个个点算太费，先按一半的格子算好，中间缺的拿左右上下取平均，边上照样是顺的
    [ThreadStatic] static int[] half;
    unsafe void Half(int* to, int stride, int w, int h, double cx, double cy, double bw, double bh, double angle, bool flip, float[] tint)
    {
        int hw = (w + 1) / 2 + 1, hh = (h + 1) / 2 + 1; if (half == null || half.Length < hw * hh || half.Length > 4 * hw * hh + 65536) half = new int[hw * hh + 4096];
        fixed (int* p = half)
        {
            Draw(p, hw, hw, hh, (cx + .5) / 2, (cy + .5) / 2, bw / 2, bh / 2, angle, flip, tint);
            // 先把每一格横着摊成两个点写到隔行上，中间那行拿上下两行一次平均两个点
            int rows = (h + 1) / 2, tail = w / 2;
            for (int j = 0; j < rows; j++)
            {
                uint* a = (uint*)p + j * hw; int* o = to + 2 * j * stride;
                uint a0 = a[0]; ulong* z = (ulong*)o; for (int x = 0; x < tail; x++) { uint a1 = a[x + 1]; if ((a0 | a1) == 0) { z[x] = 0; continue; } z[x] = (ulong)((a0 & a1) + ((a0 ^ a1) >> 1 & 0x7F7F7F7F)) << 32 | a0; a0 = a1; } if ((w & 1) == 1) o[w - 1] = (int)a0;
                if (j == 0) continue; ulong* up = (ulong*)(o - 2 * stride), mid = (ulong*)(o - stride); for (int x = 0; x < tail; x++) { ulong m = up[x], k = z[x]; mid[x] = (m | k) == 0 ? 0 : (m & k) + ((m ^ k) >> 1 & 0x7F7F7F7F7F7F7F7F); } if ((w & 1) == 1) { uint m = (uint)o[w - 1 - 2 * stride], k = (uint)o[w - 1]; o[w - 1 - stride] = (int)((m & k) + ((m ^ k) >> 1 & 0x7F7F7F7F)); }
            }
            if ((h & 1) == 0)   // 最后一行下面没有整行了，跟格子里再下一行平均
            {
                uint* a = (uint*)p + h / 2 * hw; int* o = to + (h - 1) * stride, up = o - stride; for (int x = 0; x < w; x++) { uint k = (x & 1) == 0 ? a[x / 2] : (a[x / 2] & a[x / 2 + 1]) + ((a[x / 2] ^ a[x / 2 + 1]) >> 1 & 0x7F7F7F7F), m = (uint)up[x]; o[x] = (int)((m & k) + ((m ^ k) >> 1 & 0x7F7F7F7F)); }
            }
        }
    }

    // 四个颜色拆进一个 64 位数，一次乘法全混好：比两个两个地乘省一半
    const ulong Mix = 0x00FF00FF00FF00FF;
    [ThreadStatic] static ulong[] rowA, rowB;
    // 正着放大：每行原图只横着缩一回，留着给下面几行用，每个点只剩一次上下混
    unsafe void Upright(int* to, int stride, int w, int h, double cx, double cy, double kx, double ky, int ux)
    {
        if (rowA == null || rowA.Length < w) { rowA = new ulong[w + 64]; rowB = new ulong[w + 64]; } int H1 = H - 1, ia = -9, ib = -9, la = 0, ra = 0, lb = 0, rb = 0; long u0 = (long)((.5 - cx) * kx + W * 32768.0) - 32768;
        fixed (int* src = P) fixed (ulong* f0 = rowA, f1 = rowB)
        {
            ulong* A = f0, B = f1;
            for (int y = 0; y < h; y++)
            {
                int* o = to + y * stride; long v0 = (long)((y + .5 - cy) * ky + H * 32768.0) - 32768; int iy = (int)(v0 >> 16); if (iy < -1 || iy > H1) { Clear(o, w); continue; } int t = Math.Max(0, iy), q = Math.Min(H1, iy + 1);
                if (ia != t) { if (ib == t) { ulong* z = A; A = B; B = z; int k = ia; ia = ib; ib = k; k = la; la = lb; lb = k; k = ra; ra = rb; rb = k; } else { Across(src, t, A, w, u0, ux, out la, out ra); ia = t; } }
                if (ib != q) { Across(src, q, B, w, u0, ux, out lb, out rb); ib = q; }
                int l = ra <= la ? lb : rb <= lb ? la : Math.Min(la, lb), r = Math.Max(ra, rb); if (r <= l) { Clear(o, w); continue; } Clear(o, l); Clear(o + r, w - r); ulong fy = (ulong)(v0 >> 8) & 255, gy = 256 - fy;
                for (int x = l; x < r; x++) { ulong a = A[x], b = B[x]; if ((a | b) == 0) { o[x] = 0; continue; } a = (a * gy + b * fy) >> 8 & Mix; o[x] = (int)(a | a >> 24); }
            }
        }
    }
    unsafe void Across(int* src, int y, ulong* to, int w, long u0, int ux, out int x0, out int x1)
    {
        int l = L[y], n = R[y], W1 = W - 1; if (l >= n) { x0 = x1 = 0; for (int x = 0; x < w; x++) to[x] = 0; return; } double e0 = ((l - 1) * 65536.0 - u0) / ux, e1 = (n * 65536.0 - u0) / ux; x0 = Math.Max(0, Math.Min(w, (int)Math.Floor(Math.Min(e0, e1)))); x1 = Math.Max(x0, Math.Min(w, (int)Math.Ceiling(Math.Max(e0, e1)) + 1));
        for (int x = 0; x < x0; x++) to[x] = 0; for (int x = x1; x < w; x++) to[x] = 0; int* s = src + y * W; long u = u0 + (long)ux * x0;
        for (int x = x0; x < x1; x++, u += ux)
        {
            int ix = (int)(u >> 16), i2 = ix + 1; if (ix < 0) ix = 0; else if (ix > W1) ix = W1; if (i2 > W1) i2 = W1; else if (i2 < 0) i2 = 0; ulong a = (uint)s[ix], b = (uint)s[i2];
            if (a == b) { to[x] = (a | a << 24) & Mix; continue; } ulong f = (ulong)(u >> 8) & 255; to[x] = (((a | a << 24) & Mix) * (256 - f) + ((b | b << 24) & Mix) * f) >> 8 & Mix;
        }
    }

    // 把整张图画成 bw×bh，中心放在 (cx, cy)，转 angle 度；没画到的地方清成透明。
    // tint：九个数，出红、出绿、出蓝各要多少红绿蓝，null = 原色
    public unsafe void Draw(int* to, int stride, int w, int h, double cx, double cy, double bw, double bh, double angle, bool flip, float[] tint)
    {
        if (Layered.Lite && bh >= H * 1.4 && w > 32 && h > 32) { Half(to, stride, w, h, cx, cy, bw, bh, angle, flip, tint); return; }
        double r = angle * Math.PI / 180, c = Math.Cos(r), s = Math.Sin(r), kx = W / bw * 65536, ky = H / bh * 65536; if (flip) kx = -kx;
        int ux = (int)(c * kx), vx = (int)(-s * ky), W1 = W - 1, H1 = H - 1; bool level = angle == 0; int[] m = null;   // 不转的时候边缘按边上的像素补，转了就淡出去当抗锯齿
        if (tint != null) { m = new int[9]; for (int i = 0; i < 9; i++) m[i] = (int)Math.Round(tint[i] * 256); }
        if (level && m == null && bh > H * 1.1) { Upright(to, stride, w, h, cx, cy, kx, ky, ux); return; }
        fixed (int* src = P)
            for (int y = 0; y < h; y++)
            {
                double dx = .5 - cx, dy = y + .5 - cy; int* o = to + y * stride;
                long u0 = (long)((dx * c + dy * s) * kx + W * 32768.0) - 32768, v0 = (long)((dy * c - dx * s) * ky + H * 32768.0) - 32768;
                int x0 = 0, x1 = w;
                if (level)   // 不转：每行只画有东西的那一段，上下两行的地址一行算一次
                {
                    int iy = (int)(v0 >> 16), t = Math.Max(0, iy), q = Math.Min(H1, iy + 1); if (iy < -1 || iy > H1) { Clear(o, w); continue; }
                    int l = Math.Min(L[t], L[q]), n = Math.Max(R[t], R[q]); if (l >= n) { Clear(o, w); continue; }
                    double e0 = ((l - 1) * 65536.0 - u0) / ux, e1 = (n * 65536.0 - u0) / ux; x0 = Math.Max(0, Math.Min(w, (int)Math.Floor(Math.Min(e0, e1)))); x1 = Math.Max(x0, Math.Min(w, (int)Math.Ceiling(Math.Max(e0, e1)) + 1));
                    Clear(o, x0); Clear(o + x1, w - x1);
                    if (m == null)
                    {
                        uint fy = (uint)(v0 >> 8) & 255, gy = 256 - fy; int* ta = src + t * W, qa = src + q * W; long u = u0 + (long)ux * x0; int* z = o + x1;
                        for (o += x0; o < z; o++, u += ux)
                        {
                            int ix = (int)(u >> 16), i2 = ix + 1; if (ix < 0) ix = 0; else if (ix > W1) ix = W1; if (i2 > W1) i2 = W1; else if (i2 < 0) i2 = 0;
                            uint a = (uint)ta[ix], b = (uint)ta[i2], d = (uint)qa[ix], e = (uint)qa[i2]; if ((a | b | d | e) == 0) { *o = 0; continue; }
                            uint fx = (uint)(u >> 8) & 255, gx = 256 - fx;
                            ulong A = a, B = b, D = d, E = e; A = ((((A | A << 24) & Mix) * gx + ((B | B << 24) & Mix) * fx) >> 8 & Mix) * gy + ((((D | D << 24) & Mix) * gx + ((E | E << 24) & Mix) * fx) >> 8 & Mix) * fy;
                            A = A >> 8 & Mix; *o = (int)(A | A >> 24);
                        }
                        continue;
                    }
                }
                else
                {
                    double lo = 0, hi = w; Span(u0, ux, W, ref lo, ref hi); Span(v0, vx, H, ref lo, ref hi); if (hi <= lo) { Clear(o, w); continue; }
                    x0 = Math.Max(0, (int)lo - 1); x1 = Math.Min(w, (int)hi + 2); Clear(o, x0); Clear(o + x1, w - x1);
                }
                o += x0; int xs = x0;
                if (!level && m == null)   // 转着画、不上色：四个点都在图里的那一段不用挨个查边界，用加法往前走
                {
                    double p0 = x0, p1 = x1; Inner(u0, ux, W1, ref p0, ref p1); Inner(v0, vx, H1, ref p0, ref p1); int i0 = Math.Max(x0, (int)Math.Ceiling(p0)), i1 = Math.Min(x1, (int)Math.Floor(p1));
                    if (i1 - i0 > 8)
                    {
                        for (; xs < i0; xs++, o++) *o = Edge(src, u0 + (long)ux * xs, v0 + (long)vx * xs);
                        int u = (int)(u0 + (long)ux * i0), v = (int)(v0 + (long)vx * i0); int* z = o + (i1 - i0);
                        for (; o < z; o++, u += ux, v += vx)
                        {
                            int* p = src + (v >> 16) * W + (u >> 16); uint a = (uint)p[0], b = (uint)p[1], d = (uint)p[W], e = (uint)p[W + 1]; if ((a | b | d | e) == 0) { *o = 0; continue; }
                            uint fx = (uint)(u >> 8) & 255, fy = (uint)(v >> 8) & 255, gx = 256 - fx, gy = 256 - fy;
                            ulong A = a, B = b, D = d, E = e; A = ((((A | A << 24) & Mix) * gx + ((B | B << 24) & Mix) * fx) >> 8 & Mix) * gy + ((((D | D << 24) & Mix) * gx + ((E | E << 24) & Mix) * fx) >> 8 & Mix) * fy;
                            A = A >> 8 & Mix; *o = (int)(A | A >> 24);
                        }
                        xs = i1;
                    }
                }
                for (int x = xs; x < x1; x++, o++)
                {
                    long u = u0 + (long)ux * x, v = v0 + (long)vx * x; int ix = (int)(u >> 16), iy = (int)(v >> 16);
                    if (ix < -1 || iy < -1 || ix > W1 || iy > H1) { *o = 0; continue; }
                    uint a, b, d, e, fx = (uint)(u >> 8) & 255, fy = (uint)(v >> 8) & 255;
                    if (ix >= 0 && iy >= 0 && ix < W1 && iy < H1) { int* p = src + iy * W + ix; a = (uint)p[0]; b = (uint)p[1]; d = (uint)p[W]; e = (uint)p[W + 1]; }
                    else if (level)
                    {
                        int l = Math.Max(0, ix), n = Math.Min(W1, ix + 1), t = Math.Max(0, iy) * W, q = Math.Min(H1, iy + 1) * W;
                        a = (uint)src[t + l]; b = (uint)src[t + n]; d = (uint)src[q + l]; e = (uint)src[q + n];
                    }
                    else
                    {
                        bool l = ix >= 0, n = ix < W1, t = iy >= 0, q = iy < H1; int i = iy * W + ix;
                        a = l && t ? (uint)src[i] : 0; b = n && t ? (uint)src[i + 1] : 0; d = l && q ? (uint)src[i + W] : 0; e = n && q ? (uint)src[i + W + 1] : 0;
                    }
                    if ((a | b | d | e) == 0) { *o = 0; continue; }
                    uint gx = 256 - fx, gy = 256 - fy;
                    uint rb = (((a & 0xFF00FF) * gx + (b & 0xFF00FF) * fx) >> 8 & 0xFF00FF) * gy + (((d & 0xFF00FF) * gx + (e & 0xFF00FF) * fx) >> 8 & 0xFF00FF) * fy;
                    uint ag = ((((a >> 8) & 0xFF00FF) * gx + ((b >> 8) & 0xFF00FF) * fx) >> 8 & 0xFF00FF) * gy + ((((d >> 8) & 0xFF00FF) * gx + ((e >> 8) & 0xFF00FF) * fx) >> 8 & 0xFF00FF) * fy;
                    uint z = rb >> 8 & 0xFF00FF | ag & 0xFF00FF00;
                    if (m != null)
                    {
                        int A = (int)(z >> 24), R = (int)(z >> 16) & 255, G = (int)(z >> 8) & 255, B = (int)z & 255;
                        int R2 = Math.Min(A, R * m[0] + G * m[1] + B * m[2] >> 8), G2 = Math.Min(A, R * m[3] + G * m[4] + B * m[5] >> 8), B2 = Math.Min(A, R * m[6] + G * m[7] + B * m[8] >> 8);
                        z = (uint)(A << 24 | R2 << 16 | G2 << 8 | B2);
                    }
                    *o = (int)z;
                }
            }
    }
}

// .pet 文件：逐帧 JPEG，左半预乘颜色，右半透明度。
// .px 文件（压图.py 做的小图）：逐帧色表 + 每行有东西的那一段，查表就能用，比解 JPEG 快几十倍；用到哪帧读哪帧，不占内存
class Reel
{
    public readonly int W, H, Total, Fps; readonly int[] start; readonly byte[][] data; readonly int[] mask = new int[256];   // 存的透明度 → 用的透明度
    readonly FileStream flat; readonly int[] at, size; byte[] buf;

    // low、high：低于 low 当全透明，高于 high 当不透明。压得狠的图边上有杂点，要收紧一些
    public Reel(string file, int low = 14, int high = 242)
    {
        for (int i = 0; i < 256; i++) mask[i] = i < low ? 0 : i > high ? 255 : low < 20 ? i : (i - low) * 255 / (high - low);
        if (file.EndsWith(".px"))
        {
            flat = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1);
            BinaryReader r = new BinaryReader(new MemoryStream(Take(0, 24), 0, 24)); Size s; Head(r, file, out s, out Fps, out Total); W = s.Width; H = s.Height; int n = r.ReadInt32();
            r = new BinaryReader(new MemoryStream(Take(24, n * 12), 0, n * 12)); start = new int[n]; at = new int[n]; size = new int[n];
            for (int i = 0; i < n; i++) { start[i] = r.ReadInt32(); at[i] = r.ReadInt32(); size[i] = r.ReadInt32(); }
            Keep(file); return;
        }
        using (BinaryReader r = new BinaryReader(File.OpenRead(file)))
        {
            Size s; Head(r, file, out s, out Fps, out Total); W = s.Width; H = s.Height;
            int n = r.ReadInt32(); start = new int[n]; data = new byte[n][];
            for (int i = 0; i < n; i++) { start[i] = r.ReadInt32(); data[i] = r.ReadBytes(r.ReadInt32()); }
        }
    }
    byte[] Take(int from, int n)
    {
        if (buf == null || buf.Length < n) buf = new byte[n + n / 4]; flat.Position = from;
        for (int k = 0; k < n;) { int g = flat.Read(buf, k, n - k); if (g <= 0) throw new InvalidDataException(Path.GetFileName(flat.Name) + " 文件损坏"); k += g; }
        return buf;
    }
    // 小图整份读进内存（最大的几兆，在后台读），之后每一帧都不用碰硬盘：别的程序把硬盘占满时它照样动
    volatile byte[] whole; const int Small = 20 << 20;
    void Keep(string file) { if (new FileInfo(file).Length > Small) return; System.Threading.Tasks.Task.Run(() => { try { whole = File.ReadAllBytes(file); } catch (IOException) { } catch (UnauthorizedAccessException) { } }); }
    byte[] Frame(int from, int n, out int off) { byte[] a = whole; if (a != null && from + n <= a.Length) { off = from; return a; } off = 0; return Take(from, n); }
    public void Close() { if (flat != null) flat.Dispose(); whole = null; }
    public static void Head(BinaryReader r, string file, out Size size, out int fps, out int total)
    {
        string mark = Encoding.ASCII.GetString(r.ReadBytes(4)); if (mark != "SDDL" && mark != "SDPX") throw new InvalidDataException(Path.GetFileName(file) + " 文件损坏");
        int w = r.ReadInt32(), h = r.ReadInt32(); size = new Size(w, h); fps = r.ReadInt32(); total = r.ReadInt32();
    }
    public int Count { get { return start.Length; } }
    public int IndexAt(double seconds) { int i = Array.BinarySearch(start, (int)(seconds * Fps) % Total); return i >= 0 ? i : ~i - 1; }

    public double Left(double seconds) { int i = IndexAt(seconds); double at = seconds * Fps % Total; return ((i + 1 < start.Length ? start[i + 1] : Total) - at) / Fps; }

    public unsafe void Decode(int index, Pix into)
    {
        if (flat != null)
        {
            int off; fixed (byte* b0 = Frame(at[index], size[index], out off)) fixed (int* to = into.P)
            {
                byte* b = b0 + off; int* pal = (int*)(b + 4); byte* p = b + 4 + *(int*)b * 4;
                for (int y = 0; y < H; y++)
                {
                    int l = *(ushort*)p, n = *(ushort*)(p + 2); p += 4; int* o = to + y * W; for (int x = 0; x < l; x++) o[x] = 0; for (int x = l + n; x < W; x++) o[x] = 0;
                    o += l; for (int x = 0; x < n; x++) o[x] = pal[p[x]]; p += n; into.L[y] = n > 0 ? l : W; into.R[y] = n > 0 ? l + n : 0;
                }
            }
            return;
        }
        using (MemoryStream ms = new MemoryStream(data[index])) using (Bitmap src = (Bitmap)Image.FromStream(ms, false, false))   // 不先校验一遍，省一次解码
        {
            BitmapData s = src.LockBits(new Rectangle(0, 0, W * 2, H), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            fixed (int* p = into.P)
                for (int y = 0; y < H; y++)
                {
                    byte* c = (byte*)s.Scan0 + y * s.Stride, m = c + W * 3; int* o = p + y * W;
                    for (int x = 0; x < W; x++, c += 3, m += 3, o++)
                    {
                        int a = mask[m[1]]; if (a == 0) { *o = 0; continue; }
                        *o = a << 24 | Math.Min(c[2], a) << 16 | Math.Min(c[1], a) << 8 | Math.Min(c[0], a);
                    }
                    into.Trim(y);
                }
            src.UnlockBits(s);
        }
    }
}

// 一个动画的三档图：原图、中（个头不大时）、轻（轻量模式）。用到哪档才读哪档，只留一档在内存里
class Animation : IDisposable
{
    public const int MidMax = 340;   // 画得不超过这么高就用「中」
    readonly string file; readonly int fps, total; public readonly int W, H; int tier = -1, shown; Reel reel; string from; public Pix Now { get; private set; }

    public Animation(string file)
    {
        this.file = file; Size s; using (BinaryReader r = new BinaryReader(File.OpenRead(file))) Reel.Head(r, file, out s, out fps, out total);
        W = s.Width; H = s.Height;
    }

    // 解出这一刻的画面放进 Now；返回的字没变 = 画面没变
    public string Seek(double seconds, double height)
    {
        int want = Layered.Lite ? 2 : height <= MidMax ? 1 : 0;
        if (want != tier) { tier = want; Load(); }
        int i = reel.IndexAt(seconds); if (i != shown) { reel.Decode(i, Now); shown = i; }
        return tier + ":" + i;
    }
    public double Wait(double seconds) { return reel == null ? .03 : reel.Left(seconds); }   // 离下一张画面还有几秒
    public void Dispose() { Close(); }
    public void Close() { if (reel != null) reel.Close(); reel = null; tier = -1; from = null; }
    void Load()
    {
        string dir = Path.Combine(Program.Dir, "压缩图"), name = Path.Combine(dir, Path.GetFileNameWithoutExtension(file)); Reel got = null; string f = null;
        for (int k = tier; k > 0 && got == null; k--)
        {
            f = name + (k == 2 ? ".轻.px" : ".中.px"); if (!File.Exists(f)) continue;
            if (f == from) return;
            got = new Reel(f); if (got.Fps != fps || got.Total != total) { got.Close(); got = null; }   // 原图重做过，压缩图过期了
        }
        if (got == null) { if (from == file) return; f = file; got = new Reel(file); }
        if (reel != null) reel.Close(); reel = got; from = f; Now = new Pix(got.W, got.H); shown = -1;
    }
}
