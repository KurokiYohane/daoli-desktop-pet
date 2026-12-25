// 说的道理桌宠：上分。挑一个熟的古神替你上，冲刺、抗塔、走位三招互相克。对面出招前有架势，看得出七八成；性格不一样，路数和大招也不一样
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

class Fighter
{
    public string Name, Temper; public int Hp, Max, Rage, Shield, Last = -1; public bool Tied;   // Rage：攒满 3 能放大招　Shield：挡掉几点　Tied：下一回合冲不出去
    public bool Down { get { return Hp <= 0; } }
}

// 一场。只管规矩，不管画面，自测能直接跑
class Bout
{
    public const int Rush = 0, Guard = 1, Sneak = 2, Big = 3, Most = 20; public static readonly string[] Moves = { "冲刺", "抗塔", "走位", "大招" };
    public readonly Fighter Me, It; readonly Random rnd; readonly int rank; readonly int[] seen = new int[3]; public int Round; public string Hint = "", Said = ""; public int Next, MyHurt, ItsHurt, MyMove = -1, ItsMove = -1;
    static readonly Dictionary<string, int[]> Habit = new Dictionary<string, int[]> { { "暴躁", new[] { 62, 14, 24 } }, { "稳重", new[] { 20, 58, 22 } }, { "胆小", new[] { 14, 50, 36 } }, { "贪吃", new[] { 30, 20, 50 } }, { "粘人", new[] { 45, 30, 25 } }, { "神经", new[] { 34, 33, 33 } } };
    public static readonly string[][] Poses = { new[] { "它往后退了两步，嘴里念着冲刺", "它低着头，屁股撅起来了，像要愉悦送走谁", "它喊了一声「上车了，私家车」" }, new[] { "它站到塔底下，跟塔长一块了", "它把脸拉长了挡在前面", "它说它能顶，它能顶" }, new[] { "它左看右看，嘴里念叨走位走位", "它踮着脚往河道里蹭", "它冲你笑了一下，说它去刷三狼" }, new[] { "它浑身通红，隔三个直播间都看见了", "它深吸一口气，嘴型是个「哇」" } };
    // 出招时脑袋顶上喊的
    public static string Cry(int m, string temper) { if (m != Big) return m == Rush ? "冲刺！" : m == Guard ? "我能顶" : "走位走位"; switch (temper) { case "暴躁": return "开大啊！"; case "贪吃": return "补营养"; case "胆小": return "寄了"; case "粘人": return "我喜欢你"; case "稳重": return "稳健"; default: return "哈比下"; } }
    public Bout(string me, string myTemper, int extra, string it, string itsTemper, int rank, Random rnd) { this.rnd = rnd; this.rank = rank; Me = Make(me, myTemper, extra); It = Make(it, itsTemper, rank / 3); Think(); }
    static Fighter Make(string n, string t, int extra) { int hp = 9 + extra + (t == "稳重" ? 2 : t == "贪吃" ? 1 : t == "胆小" ? -1 : 0); return new Fighter { Name = n, Temper = t, Hp = hp, Max = hp }; }
    public bool Over { get { return Me.Down || It.Down || Round >= Most; } }
    // 1 我赢　-1 我输　0 平
    public int Won { get { return Me.Hp == It.Hp ? 0 : Me.Hp > It.Hp ? 1 : -1; } }
    public static string BigOf(string temper) { switch (temper) { case "暴躁": return "凯南开大：4 点伤，抗塔只吃 2 点"; case "贪吃": return "补营养：掏出韭菜盒子，回 4 点血"; case "胆小": return "无所谓的，寄了：装死打不着，反手 2 点"; case "粘人": return "我喜欢你：1 点伤，它下回合冲不动，怒气清空"; case "稳重": return "移动防御塔：2 点伤，再套一层 3 点的壳"; default: return "哈比下：0 到 6 点伤，它自己也不知道"; } }
    public static string Trait(string temper) { switch (temper) { case "暴躁": return "冲刺中了多 1 点伤"; case "贪吃": return "血厚一格"; case "胆小": return "两成躲得掉"; case "粘人": return "打平也能蹭到 1 点"; case "稳重": return "血厚两格"; default: return "两成五暴击，翻倍"; } }

    // 对面想好下一招，再摆个架势。段位高的会骗人，也会记你爱出什么
    void Think()
    {
        int[] w = (int[])Habit[Habit.ContainsKey(It.Temper) ? It.Temper : "神经"].Clone(); if (rank >= 3) { int fav = Array.IndexOf(seen, seen.Max()); if (seen.Sum() > 2 && seen[fav] * 2 > seen.Sum()) w[Beats(fav)] += 14 + rank * 5; } if (It.Tied) w[Rush] = 0; if (It.Last >= 0 && It.Temper == "粘人") w[It.Last] += 25; if (It.Tied) w[Rush] = 0;
        Next = It.Rage >= 3 && rnd.Next(100) < (It.Temper == "贪吃" && It.Hp > It.Max - 3 ? 10 : 65) ? Big : Draw(w); int honest = 88 - rank * 4 - (It.Temper == "神经" ? 22 : It.Temper == "暴躁" ? -6 : 0), show = Next; if (Next != Big && rnd.Next(100) >= honest) show = (Next + 1 + rnd.Next(2)) % 3; string[] p = Poses[show]; Hint = p[rnd.Next(p.Length)];
    }
    int Draw(int[] w) { int k = rnd.Next(w.Sum()); for (int i = 0; i < w.Length; i++) if ((k -= w[i]) < 0) return i; return 0; }
    public static int Beats(int m) { return m == Rush ? Guard : m == Guard ? Sneak : Rush; }   // 谁克它：挡克冲，阴克挡，冲克阴
    public bool Can(int m) { return !Over && (m == Big ? Me.Rage >= 3 : !(m == Rush && Me.Tied)); }

