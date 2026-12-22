// 说的道理桌宠：配着台词演的小动画。盖在道理身上的一层画，墨镜、印章、爱心……都是现画的
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;

class Trick : Layered
{
    protected override bool ClickThrough { get { return true; } }
    public Trick() { Text = "小动画"; }
    public static readonly string[] Names = { "爱心", "问号", "乌云", "墨镜", "发芽", "二叉树", "皇冠", "护盾", "冒金星", "白旗", "扫码", "起浪", "回城", "闪现", "封神", "分析", "冒汗", "金身", "卡住", "颠盒子", "推轮椅" };
    public static Bitmap Box, Chair;
    double drew = -1; public int Frames;

    // u = 道理有多高；(0,0) 是它脚底中间，头顶大约在 -u
    public void Play(double t, PointF feet, float u, List<KeyValuePair<string, double[]>> acts, Dictionary<string, string> words, int side)   // side：旗子和扫码牌举在哪边，靠边的时候换到里面
    {
        int w = (int)(u * 2.6f), h = (int)(u * 2.1f); Point at = new Point((int)feet.X - w / 2, (int)(feet.Y - u * 1.9f));
        if (Location != at || Width != w || Height != h) SetBounds(at.X, at.Y, w, h);
        if (!Visible) { Show(); drew = -1; }
        if (t - drew < (Lite ? .066 : .03)) return;
        drew = t; Frames++;
        using (Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppPArgb)) using (Graphics g = Pen(b))
        {
            g.TranslateTransform(w / 2f, u * 1.9f);
            foreach (KeyValuePair<string, double[]> e in acts) { GraphicsState s = g.Save(); string word; words.TryGetValue(e.Key, out word); Draw(g, e.Key, (float)e.Value[0], (float)e.Value[1], u, word, side); g.Restore(s); }
            Push(b, 255); Moved();
        }
    }

    static void DrawIn(Graphics g, Bitmap b, float size, float alpha)
    {
        if (alpha <= 0) return; float k = size / Math.Max(b.Width, b.Height), w = b.Width * k, h = b.Height * k;
        using (ImageAttributes i = new ImageAttributes()) { i.SetColorMatrix(new ColorMatrix { Matrix33 = Math.Min(1, alpha) }); g.DrawImage(b, new[] { new PointF(-w / 2, -h / 2), new PointF(w / 2, -h / 2), new PointF(-w / 2, h / 2) }, new RectangleF(0, 0, b.Width, b.Height), GraphicsUnit.Pixel, i); }
    }
    static float Hold(float p) { return Math.Max(0, Math.Min(1, Math.Min(p, 1 - p) * 8)); }
    static Color C(float a, int r, int g, int b) { return Color.FromArgb((int)(255 * Math.Max(0, Math.Min(1, a))), r, g, b); }
    static float Slam(float a, float from) { return a >= .16f ? 1 : from + (1 - from) * a / .16f; }   // 从大到小砸下来
    static float Sin(double x) { return (float)Math.Sin(x); }
    static float Cos(double x) { return (float)Math.Cos(x); }
    static float Pop(float x) { return x <= 0 ? 0 : x >= .3f ? 1 : x < .2f ? x / .2f * 1.25f : 1.25f - (x - .2f) * 2.5f; }

    static void Word(Graphics g, string s, float size, float x, float y, Color fill, Color edge, float wide)
    {
        using (GraphicsPath p = new GraphicsPath()) using (FontFamily f = new FontFamily("Microsoft YaHei UI")) using (StringFormat c = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            p.AddString(s, f, (int)FontStyle.Bold, size, new PointF(x, y), c);
            if (wide > 0) using (Pen e = new Pen(edge, wide) { LineJoin = LineJoin.Round }) g.DrawPath(e, p);
            using (Brush b = new SolidBrush(fill)) g.FillPath(b, p);
        }
    }
    static void Heart(Graphics g, float x, float y, float r, Color c)
    {
        using (GraphicsPath p = new GraphicsPath()) using (Brush b = new SolidBrush(c)) using (Pen e = new Pen(C(c.A / 255f, 255, 255, 255), Math.Max(.5f, r * .16f)))
        {
            p.AddBezier(x, y + r, x - r * 1.6f, y - r * .1f, x - r * .8f, y - r * 1.2f, x, y - r * .4f); p.AddBezier(x, y - r * .4f, x + r * .8f, y - r * 1.2f, x + r * 1.6f, y - r * .1f, x, y + r); p.CloseFigure();
            g.FillPath(b, p); g.DrawPath(e, p);
        }
    }
    static PointF[] Star(float x, float y, float r, float turn) { return Enumerable.Range(0, 10).Select(i => { double k = turn + i * Math.PI / 5 - Math.PI / 2; float q = i % 2 == 0 ? r : r * .45f; return new PointF(x + Cos(k) * q, y + Sin(k) * q); }).ToArray(); }
    static void Cloud(Graphics g, float x, float y, float r, Color c)
    {
        using (Brush b = new SolidBrush(c)) { g.FillEllipse(b, x - r * 1.5f, y - r * .35f, r * 3, r * .9f); g.FillEllipse(b, x - r * 1.1f, y - r * .8f, r * 1.1f, r * 1.1f); g.FillEllipse(b, x - r * .4f, y - r, r * 1.3f, r * 1.3f); }
    }

    // a = 演了几秒，p = 演到几成
    static void Draw(Graphics g, string name, float a, float p, float u, string word, int side)
    {
        float hold = Hold(p), hx = u * .1f, top = -u * .9f;   // 头顶稍微偏右
        switch (name)
        {
            case "爱心":
                for (int i = 0; i < 9; i++)
                {
                    float k = a - i * .2f, q = k / 1.3f; if (k <= 0 || q > 1) continue;
                    Heart(g, hx + Sin(i * 2.4) * u * .5f + Sin(k * 5 + i) * u * .05f, top + u * .25f - q * u * .95f, u * (.05f + i % 3 * .018f) * Pop(k), C((1 - q) * 1.6f, 255, 70, 120));
                }
                break;
            case "问号":   // 像队友一直点问号
                for (int i = 0; i < 3; i++)
                {
                    float k = a - i * .28f, x = new[] { -.62f, .72f, .1f }[i] * u, y = new[] { -.85f, -.95f, -1.28f }[i] * u, r = u * .15f * Pop(k), ring = k / .7f; if (k <= 0) continue;   // 圈小到看不见的时候别画：GDI+ 会报内存不足
                    if (ring < 1 && u * .6f * ring >= 1) using (Pen e = new Pen(C(1 - ring, 255, 205, 40), u * .02f)) g.DrawEllipse(e, x - u * .3f * ring, y - u * .3f * ring, u * .6f * ring, u * .6f * ring);
                    using (Brush b = new SolidBrush(C(hold, 70, 50, 0))) g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
                    if (r >= 1) using (Pen e = new Pen(C(hold, 255, 205, 40), u * .016f)) g.DrawEllipse(e, x - r, y - r, r * 2, r * 2);
                    if (r > 2) Word(g, "?", r * 1.6f, x, y, C(hold, 255, 215, 60), Color.Black, 0);
                }
                break;
            case "乌云":
            {
                bool flash = a > 1.1f && a < 1.2f || a > 1.3f && a < 1.36f; float y = -u * 1.32f + Sin(a * 2) * u * .02f;
                using (Pen e = new Pen(C(hold * .85f, 110, 170, 235), u * .014f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    for (int i = 0; i < 14; i++) { float k = (a * 1.7f + i * .37f) % 1, x = hx + (i - 6.5f) * u * .058f - k * u * .04f; g.DrawLine(e, x, y + u * .1f + k * u * .5f, x - u * .012f, y + u * .16f + k * u * .5f); }
                Cloud(g, hx, y, u * .3f, C(hold, flash ? 225 : 88, flash ? 225 : 94, flash ? 240 : 112));
                if (flash) g.FillPolygon(Brushes.Gold, new[] { new PointF(hx + u * .02f, y + u * .12f), new PointF(hx - u * .09f, y + u * .33f), new PointF(hx, y + u * .31f), new PointF(hx - u * .05f, y + u * .52f), new PointF(hx + u * .12f, y + u * .25f), new PointF(hx + u * .03f, y + u * .27f) });
                break;
            }
            case "墨镜":   // 像素墨镜从天上掉下来，正好戴上
            {
                string[] art = { "#####################", ".#########.#########.", ".##oo#####.##oo#####.", "..##oo###...##oo###..", "...#####.....#####..." };
                float s = u * .021f, fall = Math.Min(1, a / .55f), x0 = u * .1425f - 10.5f * s, y0 = -u * .76f - (1 - fall * fall) * u; if (p > .9f) y0 -= (p - .9f) * 10 * u;
                g.SmoothingMode = SmoothingMode.None;
                for (int y = 0; y < art.Length; y++) for (int x = 0; x < art[y].Length; x++) if (art[y][x] != '.') g.FillRectangle(art[y][x] == 'o' ? Brushes.White : Brushes.Black, x0 + x * s, y0 + y * s, s + 1, s + 1);
                g.SmoothingMode = SmoothingMode.AntiAlias; if (a > .6f && a < 1) g.FillPolygon(Brushes.White, Star(u * .33f, -u * .78f, u * .09f * Sin((a - .6) / .4 * Math.PI), a * 3));
                break;
            }
            case "发芽":
            {
                float end = p > .92f ? (1 - p) / .08f : 1, grow = Math.Max(.01f, Math.Min(1, a / .8f) * end), x = hx + Sin(a * 3) * u * .03f, y = top - u * .32f * grow, f = Pop(a - 1.3f) * u * .055f * end;
                using (Pen e = new Pen(Color.FromArgb(60, 160, 50), u * .028f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawBezier(e, hx, top + u * .03f, hx, top - u * .1f * grow, x, top - u * .2f * grow, x, y);
                using (Brush leaf = new SolidBrush(Color.FromArgb(90, 200, 70)))
                    foreach (int i in new[] { -1, 1 }) { GraphicsState q = g.Save(); g.TranslateTransform(x, y); g.RotateTransform(i * (28 + Sin(a * 4) * 8)); g.FillEllipse(leaf, i < 0 ? -u * .2f * grow : 0, -u * .05f * grow, u * .2f * grow, u * .1f * grow); g.Restore(q); }
                if (f < .5f) break;
                using (Brush b = new SolidBrush(Color.FromArgb(255, 150, 190))) for (int i = 0; i < 5; i++) g.FillEllipse(b, x + Sin(i * 1.257) * f * 1.1f - f * .7f, y - f + Cos(i * 1.257) * f * 1.1f - f * .7f, f * 1.4f, f * 1.4f);
                g.FillEllipse(Brushes.Gold, x - f * .5f, y - f * 1.5f, f, f);
                break;
            }
            case "二叉树":   // 长好了，再一个一个掉光
            {
                PointF[] tree = { new PointF(hx, -1.72f * u), new PointF(hx - .3f * u, -1.45f * u), new PointF(hx + .3f * u, -1.45f * u), new PointF(hx - .46f * u, -1.18f * u), new PointF(hx - .16f * u, -1.18f * u), new PointF(hx + .16f * u, -1.18f * u), new PointF(hx + .46f * u, -1.18f * u) };
                for (int i = 0; i < 7; i++) { float drop = Math.Max(0, a - 1.2f - (6 - i) * .16f); tree[i].Y += drop * drop * u * 2.4f; tree[i].X += drop * (i % 2 == 0 ? .2f : -.2f) * u; }
                using (Pen e = new Pen(Color.FromArgb(40, 90, 60), u * .014f)) for (int i = 1; i < 7; i++) if (a > i * .1f && a < 1.2f + (6 - i) * .16f) g.DrawLine(e, tree[i], tree[(i - 1) / 2]);
                using (Brush b = new SolidBrush(Color.FromArgb(50, 165, 75)))
                    for (int i = 0; i < 7; i++) { float r = u * .062f * Pop(a - i * .1f); if (r < 1) continue; g.FillEllipse(b, tree[i].X - r, tree[i].Y - r, r * 2, r * 2); Word(g, "说的道理没啦"[i % 6].ToString(), r * 1.2f, tree[i].X, tree[i].Y, Color.White, Color.Black, 0); }
                break;
            }
            case "皇冠":   // 差一步，怎么跳都够不着
            {
                float y = -u * (1.24f + .42f * Math.Abs(Sin(p * Math.PI * 4))) - (p > .85f ? (p - .85f) * 5 * u : 0), w = u * .2f;
                using (GraphicsPath c = new GraphicsPath()) using (Brush b = new SolidBrush(C(hold, 255, 205, 40)), jewel = new SolidBrush(C(hold, 220, 40, 60))) using (Pen e = new Pen(C(hold, 150, 95, 0), u * .012f) { LineJoin = LineJoin.Round })
                {
                    c.AddPolygon(new[] { new PointF(hx - w, y), new PointF(hx - w * 1.15f, y - w), new PointF(hx - w * .5f, y - w * .5f), new PointF(hx, y - w * 1.25f), new PointF(hx + w * .5f, y - w * .5f), new PointF(hx + w * 1.15f, y - w), new PointF(hx + w, y) });
                    g.FillPath(b, c); g.DrawPath(e, c); foreach (float x in new[] { -.6f, 0, .6f }) g.FillEllipse(jewel, hx + x * w - u * .02f, y - u * .055f, u * .04f, u * .04f);
                }
                break;
            }
            case "护盾":
                for (int i = 0; i < 4; i++)
                {
                    float k = a - i * .3f, r = u * (.62f + i * .07f) * Pop(k); if (k <= 0) continue; PointF[] hex = Enumerable.Range(0, 6).Select(j => new PointF(Cos(j * Math.PI / 3) * r, -u * .5f + Sin(j * Math.PI / 3) * r)).ToArray();
                    using (Brush b = new SolidBrush(C(hold * .1f, 90, 180, 255))) using (Pen e = new Pen(C(hold * .85f, 70, 170, 255), u * .016f)) { g.FillPolygon(b, hex); g.DrawPolygon(e, hex); }
                }
                break;
            case "冒金星":
                for (int i = 0; i < 5; i++)
                {
                    double k = a * 4.2 + i * 1.2566; float deep = Sin(k) * .5f + .5f; PointF[] q = Star(hx + Cos(k) * u * .42f, top - u * .06f + Sin(k) * u * .11f, u * (.05f + .03f * deep), a * 3);
                    using (Brush b = new SolidBrush(C(hold * (.55f + .45f * deep), 255, 210, 50))) using (Pen e = new Pen(C(hold, 160, 100, 0), u * .006f)) { g.FillPolygon(b, q); g.DrawPolygon(e, q); }
                }
                break;
            case "白旗":
            {
                float y0 = -u * 1.3f + (1 - Math.Min(1, a / .3f)) * u; g.TranslateTransform(side > 0 ? u * .5f : -u * .98f, 0); g.RotateTransform(Sin(a * 6) * 7);
                using (Pen e = new Pen(C(hold, 130, 90, 50), u * .025f) { StartCap = LineCap.Round }) g.DrawLine(e, 0, y0, 0, y0 + u);
                PointF[] line = Enumerable.Range(0, 9).Select(i => new PointF(i * u * .06f, y0 + Sin(a * 9 - i * .9) * u * .022f * i / 4)).ToArray(), cloth = line.Concat(line.Reverse().Select(q => new PointF(q.X, q.Y + u * .32f))).ToArray();
                using (Brush b = new SolidBrush(C(hold, 252, 252, 252))) using (Pen e = new Pen(C(hold, 150, 150, 160), u * .008f)) { g.FillPolygon(b, cloth); g.DrawPolygon(e, cloth); }
                Word(g, word ?? "投了", u * .16f, u * .24f, y0 + u * .165f + Sin(a * 9 - 3.6) * u * .02f, C(hold, 60, 60, 70), Color.White, 0); break;
            }
            case "颠盒子":   // 顶在头上颠，最后一下没接住，掉到身后
                float beat = a % .8f / .8f, bs = u * .3f; bool miss = a > 4.8f; float my = miss ? -u * 1.02f - u * .42f * 4 * Math.Min(1, (a - 4.8f) / .8f) * (1 - Math.Min(1, (a - 4.8f) / .8f)) + u * .9f * (float)Math.Pow(Math.Max(0, (a - 4.8f) / .8f), 3) : -u * 1.02f - u * .42f * 4 * beat * (1 - beat);
                g.TranslateTransform(miss ? -side * u * .5f * (a - 4.8f) / .8f : u * .03f * Sin(a * 3), my); g.RotateTransform(miss ? (a - 4.8f) * 260 : Sin(a * 5) * 14); DrawIn(g, Box, bs, miss ? 1 - Math.Max(0, (a - 5.3f) / .3f) : Math.Min(1, a * 5)); break;
            case "推轮椅":   // 一脚推出去，自己又滚回来
                float roll = p < .08f ? 0 : p > .82f ? 0 : Sin((p - .08f) / .74f * Math.PI), cs = u * .3f, cx = side * u * (.5f + .62f * roll);
                g.TranslateTransform(cx, -cs * .5f); g.RotateTransform((cx - side * u * .5f) / (cs * .5f) * 57.3f); DrawIn(g, Chair, cs, Hold(p)); break;
            case "扫码":   // 看着像，其实扫不出东西
            {
                float z = u * .026f, k = Pop(a) * (p > .93f ? (1 - p) / .07f : 1); Random r = new Random(7); if (k < .02f) break; g.TranslateTransform(side * u * .78f, -u * .95f); g.ScaleTransform(k, k); g.RotateTransform(5);
                using (GraphicsPath q = Round(new RectangleF(-u * .33f, -u * .33f, u * .66f, u * .8f), u * .08f)) using (Pen e = new Pen(Color.FromArgb(16, 82, 214), u * .02f)) { g.FillPath(Brushes.White, q); g.DrawPath(e, q); }
                for (int y = 0; y < 21; y++) for (int x = 0; x < 21; x++) if (!(x < 8 && y < 8 || x > 12 && y < 8 || x < 8 && y > 12 || Math.Abs(x - 10) < 4 && Math.Abs(y - 10) < 4) && r.Next(2) == 0) g.FillRectangle(Brushes.Black, (x - 10.5f) * z, (y - 10.5f) * z, z + .6f, z + .6f);
                foreach (Point c in new[] { new Point(0, 0), new Point(14, 0), new Point(0, 14) }) { float x = (c.X - 10.5f) * z, y = (c.Y - 10.5f) * z; g.FillRectangle(Brushes.Black, x, y, z * 7, z * 7); g.FillRectangle(Brushes.White, x + z, y + z, z * 5, z * 5); g.FillRectangle(Brushes.Black, x + z * 2, y + z * 2, z * 3, z * 3); }
                Word(g, "理", z * 5.5f, 0, 0, Color.FromArgb(16, 82, 214), Color.White, 0); Word(g, word ?? "扫一下支持一下", u * .072f, 0, u * .38f, Color.FromArgb(0, 160, 34), Color.White, 0); break;
            }
            case "起浪":
            {
                float x0 = u * (-2.3f + p * 3.6f); PointF[] line = Enumerable.Range(0, 31).Select(i => new PointF(x0 + i * u * .06f, -u * (.05f + .55f * (float)Math.Pow(Math.Sin(i / 30.0 * Math.PI), 2) + .035f * Sin(a * 9 + i * .8)))).ToArray();
                using (Brush b = new SolidBrush(Color.FromArgb(190, 40, 130, 220))) g.FillPolygon(b, line.Concat(new[] { new PointF(x0 + u * 1.8f, u * .02f), new PointF(x0, u * .02f) }).ToArray());
                using (Pen e = new Pen(Color.FromArgb(230, 255, 255, 255), u * .03f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawCurve(e, line);
                break;
            }
            case "回城":
            {
                bool cut = p > .78f; float k = cut ? Math.Max(0, 1 - (p - .78f) * 14) : hold; Color c = C(k * .9f, 90, 190, 255);
                if (k > 0)
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(-u * .6f, -u * 1.7f, u * 1.2f, u * 1.72f), C(0, 90, 190, 255), C(k * .5f, 90, 190, 255), 90f)) g.FillRectangle(b, -u * .5f, -u * 1.68f, u, u * 1.68f);
                    using (Pen e = new Pen(c, u * .02f)) { g.DrawEllipse(e, -u * .62f, -u * .13f, u * 1.24f, u * .2f); g.DrawEllipse(e, -u * .48f, -u * .1f, u * .96f, u * .15f); }
                    using (Brush b = new SolidBrush(c)) for (int i = 0; i < 12; i++) { float q = (a * .8f + i * .21f) % 1; g.FillEllipse(b, Sin(i * 2.1 + a * 2) * u * .5f, -q * u * 1.6f, u * .03f, u * .03f); }
                }
                if (cut) Word(g, "回城被打断", u * .17f, 0, -u * 1.25f, Color.FromArgb(255, 90, 70), Color.Black, u * .03f);
                break;
            }
            case "闪现":
                foreach (float from in new[] { 0, 1.4f })
                {
                    float k = (a - from) / .35f, r0 = u * (.2f + k * .4f), r1 = r0 + u * .25f * (1 - k); if (k < 0 || k > 1) continue;
                    using (Pen e = new Pen(C(1 - k, 255, 225, 70), u * .03f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) for (int i = 0; i < 12; i++) g.DrawLine(e, Cos(i * .5236) * r0, -u * .5f + Sin(i * .5236) * r0, Cos(i * .5236) * r1, -u * .5f + Sin(i * .5236) * r1);
                }
                break;
            case "封神":
                using (Brush b = new SolidBrush(C(hold * .4f, 255, 215, 90)))
                    for (int i = 0; i < 12; i++) { double k = a * .5 + i * .5236; g.FillPolygon(b, new[] { new PointF(Cos(k) * u * .62f, -u * .6f + Sin(k) * u * .62f), new PointF(Cos(k - .09) * u * 1.05f, -u * .6f + Sin(k - .09) * u * 1.05f), new PointF(Cos(k + .09) * u * 1.05f, -u * .6f + Sin(k + .09) * u * 1.05f) }); }
                using (Pen dark = new Pen(C(hold, 200, 140, 10), u * .06f), gold = new Pen(C(hold, 255, 225, 90), u * .035f)) { g.DrawEllipse(dark, hx - u * .24f, top - u * .2f, u * .48f, u * .13f); g.DrawEllipse(gold, hx - u * .24f, top - u * .2f, u * .48f, u * .13f); }
                Cloud(g, -u * .3f, u * .04f, u * .22f, C(hold * .95f, 240, 244, 250)); Cloud(g, u * .32f, u * .06f, u * .2f, C(hold * .95f, 232, 238, 248));
                break;
            case "分析":
            {
                string[] f = { "∵ 说的道理", "∴ 道理说的", "E = mc理", "1 + 1 = 寄", "∫ 哈比 dx", "韭菜 × 盒子" };
                for (int i = 0; i < f.Length; i++) { float k = a - i * .22f, q = hold * Math.Min(1, k * 4); if (k > 0) Word(g, f[i], u * .115f, (i % 2 == 0 ? -.72f : .74f) * u + Sin(a * 1.3 + i) * u * .05f, -u * (1.35f - i / 2 * .36f) + Sin(a * 1.7 + i * 2) * u * .03f, C(q, 255, 255, 255), C(q, 16, 60, 160), u * .026f); }
                break;
            }
            case "冒汗":
                for (int i = 0; i < 6; i++)
                {
                    float k = (a * 1.3f + i * .167f) % 1, x = (i % 2 == 0 ? -1 : 1) * u * (.32f + k * .28f) + hx, y = top + u * .1f - Sin(k * Math.PI) * u * .2f + k * u * .25f, r = u * .035f;
                    using (Brush b = new SolidBrush(C(hold * (1.2f - k), 60, 170, 245))) { g.FillEllipse(b, x - r, y - r, r * 2, r * 2); g.FillPolygon(b, new[] { new PointF(x - r * .9f, y - r * .3f), new PointF(x, y - r * 2.4f), new PointF(x + r * .9f, y - r * .3f) }); }
                }
                break;
            case "金身":
                if (p < .72f) for (int i = 0; i < 4; i++) g.FillPolygon(Brushes.White, Star(Sin(i * 2.3 + 1) * u * .3f, -u * (.25f + i * .17f), u * .07f * Sin((a * 1.1f + i * .25f) % 1 * Math.PI), a));
                break;
            case "卡住":
            {
                int lit = (int)(a * 12) % 10; float y = -u * 1.42f;
                for (int i = 0; i < 10; i++) { double k = i * .6283 - Math.PI / 2; using (Brush b = new SolidBrush(C(hold * (.25f + .75f * ((i - lit + 9) % 10) / 9f), 40, 120, 235))) g.FillEllipse(b, hx + Cos(k) * u * .13f - u * .025f, y + Sin(k) * u * .13f - u * .025f, u * .05f, u * .05f); }
                Word(g, word ?? "正在重连…", u * .13f, hx, -u * 1.14f, C(hold, 255, 255, 255), C(hold, 30, 30, 40), u * .028f); break;
            }
        }
    }
}
