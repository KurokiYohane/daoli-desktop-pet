// 说的道理桌宠：ottomania。四条道的下落式音游，谱子是拿「表演才艺midi」里的真曲子现扒的：主旋律哇袄，伴奏嘟乐器，原曲不使用；落下来的是古神的头，原图也不使用。
// 你来打，挑一个熟的古神坐旁边帮忙，对面也坐一个跟你比达成率。输了能补档：同一张谱再打一遍，打赢了分就还你
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

// 弹幕和热评：「打歌弹幕.txt」
static class Shout
{
    static Dictionary<string, List<string>> all = new Dictionary<string, List<string>>(); static DateTime stamp;
    public static Dictionary<string, List<string>> All
    {
        get
        {
            try
            {
                string f = System.IO.Path.Combine(Program.Dir, "打歌弹幕.txt"); if (!System.IO.File.Exists(f)) return all; DateTime t = System.IO.File.GetLastWriteTimeUtc(f); if (t == stamp) return all; stamp = t; Dictionary<string, List<string>> r = new Dictionary<string, List<string>>(); List<string> now = null;
                foreach (string raw in System.IO.File.ReadAllLines(f)) { string s = raw.Trim('\uFEFF', ' ', '\t'); if (s == "" || s[0] == '#') continue; if (s[0] == '[' && s.EndsWith("]")) { string k = s.Trim('[', ']'); if (!r.TryGetValue(k, out now)) r[k] = now = new List<string>(); } else if (now != null) now.Add(s); } all = r;
            }
            catch (System.IO.IOException) { }
            catch (UnauthorizedAccessException) { } return all;
        }
    }
    public static string Say(string when, Track4 b, Random r) { List<string> l; return All.TryGetValue(when, out l) && l.Count > 0 ? l[r.Next(l.Count)].Replace("{谁}", b.Me).Replace("{歌}", b.Title).Replace("{连}", b.Combo.ToString()) : null; }
}

class Beat { public double At, End; public int Lane, Judge = -1; public bool Held; public double Miss; }   // Judge：-1 还没到　0 道理　1 好汉　2 牛魔　3 哈比下（漏了）　Miss：自动打的时候偏多少秒

