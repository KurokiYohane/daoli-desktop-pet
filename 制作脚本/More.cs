// 说的道理桌宠：长按锐评的轮椅进度条、吃完抽奖和中奖狂喜、闹铃跳脸、逗它、摇晕
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

// 按住不放时脚下的进度条：轮椅电棍从左冲到右。鼠标穿过去
class HoldBar : Layered
{
    readonly Animation rider; readonly int track, thick, rh, rw; double goneAt = -1; bool done; double p;
    public double P { get { return p; } }
    protected override bool ClickThrough { get { return true; } }
    public HoldBar(Animation rider)
    {
        this.rider = rider; Text = "锐评进度"; track = (int)(270 * dpi); thick = (int)(20 * dpi); rh = (int)(84 * dpi); rw = rh * rider.W / rider.H; Size = new Size(track + rw + (int)(20 * dpi), rh + thick);
    }
    public void Set(double v) { p = v; }
    public void Finish(double t, bool full) { if (goneAt < 0) { goneAt = t; done = full; } }

    // foot：进度条底边贴着哪条线。返回 false = 收完了
    public bool Play(double t, double cx, double foot)
    {
        double q = goneAt < 0 ? 0 : (t - goneAt) / (done ? .45 : .22); if (q >= 1) return false;
        Location = new Point((int)(cx - Width / 2), (int)(foot - Height)); Moved();
        double run = done ? 1 + q * q * .32 : p * (1 - q), x0 = (Width - track) / 2.0, x = x0 + track * run, bounce = Math.Abs(Math.Sin(t * 19)) * 4 * dpi * (goneAt < 0 || done ? 1 : 0);
        rider.Seek(t * 1.6, rh);
        using (Bitmap b = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Pen(b)) using (Bitmap man = rider.Now.ToBitmap())
            {
                RectangleF bar = new RectangleF((float)x0, Height - thick - 2 * dpi, track, thick);
                using (GraphicsPath r = Round(bar, thick)) using (Brush back = new SolidBrush(Color.White)) using (System.Drawing.Pen edge = new System.Drawing.Pen(Color.FromArgb(16, 82, 214), 3 * dpi))
                {
                    g.FillPath(back, r); float w = (float)Math.Min(track, track * run);
                    if (w > thick) using (GraphicsPath f = Round(new RectangleF(bar.X, bar.Y, w, thick), thick)) using (Brush green = new SolidBrush(Color.FromArgb(0, 200, 40))) g.FillPath(green, f);
                    g.DrawPath(edge, r);
                }
                for (int i = 0; i < 5; i++)   // 身后的风
                {
                    float len = (float)((26 + 30 * ((i * 37 % 10) / 10.0)) * dpi * Math.Min(1, run * 3)), y = (float)(rh * (.25 + .14 * i)), gap = (float)((t * 420 + i * 53) % 40 * dpi), left = (float)(x - rw * .5 - gap - len);
                    if (left > 0) using (System.Drawing.Pen wind = new System.Drawing.Pen(Color.FromArgb(150, 16, 82, 214), 2.6f * dpi)) { wind.StartCap = wind.EndCap = LineCap.Round; g.DrawLine(wind, left, y, left + len, y); }
                }
                g.TranslateTransform((float)x, (float)(Height - thick * .55 - bounce)); g.RotateTransform((float)(-7 * Math.Min(1, run * 2) + 2 * Math.Sin(t * 23))); g.DrawImage(man, -rw / 2f, -rh, rw, rh);
            }
            Push(b, (int)(255 * (goneAt < 0 ? 1 : done ? 1 - Math.Max(0, q - .5) * 2 : 1 - q)));
        }
        if (!Visible) Show();
        return true;
    }
}

// 闹铃：哇袄跳脸，每个屏幕一张。整屏的透明图层，脸以外直接看见桌面。点它一下关掉，一分钟没人管自己停
class Scare : Layered
{
    readonly Bitmap img; readonly string words; readonly Action beat; readonly System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer(); readonly Random rnd = new Random(); int beats = -1, room; double drawn = -1; GraphicsPath text; public const double Every = 2.3;
    public bool Tapped { get; private set; }

