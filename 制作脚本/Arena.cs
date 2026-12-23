// 说的道理桌宠：擂台。挑一个熟的古神替你上，冲、挡、阴三招互相克。对面出招前有架势，看得出七八成；性格不一样，路数和大招也不一样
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
    public const int Rush = 0, Guard = 1, Sneak = 2, Big = 3, Most = 20; public static readonly string[] Moves = { "冲", "挡", "阴", "大招" };
    public readonly Fighter Me, It; readonly Random rnd; readonly int rank; readonly int[] seen = new int[3]; public int Round; public string Hint = "", Said = ""; public int Next, MyHurt, ItsHurt, MyMove = -1, ItsMove = -1;
    static readonly Dictionary<string, int[]> Habit = new Dictionary<string, int[]> { { "暴躁", new[] { 62, 14, 24 } }, { "稳重", new[] { 20, 58, 22 } }, { "胆小", new[] { 14, 50, 36 } }, { "贪吃", new[] { 30, 20, 50 } }, { "粘人", new[] { 45, 30, 25 } }, { "神经", new[] { 34, 33, 33 } } };
    public static readonly string[][] Poses = { new[] { "它往后退了两步，脚在地上蹭", "它低着头，屁股撅起来了", "它嘴里数着一二三" }, new[] { "它把脸缩成一团", "它站稳了，一动不动", "它举起个锅盖" }, new[] { "它眼睛老往你背后瞟", "它踮着脚往旁边挪", "它冲你笑了一下，笑得很假" }, new[] { "它浑身冒烟", "它在发光，这可不对劲" } };
    public Bout(string me, string myTemper, int extra, string it, string itsTemper, int rank, Random rnd) { this.rnd = rnd; this.rank = rank; Me = Make(me, myTemper, extra); It = Make(it, itsTemper, rank / 3); Think(); }
    static Fighter Make(string n, string t, int extra) { int hp = 9 + extra + (t == "稳重" ? 2 : t == "贪吃" ? 1 : t == "胆小" ? -1 : 0); return new Fighter { Name = n, Temper = t, Hp = hp, Max = hp }; }
    public bool Over { get { return Me.Down || It.Down || Round >= Most; } }
    // 1 我赢　-1 我输　0 平
    public int Won { get { return Me.Hp == It.Hp ? 0 : Me.Hp > It.Hp ? 1 : -1; } }
    public static string BigOf(string temper) { switch (temper) { case "暴躁": return "连环撞：4 点伤，挡住只吃 2 点"; case "贪吃": return "吃一口：回 4 点血"; case "胆小": return "装死：这回合打不着，反手 2 点"; case "粘人": return "抱大腿：1 点伤，下回合它冲不出来，怒气归你"; case "稳重": return "铁脸：2 点伤，再套一层能挡 3 点的壳"; default: return "发癫：0 到 6 点伤，谁也说不准"; } }
    public static string Trait(string temper) { switch (temper) { case "暴躁": return "冲中了多 1 点伤"; case "贪吃": return "血厚一格"; case "胆小": return "两成躲得掉"; case "粘人": return "打平也能蹭到 1 点"; case "稳重": return "血厚两格"; default: return "两成五暴击，翻倍"; } }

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
            s = ""; if (m == Big) { Me.Rage = 0; a = Blast(Me, It, Next, ref tiedIt); s = Me.Name + "放大招，" + Name1(Me.Temper); } if (Next == Big) { It.Rage = 0; b = Blast(It, Me, m, ref tiedMe); s += (s == "" ? "" : "；") + It.Name + "放大招，" + Name1(It.Temper); }
            if (m != Big && m != Guard && !hideIt) { a += 1; s += "，你趁机蹭了它一下"; } if (Next != Big && Next != Guard && !hideMe) b += 1; if (hideMe) b = 0; if (hideIt) a = 0;
        }
        else if (m == Next) { if (m == Guard) { s = "俩人都缩着，对视了三秒"; Me.Rage++; It.Rage++; } else { a = b = 1; s = m == Rush ? "头对头撞一块了，都疼" : "都想绕背，在后面碰上了"; } if (Me.Temper == "粘人") a++; if (It.Temper == "粘人") b++; }
        else if (Beats(Next) == m) { a = Hit(Me, m); s = m == Rush ? "它还没绕过去，让你一头撞飞" : m == Guard ? "它撞在你脸上，弹回去了" : "它光顾着挡前面，后脑勺挨了一下"; if (a == 0) s += "……没打着"; }
        else { b = Hit(It, Next); s = Next == Rush ? "你刚迈出去，它就撞过来了" : Next == Guard ? "你撞它脸上了，跟撞墙一样" : "你挡得挺好，它在你后面"; if (b == 0) s += "……没打着"; }
        if (a > 0 && It.Temper == "胆小" && rnd.Next(5) == 0) { a = 0; s += "。它一缩，躲过去了"; } if (b > 0 && Me.Temper == "胆小" && rnd.Next(5) == 0) { b = 0; s += "。你这边一缩，躲过去了"; }
        a = Soak(It, a); b = Soak(Me, b); It.Hp = Math.Max(0, It.Hp - a); Me.Hp = Math.Max(0, Me.Hp - b); if (a > 0 && Next != Big) It.Rage++; if (b > 0 && m != Big) Me.Rage++; if (a > 0 && m != Big && b == 0) Me.Rage += rnd.Next(2); if (b > 0 && Next != Big && a == 0) It.Rage += rnd.Next(2); Me.Rage = Math.Min(3, Me.Rage); It.Rage = Math.Min(3, It.Rage);
        Me.Tied = tiedMe; It.Tied = tiedIt; if (m < 3) seen[m]++; Me.Last = m < 3 ? m : -1; It.Last = Next < 3 ? Next : -1; MyHurt = b; ItsHurt = a; Said = s; if (!Over) Think(); return true;
    }
    static string Name1(string temper) { switch (temper) { case "暴躁": return "连环撞"; case "贪吃": return "掏出个盒子吃了一口"; case "胆小": return "当场装死"; case "粘人": return "抱住大腿不撒手"; case "稳重": return "脸变成了铁的"; default: return "开始发癫"; } }
    int Hit(Fighter f, int m) { int n = 2 + (f.Temper == "暴躁" && m == Rush ? 1 : 0); return f.Temper == "神经" && rnd.Next(4) == 0 ? n * 2 : n; }
    int Blast(Fighter f, Fighter to, int answer, ref bool tie)
    {
        switch (f.Temper) { case "暴躁": return answer == Guard ? 2 : 4; case "贪吃": f.Hp = Math.Min(f.Max, f.Hp + 4); return 0; case "胆小": return 2; case "粘人": tie = true; to.Rage = 0; return 1; case "稳重": f.Shield = 3; return 2; default: return rnd.Next(7); }
    }
    static int Soak(Fighter f, int n) { int k = Math.Min(f.Shield, n); f.Shield -= k; return n - k; }
}

