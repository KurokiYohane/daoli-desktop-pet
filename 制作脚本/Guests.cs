// 说的道理桌宠的古神：屏幕上怎么画、怎么说话、变身、蚊子和电蚊拍、合唱（串门、追逐、偷吃在 Gods.cs）。素材在 古神/，由 打包古神.py 生成
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

// 反应表 [古神] 的一行
class God { public string Name, Way, Temper; public Regex Words, Reply; public int Face; public double Size = 1; }

// 屏幕上的一只古神（蚊子、电蚊拍、脯蝠也是）
class Creature : Layered
{
    readonly Animation ani; readonly bool through; readonly float pad; string drawn;
    public readonly double W, H;   // 正常大小
    public double Red;   // 1 = 气红了
    double wt, wx, wy, wa; bool was; int at;   // 上次画的时候的样子
    protected override bool ClickThrough { get { return through; } }

    public static string PathOf(string name, string ext) { return Path.Combine(Program.Dir, "古神", name + ext); }
    public static Task<Clip> Line(string name) { string f = PathOf(name, ".mp3"); return File.Exists(f) ? Task.Run(() => Decoder.Load(f)) : null; }

    // click 为空 = 鼠标穿过去；pad：身后垫一圈几乎看不见的底，太细的东西才点得中
    public Creature(string name, double longest, Action<MouseButtons> click, float pad, bool top)
    {
        ani = new Animation(PathOf(name, ".pet"));
        double k = longest / Math.Max(ani.W, ani.H); W = ani.W * k; H = ani.H * k;
        this.pad = pad; through = click == null; Text = name; TopMost = top;
        if (click != null) { Cursor = Cursors.Hand; MouseDown += delegate(object o, MouseEventArgs e) { click(e.Button); }; }
    }

    // cx、foot：中线和脚底；floor：到这条线为止，下面的不画（从屏幕底下冒出来用）
    public void Put(double t, double cx, double foot, double sx, double sy, double angle, bool flip, double soot, int alpha, double floor)
    {
        if (Lite && Visible && flip == was && Math.Abs(Environment.TickCount - at) < 160) { t = wt; sx = wx; sy = wy; angle = wa; }   // 轻量：位置照样跟着走，样子每秒最多换十几次
        else { at = Environment.TickCount; wt = t; wx = sx; wy = sy; wa = angle; was = flip; }
        angle = Step(angle);
        Size body = new Size(Math.Max(1, (int)(W * sx)), Math.Max(1, (int)(H * sy))), box = Pet.Turned(body, angle);
        box = new Size(Even(box.Width), Even(box.Height)); int x = (int)Math.Round(cx - box.Width / 2.0), y = (int)Math.Round(foot - body.Height / 2.0 - box.Height / 2.0), h = (int)Math.Min(box.Height, floor - y);
        if (h < 2 || alpha <= 0 || sx < .02 || sy < .02) { if (Visible) Hide(); return; }
        string i = Blind ? "" : ani.Seek(t, H);
        string key = i + "," + body.Width + "," + body.Height + "," + h + "," + angle.ToString("0.0") + "," + flip + "," + soot.ToString("0.0") + "," + alpha + "," + Red;
        Go(x, y, box.Width, h, key != drawn);
        if (key != drawn)
        {
            drawn = key; Blit(box, h, body, angle, flip, soot, alpha);
        }
        if (!Visible) Show();
    }
    protected override void OnFormClosed(FormClosedEventArgs e) { ani.Close(); base.OnFormClosed(e); }
    unsafe void Blit(Size box, int h, Size body, double angle, bool flip, double soot, int alpha)
    {
        if (Blind) { Flush(box.Width, h, alpha); return; } int* to = Canvas(box.Width, h); float k = (float)(1 - .85 * soot), red = (float)Red;
        ani.Now.Draw(to, Stride, box.Width, h, box.Width / 2.0, box.Height / 2.0, body.Width, body.Height, angle, flip, soot > 0 || red > 0 ? new[] { k * (1 + .15f * red), 0, 0, 0, k * (1 - .5f * red), 0, 0, 0, k * (1 - .55f * red) } : null);
        if (pad > 0) for (int y = 0; y < h; y++) for (int x = 0; x < box.Width; x++) { double dx = x - box.Width / 2.0, dy = y - box.Height / 2.0; if (to[y * Stride + x] == 0 && dx * dx + dy * dy < pad * pad) to[y * Stride + x] = 0x01000000; }
        Flush(box.Width, h, alpha);
    }
}