    public Scare(Rectangle area, Image face, string words, Action beat)
    {
        this.words = words; this.beat = beat; Bounds = area; TopMost = true; Text = "哇袄"; Cursor = Cursors.Hand; room = (int)(area.Height * .045);
        double k = Math.Max(area.Width * 1.02 / face.Width, (area.Height + room * 2.0) / face.Height); img = Scale(face, new Size((int)(face.Width * k), (int)(face.Height * k)), 0, 0);
        timer.Interval = 15; timer.Tick += delegate { if (w.Elapsed.TotalSeconds > 60) Close(); else Play(); };
        MouseDown += delegate { Tapped = true; Close(); };
    }
    protected override void OnShown(EventArgs e) { base.OnShown(e); Play(); timer.Start(); }

    public void Play()
    {
        double real = w.Elapsed.TotalSeconds; at += Math.Min(.1, real - seen); seen = real; double t = at, a = t % Every; int n = (int)(t / Every); if (n != beats) { beats = n; if (beat != null) beat(); }
        double z = a < .16 ? (n == 0 ? .12 + .98 * a / .16 : 1 + .1 * a / .16) : a < .3 ? 1.1 - .1 * (a - .16) / .14 : 1, amp = a < .1 ? 0 : 46 * Math.Exp(-2.2 * (a - .1)) + 3; shake = Math.Min(room, amp * dpi); Paint(Math.Abs(z - 1) < .003 ? 1 : z);
    }
    double shake, at, seen;
    // 画布比屏幕四边各大一圈：大小没变就只挪位置抖，不重画
    public unsafe void Paint(double z)
    {
        int W = Width + room * 2, H = Height + room * 2; int* to = Canvas(W, H);
        if (z != drawn)
        {
            drawn = z; using (Bitmap b = new Bitmap(W, H, Stride * 4, PixelFormat.Format32bppPArgb, (IntPtr)to)) using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.Transparent); g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.HighSpeed; float x = (float)((W - img.Width * z) / 2), y = (float)((H - img.Height * z) / 2);
                if (z == 1) g.DrawImage(img, new Rectangle((int)x, (int)y, img.Width, img.Height)); else g.DrawImage(img, x, y, (float)(img.Width * z), (float)(img.Height * z));
                if (z >= .999)
                {
                    if (text == null) using (FontFamily f = new FontFamily("Microsoft YaHei UI")) using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Far })
                    { text = new GraphicsPath(); text.AddString(words, f, (int)FontStyle.Bold, Height * .062f, new RectangleF(room, room, Width, Height * .94f), sf); }
                    g.SmoothingMode = SmoothingMode.AntiAlias; using (System.Drawing.Pen edge = new System.Drawing.Pen(Color.FromArgb(0, 200, 40), Height * .016f)) { edge.LineJoin = LineJoin.Round; g.DrawPath(edge, text); } g.FillPath(Brushes.White, text);
                }
            }
        }
        Flush(Width, Height, 255, (int)(room + (rnd.NextDouble() * 2 - 1) * shake), (int)(room + (rnd.NextDouble() * 2 - 1) * shake));
    }
    protected override void OnFormClosed(FormClosedEventArgs e) { timer.Dispose(); img.Dispose(); if (text != null) text.Dispose(); base.OnFormClosed(e); }
}