// 擂台的窗口：上面两个人，中间说发生了什么，下面四个大按钮，键盘 1 2 3 4 也行
class Ring : Form
{
    readonly Pet pet; readonly float d = Layered.dpi; public Bout B; Bitmap mine, its; readonly Font big, mid, small; readonly Timer tick = new Timer { Interval = 30 }; double since = 9; int hover = -1; readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch(); bool ended; public string Result = "";
    public Ring(Pet pet)
    {
        this.pet = pet; Text = "擂台"; try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (ArgumentException) { } StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; ClientSize = new Size((int)(640 * d), (int)(500 * d)); BackColor = Color.FromArgb(46, 32, 60); DoubleBuffered = true; KeyPreview = true;
        big = new Font("Microsoft YaHei UI", 20 * d, FontStyle.Bold, GraphicsUnit.Pixel); mid = new Font("Microsoft YaHei UI", 15 * d, FontStyle.Bold, GraphicsUnit.Pixel); small = new Font("Microsoft YaHei UI", 12.5f * d, GraphicsUnit.Pixel);
        tick.Tick += delegate { since = clock.Elapsed.TotalSeconds; if (since > .75) { tick.Stop(); since = 9; if (B != null && B.Over) End(); } Invalidate(); };
    }
    public void Begin(Bout b) { B = b; ended = false; Result = ""; if (mine != null) mine.Dispose(); if (its != null) its.Dispose(); mine = Pet.Face(b.Me.Name, (int)(150 * d)); its = Pet.Face(b.It.Name, (int)(150 * d)); since = 9; Invalidate(); }
    public bool Pick(int m) { if (B == null || ended || tick.Enabled || !B.Play(m)) return false; if (Layered.Blind) { if (B.Over) End(); return true; } clock.Restart(); since = 0; tick.Start(); Invalidate(); return true; }
    void End() { if (ended) return; ended = true; Result = pet.BoutDone(B); Invalidate(); }
    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); int k = e.KeyCode >= System.Windows.Forms.Keys.D1 && e.KeyCode <= System.Windows.Forms.Keys.D4 ? e.KeyCode - System.Windows.Forms.Keys.D1 : e.KeyCode >= System.Windows.Forms.Keys.NumPad1 && e.KeyCode <= System.Windows.Forms.Keys.NumPad4 ? e.KeyCode - System.Windows.Forms.Keys.NumPad1 : -1; if (k >= 0) Pick(k); else if (e.KeyCode == System.Windows.Forms.Keys.Escape) Close(); else if (e.KeyCode == System.Windows.Forms.Keys.Enter && ended) Again(); }
    void Again() { string no = pet.Fight(null, this); if (no != null) { Result = no; Invalidate(); } }
    RectangleF Btn(int i) { float w = (640 - 24 - 3 * 10) / 4f; return new RectangleF((12 + i * (w + 10)) * d, 392 * d, w * d, 96 * d); }
    RectangleF EndBtn(int i) { return new RectangleF((180 + i * 150) * d, 410 * d, 130 * d, 46 * d); }
    int Hit(Point p) { if (B == null) return -1; if (ended) { for (int i = 0; i < 2; i++) if (EndBtn(i).Contains(p)) return 10 + i; return -1; } for (int i = 0; i < 4; i++) if (Btn(i).Contains(p)) return i; return -1; }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int h = Hit(e.Location); if (h == hover) return; hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); int h = Hit(e.Location); if (h == 10) Again(); else if (h == 11) Close(); else if (h >= 0) Pick(h); }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); if (B == null) return; Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        using (StringFormat c = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) using (Brush floor = new LinearGradientBrush(new RectangleF(0, 230 * d, 640 * d, 90 * d), Color.FromArgb(196, 120, 60), Color.FromArgb(130, 70, 40), 90f)) using (Pen rope = new Pen(Color.FromArgb(230, 60, 60), 4 * d)) using (Pen rope2 = new Pen(Color.White, 3 * d))
        {
            g.FillPolygon(floor, new[] { new PointF(40 * d, 236 * d), new PointF(600 * d, 236 * d), new PointF(640 * d, 318 * d), new PointF(0, 318 * d) }); g.DrawLine(rope, 0, 150 * d, 640 * d, 150 * d); g.DrawLine(rope2, 0, 190 * d, 640 * d, 190 * d);
            g.DrawString(pet.RankLine(), small, Brushes.Gold, new RectangleF(0, 4 * d, 640 * d, 22 * d), c); Side(g, B.Me, 14, false); Side(g, B.It, 346, true);
            // 0–0.35 秒冲过去，0.35–0.75 退回来；挨打的往后仰
            double p = since > .75 ? 0 : since < .3 ? since / .3 : 1 - (since - .3) / .45, shake = since > .3 && since < .75 ? Math.Sin(since * 60) * 6 * (1 - (since - .3) / .45) : 0; bool hitIt = B.ItsHurt > 0, hitMe = B.MyHurt > 0;
            Body(g, mine, 170 + (B.MyMove == Bout.Guard ? 12 : 90) * p + (hitMe ? shake : 0), B.Me.Down && since > .75, false); Body(g, its, 470 - (B.ItsMove == Bout.Guard ? 12 : 90) * p + (hitIt ? shake : 0), B.It.Down && since > .75, true);
            if (since > .28 && since < .75) { if (hitIt) g.DrawString("-" + B.ItsHurt, big, Brushes.Gold, new RectangleF(400 * d, (float)(110 - since * 40) * d, 140 * d, 40 * d), c); if (hitMe) g.DrawString("-" + B.MyHurt, big, Brushes.Tomato, new RectangleF(100 * d, (float)(110 - since * 40) * d, 140 * d, 40 * d), c); }
            using (Brush box = new SolidBrush(Color.FromArgb(250, 246, 232))) { RectangleF r = new RectangleF(12 * d, 326 * d, 616 * d, 56 * d); g.FillRectangle(box, r); string top = B.Said == "" ? B.Me.Name + "对" + B.It.Name + "，开打" : (B.MyMove >= 0 ? "你出" + Bout.Moves[B.MyMove] + "，它出" + Bout.Moves[B.ItsMove] + "。" : "") + B.Said; g.DrawString(top, small, Brushes.Black, new RectangleF(r.X, r.Y + 3 * d, r.Width, 25 * d), c); g.DrawString(ended ? Result : B.Hint, mid, ended ? Brushes.SaddleBrown : Brushes.Firebrick, new RectangleF(r.X, r.Y + 27 * d, r.Width, 26 * d), c); }
            if (ended) { string[] w = { "再打一场", "下台" }; for (int i = 0; i < 2; i++) using (Brush b = new SolidBrush(hover == 10 + i ? Color.FromArgb(255, 206, 70) : Color.FromArgb(255, 228, 140))) { g.FillRectangle(b, EndBtn(i)); g.DrawString(w[i], mid, Brushes.Black, EndBtn(i), c); } return; }
            string[] tip = { "克阴，怕挡", "克冲，怕阴", "克挡，怕冲", B.Me.Rage >= 3 ? Bout.BigOf(B.Me.Temper) : "怒气 " + B.Me.Rage + " / 3" }; for (int i = 0; i < 4; i++) { bool can = B.Can(i); RectangleF b = Btn(i); using (Brush q = new SolidBrush(!can ? Color.FromArgb(110, 100, 116) : i == hover ? Color.FromArgb(255, 206, 70) : i == 3 ? Color.FromArgb(255, 150, 110) : Color.FromArgb(255, 236, 190))) g.FillRectangle(q, b); Brush ink = can ? Brushes.Black : Brushes.Silver; g.DrawString((i + 1) + "  " + Bout.Moves[i], big, ink, new RectangleF(b.X, b.Y + 6 * d, b.Width, 34 * d), c); g.DrawString(i == 0 && B.Me.Tied ? "被抱住了，冲不出去" : tip[i], small, ink, new RectangleF(b.X + 4 * d, b.Y + 40 * d, b.Width - 8 * d, 52 * d), c); }
        }
    }
    void Side(Graphics g, Fighter f, float x, bool right)
    {
        RectangleF name = new RectangleF(x * d, 26 * d, 280 * d, 24 * d); using (StringFormat s = new StringFormat { Alignment = right ? StringAlignment.Far : StringAlignment.Near }) { g.DrawString(f.Name, mid, Brushes.White, name, s); g.DrawString(f.Temper + "，" + Bout.Trait(f.Temper), small, Brushes.Silver, new RectangleF(x * d, 77 * d, 280 * d, 20 * d), s); }
        float cell = Math.Min(20, 280f / Math.Max(f.Max, 1)); for (int i = 0; i < f.Max; i++) { float cx = right ? x + 280 - (i + 1) * cell : x + i * cell; using (Brush b = new SolidBrush(i < f.Hp ? f.Hp * 3 <= f.Max ? Color.OrangeRed : Color.FromArgb(90, 210, 90) : Color.FromArgb(90, 76, 100))) g.FillRectangle(b, cx * d, 50 * d, (cell - 2) * d, 12 * d); if (i < f.Shield) using (Pen p = new Pen(Color.LightSkyBlue, 2 * d)) g.DrawRectangle(p, cx * d, 50 * d, (cell - 2) * d, 12 * d); }
        for (int i = 0; i < 3; i++) { float cx = right ? x + 280 - (i + 1) * 16 : x + i * 16; using (Brush b = new SolidBrush(i < f.Rage ? Color.Orange : Color.FromArgb(90, 76, 100))) g.FillEllipse(b, cx * d, 64 * d, 8 * d, 8 * d); }
    }
    void Body(Graphics g, Bitmap b, double x, bool fell, bool flip)
    {
        if (b == null) return; GraphicsState s = g.Save(); g.TranslateTransform((float)x * d, 290 * d); if (fell) g.RotateTransform(flip ? 90 : -90); using (Brush sh = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) if (!fell) g.FillEllipse(sh, -60 * d, -10 * d, 120 * d, 20 * d); if (flip) g.ScaleTransform(-1, 1); g.DrawImage(b, fell ? -b.Width / 2f + 40 * d : -b.Width / 2f, -b.Height, b.Width, b.Height); g.Restore(s);
    }
    protected override void OnFormClosed(FormClosedEventArgs e) { if (B != null && !ended && B.Round > 0) pet.BoutLeft(B); tick.Dispose(); if (mine != null) mine.Dispose(); if (its != null) its.Dispose(); big.Dispose(); mid.Dispose(); small.Dispose(); base.OnFormClosed(e); }
}

