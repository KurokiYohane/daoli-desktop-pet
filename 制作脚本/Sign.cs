// 说的道理桌宠：动物园这几个窗口共用的东西。古神头像在后台一只只读，读好了再画，不堵画面；招牌、木板、按钮都长一个样
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

static class Faces
{
    static readonly Dictionary<string, Bitmap> got = new Dictionary<string, Bitmap>(); static readonly Queue<string> wait = new Queue<string>(); static bool busy; static int made;
    public static int Made { get { return made; } }   // 读好一只加一。窗口看它变没变，变了再重画
    public static bool Busy { get { lock (got) return busy; } }
    // 没读好先给 null，画的人空着就行。只在界面线程上调
    public static Bitmap Get(string who, int box)
    {
        if (string.IsNullOrEmpty(who) || Layered.Blind) return null; string k = who + "|" + box;
        lock (got) { Bitmap b; if (got.TryGetValue(k, out b)) return b; got[k] = null; wait.Enqueue(k); if (busy) return null; busy = true; }
        Task.Factory.StartNew(Work, TaskCreationOptions.LongRunning); return null;
    }
    static void Work()
    {
        Thread.CurrentThread.Priority = ThreadPriority.BelowNormal;
        while (true)
        {
            string k; lock (got) { if (wait.Count == 0) { busy = false; return; } k = wait.Dequeue(); } string[] p = k.Split('|'); Bitmap b = null;
            try { b = Pet.Face(p[0], int.Parse(p[1])); } catch (Exception) { }
            lock (got) got[k] = b; Interlocked.Increment(ref made);
        }
    }
    // 大图用完就扔，小头像留着下回接着用
    public static void Drop(int box) { lock (got) foreach (string k in got.Keys.Where(k => k.EndsWith("|" + box)).ToArray()) { if (got[k] != null) got[k].Dispose(); got.Remove(k); } }
}

static class Sign
{
    public static readonly Color Leek = Color.FromArgb(38, 84, 58), Leek2 = Color.FromArgb(22, 56, 38), LeekLit = Color.FromArgb(74, 126, 92), Crust = Color.FromArgb(216, 160, 72), Crust2 = Color.FromArgb(164, 106, 38), CrustLit = Color.FromArgb(246, 208, 132), Cream = Color.FromArgb(250, 243, 226), Wall = Color.FromArgb(244, 234, 210), Ink = Color.FromArgb(66, 44, 24), Fog = Color.FromArgb(138, 120, 96), Red = Color.FromArgb(196, 44, 36);
    public static GraphicsPath Round(RectangleF r, float k) { k = Math.Min(k, Math.Min(r.Width, r.Height) / 2); GraphicsPath p = new GraphicsPath(); p.AddArc(r.X, r.Y, k * 2, k * 2, 180, 90); p.AddArc(r.Right - k * 2, r.Y, k * 2, k * 2, 270, 90); p.AddArc(r.Right - k * 2, r.Bottom - k * 2, k * 2, k * 2, 0, 90); p.AddArc(r.X, r.Bottom - k * 2, k * 2, k * 2, 90, 90); p.CloseFigure(); return p; }
    public static void Fill(Graphics g, RectangleF r, float k, Color c, Color? edge = null, float w = 1) { using (GraphicsPath p = Round(r, k)) { using (Brush b = new SolidBrush(c)) g.FillPath(b, p); if (edge != null) using (System.Drawing.Pen e = new System.Drawing.Pen(edge.Value, w)) g.DrawPath(e, p); } }
    public static void Fade(Graphics g, Color a, Color b, RectangleF r) { if (r.Width < 1 || r.Height < 1) return; if (r.Width <= 0 || r.Height <= 0) return; using (LinearGradientBrush q = new LinearGradientBrush(new RectangleF(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), a, b, 90f)) g.FillRectangle(q, r); }
    public static void Smooth(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit; }
    // 招牌字。align：0 靠左 1 居中 2 靠右；y 是字的中线；most 是最宽多少，超了自己缩
    public static float Word(Graphics g, string s, float size, Color c, float x, float y, int align = 0, float most = 9999, Color? edge = null) { return global::Board.Word(g, s, size, c, x, y, align, most, edge); }
    // 普通字，塞不下就缩，绝不出格
    public static void Text(Graphics g, string s, Font f, Color c, RectangleF r, int align = 1)
    {
        if (string.IsNullOrEmpty(s) || r.Width < 2) return; SizeF m = g.MeasureString(s, f, 9999, StringFormat.GenericTypographic); float k = Math.Min(1, Math.Min(r.Width / Math.Max(1, m.Width), r.Height / Math.Max(1, m.Height))), x = align == 0 ? r.X : align == 2 ? r.Right - m.Width * k : r.X + (r.Width - m.Width * k) / 2, y = r.Y + (r.Height - m.Height * k) / 2;
        GraphicsState q = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(k, k); using (Brush b = new SolidBrush(c)) g.DrawString(s, f, b, 0, 0, StringFormat.GenericTypographic); g.Restore(q);
    }
    public static void Pic(Graphics g, Bitmap b, RectangleF r, bool flip = false)   // 居中放进框里，不拉伸
    {
        if (b == null) return; float k = Math.Min(r.Width / b.Width, r.Height / b.Height), w = b.Width * k, h = b.Height * k, x = r.X + (r.Width - w) / 2, y = r.Y + (r.Height - h) / 2;
        if (!flip) { g.DrawImage(b, x, y, w, h); return; } g.DrawImage(b, new[] { new PointF(x + w, y), new PointF(x, y), new PointF(x + w, y + h) });
    }
    // 一个按钮：煎饼黄的厚板，按得动才亮
    public static void Key(Graphics g, RectangleF r, string s, Font f, bool can, bool hot, float d, Color? tint = null)
    {
        Color c = !can ? Color.FromArgb(222, 212, 192) : tint ?? Color.FromArgb(250, 204, 96); if (hot && can) c = ControlPaint.Light(c, .55f); RectangleF top = new RectangleF(r.X, r.Y, r.Width, r.Height - 3 * d);
        if (can) Fill(g, new RectangleF(r.X, r.Y + 3 * d, r.Width, r.Height - 3 * d), 7 * d, tint == null ? Crust2 : ControlPaint.Dark(tint.Value, .1f)); Fill(g, top, 7 * d, c, Color.FromArgb(can ? 150 : 60, Crust2), d); bool pale = can && c.GetBrightness() < .5f; Text(g, s, f, !can ? Fog : pale ? Cream : Ink, RectangleF.Inflate(top, -7 * d, -3 * d));
    }
    public static void Shelf(Graphics g, float x, float y, float w, float d) { Fade(g, CrustLit, Crust, new RectangleF(x, y - 4 * d, w, 4 * d)); Fade(g, Crust, Crust2, new RectangleF(x, y, w, 5 * d)); Fade(g, Color.FromArgb(70, 92, 58, 22), Color.FromArgb(0, 92, 58, 22), new RectangleF(x, y + 5 * d, w, 9 * d)); }
}