// 设闹铃：几分钟后，或者几点几分
class AlarmForm : Form
{
    public DateTime When { get; private set; }
    public AlarmForm(DateTime now)
    {
        float d = Layered.dpi; Text = "闹铃：到点哇袄跳脸"; Font = new Font("Microsoft YaHei UI", 9.5f); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen; TopMost = true; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size((int)(320 * d), (int)(160 * d));
        RadioButton a = new RadioButton { Text = "过", Checked = true, AutoSize = true, Location = new Point((int)(20 * d), (int)(22 * d)) }, b = new RadioButton { Text = "到", AutoSize = true, Location = new Point((int)(20 * d), (int)(62 * d)) };
        NumericUpDown n = new NumericUpDown { Minimum = 1, Maximum = 1440, Value = 10 }; n.SetBounds((int)(76 * d), (int)(20 * d), (int)(86 * d), (int)(28 * d)); DateTimePicker p = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true, Value = now.AddMinutes(30) }; p.SetBounds((int)(76 * d), (int)(60 * d), (int)(86 * d), (int)(28 * d));
        Label u = new Label { Text = "分钟后", AutoSize = true, Location = new Point((int)(172 * d), (int)(23 * d)) }, v = new Label { Text = "（过了就算明天）", AutoSize = true, Location = new Point((int)(172 * d), (int)(63 * d)) };
        n.Enter += delegate { a.Checked = true; }; n.ValueChanged += delegate { a.Checked = true; }; p.Enter += delegate { b.Checked = true; }; p.ValueChanged += delegate { b.Checked = true; };
        Button ok = new Button { Text = "定好了", DialogResult = DialogResult.OK }, no = new Button { Text = "取消", DialogResult = DialogResult.Cancel }; ok.SetBounds((int)(122 * d), (int)(112 * d), (int)(86 * d), (int)(30 * d)); no.SetBounds((int)(216 * d), (int)(112 * d), (int)(86 * d), (int)(30 * d));
        ok.Click += delegate { When = a.Checked ? now.AddMinutes((double)n.Value) : At(now, p.Value.Hour, p.Value.Minute); };
        Controls.AddRange(new Control[] { n, p, u, v, a, b, ok, no }); AcceptButton = ok; CancelButton = no;
    }
    public static DateTime At(DateTime now, int hour, int minute) { DateTime t = now.Date.AddHours(hour).AddMinutes(minute); return t > now ? t : t.AddDays(1); }
}

partial class Pet
{
    // ---- 长按锐评 ----
    const double HoldFrom = .28, HoldFull = 1.5; HoldBar bar; readonly Animation chair = new Animation(Path.Combine(Program.Dir, "轮椅冲.pet")); public double HoldP { get { return bar == null ? -1 : bar.P; } }

    void HoldStep(double t)
    {
        double p = (t - downTime - HoldFrom) / (HoldFull - HoldFrom);
        if (down && !dragging && !held && p > 0 && thinking == null)
        {
            if (bar == null || bar.P >= 1) { if (bar != null) bar.Close(); bar = new HoldBar(chair) { Owner = this, TopMost = set.Top }; }
            bar.Set(Math.Min(1, p));
            if (p >= 1) { held = true; willDo = null; bar.Finish(t, true); BeginInvoke((Action)Judge); }
        }
        else if (bar != null) bar.Finish(t, false);
        if (bar != null && !bar.Play(t, lookX, Math.Min(lookY + 34 * dpi, Scr.Bounds.Bottom - 2))) { bar.Close(); bar = null; }
    }

    // ---- 自己闹的间隔 ----
    void Wait() { fussAt = Math.Max(fussAt, Now + 25); }   // 你刚碰过它：缓半分钟再自己找事
    double FussWait() { return set.Every * 60 * (.75 + .5 * rnd.NextDouble()); }

    // ---- 吃完抽奖 ----
    public const double WinChance = .2; int draws, burst; public bool? ForceLuck; bool Lucky() { return ForceLuck ?? rnd.NextDouble() < WinChance; } public int Draws { get { return draws; } }
    public void DropDraws() { draws = burst = 0; }
    public void Slim(double sec) { slimAt -= sec; }
    void DrawStep(double t)
    {
        if (draws == 0 || performing || t < chewUntil + .2 || slot != null || bomb != null || boom != null || down || Flying || Fleeing || Scared || heist != 0 || blameAt > 0 || thinking != null || answer != null || burst == 0 && (t < joyUntil || voice.Out.Playing && t < chewUntil + 2.5)) return;
        int k = draws--; AllIn(Lucky(), burst > 0 && voice.Out.Playing); if (burst > 0) slot.SetNote("连抽 " + (burst - k + 1) + "/" + burst); if (draws == 0) burst = 0;
    }