// 电蚊拍打中时的电火花，0.45 秒
class Spark : Layered
{
    readonly double born; double next; readonly Random rnd = new Random();
    protected override bool ClickThrough { get { return true; } }
    public Spark(Point c, double t) { born = t; TopMost = true; int s = (int)(170 * dpi); SetBounds(c.X - s / 2, c.Y - s / 2, s, s); }
    public bool Play(double t)
    {
        if (t - born > .45) return false;
        if (t < next) return true;
        next = t + .045; Moved();
        using (Bitmap b = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Pen(b)) using (System.Drawing.Pen glow = new System.Drawing.Pen(Color.FromArgb(110, 90, 170, 255), 7 * dpi)) using (System.Drawing.Pen core = new System.Drawing.Pen(Color.FromArgb(235, 235, 248, 255), 2.2f * dpi))
            {
                glow.LineJoin = core.LineJoin = LineJoin.Round;
                for (int i = 0; i < 7; i++)
                {
                    double a = rnd.NextDouble() * Math.PI * 2, len = Width * (.22 + .24 * rnd.NextDouble());
                    PointF[] p = Enumerable.Range(0, 6).Select(j => { double r = len * j / 5, off = j == 0 ? 0 : (rnd.NextDouble() - .5) * 18 * dpi; return new PointF((float)(Width / 2 + Math.Cos(a) * r - Math.Sin(a) * off), (float)(Height / 2 + Math.Sin(a) * r + Math.Cos(a) * off)); }).ToArray();
                    g.DrawLines(glow, p); g.DrawLines(core, p);
                }
            }
            Push(b, 255);
        }
        return true;
    }
}

partial class Pet
{
    // ---- 客人说话：自己的声音、自己的对话框 ----
    readonly Speaker guestOut = new Speaker(); Bubble talk; Clip guestClip; double guestRest; Point talkTip;
    public readonly List<string> Company = new List<string>();   // 来过谁（测试用）
    bool Busy { get { return guest != null || bug != null || bat != null || pal != null; } }
    static double Mix(double a, double b, double q) { return a + (b - a) * q; }
    static double Clamp(double v, double a, double b) { return Math.Max(a, Math.Min(b, v)); }
    static double Back(double p) { double q = Clamp(p, 0, 1) - 1; return 1 + 2.7 * q * q * q + 1.7 * q * q; }   // 冲过头一点再回来
    double Half { get { return BaseW * FatScale / 2; } }

