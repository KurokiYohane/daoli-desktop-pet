// 说的道理桌宠：韭菜地。桌面底边三个花盆，按真实时间长，关机也长。缺水就停着不长，不会死；熟了点一下就收
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

// 一种能种的东西
class Crop
{
    public string Name, Tip; public int Minutes, Yield, Kind, Cost; public Color Leaf, Fruit; public string Head;   // Kind、Cost：种子钱
    public static readonly Crop[] All = {
        new Crop { Name = "韭菜", Tip = "割一茬长一茬，盒子的灵魂", Minutes = 60, Yield = 3, Kind = 1, Cost = 4, Leaf = Color.FromArgb(62, 158, 58), Fruit = Color.FromArgb(120, 200, 90) },
        new Crop { Name = "米诺", Tip = "一把就够，盒子皮和面都是它", Head = "米浴", Minutes = 90, Yield = 3, Kind = 1, Cost = 5, Leaf = Color.FromArgb(150, 160, 60), Fruit = Color.FromArgb(236, 190, 70) },
        new Crop { Name = "栗子头", Tip = "熟了会看你，跟道理是同一张脸", Head = "栗子", Minutes = 150, Yield = 2, Kind = 2, Cost = 6, Leaf = Color.FromArgb(70, 140, 80), Fruit = Color.FromArgb(252, 236, 206) },
        new Crop { Name = "红温椒", Tip = "没熟就红了，问它「什么之魂」熟得更快", Head = "炫狗", Minutes = 180, Yield = 2, Kind = 0, Cost = 6, Leaf = Color.FromArgb(52, 130, 60), Fruit = Color.FromArgb(222, 40, 34) },
        new Crop { Name = "牛魔冰", Tip = "含冰量极高，摸着冻手", Head = "冰块", Minutes = 240, Yield = 2, Kind = 3, Cost = 6, Leaf = Color.FromArgb(90, 190, 170), Fruit = Color.FromArgb(190, 236, 250) },
        new Crop { Name = "营养", Tip = "你缺的营养这一块，自己种", Head = "韭菜盒子", Minutes = 480, Yield = 1, Kind = 2, Cost = 12, Leaf = Color.FromArgb(80, 150, 70), Fruit = Color.FromArgb(250, 200, 50) } };
    public static Crop Of(string n) { string to; if (n != null && Rename.Crops.TryGetValue(n, out to)) n = to; return All.FirstOrDefault(c => c.Name == n); }
}

