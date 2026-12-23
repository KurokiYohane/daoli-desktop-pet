// 说的道理桌宠：杂货铺和衣柜。货币有了去处：吃的、用的当场见效；行头买了就是自己的，戴着满屏跑
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;

class Good { public string Name, Tip; public int Kind, Cost; public bool Wear; public Func<Pet, string> Use; }

// 头上的行头。窗口跟着它走，角度变了才重画
class Hat : Layered
{
    string drew = ""; protected override bool ClickThrough { get { return true; } } public Hat() { Text = "行头"; }
    // head：头顶中间；u：道理多宽
    public void Put(string name, PointF head, float u, double angle, Rectangle area)
    {
        int n = (int)(u * 1.5f); int step = (int)Math.Round(angle / 4) * 4; string key = name + n + "," + step; Point at = new Point((int)head.X - n / 2, (int)head.Y - n / 2);
        if (key != drew) { drew = key; if (!Blind) using (Bitmap b = new Bitmap(n, n, PixelFormat.Format32bppPArgb)) { using (Graphics g = Pen(b)) { g.TranslateTransform(n / 2f, n / 2f); g.RotateTransform(step); g.ScaleTransform(u / 100, u / 100); Draw(g, name); } Size = b.Size; Push(b, 255); } }
        if (Location != at) Location = at; if (!Visible) Show();
    }
    static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }
    static void Shape(Graphics g, Color c, params float[] p) { PointF[] q = new PointF[p.Length / 2]; for (int i = 0; i < q.Length; i++) q[i] = new PointF(p[i * 2], p[i * 2 + 1]); using (Brush b = new SolidBrush(c)) using (System.Drawing.Pen e = new System.Drawing.Pen(Color.FromArgb(40, 30, 20), 2.2f) { LineJoin = LineJoin.Round }) { g.FillPolygon(b, q); g.DrawPolygon(e, q); } }
    static void Oval(Graphics g, Color c, float x, float y, float w, float h, bool edge = true) { using (Brush b = new SolidBrush(c)) using (System.Drawing.Pen e = new System.Drawing.Pen(Color.FromArgb(40, 30, 20), 2.2f)) { g.FillEllipse(b, x, y, w, h); if (edge) g.DrawEllipse(e, x, y, w, h); } }
    static void Bar(Graphics g, Color c, float x, float y, float w, float h) { using (GraphicsPath p = Round(new RectangleF(x, y, w, h), Math.Min(w, h) * .45f)) using (Brush b = new SolidBrush(c)) using (System.Drawing.Pen e = new System.Drawing.Pen(Color.FromArgb(40, 30, 20), 2.2f)) { g.FillPath(b, p); g.DrawPath(e, p); } }
    // 画在 100 宽的脸上，(0,0) 是头顶中间，往下是正
    public static void Draw(Graphics g, string name)
    {
        switch (name)
        {
            case "圣诞帽": Shape(g, C(214, 34, 40), -34, 6, -18, -30, 10, -46, 36, -30, 44, -8, 30, -18, 34, 6); Bar(g, Color.White, -40, 0, 80, 14); Oval(g, Color.White, 36, -14, 17, 17); break;
            case "厨师帽": Oval(g, Color.White, -40, -46, 38, 36); Oval(g, Color.White, 2, -46, 38, 36); Oval(g, Color.White, -22, -56, 44, 42); Shape(g, Color.White, -28, -20, 28, -20, 25, 8, -25, 8); using (Brush b = new SolidBrush(Color.White)) g.FillRectangle(b, -26, -28, 52, 16); break;
            case "蝴蝶结": Shape(g, C(240, 90, 150), 4, -2, -26, -20, -30, 0, -26, 18); Shape(g, C(240, 90, 150), 4, -2, 34, -20, 38, 0, 34, 18); Oval(g, C(214, 50, 116), -5, -10, 18, 17); break;
            case "草帽": Oval(g, C(232, 190, 96), -58, -6, 116, 24); Oval(g, C(240, 204, 116), -30, -34, 60, 44); Bar(g, C(190, 40, 40), -30, -7, 60, 9); break;
            case "小黄帽": Oval(g, C(255, 210, 30), -36, -32, 72, 52); Shape(g, C(255, 210, 30), -40, 4, 54, 4, 58, 12, -40, 12); break;
            case "博士帽": Shape(g, C(40, 40, 48), -26, -8, 26, -8, 24, 12, -24, 12); Shape(g, C(28, 28, 34), 0, -34, 54, -16, 0, 2, -54, -16); using (System.Drawing.Pen e = new System.Drawing.Pen(C(240, 196, 40), 3)) { g.DrawLine(e, 0, -16, 44, -10); g.DrawLine(e, 44, -10, 44, 14); } Oval(g, C(240, 196, 40), 40, 12, 8, 10, false); break;
            case "光环": using (System.Drawing.Pen e = new System.Drawing.Pen(Color.FromArgb(120, 255, 226, 90), 13)) g.DrawEllipse(e, -34, -38, 68, 20); using (System.Drawing.Pen e = new System.Drawing.Pen(C(255, 232, 110), 6)) g.DrawEllipse(e, -34, -38, 68, 20); break;
            case "皇冠": Shape(g, C(250, 200, 40), -34, 8, -40, -28, -18, -10, 0, -38, 18, -10, 40, -28, 34, 8); Oval(g, C(220, 40, 50), -6, -10, 12, 12); Oval(g, C(40, 120, 220), -26, -6, 9, 9); Oval(g, C(40, 120, 220), 17, -6, 9, 9); break;
            case "竹蜻蜓": using (System.Drawing.Pen e = new System.Drawing.Pen(C(150, 110, 50), 4)) g.DrawLine(e, 0, 4, 0, -26); Oval(g, C(250, 210, 60), -44, -34, 42, 10); Oval(g, C(250, 210, 60), 2, -34, 42, 10); Oval(g, C(220, 60, 50), -5, -35, 10, 11); Oval(g, C(90, 140, 220), -13, -2, 26, 13); break;
            case "头带": Bar(g, Color.White, -47, 12, 94, 12); Oval(g, C(220, 30, 40), -6, 12, 12, 12, false); Shape(g, Color.White, 44, 16, 66, 6, 62, 16, 68, 26); break;
            case "韭菜": for (int i = -2; i <= 2; i++) using (System.Drawing.Pen e = new System.Drawing.Pen(i % 2 == 0 ? C(60, 160, 60) : C(90, 190, 80), 7) { StartCap = LineCap.Round, EndCap = LineCap.Triangle }) g.DrawBezier(e, i * 4, 8, i * 6, -14, i * 12, -30, i * 19, -40 + Math.Abs(i) * 9); break;
            case "斗笠": Shape(g, C(214, 178, 104), -62, 10, 0, -44, 62, 10, 34, 16, -34, 16); using (System.Drawing.Pen e = new System.Drawing.Pen(C(150, 112, 56), 2)) { g.DrawLine(e, 0, -42, -30, 14); g.DrawLine(e, 0, -42, 0, 15); g.DrawLine(e, 0, -42, 30, 14); g.DrawLine(e, -38, -9, 38, -9); } break;
            case "辣椒夹": foreach (int k in new[] { -1, 1 }) { Shape(g, C(222, 40, 34), k * 8, -14, k * 20, -22, k * 36, -12, k * 46, 10, k * 28, 4, k * 12, 0); Shape(g, C(70, 150, 60), k * 4, -20, k * 14, -26, k * 16, -14, k * 6, -10); } break;
            case "鸡蛋壳": Shape(g, C(252, 240, 216), -44, 14, -40, -14, -22, -34, 0, -42, 22, -34, 40, -14, 44, 14, 32, 4, 20, 18, 8, 4, -6, 18, -20, 4, -32, 18); break;
            case "拳击头盔": Shape(g, C(206, 30, 36), -46, 30, -46, -6, -28, -28, 28, -28, 46, -6, 46, 30, 32, 30, 30, 8, -30, 8, -32, 30); Bar(g, Color.White, -26, -18, 52, 12); break;
            case "安全帽": Shape(g, C(255, 190, 0), -38, 6, -34, -18, -16, -34, 16, -34, 34, -18, 38, 6); Bar(g, C(255, 170, 0), -46, 2, 92, 9); Bar(g, C(255, 214, 80), -6, -38, 12, 40); break;
        }
    }
}