    // Cookie☆ 那几位不说「大家好啊」，说自己出处里的原话；查不到原话的只写在干嘛，不替它编
    static readonly Dictionary<string, string> Own = new Dictionary<string, string> {
        { "喝茶灵梦", "お茶でも飲んでいったん落ち着きましょう…\n喝口茶，先冷静一下吧……" }, { "逃跑魔理沙", "霊夢が怒った！ハハハ☆\n灵梦生气啦！哈哈哈☆" }, { "正拳爱丽丝", "やめたらこの仕事！！\n这活你别干了！！" }, { "劈叉爱丽丝", "あら、こんなところに\n哎呀，这种地方" }, { "冒泡萃香", "しゅわしゅわしゅわしゅわ\n咻哇咻哇咻哇咻哇" }, { "开车萃香", "（开着八六来了）" }, { "跑步铃仙", "（跑着来的）" }, { "冒牌铃仙", "（一声不吭）" }, { "小麦粉", "（小麦粉姐姐来了）" }, { "牛乳", "（牛乳来了）" }, { "大妖精", "隣の垣根に、囲いができたんですって！\n隔壁的围栏，围起来啦！" }, { "露米娅", "そーなのかー\n是——这样啊——" }, { "炸毛灵梦", "こんな！手作りチョコなんて！！\n这种！手工巧克力什么的！！" } };
    public static bool Cookie(string name) { return name != null && Own.ContainsKey(name); }
    static string Hello(string name) { string own; if (Own.TryGetValue(name, out own)) return own; return "大家好啊，" + (name.Length > 4 ? "\n" : "") + "我是" + name; }
    double SpeakAs(string name, Task<Clip> line) { return Utter(Hello(name), Voice.Got(line), 1.8, false, name); }
    // 借电棍的一句话说，每只古神音高不一样
    double SayAs(string file, string words, bool angry, string who = null)
    {
        who = who ?? (god == null ? "" : god.Name);
        string f = voice.FileOf(file); Clip c = f == null ? null : Decoder.Load(f); double k = .84 + who.Sum(x => (int)x) % 9 * .06;
        if (c != null && c.Error == null) { short[] a = c.Pcm, b = new short[(int)(a.Length / k)]; for (int i = 0; i < b.Length; i++) { double x = i * k; int n = (int)x; double q = x - n; b[i] = (short)(a[n] * (1 - q) + a[Math.Min(a.Length - 1, n + 1)] * q); } c = new Clip { File = f, Pcm = b }; }
        return Utter(words, c, 1.8, angry, who);
    }
    // who：谁在说，对话框跟着它走；不写就是串门的客人
    double Utter(string words, Clip clip, double sec, bool angry, string who = null)
    {
        talker = who ?? (god == null ? null : god.Name);
        guestOut.Stop(); guestClip = clip;
        if (guestClip != null && guestClip.Error == null) { guestOut.Play(guestClip.Pcm, set.Volume / 100.0); sec = guestClip.Seconds; } else guestClip = null;
        guestRest = Now + sec + 20;
        if (talk == null) { talk = new Bubble(wheel); talk.Owner = this; }
        talk.TopMost = set.Top; talk.Say(words, Now, sec, angry);
        return sec;
    }
    double Loud()   // 客人这一刻的音量 0–1，说话时身体跟着动
    {
        if (guestClip == null || !guestOut.Playing || god == null || talker != god.Name) return 0;   // 同伴、小偷说话时客人不跟着动
        int at = guestOut.Position, m = 0; short[] a = guestClip.Pcm;
        for (int i = Math.Max(0, at); i < at + 1300 && i < a.Length; i += 4) m = Math.Max(m, Math.Abs((int)a[i]));
        return Math.Min(1, m / 18000.0);
    }

    void DropGuests()
    {
        if (Merged) EndMerge(false); DropMate(); DropCarry(); Free1(); covering = false; guarded = null;   // 叼着、递着的盒子先放下来，别挂在半空
        foreach (Form f in new Form[] { guest, bug, racket, spark, bat, pal }.Concat(choir ?? new Creature[0])) if (f != null) f.Close();
        guest = bug = racket = bat = pal = null; spark = null; choir = null; loot = null; doing = null; homeward = false; heist = 0; guestOut.Stop(); if (talk != null) { talk.Hush(Now); talk.Hide(); }
    }

    void GuestStep(double t, double dt)
    {
        VisitStep(t, dt); PalStep(t, dt); BugStep(t, dt); BatStep(t, dt); MateStep(t, dt); TidyStep(); TouchStep(t); ChoirStep(t); TurnStep(t);
        double want = guest != null && (visit > 0 && visit < 4 || visit == 9) ? side * 6 : 0; lean += (want - lean) * Math.Min(1, dt * 8); if (want == 0 && Math.Abs(lean) < .3) lean = 0;
        if (talk != null) talk.Follow(t, talkTip, Scr.Bounds);
        if (guestOut.Open && !guestOut.Playing && t > guestRest) guestOut.Close();
    }

    // 原子弹炸到的都飞出去
    void BlowAway() { if (pal != null && palStep < 3) FlingPal(); if (guest != null && visit != 5) { if (visit == 6) homeward = true; Fling(); } if (bug != null && bugPhase < 3) Swat(1); if (bat != null) BatHit(); if (mate != null) { MateLeave(); mateBack = Now + 20; } }