// 一首的账，不管画面，自测也用它
class Track4
{
    public static readonly string[] Words = { "道理", "好汉", "牛魔", "哈比下" }, Levels = { "绿谱", "黄谱", "红谱", "紫谱", "白谱" }; static readonly double[] Pay = { 1, .7, .35, 0 }; public const double W0 = .055, W1 = .105, W2 = .16;
    public string Me, It, MyTemper, ItsTemper, Title = ""; public int Rank, Combo, Best, Shield, LastJudge = -1, LastLane; public double Len, Tail, LastAt = -9, JumpAt = -9; public List<Beat> Notes = new List<Beat>(); public readonly int[] Count = new int[4]; public bool Over, Auto, Again; public short[] Pcm; public double Offset;
    readonly Random rnd; double got, foe, skill; int foeAt; readonly bool[] down = new bool[4];
    public Track4(string me, string mine, int spice, string it, string its, int rank, Random r) { Me = me; MyTemper = mine; It = it; ItsTemper = its; Rank = rank; rnd = r; Shield = spice + (mine == "贪吃" ? 2 : 0); skill = .50 + rank * .046 + (r.NextDouble() - .5) * (its == "神经" ? .24 : its == "稳重" ? .02 : .09) + (its == "胆小" ? -.03 : its == "暴躁" ? .015 : 0); }
    double Wide { get { return MyTemper == "胆小" ? 1.25 : 1; } }
    public double Rate { get { return Notes.Count == 0 ? 0 : 95 * got / Notes.Count + 5.0 * Best / Notes.Count; } }
    public double Foe { get { return Notes.Count == 0 ? 0 : 100 * foe / Notes.Count; } }
    public int Won { get { double k = Rate - Foe; return k > .3 ? 1 : k < -.3 ? -1 : 0; } }
    public bool Full { get { return Count[3] == 0 && Notes.Count > 0; } }
    public string Level { get { return Levels[Math.Min(4, Rank / 2)]; } }
    public static string Grade(double r) { return r >= 97 ? "SSS　鸟加了" : r >= 93 ? "SS　神中神" : r >= 87 ? "S　天才" : r >= 75 ? "A　爽，太爽" : r >= 60 ? "B　拍子没对准" : "C　答辩"; }
    public static string Help(string temper) { switch (temper) { case "暴躁": return "三十连以后红温，好汉按九成算"; case "贪吃": return "漏两个，缺的营养这块它给你补"; case "胆小": return "判定放宽，手抖也不怕"; case "粘人": return "长条松早了，它替你按着"; case "稳重": return "断了连击只掉一半"; default: return "打歪了有一成半变成道理，它也解释不了"; } }
    // 把一段曲子扒成谱。音往上走手就往右走，太密的省掉；段位高了，伴奏的重音也要按
    public void Chart(Piece p)
    {
        Title = p.Title; Len = p.Len; Pcm = p.Pcm; Tail = p.Full * .8; double gap = .40 - Rank * .031, last = -9, pitch = -1; int lane = 1; Notes.Clear(); double[][] a = p.Notes.Where(n => n[0] < p.Full + .5).ToArray();
        for (int i = 0; i < a.Length; i++)
        {
            double t = a[i][0]; if (t - last < (t > Tail ? gap * .78 : gap) - .012) continue; double k = a[i][1]; if (pitch >= 0) { int step = k == pitch ? 0 : (Math.Abs(k - pitch) >= 5 ? 2 : 1) * Math.Sign(k - pitch); if (step == 0 && t - last < .2) step = i % 2 == 0 ? 1 : -1; lane += step; if (lane > 3) lane = 6 - lane; if (lane < 0) lane = -lane; } pitch = k; last = t;
            double next = i + 1 < a.Length ? a[i + 1][0] : p.Full; Beat b = new Beat { At = t, Lane = Math.Max(0, Math.Min(3, lane)) }; if (next - t > .62) b.End = t + Math.Min(1.6, (next - t) * .72); Notes.Add(b);
        }
        if (Rank >= 3)
        {
            List<Beat> more = new List<Beat>(); double low = -9, every = 1.5 - Rank * .12; foreach (double[] n in p.Low.Where(n => n[0] < p.Full).OrderBy(n => n[0]))
            {
                if (n[0] - low < every || Notes.Count == 0) continue; Beat near = Notes[0]; foreach (Beat x in Notes) if (Math.Abs(x.At - n[0]) < Math.Abs(near.At - n[0])) near = x; double off = Math.Abs(near.At - n[0]); if (off > .03 && off < gap * .8) continue;
                int l = off <= .03 ? (near.Lane + 2) % 4 : near.Lane <= 1 ? 3 : 0; if (Notes.Concat(more).Any(x => x.Lane == l && n[0] > x.At - .2 && n[0] < Math.Max(x.At, x.End) + .2)) continue; low = n[0]; more.Add(new Beat { At = off <= .03 ? near.At : n[0], Lane = l });
            }
            Notes.AddRange(more);
        }
        Notes = Notes.OrderBy(b => b.At).ThenBy(b => b.Lane).ToList(); foreach (Beat b in Notes) b.Miss = (rnd.NextDouble() + rnd.NextDouble() - 1) * (.26 - Rank * .016);
    }
    public Track4 Redo() { Track4 m = new Track4(Me, MyTemper, 0, It, ItsTemper, Rank, rnd) { Title = Title, Len = Len, Tail = Tail, Pcm = Pcm, Again = true, Offset = Offset }; m.skill = skill; m.Notes = Notes.Select(b => new Beat { At = b.At, End = b.End, Lane = b.Lane, Miss = b.Miss }).ToList(); return m; }
    void Mark(Beat b, int j, double t)
    {
        if (j == 3 && Shield > 0) { Shield--; j = 2; } if (j > 0 && j < 3 && MyTemper == "神经" && rnd.Next(100) < 15) j = 0; b.Judge = j; Count[j]++; got += j == 1 && MyTemper == "暴躁" && Combo >= 30 ? .9 : Pay[j]; if (j == 3) Combo = MyTemper == "稳重" ? Combo / 2 : 0; else { Combo++; Best = Math.Max(Best, Combo); if (Combo % 50 == 0) JumpAt = t; } LastJudge = j; LastLane = b.Lane; LastAt = t;
    }
    public bool Press(int lane, double t)
    {
        if (Over || lane < 0 || lane > 3 || down[lane]) return false; down[lane] = true; t -= Offset; Beat b = Notes.FirstOrDefault(x => x.Judge < 0 && x.Lane == lane && Math.Abs(t - x.At) <= W2 * Wide); if (b == null) return false; double off = Math.Abs(t - b.At) / Wide; Mark(b, off <= W0 ? 0 : off <= W1 ? 1 : 2, t); b.Held = b.End > 0; return true;
    }
    public void Release(int lane, double t)
    {
        if (lane < 0 || lane > 3 || !down[lane]) return; down[lane] = false; t -= Offset;
        foreach (Beat b in Notes.Where(x => x.Held && x.Lane == lane)) { b.Held = false; if (t > b.End - .16 || MyTemper == "粘人") continue; if (b.Judge < 2) { got += Pay[2] - Pay[b.Judge]; Count[b.Judge]--; Count[2]++; b.Judge = 2; } Combo = MyTemper == "稳重" ? Combo / 2 : 0; LastJudge = 2; LastLane = lane; LastAt = t; }
    }
    public bool Down(int lane) { return down[lane]; }
    public void Step(double t0)
    {
        if (Over) return; double t = t0 - Offset;
        if (Auto)
        {
            foreach (Beat b in Notes) { if (b.At > t + .3) break; if (b.Judge >= 0 || t < b.At + b.Miss || Math.Abs(b.Miss) > W2 * Wide) continue; down[b.Lane] = false; Press(b.Lane, b.At + b.Miss + Offset); down[b.Lane] = b.Held; }
            for (int i = 0; i < 4; i++) if (down[i] && !Notes.Any(x => x.Held && x.Lane == i && t < x.End)) Release(i, t0);
        }
        foreach (Beat b in Notes) { if (b.At > t) break; if (b.Judge < 0 && t > b.At + W2 * Wide) Mark(b, 3, t); if (b.Held && t >= b.End) b.Held = false; }
        while (foeAt < Notes.Count && t >= Notes[foeAt].At + .1) { foeAt++; foe += Math.Max(0, Math.Min(1, skill + (rnd.NextDouble() - .5) * .5)); }
        if (t > Len) { foreach (Beat b in Notes.Where(x => x.Judge < 0)) Mark(b, 3, t); while (foeAt < Notes.Count) { foeAt++; foe += Math.Min(1, skill); } Over = true; }
    }
    public void Quit() { Step(Len + Offset + 9); if (Won >= 0) { got = 0; Best = 0; } }   // 打一半走人算输
}