    // ---- 中奖狂喜：九秒里又蹦又转，音效单独一路声音，奖品撒一地 ----
    double joyUntil = -1, joyNext; int joyAt; readonly Speaker bell = new Speaker(); Task<Clip> bellClip; double bellRest; readonly Dictionary<int, Bitmap[]> prizes = new Dictionary<int, Bitmap[]>(); int prize = 2; readonly HashSet<int> fell = new HashSet<int>(); public string PrizeKinds { get { return string.Join(" ", fell.Select(k => k.ToString()).ToArray()); } } public bool Joyful { get { return Now < joyUntil; } } public bool Ringing { get { return bell.Playing; } }
    static readonly string[] JoyActs = { "跳", "转圈", "跳", "变大", "扭", "跳", "飘起来" };
    Task<Clip> Bell() { return bellClip ?? (bellClip = Task.Run(() => Decoder.Load(Path.Combine(Program.Dir, "中奖.wav")))); }
    void Win()
    {
        double t = Now; joyUntil = t + 9; joyNext = t + .1; joyAt = 0; Feel(30, "中奖了"); Heat = 0; rainLeft = Lite ? 7 : 40; prize = slot.Prize; Hands(8); Show(7, false);   // 中了就自己弹一段庆祝
        if (Bell().Result.Error == null) { bell.Play(Bell().Result.Pcm, set.Volume / 100.0 * .8); bellRest = t + 12; }
    }
    void JoyStep(double t)
    {
        if (bell.Open && !bell.Playing && t > bellRest) bell.Close();
        if (t > joyUntil || down || Flying || t < joyNext) return;
        joyNext = t + 1.02; Act(JoyActs[joyAt++ % JoyActs.Length], true); if (!voice.Out.Playing && t > joyUntil - 7 && !performing && showFor <= 0) Topic("高兴");
    }
    static Bitmap Tilt(Bitmap src, int angle)
    {
        Size s = Turned(src.Size, angle); Bitmap b = new Bitmap(s.Width, s.Height, PixelFormat.Format32bppPArgb);
        using (Graphics g = Pen(b)) { g.TranslateTransform(s.Width / 2f, s.Height / 2f); g.RotateTransform(angle); g.DrawImage(src, -src.Width / 2f, -src.Height / 2f, src.Width, src.Height); }
        return b;
    }
    // ---- 古神碰到道理的身体：叠在一起满半秒就放吉诗那段，一分开就停 ----
    readonly Speaker poem = new Speaker(); Task<Clip> poemClip; double touchAt = -1, touchLast = -9, touchNext, poemRest; public bool Chanting { get { return poem.Playing; } } public int Chants;
    public bool RainDone { get { return rainLeft == 0 && rain.All(p => p.Landed); } }
    public string Why { get { return "draws" + draws + " burst" + burst + " perf" + performing + " chew" + (Now < chewUntil) + " slot" + (slot != null) + " bomb" + (bomb != null) + (boom != null) + " down" + down + " fly" + Flying + " flee" + Fleeing + " scared" + Scared + " heist" + heist + " blame" + blameAt + " think" + (thinking != null) + (answer != null) + " voice" + voice.Out.Playing + " show" + showFor; } }
    public bool Touching { get { return touchAt >= 0; } } double? pushTo; public void Push1(double? off) { pushTo = off; } public void DropShow() { StopShow(); } public void DropAll() { DropGuests(); }   // 测试用
    void TouchStep(double t)
    {
        if (t >= touchNext) { touchNext = t + (Lite ? .1 : .05); if (!performing && (Overlaps(guest) || Overlaps(bat) || Overlaps(bug) || Overlaps(pal) || Overlaps(mate))) touchLast = t; }
        if (t - touchLast > .12) { touchAt = -1; if (poem.Playing) { poem.Stop(); poemRest = t + 12; } if (poem.Open && t > poemRest) poem.Close(); return; }   // 晃一下离开一瞬间不算分开
        if (touchAt < 0) touchAt = t; if (poemClip == null) poemClip = Task.Run(() => Decoder.Load(Path.Combine(Program.Dir, "吉诗草.mp3")));
        if (t - touchAt > .5 && !poem.Playing && poemClip.IsCompleted && poemClip.Result.Error == null) { poem.Play(poemClip.Result.Pcm, set.Volume / 100.0); poemRest = t + 30; Chants++; }
    }
    public void DropPrizes() { foreach (Prop p in rain.ToArray()) p.Close(); rain.Clear(); rainLeft = 0; fell.Clear(); }
    void PrizeStep(double t, double dt)
    {
        if (rainLeft > 0 && t > rainAt)
        {
            Bitmap[] set1; if (!prizes.TryGetValue(prize, out set1)) { Bitmap one = prize == 0 ? Fit(wheel, 50) : prize == 1 ? Fit(foodImg, 58) : prize == 4 ? Fit(iceImg, 46) : faceImg; prizes[prize] = set1 = new[] { one, Tilt(one, 24), Tilt(one, -31), Tilt(one, -12), Tilt(one, 85) }; }   // 转盘抽中什么就掉什么
            fell.Add(prize);   // Stay：落地后各自随机待一会儿，半衰期 3 秒，平均每 3 秒少一半
            rainAt = t + .07; rainLeft--; Rectangle a = Scr.WorkingArea; Bitmap im = set1[rnd.Next(set1.Length)];
            if (rain.Count > 80) { rain[0].Close(); rain.RemoveAt(0); }
            Prop p = new Prop(im, rnd.Next(a.Left + 40, a.Right - 40), a.Top - im.Height, true) { Stay = Math.Min(20, 3 * Math.Log(1 / (1 - rnd.NextDouble()), 2)), Sink = rnd.Next((int)(26 * dpi)) }; rain.Add(p); p.Show();
        }
        foreach (Prop p in rain.ToArray())
        {
            p.Fall(dt, t, Scr.WorkingArea.Bottom - (int)p.Sink, 1500); double rest = p.RestTime(t) - p.Stay;
            if (rest > .35) { rain.Remove(p); p.Close(); } else if (rest > 0) p.Fade((int)(255 * (.35 - rest) / .35));
        }
    }