// 一盆。Grown：已经长了多少分钟；水够的时候才长
class Plot
{
    public const double Wet = 8 * 60, Late = 3 * 1440;   // 浇一次管八小时。熟了以后三天不收，叶子就黄了，还能收但少一个
    public string Kind; public double Grown; public DateTime At, WetTo; public bool Fed;   // At：上次算到什么时候　Fed：施过肥，多收一个
    public Crop Crop { get { return Crop.Of(Kind); } }
    public bool Empty { get { return Crop == null; } }
    public bool Ripe { get { return !Empty && Grown >= Crop.Minutes; } }
    public bool Dry { get { return !Empty && !Ripe && At >= WetTo; } }
    public bool Old { get { return Ripe && Grown >= Crop.Minutes + Late; } }
    public int Yield { get { return Math.Max(1, Crop.Yield + (Fed ? 1 : 0) - (Old ? 1 : 0)); } }
    public double Part { get { return Empty ? 0 : Math.Min(1, Grown / Crop.Minutes); } }
    // 走到 now。系统时间往回拨就从新的时间重新算，不倒着长
    public void Grow(DateTime now)
    {
        if (Empty) return; if (now <= At) { if ((At - now).TotalMinutes > 5) { WetTo = now + (WetTo > At ? WetTo - At : TimeSpan.Zero); At = now; } return; }
        double rest = Crop.Minutes - Grown; DateTime to = now < WetTo ? now : WetTo; double can = Math.Max(0, (to - At).TotalMinutes);
        if (rest > 0) { double use = Math.Min(rest, can); Grown += use; if (Grown >= Crop.Minutes - .001) Grown = Crop.Minutes + Math.Max(0, (now - At).TotalMinutes - use); }   // 熟透以后不用水，只记放了多久
        else Grown += (now - At).TotalMinutes; At = now;
    }
    public void Water(DateTime now) { Grow(now); WetTo = now.AddMinutes(Wet); }
    // 还要多久熟（一直有水的话），分钟
    public double Left { get { return Empty ? 0 : Math.Max(0, Crop.Minutes - Grown); } }
    const string F = "yyyyMMddHHmm";
    public override string ToString() { return Kind + "|" + Grown.ToString("0.#", CultureInfo.InvariantCulture) + "|" + At.ToString(F, CultureInfo.InvariantCulture) + "|" + WetTo.ToString(F, CultureInfo.InvariantCulture) + "|" + (Fed ? 1 : 0); }
    public static Plot Read(string s)
    {
        string[] p = (s ?? "").Split('|'); Plot q = new Plot(); double g; DateTime a, w; if (p.Length != 5 || Crop.Of(p[0]) == null || !double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out g) || !DateTime.TryParseExact(p[2], F, CultureInfo.InvariantCulture, DateTimeStyles.None, out a) || !DateTime.TryParseExact(p[3], F, CultureInfo.InvariantCulture, DateTimeStyles.None, out w)) return q;
        q.Kind = p[0]; q.Grown = Math.Max(0, g); q.At = a; q.WetTo = w; q.Fed = p[4] == "1"; return q;
    }
}

