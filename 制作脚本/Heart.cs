// 说的道理桌宠的心：心情为什么变（红字标在右上角）、古神送的盒子当场吃、古神和道理之间的人情、没人管时自己安静待着
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Pen = System.Drawing.Pen;

// 「语音心情.txt」：哪条语音什么心情才说。没写的什么心情都说
class Moods
{
    public static readonly string[] Names = { "好", "一般", "差", "急眼" };
    readonly string path; DateTime stamp; double nextLook; public Dictionary<string, HashSet<string>> All = new Dictionary<string, HashSet<string>>(); public readonly List<string> Bad = new List<string>();
    public Moods(string path) { this.path = path; Read(); }
    public bool Refresh(double t) { if (t < nextLook) return false; nextLook = t + 3; if (File.GetLastWriteTimeUtc(path) == stamp) return false; Read(); return true; }
    void Read()
    {
        try
        {
            DateTime now = File.GetLastWriteTimeUtc(path); Dictionary<string, HashSet<string>> d = new Dictionary<string, HashSet<string>>(); Bad.Clear(); string mood = null;
            if (File.Exists(path)) foreach (string raw in File.ReadAllLines(path))
            {
                string s = raw.Trim('\uFEFF', ' ', '\t'); if (s == "" || s[0] == '#') continue;
                if (s[0] == '[' && s.EndsWith("]") && Names.Contains(s.Trim('[', ']').Replace("心情", ""))) { mood = s.Trim('[', ']').Replace("心情", ""); continue; }
                if (mood == null) { Bad.Add(s); continue; }
                HashSet<string> h; if (!d.TryGetValue(s, out h)) d[s] = h = new HashSet<string>(); h.Add(mood);
            }
            All = d; stamp = now;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    public bool Fits(string file, string mood) { HashSet<string> h; return !All.TryGetValue(Path.GetFileNameWithoutExtension(file), out h) || h.Contains(mood); }
    public bool Only(string file, string mood) { HashSet<string> h; return All.TryGetValue(Path.GetFileNameWithoutExtension(file), out h) && h.Contains(mood); }
}

// 右上角的红字：韭菜盒子被偷-5
class MoodTag : Layered
{
    class Row { public string Why; public double Sum, At; }
    readonly List<Row> rows = new List<Row>(); Bitmap img; string drew = ""; int pushed = -1; const double Stay = 1;
    protected override bool ClickThrough { get { return true; } }
    readonly Color ink = Color.FromArgb(225, 24, 24); public MoodTag() { Text = "心情"; } public MoodTag(Color c) : this() { ink = c; } public void Clear() { rows.Clear(); }
    public string Words { get { return drew; } }
    public void Add(string why, double d, double t)
    {
        Row r = rows.FirstOrDefault(x => x.Why == why && Math.Sign(x.Sum) == Math.Sign(d)); if (r == null) { rows.Add(r = new Row { Why = why }); if (rows.Count > 4) rows.RemoveAt(0); }
        r.Sum += d; r.At = t;
    }
    public void Follow(double t, Point at, Rectangle area, bool snack)   // at：左下角
    {
        rows.RemoveAll(r => t - r.At > Stay); string now = string.Join("\n", rows.Where(r => Math.Abs(r.Sum) >= .5).Select(r => r.Why + (r.Sum > 0 ? "+" : "-") + Math.Max(1, (int)Math.Round(Math.Abs(r.Sum)))).ToArray());
        if (now == "" || !snack) { if (Visible) Hide(); if (now == "") drew = ""; return; }
        if (now != drew) Draw(now);
        int x = Math.Max(area.Left, Math.Min(area.Right - img.Width, at.X)), y = Math.Max(area.Top, at.Y - img.Height);
        if (Left != x || Top != y || Width != img.Width || Height != img.Height) SetBounds(x, y, img.Width, img.Height);
        if (!Visible) { Show(); pushed = -1; }
        int al = (int)(255 * Math.Max(0, Math.Min(1, (Stay - (t - rows.Max(r => r.At))) / .2))) / 32 * 32; if (al >= 224) al = 255; if (al == pushed) return;
        pushed = al; Moved(); Push(img, al);
    }
    void Draw(string s)
    {
        drew = s; pushed = -1; float k = dpi;
        using (GraphicsPath p = new GraphicsPath()) using (FontFamily f = new FontFamily("Microsoft YaHei UI")) using (Pen e = new Pen(Color.White, 3.2f * k) { LineJoin = LineJoin.Round }) using (Brush red = new SolidBrush(ink))
        {
            p.AddString(s, f, (int)FontStyle.Bold, 15 * k, new PointF(0, 0), StringFormat.GenericTypographic); RectangleF b = p.GetBounds();
            Bitmap n = new Bitmap((int)(b.Width + 6 * k) + 2, (int)(b.Height + 6 * k) + 2, PixelFormat.Format32bppPArgb);
            using (Matrix m = new Matrix(1, 0, 0, 1, 3 * k + 1 - b.X, 3 * k + 1 - b.Y)) p.Transform(m);
            using (Graphics g = Pen(n)) { g.DrawPath(e, p); g.FillPath(red, p); }
            if (img != null) img.Dispose(); img = n;
        }
    }
}

partial class Pet
{
    // ---- 心情 ----
    public MoodTag tag; readonly List<KeyValuePair<double, string>> felt = new List<KeyValuePair<double, string>>();
    void Feel(double d, string why)
    {
        Mood = Math.Max(0, Math.Min(100, Mood + d)); if (d >= 15) Turn(d >= 25 ? 1 : Math.Max(0, sky)); else if (d >= 5 && sky < 0 && Lack(-1) < .06) Turn(0); else if (d <= -10) Turn(-1); else if (d <= -5 && sky > 0) Turn(0);
        if (why == null || Leaving || d == 0) return;
        if (tag == null) tag = new MoodTag { Owner = this, TopMost = set.Top }; tag.Add(why, d, Now);
        felt.Add(new KeyValuePair<double, string>(Now, why + (d > 0 ? "，高兴了点" : "，不痛快"))); if (felt.Count > 12) felt.RemoveAt(0);
    }
    // ---- 心情的走势：一半时间平常，四分之一很好，四分之一有点急眼 ----
    // 一阵一阵地来：平常 → 好或者急眼 → 平常。欠哪边就多待哪边，所以不管你多勤快多不理它，长久下来都是这个比例；大事（中奖、铜钱被偷）当场改走势，只是占多了的那边会短一点
    int sky; double skyAt = -1, skyLen = 300; readonly double[] been = { 0, 0, 0 }; static readonly double[] Want = { .25, .5, .25 }; public double[] Been { get { return been; } }
    void Turn(int s) { sky = s; skyAt = -1; double l = Lack(s); skyLen = (180 + rnd.Next(240)) * (l < -.06 ? .15 : l < -.02 ? .5 : 1); }
    double Lack(int s) { double all = been.Sum(); return all < 60 ? 0 : Want[s + 1] - been[s + 1] / all; }
    void MoodStep(double t, double dt, bool say)
    {
        int at = Mood > 65 ? 1 : Mood < 40 ? -1 : 0; double keep = Math.Exp(-dt / 10800); for (int i = 0; i < 3; i++) been[i] *= keep; been[at + 1] += dt;
        if (skyAt < 0) skyAt = t; Mood += (52 + sky * 27 - Mood) * (1 - Math.Exp(-dt / (at != 0 && Lack(at) < -.04 ? 45 : 150)));   // 这种心情已经待多了：来得照样猛，退得快一点
        if (t - skyAt < skyLen) return;
        if (Lack(sky) > .02 && rnd.Next(4) > 0) { skyAt = t; skyLen = 100 + rnd.Next(140); return; }   // 这种心情还欠着，再待一会儿
        int was = sky, next = was != 0 ? 0 : Lack(1) + rnd.NextDouble() * .06 > Lack(-1) + rnd.NextDouble() * .06 ? 1 : -1; if (say && !Idle) return; Turn(next); double d = next == 0 ? 0 : next * (5 + rnd.Next(5));
        if (d != 0) { double m = Mood; int s = sky; Feel(d, say ? Reason(next) : null); sky = s; } else if (say) Feel(was < 0 ? 4 : -3, was < 0 ? "气消了" : "玩累了");
    }
    string Reason(int s)   // 总得有个由头
    {
        List<string> w = new List<string>(); int h = Today().Hour;
        if (s > 0) { w.Add("想起赢的那把"); w.Add("哼起歌了"); if (Hunger < 30) { w.Add("吃饱了"); w.Add("吃饱了"); } if (h >= 6 && h < 11) w.Add("睡醒了"); if (bonds.All.Any(b => b.Value.Love >= 40)) w.Add("想起好哥们"); }
        else { w.Add("想起输的那把"); w.Add("想起队友"); if (Hunger > 60) { w.Add("饿了"); w.Add("饿了"); w.Add("饿了"); } if (diary.Today("被偷") > 0) { w.Add("想起被偷的盒子"); w.Add("想起被偷的盒子"); } if (h < 6) w.Add("困了"); if (bonds.All.Any(b => b.Value.Grudge > 0)) w.Add("想起旧账"); }
        return w[rnd.Next(w.Count)];
    }
    public string MoodLevel { get { return Mood > 65 ? "好" : Mood < 40 ? "差" : "一般"; } }
    // 说给 AI 听：现在什么心情、为什么、和谁好和谁不对付
    string Heart()
    {
        StringBuilder s = new StringBuilder("\n\n你现在心情"); string l = Heat >= 32 || Furious ? "急眼" : MoodLevel;
        s.Append(l == "急眼" ? "急眼了：句子短，嗓门大，谁来都先顶一句，但不骂主人的家人，也不说伤人的重话" : l == "好" ? "很好：话多一点，肯夸人，愿意分盒子，主人说什么都接得住" : l == "差" ? "有点急眼：话短，没耐心，动不动先顶一句，会赌气，嘴上说没事；主人要是哄你一句，你嘴硬一下就软下来" : "一般：平常怎么说就怎么说").Append("。");
        string[] why = felt.Where(k => Now - k.Key < 900).Select(k => k.Value).Reverse().Distinct().Take(4).ToArray(); if (why.Length > 0) s.Append("因为刚才：").Append(string.Join("；", why)).Append("。");
        KeyValuePair<string, Bond>[] all = bonds.All.Where(k => Math.Abs(k.Value.Love) >= 15).OrderByDescending(k => Math.Abs(k.Value.Love)).Take(6).ToArray();
        if (all.Length > 0) s.Append("你和这些古神的交情：").Append(string.Join("，", all.Select(k => k.Key + (k.Value.Love >= 40 ? "是哥们" : k.Value.Love > 0 ? "还不错" : k.Value.Love <= -40 ? "有仇" : "不对付") + (k.Value.Stole > 0 ? "（偷过你盒子）" : "") + (k.Value.Last == "" ? "" : "（上回" + k.Value.Last + "）")).ToArray())).Append("。");
        return s.Append("\n你有自己的脾气：嘴硬心软，会吃醋，会记仇，也会认错；做错了事先找借口，过会儿自己承认。主人难过或者累了，先接住这句话，再逗，别硬抖包袱。").ToString();
    }

    // ---- 古神给的韭菜盒子：扔过来，接住就吃。不管刚才多不高兴，吃完都好了 ----
    class Toss { public Food F; public double X, Y, At; public string From; public bool ToGod; public Action Done; }
    readonly List<Toss> tosses = new List<Toss>();
    Food MakeFood(bool rare, double x, double y)
    {
        Food f = new Food(rare ? coinImgs[0] : foodImg, x, y, TryEat) { Special = rare }; if (rare) { f.Shine = coinImgs; f.Sink = -coinMargin; }
        f.FormClosed += delegate { foods.Remove(f); }; foods.Add(f); f.Show(); return f;
    }
    public void Give(double x, double y, bool rare, string from, Action done = null)
    {
        if (Leaving || Out) return;
        Food f = MakeFood(rare, x, y); f.Taken = f.Held = true; tosses.Add(new Toss { F = f, X = x, Y = y, At = Now, From = from, Done = done });
    }
    void TossStep(double t)
    {
        foreach (Toss k in tosses.ToArray())
        {
            if (k.F.IsDisposed || !k.F.Taken) { tosses.Remove(k); continue; }   // 半路被你拿走了
            if (k.ToGod && guest == null) { tosses.Remove(k); k.F.Taken = k.F.Held = false; continue; }
            double p = Math.Min(1, (t - k.At) / .65); Point m = k.ToGod ? new Point((int)gx, (int)(gy - guest.H * .5)) : Mouth;
            k.F.Carry(k.X + (m.X - k.X) * p, k.Y + (m.Y - k.Y) * p - Math.Sin(Math.PI * p) * 130 * dpi); if (p < 1) continue;
            tosses.Remove(k); k.F.Taken = k.F.Held = false; if (k.ToGod) k.F.Close(); else if (Leaving) k.F.Close(); else Treat(k.F, k.From);
            if (k.Done != null) k.Done();
        }
    }
    void Treat(Food f, string from)
    {
        asleep = false; Calm(); Heat = 0; Treats++;
        Feel(Math.Max(15, 50 - Mood), from + "送的韭菜盒子"); Eat(f);
    }
    public int Treats;

    // ---- 人情：古神聊完以后，多半会先办一件有来有往的事。好的坏的都有 ----
    public string ForceHuman; int hum; double humAt; bool humKind, guarded1; Food snack;   // ForceHuman：测试用
    public static readonly string[] Human = { "安慰", "还赃", "赖账", "讨吃的", "分一半", "显摆", "嘲笑", "和好" };
    string PickHuman()
    {
        List<string> h = new List<string>(); int love = Tie.Love; bool low = Mood < 40, soft = Temper == "胆小" || Temper == "稳重" || Temper == "粘人";
        if (Plain(Tie))   // 不好不坏：好的坏的各一半
        {
            h.AddRange(low ? new[] { "安慰", "嘲笑" } : new[] { "分一半", "显摆" }); if (rnd.Next(3) == 0 || Temper == "贪吃") h.Add("讨吃的"); if (Tie.Stole > 0) h.Add(rnd.Next(2) == 0 ? "还赃" : "赖账");
            PickDeeds(h, love); return Fresh(h);
        }
        if (low && love >= 0 && Temper != "暴躁") h.AddRange(new[] { "安慰", "安慰", "安慰" }); if (low && love < 0) h.AddRange(new[] { "嘲笑", "嘲笑" });
        if (Tie.Stole > 0) h.AddRange(Enumerable.Repeat(soft || love > 20 ? "还赃" : "赖账", 2));
        if (Temper == "贪吃") h.AddRange(new[] { "讨吃的", "讨吃的" }); else if (rnd.Next(3) == 0) h.Add("讨吃的");
        if (love >= 20) h.Add("分一半"); if (love < 0 || Temper == "暴躁" || Temper == "神经") h.Add("显摆");
        if (love <= -20 && Mood > 65) h.AddRange(new[] { "和好", "和好" });
        PickDeeds(h, love);
        return Fresh(h);
    }
    // 每次来都和道理做一样有来有往的事，尽量不和最近几次重样
    readonly List<string> recent = new List<string>();
    string Fresh(List<string> h)
    {
        if (h.Count == 0) return null; string[] left = h.Where(x => !recent.Contains(x)).ToArray(); if (left.Length == 0) left = h.ToArray();
        string k = left[rnd.Next(left.Length)]; recent.Remove(k); recent.Add(k); if (recent.Count > 5) recent.RemoveAt(0); return k;
    }
    double GodSay(string clip, string words, bool angry) { hopAt = Now; return SayAs(clip, words, angry); }
    // 道理回一句。心情差的时候顶回去，好的时候好好说
    double Answer(string clip, string words, string act) { Speak(new Seg { Say = clip, Text = words, Acts = act == null ? new string[0] : new[] { act } }); return 1 + words.Length * .16; }
    bool HumanStep(string what, double t, double p, double dt, double tx, double ty, ref double lift, ref double angle, ref double sy)
    {
        if (Street.Contains(what)) return StreetStep(what, t, p, dt, tx, ty); if (Deeds3.Contains(what)) return DeedStep(what, t, p, dt, tx, ty, ref lift, ref angle, ref sy); if (!Human.Contains(what)) return true;
        double k = Math.Min(1, dt * 5); gx += (tx - gx) * k; gy += (ty - gy) * k; string n = god.Name;
        if (p < .02 || !didIt) { didIt = true; hum = 0; humAt = t + .5; }
        if (snack != null) { if (snack.IsDisposed || !snack.Taken) snack = null; else { snack.Carry(gx + face * guest.W * .3, gy - guest.H * .75 - Math.Abs(Math.Sin(t * 9)) * 8 * dpi); sy = 1 - .07 * Math.Abs(Math.Sin(t * 12)); } }
        if (t < humAt || voice.Out.Playing && t < humAt + 5 || script.Count > 0 && t < humAt + 8) return p > 25;
        int s = hum++; bool free = !down && !Flying && !Leaving;
        switch (what)
        {
            case "安慰":
                if (s == 0) { humAt = t + GodSay("我们肯定是好兄弟啊", new[] { "怎么蔫了？咱俩谁跟谁", "别难过了，有我呢", "谁惹你了，跟我说" }[rnd.Next(3)], false); return false; }
                if (s == 1) { Past(n, "来安慰过道理"); Fond(8); Give(gx, gy - guest.H, false, n, () => Mark("古神安慰", false)); hopAt = t; humAt = t + 3; return false; } return true;
            case "还赃":
                if (s == 0) { humAt = t + GodSay("哥 我错了", "上回那个盒子……是我拿的", false); return false; }
                if (s == 1) { Tie.Stole = 0; Past(n, "还了偷的盒子"); Fond(10); Give(gx, gy - guest.H, false, n, () => Mark("古神还赃", false)); humAt = t + 3; return false; } return true;
            case "赖账":
                if (s == 0) { humAt = t + (free ? Answer("他在干嘛想拍真眼怎么", n + "，上回我那个盒子呢", null) : 0); return false; }
                if (s == 1) { humAt = t + GodSay("我不明白什么意思", new[] { "什么盒子？没见过", "那是捡的，捡的能叫偷吗" }[rnd.Next(2)], true); return false; }
                if (s == 2) { Past(n, "赖了盒子的账"); Fond(-5); Feel(-3, n + "赖账"); if (free) Mark("古神赖账", false); humAt = t + 2; return false; } return true;
            case "讨吃的":
                if (s == 0) { humAt = t + GodSay("你饿不饿，你要饿就你吃", new[] { "饿了，有吃的没", "分我一口呗", "我三天没吃了，真的" }[rnd.Next(3)], false); return false; }
                if (s == 1)
                {
                    humKind = rnd.Next(100) < (Mood > 65 ? 80 : Mood < 40 ? 12 : 45) + Tie.Love / 4; if (!free) return true;
                    if (humKind) { humAt = t + Answer("好的", new[] { "拿着，别跟别人说是我给的", "给你一个，就一个啊" }[rnd.Next(2)], "扭"); Point m = Mouth; Food f = MakeFood(false, m.X, m.Y); f.Taken = f.Held = true; tosses.Add(new Toss { F = f, X = m.X, Y = m.Y, At = t, ToGod = true }); Tie.Fed++; Tie.Favor++; Tie.Grudge = 0; Past(n, "吃了道理分的盒子"); Fond(12); Feel(4, "分给" + n + "吃"); }
                    else { humAt = t + Answer("没有", Mood < 40 ? "没有，我自己都不高兴呢" : "没有。地上那个？那个是装饰", "抖"); Fond(-4); }
                    return false;
                }
                if (s == 2) { humAt = t + (humKind ? GodSay("啊好吃", "好吃！你这人能处", false) : GodSay("不行！", Temper == "暴躁" ? "小气！" : "行吧，当我没说", Temper == "暴躁")); return false; }
                return true;
            case "分一半":
                if (s == 0) { humAt = t + GodSay("贼几把好吃", "我吃一半，留一半给你", false); snack = MakeFood(false, gx, gy - guest.H * .75); snack.Taken = snack.Held = true; return false; }
                if (s == 1) { if (snack != null) snack.Close(); snack = null; Fond(6); Give(gx, gy - guest.H * .75, false, n, () => Mark("古神送礼", false)); humAt = t + 3; return false; } return true;
            case "显摆":
                if (s == 0) { snack = MakeFood(false, gx, gy - guest.H * .75); snack.Taken = snack.Held = true; humAt = t + GodSay("贼几把好吃老好吃了", new[] { "真香。你看什么看", "哎，就我有，你说气不气" }[rnd.Next(2)], false) + 1; return false; }
                if (s == 1) { if (snack != null) snack.Close(); snack = null; Fond(-3); Feel(-3, n + "吃独食"); if (free) Mark("古神显摆", false); humAt = t + 2.5; return false; } return true;
            case "嘲笑":
                if (s == 0) { humAt = t + GodSay("你在搞笑", new[] { "哟，这脸拉的，都快到任务栏了", "怎么，盒子又没了？" }[rnd.Next(2)], false); return false; }
                if (s == 1) { Past(n, "笑话过道理"); Fond(-6); Feel(-4, "被" + n + "笑话"); if (free) Mark("古神嘲笑", false); humAt = t + 2.5; return false; } return true;
            case "和好":
                if (s == 0) { humAt = t + (free ? Answer("我们肯定是好兄弟啊", "以前那些事，算了，不提了", "扭") : 0); return false; }
                if (s == 1) { Tie.Grudge = 0; Past(n, "跟道理和好了"); Fond(25); Feel(5, "和" + n + "和好了"); humAt = t + GodSay("好的", new[] { "……行，那我也有不对", "你先说的啊，我可没先说" }[rnd.Next(2)], false); return false; } return true;
        }
        return true;
    }
    void DropSnack() { if (snack != null && !snack.IsDisposed) snack.Close(); snack = null; }
    // 古神要捡地上的盒子：道理护食，抢在前头跑过去吃了。心情差的时候更护
    bool GuardFood()
    {
        if (guarded1) return false; guarded1 = true; Food f = Loose();
        if (f == null || !Idle || Posing || asleep || !set.Fuss || fy < Scr.WorkingArea.Bottom - baseH * .6 || rnd.Next(100) >= (Mood < 40 ? 55 : 22)) return false;
        homeX = fx; goal = f; Fond(-3); Mark("护食", true); return true;
    }
    // 话说重了，人走了又后悔
    void Regret(string who, string how)
    {
        if (how != "急眼" && how != "阴阳" || rnd.Next(100) >= 25) return;
        After(rnd.Next(15, 40), () => { if (guest != null || !Idle || voice.Out.Playing || Out || Working) return; string old = lastGuest; lastGuest = who; if (Mark("说重了", true)) bonds.Get(who).Love = Math.Min(100, bonds.Get(who).Love + 5); });
    }

    // ---- 没人管的时候自己待着：不出声、不冒字、不满屏跑 ----
    public static readonly string[] Quiet = { "看鼠标", "伸懒腰", "张望", "摇晃", "打盹", "颠盒子", "推轮椅", "溜达" };
    double soloAt = 60, gaze; string soloWas; int strollDir = 1; double strollFar; public double SoloAt { set { soloAt = value; } } public readonly List<string> Solos = new List<string>();
    void SoloStep(double t)
    {
        if (t < soloAt) return; soloAt = t + 5;
        if (!set.Fuss || !Idle || asleep || Posing || Heat > 0 || Sulking || Working || guest != null || pal != null || bug != null || bat != null || Hovering || MenuOpen || voice.Out.Playing || bubble.Active(t) || t - lastPoke < 25 || senses.Away || !Free()) return;
        string[] can = Quiet.Where(q => q != soloWas && (q != "溜达" && q != "推轮椅" || !Perched && fy > Scr.WorkingArea.Bottom - baseH * .3)).ToArray(); Solo(can[rnd.Next(can.Length)]);
        soloAt = t + rnd.Next(70, 160);
    }
    public void Solo(string what)
    {
        soloWas = what; Solos.Add(what); gaze = 0;
        if (what == "溜达") { Rectangle a = Scr.WorkingArea; double r = a.Right - Half - fx, l = fx - Half - a.Left; strollDir = r > l ? 1 : -1; strollFar = Math.Min(Math.Max(r, l), rnd.Next(180, 420) * dpi); }
        poses[what] = Now;
    }
    // 你一碰它就停下手里的事；溜达到一半就停在那儿
    void StopSolo() { if (poses.ContainsKey("溜达")) fx = lookX; foreach (string q in Quiet) poses.Remove(q); }
    void SoloLook(Look k, string s, double a, double p, double hold)
    {
        switch (s)
        {
            case "看鼠标": Point c = Cursor.Position; double want = Clamp((c.X - fx) / (500 * dpi), -1, 1); gaze += (want - gaze) * .08; k.Angle += gaze * 15 * hold; k.X += gaze * baseH * .06 * hold; k.Size *= 1 - .04 * hold * Clamp((c.Y - fy + baseH) / (600 * dpi), -1, 1); break;
            case "伸懒腰": k.Size *= 1 + .12 * Math.Sin(Math.PI * Math.Min(1, p / .7)) - .04 * Math.Max(0, Math.Sin(Math.PI * (p - .7) / .3)); k.Angle += Math.Sin(p * Math.PI * 2) * 11 * hold; break;
            case "张望": double side = p < .3 ? -1 : p < .42 ? -1 + (p - .3) / .06 : p < .72 ? 1 : Math.Max(0, 1 - (p - .72) / .12); k.Angle += side * 11 * hold; k.X += side * baseH * .05 * hold; break;
            case "摇晃": k.Angle += Math.Sin(a * 2.1) * 8 * hold; k.Y -= Math.Abs(Math.Sin(a * 2.1)) * baseH * .02 * hold; break;
            case "打盹": double nod = a % 3 / 3; k.Angle += (nod < .8 ? 20 * nod * nod / .64 : nod < .86 ? 20 * (.86 - nod) / .06 - 5 : -5 * (1 - nod) / .14) * hold; k.Grey = Math.Max(k.Grey, .18 * hold); break;
            case "颠盒子": k.Y -= Math.Abs(Math.Sin(a * Math.PI / .8)) * baseH * .035 * hold; k.Angle += Math.Sin(a * Math.PI / 1.6) * 4 * hold; break;
            case "推轮椅": k.Angle += (p < .08 ? -10 * p / .08 : p < .18 ? 12 * (.18 - p) / .1 : p > .8 && p < .92 ? 8 * Math.Sin((p - .8) / .12 * Math.PI) : 0) * strollSide; break;
            case "溜达": double q = p < .42 ? Ease(p / .42) : p < .58 ? 1 : 1 - Ease((p - .58) / .42); bool go = p < .42 || p > .58; k.X += strollDir * q * strollFar; if (go) { k.Y -= Math.Abs(Math.Sin(a * 7)) * baseH * .045; k.Angle += Math.Sin(a * 7) * 3; } else k.Angle += Math.Sin((p - .42) / .16 * Math.PI * 2) * 9; break;
        }
    }
    static double Ease(double x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }
    int strollSide { get { return fx + baseH * 1.1 > Scr.Bounds.Right ? -1 : 1; } }
}