    // ---- 铜钱韭菜盒子：5% 的几率，会发光，吃了连抽五次、一下子胖起来 ----
    double coinMargin; bool? coinNext; int eaten; double fatShow, puffAt = -1; public double FatShown { get { return fatShow; } } public void NextIsCoin(bool yes = true) { coinNext = yes; }
    Bitmap[] Coins()
    {
        using (Bitmap body = new Bitmap(Path.Combine(Program.Dir, "铜钱韭菜盒子.png"))) using (Bitmap glow = new Bitmap(Path.Combine(Program.Dir, "铜钱韭菜盒子光.png")))
        {
            double k = 150 * dpi / body.Width; Size s = new Size((int)(body.Width * k), (int)(body.Height * k)); coinMargin = 60 * k - 2;
            return Enumerable.Range(0, 7).Select(i =>
            {
                Bitmap b = new Bitmap(s.Width, s.Height, PixelFormat.Format32bppPArgb);
                using (Graphics g = Pen(b)) using (ImageAttributes a = new ImageAttributes())
                { ColorMatrix m = new ColorMatrix(); m.Matrix33 = .3f + .7f * i / 6; a.SetColorMatrix(m); g.DrawImage(glow, new Rectangle(Point.Empty, s), 0, 0, glow.Width, glow.Height, GraphicsUnit.Pixel, a); g.DrawImage(body, new Rectangle(Point.Empty, s)); }
                return b;
            }).ToArray();
        }
    }
    void Puff() { puffAt = Now; Fat = 5; Fullness = Math.Max(Fullness, 3); voice.Say("吃", 1.5); }   // 先憋一下，再一鼓一鼓地胀起来
    void FatStep(double t, double dt)
    {
        if (puffAt < 0) { fatShow += (Fat - fatShow) * Math.Min(1, dt * 5); if (Math.Abs(Fat - fatShow) < .01) fatShow = Fat; return; }
        double p = t - puffAt; if (p > 1.9) { puffAt = -1; fatShow = Fat; return; }
        double n = Clamp((p - .35) / .36, 0, 4), step = Math.Floor(n), q = n - step; fatShow = p < .35 ? -.9 * Math.Sin(p / .35 * Math.PI) : (step + Back(Math.Min(1, q * 1.8))) * 1.25 + .5 * Math.Exp(-5 * Math.Max(0, p - 1.79)) * Math.Sin(p * 30);
    }