partial class Pet
{
    double shownTilt, shownHigh;   // 画出来的道理歪了多少、多高，帽子跟着走
    public static readonly Good[] Goods = {
        new Good { Name = "韭菜盒子", Tip = "现煎一个，掉在屏幕上", Kind = 1, Cost = 20, Use = p => p.Buy1(false) }, new Good { Name = "铜钱盒子", Tip = "发光的，吃了抽奖包中", Kind = 1, Cost = 60, Use = p => p.Buy1(true) },
        new Good { Name = "看门锁", Tip = "一天之内没有小偷", Kind = 0, Cost = 40, Use = p => p.LockUp(24) }, new Good { Name = "安神香", Tip = "道理的心情一下好起来", Kind = 3, Cost = 30, Use = p => p.Incense() },
        new Good { Name = "大喇叭", Tip = "喊一嗓子，马上有熟人来", Kind = 2, Cost = 15, Use = p => p.Shout() }, new Good { Name = "匿名信", Tip = "挑一对冤家，替它们写信和好", Kind = 2, Cost = 35, Use = p => p.Letter() },
        new Good { Name = "加场票", Tip = "大戏的下一集马上开演", Kind = 0, Cost = 25, Use = p => p.Encore() }, new Good { Name = "减肥茶", Tip = "胖的立刻瘦回来", Kind = 3, Cost = 15, Use = p => p.Tea() },
        W("韭菜", 1, 30), W("蝴蝶结", 3, 40), W("小黄帽", 0, 40), W("草帽", 1, 50), W("头带", 0, 50), W("厨师帽", 1, 60), W("安全帽", 0, 60), W("竹蜻蜓", 2, 70), W("圣诞帽", 3, 70), W("博士帽", 2, 80), W("光环", 3, 90), W("皇冠", 2, 120), W("斗笠", 1, 45), W("辣椒夹", 0, 45), W("鸡蛋壳", 2, 55), W("拳击头盔", 0, 80) };
    static Good W(string name, int kind, int cost) { return new Good { Name = name, Tip = "行头，买了就是自己的", Kind = kind, Cost = cost, Wear = true, Use = p => null }; }

