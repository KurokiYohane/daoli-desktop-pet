// 说的道理桌宠的菜单：尊尼货架。上面挂五块分类牌，下面三层货，每件货就是一个功能，名字写在价签上；价签亮绿灯是开，灰的是关
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Pen = System.Drawing.Pen;

class Tile { public string Sign, Name, Tip; public Bitmap Pic; public Func<bool> On; public Func<string> Say; public Action Do; public bool Shut; }   // Sign：摆哪只古神（或根目录的图）。Shut：点完收起菜单。Say：不摆东西，直接写字（闹铃的分钟数）
class Knob { public string Name, Tip; public int[] Stops; public Func<int> Get; public Action<int> Put; public Func<int, string> Show; }
class Leaf { public string Sign, Name; public Knob[] Knobs = new Knob[0]; public Func<Tile[]> Tiles; public bool Inner; }   // Inner：从货里点进去的，上面不挂牌子

class Board : Layered
{
    readonly Leaf[] leaves; readonly Func<string> state; readonly Func<double> mood, full; int page, hot = -1, grip = -1, back; string drew = ""; double u = 1; Tile[] tiles = new Tile[0]; Bitmap img; public Action Saved = () => { };
    readonly Dictionary<string, Bitmap> goods = new Dictionary<string, Bitmap>(); int stocked; bool stocking;
    public Board(Leaf[] leaves, Func<string> state, Func<double> mood, Func<double> full)
    {
        this.leaves = leaves; this.state = state; this.mood = mood; this.full = full; Text = "尊尼货架"; Cursor = Cursors.Hand;
        MouseMove += delegate(object o, MouseEventArgs e) { if (grip >= 0) Slide(e.X); int h = Hit(e.Location); if (h != hot) { hot = h; Draw(); } };
        MouseLeave += delegate { if (hot >= 0 && grip < 0) { hot = -1; Draw(); } };
        MouseDown += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Press(Hit(e.Location), e.X); };
        MouseUp += delegate { if (grip >= 0) { grip = -1; Saved(); Draw(); } };
        MouseWheel += delegate(object o, MouseEventArgs e) { int h = Hit(e.Location); if (h >= 200) { Nudge(h - 200, e.Delta > 0 ? 1 : -1); Saved(); } };
    }
    public int Page { get { return page; } set { if (!leaves[page].Inner) back = page; page = value; hot = -1; Draw(); } }
    public string PageName { get { return leaves[page].Name; } }
    public string[] Pages { get { return leaves.Select(l => l.Name).ToArray(); } }
    public Tile[] Shown { get { return tiles; } }
    public int Side { get { return (int)(300 * u); } }
    public bool Stocked { get { return stocking && stocked >= goods.Count; } }

    public void Open(double unit) { u = unit; hot = grip = -1; if (leaves[page].Inner) page = back; Stock(); SetBounds(Left, Top, Side, Side); Show(); Draw(); }
    public void Tick() { if (Visible && grip < 0 && Key() != drew) Draw(); }   // 状态自己变了（饿了、闹铃过了、货摆好了）就重画
    string Key() { return page + "|" + hot + "|" + (int)mood() / 4 + "|" + (int)full() / 4 + "|" + state() + "|" + stocked + "|" + string.Join(",", leaves[page].Tiles().Select(t => t.Name + (t.On == null ? "" : t.On() ? "1" : "0")).ToArray()) + "|" + string.Join(",", leaves[page].Knobs.Select(k => k.Get().ToString()).ToArray()); }

    // 上货：第一次打开时在后台把古神的样子一只只读进来，读好一只摆一只
    void Stock()
    {
        if (stocking) return; stocking = true; int box = (int)(58 * u); foreach (string n in leaves.Select(l => l.Sign).Concat(leaves.SelectMany(l => l.Tiles()).Select(t => t.Sign)).Where(n => !string.IsNullOrEmpty(n)).Distinct()) goods[n] = null; string[] all = goods.Keys.ToArray();
        System.Threading.Tasks.Task.Run(() => { foreach (string n in all) { Bitmap b = null; try { b = Look(n, box); } catch (Exception) { } lock (goods) goods[n] = b; stocked++; } });
    }
    public static Bitmap Look(string n, int box)
    {
        string png = File.Exists(Nyn.At(n + ".png")) ? Nyn.At(n + ".png") : Path.Combine(Program.Dir, n + ".png"), pet = n == "说的道理" ? Path.Combine(Program.Dir, "说的道理.pet") : Creature.PathOf(n, ".pet"); if (File.Exists(png)) using (Bitmap b = new Bitmap(png)) return Trim(b, box); if (!File.Exists(pet)) return null;
        using (Animation a = new Animation(pet)) { a.Seek(0, 110); using (Bitmap b = a.Now.ToBitmap()) return Trim(b, box); }
    }
    static unsafe Bitmap Trim(Bitmap b, int box)   // 裁掉四周透明的，缩到一格大
    {
        int l = b.Width, r = -1, t = b.Height, d = -1; BitmapData k = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        for (int y = 0; y < b.Height; y++) { byte* p = (byte*)k.Scan0 + y * k.Stride; for (int x = 0; x < b.Width; x++) if (p[x * 4 + 3] > 40) { if (x < l) l = x; if (x > r) r = x; if (y < t) t = y; if (y > d) d = y; } }
        b.UnlockBits(k); if (r < 0) return null; Rectangle c = Rectangle.FromLTRB(l, t, r + 1, d + 1); float s = box / (float)Math.Max(c.Width, c.Height); Bitmap o = new Bitmap(Math.Max(1, (int)(c.Width * s)), Math.Max(1, (int)(c.Height * s)), PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(o)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(b, new Rectangle(0, 0, o.Width, o.Height), c, GraphicsUnit.Pixel); } return o;
    }
    Bitmap Good(string n) { Bitmap b; if (n == null) return null; lock (goods) return goods.TryGetValue(n, out b) ? b : null; }

    // ---- 量位置。都按 300 见方算，再乘 u。四周留一圈给影子 ----
    const float Wall = 9, TabTop = 34, TabH = 50, Top0 = 86, RowH = 60, Foot = 268, Rim = 6, In = (300 - Rim * 2) / 300;   // 侧板宽、分类那层、第一层货、一层多高、底座
    Leaf[] Tabs { get { return leaves.Where(l => !l.Inner).ToArray(); } }
    RectangleF TabBox(int i) { float w = (300 - Wall * 2) / Tabs.Length; return new RectangleF(Wall + i * w, TabTop, w, TabH); }
    RectangleF KnobBox(int i) { return new RectangleF(Wall, Top0 + i * RowH, 300 - Wall * 2, RowH); }
    RectangleF TileBox(int i) { float w = (300 - Wall * 2) / 3; return new RectangleF(Wall + i % 3 * w, Top0 + (leaves[page].Knobs.Length + i / 3) * RowH, w, RowH); }
    // 0 起：分类　100 起：货　200 起：滑杆
    public Point Spot(int code) { RectangleF r = code >= 200 ? KnobBox(code - 200) : code >= 100 ? TileBox(code - 100) : TabBox(code); return new Point((int)((Rim + (r.X + r.Width / 2) * In) * u), (int)((Rim * .6f + (r.Y + r.Height / 2) * In) * u)); }
    int Hit(Point c)
    {
        float x = (float)(c.X / u - Rim) / In, y = (float)(c.Y / u - Rim * .6f) / In;
        for (int i = 0; i < Tabs.Length; i++) if (TabBox(i).Contains(x, y)) return i; for (int i = 0; i < leaves[page].Knobs.Length; i++) if (KnobBox(i).Contains(x, y)) return 200 + i; for (int i = 0; i < tiles.Length; i++) if (TileBox(i).Contains(x, y)) return 100 + i; return -1;
    }
    public void Press(int code, int x)
    {
        if (code < 0) return; if (code < 100) { Page = Array.IndexOf(leaves, Tabs[code]); return; }
        if (code >= 200) { grip = code - 200; Slide(x); return; }
        Tile t = tiles[code - 100]; if (t.Shut) Hide(); t.Do(); if (!t.Shut) Saved(); if (Visible) Draw();
    }
    // 自测用：有没有哪页的货摆到底座下面去了
    public string Overflow() { int was = page; string bad = null; for (page = 0; page < leaves.Length && bad == null; page++) { int n = leaves[page].Tiles().Length; if (n > 0 && TileBox(n - 1).Bottom > Foot + .5f) bad = leaves[page].Name + "页有 " + n + " 样货，摆不下"; } page = was; return bad; }
    public void GoTo(string name) { Page = Array.FindIndex(leaves, l => l.Name == name); }
    RectangleF Track(int i) { RectangleF b = KnobBox(i); return new RectangleF(b.X + 22, b.Bottom - 7, b.Width - 44, 4); }
    void Slide(int x) { Knob k = leaves[page].Knobs[grip]; RectangleF r = Track(grip); double p = Math.Max(0, Math.Min(1, ((x / u - Rim) / In - r.X) / r.Width)); int v = k.Stops[(int)Math.Round(p * (k.Stops.Length - 1))]; if (v != k.Get()) { k.Put(v); Draw(); } }
    void Nudge(int i, int d) { Knob k = leaves[page].Knobs[i]; int at = Near(k) + d; if (at < 0 || at >= k.Stops.Length) return; k.Put(k.Stops[at]); Draw(); }
    static int Near(Knob k) { int v = k.Get(), b = 0; for (int i = 1; i < k.Stops.Length; i++) if (Math.Abs(k.Stops[i] - v) < Math.Abs(k.Stops[b] - v)) b = i; return b; }

    // ---- 画。颜色只有三样：韭菜绿的搪瓷、煎饼黄的层板、奶油色的墙 ----
    static readonly Color Leek = Color.FromArgb(38, 84, 58), Leek2 = Color.FromArgb(22, 56, 38), LeekLit = Color.FromArgb(74, 126, 92), Crust = Color.FromArgb(216, 160, 72), Crust2 = Color.FromArgb(164, 106, 38), CrustLit = Color.FromArgb(246, 208, 132), Cream = Color.FromArgb(250, 243, 226), Wall1 = Color.FromArgb(247, 238, 217), Wall2 = Color.FromArgb(222, 204, 170), Ink = Color.FromArgb(66, 44, 24), Fog = Color.FromArgb(150, 134, 112);
    static readonly PrivateFontCollection own = new PrivateFontCollection(); static FontFamily face;
    public static FontFamily Face { get { if (face == null) { try { own.AddFontFile(Path.Combine(Program.Dir, "招牌字.ttf")); face = own.Families[0]; } catch (Exception) { face = new FontFamily("Microsoft YaHei UI"); } } return face; } }
    static GraphicsPath Box(float x, float y, float w, float h, float d) { GraphicsPath p = new GraphicsPath(); p.AddArc(x, y, d, d, 180, 90); p.AddArc(x + w - d, y, d, d, 270, 90); p.AddArc(x + w - d, y + h - d, d, d, 0, 90); p.AddArc(x, y + h - d, d, d, 90, 90); p.CloseFigure(); return p; }
    static void Fade(Graphics g, Color a, Color b, float x, float y, float w, float h, bool across = false) { using (LinearGradientBrush q = new LinearGradientBrush(new RectangleF(x - .5f, y - .5f, w + 1, h + 1), a, b, across ? 0f : 90f)) g.FillRectangle(q, x, y, w, h); }
    // 字一律描成轮廓来填，小字也匀。align：0 靠左 1 居中 2 靠右；y 是字的中线
    public static float Word(Graphics g, string s, float size, Color c, float x, float y, int align, float most = 999, Color? edge = null)
    {
        using (GraphicsPath p = new GraphicsPath())
        {
            p.AddString(s, Face, 0, size, PointF.Empty, StringFormat.GenericTypographic); RectangleF b = p.GetBounds(); if (b.Width < .1f) return 0; float k = Math.Min(1, most / b.Width), w = b.Width * k;
            using (Matrix m = new Matrix(k, 0, 0, k, x - (align == 1 ? w / 2 : align == 2 ? w : 0) - b.X * k, y - size * .56f * k)) p.Transform(m); if (edge != null) using (Pen e = new Pen(edge.Value, size * .22f) { LineJoin = LineJoin.Round }) g.DrawPath(e, p); using (Brush f = new SolidBrush(c)) g.FillPath(f, p); return w;
        }
    }
    static void Stand(Graphics g, Bitmap b, float cx, float floor, float w, float h, double lit)   // 摆在 floor 上，脚底一圈影子。关着的退到灰里
    {
        float k = Math.Min(w / b.Width, h / b.Height), bw = b.Width * k, bh = b.Height * k, on = (float)lit;
        using (GraphicsPath p = new GraphicsPath()) { p.AddEllipse(cx - bw * .52f, floor - 3.5f, bw * 1.04f, 7); using (PathGradientBrush q = new PathGradientBrush(p) { CenterColor = Color.FromArgb((int)(120 * on), 70, 40, 12), SurroundColors = new[] { Color.FromArgb(0, 70, 40, 12) } }) g.FillPath(q, p); }
        float s = 1 - on, r = .33f * s, a1 = .30f + .70f * on; using (ImageAttributes a = new ImageAttributes())
        {
            if (on < 1) a.SetColorMatrix(new ColorMatrix(new[] { new[] { r + on, r, r, 0, 0 }, new[] { r, r + on, r, 0, 0 }, new[] { r, r, r + on, 0, 0 }, new[] { 0, 0, 0, a1, 0 }, new[] { .10f * s, .06f * s, 0, 0, 1f } }));
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(b, new[] { new PointF(cx - bw / 2, floor - bh), new PointF(cx + bw / 2, floor - bh), new PointF(cx - bw / 2, floor) }, new RectangleF(0, 0, b.Width, b.Height), GraphicsUnit.Pixel, a);
        }
    }
    static void Shelf(Graphics g, float y)   // 层板：上面一条受光的板面，前沿一道厚度，底下投一截影子
    {
        float x = Wall, w = 300 - Wall * 2; Fade(g, Color.FromArgb(105, 92, 58, 22), Color.FromArgb(0, 92, 58, 22), x, y + 6, w, 13); Fade(g, CrustLit, Crust, x, y - 5, w, 5); Fade(g, Crust, Crust2, x, y, w, 6);
        using (Pen e = new Pen(Color.FromArgb(170, 255, 236, 190), .8f)) g.DrawLine(e, x, y + .4f, x + w, y + .4f);
    }
    static void Lamp(Graphics g, float x, float y, bool on)   // 价签上的小灯：绿的是开
    {
        if (on) using (GraphicsPath p = new GraphicsPath()) { p.AddEllipse(x - 5, y - 5, 10, 10); using (PathGradientBrush q = new PathGradientBrush(p) { CenterColor = Color.FromArgb(150, 90, 200, 90), SurroundColors = new[] { Color.FromArgb(0, 90, 200, 90) } }) g.FillPath(q, p); }
        using (Brush b = new SolidBrush(on ? Color.FromArgb(58, 160, 70) : Color.FromArgb(196, 184, 164))) g.FillEllipse(b, x - 2.6f, y - 2.6f, 5.2f, 5.2f); using (Brush b = new SolidBrush(Color.FromArgb(on ? 190 : 90, 255, 255, 255))) g.FillEllipse(b, x - 1.5f, y - 1.8f, 1.8f, 1.6f);
    }
    public Bitmap Picture { get { return img; } }
    Bitmap room; int roomFor = -1;
    // 空货架：只有换大小、换层数的时候才重画
    void Room(int side, int knobs)
    {
        if (room != null && room.Width == side && roomFor == knobs) return; if (room != null) room.Dispose(); room = new Bitmap(side, side, PixelFormat.Format32bppPArgb); roomFor = knobs;
        using (Graphics g = Pen(room))
        {
            g.Clear(Color.Transparent); g.ScaleTransform((float)u, (float)u);
            for (int i = 6; i > 0; i--) using (GraphicsPath p = Box(Rim - i, Rim * .6f - i + 2.5f, 300 - Rim * 2 + i * 2, 300 - Rim * 2 + i * 2, 16 + i)) using (Brush b = new SolidBrush(Color.FromArgb(9, 20, 12, 0))) g.FillPath(b, p);
            g.TranslateTransform(Rim, Rim * .6f); g.ScaleTransform(In, In);
            using (GraphicsPath p = Box(0, 0, 300, 300, 15)) { using (LinearGradientBrush q = new LinearGradientBrush(new RectangleF(-1, -1, 302, 302), Leek, Leek2, 90f)) g.FillPath(q, p); g.SetClip(p); }
            Fade(g, Wall1, Wall2, Wall, 30, 300 - Wall * 2, Foot - 30);   // 后墙：上头亮下头暗
            using (GraphicsPath p = new GraphicsPath()) { p.AddEllipse(-30, -10, 360, 190); using (PathGradientBrush q = new PathGradientBrush(p) { CenterColor = Color.FromArgb(150, 255, 252, 238), SurroundColors = new[] { Color.FromArgb(0, 255, 252, 238) } }) { Region was = g.Clip; g.SetClip(new RectangleF(Wall, 30, 300 - Wall * 2, Foot - 30), CombineMode.Intersect); g.FillPath(q, p); g.Clip = was; } }
            Random r = new Random(5); for (int i = 0; i < 900; i++) using (Brush b = new SolidBrush(Color.FromArgb(r.Next(5, 15), r.Next(2) == 0 ? Color.White : Color.SaddleBrown))) g.FillRectangle(b, Wall + (float)r.NextDouble() * (300 - Wall * 2), 30 + (float)r.NextDouble() * (Foot - 30), 1.2f, 1.2f);   // 一点颗粒，不要塑料感
            Fade(g, Color.FromArgb(80, 60, 36, 10), Color.FromArgb(0, 60, 36, 10), Wall, 30, 300 - Wall * 2, 9); Fade(g, Color.FromArgb(70, 60, 36, 10), Color.FromArgb(0, 60, 36, 10), Wall, 30, 9, Foot - 30, true); Fade(g, Color.FromArgb(0, 60, 36, 10), Color.FromArgb(70, 60, 36, 10), 291 - 9, 30, 9, Foot - 30, true);
            Shelf(g, Top0 - 6); for (int i = 0; i < 3; i++) Shelf(g, Top0 + (i + 1) * RowH - 6);
            for (int s = 0; s < 2; s++) { float x = s == 0 ? 0 : 291; Fade(g, s == 0 ? LeekLit : Leek, s == 0 ? Leek : Leek2, x, 30, Wall, Foot - 30, true); }
            Fade(g, LeekLit, Leek, 0, 0, 300, 30); Fade(g, Color.FromArgb(70, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 0, 0, 300, 7); Fade(g, Leek, Leek2, 0, Foot, 300, 32);
            using (Pen e = new Pen(Color.FromArgb(200, Crust), .9f)) { g.DrawLine(e, 0, 29.6f, 300, 29.6f); g.DrawLine(e, 0, Foot + .4f, 300, Foot + .4f); }
            g.ResetClip(); using (GraphicsPath p = Box(.6f, .6f, 298.8f, 298.8f, 14)) using (Pen e = new Pen(Color.FromArgb(110, 170, 205, 170), .8f)) g.DrawPath(e, p);
            Word(g, "尊尼货架", 18, Cream, 14, 15.2f, 0);
        }
    }
    void Draw()
    {
        if (!Visible) return; Leaf l = leaves[page]; tiles = l.Tiles(); drew = Key(); int side = Side; if (img == null || img.Width != side) { if (img != null) img.Dispose(); img = new Bitmap(side, side, PixelFormat.Format32bppPArgb); } Room(side, l.Knobs.Length);
        using (Graphics g = Pen(img))
        {
            g.CompositingMode = CompositingMode.SourceCopy; g.DrawImageUnscaled(room, 0, 0); g.CompositingMode = CompositingMode.SourceOver; g.ScaleTransform((float)u, (float)u); g.TranslateTransform(Rim, Rim * .6f); g.ScaleTransform(In, In);
            // 门头右边：心情多少，肚子里几个盒子
            float at = 92; at += Word(g, "心情", 11.5f, Color.FromArgb(190, Cream), at, 15.5f, 0) + 5; Word(g, mood() > 99.4 ? "满" : ((int)Math.Round(mood())).ToString(), 15, mood() < 40 ? Color.FromArgb(255, 150, 120) : CrustLit, at, 15.2f, 0); Word(g, full() > 99 ? "饱了" : "肚子", 11.5f, Color.FromArgb(190, Cream), 172, 15.5f, 0);   // 盒子画的是肚子，不是心情
            Bitmap box = Good("韭菜盒子"); if (box != null) for (int i = 0; i < 5; i++) { double p = Math.Max(0, Math.Min(1, full() / 20 - i)); using (ImageAttributes a = new ImageAttributes()) { a.SetColorMatrix(new ColorMatrix { Matrix33 = (float)(.22 + .78 * p) }); float w = 17, h = w * box.Height / box.Width, x = 205 + i * 17; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(box, new[] { new PointF(x, 15 - h / 2), new PointF(x + w, 15 - h / 2), new PointF(x, 15 + h / 2) }, new RectangleF(0, 0, box.Width, box.Height), GraphicsUnit.Pixel, a); } }
            // 最上层：分类。选中的站在灯底下
            Leaf[] tabs = Tabs; int cur = l.Inner ? back : page;
            for (int i = 0; i < tabs.Length; i++)
            {
                RectangleF r = TabBox(i); bool now = i == cur; float cx = r.X + r.Width / 2, big = now ? 1 : hot == i ? .94f : .8f; Bitmap b = Good(tabs[i].Sign);
                if (now) using (GraphicsPath p = new GraphicsPath()) { p.AddPolygon(new[] { new PointF(cx - 9, 31), new PointF(cx + 9, 31), new PointF(cx + 27, Top0 - 8), new PointF(cx - 27, Top0 - 8) }); using (LinearGradientBrush q = new LinearGradientBrush(new RectangleF(0, 30, 300, Top0 - 37), Color.FromArgb(235, 255, 250, 214), Color.FromArgb(40, 255, 244, 190), 90f)) g.FillPath(q, p); }
                if (b != null) Stand(g, b, cx, 62, (r.Width - 14) * big, 28 * big, now ? 1 : hot == i ? .95 : .72); Word(g, tabs[i].Name, now ? 14 : 12.5f, now ? Leek : Color.FromArgb(190, Ink), cx, 71.5f, 1);
            }
            // 滑杆：层板前沿就是轨道，韭菜盒子在板上滑
            for (int i = 0; i < l.Knobs.Length; i++)
            {
                Knob k = l.Knobs[i]; RectangleF r = KnobBox(i), t = Track(i); float p = Near(k) / (float)(k.Stops.Length - 1), x = t.X + t.Width * p; Bitmap b = Good("韭菜盒子");
                Word(g, k.Name, 13, Ink, r.X + 13, r.Y + 17, 0); Word(g, k.Show(k.Get()), 17, Leek, r.Right - 13, r.Y + 16.5f, 2);
                using (GraphicsPath a = Box(t.X, t.Y, t.Width, t.Height, 4)) using (Brush q = new SolidBrush(Color.FromArgb(120, 96, 56, 14))) g.FillPath(q, a); if (p > .02f) using (GraphicsPath a = Box(t.X, t.Y, Math.Max(4, t.Width * p), t.Height, 4)) using (Brush q = new SolidBrush(LeekLit)) g.FillPath(q, a);
                float big = hot == 200 + i || grip == i ? 38 : 34; if (b != null) Stand(g, b, x, t.Y - .5f, big, big, 1);
            }
            // 货和价签。价签夹在层板前沿，手写似的歪一点点
            for (int i = 0; i < tiles.Length; i++)
            {
                Tile t = tiles[i]; RectangleF r = TileBox(i); bool sw = t.On != null, on = !sw || t.On(), h = hot == 100 + i; float cx = r.X + r.Width / 2, floor = r.Bottom - 9.5f; Bitmap b = Good(t.Sign);
                if (h) using (GraphicsPath p = new GraphicsPath()) { p.AddEllipse(cx - 42, r.Y - 2, 84, 62); using (PathGradientBrush q = new PathGradientBrush(p) { CenterColor = Color.FromArgb(220, 255, 251, 226), SurroundColors = new[] { Color.FromArgb(0, 255, 251, 226) } }) { Region was = g.Clip; g.SetClip(new RectangleF(r.X, r.Y, r.Width, RowH - 11), CombineMode.Intersect); g.FillPath(q, p); g.Clip = was; } }
                if (t.Say != null) Word(g, t.Say(), t.Say().Length > 3 ? 25 : 34, h ? LeekLit : Leek, cx, floor - 20, 1); else if (b != null) Stand(g, b, cx, floor, (r.Width - 20) * (h ? 1.06f : 1), 41 * (h ? 1.06f : 1), on ? 1 : .12);
                float size = 11.5f, w = Math.Min(r.Width - 6, Measure(t.Name, size) + (sw ? 23 : 13)), y = r.Bottom - 4.5f; GraphicsState keep = g.Save(); g.TranslateTransform(cx, y); g.RotateTransform(((t.Name[0] + i * 7) % 5 - 2) * .55f);
                using (GraphicsPath p = Box(-w / 2, -6.5f, w, 13.5f, 3)) { using (Matrix m = new Matrix(1, 0, 0, 1, .6f, 1.4f)) using (GraphicsPath q = (GraphicsPath)p.Clone()) using (Brush f = new SolidBrush(Color.FromArgb(80, 60, 30, 0))) { q.Transform(m); g.FillPath(f, q); } using (Brush f = new SolidBrush(on ? h ? Color.White : Cream : Color.FromArgb(230, 219, 198))) g.FillPath(f, p); using (Pen e = new Pen(Color.FromArgb(on ? 110 : 60, Crust2), .7f)) g.DrawPath(e, p); }
                if (sw) Lamp(g, -w / 2 + 8, .2f, on); Word(g, t.Name, size, on ? Ink : Fog, sw ? 5 : 0, .6f, 1, w - (sw ? 18 : 8)); g.Restore(keep);
            }
            string tip = hot >= 200 ? l.Knobs[Math.Min(l.Knobs.Length - 1, hot - 200)].Tip : hot >= 100 && hot - 100 < tiles.Length ? tiles[hot - 100].Tip : state(); Word(g, tip, 13, Color.FromArgb(235, Cream), 150, Foot + 16, 1, 276);   // 底座上一行：指着什么就讲什么
        }
        Moved(); Push(img, 255);
    }
    static float Measure(string s, float size) { using (GraphicsPath p = new GraphicsPath()) { p.AddString(s, Face, 0, size, PointF.Empty, StringFormat.GenericTypographic); return p.GetBounds().Width; } }
    protected override void Dispose(bool d) { if (d) { if (img != null) img.Dispose(); if (room != null) room.Dispose(); img = room = null; } base.Dispose(d); }
}