    // ---- 铜钱被抢：道理自己追上去，一半几率截回来；截不到就怪你，怄气不理你 ----
    int heist; double heistAt, sulkUntil = -1; bool heistOver; public int Heist { get { return heist; } set { heist = value; } } public bool Sulking { get { return Now < sulkUntil; } } public int? ForceHeist;
    void StartHeist()
    {
        heist = ForceHeist ?? (rnd.Next(2) == 0 ? 1 : -1); heistAt = Now; heistOver = false; homeX = double.NaN; goal = null; if (!homeward) { scareX = fx; scareY = fy; } homeward = false; Topic("追小偷");
    }
    void HeistStep(double t, double dt)
    {
        if (heist == 0) return;
        if (bat == null || batPhase != 1) { heist = 0; hop = 0; if (!down && !Flying) homeward = true; return; }
        if (down || Flying) return;
        double p = t - heistAt, d = Math.Sqrt((bx - fx) * (bx - fx) + (by - fy + baseH / 2.0) * (by - fy + baseH / 2.0)); Rectangle a = Scr.WorkingArea;
        if (heistOver) { hop = 0; return; }
        bool near = d < Half + bat.W * .45; hop = Math.Abs(Math.Sin(t * 16)) * baseH * .08;
        if (heist > 0) { Rush(bx - batDir * bat.W * .2, Math.Min(a.Bottom, by + baseH / 2.0), 1500, dt); if (near && p > .5 || p > 2.4) { Squash(.4); BatHit(); heist = 0; hop = 0; homeward = true; voice.SayTopic(new Regex("^行了拿下$|^抓你吗我抓$|^欧西给$"), 1.5); } }
        else { Rush(bx - batDir * (bat.W * .5 + Half * 1.1), Math.Min(a.Bottom, by + baseH / 2.0), 900, dt); if (p > 1.5) { heistOver = true; voice.Say("撞", 0); Act("倒下", true); Launch(batDir * 300 * dpi, -500 * dpi); } }   // 差一点点，摔了
    }
    double blameAt = -1, blameCut; int blameStep;
    void Blame() { heist = 0; hop = 0; blameStep = 0; blameAt = Now + .3; Heat = Math.Max(Heat, 80); if (!down && !Flying) homeward = true; }
    void BlameStep(double t)   // 喷你三句，然后扭过头不说话
    {
        if (blameAt < 0 || t < blameAt || down || Flying || homeward || voice.Out.Playing && blameStep > 0 && t < blameCut) return;
        voice.Stop(); blameCut = t + (blameStep == 0 ? 7.9 : 6);   // 那条「我的锅」有二十六秒，念到第一个大停顿为止
        Heat = Math.Max(Heat, 75); lastPoke = t; blameAt = t + .3;
        if (blameStep == 0) { SayFile("你白银觉得是我的锅，那就是我的锅"); Act("变大", true); Shake(); } else if (blameStep < 3) { voice.PlayAngry(1); Act("抖", true); }
        else { blameAt = -1; Heat = 0; sulkUntil = t + 180; bubble.Say("都怪你！不理你了", t, 4, true); return; }
        blameStep++;
    }
    public string State { get { return "怪你第" + blameStep + "步 blameAt " + blameAt.ToString("0.0") + " 现在 " + Now.ToString("0.0") + " 按着" + down + " 飞" + Flying + " 回家" + homeward + " 出声" + voice.Out.Playing + " heist" + heist; } }
    int snubs; void Snub() { double t = Now; Act("抖", true); bubble.Say(snubs++ % 3 == 2 ? "……（拿韭菜盒子来）" : "……", t, 1.8, false); }