    public bool Play(int m)
    {
        if (!Can(m)) return false; Round++; MyMove = m; ItsMove = Next; int a = 0, b = 0; string s; bool tiedMe = false, tiedIt = false, hideMe = m == Big && Me.Temper == "胆小", hideIt = Next == Big && It.Temper == "胆小";   // a：我打出去的　b：我挨的
        if (m == Big || Next == Big)
        {
            s = ""; if (m == Big) { Me.Rage = 0; a = Blast(Me, It, Next, ref tiedIt); s = Me.Name + "开大，" + Name1(Me.Temper); } if (Next == Big) { It.Rage = 0; b = Blast(It, Me, m, ref tiedMe); s += (s == "" ? "" : "；") + It.Name + "开大，" + Name1(It.Temper); }
            if (m != Big && m != Guard && !hideIt) { a += 1; s += "，你趁机蹭了它一下"; } if (Next != Big && Next != Guard && !hideMe) b += 1; if (hideMe) b = 0; if (hideIt) a = 0;
        }
        else if (m == Next) { if (m == Guard) { s = "俩人都站塔底下，和平补刀，五五开"; Me.Rage++; It.Rage++; } else { a = b = 1; s = m == Rush ? "俩辆私家车对着开，撞了" : "都去刷三狼，狼看着你俩打起来了"; } if (Me.Temper == "粘人") a++; if (It.Temper == "粘人") b++; }
        else if (Beats(Next) == m) { a = Hit(Me, m); s = m == Rush ? "它还在走位，让你一波冲没了" : m == Guard ? "它冲你塔底下来了，纯白给" : "它站着抗塔，你绕背偷了它的小龙"; if (a == 0) s += "……没打着"; }
        else { b = Hit(It, Next); s = Next == Rush ? "你这走位，它都觉得离谱，一头撞上来了" : Next == Guard ? "你冲它塔底下去了，这波属于送" : "你顶得挺好，它在你后面"; if (b == 0) s += "……没打着"; }
        if (a > 0 && It.Temper == "胆小" && rnd.Next(5) == 0) { a = 0; s += "。它一缩，躲过去了"; } if (b > 0 && Me.Temper == "胆小" && rnd.Next(5) == 0) { b = 0; s += "。你这边一缩，躲过去了"; }
        a = Soak(It, a); b = Soak(Me, b); It.Hp = Math.Max(0, It.Hp - a); Me.Hp = Math.Max(0, Me.Hp - b); if (a > 0 && Next != Big) It.Rage++; if (b > 0 && m != Big) Me.Rage++; if (a > 0 && m != Big && b == 0) Me.Rage += rnd.Next(2); if (b > 0 && Next != Big && a == 0) It.Rage += rnd.Next(2); Me.Rage = Math.Min(3, Me.Rage); It.Rage = Math.Min(3, It.Rage);
        Me.Tied = tiedMe; It.Tied = tiedIt; if (m < 3) seen[m]++; Me.Last = m < 3 ? m : -1; It.Last = Next < 3 ? Next : -1; MyHurt = b; ItsHurt = a; Said = s; if (!Over) Think(); return true;
    }
    static string Name1(string temper) { switch (temper) { case "暴躁": return "凯南开大"; case "贪吃": return "掏出个韭菜盒子补营养"; case "胆小": return "说「无所谓的，寄了」，当场躺平"; case "粘人": return "喊「我喜欢你你喜欢我」，抱住不撒手"; case "稳重": return "变成了一座移动防御塔"; default: return "喊了声哈比下，谁也没听懂"; } }
    int Hit(Fighter f, int m) { int n = 2 + (f.Temper == "暴躁" && m == Rush ? 1 : 0); return f.Temper == "神经" && rnd.Next(4) == 0 ? n * 2 : n; }
    int Blast(Fighter f, Fighter to, int answer, ref bool tie)
    {
        switch (f.Temper) { case "暴躁": return answer == Guard ? 2 : 4; case "贪吃": f.Hp = Math.Min(f.Max, f.Hp + 4); return 0; case "胆小": return 2; case "粘人": tie = true; to.Rage = 0; return 1; case "稳重": f.Shield = 3; return 2; default: return rnd.Next(7); }
    }
    static int Soak(Fighter f, int n) { int k = Math.Min(f.Shield, n); f.Shield -= k; return n - k; }
}