partial class Pet
{
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    Board board; bool pressing, atTray; int boardSide = -1; public Board Menu { get { return board; } } public bool MenuOpen { get { return board != null && board.Visible; } }
    static bool Pressed() { bool r = false; foreach (int k in new[] { 1, 2, 4 }) r |= GetAsyncKeyState(k) != 0; return r; }   // 现在按着，或者上次问过之后按过
    public void CubeClick(Point at) { if (MenuOpen) ShutMenu(); else OpenMenu(false); }
    public void ShowMenu() { OpenMenu(false); }
    public string ShutWhy = ""; void ShutMenu() { if (MenuOpen) ShutWhy = new StackTrace().GetFrame(1).GetMethod().Name + " " + Cursor.Position + " esc " + GetAsyncKeyState(27) + " " + Now.ToString("0.00"); if (board != null) board.Hide(); }
    void OpenMenu(bool tray)
    {
        if (Leaving) return; if (board == null) { board = new Board(Leaves(), () => Status().Replace("道理现在：", "") + (Ducked ? "，正小声" : ""), () => Mood, () => 100 - Hunger) { Owner = this, Saved = () => set.Save() }; }
        atTray = tray; boardSide = -1; board.TopMost = true; double want = 1.45 * baseH / 300; board.Open(Math.Max(.84 * dpi, Math.Min(1.12 * dpi, want))); BoardStep(); Pressed(); pressing = true;   // 大约是道理的一倍半，太小了字看不清，就不再缩
    }
    // 跟着道理走；点外面、按 Esc 就收
    void BoardStep()
    {
        if (!MenuOpen) return; Rectangle a = (atTray ? Screen.PrimaryScreen : Scr).WorkingArea; int n = board.Side, gap = (int)(8 * dpi), x, y;
        if (atTray) { x = a.Right - n - gap; y = a.Bottom - n - gap; }
        else
        {
            if (boardSide < 0) boardSide = Math.Min(cube.Left, (int)fx - Half) - n - gap >= a.Left ? 0 : 1;   // 左边放得下就放左边，和轮椅挨着；开着的时候不来回换边
            x = boardSide == 0 ? Math.Min(cube.Left, (int)(fx - Half)) - n - gap : (int)(fx + Half) + gap; y = (int)fy - n;
        }
        x = (int)Clamp(x, a.Left, a.Right - n); y = (int)Clamp(y, a.Top, a.Bottom - n); if (board.Left != x || board.Top != y) board.SetBounds(x, y, n, n); board.Tick();
        bool now = Pressed(); if (now && !pressing) { Point c = Cursor.Position; ClickedAt(c, WindowFromPoint(c)); } pressing = now; if (GetAsyncKeyState(27) < 0) ShutMenu();
    }
    public void OnTop(bool on) { set.Top = TopMost = on; foreach (Form f in OwnedForms) if (f != board) { f.TopMost = !on; f.TopMost = on; } }   // 跟着它的琴、牌子、气泡一起换，不然会落到它后面
    public void ClickedAt(Point c, IntPtr on) { if (MenuOpen && !board.Bounds.Contains(c) && on != cube.Handle) ShutMenu(); }

