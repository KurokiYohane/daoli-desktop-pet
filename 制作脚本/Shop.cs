// 说的道理桌宠：货架和衣柜（看店的是 Nyn.cs 里那位）。货币有了去处：吃的、用的当场见效；行头买了就是自己的，戴着满屏跑
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

class Good { public string Name, Tip, Face; public int Kind, Cost; public bool Wear; public Func<Pet, string> Use; }

// 头上的行头。它的头每一帧高矮胖瘦都不一样，所以每一帧都从画面上现找头顶在哪
class Hat : Layered
{
    string drew = ""; protected override bool ClickThrough { get { return true; } } public Hat() { Text = "行头"; }
    // face：现在这一帧；mid：身子中间在屏幕哪儿；body：身子画多大；angle：歪多少度
    public void Put(string name, Pix face, PointF mid, Size body, double angle)
    {
        Bitmap b = Pic(name); float[] f; if (b == null || !fit.TryGetValue(name, out f)) { if (Visible) Hide(); return; } PointF c = Rest(face, f[3]); double r = angle * Math.PI / 180, dx = (c.X - .5) * body.Width, dy = (c.Y - .5) * body.Height; float ax = (float)(mid.X + dx * Math.Cos(r) - dy * Math.Sin(r)), ay = (float)(mid.Y + dx * Math.Sin(r) + dy * Math.Cos(r));
        int u = Math.Max(8, (body.Width + 4) / 8 * 8), step = (int)Math.Round(angle / 2) * 2; float w = f[0] / 100 * u, h = w * b.Height / b.Width, far = (float)Math.Sqrt(Math.Pow(Math.Max(f[1], 1 - f[1]) * w, 2) + Math.Pow(Math.Max(f[2], 1 - f[2]) * h, 2)); int n = ((int)(far * 2) + 34) / 32 * 32, x = (int)Math.Round(ax) - n / 2, y = (int)Math.Round(ay) - n / 2;
        string key = name + u + "," + step; bool draw = key != drew; Go(x, y, n, n, draw);
        if (draw) { drew = key; if (!Blind) using (Bitmap o = Sheet(n, n)) using (Graphics g = Pen(o)) { g.TranslateTransform(n / 2, n / 2); g.RotateTransform(step); lock (b) g.DrawImage(b, -f[1] * w, -f[2] * h, w, h); g.Flush(FlushIntention.Sync); } Flush(n, n, 255); }
        if (!Visible) Show();
    }
    // 从头顶往下找，头有 wide（占整张脸宽的百分之几）那么宽的那一圈：帽口多大就卡在哪。返回这一圈的中间在图上几成的地方
    static PointF Rest(Pix p, float wide)
    {
        float need = wide / 100 * p.W; for (int y = 0; y < p.H; y++) if (p.R[y] - p.L[y] >= need) { int y0 = y; float mid = (p.L[y] + p.R[y]) / 2f; return new PointF(mid / p.W, (float)y0 / p.H); } return new PointF(.55f, .1f);
    }
    // 名字 → 画多宽（整张脸算 100）、挨着头的那一点在图上横竖几成的地方、那儿的头有多宽。图在 掌柜/行头，都是从 GB/BB 里裁的
    static readonly Dictionary<string, float[]> fit = new Dictionary<string, float[]> { { "⑨番茶罐", new[] { 26f, 0.5f, 0.97f, 18f } }, { "灵梦的蝴蝶结", new[] { 36f, 0.58f, 0.27f, 9f } }, { "魔理沙的帽子", new[] { 88f, 0.5f, 0.82f, 37f } }, { "爱丽丝假发", new[] { 96f, 0.5f, 0.49f, 30f } }, { "铃仙兔耳", new[] { 62f, 0.515f, 0.96f, 28f } }, { "老鼠耳朵", new[] { 58f, 0.515f, 0.93f, 36f } }, { "萃香的角", new[] { 80f, 0.43f, 0.84f, 30f } }, { "牛乳水手帽", new[] { 54f, 0.5f, 0.86f, 34f } }, { "小麦粉头巾", new[] { 112f, 0.5f, 0.24f, 14f } }, { "大妖精假发", new[] { 98f, 0.47f, 0.56f, 30f } }, { "露米娅假发", new[] { 104f, 0.43f, 0.47f, 32f } }, { "琪露诺", new[] { 40f, 0.82f, 0.98f, 8f } }, { "小萃香", new[] { 34f, 0.5f, 0.98f, 14f } }, { "阿空", new[] { 64f, 0.55f, 0.95f, 14f } }, { "曲奇鸡", new[] { 36f, 0.96f, 0.99f, 5f } }, { "八六", new[] { 92f, 0.5f, 0.8f, 16f } }, { "掌柜坐头上", new[] { 48f, 0.43f, 0.97f, 24f } }, { "掌柜蛋", new[] { 40f, 0.5f, 0.97f, 18f } }, { "翡翠蛋", new[] { 30f, 0.5f, 0.98f, 14f } }, { "铃仙的钟", new[] { 46f, 0.5f, 0.985f, 13f } }, { "ないです牌", new[] { 60f, 0.5f, 0.97f, 18f } }, { "头笨笨牌", new[] { 62f, 0.5f, 0.97f, 18f } } };
    static readonly Dictionary<string, Bitmap> pics = new Dictionary<string, Bitmap>();
    static Bitmap Pic(string name) { lock (pics) { Bitmap b; if (pics.TryGetValue(name, out b)) return b; if (pics.Count > 24) pics.Clear(); string f = Nyn.At("行头\\" + name + ".png"); if (File.Exists(f)) try { using (Bitmap r = new Bitmap(f)) { b = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppPArgb); using (Graphics g = Graphics.FromImage(b)) g.DrawImage(r, 0, 0, r.Width, r.Height); } } catch (ArgumentException) { b = null; } return pics[name] = b; } }
    // 画在一张静止的脸上（货架上看样子用）
    public static void Draw(Graphics g, string name, Bitmap face, RectangleF box)
    {
        Bitmap b = Pic(name); float[] f; if (b == null || !fit.TryGetValue(name, out f)) return; PointF c; lock (face) c = Rest(new Pix(face), f[3]); float w = f[0] / 100 * box.Width, h = w * b.Height / b.Width; g.InterpolationMode = InterpolationMode.HighQualityBilinear; lock (b) g.DrawImage(b, box.X + c.X * box.Width - f[1] * w, box.Y + c.Y * box.Height - f[2] * h, w, h);
    }
}