    // ---- 变身：转一圈变成别的，十几秒后转一圈变回来 ----
    Animation home; double bodyK = 1, turnAt = -1, shapeEnd; bool spun; string shape, turnTo; Task<Clip> shapeLine;
    public string Shape { get { return shape; } }

    public void Turn(string name)
    {
        if (Leaving || shape != null || turnAt > 0) return;
        string[] all = table.Shapes.Where(s => File.Exists(Creature.PathOf(s, ".pet"))).ToArray();
        turnTo = name ?? (all.Length == 0 ? null : all[rnd.Next(all.Length)]); if (turnTo == null || !File.Exists(Creature.PathOf(turnTo, ".pet"))) return;
        if (!voice.Out.Playing && rnd.Next(2) == 0) { string h = voice.Pick(voice.For("变身")); if (h != null) SayFile(Path.GetFileNameWithoutExtension(h)); }
        shapeLine = Creature.Line(turnTo); double from; spun = false;
        turnAt = Now + .5 + (poses.TryGetValue("古神附体", out from) ? Math.Max(0, from + PoseLen["古神附体"] - Now) : 0);   // 先把古神附体演完
    }

    void TurnStep(double t)
    {
        if (turnAt > 0)
        {
            if (!spun && t > turnAt - .5) { spun = true; poses["转圈"] = t; }
            if (t < turnAt) return;
            turnAt = -1; shape = turnTo; Become(shape == null ? home : new Animation(Creature.PathOf(shape, ".pet")));
            if (shape == null) { voice.SayTopic(new Regex("^说的道理$|^道理$"), .5); return; }
            shapeEnd = t + 14;
            if (shapeLine != null && shapeLine.Result.Error == null) voice.SayClip(new Clip { File = shapeLine.Result.File, Pcm = shapeLine.Result.Pcm, Text = Hello(shape) }, 1);
        }
        else if (shape != null && t > shapeEnd && !down && !Flying && !voice.Out.Playing) { turnTo = null; spun = false; turnAt = t + .5; }
    }

    void Become(Animation a)
    {
        ani = a; drawn = null; aniTime = 0;
        bodyK = a == home ? 1 : Clamp(Math.Sqrt((double)home.W / home.H * a.H / a.W), .62, 1.05);   // 扁的矮一点，看着差不多大
        Squash(.35);
    }

    // ---- 蚊子：绕着飞、落下来叮。点掉它；叮满三口道理就掏电蚊拍。bugPhase：0 飞 1 叮 2 被拍子追 3 掉下去 ----
    Creature bug, racket; Spark spark; int bugPhase, bites, racketDir; double bugAt, bugFor, mx, my, mvx, mvy, bugSoot, racketAt, racketEnd; bool bit, racketSaid; Task<Clip> bugLine, racketLine;
    public int BugPhase { get { return bug == null ? -1 : bugPhase; } } public int Bites { get { return bites; } } public bool Racket { get { return racket != null; } }

    public void Mosquito()
    {
        if (Busy || Leaving || racket != null) return;
        bug = new Creature("蚊子", 118 * dpi, b => Swat(0), 34 * dpi, set.Top) { Owner = this };   // 有主窗口的总在道理前面
        Company.Add("蚊子"); bugLine = Creature.Line("蚊子"); racketLine = Creature.Line("电蚊拍");
        Rectangle a = Scr.WorkingArea; mx = fx + (rnd.Next(2) * 2 - 1) * Half * 3; my = a.Top; bugPhase = bites = 0; bugAt = Now; bugFor = 5.5; bugSoot = 0; racketSaid = false;
    }

    // burnt：0 你拍死的　1 电死、炸死的
    public void Swat(double burnt)
    {
        if (bug == null || bugPhase == 3) return;
        bugPhase = 3; bugAt = Now; bugSoot = burnt; mvy = -260 * dpi; mvx = 120 * dpi * (rnd.Next(2) * 2 - 1);
        if (burnt == 0) { guestOut.Stop(); if (talk != null) talk.Hush(Now); }
        Feel(6, "拍死蚊子"); if (Idle && !(racketSaid && guestOut.Playing)) { Topic("高兴"); Act("跳", true); }
    }

