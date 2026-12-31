// 说的道理桌宠：货架和衣柜（看店的是 Nyn.cs 里那位）。货币有了去处：吃的、用的当场见效；行头买了就是自己的，戴着满屏跑
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;

class Good { public string Name, Tip, Face; public int Kind, Cost; public bool Wear; public Func<Pet, string> Use; }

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
            case "国王金毛": for (int i = -5; i <= 5; i++) Shape(g, i % 2 == 0 ? C(250, 206, 70) : C(236, 178, 40), i * 8 - 8, 12 - Math.Abs(i), i * 10 + i * 2, -46 + Math.Abs(i) * 6, i * 8 + 8, 12 - Math.Abs(i)); Shape(g, C(255, 224, 110), -42, 14, -30, -10, 0, -20, 30, -10, 42, 14, 26, 4, 12, 16, 0, 4, -12, 16, -26, 4); break;
            case "房管牌": Bar(g, C(52, 120, 220), -34, -28, 68, 32); Shape(g, Color.White, -26, -22, -14, -26, -2, -22, -4, -10, -14, -2, -24, -10); Bar(g, Color.White, 4, -21, 24, 6); Bar(g, Color.White, 4, -11, 24, 6); break;
            case "黑锅": Oval(g, C(40, 40, 46), -48, -30, 96, 40); Oval(g, C(66, 66, 76), -40, -26, 80, 24); Bar(g, C(110, 70, 40), 44, -16, 36, 10); break;
            case "安全帽": Shape(g, C(255, 190, 0), -38, 6, -34, -18, -16, -34, 16, -34, 34, -18, 38, 6); Bar(g, C(255, 170, 0), -46, 2, 92, 9); Bar(g, C(255, 214, 80), -6, -38, 12, 40); break;
        }
    }
}

partial class Pet
{
    double shownTilt, shownHigh;   // 画出来的道理歪了多少、多高，帽子跟着走
    public static readonly Good[] Goods = {
        F("鸡蛋", 1, 6, "曲奇☆的一半。掌柜的口头禅就是为它说的"), F("牛奶", 3, 6, "日晒久了会变成咖啡牛奶，据说"), F("小麦粉", 1, 5, "跟牛奶总是一块出现"), F("板巧克力", 2, 9, "做手作巧克力用。每年情人节只剩两块"),
        new Good { Name = "韭菜盒子", Face = "韭菜盒子", Tip = "现煎一个，这家不漏送", Kind = 1, Cost = 20, Use = p => p.Buy1(false) }, new Good { Name = "铜钱盒子", Face = "铜钱韭菜盒子", Tip = "发光的，吃了抽奖包中", Kind = 1, Cost = 60, Use = p => p.Buy1(true) },
        new Good { Name = LockGood, Face = "尊尼获架", Tip = "杠精上岗一天，小偷来了先杠三小时", Kind = 0, Cost = 40, Use = p => p.LockUp(24) }, new Good { Name = "米浴香", Face = "米浴", Tip = "点上，道理的红温一下就退", Kind = 3, Cost = 30, Use = p => p.Incense() },
        new Good { Name = "哇袄喇叭", Face = "哇袄鹅窝", Tip = "哇袄一声，马上有熟人来", Kind = 2, Cost = 15, Use = p => p.Shout() }, new Good { Name = "喜欢你卡", Face = "草莓", Tip = "往一对冤家中间塞一句，剩下的它俩自己演三十秒", Kind = 2, Cost = 35, Use = p => p.Letter() },
        new Good { Name = "催更票", Face = "猿神", Tip = "小剧场的下一集马上开播", Kind = 0, Cost = 25, Use = p => p.Encore() }, new Good { Name = "拉胯茶", Face = "尊尼货架", Tip = "胖的喝了当场拉胯，瘦回来", Kind = 3, Cost = 15, Use = p => p.Tea() },
        W("韭菜", 1, 30), W("蝴蝶结", 3, 40), W("小黄帽", 0, 40), W("草帽", 1, 50), W("头带", 0, 50), W("厨师帽", 1, 60), W("安全帽", 0, 60), W("竹蜻蜓", 2, 70), W("圣诞帽", 3, 70), W("博士帽", 2, 80), W("光环", 3, 90), W("皇冠", 2, 120), W("斗笠", 1, 45), W("辣椒夹", 0, 45), W("鸡蛋壳", 2, 55), W("拳击头盔", 0, 80), W("国王金毛", 2, 100), W("房管牌", 0, 66), W("黑锅", 1, 40) }; public const string LockGood = "雇个房管";
    static Good F(string name, int kind, int cost, string tip) { return new Good { Name = name, Face = name, Tip = tip, Kind = kind, Cost = cost, Use = p => { p.PutBag(name, 1); return null; } }; }
    static Good W(string name, int kind, int cost) { return new Good { Name = name, Tip = Pitch(name), Kind = kind, Cost = cost, Wear = true, Use = p => null }; }