    // ---- 只有铜钱韭菜盒子被偷、又没拦下来，才彻底急眼：满屏乱跳十秒，气得躺平，再来怪你 ----
    double furyUntil = -1, furyNext; bool wild; public bool Furious { get { return Now < furyUntil; } } public bool Wild { get { return wild; } }
    void CoinGone(string who)
    {
        double t = Now; stolenToday++; Robbed(who); Feel(-10, "铜钱盒子被偷"); diary.Add("被偷", t); diary.Add("小偷:" + who, t); willDo = null;
        heist = 0; hop = 0; wild = true; furyUntil = t + 10; furyNext = t; Shake();
    }
    void Calm() { furyUntil = rageUntil = -1; wild = false; }   // 有吃的就不气了
    void Stolen(string who, string e = "被偷")   // e：古神打掩护 = 串门的客人帮着偷的
    {
        double t = Now; Robbed(who); stolenToday++; Feel(-5, "韭菜盒子被偷"); willDo = null;   // 普通的盒子：心疼一下，说一句，不发疯
        diary.Add("小偷:" + who, t); if (e != "被偷") diary.Add("被偷", t);   // 台词本里「刚才:被偷」照样算
        if (!Mark(e, false) && e != "被偷" && !Sulking && !Leaving) Tell(Choose("被偷", null, false), false);
    }
    void FuryStep(double t)
    {
        if (furyUntil < 0) return;
        if (t > furyUntil)   // 彻底急眼：最后气得躺平，还在天上就等它落地
        {
            bool ready = !down && !Flying && bomb == null && boom == null && slot == null; if (!ready && t < furyUntil + 8) return;
            furyUntil = -1; wild = false; if (ready) Act("倒下", true); Blame(); blameAt = t + 3; return;
        }
        Heat = 100; lastPoke = Math.Max(lastPoke, t - .8); rageUntil = t + .2;
        if (!voice.Out.Playing) voice.PlayAngry(1);
        if (t < furyNext || down || Flying) return;
        furyNext = t + 1.6; if (rnd.Next(2) == 0) Launch((rnd.Next(2) * 2 - 1) * rnd.Next(900, 1700) * dpi, -rnd.Next(900, 1500) * dpi); else Act("变大", true); Shake();
    }

    // ---- 拿着韭菜盒子逗它：伸着脖子蹦，逗久了扑上来抢 ----
    double crane, craneHop, teased;
    void TeaseStep(double t, double dt)
    {
        Food f = Idle && !asleep && Fullness < 6 ? foods.FirstOrDefault(x => x.Held && !x.Taken) : null; double want = 0, d = 0; if (f != null) { d = Math.Sqrt((f.X - Mouth.X) * (f.X - Mouth.X) + (f.Y - Mouth.Y) * (f.Y - Mouth.Y)); if (d > baseH * 1.9) f = null; }
        if (f != null) { want = Clamp((f.X - fx) / baseH * 26, -20, 20); craneHop = Math.Abs(Math.Sin(t * 8)) * baseH * .1; teased += dt; fussAt = Math.Max(fussAt, t + 30); if (teased > .4 && !voice.Out.Playing) Topic("要吃的"); }
        else { craneHop = 0; teased = Math.Max(0, teased - dt * 2); }
        crane += (want - crane) * Math.Min(1, dt * 9); if (want == 0 && Math.Abs(crane) < .3) crane = 0;
        if (f == null || teased < 2) return;   // 晃两秒就扑
        teased = 0; fx = Clamp(f.X, Scr.WorkingArea.Left + Half, Scr.WorkingArea.Right - Half); Act("跳", true); Eat(f); voice.PlayAngry(1.2); Heat = Math.Max(Heat, 45); lastPoke = t;   // 抢到嘴还要骂
    }

    // ---- 抓着使劲摇：晕了，松手就倒 ----
    int swayDir, swayX = int.MinValue; readonly List<double> sways = new List<double>(); double dizzyUntil = -1, dizzyOk; public bool Dizzy { get { return Now < dizzyUntil; } }
    public void Sway(int x)
    {
        double t = Now; if (swayX == int.MinValue) { swayX = x; swayDir = 0; return; }
        if (Math.Abs(x - swayX) < 50 * dpi) return;
        int dir = Math.Sign(x - swayX); swayX = x; if (dir == swayDir) return;
        swayDir = dir; sways.Add(t); sways.RemoveAll(q => t - q > 2.2);
        if (sways.Count >= 7 && t > dizzyOk) { sways.Clear(); dizzyUntil = t + 6; dizzyOk = t + 12; Feel(-2, "晃晕了"); Topic("晕了"); Act("扭", true); }
    }