    void BugStep(double t, double dt)
    {
        if (spark != null && !spark.Play(t)) { spark.Close(); spark = null; }
        if (bug != null)
        {
            Rectangle a = Scr.WorkingArea; double p = t - bugAt, tx, ty, angle = Math.Sin(t * 21) * 9, k = 5; int alpha = 255;
            if (bugPhase == 0 && bugFor > 5 && p > .5 && guestClip == null | !guestOut.Playing && bugLine != null) { SpeakAs("蚊子", bugLine); bugLine = null; }
            if (bugPhase == 3)
            {
                mvy += 1500 * dpi * dt; mx += mvx * dt; my += mvy * dt; angle = p * 620;
                double low = a.Bottom - bug.H * .3; if (my > low) { my = low; mvx = 0; mvy = 0; angle = 100; }
                alpha = (int)(255 * Clamp((1.9 - p) / .6, 0, 1)); if (p > 1.9) { bug.Close(); bug = null; }
            }
            else
            {
                if (bugPhase == 1) { tx = fx + Half * .3; ty = fy - baseH * bodyK * .56; k = 9; angle = 0; }
                else if (bugPhase == 2) { Point c = RacketHead(-8); tx = c.X + Math.Sin(t * 5) * 26 * dpi; ty = c.Y + Math.Cos(t * 7) * 20 * dpi; if (Swinging(t) && t - racketAt < 2.9) ty -= baseH * .55; k = 7; }
                else { double q = t * 2.2; tx = fx + Math.Cos(q) * (Half * 1.35 + 26 * dpi * Math.Sin(t * 1.7)); ty = fy - baseH * .62 + Math.Sin(q * 1.6) * baseH * .5; }
                tx = Clamp(tx, a.Left + bug.W / 2, a.Right - bug.W / 2); ty = Clamp(ty, a.Top + bug.H / 2, a.Bottom - bug.H / 2);
                double f = Math.Min(1, dt * k); mvx = (tx - mx) * f; mx += mvx; my += (ty - my) * f;
                if (bugPhase == 0 && p > bugFor) { bugPhase = 1; bugAt = t; bit = false; }
                else if (bugPhase == 1)
                {
                    if (!bit && p > .75) { bit = true; bites++; Feel(-1.5, "被蚊子咬"); Act("抖", true); if (Idle && !voice.Out.Playing && !guestOut.Playing) Topic("被咬"); }
                    if (p > 2.1) { bugAt = t; bugFor = 2.2 + rnd.NextDouble() * 1.6; bugPhase = 0; if (bites >= 3 && !down) { bugPhase = 2; TakeRacket(t); } }
                }
            }
            if (bug != null) { bug.Put(t, mx, my + bug.H / 2, 1, 1, angle, mvx < 0, bugSoot, alpha, 1e6); if (talker == "蚊子") talkTip = new Point((int)mx, (int)(my - bug.H / 2)); }
        }
        RacketStep(t);
    }