partial class Pet
{
    public static readonly string[] Ranks = { "街边", "村口", "镇上", "县里", "市里", "省里", "国家队", "白银局", "王者局", "古神局" }; public const int DayBouts = 5; Ring ring; public Ring RingWindow { get { return ring; } } public Random TestDice;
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
        if (ring != null && !ring.IsDisposed && ring.B != null && ring.B.Round > 0 && !ring.B.Over) { if (!Blind) ring.Activate(); return "台上这场还没打完"; }   // 快输了也不能重开
        if (who != null) { if (!Corner().Contains(who)) return "跟" + who + "还没熟到替你挨打"; champion = who; } string me = Champion; if (on != null) NewRival(); string it = Rival; int spice = Num1("辣劲"), extra = spice + (me != Quests.Me && bonds.Peek(me).Love >= Bro ? 1 : 0); memo["擂台上次"] = me; memo.Save();
        Bout b = new Bout(me, me == Quests.Me ? "神经" : TemperOf1(me), extra, it, TemperOf1(it), Rank, TestDice ?? rnd); if (ring == null || ring.IsDisposed) { ring = new Ring(this) { TopMost = set.Top }; ring.FormClosed += delegate { ring = null; }; } ring.Begin(b); if (!Blind) { ring.Show(); ring.Activate(); } return null;
    }
    // 打完了。返回写在台上的那句
    public string BoutDone(Bout b)
    {
        int won = b.Won, left = BoutsLeft, was = Rank, p = Num1("擂台分"); string me = b.Me.Name, it = b.It.Name, note; memo["辣劲"] = null; diary.Add(won > 0 ? "擂台赢了" : won < 0 ? "擂台输了" : "擂台打平", Now); if (left > 0) memo["擂台今天"] = Memo.Day(Today()) + " " + (DayBouts - left + 1);
        if (won > 0)
        {
            int run = Num1("擂台连胜") + 1; memo["擂台连胜"] = run.ToString(); if (left > 0) { int kind = rnd.Next(4), pay = 8 + was * 3; memo["擂台分"] = (p + 25 + Math.Min(15, run * 3)).ToString(); Pocket(kind, pay); note = "赢了！" + pay + " 个" + Purse.Names[kind] + "到手"; } else note = "赢了！今天的分打满了，这场算切磋"; if (run >= 5) Medal("五连胜"); if (b.Me.Hp == b.Me.Max) Medal("一下没挨"); if (b.Me.Hp == 1) Medal("丝血反杀");
            if (me != Quests.Me) { Love(me, 4); Past(me, "替主人上擂台赢了" + it); }
        }
        else if (won < 0) { memo["擂台连胜"] = null; if (left > 0) memo["擂台分"] = Math.Max(was < 3 ? was * 100 : 0, p - 12).ToString(); note = me + "趴下了，下回" + (b.It.Temper == "神经" ? "别信它的架势" : "多看看它的架势"); if (me != Quests.Me) { Love(me, 1); Past(me, "替主人上擂台，输给了" + it); } }
        else note = "打了 " + b.Round + " 个回合，谁也不服谁";
        if (me != Quests.Me) { Between(me, it, won == 0 ? 6 : -5, null); bonds.Save(); } Love(it, won > 0 ? -2 : 1); int now = Rank; if (now > was) { note += "，升到" + Ranks[now] + "了！"; Post("升段", me, Ranks[now]); if (now >= 5) Medal("打出省"); if (now == Ranks.Length - 1) Medal("古神局"); } else Post(won > 0 ? "擂台赢了" : "擂台输了", me, it); memo.Save(); rival = null;
        After(.6, () => { if (!Idle || Sulking || asleep || voice.Out.Playing) return; Feel(won > 0 ? 5 : -2, won > 0 ? "擂台赢了" : "擂台输了"); bubble.Say(won > 0 ? now > was ? "升了升了，我就说能行" : me == Quests.Me ? "看见没，脸大就是优势" : me + "可以啊，回头给它加个盒子" : won < 0 ? me == Quests.Me ? "我那是让着它，它还小" : "没事，" + me + "抗揍" : "平手，下回再说", Now, 3, false); Act(won > 0 ? "跳" : "抖", true); }); return note;
    }
    public void BoutLeft(Bout b) { while (!b.Over) b.Me.Hp = 0; BoutDone(b); }   // 打一半关窗口：算认输，不然输了就关没意思

    List<PadRow> RingRows()
    {
        List<PadRow> l = new List<PadRow>(); string me = Champion, it = Rival; int spice = Num1("辣劲"); string end = memo["擂台上季"]; l.Add(new PadRow { Title = "现在在" + Ranks[Rank], Note = RankLine() + (end == null ? "" : "\n上一季打到" + end.Split(' ')[0] + "，发了 " + end.Split(' ').Last() + " 个道理头") + (spice > 0 ? "\n吃了辣的，下一场多 " + spice + " 格血" : ""), Bar = Rank == Ranks.Length - 1 ? 1 : Num1("擂台分") % 100 / 100.0 });
        l.Add(new PadRow { Title = me + " 对 " + it, Note = it + "是" + TemperOf1(it) + "的，" + Bout.Trait(TemperOf1(it)) + "。它俩" + (me == Quests.Me ? "头一回碰" : Link(me, it) == "冤家" ? "本来就是冤家" : "交情 " + TieOf(me, it)), Button = "开打", Do = () => Fight(me) ?? "上台了" }); l.Add(new PadRow { Title = "不想打它", Dim = true, Button = "换对手", Do = () => { NewRival(); return "换成" + Rival + "了"; } });
        l.Add(Head1("谁替你上")); foreach (string n0 in Corner()) { string n = n0, t = n == Quests.Me ? "神经" : TemperOf1(n); l.Add(new PadRow { Title = n, Note = t + "：" + Bout.Trait(t) + "。大招 " + Bout.BigOf(t), Right = n == me ? "就它了" : "", Button = n == me ? null : "派它上", Do = n == me ? (Func<string>)null : () => { champion = n; rival = null; return n + "热身去了"; } }); }
        l.Add(new PadRow { Title = "怎么打", Note = "冲克阴，阴克挡，挡克冲。对面出招前有架势，信几成你自己掂量，段位越高越会骗。挨打攒怒气，满三格放大招。处到 15 以上的古神才肯替你上", Dim = true }); return l;
    }
    string RingBrief() { int w = Lifetime("擂台赢了"), n = Lifetime("擂台输了"); return w + n == 0 ? "" : "\n主人在擂台打到" + Ranks[Rank] + "，赢 " + w + " 输 " + n + "，常派" + (memo["擂台上次"] == Quests.Me ? "你自己" : memo["擂台上次"]) + "上场。"; }
}