    // 返回 null：买成了；不然是为什么没买成，不扣钱
    public string Shop(string name)
    {
        Good g = Goods.FirstOrDefault(x => x.Name == name); if (g == null) return "没有这个货"; if (g.Wear && memo["行头 " + name] != null) { memo["戴着"] = memo["戴着"] == name ? null : name; memo.Save(); return null; }
        if (Coffer[g.Kind] < g.Cost) return Purse.Names[g.Kind] + "不够，还差 " + (g.Cost - Coffer[g.Kind]) + " 个"; string no = g.Use(this); if (no != null) return no; Pay(g.Kind, g.Cost); diary.Add("买东西", Now);
        if (g.Wear) { memo.Mark("行头 " + name, Today()); memo["戴着"] = name; if (Idle && !Sulking) { Feel(6, "新行头"); bubble.Say(Any(rnd, "怎么样，正不正", "你别说，还挺合头", "这顶我能戴到散伙"), Now, 2.6, false); Act("扭", true); } } memo.Save(); return null;
    }
    public string Wearing { get { return memo["戴着"]; } }
    string Buy1(bool coin) { if (Leaving || Out) return "道理不在家"; if (foods.Count >= 3) return "地上够多了，先吃完"; NextIsCoin(coin); DropFood(); return null; }
    double locked { get { DateTime d; return DateTime.TryParseExact(memo["锁到"] ?? "", "yyyyMMddHHmm", null, System.Globalization.DateTimeStyles.None, out d) ? (d - Today()).TotalHours : -1; } } public bool Locked { get { double h = locked; return h > 0 && h < 72; } }
    string LockUp(int hours) { if (locked > hours / 2.0 && locked < 72) return "锁还好着呢，过期再换"; memo["锁到"] = Today().AddHours(hours).ToString("yyyyMMddHHmm"); memo.Save(); return null; }
    string Incense() { if (Mood > 80) return "它现在高兴着呢，别浪费"; asleep = false; Calm(); Heat = 0; Feel(Math.Max(15, 82 - Mood), "安神香"); return null; }
    string Shout() { string no = Tied(); if (no != null) return no; string[] l = Loved(); if (l.Length == 0) return "还没有熟人，喊了也没人应"; return Come(new Cause { Who = l[rnd.Next(l.Length)], Kind = "请来", Clip = "", Words = Any(rnd, "喇叭声我在家都听见了", "谁喊这么大声，我来了") }) ? null : "这会儿叫不来，等一下"; }
    string Letter()
    {
        List<string[]> foes = new List<string[]>(); God[] g = table.Gods.Where(x => bonds.Peek(x.Name).Met > 0).ToArray(); foreach (God a in g) foreach (God b in table.Gods) if (Link(a.Name, b.Name) == "冤家") foes.Add(new[] { a.Name, b.Name }); if (foes.Count == 0) return "街上现在没有冤家";
        string[] k = foes[rnd.Next(foes.Count)]; Between(k[0], k[1], 40, k[0] + "和" + k[1] + "都收到一封匿名信，俩人对着看了半天，笑了"); if (Idle && !Sulking) bubble.Say(k[0] + "和" + k[1] + "，信送到了，字是我写的", Now, 3.2, false); return null;
    }
    string Encore() { Show1 r = Running(); if (r == null) return "现在没有在演的戏"; if (Today() >= r.At) return "下一集本来就要开演了"; string no = Tied(); if (no != null) return no; Air(r.S, r.E.Id, Today(), r.Who); return ComeSaga() ? null : "这会儿叫不来，等一下"; }
    string Tea() { if (Fat == 0 && Fullness == 0) return "它现在不胖"; Fat = Fullness = 0; return null; }

    Hat hat; public Layered HatWindow { get { return hat; } } public Layered AskWindow { get { return askCard; } } public System.Windows.Forms.Form PadWindow { get { return pad; } }   // 测试用
    void HatStep(double t)
    {
        string w = Wearing; bool show = w != null && !Leaving && !Out && !Sulking && alpha > 200 && !poses.ContainsKey("皇冠") && !poses.ContainsKey("打码"); if (!show) { if (hat != null && hat.Visible) hat.Hide(); return; }
        if (hat == null) hat = new Hat { Owner = this }; hat.TopMost = set.Top; double a = shownTilt * Math.PI / 180, up = shownHigh * .455, cx = lookX, cy = lookY - shownHigh * .5;   // 绕着身子中间转
        hat.Put(w, new PointF((float)(cx + Math.Sin(a) * up), (float)(cy - Math.Cos(a) * up)), (float)(BaseW * FatScale * .58), shownTilt, Scr.Bounds);
    }
}