// 上分的窗口：观众席坐满了古神，中间俩人对线，底下四个大按钮，键盘 1 2 3 4 也行。输了能开庭甩一回锅
class Ring : Form
{
    readonly Pet pet; readonly float d = Layered.dpi; public Bout B; readonly Font big, mid, small; readonly Timer tick = new Timer { Interval = 30 }, idle = new Timer { Interval = 400 }; double since = 9; int hover = -1, faces = -1; readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch(); bool ended, court; public string Result = ""; public bool Trial { get { return court; } } string[] crowd = new string[0]; Bitmap stage;
    int FaceBox { get { return (int)(150 * d); } }
    public Ring(Pet pet)
    {
        this.pet = pet; Text = "上分"; try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (ArgumentException) { } StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; ClientSize = new Size((int)(640 * d), (int)(520 * d)); BackColor = Color.FromArgb(34, 40, 66); DoubleBuffered = true; KeyPreview = true;
        big = new Font("Microsoft YaHei UI", 20 * d, FontStyle.Bold, GraphicsUnit.Pixel); mid = new Font("Microsoft YaHei UI", 15 * d, FontStyle.Bold, GraphicsUnit.Pixel); small = new Font("Microsoft YaHei UI", 12.5f * d, GraphicsUnit.Pixel);
        tick.Tick += delegate { since = clock.Elapsed.TotalSeconds; if (since > .75) { tick.Stop(); since = 9; if (B != null && B.Over) End(); } Invalidate(new Rectangle(0, 0, ClientSize.Width, (int)(394 * d))); if (since > 8) Invalidate(); }; idle.Tick += delegate { if (faces == Faces.Made) return; faces = Faces.Made; Invalidate(); }; idle.Start();
    }
    public void Begin(Bout b) { B = b; ended = court = false; Result = ""; since = 9; crowd = pet.Audience(b.Me.Name, b.It.Name, 11); Invalidate(); }
    public bool Pick(int m)
    {
        if (B == null || ended || tick.Enabled || !B.Play(m)) return false; pet.RingVoice(m, B); if (Layered.Blind) { if (B.Over) End(); return true; } clock.Restart(); since = 0; tick.Start(); Invalidate(); return true;
    }
    void End() { if (ended) return; ended = true; Result = pet.BoutDone(B); court = pet.CanBlame; Invalidate(); }
    public void Blame(int k) { if (!court) return; court = false; Result = pet.Blame(k); Invalidate(); }
    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); int k = e.KeyCode >= System.Windows.Forms.Keys.D1 && e.KeyCode <= System.Windows.Forms.Keys.D4 ? e.KeyCode - System.Windows.Forms.Keys.D1 : e.KeyCode >= System.Windows.Forms.Keys.NumPad1 && e.KeyCode <= System.Windows.Forms.Keys.NumPad4 ? e.KeyCode - System.Windows.Forms.Keys.NumPad1 : -1; if (k >= 0 && court) { if (k < 3) Blame(k); } else if (k >= 0) Pick(k); else if (e.KeyCode == System.Windows.Forms.Keys.Escape) Close(); else if (e.KeyCode == System.Windows.Forms.Keys.Enter && ended) Again(); }
    void Again() { string no = pet.Fight(null, this); if (no != null) { Result = no; Invalidate(); } }
    RectangleF Btn(int i) { float w = (640 - 24 - 3 * 10) / 4f; return new RectangleF((12 + i * (w + 10)) * d, 406 * d, w * d, 102 * d); }
    int Ends { get { return court ? 3 : 2; } } string[] EndWords { get { return court ? new[] { "打野的锅", "装备的锅", "是我的锅" } : new[] { "再来一把", "下播" }; } }
    RectangleF EndBtn(int i) { float w = 160, all = Ends * w + (Ends - 1) * 16; return new RectangleF((320 - all / 2 + i * (w + 16)) * d, 446 * d, w * d, 46 * d); }
    int Hit(Point p) { if (B == null) return -1; if (ended) { for (int i = 0; i < Ends; i++) if (EndBtn(i).Contains(p)) return 10 + i; return -1; } for (int i = 0; i < 4; i++) if (Btn(i).Contains(p)) return i; return -1; }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int h = Hit(e.Location); if (h == hover) return; hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(new Rectangle(0, (int)(394 * d), ClientSize.Width, ClientSize.Height)); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); int h = Hit(e.Location); if (h >= 10 && court) Blame(h - 10); else if (h == 10) Again(); else if (h == 11) Close(); else if (h >= 0) Pick(h); }
    // 场地只画一回
    Bitmap Stage()
    {
        if (stage != null) return stage; stage = new Bitmap(ClientSize.Width, (int)(330 * d), System.Drawing.Imaging.PixelFormat.Format32bppPArgb); using (Graphics g = Graphics.FromImage(stage))
        {
            Sign.Smooth(g); g.ScaleTransform(d, d); Sign.Fade(g, Color.FromArgb(28, 32, 58), Color.FromArgb(74, 66, 104), new RectangleF(0, 0, 640, 240)); foreach (int x in new[] { 170, 470 }) using (GraphicsPath p = new GraphicsPath()) { p.AddPolygon(new[] { new PointF(x - 16, 0), new PointF(x + 16, 0), new PointF(x + 110, 300), new PointF(x - 110, 300) }); using (LinearGradientBrush q = new LinearGradientBrush(new RectangleF(0, -1, 640, 304), Color.FromArgb(90, 255, 240, 180), Color.FromArgb(0, 255, 240, 180), 90f)) g.FillPath(q, p); }
            using (Brush seat = new SolidBrush(Color.FromArgb(52, 44, 76))) g.FillRectangle(seat, 0, 168, 640, 40); Sign.Fade(g, Color.FromArgb(120, 84, 58), Color.FromArgb(86, 56, 40), new RectangleF(0, 196, 640, 14));
            using (LinearGradientBrush q = new LinearGradientBrush(new RectangleF(0, 208, 640, 124), Color.FromArgb(104, 150, 84), Color.FromArgb(56, 96, 56), 90f)) g.FillPolygon(q, new[] { new PointF(0, 210), new PointF(640, 210), new PointF(640, 330), new PointF(0, 330) });
            using (Brush river = new SolidBrush(Color.FromArgb(90, 120, 190, 220))) g.FillPolygon(river, new[] { new PointF(296, 210), new PointF(336, 210), new PointF(372, 330), new PointF(268, 330) }); foreach (int s in new[] { 0, 1 }) { float x = s == 0 ? 26 : 614; Color c = s == 0 ? Color.FromArgb(90, 150, 230) : Color.FromArgb(226, 84, 76); Sign.Fill(g, new RectangleF(x - 13, 196, 26, 66), 5, Color.FromArgb(150, 146, 156), Color.FromArgb(70, 60, 80), 2); using (Brush b = new SolidBrush(c)) { g.FillPolygon(b, new[] { new PointF(x - 18, 198), new PointF(x, 166), new PointF(x + 18, 198) }); g.FillEllipse(b, x - 6, 212, 12, 12); } }
        }
        return stage;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); if (B == null) return; Graphics g = e.Graphics; Sign.Smooth(g); bool act = since < .75, lowOnly = e.ClipRectangle.Top >= (int)(390 * d); double p = !act ? 0 : since < .3 ? since / .3 : 1 - (since - .3) / .45, shake = since > .3 && act ? Math.Sin(since * 60) * 6 * (1 - (since - .3) / .45) : 0; bool hitIt = B.ItsHurt > 0, hitMe = B.MyHurt > 0;
        if (!lowOnly)
        {
            g.DrawImageUnscaled(Stage(), 0, 0); for (int i = 0; i < crowd.Length; i++) { float jump = act && since > .25 ? (float)Math.Abs(Math.Sin((since - .25) * 12 + i)) * 11 : 0; Sign.Pic(g, Faces.Get(crowd[i], (int)(38 * d)), new RectangleF((64 + i * 48) * d, (158 - jump) * d, 38 * d, 38 * d)); }
            Sign.Fill(g, new RectangleF(180 * d, 4 * d, 280 * d, 22 * d), 11 * d, Color.FromArgb(120, 0, 0, 0)); Sign.Text(g, pet.RankLine(), small, Color.Gold, new RectangleF(190 * d, 5 * d, 260 * d, 20 * d)); Side(g, B.Me, 14, false); Side(g, B.It, 346, true);
            Body(g, Faces.Get(B.Me.Name, FaceBox), 170 + (B.MyMove == Bout.Guard ? 12 : 90) * p + (hitMe ? shake : 0), B.Me.Down && !act, false); Body(g, Faces.Get(B.It.Name, FaceBox), 470 - (B.ItsMove == Bout.Guard ? 12 : 90) * p + (hitIt ? shake : 0), B.It.Down && !act, true);
            if (act && since > .22) { if (B.MyMove >= 0) Sign.Word(g, Bout.Cry(B.MyMove, B.Me.Temper), 22 * d, Color.White, 150 * d, (float)(136 - since * 16) * d, 1, 250 * d, Color.FromArgb(40, 80, 150)); if (B.ItsMove >= 0) Sign.Word(g, Bout.Cry(B.ItsMove, B.It.Temper), 22 * d, Color.White, 490 * d, (float)(136 - since * 16) * d, 1, 250 * d, Color.FromArgb(160, 40, 40)); if (hitIt) Sign.Word(g, "-" + B.ItsHurt, 40 * d, Color.Gold, 548 * d, (float)(214 - since * 50) * d, 1, 90 * d, Color.FromArgb(90, 40, 0)); if (hitMe) Sign.Word(g, "-" + B.MyHurt, 40 * d, Color.Tomato, 92 * d, (float)(214 - since * 50) * d, 1, 90 * d, Color.FromArgb(70, 0, 0)); }
            if (ended && !act) Sign.Word(g, B.Won > 0 ? "拿下" : B.Won < 0 ? "寄了" : "五五开", 74 * d, B.Won > 0 ? Color.Gold : B.Won < 0 ? Color.FromArgb(214, 220, 232) : Color.FromArgb(150, 220, 160), 320 * d, 200 * d, 1, 420 * d, Color.FromArgb(40, 24, 16));
            RectangleF r = new RectangleF(12 * d, 332 * d, 616 * d, 60 * d); Sign.Fill(g, r, 10 * d, Sign.Cream, Sign.Crust2, 1.5f * d); string line = B.Said == "" ? B.Me.Name + " 对 " + B.It.Name + "，上车" : (B.MyMove >= 0 ? "你" + Bout.Moves[B.MyMove] + "，它" + Bout.Moves[B.ItsMove] + "。" : "") + B.Said; Sign.Text(g, line, small, Sign.Ink, new RectangleF(r.X + 10 * d, r.Y + 5 * d, r.Width - 20 * d, 22 * d)); Sign.Text(g, ended ? Result : act ? "" : B.Hint, mid, ended ? Sign.Crust2 : Sign.Red, new RectangleF(r.X + 10 * d, r.Y + 29 * d, r.Width - 20 * d, 26 * d));
        }
        Sign.Fade(g, Color.FromArgb(46, 42, 72), Color.FromArgb(28, 26, 48), new RectangleF(0, 398 * d, ClientSize.Width, ClientSize.Height - 398 * d));
        if (ended) { Sign.Text(g, court ? "开庭，录像摆这儿了，这把谁的锅？" : "", mid, Color.Gold, new RectangleF(20 * d, 410 * d, 600 * d, 26 * d)); string[] w = EndWords; for (int i = 0; i < w.Length; i++) Sign.Key(g, EndBtn(i), w[i], mid, true, hover == 10 + i, d, court ? Color.FromArgb(200, 60, 48) : (Color?)null); return; }
        string[] tip = { "克走位，怕抗塔", "克冲刺，怕走位", "克抗塔，怕冲刺", B.Me.Rage >= 3 ? Bout.BigOf(B.Me.Temper) : "怒气 " + B.Me.Rage + " / 3" }; Color[] tint = { Color.FromArgb(226, 96, 70), Color.FromArgb(86, 140, 210), Color.FromArgb(96, 176, 96), Color.FromArgb(246, 186, 60) };
        for (int i = 0; i < 4; i++) { bool can = B.Can(i); RectangleF b = Btn(i); Sign.Key(g, b, "", mid, can, i == hover, d, tint[i]); Color ink = !can ? Sign.Fog : i == 3 ? Sign.Ink : Color.White; Sign.Word(g, (i + 1) + "  " + Bout.Moves[i], 25 * d, ink, b.X + b.Width / 2, b.Y + 28 * d, 1, b.Width - 16 * d); using (StringFormat c = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) using (Brush q = new SolidBrush(ink)) g.DrawString(i == 0 && B.Me.Tied ? "被抱住了，冲不出去" : tip[i], small, q, new RectangleF(b.X + 6 * d, b.Y + 46 * d, b.Width - 12 * d, 48 * d), c); }
    }
    void Side(Graphics g, Fighter f, float x, bool right)
    {
        Sign.Word(g, f.Name, 20 * d, Color.White, (right ? x + 280 : x) * d, 40 * d, right ? 2 : 0, 270 * d, Color.FromArgb(40, 30, 50)); Sign.Text(g, f.Temper + "　" + Bout.Trait(f.Temper), small, Color.FromArgb(206, 200, 224), new RectangleF(x * d, 86 * d, 280 * d, 20 * d), right ? 2 : 0);
        float cell = Math.Min(22, 280f / Math.Max(f.Max, 1)); for (int i = 0; i < f.Max; i++) { float cx = right ? x + 280 - (i + 1) * cell : x + i * cell; RectangleF q = new RectangleF(cx * d, 54 * d, (cell - 2) * d, 14 * d); Sign.Fill(g, q, 3 * d, i < f.Hp ? f.Hp * 3 <= f.Max ? Color.OrangeRed : Color.FromArgb(90, 210, 90) : Color.FromArgb(70, 62, 92), i < f.Shield ? Color.LightSkyBlue : (Color?)null, 2 * d); }
        for (int i = 0; i < 3; i++) { float cx = right ? x + 280 - (i + 1) * 17 : x + i * 17; using (Brush b = new SolidBrush(i < f.Rage ? Color.Orange : Color.FromArgb(70, 62, 92))) g.FillEllipse(b, cx * d, 72 * d, 11 * d, 11 * d); }
    }
    void Body(Graphics g, Bitmap b, double x, bool fell, bool flip)
    {
        if (b == null) return; GraphicsState s = g.Save(); g.TranslateTransform((float)x * d, 312 * d); if (fell) g.RotateTransform(flip ? 90 : -90); using (Brush sh = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) if (!fell) g.FillEllipse(sh, -60 * d, -10 * d, 120 * d, 20 * d); if (flip) g.ScaleTransform(-1, 1); g.DrawImage(b, fell ? -b.Width / 2f + 40 * d : -b.Width / 2f, -b.Height, b.Width, b.Height); g.Restore(s);
    }
    protected override void OnFormClosed(FormClosedEventArgs e) { if (B != null && !ended && B.Round > 0) pet.BoutLeft(B); tick.Dispose(); idle.Dispose(); if (stage != null) stage.Dispose(); Faces.Drop(FaceBox); big.Dispose(); mid.Dispose(); small.Dispose(); base.OnFormClosed(e); }
}