// 桌面上那排花盆。只有样子变了才重画，平时一点不占
class Pots : Layered
{
    public const int Each = 74, FaceBox = 40; readonly Action<int, bool> click; readonly Action<int> moved; Point grab; int grabX; bool down, drag; string drew = "";
    public Pots(Action<int, bool> click, Action<int> moved) { this.click = click; this.moved = moved; Text = "韭菜地"; Cursor = Cursors.Hand; }
    public void Put(Plot[] plots, int x, int bottom)
    {
        int w = (int)(Each * plots.Length * dpi), h = (int)(112 * dpi); string key = string.Join("/", plots.Select(p => p.Empty ? "空" : p.Kind + (p.Ripe ? p.Old ? "黄" : "熟" : ((int)(p.Part * 12)).ToString()) + (p.Dry ? "干" : "") + (p.Fed ? "肥" : "") + (p.Ripe && p.Crop.Head != null && Faces.Get(p.Crop.Head, FaceBox) != null ? "脸" : "")).ToArray());
        if (key != drew || Width != w) { drew = key; if (Blind) Size = new Size(w, h); else using (Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppPArgb)) { using (Graphics g = Pen(b)) { g.ScaleTransform(dpi, dpi); for (int i = 0; i < plots.Length; i++) { GraphicsState s = g.Save(); g.TranslateTransform(Each * i + Each / 2f, 108); DrawPot(g, plots[i]); g.Restore(s); } } Size = b.Size; Push(b, 255); } }
        if (!drag) { Point at = new Point(x, bottom - h); if (Location != at) Location = at; } if (!Visible) Show();
    }
    public int At(Point p) { return Math.Max(0, Math.Min(2, (int)(p.X / (Each * dpi)))); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; drag = false; grab = Cursor.Position; grabX = Left; } base.OnMouseDown(e); }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (down) { int d = Cursor.Position.X - grab.X; if (!drag && Math.Abs(d) > 6 * dpi) drag = true; if (drag) { Rectangle a = ScreenAt(Cursor.Position).WorkingArea; Location = new Point(Math.Max(a.Left, Math.Min(a.Right - Width, grabX + d)), a.Bottom - Height); } } base.OnMouseMove(e);
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e); if (e.Button == MouseButtons.Right) { click(At(e.Location), true); return; } if (!down) return; down = false; if (drag) { drag = false; moved(Left); return; } click(At(e.Location), false);
    }
    protected override void OnMouseCaptureChanged(EventArgs e) { if (down && drag) { drag = false; moved(Left); } down = false; base.OnMouseCaptureChanged(e); }

    static Color Mix(Color a, Color b, float k) { return Color.FromArgb((int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k)); }
    // 画在 (0,0) 是盆底正中、74 宽的格子里
    public static void DrawPot(Graphics g, Plot p)
    {
        Color edge = Color.FromArgb(70, 40, 24), clay = Color.FromArgb(204, 108, 62), soil = p.Empty ? Color.FromArgb(120, 84, 56) : p.Dry ? Color.FromArgb(176, 140, 98) : Color.FromArgb(82, 54, 36);
        if (!p.Empty) Plant(g, p);
        using (System.Drawing.Pen e = new System.Drawing.Pen(edge, 2.2f) { LineJoin = LineJoin.Round }) using (Brush c = new SolidBrush(clay)) using (Brush rim = new SolidBrush(Color.FromArgb(222, 128, 78))) using (Brush d = new SolidBrush(soil))
        {
            PointF[] pot = { new PointF(-24, -30), new PointF(24, -30), new PointF(18, 0), new PointF(-18, 0) }; g.FillPolygon(c, pot); g.DrawPolygon(e, pot);
            g.FillEllipse(d, -23, -38, 46, 11); using (GraphicsPath r = Round(new RectangleF(-28, -36, 56, 11), 6)) { g.FillPath(rim, r); g.DrawPath(e, r); }
            if (p.Dry) { g.DrawLines(e, new[] { new PointF(-8, -26), new PointF(-3, -18), new PointF(-9, -10) }); g.DrawLines(e, new[] { new PointF(8, -26), new PointF(12, -17) }); }
            if (p.Fed) using (Brush w = new SolidBrush(Color.FromArgb(255, 240, 200))) for (int i = 0; i < 4; i++) g.FillEllipse(w, -16 + i * 9, -14 + i % 2 * 5, 4, 4);
        }
        if (p.Empty) using (System.Drawing.Pen e = new System.Drawing.Pen(Color.FromArgb(150, 255, 255, 255), 3) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { g.DrawLine(e, -6, -14, 6, -14); g.DrawLine(e, 0, -20, 0, -8); }
        if (p.Dry) Drop(g, 22, -52);
    }
    static void Drop(Graphics g, float x, float y) { using (GraphicsPath t = new GraphicsPath()) using (Brush b = new SolidBrush(Color.FromArgb(70, 160, 240))) using (System.Drawing.Pen e = new System.Drawing.Pen(Color.FromArgb(30, 70, 130), 1.8f)) { t.AddBezier(x, y - 10, x + 3, y - 4, x + 7, y, x + 6, y + 4); t.AddBezier(x + 6, y + 4, x + 4, y + 10, x - 4, y + 10, x - 6, y + 4); t.AddBezier(x - 6, y + 4, x - 7, y, x - 3, y - 4, x, y - 10); g.FillPath(b, t); g.DrawPath(e, t); } }
    static void Plant(Graphics g, Plot p)
    {
        Crop c = p.Crop; float k = (float)(.18 + .82 * p.Part), droop = p.Dry ? .55f : 1; Color leaf = p.Old ? Mix(c.Leaf, Color.FromArgb(206, 176, 60), .7f) : p.Dry ? Mix(c.Leaf, Color.FromArgb(170, 150, 90), .55f) : c.Leaf, line = Color.FromArgb(34, 60, 30); int n = c.Name == "韭菜" ? 9 : c.Name == "米诺" ? 7 : 5; float high = c.Name == "营养" ? 44 : c.Name == "牛魔冰" ? 46 : 62;
        for (int i = 0; i < n; i++)
        {
            float u = n == 1 ? 0 : i * 2f / (n - 1) - 1, x0 = u * 13, x1 = u * (20 + 8 * k) * (2 - droop), y1 = -34 - high * k * droop * (1 - .28f * u * u), w = c.Name == "韭菜" ? 5.5f : 3.6f;
            using (System.Drawing.Pen o = new System.Drawing.Pen(line, w + 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) using (System.Drawing.Pen s = new System.Drawing.Pen(i % 2 == 0 ? leaf : Mix(leaf, Color.White, .18f), w) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { g.DrawBezier(o, x0, -32, x0, -40, x1 * .6f, y1 + 10 * k, x1, y1); g.DrawBezier(s, x0, -32, x0, -40, x1 * .6f, y1 + 10 * k, x1, y1); }
            if (c.Name == "韭菜") { if (p.Ripe && i % 4 == 0) Dot(g, Color.White, x1, y1, 4.5f); continue; }
            if (c.Name == "牛魔冰" || c.Name == "栗子头" || c.Name == "红温椒") for (int m = 1; m < 3; m++) { float f = m / 3f, lx = x0 + (x1 - x0) * f, ly = -34 + (y1 + 34) * f; using (Brush b = new SolidBrush(leaf)) using (System.Drawing.Pen o = new System.Drawing.Pen(line, 1.3f)) { g.FillEllipse(b, lx - 7 * k, ly - 4 * k, 14 * k, 8 * k); g.DrawEllipse(o, lx - 7 * k, ly - 4 * k, 14 * k, 8 * k); } }
            if (c.Name == "营养") Dot(g, p.Ripe && i % 2 == 0 ? c.Fruit : leaf, x1, y1, 7 * k + 1.5f); else if (p.Part > .55) Dot(g, p.Ripe ? c.Fruit : Mix(c.Fruit, leaf, .55f), x1, y1 + (c.Name == "米诺" ? 0 : 5), c.Name == "米诺" ? 4.6f : c.Name == "栗子头" ? 8 * (float)p.Part : 5.5f * (float)p.Part);
            if (c.Name == "营养" && p.Ripe && i % 2 == 0) using (Brush b = new SolidBrush(Color.FromArgb(140, 90, 10))) g.FillRectangle(b, x1 - 2.2f, y1 - 2.2f, 4.4f, 4.4f);
        }
        if (p.Ripe && c.Head != null) { Bitmap face = Faces.Get(c.Head, FaceBox); if (face != null) for (int i = 0; i < 3; i++) Sign.Pic(g, face, i == 1 ? new RectangleF(-14, -30 - high * droop - 12, 28, 28) : new RectangleF(i == 0 ? -34 : 12, -30 - high * droop * .7f, 23, 23)); }   // 熟了的长出脸来
        if (p.Ripe && !p.Old) using (System.Drawing.Pen s = new System.Drawing.Pen(Color.FromArgb(255, 226, 90), 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) foreach (PointF q in new[] { new PointF(-27, -88), new PointF(27, -78) }) { g.DrawLine(s, q.X - 5, q.Y, q.X + 5, q.Y); g.DrawLine(s, q.X, q.Y - 5, q.X, q.Y + 5); }
    }
    static void Dot(Graphics g, Color c, float x, float y, float r) { using (Brush b = new SolidBrush(c)) using (System.Drawing.Pen e = new System.Drawing.Pen(Color.FromArgb(70, 50, 30), 1.4f)) { g.FillEllipse(b, x - r, y - r, r * 2, r * 2); g.DrawEllipse(e, x - r, y - r, r * 2, r * 2); } }
}

partial class Pet
{
    public const int PlotCount = 3; Plot[] land; Pots pots; double farmAt = 3; bool[] rang, begged; bool potsHeld; public Layered PotsWindow { get { return pots; } }
    public Plot[] Land { get { if (land == null) land = Enumerable.Range(0, PlotCount).Select(i => Plot.Read(memo["地 " + i])).ToArray(); return land; } }
    void KeepLand() { for (int i = 0; i < PlotCount; i++) memo["地 " + i] = Land[i].Empty ? null : Land[i].ToString(); memo.Save(); }
    public int Bag(string crop) { int v; return int.TryParse(memo["菜 " + crop] ?? "0", out v) ? Math.Max(0, v) : 0; }
    void PutBag(string crop, int n) { int v = Math.Max(0, Bag(crop) + n); memo["菜 " + crop] = v == 0 ? null : v.ToString(); }
    void GrowAll() { DateTime now = Today(); foreach (Plot p in Land) p.Grow(now); }
    public bool PotsOn { get { return memo["花盆收起来"] == null; } set { memo["花盆收起来"] = value ? null : "1"; memo.Save(); farmAt = 0; } }

    void FarmStep(double t)
    {
        if (t < farmAt) return; farmAt = t + (pots != null && pots.Visible ? 5 : 20); if (Land.All(p => p.Empty)) { if (pots != null && pots.Visible) pots.Hide(); return; }
        if (rang == null) { rang = Land.Select(p => p.Ripe).ToArray(); begged = Land.Select(p => p.Dry).ToArray(); } GrowAll(); bool ripe = false, thirsty = false; for (int i = 0; i < PlotCount; i++) { if (Land[i].Ripe && !rang[i]) { ripe = true; RipeNow(Land[i]); } if (Land[i].Dry && !begged[i]) thirsty = true; rang[i] = Land[i].Ripe; begged[i] = Land[i].Dry; } if (ripe || thirsty) KeepLand();
        ShowPots(); if (thirsty && !ripe) FarmTalk("地干了", "地都裂了，跟我脸一样长", "浇口水呗，点一下花盆就行");
    }
    void ShowPots()
    {
        bool show = PotsOn && !Leaving && !dark && Land.Any(p => !p.Empty); if (!show) { if (pots != null && pots.Visible) pots.Hide(); return; }
        if (pots == null) pots = new Pots(PotClick, x => { memo["花盆位置"] = x.ToString(); memo.Save(); }) { Owner = this }; pots.TopMost = set.Top; int px; Rectangle a = Screen.PrimaryScreen.WorkingArea; int wide = (int)(Pots.Each * PlotCount * dpi); if (!int.TryParse(memo["花盆位置"], out px) || !Screen.AllScreens.Any(s => px >= s.WorkingArea.Left - 8 && px + wide <= s.WorkingArea.Right + 8)) px = a.Left + (int)(24 * dpi);
        Rectangle on = Screen.FromPoint(new Point(px + wide / 2, a.Top + a.Height / 2)).WorkingArea; pots.Put(Land, px, on.Bottom);
    }
    public int Rung; void RipeNow(Plot p) { Rung++; Post("地里熟了", null, p.Kind); FarmTalk("地里熟了", p.Kind + "熟了，在盆里看着你呢", "点花盆就收，别卡在这里"); }
    // 地里的事顺嘴说一句，说不上就算了，不追着念叨
    void FarmTalk(string when, params string[] says) { if (!Idle || asleep || Sulking || Working || Posing || Asking || guest != null || voice.Out.Playing || bubble.Active(Now) || !Free() || HushNow) return; Tell(new Script { When = when, Raw = when, Says = says.Select((s, i) => new Seg { Text = s, Acts = i == 0 ? new[] { "扭" } : new string[0] }).ToList() }, true); }
    void PotClick(int i, bool right)
    {
        GrowAll(); Plot p = Land[i]; if (right || p.Empty) { OpenPad(Pad.Farm); return; } if (p.Ripe) { Harvest(i); return; } if (p.Dry) { WaterAll(); return; }
        if (Idle && !Sulking) bubble.Say(p.Kind + "，再过" + Span((int)Math.Ceiling(p.Left)) + "熟", Now, 2.4, false);
    }

    // ---- 能做的事。返回 null 是办成了，不然是为什么没办成 ----
    public string Sow(int i, string kind) { Crop c = Crop.Of(kind); if (c == null) return "没有这种种子"; if (!Land[i].Empty) return "这盆种着呢"; if (Coffer[c.Kind] < c.Cost) return Purse.Names[c.Kind] + "不够，还差 " + (c.Cost - Coffer[c.Kind]) + " 个"; Pay(c.Kind, c.Cost); DateTime now = Today(); Land[i] = new Plot { Kind = kind, At = now, WetTo = now.AddMinutes(Plot.Wet) }; KeepLand(); diary.Add("种菜", Now); farmAt = 0; return null; }
    public string WaterAll()
    {
        GrowAll(); Plot[] need = Land.Where(p => !p.Empty && !p.Ripe && (p.WetTo - p.At).TotalMinutes < Plot.Wet - 30).ToArray(); if (need.Length == 0) return Land.All(p => p.Empty) ? "地里什么都没种" : Land.All(p => p.Empty || p.Ripe) ? "都熟了，该收了，不用浇" : "都湿着呢，别急别急别急";
        foreach (Plot p in need) p.Water(Today()); KeepLand(); diary.Add("浇水", Now); farmAt = 0; ShowPots(); return null;
    }
    public string Harvest(int i)
    {
        GrowAll(); Plot p = Land[i]; if (!p.Ripe) return p.Empty ? "这盆是空的" : "还没熟，再过" + Span((int)Math.Ceiling(p.Left)); int n = p.Yield; string kind = p.Kind; PutBag(kind, n); diary.Add("收菜", Now, n); if (kind == "营养") Medal("补上了");
        if (kind == "韭菜") { DateTime now = Today(); Land[i] = new Plot { Kind = kind, At = now, WetTo = p.WetTo > now ? p.WetTo : now }; } else Land[i] = new Plot(); KeepLand(); farmAt = 0; ShowPots();   // 韭菜割了还长，不用再买种子
        if (Idle && !Sulking && !Asking) { bubble.Say("收了 " + n + " 份" + kind, Now, 2, false); Act("跳", true); } return null;
    }
    public string HarvestAll() { GrowAll(); int[] can = Enumerable.Range(0, PlotCount).Where(i => Land[i].Ripe).ToArray(); if (can.Length == 0) return "还没有熟的"; foreach (int i in can) Harvest(i); return null; }
    public string Manure(int i) { Plot p = Land[i]; if (p.Empty || p.Ripe) return "没什么可施的"; if (p.Fed) return "施过了，再施要烧根"; if (Coffer[1] < 6) return "韭菜盒子不够，还差 " + (6 - Coffer[1]) + " 个"; Pay(1, 6); p.Fed = true; KeepLand(); farmAt = 0; return null; }
    public string DigUp(int i) { if (Land[i].Empty) return "本来就是空的"; Land[i] = new Plot(); KeepLand(); farmAt = 0; return null; }

    // ---- 来串门的看见你的地：熟人帮着浇水，有仇的顺手拔菜。弹飞它就拔不走 ----
    public string ForceFarm; public int Pulled;
    string FarmErrand()
    {
        if (!set.Gods || Land.All(p => p.Empty)) return null; GrowAll(); int love = Tie.Love; string day = Memo.Day(Today()); if (ForceFarm != null) return ForceFarm;
        if (Land.Any(p => p.Dry) && love >= 15 && rnd.Next(100) < 70) return "帮浇"; if (!Locked && Land.Any(p => p.Ripe) && memo["拔过菜"] != day && (love <= -15 && rnd.Next(100) < 55 || Temper == "贪吃" && love < Bro && rnd.Next(100) < 25)) return "拔菜"; return null;
    }
    bool FarmAct(string what, double t, double dt, double ty)
    {
        string n = god.Name; double px = pots != null && pots.Visible ? pots.Left + pots.Width / 2.0 : Scr.WorkingArea.Left + 150 * dpi; double k = Math.Min(1, dt * 4); gx += (px - gx) * k; gy += (ty - gy) * k; if (!didIt) { didIt = true; streetN = 0; streetAt = t + .9; } if (t < streetAt || voice.Out.Playing && t < streetAt + 4) return false; int s = streetN++;
        if (what == "帮浇")
        {
            if (s == 0) { hopAt = t; streetAt = t + Utter(Any(rnd, "你这地红温了，我给它降降", "前期没处理好啊，我来补", "我带了尊尼获加，浇点？算了，浇水"), null, 2.2, false, n); return false; }
            if (s == 1) { if (WaterAll() == null) { Past(n, "帮主人浇过地"); Fond(2); diary.Add("帮浇", Now); } streetAt = t + 1; hopAt = t; return false; } if (s == 2 && Idle) { streetAt = t + Answer("好的", Any(rnd, "谢了，熟了漏送你一份", "自己人，好汉", "这辅助，仅次于我"), "扭"); return false; } return true;
        }
        int i = Array.FindIndex(Land, p => p.Ripe); if (s == 0) { if (i < 0) return true; hopAt = t; streetAt = t + 2.6 + Utter(Any(rnd, "我刷个三狼，顺手刷你家的菜", "我缺营养，这一块你给我补", "你别追啊，别追啦"), null, 2.2, false, n); if (Idle) After(1.2, () => { if (Idle) bubble.Say("它偷野，点它！", Now, 2.4, false); }); return false; }
        if (s == 1) { if (i >= 0) { string kind = Land[i].Kind; Land[i] = kind == "韭菜" ? new Plot { Kind = kind, At = Today(), WetTo = Land[i].WetTo } : new Plot(); KeepLand(); farmAt = 0; ShowPots(); Pulled++; memo["拔过菜"] = Memo.Day(Today()); memo.Save(); Past(n, "拔过主人地里的" + kind); Fond(-4); diary.Add("被拔菜", Now); Post("被拔菜", n, kind); streetAt = t + Utter(Any(rnd, "寄回去了，寄了", "冲刺，冲刺", "走位，走位"), null, 1.2, false, n); if (!down) Feel(-3, n + "拔了咱家菜"); } return false; } return true;
    }

    // 街坊本「韭菜地」那一页
    int sowAt = -1; List<PadRow> FarmRows()
    {
        GrowAll(); List<PadRow> l = new List<PadRow>(); l.Add(new PadRow { Title = "地里", Tall = 196, Sig = string.Join("/", Land.Select(p => p + "" + p.Ripe).ToArray()) + Today().Hour, Art = Field }); for (int i0 = 0; i0 < PlotCount; i0++)
        {
            int i = i0; Plot p = Land[i]; if (p.Empty) { l.Add(new PadRow { Title = (i + 1) + " 号盆：空着", Note = sowAt == i ? "在下面挑一样种" : "", Dim = sowAt != i, Button = sowAt == i ? "先不种" : "种东西", Do = () => { sowAt = sowAt == i ? -1 : i; return sowAt == i ? "种点什么？在下面挑" : "行，先空着"; } }); continue; }
            string state = p.Ripe ? p.Old ? "熟过头了，叶子都黄了，快收" : "熟了，能收 " + p.Yield + " 份" : (p.Dry ? "干了，不浇就不长。" : "水还够 " + Span((int)Math.Max(1, (p.WetTo - p.At).TotalMinutes)) + "。") + "再过 " + Span((int)Math.Ceiling(p.Left)) + "熟";
            l.Add(new PadRow { Title = (i + 1) + " 号盆：" + p.Kind, Note = state, Right = p.Fed ? "施过肥" : "", Bar = p.Part, Button = p.Ripe ? "收" : p.Dry ? "浇水" : p.Fed ? null : "施肥 6", Kind = p.Ripe || p.Dry || p.Fed ? -1 : 1, Can = p.Ripe || p.Dry || Coffer[1] >= 6, Do = p.Ripe ? () => Harvest(i) ?? "收了，在下面的菜篮子里" : p.Dry ? () => WaterAll() ?? "都浇上了" : p.Fed ? (Func<string>)null : () => Manure(i) ?? "施上了，能多收一份" });
        }
        if (sowAt >= 0 && Land[sowAt].Empty) { l.Add(Head1("种什么")); foreach (Crop c0 in Crop.All) { Crop c = c0; l.Add(new PadRow { Title = c.Name, Face = c.Head ?? "韭菜盒子", Note = c.Tip, Right = Span(c.Minutes) + "，收 " + c.Yield + " 份", Kind = c.Kind, Button = c.Cost.ToString(), Can = Coffer[c.Kind] >= c.Cost, Do = () => { string no = Sow(sowAt, c.Name); if (no == null) sowAt = -1; return no ?? c.Name + "种下了，记得浇水"; } }); } }
        else sowAt = -1;
        l.Add(new PadRow { Title = "浇一次水管八小时", Note = "没水就停着不长，不会死。熟人路过会帮着浇，有仇的来偷野。花盆可以左右拖", Dim = true, Button = PotsOn ? "收起花盆" : "摆出来", Do = () => { PotsOn = !PotsOn; return PotsOn ? "摆桌面上了" : "收起来了，照样长"; } });
        l.AddRange(CookRows()); return l;
    }
    // 页头那块地：天色跟着真实时间走
    void Field(Graphics g, RectangleF b, float d)
    {
        int h = Today().Hour; bool night = h < 6 || h >= 19, dusk = h >= 17 && !night; Color a = night ? Color.FromArgb(26, 34, 74) : dusk ? Color.FromArgb(246, 158, 96) : Color.FromArgb(132, 200, 236), z = night ? Color.FromArgb(74, 84, 130) : dusk ? Color.FromArgb(252, 218, 160) : Color.FromArgb(222, 242, 246); using (GraphicsPath p = Sign.Round(b, 10 * d)) g.SetClip(p, CombineMode.Intersect); Sign.Fade(g, a, z, b);
        float sx = b.Right - 74 * d; if (night) { using (Brush q = new SolidBrush(Color.FromArgb(150, 255, 255, 255))) for (int i = 0; i < 26; i++) g.FillEllipse(q, b.X + (i * 97 % 580) * d, b.Y + (6 + i * 37 % 78) * d, 2 * d, 2 * d); } Sign.Pic(g, Faces.Get(night ? "栗子" : "说的道理", (int)(54 * d)), new RectangleF(sx, b.Y + 8 * d, 54 * d, 54 * d));   // 白天的太阳是道理，晚上的月亮是栗子，同一张脸
        using (Brush q = new SolidBrush(Color.FromArgb(night ? 60 : 92, night ? 92 : 156, night ? 72 : 76))) { g.FillEllipse(q, b.X - 60 * d, b.Bottom - 84 * d, 380 * d, 120 * d); g.FillEllipse(q, b.X + 240 * d, b.Bottom - 74 * d, 460 * d, 120 * d); } Sign.Fade(g, Color.FromArgb(142, 98, 60), Color.FromArgb(104, 68, 42), new RectangleF(b.X, b.Bottom - 44 * d, b.Width, 44 * d));
        for (int i = 0; i < PlotCount; i++) { Plot p = Land[i]; float cx = b.X + b.Width * (i * 2 + 1) / (PlotCount * 2) - 14 * d; GraphicsState s = g.Save(); g.TranslateTransform(cx, b.Bottom - 34 * d); g.ScaleTransform(1.22f * d, 1.22f * d); Pots.DrawPot(g, p); g.Restore(s); Sign.Word(g, p.Empty ? "空着" : p.Ripe ? p.Kind + "，熟了" : p.Kind + " " + (int)(p.Part * 100) + "%", 15 * d, p.Ripe ? Color.Gold : Sign.Cream, cx, b.Bottom - 15 * d, 1, b.Width / 3 - 12 * d); }
    }
    string FarmBrief()
    {
        if (Land.All(p => p.Empty)) return ""; GrowAll(); return "\n主人桌面上的花盆：" + string.Join("，", Land.Where(p => !p.Empty).Select(p => p.Kind + (p.Ripe ? "熟了等着收" : p.Dry ? "干着没浇水" : "再过" + Span((int)Math.Ceiling(p.Left)) + "熟")).ToArray()) + "。";
    }
}