// 打歌的窗口。平时一帧不画，开打了才动；底图画好一张存着，每帧只贴头和字
class Mania : Form
{
    readonly Pet pet; readonly float d = Layered.dpi; public Track4 B; readonly Font mid, small; readonly Timer tick = new Timer { Interval = 15 }; readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch(); readonly Speaker tune = new Speaker(); const double Lead = 2.2, Drop = 1.15; double now; bool ended, loading, live; int hover = -1, faces = -1, beat8, mouse = -1; public string Result = ""; Bitmap stage, turned; string turnedOf; public readonly double[] Flash = { -9, -9, -9, -9 }; string[] crowd = new string[0];
    static readonly string[] Heads = { "说的道理", "栗子", "洋葱头", "哇袄鹅窝" }, Letters = { "D", "F", "J", "K" }; static readonly Color[] Tint = { Color.FromArgb(96, 196, 120), Color.FromArgb(250, 190, 74), Color.FromArgb(214, 120, 214), Color.FromArgb(240, 92, 74) }, Ink4 = { Color.FromArgb(255, 220, 90), Color.FromArgb(120, 226, 140), Color.FromArgb(130, 190, 250), Color.FromArgb(200, 200, 210) };
    const double Bye = .85; const int W = 640, H = 600, L0 = 176, LW = 72, Line = 500; int NoteBox { get { return (int)(62 * d); } } int BigBox { get { return (int)(128 * d); } }
    public Mania(Pet pet)
    {
        this.pet = pet; Text = "ottomania"; try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (ArgumentException) { } StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; ClientSize = new Size((int)(W * d), (int)(H * d)); BackColor = Color.FromArgb(24, 22, 40); DoubleBuffered = true; KeyPreview = true;
        mid = new Font("Microsoft YaHei UI", 15 * d, FontStyle.Bold, GraphicsUnit.Pixel); small = new Font("Microsoft YaHei UI", 12.5f * d, GraphicsUnit.Pixel); tick.Tick += delegate { Beat1(); };
    }
    public bool Busy { get { return loading || live && !ended; } }
    public void Load1(Track4 m, Func<Piece> song)
    {
        B = m; ended = live = false; loading = true; Result = ""; now = 0; crowd = pet.Audience(m.Me, m.It, 6); tune.Stop(); tick.Interval = 120; tick.Start(); Invalidate(); if (m.Notes.Count > 0) { loading = false; Go(); return; }
        if (Layered.Blind) { Ready(m, song()); return; } Task.Run(song).ContinueWith(k => { if (!IsDisposed && B == m) Ready(m, k.IsFaulted ? null : k.Result); }, TaskScheduler.FromCurrentSynchronizationContext());
    }
    void Ready(Track4 m, Piece p) { loading = false; if (p == null || p.Notes.Count == 0) { ended = true; tick.Stop(); Result = "一首曲子都没找着，往「表演才艺midi」里放几个 .mid"; Invalidate(); return; } m.Chart(p); Go(); }
    void Go()
    {
        live = synced = true; shift = 0; flies.Clear(); flyAt = -9; hadCombo = hadMiss = 0; begun = tailed = false; for (int i = 0; i < 4; i++) Flash[i] = -9; B.Offset = pet.Delay; tick.Interval = 15; if (!Layered.Blind && B.Pcm != null) { int skip = (int)(Lead * 44100); short[] all = new short[skip + B.Pcm.Length]; Array.Copy(B.Pcm, 0, all, skip, B.Pcm.Length); synced = false; tune.Play(all, pet.SongVol); } clock.Restart(); now = -Lead; tick.Start(); Invalidate();
    }
    // 声卡开起来要一会儿：等它真出声了才开始落，前两秒空拍里对准，省得头和声音错开
    bool synced; double shift; double T { get { return (synced ? clock.Elapsed.TotalSeconds + shift : 0) - Lead; } }
    void Sync() { if (Layered.Blind || B.Pcm == null) return; int at = tune.Position; if (!synced) { if (at == 0 && tune.Playing && clock.Elapsed.TotalSeconds < 5) return; synced = true; clock.Restart(); shift = at / 44100.0; } else if (now < -.3 && at > 0) shift += (at / 44100.0 - clock.Elapsed.TotalSeconds - shift) * .25; }
    void Beat1()
    {
        if (faces != Faces.Made) { faces = Faces.Made; Invalidate(); } if (!live) { if (loading) Invalidate(); return; } if (ended) { Invalidate(); if (!Faces.Busy && clock.Elapsed.TotalSeconds - endAt > Bye) tick.Stop(); return; }
        Sync(); now = T; B.Step(now); Chat1(); if (B.Over) { End(); return; } if ((int)(now * 8) != beat8) { beat8 = (int)(now * 8); Invalidate(); } else Invalidate(new Rectangle((int)((L0 - 4) * d), 0, (int)((LW * 4 + 8) * d), (int)(530 * d)));
    }
    void End() { if (ended) return; ended = true; endAt = clock.Elapsed.TotalSeconds; tick.Interval = 30; Result = pet.MatchDone(B); string hot = Shout.Say(B.Full || B.Rate >= 97 ? "热评：满" : B.Won > 0 ? "热评：赢" : B.Won < 0 ? "热评：输" : "热评：平", B, dice); if (hot != null) Result += "\n热评：" + hot; Invalidate(); }
    // 弹幕：看你打成什么样说什么话。只在四条道的上头飘，不挡判定线。空格关掉
    class Fly { public string Text; public double At; public int Row; public Color Ink; } readonly List<Fly> flies = new List<Fly>(); readonly Random dice = new Random(); double flyAt, endAt; int hadCombo, hadMiss; bool begun, tailed;
    void Chat1()
    {
        string k = null; if (!begun && now > -1.6) { begun = true; k = "开头"; } else if (!tailed && now >= B.Tail) { tailed = true; k = "尾杀"; } else if (now < flyAt) { hadCombo = B.Combo; hadMiss = B.Count[3]; return; } else if (B.Count[3] > hadMiss) k = "漏了"; else if (B.Combo / 10 > hadCombo / 10) k = B.Combo >= 50 ? "飞起来了" : "连上了"; else if (now < 3 && now > 0) k = "开头"; else return;
        hadCombo = B.Combo; hadMiss = B.Count[3]; flyAt = now + (k == "尾杀" ? .5 : k == "漏了" ? 1.6 : .9); if (!pet.Flies) return; string s = Shout.Say(k, B, dice); if (s == null || flies.Any(f => f.Text == s)) return; int row = Enumerable.Range(0, 4).OrderBy(r => flies.Where(f => f.Row == r).Select(f => f.At).DefaultIfEmpty(-9).Max()).First(); flies.Add(new Fly { Text = s, At = now, Row = row, Ink = k == "漏了" ? Color.FromArgb(190, 200, 215, 240) : k == "连上了" || k == "开头" ? Color.FromArgb(225, 255, 255, 255) : Color.FromArgb(240, 255, 214, 90) });
    }
    void Flying(Graphics g)
    {
        flies.RemoveAll(f => now - f.At > 3.4); if (flies.Count == 0) return; g.SetClip(new RectangleF(L0 * d, 0, LW * 4 * d, Line * d)); using (Brush dark = new SolidBrush(Color.FromArgb(150, 10, 8, 24))) foreach (Fly f in flies) { float w = g.MeasureString(f.Text, mid).Width, x = (float)((L0 + LW * 4) * d - (now - f.At) / 3.4 * (LW * 4 * d + w)), y = (12 + f.Row * 25) * d; g.DrawString(f.Text, mid, dark, x + 1.4f * d, y + 1.4f * d); using (Brush b = new SolidBrush(f.Ink)) g.DrawString(f.Text, mid, b, x, y); } g.ResetClip();
    }
    public void RunOut() { if (B == null || ended) return; for (double t = -Lead; !B.Over && t < 999; t += .01) B.Step(t); End(); }   // 自测用：一口气打完
    void Hit(int lane) { if (!live || ended || B.Auto) return; double t = T; B.Press(lane, t); Flash[lane] = t; }
    void Up(int lane) { if (live && !ended && !B.Auto) B.Release(lane, T); }
    static int LaneOf(System.Windows.Forms.Keys k) { switch (k) { case System.Windows.Forms.Keys.D: case System.Windows.Forms.Keys.D1: case System.Windows.Forms.Keys.Left: return 0; case System.Windows.Forms.Keys.F: case System.Windows.Forms.Keys.D2: case System.Windows.Forms.Keys.Down: return 1; case System.Windows.Forms.Keys.J: case System.Windows.Forms.Keys.D3: case System.Windows.Forms.Keys.Up: return 2; case System.Windows.Forms.Keys.K: case System.Windows.Forms.Keys.D4: case System.Windows.Forms.Keys.Right: return 3; default: return -1; } }
    protected override bool ProcessCmdKey(ref System.Windows.Forms.Message msg, System.Windows.Forms.Keys k) { if (LaneOf(k) >= 0 && msg.Msg == 0x100) { if (((long)msg.LParam & 0x40000000L) == 0) Hit(LaneOf(k)); return true; } return base.ProcessCmdKey(ref msg, k); }
    protected override void OnKeyUp(KeyEventArgs e) { base.OnKeyUp(e); Up(LaneOf(e.KeyCode)); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e); if (e.KeyCode == System.Windows.Forms.Keys.Escape) Close(); else if (e.KeyCode == System.Windows.Forms.Keys.Enter && ended) Press4(0); else if (e.KeyCode == System.Windows.Forms.Keys.Space) { pet.Flies = !pet.Flies; flies.Clear(); } else if (e.KeyCode == System.Windows.Forms.Keys.OemMinus || e.KeyCode == System.Windows.Forms.Keys.Oemplus) { pet.Delay += e.KeyCode == System.Windows.Forms.Keys.Oemplus ? .01 : -.01; if (B != null) B.Offset = pet.Delay; Invalidate(); }
    }
    protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); for (int i = 0; i < 4; i++) Up(i); }
    string[] Ends { get { return pet.CanRedo && !B.Auto ? new[] { "补档重打", "换一首", "收摊" } : new[] { "再来一首", "收摊" }; } }
    RectangleF EndBtn(int i) { int n = Ends.Length; float w = 150, all = n * w + (n - 1) * 14; return new RectangleF((W / 2 - all / 2 + i * (w + 14)) * d, 536 * d, w * d, 46 * d); }
    void Press4(int i) { string s = Ends[i], no; if (s == "收摊") { Close(); return; } no = s == "补档重打" ? pet.Redo() : pet.Fight(null, B.Auto, true); if (no != null) { Result = no; Invalidate(); } }
    int Over1(Point p) { if (!ended || B == null) return -1; for (int i = 0; i < Ends.Length; i++) if (EndBtn(i).Contains(p)) return i; return -1; }
    int LaneAt(Point p) { float x = p.X / d - L0; return x < 0 || x >= LW * 4 ? -1 : (int)(x / LW); }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int h = Over1(e.Location); if (h == hover) return; hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(new Rectangle(0, (int)(526 * d), ClientSize.Width, ClientSize.Height)); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); int h = Over1(e.Location); if (h >= 0) Press4(h); else if (LaneAt(e.Location) >= 0) Hit(mouse = LaneAt(e.Location)); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (mouse >= 0) Up(mouse); mouse = -1; }
    // 底图：两边是坐人的地方，中间四条道
    Bitmap Stage()
    {
        if (stage != null) return stage; stage = new Bitmap(ClientSize.Width, ClientSize.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); using (Graphics g = Graphics.FromImage(stage))
        {
            Sign.Smooth(g); g.ScaleTransform(d, d); Sign.Fade(g, Color.FromArgb(44, 32, 74), Color.FromArgb(18, 18, 34), new RectangleF(0, 0, W, H)); using (System.Drawing.Pen q = new System.Drawing.Pen(Color.FromArgb(46, 190, 130, 255), 1.4f)) { for (int i = 0; i < 9; i++) { float y = 380 + i * i * 3.4f; g.DrawLine(q, 0, y, W, y); } for (int i = -8; i <= 8; i++) g.DrawLine(q, W / 2 + i * 34, 380, W / 2 + i * 110, H); }
            using (Brush b = new SolidBrush(Color.FromArgb(200, 12, 12, 24))) g.FillRectangle(b, L0 - 5, 0, LW * 4 + 10, H); for (int i = 0; i < 4; i++) { RectangleF r = new RectangleF(L0 + i * LW, 0, LW, Line); Sign.Fade(g, Color.FromArgb(0, Tint[i]), Color.FromArgb(46, Tint[i]), r); using (System.Drawing.Pen q = new System.Drawing.Pen(Color.FromArgb(60, 255, 255, 255))) g.DrawLine(q, r.X, 0, r.X, H); }
            using (Brush b = new SolidBrush(Sign.Crust)) { g.FillRectangle(b, L0 - 7, 0, 3, H); g.FillRectangle(b, L0 + LW * 4 + 4, 0, 3, H); } for (int i = 0; i < 4; i++) using (System.Drawing.Pen q = new System.Drawing.Pen(Color.FromArgb(230, Tint[i]), 3)) g.DrawEllipse(q, L0 + i * LW + 5, Line - 31, LW - 10, 62); Sign.Fade(g, Color.FromArgb(0, 255, 230, 160), Color.FromArgb(90, 255, 230, 160), new RectangleF(L0 - 4, Line - 26, LW * 4 + 8, 26));
            for (int i = 0; i < 4; i++) Sign.Word(g, Letters[i], 22, Color.FromArgb(210, Tint[i]), L0 + i * LW + LW / 2f, 556, 1);
        }
        return stage;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); if (B == null) return; Graphics g = e.Graphics; g.DrawImageUnscaled(Stage(), 0, 0); g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.Low; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        if (e.ClipRectangle.Width > (LW * 4 + 40) * d) { Player(g, B.Me, Track4.Help(B.MyTemper), B.Rate, 88, false); Player(g, B.It, B.ItsTemper + "的", B.Foe, 552, true); }
        if (live && !ended) Lanes(g); if (loading) { Sign.Word(g, "正在扒谱" + new string('.', DateTime.Now.Second % 3 + 1), 26 * d, Sign.Cream, 320 * d, 250 * d, 1); Sign.Text(g, "原曲不使用", small, Color.Gold, new RectangleF(L0 * d, 276 * d, LW * 4 * d, 24 * d)); }
        if (ended && B.Notes.Count > 0 && B.Won >= 0 && clock.Elapsed.TotalSeconds - endAt < Bye) { Bitmap f = Faces.Get("哇袄鹅窝", BigBox); float k = (float)Math.Min(1, (clock.Elapsed.TotalSeconds - endAt) / .16), s = (180 + 300 * k) * d; if (f != null) g.DrawImage(f, 320 * d - s / 2, 290 * d - s / 2, s, s); Sign.Word(g, "哇袄！", 60 * d, Color.Gold, 320 * d, 520 * d, 1, 500 * d, Color.FromArgb(120, 20, 10)); } else if (ended) Board1(g);
    }
    Bitmap Turn(Bitmap b, string who) { if (turnedOf == who && turned != null) return turned; if (turned != null) turned.Dispose(); turned = new Bitmap(b); turned.RotateFlip(RotateFlipType.RotateNoneFlipX); turnedOf = who; return turned; }
    void Player(Graphics g, string who, string note, double rate, float cx, bool right)
    {
        bool dance = live && !ended; float hop = dance && beat8 % 4 < 2 ? 7 : 0; if (dance && !right && B.Combo >= 50) hop += Math.Min(70, 14 + (B.Combo - 50) * .8f) + (float)Math.Sin(now * 3) * 5; Color edge = Color.FromArgb(30, 20, 50); Bitmap b = Faces.Get(who, BigBox); if (b != null) g.DrawImage(right ? Turn(b, who) : b, cx * d - b.Width / 2f, (300 - hop) * d - b.Height, b.Width, b.Height); Sign.Word(g, who, 19 * d, Color.White, cx * d, 322 * d, 1, 158 * d, edge);
        using (StringFormat f = new StringFormat { Alignment = StringAlignment.Center }) using (Brush q = new SolidBrush(Color.FromArgb(200, 196, 226))) g.DrawString(note, small, q, new RectangleF((cx - 78) * d, 336 * d, 156 * d, 54 * d), f);
        Sign.Word(g, rate.ToString("0.00") + "%", 27 * d, right ? Color.FromArgb(255, 150, 130) : Color.FromArgb(150, 230, 160), cx * d, 412 * d, 1, 156 * d, edge); RectangleF r = new RectangleF((cx - 70) * d, 432 * d, 140 * d, 9 * d); Sign.Fill(g, r, 4 * d, Color.FromArgb(70, 60, 100)); if (rate > 3) Sign.Fill(g, new RectangleF(r.X, r.Y, r.Width * (float)Math.Min(1, rate / 100), r.Height), 4 * d, right ? Color.FromArgb(226, 90, 74) : Color.FromArgb(90, 200, 110));
        for (int i = 0; i < 3; i++) { int k = i + (right ? 3 : 0); Bitmap f = k < crowd.Length ? Faces.Get(crowd[k], (int)(40 * d)) : null; if (f != null) g.DrawImage(f, (cx - 70 + i * 50) * d, (522 - (dance && (beat8 + i) % 3 == 0 ? 6 : 0)) * d - f.Height, f.Width, f.Height); }
        RectangleF tip = new RectangleF((cx - 80) * d, 448 * d, 160 * d, 20 * d); if (!right && B.Shield > 0) Sign.Text(g, "营养还剩 " + B.Shield + " 份", small, Color.Gold, tip); if (right) Sign.Text(g, "- + 调延迟 " + Math.Round(pet.Delay * 1000) + " 毫秒", small, Color.FromArgb(150, 146, 180), tip);
        if (right) { Sign.Word(g, pet.RankName, 17 * d, Color.Gold, 626 * d, 24 * d, 2, 150 * d); return; } Sign.Word(g, B.Title == "" ? "……" : B.Title, 17 * d, Sign.Cream, 14 * d, 24 * d, 0, 150 * d); Sign.Word(g, B.Level + (B.Again ? "　补档" : B.Auto ? "　看它打" : ""), 15 * d, Color.Gold, 14 * d, 48 * d, 0, 150 * d);
    }
    void Lanes(Graphics g)
    {
        double t = now - B.Offset; for (int i = 0; i < 4; i++) { double k = 1 - (now - Flash[i]) / .16; if (B.Down(i)) k = 1; if (k > 0 && k <= 1) Sign.Fade(g, Color.FromArgb(0, Tint[i]), Color.FromArgb((int)(130 * k), Tint[i]), new RectangleF((L0 + i * LW) * d, 260 * d, LW * d, (Line - 260) * d)); }
        foreach (Beat b in B.Notes)
        {
            if (b.At > t + Drop) break; bool gone = b.Judge >= 0 && !b.Held; if (gone && b.Judge < 3 || Math.Max(b.At, b.End) < t - .3) continue; float x = L0 + b.Lane * LW + LW / 2f, y = b.Held ? Line : (float)(Line - (b.At - t) / Drop * Line);
            if (b.End > 0) { float y2 = (float)(Line - (b.End - t) / Drop * Line); using (Brush q = new SolidBrush(Color.FromArgb(gone ? 50 : b.Held ? 220 : 130, Tint[b.Lane]))) if (y > y2) g.FillRectangle(q, (x - 15) * d, y2 * d, 30 * d, (y - y2) * d); } if (gone) continue;
            Bitmap f = Faces.Get(Heads[b.Lane], NoteBox); if (f != null) g.DrawImage(f, x * d - f.Width / 2f, y * d - f.Height / 2f, f.Width, f.Height); else using (Brush q = new SolidBrush(Tint[b.Lane])) g.FillEllipse(q, (x - 26) * d, (y - 26) * d, 52 * d, 52 * d);
        }
        float cx = 320 * d; double since = t - B.LastAt; if (now < -.1) Sign.Word(g, now < -1.4 ? "大家好啊" : now < -.7 ? "我是说的道理" : "冲刺", 34 * d, Color.Gold, cx, 230 * d, 1, 270 * d, Color.FromArgb(70, 30, 10)); if (B.LastJudge >= 0 && since < .5) { float up = (float)Math.Max(0, .12 - since) * 60; Sign.Word(g, Track4.Words[B.LastJudge], (30 + up) * d, Ink4[B.LastJudge], cx, 340 * d, 1, 260 * d, Color.FromArgb(30, 20, 50)); }
        if (B.Combo >= 5) { Sign.Word(g, B.Combo.ToString(), 46 * d, Color.FromArgb(235, 255, 250, 235), cx, 266 * d, 1, 200 * d, Color.FromArgb(60, 40, 90)); Sign.Word(g, "连", 16 * d, Color.Gold, cx, 302 * d, 1); }
        if (t - B.JumpAt < .55) { Bitmap f = Faces.Get("哇袄鹅窝", BigBox); double k = (t - B.JumpAt) / .55; float s = (float)(150 + 60 * Math.Sin(k * Math.PI)) * d; if (f != null) g.DrawImage(f, cx - s / 2, 130 * d - s / 2, s, s); }   // 每五十连鬼叫突脸，只突上半截，不挡判定线
        Flying(g); if (now >= B.Tail && now < B.Tail + 1.1 && B.Tail > 0) Sign.Word(g, "劲爆尾杀", 44 * d, Color.FromArgb(255, 110, 70), cx, 200 * d, 1, 280 * d, Color.FromArgb(255, 236, 190));
        Sign.Fill(g, new RectangleF(L0 * d, 2 * d, LW * 4 * d, 4 * d), 2 * d, Color.FromArgb(60, 255, 255, 255)); double part = Math.Max(0, Math.Min(1, now / Math.Max(1, B.Len))); if (part > .02) Sign.Fill(g, new RectangleF(L0 * d, 2 * d, (float)(LW * 4 * d * part), 4 * d), 2 * d, Color.Gold);
    }
    void Board1(Graphics g)
    {
        float cx = 320 * d; Sign.Fill(g, new RectangleF((L0 - 2) * d, 96 * d, (LW * 4 + 4) * d, 420 * d), 12 * d, Sign.Cream, Sign.Crust, 2 * d); using (StringFormat f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) using (Brush q = new SolidBrush(Sign.Crust2)) g.DrawString(Result, B.Notes.Count == 0 ? mid : small, q, new RectangleF((L0 + 8) * d, (B.Notes.Count == 0 ? 250 : 420) * d, (LW * 4 - 16) * d, 92 * d), f);
        if (B.Notes.Count > 0)
        {
            Sign.Word(g, B.Won > 0 ? "行了拿下" : B.Won < 0 ? "寄了" : "球极投影", 46 * d, B.Won > 0 ? Sign.Red : B.Won < 0 ? Sign.Fog : Sign.Leek, cx, 136 * d, 1, 260 * d); Sign.Word(g, B.Rate.ToString("0.00") + "%", 40 * d, Sign.Ink, cx, 190 * d, 1, 260 * d); Sign.Word(g, Track4.Grade(B.Rate), 22 * d, Sign.Crust2, cx, 228 * d, 1, 262 * d); if (B.Full) Sign.Word(g, B.Count[0] == B.Notes.Count ? "全是道理" : "一个没漏", 18 * d, Sign.Red, cx, 254 * d, 1);
            for (int i = 0; i < 4; i++) { float y = (284 + i * 30) * d; Sign.Word(g, Track4.Words[i], 19 * d, i == 3 ? Sign.Fog : Sign.Leek, (L0 + 34) * d, y); Sign.Word(g, B.Count[i].ToString(), 20 * d, Sign.Ink, (L0 + LW * 4 - 34) * d, y, 2); } Sign.Text(g, "最多 " + B.Best + " 连　共 " + B.Notes.Count + " 个头", small, Sign.Fog, new RectangleF(L0 * d, 398 * d, LW * 4 * d, 22 * d));
        }
        string[] w = Ends; for (int i = 0; i < w.Length; i++) Sign.Key(g, EndBtn(i), w[i], mid, true, hover == i, d, w[i] == "补档重打" ? Color.FromArgb(222, 84, 60) : (Color?)null);
    }
    protected override void OnFormClosed(FormClosedEventArgs e) { tick.Dispose(); tune.Close(); if (B != null && live && !ended) { ended = true; if (B.Auto) B.Step(B.Len + 9); else B.Quit(); pet.MatchDone(B); } if (stage != null) stage.Dispose(); if (turned != null) turned.Dispose(); Faces.Drop(BigBox); mid.Dispose(); small.Dispose(); base.OnFormClosed(e); }
}