    // 拍子握在靠里那侧，柄不动、拍面抡。三下，最后一下打中
    static readonly double[] SwingAt = { 1.1, 2, 2.95 };
    void TakeRacket(double t)
    {
        Rectangle a = Scr.WorkingArea; racketDir = a.Right - fx > fx - a.Left ? 1 : -1; racketAt = t; racketEnd = -1;
        racket = new Creature("电蚊拍", baseH * .9, null, 0, set.Top) { Owner = this };
    }
    bool Swinging(double t) { return SwingAt.Any(s => t - racketAt > s - .06 && t - racketAt < s + .3); }
    PointF RacketCenter(double angle)
    {
        double r = angle * Math.PI / 180, x = racket.W * .42, y = -racket.H * .42;
        return new PointF((float)(lookX + racketDir * (Half * .75 + x * Math.Cos(r) - y * Math.Sin(r))), (float)(lookY - baseH * bodyK * .28 + x * Math.Sin(r) + y * Math.Cos(r)));
    }
    Point RacketHead(double angle)
    {
        double r = angle * Math.PI / 180, x = racket.W * .66, y = -racket.H * .66;
        return new Point((int)(lookX + racketDir * (Half * .75 + x * Math.Cos(r) - y * Math.Sin(r))), (int)(lookY - baseH * bodyK * .28 + x * Math.Sin(r) + y * Math.Cos(r)));
    }
    void RacketStep(double t)
    {
        if (racket == null) return;
        double p = t - racketAt, angle = -52, size = Back(p / .35);
        if (p > .4 && !racketSaid) { racketSaid = true; SpeakAs("电蚊拍", racketLine); }
        foreach (double s in SwingAt) { double q = p - s; if (q > 0 && (q < .5 || s == SwingAt[2] && racketEnd > 0)) angle = s == SwingAt[2] ? Mix(-52, -4, Math.Min(1, q / .07)) : q < .13 ? Mix(-52, 34, q / .13) : Mix(34, -52, (q - .13) / .37); }
        if (racketEnd < 0 && (bug == null || bugPhase == 3)) racketEnd = t + 1.1;   // 被你先拍死了也收起来
        if (bugPhase == 2 && bug != null && p > SwingAt[2] + .07) { Swat(1); spark = new Spark(new Point((int)mx, (int)my), t); spark.TopMost = set.Top; spark.Play(t); spark.Show(); racketEnd = t + 1.2; }
        if (racketEnd > 0 && t > racketEnd) { size = 1 - (t - racketEnd) / .25; if (size <= 0) { racket.Close(); racket = null; return; } }
        size = Math.Max(0, size); PointF c = RacketCenter(angle); double hx = lookX + racketDir * Half * .75, hy = lookY - baseH * bodyK * .28;
        c = new PointF((float)Mix(hx, c.X, size), (float)Mix(hy, c.Y, size));
        racket.Put(t, c.X, c.Y + racket.H * size / 2, size, size, racketDir * angle, racketDir < 0, 0, 255, 1e6);
        if (talker == "电蚊拍") talkTip = new Point((int)c.X, (int)(c.Y - racket.H * .6));
    }

    // ---- 合唱：弹哇袄弹起来了，道莉和老理从两边冒出来跟着跳 ----
    Creature[] choir; double choirAt, choirEnd; readonly double[] choirHop = { -9, -9 };
    public Creature[] Choir { get { return choir; } }
    void ChoirNote(int octave, int key) { for (int i = 0; i < 2; i++) if (octave == 2 || key % 2 == i) choirHop[i] = Now; }

    void ChoirStep(double t)
    {
        bool on = (played >= 6 || performing) && t - lastNote < 2.2 && !Busy && !down && !Flying;
        if (choir == null)
        {
            if (!on) return;
            Rectangle a = Scr.WorkingArea; double size = Math.Min(baseH * .85, Math.Min(fx - a.Left, a.Right - fx) - Half - 8 * dpi); if (size < 60 * dpi) return;   // 贴着边，两边站不下
            choir = new[] { new Creature("说的道莉", size, null, 0, set.Top), new Creature("说的老理", size, null, 0, set.Top) }; choirAt = t; choirEnd = -1; Company.Add("合唱");
        }
        if (!on && choirEnd < 0) choirEnd = t;
        double grow = Back((t - choirAt) / .45); if (choirEnd > 0) grow *= 1 - (t - choirEnd) / .3;
        if (grow <= 0 && t - choirAt > .1) { foreach (Creature c in choir) c.Close(); choir = null; return; }
        for (int i = 0; i < 2; i++)
        {
            Creature c = choir[i]; double q = t - choirHop[i], up = q < .3 ? Math.Sin(Math.PI * q / .3) : 0, dir = i * 2 - 1;
            c.Put(t, fx + dir * (Half + c.W / 2 + 2 * dpi), fy + c.H * (1 - grow) - up * c.H * .22, 1 - .06 * up, 1 + .12 * up, dir * (4 * Math.Sin(t * 5) + 6 * up), false, 0, 255, fy);
        }
    }
}