partial class Pet
{
    double shownTilt; Size shownBody; PointF shownMid;   // 画出来的道理歪了多少、多大、中间在哪，帽子跟着走
    public static readonly Good[] Goods = {
        F("鸡蛋", 1, 6, "曲奇☆的一半。掌柜的口头禅就是为它说的"), F("牛奶", 3, 6, "日晒久了会变成咖啡牛奶，据说"), F("小麦粉", 1, 5, "跟牛奶总是一块出现"), F("板巧克力", 2, 9, "做手作巧克力用。每年情人节只剩两块"),
        new Good { Name = "韭菜盒子", Face = "韭菜盒子", Tip = "现煎一个，这家不漏送", Kind = 1, Cost = 20, Use = p => p.Buy1(false) }, new Good { Name = "铜钱盒子", Face = "铜钱韭菜盒子", Tip = "发光的，吃了抽奖包中", Kind = 1, Cost = 60, Use = p => p.Buy1(true) },
        new Good { Name = LockGood, Face = "尊尼获架", Tip = "杠精上岗一天，小偷来了先杠三小时", Kind = 0, Cost = 40, Use = p => p.LockUp(24) }, new Good { Name = "米浴香", Face = "米浴", Tip = "点上，道理的红温一下就退", Kind = 3, Cost = 30, Use = p => p.Incense() },
        new Good { Name = "哇袄喇叭", Face = "哇袄鹅窝", Tip = "哇袄一声，马上有熟人来", Kind = 2, Cost = 15, Use = p => p.Shout() }, new Good { Name = "喜欢你卡", Face = "草莓", Tip = "往一对冤家中间塞一句，剩下的它俩自己演三十秒", Kind = 2, Cost = 35, Use = p => p.Letter() },
        new Good { Name = "催更票", Face = "猿神", Tip = "小剧场的下一集马上开播", Kind = 0, Cost = 25, Use = p => p.Encore() }, new Good { Name = "拉胯茶", Face = "尊尼货架", Tip = "胖的喝了当场拉胯，瘦回来", Kind = 3, Cost = 15, Use = p => p.Tea() },
        new Good { Name = "⑨番茶", Face = "喝茶灵梦", Tip = "一罐泡九回。前三泡消火，第九泡一点味都没有", Kind = 1, Cost = 18, Use = p => p.BuyTea() },
        W("⑨番茶罐", 1, 29, "同一把茶叶泡了九回，灵梦家待客专用"), W("灵梦的蝴蝶结", 0, 60, "戴上就能理直气壮地偷懒喝茶"), W("魔理沙的帽子", 2, 80, "进别人家不走门，走墙"), W("爱丽丝假发", 1, 75, "「やめたらこの仕事！」喊得更有底气"), W("铃仙兔耳", 3, 60, "先看清楚是真铃仙还是冒牌的"), W("老鼠耳朵", 0, 70, "跟掌柜同款，戴上也说ないです"), W("萃香的角", 2, 66, "咻哇咻哇冒泡的那位。进门当心门框"), W("牛乳水手帽", 3, 45, "牛奶没货，牛乳的帽子有货"), W("小麦粉头巾", 1, 45, "小麦粉也没货，头巾倒是剩一条"), W("大妖精假发", 1, 55, "附送一个没人笑的冷笑话"), W("露米娅假发", 0, 50, "そーなのかー。画得很认真了"), W("琪露诺", 3, 69, "站头顶上喊「あたいー」，⑨斤重"), W("小萃香", 0, 58, "巴掌大一只，不吵，就是有酒味"), W("阿空", 2, 90, "自带制御棒，离原子弹远一点"), W("曲奇鸡", 1, 40, "跑得比客人快，掌柜追了三条街"), W("八六", 2, 120, "把车停头上，下坡要飘"), W("掌柜坐头上", 2, 150, "她说这也算上班"), W("掌柜蛋", 3, 88, "鸡蛋没有。掌柜牌的蛋有一个"), W("翡翠蛋", 3, 99, "说是翡翠，敲开里头是铃仙"), W("铃仙的钟", 2, 72, "走得准，就是老盯着你"), W("ないです牌", 0, 66, "谁来借钱就把头伸过去"), W("头笨笨牌", 1, 66, "あたまわるわる～，自己先承认就赢了") }; public const string LockGood = "雇个房管";
    static Good F(string name, int kind, int cost, string tip) { return new Good { Name = name, Face = name, Tip = tip, Kind = kind, Cost = cost, Use = p => { p.PutBag(name, 1); return null; } }; }
    static Good W(string name, int kind, int cost, string tip) { return new Good { Name = name, Tip = tip, Kind = kind, Cost = cost, Wear = true, Use = p => null }; }