partial class Pet
{
    public static readonly string[] Ranks = { "纯白给", "白银", "黄金水友", "铂金", "钻石", "卡在钻一", "大师", "只差一步", "王者", "古神" }; public const int DayBouts = 5; Ring ring; public Ring RingWindow { get { return ring; } } public Random TestDice;
    int Num1(string k) { int v; return int.TryParse(memo[k] ?? "0", out v) ? v : 0; }
    public int Rank { get { Season(); return Math.Max(0, Math.Min(Ranks.Length - 1, Num1("擂台分") / 100)); } }
    public string RankLine() { int p = Num1("擂台分"); return Ranks[Rank] + "　" + (Rank == Ranks.Length - 1 ? p - 900 + " 分" : p % 100 + " / 100") + "　连胜 " + Num1("擂台连胜") + "　今天还有 " + BoutsLeft + " 场算分"; }
    public int BoutsLeft { get { string[] v = (memo["擂台今天"] ?? "").Split(' '); int n; return v.Length == 2 && v[0] == Memo.Day(Today()) && int.TryParse(v[1], out n) ? Math.Max(0, DayBouts - n) : DayBouts; } }
    // 一个月一季。换季发奖，段位折一半
    void Season()
    {
        string now = Today().ToString("yyyy-MM"), was = memo["擂台赛季"]; if (was == now) return; memo["擂台赛季"] = now; int p = Num1("擂台分"); if (was != null && string.CompareOrdinal(was, now) < 0 && p >= 100) { int r = Math.Min(9, p / 100), pay = r * 20; Pocket(2, pay); memo["擂台分"] = (p / 200 * 100).ToString(); memo["擂台上季"] = Ranks[r] + " " + pay; memo["擂台连胜"] = null; } memo.Save();
    }
    public static Bitmap Face(string name, int box) { return name == Quests.Me ? global::Board.Look("说的道理", box) : global::Board.Look(name, box); }
    public string TemperOf1(string name) { God g = table.Gods.FirstOrDefault(x => x.Name == name); return g == null ? "神经" : TemperOf(g); }
    // 能替你上的：道理自己，加上处得不错的
    public string[] Corner() { return new[] { Quests.Me }.Concat(bonds.All.Where(k => k.Value.Love >= 15 && table.Gods.Any(g => g.Name == k.Key)).OrderByDescending(k => k.Value.Love).Take(9).Select(k => k.Key)).ToArray(); }
    string champion, rival; public string Champion { get { string[] c = Corner(); return champion != null && c.Contains(champion) ? champion : champion = memo["擂台上次"] != null && c.Contains(memo["擂台上次"]) ? memo["擂台上次"] : c[0]; } }
    public string Rival { get { if (rival == null || rival == Champion || !table.Gods.Any(g => g.Name == rival)) NewRival(); return rival; } }
    public void NewRival() { string me = Champion, was = rival; string[] foes = table.Gods.Where(g => g.Name != me && g.Name != was && Link(me, g.Name) == "冤家").Select(g => g.Name).ToArray(), all = table.Gods.Where(g => g.Name != me && g.Name != was).Select(g => g.Name).ToArray(); rival = foes.Length > 0 && rnd.Next(100) < 35 ? foes[rnd.Next(foes.Length)] : all[rnd.Next(all.Length)]; }
    // who：null 用上回那个
    public string Fight(string who, Ring on = null)
    {
        if (ring != null && !ring.IsDisposed && ring.B != null && ring.B.Round > 0 && !ring.B.Over) { if (!Blind) ring.Activate(); return "这把还没打完，挂机要封号的"; }   // 快输了也不能重开
        if (who != null) { if (!Corner().Contains(who)) return "跟" + who + "还没熟到替你白给"; champion = who; } string me = Champion; if (on != null) NewRival(); string it = Rival; int spice = Num1("辣劲"), extra = spice + (me != Quests.Me && bonds.Peek(me).Love >= Bro ? 1 : 0); memo["擂台上次"] = me; memo.Save();
        Bout b = new Bout(me, me == Quests.Me ? "神经" : TemperOf1(me), extra, it, TemperOf1(it), Rank, TestDice ?? rnd); if (ring == null || ring.IsDisposed) { ring = new Ring(this) { TopMost = set.Top }; ring.FormClosed += delegate { ring = null; }; } ring.Begin(b); if (!Blind) { ring.Show(); ring.Activate(); } return null;
    }
    // 打完了。返回写在台上的那句
    public string BoutDone(Bout b)
    {
        int won = b.Won, left = BoutsLeft, was = Rank, p = Num1("擂台分"); string me = b.Me.Name, it = b.It.Name, note; memo["辣劲"] = null; lostPoints = 0; diary.Add(won > 0 ? "擂台赢了" : won < 0 ? "擂台输了" : "擂台打平", Now); if (left > 0) memo["擂台今天"] = Memo.Day(Today()) + " " + (DayBouts - left + 1);
        if (won > 0)
        {
            int run = Num1("擂台连胜") + 1; memo["擂台连胜"] = run.ToString(); if (left > 0) { int kind = rnd.Next(4), pay = 8 + was * 3; memo["擂台分"] = (p + 25 + Math.Min(15, run * 3)).ToString(); Pocket(kind, pay); note = "行了，这把拿下，" + pay + " 个" + Purse.Names[kind] + "到手"; } else note = "拿下！今天的分打满了，这把算表演赛"; if (run >= 5) Medal("一波一波"); if (b.Me.Hp == b.Me.Max) Medal("稳健"); if (b.Me.Hp == 1) Medal("丝血反杀");
            if (me != Quests.Me) { Love(me, 4); Past(me, "替主人上分赢了" + it); }
        }
        else if (won < 0) { memo["擂台连胜"] = null; if (left > 0) { int to = Math.Max(was < 3 ? was * 100 : 0, p - 12); lostPoints = p - to; memo["擂台分"] = to.ToString(); } note = me + "白给了，" + (b.It.Temper == "神经" ? "它的架势不能信" : Any(rnd, "一二级没处理好", "前期没处理好，后面就难打", "这波是什么操作啊")); if (me != Quests.Me) { Love(me, 1); Past(me, "替主人上分，输给了" + it); } }
        else note = "打了 " + b.Round + " 个回合，五五开";
        if (me != Quests.Me) { Between(me, it, won == 0 ? 6 : -5, null); bonds.Save(); } Love(it, won > 0 ? -2 : 1); int now = Rank; if (now > was) { note += "，升到" + Ranks[now] + "了！"; Post("升段", me, Ranks[now]); if (now >= 6) Medal("冲出钻一"); if (now == Ranks.Length - 1) Medal("古神局"); } else Post(won > 0 ? "擂台赢了" : "擂台输了", me, it); memo.Save(); rival = null; Hear(won > 0 ? new[] { "行了拿下", "漂亮漂亮漂亮 杀了就能打小龙", "绝了" } : won < 0 ? new[] { "我就白给了纯白给", "完了 我失误了", "完了我傻了", "诶我又似了" } : new[] { "没啦", "对不对" });
        After(.6, () => { if (!Idle || Sulking || asleep || voice.Out.Playing) return; Feel(won > 0 ? 5 : -2, won > 0 ? "擂台赢了" : "擂台输了"); bubble.Say(won > 0 ? now > was ? "到" + Ranks[now] + "了，欧内的手，好汉" : me == Quests.Me ? "看见没，脸大，塔打不穿" : me + "这走位，仅次于我" : won < 0 ? me == Quests.Me ? "无所谓的，寄了" : me + "没白给，它是没营养了" : "五五开，和平补刀", Now, 3, false); Act(won > 0 ? "跳" : "抖", true); }); return note;
    }
    public void BoutLeft(Bout b) { while (!b.Over) b.Me.Hp = 0; BoutDone(b); }   // 打一半关窗口：算认输，不然输了就关没意思