partial class Pet
{
    public static readonly string[] Ranks = { "初投稿", "你调的是牛魔", "D级调音", "K级调音", "嘟乐手", "原图不使用", "原曲不使用", "周榜常客", "压轴单品", "古神" }; public const int DayBouts = 5; Mania ring; public Mania RingWindow { get { return ring; } } public Random TestDice; public string RankName { get { return Ranks[Rank]; } } public double SongVol { get { return set.Volume / 100.0; } }
    public double Delay { get { return Num1("音游延迟") / 1000.0; } set { memo["音游延迟"] = ((int)Math.Round(Math.Max(-.3, Math.Min(.3, value)) * 1000)).ToString(); } }   // 蓝牙耳机声音慢半拍，自己调
    int Num1(string k) { int v; return int.TryParse(memo[k] ?? "0", out v) ? v : 0; }
    public int Rank { get { Season(); return Math.Max(0, Math.Min(Ranks.Length - 1, Num1("擂台分") / 100)); } }
    public string RankLine() { int p = Num1("擂台分"); return Ranks[Rank] + "　" + (Rank == Ranks.Length - 1 ? p - 900 + " 分" : p % 100 + " / 100") + "　连胜 " + Num1("擂台连胜") + "　今天还有 " + BoutsLeft + " 首算分"; }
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
    // who：null 用上回那个。watch：不打，看它打
    public string Fight(string who, bool watch = false, bool next = false)
    {
        if (ring != null && !ring.IsDisposed && ring.Busy) { if (!Blind) ring.Activate(); return "这首还没打完"; }   // 快输了也不能重开
        if (who != null) { if (!Corner().Contains(who)) return "跟" + who + "还没熟到能合作单品"; champion = who; } string me = Champion; if (next) NewRival(); string it = Rival; int spice = Num1("辣劲") + (me != Quests.Me && bonds.Peek(me).Love >= Bro ? 1 : 0); memo["擂台上次"] = me; memo.Save(); redo = null; lostPoints = 0; Random r = new Random((TestDice ?? rnd).Next());
        Open4(new Track4(me, me == Quests.Me ? "神经" : TemperOf1(me), watch ? 0 : spice, it, TemperOf1(it), Rank, r) { Auto = watch }, () => { System.Threading.Tasks.Task<Piece> had = next4; next4 = null; return (had == null ? null : had.Result) ?? Song4(r); }); return null;
    }
    // 打完一首先把下一首扒好，点「再来一首」不用等
    System.Threading.Tasks.Task<Piece> next4; public bool Flies { get { return memo["关弹幕"] == null; } set { memo["关弹幕"] = value ? null : "1"; } }
    Piece Song4(Random r) { band.Ready(); Piece p = Midi.Random(32, r) ?? Midi.Random(20, r) ?? Old(r); if (p != null && p.Pcm == null) p.Pcm = band.Mix(p); return p; }
    void Open4(Track4 m, Func<Piece> song) { if (ring == null || ring.IsDisposed) { ring = new Mania(this) { TopMost = set.Top }; ring.FormClosed += delegate { ring = null; }; } StopShow(); band.Stop(); voice.Stop(); guestOut.Stop(); fussAt = Math.Max(fussAt, Now + 60); calmUntil = Math.Max(calmUntil, Now + 45); ring.Load1(m, song); if (!Blind) { ring.Show(); ring.Activate(); } }
    // 补档：同一张谱再打一遍，对面的本事不变。打回来，扣的分就还你
    Track4 redo; int lostPoints; public bool CanRedo { get { return redo != null && lostPoints > 0; } }
    public string Redo() { if (!CanRedo) return "没有要补的"; Track4 m = redo.Redo(); redo = null; Open4(m, null); return null; }
    // 打完了。返回写在台上的那句
    public string MatchDone(Track4 b)
    {
        if (!Blind && next4 == null) { Random r4 = new Random(rnd.Next()); next4 = System.Threading.Tasks.Task.Run(() => { try { return Song4(r4); } catch (Exception) { return null; } }); } int won = b.Won, left = BoutsLeft, was = Rank, p = Num1("擂台分"); string me = b.Me, it = b.It, note; if (b.Auto) { diary.Add("看打歌", Now); return me + "打的，" + Track4.Grade(b.Rate).Split('　')[1] + "。看的不算分"; }
        if (b.Rate >= 97) Medal("听完鸟加了"); if (b.Full) Medal("一个没漏"); if (b.Best >= 100) Medal("鬼叫突脸");
        if (b.Again) { int back = lostPoints; lostPoints = 0; diary.Add("补档", Now); if (won > 0) { memo["擂台分"] = (p + back).ToString(); Medal("补档成功"); note = "补档成功，还你 " + back + " 分"; } else note = "补档又被下架了，分没要回来"; memo.Save(); rival = null; Hear(won > 0 ? "行了拿下" : "诶我又似了"); return note; }
        memo["辣劲"] = null; diary.Add(won > 0 ? "擂台赢了" : won < 0 ? "擂台输了" : "擂台打平", Now); if (left > 0) memo["擂台今天"] = Memo.Day(Today()) + " " + (DayBouts - left + 1);
        if (won > 0)
        {
            int run = Num1("擂台连胜") + 1; memo["擂台连胜"] = run.ToString(); if (left > 0) { int kind = rnd.Next(4), pay = 8 + was * 3; memo["擂台分"] = (p + 25 + Math.Min(15, run * 3)).ToString(); Pocket(kind, pay); note = "过审了，" + pay + " 个" + Purse.Names[kind] + "到手"; } else note = "过审了。今天的分打满了，这首算加演"; if (run >= 5) Medal("大调特调"); if (b.Rate - b.Foe < 1) Medal("球极投影"); if (me != Quests.Me) { Love(me, 4); Past(me, "陪主人打歌，赢了" + it); }
        }
        else if (won < 0) { memo["擂台连胜"] = null; if (left > 0) { int to = Math.Max(was < 3 ? was * 100 : 0, p - 12); lostPoints = p - to; if (lostPoints > 0) redo = b; memo["擂台分"] = to.ToString(); } note = lostPoints > 0 ? "扣 " + lostPoints + " 分。能补档一回，同一张谱，打赢了还你" : Any(rnd, "没过审，说拍子没对准", "没过审，说唢呐歪了小半拍", "没过审，说好是好，不够汉"); if (me != Quests.Me) { Love(me, 1); Past(me, "陪主人打歌，输给了" + it); } }
        else note = "你俩同一张脸，两个角度";
        if (me != Quests.Me) { Between(me, it, won == 0 ? 6 : 3, null); bonds.Save(); } Love(it, 1); int now = Rank; if (now > was) { note += "\n升到「" + Ranks[now] + "」了！"; Post("升段", me, Ranks[now]); if (now >= 6) Medal("神中神"); if (now == Ranks.Length - 1) Medal("古神代中的元神"); } else Post(won > 0 ? "擂台赢了" : "擂台输了", me, it); memo.Save(); rival = null; Hear(won > 0 ? new[] { "哇袄——", "哇袄" } : won < 0 ? new[] { "完了我傻了", "诶我又似了", "哈比下" } : new[] { "没啦", "对不对" });
        After(.6, () => { if (!Idle || Sulking || asleep || voice.Out.Playing) return; Feel(won > 0 ? 5 : -2, won > 0 ? "擂台赢了" : "擂台输了"); bubble.Say(won > 0 ? now > was ? "「" + Ranks[now] + "」，欧内的手，好汉" : "嘟得可以，我听着像我" : won < 0 ? "没事，调的是牛魔，牛魔也有人爱听" : "栗理同源，分不出来", Now, 3, false); Act(won > 0 ? "跳" : "抖", true); }); return note;
    }