    public Board BoardWindow { get { return board; } } public void Menu8() { if (board == null) board = new Board(Leaves(), () => "", () => Mood, () => 100 - Hunger) { Owner = this, Saved = () => { } }; }   // 自测用
    static void Edit(string path) { Process.Start("notepad.exe", "\"" + path + "\""); }
    static Tile Flip(string sign, string name, string tip, Func<bool> on, Action flip) { return new Tile { Sign = sign, Name = name, Tip = tip, On = on, Do = flip }; }
    static Tile Push1(string sign, string name, string tip, Action go) { return new Tile { Sign = sign, Name = name, Tip = tip, Do = go, Shut = true }; }
    Leaf[] Leaves()
    {
        Func<string, string> file = n => Path.Combine(Program.Dir, n);
        int[] vol = Enumerable.Range(0, 21).Select(i => i * 5).ToArray();
        Tile[] sound = {
            new Tile { Sign = "宝宝哈姆", Name = "闭嘴", Tip = "马上安静，正在说的唱的全停", Do = Hush, Shut = true },
            Flip("喵的道理", "自动小声", "你看视频、听人说话唱歌时，它小声六成", () => set.Duck, delegate { set.Duck = !set.Duck; }),
            Push1("蜂鸣器", "语音文件夹", "打开语音文件夹，自己加减", delegate { Process.Start("explorer.exe", "\"" + file("语音") + "\""); }) };
        Tile[] play = {
            new Tile { Sign = "韭菜盒子", Name = "掉盒子", Tip = "隔一阵掉一个韭菜盒子，最多三个", On = () => set.Drop, Do = delegate { set.Drop = !set.Drop; if (set.Drop) nextFood = Now + 1; else foreach (Food f in foods.ToArray()) f.Close(); } },
            Flip("哈比虾", "古神来访", "古神来串门，也会来偷盒子", () => set.Gods, delegate { set.Gods = !set.Gods; if (!set.Gods) DropGuests(); }),
            Flip("奥利安狒", "自己找事", "没人理的时候自己念叨、溜达、找吃的", () => set.Fuss, delegate { set.Fuss = !set.Fuss; }),
            Push1("唢呐电棍", "加首歌", "挑 .mid 给它弹，直接拖到它身上也行", AskSong),
            Push1("说的老理", "怎么玩", "所有玩法怎么触发", delegate { MessageBox.Show(Help, "说的道理怎么玩"); }) };
        Tile[] zoo = {
            Push1("说的真理", "接活", "古神托你办的事，办成了带货币来谢", () => OpenPad(0)),
            Push1("哇袄鹅窝", "园里新闻", "谁跟谁闹翻了，你来评理", () => OpenPad(1)),
            Push1("猿神", "小剧场", "古神上门连着演，岔路口听你的", () => OpenPad(2)),
            Push1("掌柜", "小卖部", "NYN 姐贵看店，她说没有就多问两遍", () => OpenPad(3)),
            Push1("说的老理", "认证", "攒了哪些大红章", () => OpenPad(4)),
            Push1("小花花", "韭菜地", "种菜、浇水、下锅、端给客人", () => OpenPad(Pad.Farm)),
            Push1("开大啊", "ottomania", "电棍音游，拿你曲库现扒谱", () => OpenPad(Pad.Arena)),
            Push1("并集", "动物园群", "古神们的群，古神语点一下能翻译", OpenGroup),
            Push1("益虫观察", "古神图鉴", "见过哪些古神，和它们关系怎么样", OpenDex) };
        Tile[] with = {
            new Tile { Sign = "跳脸", Name = "闹铃", Tip = "到点哇袄跳脸", Do = () => board.GoTo("闹铃") },
            Flip("欧内的手", "跟着打字", "你打字，它也跟着拍", () => set.Type, delegate { set.Type = !set.Type; }),
            Flip("鸥", "坐窗口", "拖到窗口上沿就能坐住", () => set.Sit, delegate { set.Sit = !set.Sit; if (!set.Sit && Perched) { LeavePerch(); Launch(0, 0); } }),
            Flip("边牧", "出门打工", "你走开了，它也出门打工", () => set.Job, delegate { set.Job = !set.Job; }),
            Flip("说的夜鹭", "晚上报数", "你快歇了的时候报一次，一天一次", () => set.Card, delegate { set.Card = !set.Card; }),
            Push1("武器说的道理", "看战绩", "现在就看今天的战绩", ShowCard),
            Push1("曼波道理", "说句话", "打字跟它聊，也能让它办事", OpenAsk),
            Push1("草莓", "你的生日", "告诉它是哪天，只记在这台电脑上", AskBirthday) };
        Tile[] talk = {
            Push1("说的道锂电池", "接 AI", "选哪家、填自己的钥匙，按住它就锐评", AiSetup),
            Flip("说的道理海豹", "活字印刷", "锐评用电棍的声音念出来", () => set.Print, delegate { set.Print = !set.Print; if (!set.Print) voice.Stop(); }),
            Push1("洋葱头", "AI 人设", "改它是个什么样的人", () => Edit(PersonaPath)),
            Push1("鱼大嘴", "台词本", "什么情况下连着说哪几句", () => Edit(file("台词本.txt"))),
            Push1("原子氮", "反应表", "什么时候怎样、说到什么做什么", () => Edit(file("道理的反应.txt"))),
            Push1("棍之花", "语音心情", "哪条语音什么心情才说", () => Edit(file("语音心情.txt"))),
            Push1("花棉袄哇袄", "语音用法", "哪条新语音什么场合说", () => Edit(file("语音用法.txt"))),
            Push1("猿神", "小剧场剧本", "自己写一出，让古神上门来演", () => Edit(file("连续剧.txt"))),
            Push1("穆罗梅茨", "打工见闻", "它出门回来讲的事", () => Edit(file("打工见闻.txt"))) };
        Tile[] sys = {
            Flip("加速度", "轻量模式", "画质压低，老电脑也不卡", () => set.Light, delegate { SetLight(!set.Light); }),
            Flip("弥勒佛", "总在最前", "不让别的窗口盖住它", () => set.Top, delegate { OnTop(!set.Top); }),
            Flip("电击棍", "开机启动", "开机自己出来", () => AutoRun() != null, ToggleAutoRun),
            new Tile { Sign = "BIG的手", Name = "进出场", Tip = "开场问好，退出时唢呐送走", On = () => set.Greet, Do = delegate { set.Greet = !set.Greet; } },
            Push1("虫∽刺", "看看新版", "问一下 GitHub 有没有新版，只在你点的时候联网", LookNew),
            Push1("鸡蛋", "恢复大小", "变回默认大小，胖的也瘦回来", delegate { Fat = Fullness = 0; SetHeight(DefaultHeight); }),
            Push1("不列颠尼克号", "退出", "唢呐送走", SeeOff) };
        return new[] {
            new Leaf { Sign = "栗子", Name = "声音", Tiles = () => sound, Knobs = new[] {
                new Knob { Name = "音量", Tip = "拖着调，滚轮也行", Stops = vol, Get = () => set.Volume, Put = v => { set.Volume = v; voice.ApplyVolume(); }, Show = v => v == 0 ? "静音" : v + "%" },
                new Knob { Name = "鬼叫比例", Tip = "点它的时候，多少是鬼叫、多少是人话", Stops = vol, Get = () => set.Ghost, Put = v => { set.Ghost = v; voice.GhostChanged(); }, Show = v => v + "%" } } },
            new Leaf { Sign = "韭菜盒子", Name = "玩法", Tiles = () => play, Knobs = new[] { new Knob { Name = "多久自己找点事", Tip = "越长越安静，古神也来得少", Stops = new[] { 1, 2, 3, 5, 10, 20, 30, 60 }, Get = () => set.Every, Put = v => { set.Every = v; fussAt = Now + FussWait(); }, Show = v => v + " 分钟" } } },
            new Leaf { Sign = "猿神", Name = "动物园", Tiles = () => zoo },
            new Leaf { Sign = "说的道莉", Name = "陪你", Tiles = () => with },
            new Leaf { Sign = "炫狗", Name = "台词", Tiles = () => talk },
            new Leaf { Sign = "蒸汽机器人", Name = "设置", Tiles = () => sys },
            new Leaf { Name = "闹铃", Inner = true, Tiles = AlarmTiles } };
    }
    Tile[] AlarmTiles()
    {
        List<Tile> r = new List<Tile>(); DateTime now = Today();
        foreach (int each in new[] { 5, 10, 20, 30, 60 }) { int n = each; r.Add(new Tile { Say = () => n.ToString(), Name = "分钟后", Tip = n + " 分钟后哇袄跳脸", Do = delegate { SetAlarm(Today().AddMinutes(n)); } }); }
        r.Add(Push1("欧内的手", "自己定", "几分钟后，或者几点几分", AskAlarm));
        foreach (DateTime each in set.Alarms.Take(3)) { DateTime a = each; r.Add(new Tile { Say = () => a.ToString("H:mm"), Name = "点掉取消", Tip = Clock(a, now) + " 的闹铃，点一下取消", On = () => true, Do = delegate { set.Alarms.Remove(a); } }); }
        return r.ToArray();
    }
    void Hush() { voice.Stop(); band.Stop(); poem.Stop(); bell.Stop(); StopShow(); bubble.Hush(Now); guestOut.Stop(); if (talk != null) talk.Hush(Now); }
}