    List<PadRow> RingRows()
    {
        List<PadRow> l = new List<PadRow>(); string me = Champion, it = Rival; int spice = Num1("辣劲"), now = Rank, p = Num1("擂台分"); string end = memo["擂台上季"], tie = me == Quests.Me ? "头一回碰" : Link(me, it) == "冤家" ? "冤家路窄" : "交情 " + TieOf(me, it);
        l.Add(new PadRow { Title = "对阵", Tall = 176, Sig = me + "|" + it + "|" + p + "|" + BoutsLeft + tie, Art = (g, b, d) => Versus(g, b, d, me, it, tie, now, now == Ranks.Length - 1 ? 1 : p % 100 / 100f) });
        l.Add(new PadRow { Title = me + " 对 " + it, Note = "对面是" + TemperOf1(it) + "的，" + Bout.Trait(TemperOf1(it)) + (spice > 0 ? "\n吃了辣的，这把多 " + spice + " 格血" : ""), Right = "今天还有 " + BoutsLeft + " 把算分", Button = "上车", Button2 = "换对手", Do = () => Fight(me) ?? "上车了", Do2 = () => { NewRival(); return "换成" + Rival + "了"; } });
        if (end != null) l.Add(new PadRow { Title = "上赛季打到" + end.Split(' ')[0], Right = "发了 " + end.Split(' ').Last() + " 个道理头", Dim = true });
        l.Add(Head1("谁替你上")); foreach (string n0 in Corner()) { string n = n0, t = n == Quests.Me ? "神经" : TemperOf1(n); l.Add(new PadRow { Title = n, Face = n, Note = t + "，" + Bout.Trait(t) + "\n" + Bout.BigOf(t), Right = n == me ? "就它了" : "", Button = n == me ? null : "派它上", Do = n == me ? (Func<string>)null : () => { champion = n; rival = null; return n + "热身去了"; } }); }
        l.Add(new PadRow { Title = "怎么打", Note = "冲刺克走位，走位克抗塔，抗塔克冲刺。对面出招前有架势，信几成你自己掂量，段位越高越会骗。挨打攒怒气，满三格开大。输了能开庭，甩成了退分。处到 15 以上的古神才肯替你上", Dim = true }); return l;
    }
    static void Versus(Graphics g, RectangleF b, float d, string me, string it, string tie, int rank, float part)
    {
        using (GraphicsPath p = Sign.Round(b, 10 * d)) { using (LinearGradientBrush q = new LinearGradientBrush(new RectangleF(b.X - 1, b.Y - 1, b.Width + 2, b.Height + 2), Color.FromArgb(52, 84, 150), Color.FromArgb(166, 48, 48), 0f)) g.FillPath(q, p); g.SetClip(p, CombineMode.Intersect); }
        using (Brush q = new SolidBrush(Color.FromArgb(34, 255, 255, 255))) for (int i = 0; i < 7; i++) g.FillPolygon(q, new[] { new PointF(b.X + (i * 100 - 40) * d, b.Bottom), new PointF(b.X + (i * 100 - 10) * d, b.Bottom), new PointF(b.X + (i * 100 + 50) * d, b.Y), new PointF(b.X + (i * 100 + 20) * d, b.Y) });
        float cx = b.X + b.Width / 2, w = b.Width / 2 - 60 * d; Sign.Pic(g, Faces.Get(me, (int)(104 * d)), new RectangleF(b.X + 20 * d, b.Y + 8 * d, w, 100 * d)); Sign.Pic(g, Faces.Get(it, (int)(104 * d)), new RectangleF(b.Right - 20 * d - w, b.Y + 8 * d, w, 100 * d), true);
        Sign.Word(g, "VS", 46 * d, Color.Gold, cx, b.Y + 58 * d, 1, 110 * d, Color.FromArgb(70, 30, 10)); Color edge = Color.FromArgb(40, 24, 30); Sign.Word(g, me, 20 * d, Color.White, b.X + 20 * d + w / 2, b.Y + 122 * d, 1, w, edge); Sign.Word(g, it, 20 * d, Color.White, b.Right - 20 * d - w / 2, b.Y + 122 * d, 1, w, edge); Sign.Word(g, tie, 14 * d, Sign.Cream, cx, b.Y + 98 * d, 1, 110 * d);
        RectangleF t = new RectangleF(b.X + 20 * d, b.Bottom - 32 * d, b.Width - 40 * d, 22 * d); Sign.Fill(g, t, 11 * d, Color.FromArgb(130, 0, 0, 0)); if (part > .05f) Sign.Fill(g, new RectangleF(t.X, t.Y, t.Width * Math.Min(1, part), t.Height), 11 * d, Color.FromArgb(214, 148, 40)); Sign.Word(g, Ranks[rank] + (rank < Ranks.Length - 1 ? "　" + (int)Math.Round(part * 100) + " / 100　下一段：" + Ranks[rank + 1] : ""), 14 * d, Color.White, cx, t.Y + 11.5f * d, 1, t.Width - 20 * d, edge);
    }
    int lostPoints; public bool CanBlame { get { return lostPoints > 0; } }
    // 输了那几分，开庭甩一回锅。甩给谁有几成，看法官心情；自己认了的，法官会感动一下
    public void LostFor(int n) { lostPoints = n; }
    public string Blame(int k)
    {
        if (lostPoints <= 0) return "没有案子"; int lost = lostPoints, p = Num1("擂台分"), dice = rnd.Next(100), back; string say; lostPoints = 0; diary.Add("开庭", Now);
        if (k == 0) { bool ok = dice < 50; back = ok ? Math.Min(lost, 8) : 0; say = ok ? "录像放到零点二五倍速，打野真在刷三狼" : Any(rnd, "法官：这把没有打野。没有打野也不能怪没有打野", "法官：你就是打野"); }
        else if (k == 1) { bool ok = dice < 34; back = ok ? lost : -3; say = ok ? "法官查了，你这身装备是假的，全退" : "法官：装备没问题，是穿它的人缺营养"; }
        else { back = Math.Min(lost, 4); say = "你觉得是你的锅，那就是你的锅。法官感动了"; Feel(3, "认了口锅"); Medal("背锅侠"); }
        memo["擂台分"] = Math.Max(0, p + back).ToString(); memo.Save(); Hear(k == 2 ? "你白银觉得是我的锅，那就是我的锅" : "还有这打野的走位…", "对不对"); return say + (back > 0 ? "，退 " + back + " 分" : back < 0 ? "，再扣 " + -back + " 分" : "，驳回");
    }
    public string[] Audience(string a, string b, int n) { return Corner().Concat(table.Gods.Where(g => bonds.Peek(g.Name).Met > 0).Select(g => g.Name).OrderBy(x => rnd.Next())).Concat(table.Gods.Select(g => g.Name).OrderBy(x => rnd.Next()).Take(n + 3)).Distinct().Where(x => x != a && x != b).Take(n).OrderBy(x => rnd.Next()).ToArray(); }
    // 出招带原声：冲刺、走位隔三差五喊一声，大招必喊
    public void RingVoice(int m, Bout b) { if (b.Over || guestOut.Playing) return; if (m == Bout.Big) Hear(b.Me.Temper == "神经" ? "哈比下" : b.Me.Temper == "粘人" ? "我喜欢你 你喜欢我" : b.Me.Temper == "贪吃" ? "韭菜盒子" : "开大啊！"); else if (b.MyHurt > 0 && rnd.Next(2) == 0) Hear("哇袄", "哎哎哎", "似卧槽他奶他", "哇 (2)", "啊 (4)"); else if (rnd.Next(100) < 35) Hear(m == Bout.Rush ? "冲刺" : m == Bout.Sneak ? "看我的，走位走位走位" : "ao"); }
    string RingBrief() { int w = Lifetime("擂台赢了"), n = Lifetime("擂台输了"); return w + n == 0 ? "" : "\n主人上分打到" + Ranks[Rank] + "段，赢 " + w + " 输 " + n + "，常派" + (memo["擂台上次"] == Quests.Me ? "你自己" : memo["擂台上次"]) + "上。"; }
}