    // 旧版买的行头，一件换一件，不亏
    const string Swaps = "韭菜>⑨番茶罐 蝴蝶结>灵梦的蝴蝶结 小黄帽>曲奇鸡 草帽>魔理沙的帽子 头带>爱丽丝假发 厨师帽>牛乳水手帽 安全帽>掌柜蛋 竹蜻蜓>阿空 圣诞帽>露米娅假发 博士帽>小麦粉头巾 光环>铃仙的钟 皇冠>掌柜坐头上 斗笠>大妖精假发 辣椒夹>萃香的角 鸡蛋壳>翡翠蛋 拳击头盔>老鼠耳朵 国王金毛>铃仙兔耳 房管牌>ないです牌 黑锅>头笨笨牌";
    public void Wardrobe() { foreach (string x in Swaps.Split(' ')) { string[] k = x.Split('>'); string had = memo["行头 " + k[0]]; if (had != null) { memo["行头 " + k[0]] = null; if (memo["行头 " + k[1]] == null) memo["行头 " + k[1]] = had; } if (memo["戴着"] == k[0]) memo["戴着"] = k[1]; } }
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
        if (hat == null) hat = new Hat { Owner = this }; hat.TopMost = set.Top; if (ani.Now != null) hat.Put(w, ani.Now, shownMid, shownBody, shownTilt);
    }
}