    // ---- 闹铃 ----
    readonly List<Scare> scares = new List<Scare>(); readonly Speaker horn = new Speaker(); double alarmLook, missedAt = -1; string missed, scareWords; public bool Scaring { get { return scares.Count > 0; } } public Scare[] Scares { get { return scares.ToArray(); } }
    static string Clock(DateTime a, DateTime now) { return (a.Date == now.Date ? "" : a.Date == now.Date.AddDays(1) ? "明天 " : a.ToString("M月d日 ")) + a.ToString("HH:mm"); }
    public void SetAlarm(DateTime when) { set.Alarms.Add(when); set.Alarms.Sort(); set.Save(); bubble.Say("好的，" + Clock(when, Today()) + " 叫你", Now, 3, false); Act("跳", true); }
    void AskAlarm() { using (AlarmForm f = new AlarmForm(Today())) if (f.ShowDialog() == DialogResult.OK) SetAlarm(f.When); }

    void CheckMissed()   // 关着的时候错过的
    {
        DateTime now = Today(); DateTime[] old = set.Alarms.Where(a => a < now).ToArray(); if (old.Length == 0) return;
        set.Alarms.RemoveAll(a => a < now); set.Save(); missed = "没开我的时候错过了闹铃：\n" + string.Join("、", old.Select(a => Clock(a, now) + (memo["提醒 " + Stamp(a)] == null ? "" : " " + AlarmWords(a))).ToArray()); missedAt = Now + 6;
    }
    void AlarmStep(double t)
    {
        if (missedAt > 0 && t > missedAt && !bubble.Active(t)) { missedAt = -1; bubble.Say(missed, t, 12, false); }
        if (t < alarmLook) return;
        alarmLook = t + .5; DateTime now = Today(); DateTime[] due = set.Alarms.Where(a => a <= now).ToArray(); if (due.Length == 0) return;
        set.Alarms.RemoveAll(a => a <= now); set.Save(); Ring(due[due.Length - 1]);
    }
    public Rectangle[] ScareOn;   // 测试用：别真的盖满屏
    public void Ring(DateTime when)
    {
        if (scares.Count > 0 || Leaving) return;
        ShutMenu();
        string clip = voice.FileOf("哇袄"); Clip c = clip == null ? null : Decoder.Load(clip); voice.Stop(); guestOut.Stop(); string todo = AlarmWords(when); scareWords = (todo ?? when.ToString("HH:mm") + " 到了") + "！点它一下关掉"; bool first = true, tapped = false;
        using (Bitmap face = new Bitmap(Path.Combine(Program.Dir, "跳脸.png")))
            foreach (Rectangle s in ScareOn ?? Screen.AllScreens.OrderByDescending(x => x.Equals(Scr)).Select(x => x.Bounds).ToArray())
            {
                Scare k = new Scare(s, face, scareWords, first ? (Action)(() => { if (c != null && c.Error == null) horn.Play(c.Pcm, set.Volume / 100.0); }) : null); first = false; scares.Add(k);
                k.FormClosed += delegate { scares.Remove(k); tapped |= k.Tapped; if (scares.Count > 0) { scares[0].Close(); return; } horn.Close(); if (IsDisposed || Leaving) return; string at = when.ToString("HH:mm"); if (tapped) Topic("打招呼"); bubble.Say(tapped ? at + (todo == null ? " 啦" : "，" + todo) : at + " 喊过你" + (todo ?? "") + "，没人理我", Now, tapped ? 5 : 3600, false); asleep = false; };
            }
        foreach (Scare k in scares.ToArray()) k.Show();
    }

    void MoreStep(double t, double dt) { BoardStep(); EarStep(t); AlarmStep(t); LaterStep(t); HeistStep(t, dt); BlameStep(t); FuryStep(t); DrawStep(t); ShowStep(t); JoyStep(t); TeaseStep(t, dt); }
    void CloseMore() { foreach (Scare s in scares.ToArray()) { scares.Remove(s); s.Close(); } if (bar != null) { bar.Close(); bar = null; } horn.Close(); bell.Close(); poem.Close(); later.Clear(); draws = 0; showFor = 0; joyUntil = furyUntil = blameAt = puffAt = -1; heist = burst = 0; wild = false; }
}