    static string Pitch(string n) { switch (n) { case "国王金毛": return "吉吉国王同款，年仅三岁就能戴"; case "房管牌": return "戴上就能封人，封的是谁看心情"; case "黑锅": return "你觉得是我的锅，那就是我的锅"; case "皇冠": return "国王备用，戴着倒放也有道理"; case "头带": return "豪放派标配，戴上鬼叫大一号"; case "拳击头盔": return "跳脸专用，被跳也专用"; case "安全帽": return "谁调的牛魔，从天上掉下来得戴这个"; case "韭菜": return "头上长的，营养这块不愁"; case "鸡蛋壳": return "刚破壳，刚会哇袄"; case "博士帽": return "古神语八级才配"; case "光环": return "愉悦送走之后自动佩戴"; case "辣椒夹": return "红温的时候看不出来"; case "竹蜻蜓": return "飞头蛮入门款"; case "厨师帽": return "专做盒子，漏一个赔两个"; case "圣诞帽": return "冰块王国发的"; default: return "买了就是自己的"; } }
    // 返回 null：买成了；不然是为什么没买成，不扣钱
    public string Shop(string name)
    {
        Good g = Goods.FirstOrDefault(x => x.Name == name); if (g == null) return "没有这个货"; if (g.Wear && memo["行头 " + name] != null) { memo["戴着"] = memo["戴着"] == name ? null : name; memo.Save(); return null; }
        if (Keeper.Shut) return "掌柜拉了卷帘门，" + Keeper.ShutLeft + " 秒后开"; if (SoldOut(g)) return Nag(g); int cost = PriceOf(g), was = Term;
        if (Coffer[g.Kind] < cost) { Keeper.Say("钱不够"); return Purse.Names[g.Kind] + "不够，还差 " + (cost - Coffer[g.Kind]) + " 个"; } string no = g.Use(this); if (no != null) return no; Pay(g.Kind, cost); diary.Add("买东西", Now); Bought(g, cost, was);
        if (g.Wear) { memo.Mark("行头 " + name, Today()); memo["戴着"] = name; if (Idle && !Sulking) { Feel(6, "新行头"); bubble.Say(Any(rnd, "换皮肤了，战力不变", "怎么样，标致不标致", "这顶戴上，隔三个直播间都看得见"), Now, 2.6, false); Act("扭", true); } } memo.Save(); return null;
    }
    public string Wearing { get { return memo["戴着"]; } }
    string Buy1(bool coin) { if (Leaving || Out) return "道理不在家"; if (foods.Count >= 3) return "地上够多了，先吃完"; NextIsCoin(coin); DropFood(); return null; }
    double locked { get { DateTime d; return DateTime.TryParseExact(memo["锁到"] ?? "", "yyyyMMddHHmm", null, System.Globalization.DateTimeStyles.None, out d) ? (d - Today()).TotalHours : -1; } } public bool Locked { get { double h = locked; return h > 0 && h < 72; } }
    string LockUp(int hours) { if (locked > hours / 2.0 && locked < 72) return "房管还没下班呢"; memo["锁到"] = Today().AddHours(hours).ToString("yyyyMMddHHmm"); memo.Save(); return null; }
    string Incense() { if (Mood > 80) return "它现在高兴着呢，别浪费"; asleep = false; Calm(); Heat = 0; Feel(Math.Max(15, 82 - Mood), "米浴香"); return null; }
    string Shout() { string no = Tied(); if (no != null) return no; string[] l = Loved(); if (l.Length == 0) return "还没有熟人，喊了也没人应"; return Come(new Cause { Who = l[rnd.Next(l.Length)], Kind = "请来", Clip = "", Words = Any(rnd, "哇袄！我在家都听见了", "豪放派开场？我来了") }) ? null : "这会儿叫不来，等一下"; }
    string Letter()
    {
        List<string[]> foes = new List<string[]>(); God[] g = table.Gods.Where(x => bonds.Peek(x.Name).Met > 0).ToArray(); foreach (God a in g) foreach (God b in table.Gods) if (Link(a.Name, b.Name) == "冤家") foes.Add(new[] { a.Name, b.Name }); if (foes.Count == 0) return "园里现在没有冤家";
        string[] k = foes[rnd.Next(foes.Count)]; Between(k[0], k[1], 40, k[0] + "说「我喜欢你」，" + k[1] + "说「你喜欢我」，一句话的事，演了三十秒，和好了"); if (Idle && !Sulking) bubble.Say(k[0] + "和" + k[1] + "，成了，它俩还在演", Now, 3.2, false); return null;
    }
    string Encore() { Show1 r = Running(); if (r == null) return "现在没有在播的"; if (Today() >= r.At) return "下一集本来就要播了"; string no = Tied(); if (no != null) return no; Air(r.S, r.E.Id, Today(), r.Who); return ComeSaga() ? null : "这会儿叫不来，等一下"; }
    string Tea() { if (Fat == 0 && Fullness == 0) return "它现在不胖"; Fat = Fullness = 0; return null; }

    Hat hat; public Layered HatWindow { get { return hat; } } public Layered AskWindow { get { return askCard; } } public System.Windows.Forms.Form PadWindow { get { return pad; } }   // 测试用
    void HatStep(double t)
    {
        string w = Wearing; bool show = w != null && !Leaving && !Out && !Sulking && alpha > 200 && !poses.ContainsKey("皇冠") && !poses.ContainsKey("打码"); if (!show) { if (hat != null && hat.Visible) hat.Hide(); return; }
        if (hat == null) hat = new Hat { Owner = this }; hat.TopMost = set.Top; double a = shownTilt * Math.PI / 180, up = shownHigh * .455, cx = lookX, cy = lookY - shownHigh * .5;   // 绕着身子中间转
        hat.Put(w, new PointF((float)(cx + Math.Sin(a) * up), (float)(cy - Math.Cos(a) * up)), (float)(BaseW * FatScale * .58), shownTilt, Scr.Bounds);
    }
}