    List<PadRow> RingRows()
    {
        List<PadRow> l = new List<PadRow>(); string me = Champion, it = Rival; int spice = Num1("辣劲"), now = Rank, p = Num1("擂台分"); string end = memo["擂台上季"], tie = me == Quests.Me ? "头一回见" : Link(me, it) == "冤家" ? "冤家路窄" : "交情 " + TieOf(me, it), level = Track4.Levels[Math.Min(4, now / 2)];
        l.Add(new PadRow { Title = "对阵", Tall = 176, Sig = me + "|" + it + "|" + p + "|" + BoutsLeft + tie, Art = (g, b, d) => Versus(g, b, d, me, it, tie, now, now == Ranks.Length - 1 ? 1 : p % 100 / 100f) });
        l.Add(new PadRow { Title = "随机一首，打" + level, Note = "拿你曲库里的曲子现扒，哇袄主旋律，嘟乐器伴奏" + (spice > 0 ? "\n吃了辣的，这首能多漏 " + spice + " 个" : ""), Right = "今天还有 " + BoutsLeft + " 首算分", Button = "开打", Button2 = "换对手", Do = () => Fight(me) ?? "正在扒谱", Do2 = () => { NewRival(); return "换成" + Rival + "了"; } });
        l.Add(new PadRow { Title = "看" + me + "自己打", Face = me, Note = "不算分，听个响，学学它的手法", Button = "看它打", Do = () => Fight(me, true) ?? "请欣赏" });
        l.Add(new PadRow { Title = "加首歌", Note = "把 .mid 拖到道理身上，或者从这儿挑。加进来的更容易抽到", Button = "挑曲子", Do = () => { AskSong(); return "曲库里有 " + Midi.Songs().Count + " 首"; } });
        if (end != null) l.Add(new PadRow { Title = "上一届打到「" + end.Split(' ')[0] + "」", Right = "发了 " + end.Split(' ').Last() + " 个道理头", Dim = true });
        l.Add(Head1("谁坐你旁边")); foreach (string n0 in Corner()) { string n = n0, t = n == Quests.Me ? "神经" : TemperOf1(n); l.Add(new PadRow { Title = n, Face = n, Note = t + "。" + Track4.Help(t), Right = n == me ? "就它了" : "", Button = n == me ? null : "请它坐", Do = n == me ? (Func<string>)null : () => { champion = n; rival = null; return n + "坐好了"; } }); }
        l.Add(new PadRow { Title = "怎么打", Note = "古神的头落到圈里，按 D F J K（1 2 3 4、方向键、点鼠标都行）。带尾巴的要按住。跟对面比达成率，赢了涨分，十段到顶，谱子跟着变难。输了能补档重打一回。最后两成是尾杀，头会变密。声音慢半拍按 - 和 + 调，空格关弹幕。处到 15 以上的古神才肯坐你旁边", Dim = true }); return l;
    }
    static void Versus(Graphics g, RectangleF b, float d, string me, string it, string tie, int rank, float part)
    {
        using (GraphicsPath p = Sign.Round(b, 10 * d)) { using (LinearGradientBrush q = new LinearGradientBrush(new RectangleF(b.X - 1, b.Y - 1, b.Width + 2, b.Height + 2), Color.FromArgb(52, 84, 150), Color.FromArgb(166, 48, 48), 0f)) g.FillPath(q, p); g.SetClip(p, CombineMode.Intersect); }
        using (Brush q = new SolidBrush(Color.FromArgb(34, 255, 255, 255))) for (int i = 0; i < 7; i++) g.FillPolygon(q, new[] { new PointF(b.X + (i * 100 - 40) * d, b.Bottom), new PointF(b.X + (i * 100 - 10) * d, b.Bottom), new PointF(b.X + (i * 100 + 50) * d, b.Y), new PointF(b.X + (i * 100 + 20) * d, b.Y) });
        float cx = b.X + b.Width / 2, w = b.Width / 2 - 60 * d; Sign.Pic(g, Faces.Get(me, (int)(104 * d)), new RectangleF(b.X + 20 * d, b.Y + 8 * d, w, 100 * d)); Sign.Pic(g, Faces.Get(it, (int)(104 * d)), new RectangleF(b.Right - 20 * d - w, b.Y + 8 * d, w, 100 * d), true);
        Sign.Word(g, "VS", 46 * d, Color.Gold, cx, b.Y + 58 * d, 1, 110 * d, Color.FromArgb(70, 30, 10)); Color edge = Color.FromArgb(40, 24, 30); Sign.Word(g, me, 20 * d, Color.White, b.X + 20 * d + w / 2, b.Y + 122 * d, 1, w, edge); Sign.Word(g, it, 20 * d, Color.White, b.Right - 20 * d - w / 2, b.Y + 122 * d, 1, w, edge); Sign.Word(g, tie, 14 * d, Sign.Cream, cx, b.Y + 98 * d, 1, 110 * d);
        RectangleF t = new RectangleF(b.X + 20 * d, b.Bottom - 32 * d, b.Width - 40 * d, 22 * d); Sign.Fill(g, t, 11 * d, Color.FromArgb(130, 0, 0, 0)); if (part > .05f) Sign.Fill(g, new RectangleF(t.X, t.Y, t.Width * Math.Min(1, part), t.Height), 11 * d, Color.FromArgb(214, 148, 40)); Sign.Word(g, Ranks[rank] + (rank < Ranks.Length - 1 ? "　" + (int)Math.Round(part * 100) + " / 100　下一段：" + Ranks[rank + 1] : ""), 14 * d, Color.White, cx, t.Y + 11.5f * d, 1, t.Width - 20 * d, edge);
    }
    public string[] Audience(string a, string b, int n) { return Corner().Concat(table.Gods.Where(g => bonds.Peek(g.Name).Met > 0).Select(g => g.Name).OrderBy(x => rnd.Next())).Concat(table.Gods.Select(g => g.Name).OrderBy(x => rnd.Next()).Take(n + 3)).Distinct().Where(x => x != a && x != b).Take(n).OrderBy(x => rnd.Next()).ToArray(); }
    string RingBrief() { int w = Lifetime("擂台赢了"), n = Lifetime("擂台输了"); return w + n == 0 ? "" : "\n主人打 ottomania（电棍音MAD 音游，哇袄当主旋律）打到「" + Ranks[Rank] + "」，赢 " + w + " 输 " + n + "，旁边常坐着" + (memo["擂台上次"] == Quests.Me ? "你自己" : memo["擂台上次"]) + "。"; }
}
