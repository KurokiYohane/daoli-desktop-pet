// 说的道理桌宠的后加部分：欧内的手、哇袄演奏、反应表、心情和各种动作。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

// 欧内的手：手腕固定在道理身边，右边那只是镜像
class Hand : Layered
{
    readonly Pix img; readonly int side; readonly float px, py;   // 手腕在图里的位置
    double drewSize = -1, drewAngle; int drewAt;
    protected override bool ClickThrough { get { return true; } }

    public Hand(Bitmap src, int side, int height)   // side：-1 左 1 右
    {
        this.side = side; using (Bitmap b = Scale(src, new Size(height * src.Width / src.Height, height), 0, 0)) { if (side > 0) b.RotateFlip(RotateFlipType.RotateNoneFlipX); img = new Pix(b); }
        px = img.W * .78f; py = img.H * .97f; if (side > 0) px = img.W - px;
        Text = "欧内的手"; Size = new Size((int)(height * 1.9), (int)(height * 1.3));
    }

    // size 0–1.2：从手腕长出来的大小；angle：往外摆多少度
    public void Put(double wristX, double wristY, double size, double angle)
    {
        float cx = Width / 2f, cy = Height * .9f; size = Math.Max(.02, size); double r = side * angle * Math.PI / 180, mx = (img.W / 2f - px) * size, my = (img.H / 2f - py) * size; Moved();
        int x = (int)Math.Round(wristX - cx), y = (int)Math.Round(wristY - cy), now = Environment.TickCount; angle = Math.Round(angle); size = Math.Round(size, 2); r = side * angle * Math.PI / 180; mx = (img.W / 2f - px) * size; my = (img.H / 2f - py) * size;
        bool draw = (size != drewSize || angle != drewAngle) && (!Lite || Math.Abs(now - drewAt) >= 60 || size < .1); Go(x, y, Width, Height, draw); if (!draw) return;
        drewSize = size; drewAngle = angle; drewAt = now;
        unsafe { img.Draw(Canvas(Width, Height), Stride, Width, Height, cx + mx * Math.Cos(r) - my * Math.Sin(r), cy + mx * Math.Sin(r) + my * Math.Cos(r), img.W * size, img.H * size, side * angle, false, null); }
        Flush(Width, Height, 255);
    }
}

// 哇袄音阶：演奏/1.wav … 7.wav，低 / 高 各一套
class Band
{
    static readonly string[] Oct = { "低", "", "高" };
    readonly Task<Clip>[] notes = new Task<Clip>[21];
    readonly Speaker[] outs = Enumerable.Range(0, 4).Select(i => new Speaker()).ToArray(); readonly double[] since = new double[4];
    readonly Stopwatch clock = Stopwatch.StartNew(); double idleAt; bool loaded;

    public void Ready()   // 鼠标一碰到道理就准备好，第一下就能响
    {
        idleAt = clock.Elapsed.TotalSeconds + 20;
        if (!loaded)
        {
            loaded = true;
            for (int i = 0; i < 21; i++) { string f = Path.Combine(Program.Dir, "演奏", Oct[i / 7] + (i % 7 + 1) + ".wav"); notes[i] = Task.Run(() => Decoder.Load(f)); }
        }
        foreach (Speaker s in outs) s.Ready();
    }

    // 60 毫秒内一起按的算和弦；再晚按的接上去，前面的音收掉
    public bool Play(int octave, int key, int sharp, double volume)
    {
        Ready();
        Clip c = notes[octave * 7 + key].Result; if (c.Error != null) return false;
        short[] pcm = c.Pcm; if (sharp > 0 && !sharps.TryGetValue(octave * 7 + key, out pcm)) sharps[octave * 7 + key] = pcm = Up(c.Pcm);
        double t = clock.Elapsed.TotalSeconds; int pick = 0;
        for (int i = 1; i < 4; i++) if (since[i] < since[pick]) pick = i;
        outs[pick].Play(pcm, volume); since[pick] = t;
        for (int i = 0; i < 4; i++) if (i != pick && t - since[i] > .06) outs[i].Stop();
        return true;
    }
    readonly Dictionary<int, short[]> sharps = new Dictionary<int, short[]>();
    static short[] Up(short[] a)   // 高半个音
    {
        double k = Math.Pow(2, 1 / 12.0); short[] b = new short[(int)((a.Length - 1) / k)];
        for (int i = 0; i < b.Length; i++) { double x = i * k; int n = (int)x; b[i] = (short)(a[n] + (a[n + 1] - a[n]) * (x - n)); } return b;
    }
    // 表演：主旋律用哇袄，伴奏用嘟，先混成一整条再放，拍子不会抖
    public static readonly int[] KeyOf = { 0, 0, 1, 1, 2, 3, 3, 4, 4, 5, 5, 6 }; public static readonly bool[] Sharp = { false, true, false, true, false, false, true, false, true, false, true, false };
    readonly Speaker tune = new Speaker(); public bool Tuning { get { return tune.Playing; } } public const int Slot = 26460;   // 演奏/嘟.wav 每 0.6 秒一个音，从 41 到 66
    static void Add(float[] to, short[] a, int from, int n, double at, double vol)
    {
        int i0 = (int)(at * 44100); n = Math.Min(n, Math.Min(a.Length - from, to.Length - i0)); int tail = Math.Min(n, 900);
        for (int i = 0; i < n; i++) to[i0 + i] += (float)(a[from + i] * vol * (i > n - tail ? (n - i) / (double)tail : 1));
    }
    public short[] Mix(Piece p)
    {
        Ready(); float[] m = new float[(int)(p.Len * 44100)]; string f = Path.Combine(Program.Dir, "演奏", "嘟.wav");
        for (int i = 0; i < p.Notes.Count; i++)
        {
            int k = (int)p.Notes[i][1], key = k / 12 * 7 + KeyOf[k % 12]; short[] a = notes[key].Result.Pcm; if (Sharp[k % 12]) a = Up(a);
            double end = i + 1 < p.Notes.Count ? p.Notes[i + 1][0] : p.Len; Add(m, a, 0, (int)((end - p.Notes[i][0]) * 44100) + 400, p.Notes[i][0], 1.15);
        }
        if (File.Exists(f)) { byte[] b = File.ReadAllBytes(f); short[] du = new short[(b.Length - 44) / 2]; Buffer.BlockCopy(b, 44, du, 0, du.Length * 2); foreach (double[] n in p.Low) if (((int)n[2] + 1) * Slot <= du.Length) Add(m, du, (int)n[2] * Slot, Math.Min(Slot, (int)(n[1] * 44100)), n[0], n[3]); }
        int full = (int)(p.Full * 44100); for (int i = full; i < m.Length; i++) { double k = Math.Cos((i - full) / (double)(m.Length - full) * Math.PI / 2); m[i] *= (float)(k * k); }   // 满音量弹够了再淡出
        return m.Select(v => (short)(32767 * Math.Tanh(v / 32767))).ToArray();
    }
    public void Perform(short[] pcm, double volume) { Ready(); foreach (Speaker s in outs) s.Stop(); tune.Play(pcm, volume); }
    public void Hush() { tune.Stop(); }
    public void SetVolume(double v) { tune.SetVolume(v); }
    public int Sounding { get { return outs.Count(s => s.Playing); } }
    public void Stop() { tune.Stop(); foreach (Speaker s in outs) s.Stop(); }
    public void Rest() { if (outs[0].Open && clock.Elapsed.TotalSeconds > idleAt) Close(); }
    public void Close() { tune.Close(); foreach (Speaker s in outs) s.Close(); }
}

// 琴键：演奏时出现在它身前，按到的键会亮，也能用鼠标点、按住划
class Keys : Layered
{
    readonly double[] lit = new double[7]; readonly int[] oct = new int[7]; readonly Action<int> hit; readonly int kw, pad; public readonly int Strip, Tall; int over = -1; string drawn;   // Strip：琴上面那行小字的高　Tall：琴本身的高

    public Keys(Action<int> hit)
    {
        this.hit = hit; kw = (int)(32 * dpi); pad = (int)(7 * dpi); Text = "哇袄琴"; Cursor = Cursors.Hand;
        Strip = (int)(24 * dpi); Tall = (int)(66 * dpi); Size = new Size(kw * 7 + pad * 2, Strip + Tall);
        MouseDown += delegate(object o, MouseEventArgs e) { over = -1; if (e.Button == MouseButtons.Left) Slide(e); };
        MouseMove += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Slide(e); };
    }
    void Slide(MouseEventArgs e) { int i = e.X < pad || e.Y < Strip ? -1 : (e.X - pad) / kw; if (i < 0 || i > 6 || i == over) return; over = i; hit(i); }
    public void Light(int key, int octave, double t) { lit[key] = t + .22; oct[key] = octave; }

    public int Hold; public bool Free;   // Hold：按住 9 是 -1，按住 0 是 1　Free：你在弹，才写怎么按
    public void Draw(double t)
    {
        string key = Hold + (Free ? "f" : "") + string.Join("", lit.Select((v, i) => t < v ? "" + (oct[i] + 1) : "0").ToArray());
        if (key == drawn) return;
        drawn = key;
        using (Bitmap b = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb)) using (Graphics g = Pen(b)) using (StringFormat c = new StringFormat())
        using (Font f = new Font("Microsoft YaHei UI", 19 * dpi, FontStyle.Bold, GraphicsUnit.Pixel)) using (GraphicsPath box = Round(new RectangleF(1, Strip + 1, Width - 3, Tall - 3), 16 * dpi)) using (Brush blue = new SolidBrush(Color.FromArgb(16, 82, 214)))
        {
            c.Alignment = StringAlignment.Center; c.LineAlignment = StringAlignment.Center; g.FillPath(blue, box);
            if (Free) using (Font tiny = new Font("Microsoft YaHei UI", 12.5f * dpi, FontStyle.Bold, GraphicsUnit.Pixel)) using (Brush green = new SolidBrush(Color.FromArgb(0, 170, 34)))
                for (int i = 0; i < 2; i++)
                {
                    RectangleF r = new RectangleF(1 + i * (Width / 2f), 1, Width / 2f - 4, Strip - 4 * dpi);
                    using (GraphicsPath p = Round(r, 9 * dpi)) g.FillPath(Hold == i * 2 - 1 ? green : blue, p); g.DrawString(i == 0 ? "按住 9 低八度" : "按住 0 高八度", tiny, Brushes.White, r, c);
                }
            for (int i = 0; i < 7; i++)
            {
                bool on = t < lit[i]; float down = on ? 3 * dpi : 0;
                RectangleF r = new RectangleF(pad + i * kw + 1.5f * dpi, Strip + pad + down, kw - 3 * dpi, Tall - pad * 2);
                using (GraphicsPath p = Round(r, 8 * dpi)) using (Brush k = new SolidBrush(on ? Color.FromArgb(0, 200, 40) : Color.White)) g.FillPath(k, p);
                RectangleF text = r; text.Inflate(6 * dpi, 0); g.DrawString("" + (i + 1), f, on ? Brushes.White : blue, text, c);
                if (on && oct[i] != 1) g.FillEllipse(Brushes.White, r.X + r.Width / 2 - 3 * dpi, oct[i] == 2 ? r.Y + 5 * dpi : r.Bottom - 11 * dpi, 6 * dpi, 6 * dpi);   // 简谱的高低音点
            }
            Push(b, 255);
        }
    }
}

// 鼠标放到它身上时，头右边冒出来的小牌子：我来弹
class Stage : Layered
{
    readonly int row; bool over; string drawn;
    public Stage(Action click)
    {
        row = (int)(30 * dpi); Text = "才艺"; Cursor = Cursors.Hand; Size = new Size((int)(96 * dpi), row);
        MouseDown += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left) click(); };
        MouseMove += delegate { over = true; }; MouseLeave += delegate { over = false; };
    }
    public void Draw(bool open)
    {
        string key = over + "," + open; if (key == drawn) return; drawn = key;
        using (Bitmap b = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb)) using (Graphics g = Pen(b)) using (StringFormat c = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
        using (Font f = new Font("Microsoft YaHei UI", 15 * dpi, FontStyle.Bold, GraphicsUnit.Pixel)) using (Brush blue = new SolidBrush(Color.FromArgb(16, 82, 214)), green = new SolidBrush(Color.FromArgb(0, 170, 34)))
        {
            RectangleF r = new RectangleF(1, 1, Width - 3, row - 3); float x = r.X + 9 * dpi, y = r.Y + r.Height / 2;
            using (GraphicsPath p = Round(r, 14 * dpi)) using (Pen e = new Pen(Color.White, 2 * dpi)) { g.FillPath(over ? green : blue, p); g.DrawPath(e, p); }
            for (int k = 0; k < 3; k++) g.FillRectangle(Brushes.White, x + k * 6 * dpi, y - 7 * dpi, 5 * dpi, 14 * dpi);   // 三个琴键
            g.DrawString(open ? "收起琴" : "我来弹", f, Brushes.White, new RectangleF(x + 20 * dpi, r.Y, r.Width, r.Height), c);
            Push(b, 255);
        }
    }
}

// 道理的反应.txt
class Table
{
    public class Reply { public string Topic; public string[] Acts; }
    readonly string path; DateTime stamp; double nextLook;
    public Dictionary<string, Regex> Topics, Apps; public Dictionary<string, Reply> When; public List<KeyValuePair<Regex, string[]>> Say; public Dictionary<string, string> Songs; public List<God> Gods; public string[] Shapes;
    public List<string[]> Links;   // [古神关系] 每行：关系, 名字, 名字…
    public static readonly string[] Kinds = { "一家", "好友", "冤家", "跟班" };
    public readonly List<string> Bad = new List<string>();   // 看不懂的行，跳过

    public Table(string path) { this.path = path; Read(); }

    public void Refresh(double t)   // 存盘后自动重读
    {
        if (t < nextLook) return;
        nextLook = t + 3;
        if (File.GetLastWriteTimeUtc(path) != stamp) Read();
    }

    void Read()
    {
        string[] lines;
        try { DateTime now = File.GetLastWriteTimeUtc(path); lines = File.ReadAllLines(path); stamp = now; }
        catch (IOException) { lines = null; }
        catch (UnauthorizedAccessException) { lines = null; }
        if (lines == null && Topics != null) return;   // 正在存盘：先用旧的，过会儿再读
        Topics = new Dictionary<string, Regex>(); Apps = new Dictionary<string, Regex>(); When = new Dictionary<string, Reply>(); Say = new List<KeyValuePair<Regex, string[]>>(); Songs = new Dictionary<string, string>(); Gods = new List<God>(); Shapes = new string[0]; Links = new List<string[]>(); Bad.Clear();
        string part = "";
        foreach (string raw in lines ?? new string[0])
        {
            string s = raw.Trim('\uFEFF', ' ', '\t', '\u3000');
            if (s == "" || s[0] == '#') continue;
            if (s[0] == '[') { part = s.Trim('[', ']', ' '); continue; }
            if (part == "变身") { Shapes = Shapes.Concat(Split(s)).ToArray(); continue; }
            int i = part == "说到" ? s.LastIndexOf('=') : s.IndexOf('=');
            if (i < 1) { Bad.Add(s); continue; }
            string a = s.Substring(0, i).Trim(), b = s.Substring(i + 1).Trim();
            try
            {
                if (part == "语音分类") Topics[a] = Words(b);
                else if (part == "认程序") Apps[a] = Words(b);
                else if (part == "说到") Say.Add(new KeyValuePair<Regex, string[]>(Words(a), Split(b)));
                else if (part == "会弹的曲子") Songs[a] = b;
                else if (part == "古神") Gods.Add(GodOf(a, b));
                else if (part == "古神关系") { string[] who = Split(a).Distinct().ToArray(); if (who.Length < 2 || !Kinds.Contains(b)) throw new ArgumentException(); Links.Add(new[] { b }.Concat(who).ToArray()); }
                else if (part == "什么时候")
                {
                    Match say = Regex.Match(b, @"说[:：]\s*(\S+)"), act = Regex.Match(b, @"做[:：]\s*(.*?)(?=说[:：]|$)");
                    When[a] = new Reply { Topic = say.Success ? say.Groups[1].Value : null, Acts = act.Success ? Split(act.Groups[1].Value) : new string[0] };
                }
                else Bad.Add(s);
            }
            catch (ArgumentException) { Bad.Add(s); }
        }
    }
    // 名字 = 说到什么会来 / 怎么来 / 头朝哪边 / 多大 / 道理回什么 / 性格
    static God GodOf(string name, string s)
    {
        string[] p = s.Split('/').Select(x => x.Trim()).Concat(new[] { "", "", "", "", "", "" }).ToArray(); double size;
        if (!File.Exists(Creature.PathOf(name, ".pet")) || !"走爬飞游冒飘".Contains(p[1]) || p[1].Length != 1) throw new ArgumentException();
        return new God { Name = name, Temper = Pet.Tempers.Contains(p[5]) ? p[5] : null, Words = p[0] == "" ? null : Words(p[0]), Way = p[1], Face = p[2] == "左" ? -1 : p[2] == "右" ? 1 : 0,
            Size = double.TryParse(p[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out size) && size > .1 && size < 4 ? size : 1, Reply = p[4] == "" ? null : Words(p[4]) };
    }
    static Regex Words(string s) { s = s.Trim('|', ' '); if (s == "") throw new ArgumentException(); return new Regex(s, RegexOptions.IgnoreCase); }
    static string[] Split(string s) { return s.Split(new[] { ' ', '\t', '\u3000', ',', '，', '、' }, StringSplitOptions.RemoveEmptyEntries); }

    // 1155665- → 每个音：八度、键（-1 是停）、几拍
    public static List<double[]> Tune(string s)
    {
        List<double[]> r = new List<double[]>(); double beat = 1;
        foreach (char ch in s)
        {
            double[] end = r.Count > 0 ? r[r.Count - 1] : null;
            if (ch >= '0' && ch <= '7') r.Add(new double[] { 1, ch - '1', beat });
            else if (ch == '(' || ch == '（') beat = .5;
            else if (ch == ')' || ch == '）') beat = 1;
            else if (end == null) continue;
            else if (ch == '\'' || ch == '’') end[0] = 2;
            else if (ch == ',' || ch == '，') end[0] = 0;
            else if (ch == '-') end[2]++;
            else if (ch == '~') end[2] += .5;
        }
        return r;
    }
}

// 看电脑在干什么。只在本机看前台是哪个程序、多久没动过键鼠、CPU 忙不忙、插没插电，不记录也不外传
class Senses
{
    [StructLayout(LayoutKind.Sequential)] struct LastInput { public int Size; public uint Time; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput i);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr w, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr w, out int pid);
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);

    IntPtr front; string app; readonly Queue<double> switches = new Queue<double>(); long lastIdle, lastAll; int busy;
    public string Program = ""; public int Minutes(double t) { return (int)((t - workFrom) / 60); }   // 正在用哪个程序、连着用了多久
    PowerLineStatus power = SystemInformation.PowerStatus.PowerLineStatus; double workFrom; bool first = true;
    public bool Away, Viewing;   // Viewing：正看着视频，手不动也不算走开

    public static uint LastTick() { LastInput i = new LastInput(); i.Size = 8; return GetLastInputInfo(ref i) ? i.Time : 0; }   // 上次动键盘鼠标是什么时候，只有时间
    static double IdleSeconds()
    {
        LastInput i = new LastInput(); i.Size = 8;
        return GetLastInputInfo(ref i) ? unchecked((uint)Environment.TickCount - i.Time) / 1000.0 : 0;
    }

    // 每秒看一次，返回这一秒发生的事
    public List<string> Look(double t, Table table, DateTime now)
    {
        List<string> r = new List<string>(); double idle = IdleSeconds();
        if (!Away && idle > 300 && !Viewing) { Away = true; r.Add("你走开了"); }
        else if (Away && idle < 5) { Away = false; workFrom = t; r.Add("你回来了"); }
        if (t - workFrom > 90 * 60 && !Away) { workFrom = t; r.Add("坐太久了"); }

        IntPtr w = GetForegroundWindow();
        if (w != front && w != IntPtr.Zero)
        {
            front = w; switches.Enqueue(t);
            string name = Name(w), on = Which(table, name), exe = name.Split('\n')[0]; if (exe != "" && exe != "explorer" && exe != Process.GetCurrentProcess().ProcessName) Program = exe;
            if (on != null && on != app && !first) r.Add("打开" + on);
            if (on != null) app = on;
        }
        while (switches.Count > 0 && t - switches.Peek() > 20) switches.Dequeue();
        if (switches.Count >= 10) { switches.Clear(); r.Add("乱切窗口"); }

        long a, k, u;
        if (GetSystemTimes(out a, out k, out u))
        {
            if (lastAll > 0 && k + u > lastAll) busy = (a - lastIdle) * 100 / (k + u - lastAll) < 6 ? busy + 1 : 0;
            lastIdle = a; lastAll = k + u;
            if (busy >= 15) { busy = 0; r.Add("电脑很卡"); }
        }
        PowerLineStatus p = SystemInformation.PowerStatus.PowerLineStatus;
        if (p != power) { if (p == PowerLineStatus.Offline) r.Add("拔掉电源"); else if (p == PowerLineStatus.Online) r.Add("插上电源"); power = p; }
        if (now.DayOfWeek == DayOfWeek.Friday && now.Hour >= 19 && now.Hour < 23) r.Add("周五晚上");
        if (now.Hour >= 3 && now.Hour < 5 && idle < 60) r.Add("凌晨还在");
        first = false; return r;
    }

    public static string Which(Table table, string name) { foreach (KeyValuePair<string, Regex> a in table.Apps) if (a.Value.IsMatch(name)) return a.Key; return null; }

    static string Name(IntPtr w)
    {
        int pid; GetWindowThreadProcessId(w, out pid); StringBuilder s = new StringBuilder(300); GetWindowText(w, s, 300);
        try { using (Process p = Process.GetProcessById(pid)) return p.ProcessName + "\n" + s; }
        catch (ArgumentException) { return "\n" + s; }
        catch (InvalidOperationException) { return "\n" + s; }
    }
}

partial class Pet
{
    // ---- 欧内的手：从两边一起长出来，对着挥 ----
    Hand[] hands; double handsAt, handsEnd;
    public Hand[] HandWindows { get { return hands; } }

    public void Hands(double seconds)
    {
        double t = Now;
        if (hands != null) { if (t < handsEnd - .3) { handsEnd = Math.Max(handsEnd, t + seconds); return; } DropHands(); }
        int h = (int)(baseH * .92);
        hands = new[] { new Hand(handImg, -1, h), new Hand(handImg, 1, h) };
        handsAt = t; handsEnd = t + seconds; HandsStep(t);
        foreach (Hand each in hands) { each.TopMost = set.Top; each.Show(); }
    }

    void DropHands() { if (hands != null) foreach (Hand h in hands) h.Close(); hands = null; }

    void HandsStep(double t)
    {
        if (hands == null) return;
        if (t > handsEnd) { DropHands(); return; }
        double a = t - handsAt, b = handsEnd - t, q = a / .45 - 1, grow = q < 0 ? 1 + 2.7 * q * q * q + 1.7 * q * q : 1;
        if (b < .3) grow *= b / .3;
        double wave = 4 + 15 * Math.Sin(a * 10) * Math.Min(1, a / .5), half = BaseW * FatScale / 2;
        // 贴着屏幕边时两边一起往里收，始终对称
        Rectangle r = Scr.Bounds; double gap = Math.Max(half * .5, Math.Min(half * 1.22, Math.Min(fx - r.Left, r.Right - fx) - baseH * .5));
        hands[0].Put(lookX - gap, lookY - baseH * .1, Math.Max(0, grow), wave);
        hands[1].Put(lookX + gap, lookY - baseH * .1, Math.Max(0, grow), wave);
    }

    // ---- 哇袄演奏：鼠标放在它身上按 1–7，按住 9 低八度，按住 0 高八度（Shift 高、Ctrl 低也行） ----
    public readonly Band band = new Band(); public readonly Keys keys; public readonly List<string> NoteLog = new List<string>();
    bool armed; double lastNote = -99, leftAt; int played; int tuneAt; bool performing;
    public bool Performing { get { return performing; } }
    bool Playing { get { return Now - lastNote < 2 || performing; } }
    public int Armed { get; private set; }

    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr w, int id, int mod, int key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr w, int id);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);

    // 只在鼠标放在它身上时接管数字键，移开就还给别的程序
    public void Arm(bool on)
    {
        if (on == armed) return;
        armed = on; Armed = 0;
        for (int o = 0; o < 3; o++) for (int k = 0; k < 7; k++)
        {
            int id = 100 + o * 10 + k, mod = 0x4000 | (o == 0 ? 2 : o == 2 ? 4 : 0);   // NOREPEAT | CONTROL / SHIFT
            if (!on) UnregisterHotKey(Handle, id); else if (RegisterHotKey(Handle, id, mod, 0x31 + k)) Armed++;
            if (o != 1) continue;
            if (!on) UnregisterHotKey(Handle, id + 50); else if (RegisterHotKey(Handle, id + 50, mod, 0x61 + k)) Armed++;   // 小键盘
        }
        for (int k = 0; k < 4; k++) if (!on) UnregisterHotKey(Handle, 190 + k); else RegisterHotKey(Handle, 190 + k, 0x4000, HoldKeys[k]);   // 占着，按住的时候才不会打进别的程序
        if (on) band.Ready();
    }
    static readonly int[] HoldKeys = { 0x39, 0x69, 0x30, 0x60 };   // 9、小键盘 9、0、小键盘 0
    public int? ForceHold;   // 测试用
    int Hold { get { if (ForceHold != null) return ForceHold.Value; if (!armed) return 0; return (GetAsyncKeyState(0x39) < 0 || GetAsyncKeyState(0x69) < 0 ? -1 : 0) + (GetAsyncKeyState(0x30) < 0 || GetAsyncKeyState(0x60) < 0 ? 1 : 0); } }
    int Octave(int o) { return Math.Max(0, Math.Min(2, o + Hold)); }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312)
        {
            int id = (int)m.WParam - 100; if (id >= 50) id -= 50;
            if (id >= 0 && id < 30 && id % 10 < 7) { Note(Octave(id / 10), id % 10, true); return; }
        }
        if (m.Msg == 0xFF) Mouse1();   // 只订了鼠标，键盘的消息不会来
        base.WndProc(ref m);
    }

    public void Note(int octave, int key, bool byYou, int sharp = 0, bool mute = false)
    {
        if (Leaving) return;
        double t = Now;
        if (byYou) { performing = false; if (voice.Out.Playing) { voice.Stop(); bubble.Hush(t); } }
        if (!mute && !band.Play(octave, key, sharp, set.Volume / 100.0)) return;
        if (t - lastNote > 2.5) played = 0;
        lastNote = t; if (byYou) { played++; Counted("弹音", 1); Serenade(t); } ChoirNote(octave, key);
        NoteLog.Add("低 高"[octave] + "" + (key + 1) + (sharp > 0 ? "#" : ""));
        asleep = false; Wait();
        keys.Light(key, octave, t); Squash(.2 - (key + (octave - 1) * 7) * .035);   // 低音压扁，高音拉长
        KeysStep(t);
    }

    // ---- 表演才艺：只有喂韭菜盒子和中奖以后才演。从 表演才艺midi 里随便挑一首的一段，满音量 7 秒，铜钱换来的 20 秒，后面再淡出 ----
    public const double ShowChance = .4; double showFor; bool showSay; Task<Piece> next; Piece piece; double pieceAt; public Piece Song { get { return piece; } } public double Showing { get { return showFor; } } public bool? ForceShow;   // 测试用
    // 先记着，等嘴里的吃完、话说完、转盘抽完再演
    void Show(double sec, bool say)
    {
        showFor = Math.Max(showFor, sec); showSay |= say; double len = showFor; Random r = new Random(rnd.Next());
        band.Ready(); next = Task.Run(() => { Piece p = Midi.Random(len, r) ?? Old(r); if (p != null) p.Pcm = band.Mix(p); return p; });
    }
    // 主人给了首新歌：收下，马上弹 20 秒
    public Piece Learnt; public void LearnSong(string[] files)
    {
        if (Leaving || Sulking) { if (Sulking) Snub(); return; } StopShow(); band.Stop(); voice.Stop(); script.Clear(); bubble.Say("新歌？我看看谱…", Now, 6, false); Act("扭", true); Random r = new Random(rnd.Next()); int took = 0; string bad = null; band.Ready();
        Task.Run(() => { try { Piece p = Midi.Import(files, 20, r, out took); if (p != null) p.Pcm = band.Mix(p); return p; } catch (Exception e) { bad = e.Message; return null; } }).ContinueWith(k =>
        {
            if (Leaving || IsDisposed) return; Piece p = Learnt = k.Result; bubble.Hush(Now);
            if (p == null) { bubble.Say(bad == null ? "这谱我看不懂，里面没有能弹的旋律" : "收不下：" + bad, Now, 5, true); Act("抖", true); return; }
            bubble.Say("收下了" + (took > 1 ? " " + took + " 首" : "") + "，弹给你听", Now, 1.6, false); Feel(3, "有新歌"); TaskCompletionSource<Piece> d = new TaskCompletionSource<Piece>(); d.SetResult(p); next = d.Task; showFor = p.Full; showSay = false;
        }, TaskScheduler.FromCurrentSynchronizationContext());
    }
    public void AskSong() { using (OpenFileDialog f = new OpenFileDialog { Title = "挑几首 MIDI 给它弹", Filter = "MIDI|*.mid;*.midi;*.zip", Multiselect = true }) if (f.ShowDialog() == DialogResult.OK) LearnSong(f.FileNames); }
    Piece Old(Random r)   // 没有 MIDI 时弹反应表里的曲子
    {
        if (table.Songs.Count == 0) return null; KeyValuePair<string, string> k = table.Songs.ElementAt(r.Next(table.Songs.Count)); Piece p = new Piece { Title = k.Key }; double at = 0;
        foreach (double[] n in Table.Tune(k.Value)) { if (n[1] >= 0) p.Notes.Add(new[] { at, n[0] * 12 + Array.IndexOf(Band.KeyOf, (int)n[1]) }); at += n[2] * .4; } p.Full = p.Len = at; return p;
    }
    void StopShow() { performing = false; showFor = 0; showSay = false; }
    void ShowStep(double t)
    {
        if (showFor <= 0 || performing || draws > 0 || t < chewUntil + .2 || slot != null || bell.Playing || voice.Out.Playing || script.Count > 0 || bomb != null || boom != null || down || Flying || Fleeing || Scared || heist != 0 || blameAt > 0 || thinking != null || answer != null || bat != null) return;
        if (showSay) Topic("才艺"); performing = true; piece = null; showFor = 0; showSay = false; asleep = false;
    }

    void PerformStep(double t)
    {
        if (!performing) { if (band.Tuning) band.Hush(); return; }
        if (piece == null)
        {
            if (voice.Out.Playing || t - lastNote < .5 || !next.IsCompleted) return;
            piece = next.Result; if (piece == null) { performing = false; return; }
            tuneAt = 0; pieceAt = t; band.Perform(piece.Pcm, set.Volume / 100.0); bubble.Say("♪ " + piece.Title, t, Math.Min(4, piece.Len), false);
        }
        lastNote = Math.Max(lastNote, t - 1);   // 长音里琴和伴唱都不收
        if (t >= pieceAt + piece.Len) { performing = false; band.Stop(); Act("跳", true); return; }
        while (tuneAt < piece.Notes.Count && t >= pieceAt + piece.Notes[tuneAt][0])
        {
            double[] n = piece.Notes[tuneAt++]; if (t - pieceAt - n[0] > .15 && tuneAt < piece.Notes.Count) continue;   // 卡了一下就跳过去，别挤在一起
            int k = (int)n[1]; Note(k / 12, Band.KeyOf[k % 12], false, Band.Sharp[k % 12] ? 1 : 0, true);
        }
    }

    void KeysStep(double t)
    {
        if (Leaving || t > pianoUntil && t - lastNote > (armed ? 5 : 1.8)) { pianoUntil = -1; if (keys.Visible) keys.Hide(); return; }
        Rectangle a = Scr.Bounds;
        Point p = new Point((int)(lookX - keys.Width / 2), (int)Math.Min(lookY - keys.Tall * .72, a.Bottom - keys.Tall) - keys.Strip);
        p.X = Math.Max(a.Left, Math.Min(a.Right - keys.Width, p.X));
        if (keys.Location != p) keys.Location = p;
        if (!keys.Visible) { keys.TopMost = set.Top; keys.Show(); }
        keys.Free = !performing; keys.Hold = performing ? 0 : Hold; keys.Draw(t);
    }

    // 「我来弹」的小牌子：鼠标停半秒出来，移开一会儿就收
    public readonly Stage stage; double overFrom = -1, stageUntil = -1, pianoUntil = -1; public bool Hovering;
    public void StageClick()
    {
        double t = Now; if (Leaving) return; if (Sulking) { Snub(); return; }
        if (keys.Visible && !performing) { pianoUntil = -1; lastNote = -99; played = 0; return; }
        if (performing) band.Stop(); StopShow(); band.Ready(); pianoUntil = t + 15; asleep = false; bubble.Say("点琴键，或者按 1–7", t, 4, false);
    }
    void StageStep(double t, bool on)
    {
        if (!on) overFrom = -1; else if (overFrom < 0) overFrom = t;
        bool quiet = !Leaving && !down && !Flying && !Fleeing && !Scared && slot == null && !MenuOpen && !foods.Any(f => f.Held);
        if (on && t - overFrom > .5) stageUntil = t + .9;
        if (!quiet || t > stageUntil) { if (stage.Visible) stage.Hide(); if (!quiet) stageUntil = -1; return; }
        Rectangle a = Scr.Bounds; double half = BaseW * FatScale / 2; Point p = new Point((int)(lookX + half * .62), (int)(lookY - baseH * bodyK + 6 * dpi));
        if (p.X + stage.Width > a.Right) p.X = (int)Math.Max(a.Left, lookX - half - stage.Width * .8);   // 右边没地方就挂到左边，在轮椅下面
        if (p.X < lookX) p.Y += cube.Height; p.Y = Math.Max(a.Top, Math.Min(a.Bottom - stage.Height, p.Y));
        if (stage.Location != p) stage.Location = p; stage.Draw(keys.Visible && !performing);
        if (!stage.Visible) { stage.TopMost = set.Top; stage.Show(); }
    }

    Point stareAt; double stareFrom;
    public string Under(Point c) { IntPtr w = WindowFromPoint(c); System.Text.StringBuilder s = new System.Text.StringBuilder(200); GetClassName(w, s, 200); return "鼠标 " + c + "，它在 " + Bounds + "，鼠标底下是 " + (w == Handle ? "它" : s.ToString()); }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr w, System.Text.StringBuilder s, int n);
    void HoverStep(double t)
    {
        Point c = Cursor.Position; bool near = Bounds.Contains(c) || keys.Visible && keys.Bounds.Contains(c) || stage.Visible && stage.Bounds.Contains(c); IntPtr w = near ? WindowFromPoint(c) : IntPtr.Zero;   // 鼠标不在附近就不用问系统
        bool on = !Leaving && !down && (w == Handle || keys.Visible && w == keys.Handle || stage.Visible && w == stage.Handle || Hovering);
        StageStep(t, on);
        if (on) leftAt = t;
        if (on != armed && (on || t - leftAt > .25)) Arm(on);
        if (!on || c != stareAt || Playing) { stareAt = c; stareFrom = t; }
        else if (t - stareFrom > 5) { stareFrom = t + 60; Happen("盯着它看"); }
    }

    // ---- 动作 ----
    static readonly Dictionary<string, double> PoseLen = new Dictionary<string, double> {
        { "跳", .95 }, { "哈欠", 2.8 }, { "抖", .8 }, { "扭", 1.8 }, { "转圈", 1 }, { "变大", 1.2 }, { "飘起来", 3 }, { "冲刺", 1.3 }, { "倒下", 2.8 }, { "冻住", 2.5 }, { "变灰", 3 }, { "古神附体", 3 },
        { "爱心", 2.9 }, { "问号", 2.2 }, { "乌云", 3.2 }, { "墨镜", 3.2 }, { "发芽", 4 }, { "二叉树", 3.4 }, { "皇冠", 3.2 }, { "护盾", 3 }, { "冒金星", 2.8 }, { "白旗", 2.8 }, { "扫码", 4.5 }, { "起浪", 2.8 }, { "回城", 3 }, { "闪现", 1.75 },
        { "封神", 3.4 }, { "分析", 4 }, { "冒汗", 2 }, { "金身", 3.8 }, { "卡住", 2.8 }, { "打码", 2.6 }, { "变小", 2.6 }, { "走位", 1.6 }, { "溜走", 3.2 },
        { "看鼠标", 6 }, { "伸懒腰", 3.4 }, { "张望", 4.5 }, { "摇晃", 7 }, { "打盹", 9 }, { "颠盒子", 5.6 }, { "推轮椅", 5 }, { "溜达", 9 } };   // 最后这行是没人管的时候自己待着做的
    static readonly string[] Still = { "冻住", "金身", "墨镜", "卡住" };   // 这几样演的时候画面定格
    static readonly string[] Deeds = { "睡觉", "红温", "震屏", "欧内的手", "掉韭菜盒子", "转轮椅", "原子弹", "转盘", "召唤", "串门", "变身", "蚊子", "脯蝠", "追道理" };
    public static string[] Poses { get { return PoseLen.Keys.ToArray(); } }
    static string[] Cut(string act) { return act.TrimEnd('?', '？').Split(new[] { ':', '：' }, 2); }   // 召唤:哈比虾 → 召唤、哈比虾
    public static bool Known(string act) { act = Cut(act)[0]; return PoseLen.ContainsKey(act) || Deeds.Contains(act); }

    class Look { public double X, Y, Angle, Size = 1, Grey, Ice, Purple, Shake, Gold; public bool Mosaic; }
    readonly Dictionary<string, double> poses = new Dictionary<string, double>(); int dashDir = 1;
    double lookX, lookY, bigAt = -99, spin, spinFast = -1, zzz, sleepAt; bool asleep, sleptAway;
    public bool Asleep { get { return asleep; } }
    public bool Posing { get { return poses.Count > 0; } }
    bool Frozen { get { return poses.Keys.Any(k => Still.Contains(k)); } }

    // quiet：话已经说过了，动作不再另外配音
    public void Act(string name, bool quiet)
    {
        if (Leaving) return;
        double t = Now; if ((name.EndsWith("?") || name.EndsWith("？")) && rnd.Next(2) == 0) return;   // 带问号的一半几率做
        string[] cut = Cut(name); name = cut[0]; string who = cut.Length > 1 ? cut[1] : null;
        if (PoseLen.ContainsKey(name)) { if (name == "冲刺" || name == "闪现" || name == "溜走") dashDir = fx < Scr.Bounds.Left + Scr.Bounds.Width / 2 ? 1 : -1; if (name == "墨镜") aniTime = 0; if (who == null) actWord.Remove(name); else actWord[name] = who.Trim(); poses[name] = t; }
        else if (name == "欧内的手") Hands(3.4);
        else if (name == "掉韭菜盒子") { if (set.Drop && t - lastFood > 30) DropFood(); }   // 刚掉过就不再掉
        else if (name == "召唤" || name == "串门") { if (set.Gods) Called(who, false); }   // 菜单里关了古神，说到也不来
        else if (name == "变身") Turn(who);
        else if (name == "蚊子") Mosquito();
        else if (name == "脯蝠") { if (set.Gods) Steal("Puff脯蝠"); }
        else if (name == "追道理") { if (set.Gods) Called(who ?? (guest == null && lately.Count > 0 ? lately[lately.Count - 1] : null), true); }
        else if (name == "震屏") Shake();
        else if (name == "红温") { Heat = Math.Max(Heat, 60); lastPoke = t; }
        else if (name == "转轮椅") spinFast = t + 3;
        else if (name == "睡觉") { asleep = true; sleptAway = senses.Away; sleepAt = t; zzz = t; }
        else if ((name == "原子弹" || name == "转盘") && Idle && t - bigAt > 40) { bigAt = t; if (name == "转盘") AllIn(Lucky(), quiet); else Nuke(quiet); }
    }

    Look LookNow(double t)
    {
        Look k = new Look();
        foreach (string s in poses.Keys.ToArray()) if (t - poses[s] > PoseLen[s]) poses.Remove(s);
        foreach (KeyValuePair<string, double> e in poses)
        {
            double a = t - e.Value, p = a / PoseLen[e.Key], arc = Math.Sin(Math.PI * p), hold = Math.Max(0, Math.Min(1, Math.Min(p, 1 - p) * 6)), ease = p * p * (3 - 2 * p);
            switch (e.Key)
            {
                case "跳": k.Y -= Math.Abs(Math.Sin(p * Math.PI * 2)) * baseH * (p < .5 ? .38 : .18); break;
                case "哈欠": { double up = Math.Sin(Math.PI * Math.Min(1, p / .62)), sag = p < .62 ? 0 : Math.Sin(Math.PI * (p - .62) / .38); k.Size *= 1 + .13 * up - .05 * sag; k.Angle += 9 * sag - 13 * up; k.Grey = Math.Max(k.Grey, .25 * hold); break; }   // 往后仰、撑大，再蔫下去
                case "抖": k.Shake += 7 * dpi * (1 - p); break;
                case "扭": k.Angle += Math.Sin(a * 9) * 13 * hold; break;
                case "转圈": k.Angle += 360 * ease; k.Y -= arc * baseH * .25; break;
                case "变大": k.Size *= 1 + .5 * hold + .05 * Math.Sin(a * 30) * hold; break;
                case "飘起来": k.Y -= arc * baseH * .9; k.X += Math.Sin(a * 3) * baseH * .12 * hold; k.Angle += Math.Sin(a * 3 + 1) * 9 * hold; break;
                case "冲刺": k.X += dashDir * arc * Math.Min(baseH * 2.6, Scr.Bounds.Width * .4); k.Angle += dashDir * Math.Cos(Math.PI * p) * 16 * hold; break;
                case "倒下": k.Angle += 90 * (p < .15 ? Math.Pow(p / .15, 2) : p > .85 ? (1 - p) / .15 : 1); k.Grey = Math.Max(k.Grey, .75 * hold); break;
                case "冻住": k.Ice = hold; break;
                case "变灰": k.Grey = Math.Max(k.Grey, hold); break;
                // 配台词的
                case "乌云": k.Grey = Math.Max(k.Grey, .5 * hold); k.Size *= 1 - .06 * hold; break;
                case "墨镜": k.Angle -= 5 * hold; k.Y -= a > .5 && a < .65 ? -baseH * .02 : 0; break;
                case "皇冠": k.Y -= p > .85 ? 0 : Math.Abs(Math.Sin(p * Math.PI * 4)) * baseH * .3; break;
                case "护盾": k.Shake += 2 * dpi * hold; break;
                case "冒金星": k.Angle += Math.Sin(a * 6) * 10 * hold; break;
                case "起浪": k.Y -= Math.Sin(Math.PI * p) * baseH * .16 + Math.Sin(a * 5) * baseH * .03 * hold; k.Angle += Math.Sin(a * 3.4) * 13 * hold; break;
                case "回城": k.Y -= p < .78 ? hold * baseH * .1 : 0; if (p >= .78 && p < .9) k.Shake += 6 * dpi; break;
                case "闪现": if (a > .12 && a < 1.4) k.X += dashDir * Math.Min(baseH * 1.5, Scr.Bounds.Width * .3); break;
                case "封神": k.Y -= Math.Min(1, hold * 1.2) * baseH * (.45 + .03 * Math.Sin(a * 3)); k.Size *= 1 + .2 * hold; break;
                case "分析": k.Angle += 9 * hold; break;
                case "冒汗": k.Shake += 2.5 * dpi * hold; break;
                case "金身":   // 表停了，金身也就没了
                    if (p < .72) { k.Gold = Math.Min(1, a * 6); break; }
                    double fallen = (p - .72) / .28; k.Angle += 90 * (fallen < .3 ? fallen * fallen / .09 : fallen > .8 ? (1 - fallen) / .2 : 1); k.Grey = Math.Max(k.Grey, .8 * (fallen > .8 ? (1 - fallen) / .2 : 1)); break;
                case "卡住": k.X += ((int)(a * 7) % 3 - 1) * baseH * .035 * hold; break;
                case "打码": k.Mosaic = true; break;
                case "变小": k.Size *= 1 - .6 * hold; break;
                case "走位": k.X += Math.Sin(a * 16) * baseH * .55 * hold; k.Angle += Math.Cos(a * 16) * 12 * hold; break;
                case "溜走": k.X += dashDir * (p < .45 ? p / .45 : p < .6 ? 1 : (1 - p) / .4) * Math.Min(baseH * 1.5, Scr.Bounds.Width * .3); k.Y -= Math.Abs(Math.Sin(a * 11)) * baseH * .06 * hold; k.Angle += dashDir * (p < .5 ? 7 : -7) * hold; break;
                default: SoloLook(k, e.Key, a, p, hold); break;
                case "古神附体": k.Purple = hold; k.Angle += 180 * hold; k.Y -= baseH * (.12 + .05 * Math.Sin(a * 4)) * hold; k.Size *= 1 + .12 * hold; break;
            }
        }
        k.Angle += lean + crane + swing; k.X += Math.Sin(swing * Math.PI / 180) * baseH * .35; k.Y -= craneHop;   // 歪过去看客人、伸脖子够吃的
        if (Sulking) { k.Grey = Math.Max(k.Grey, .3); k.Angle -= 5; }
        if (Dizzy) { k.Angle += Math.Sin(t * 7) * 16; k.X += Math.Sin(t * 3.5) * baseH * .05; }
        if (shape != null && !down) { Rectangle a = Scr.WorkingArea; k.X += Clamp(fx, a.Left + Half, Math.Max(a.Left + Half, a.Right - Half)) - fx; }   // 变宽了别伸出屏幕
        if (asleep) { k.Grey = Math.Max(k.Grey, .35); k.Angle += 6 * Math.Sin((t - sleepAt) * .9); }
        return k;
    }

    static float[] Lerp(float[] a, float[] b, double q) { return a.Select((v, i) => (float)(v + (b[i] - v) * q)).ToArray(); }

    // 颜色矩阵 9 个数：出红、出绿、出蓝各要多少红绿蓝。原色返回 null
    static float[] Tint(float heat, float soot, Look k)
    {
        if (heat == 0 && soot == 0 && k.Grey == 0 && k.Ice == 0 && k.Purple == 0 && k.Gold == 0) return null;
        float[] c = { 1, 0, 0, 0, 1, 0, 0, 0, 1 };
        c = Lerp(c, new[] { .28f, .5f, .12f, .28f, .5f, .12f, .28f, .5f, .12f }, k.Grey);
        c = Lerp(c, new[] { .12f, .28f, .08f, .3f, .55f, .15f, .4f, .7f, .25f }, k.Ice);
        c = Lerp(c, new[] { .75f, .1f, .2f, .1f, .3f, .05f, .3f, .5f, .7f }, k.Purple); c = Lerp(c, new[] { .75f, .62f, .15f, .54f, .46f, .12f, .12f, .12f, .06f }, k.Gold);
        float d = 1 - .8f * soot, r = (1 + .12f * heat) * d, n = (1 - .62f * heat) * d, u = (1 - .66f * heat) * d;
        return new[] { c[0] * r, c[1] * r, c[2] * r, c[3] * n, c[4] * n, c[5] * n, c[6] * u, c[7] * u, c[8] * u };
    }
    public static Size Turned(Size s, double angle)
    {
        if (angle == 0) return s;
        double r = angle * Math.PI / 180, c = Math.Abs(Math.Cos(r)), n = Math.Abs(Math.Sin(r));
        return new Size((int)Math.Ceiling(s.Width * c + s.Height * n), (int)Math.Ceiling(s.Width * n + s.Height * c));
    }

    // ---- 反应：xx 的时候怎样，说到 yy 做什么 ----
    public readonly Table table = new Table(Path.Combine(Program.Dir, "道理的反应.txt")); readonly Senses senses = new Senses(); public bool Watch = true;
    readonly Dictionary<string, double> doneAt = new Dictionary<string, double>(); double lookAt = 1, talkAt = -99; string waiting; double waitTill;
    double napTill = -1; string[] willDo; double willAt; public double Hunger, Mood; public readonly List<string> Reacted = new List<string>();

    // 同一件事隔几分钟才再反应一次
    static double Every(string e)
    {
        switch (e)
        {
            case "你走开了": case "你回来了": return 0;
            case "弹完一曲": return .5;
            case "盯着它看": return 5;
            case "饿了": return 25;
            case "心情很好": case "心情很差": return 15;
            case "电脑很卡": return 30;
            case "周五晚上": case "凌晨还在": return 60;
            default: return 20;
        }
    }

    // 这会儿不方便就先记着，15 秒内有空再反应
    public void Happen(string e)
    {
        double t = Now, last;
        if (e == "你回来了") asleep = false;
        if (Working && e != "你回来了" || HushNow) return;
        if (!set.Fuss || !table.When.ContainsKey(e) || doneAt.TryGetValue(e, out last) && t - last < Every(e) * 60) return;
        waiting = e; waitTill = t + 15;
    }

    public void React(string e)
    {
        Table.Reply r; Regex topic; if (!table.When.TryGetValue(e, out r)) return;
        doneAt[e] = Now; Reacted.Add(e);
        if (r.Topic != null) { talkAt = Now; if (AiEvent(e)) { } else if (Mark(e, true)) return; else if (table.Topics.TryGetValue(r.Topic, out topic)) voice.SayTopic(topic, 1, r.Topic); }
        foreach (string a in r.Acts) Act(a, r.Topic != null);
    }

    void BrainStep(double t, double dt)
    {
        table.Refresh(t); voice.Use.Refresh(t); voice.SetMood(MoodLevel, t);
        Hunger = Math.Min(100, Hunger + dt / 20); MoodStep(t, dt, true);
        if (willDo != null && t > willAt && !down) { string[] go = willDo; willDo = null; foreach (string a in go) Act(a, true); }
        if (t > lookAt)
        {
            lookAt = t + 1;
            if (Watch) foreach (string e in senses.Look(t, table, Today())) if (e != "你走开了" || !WantOut()) Happen(e);
            if (Hunger > 50 && (foods.Count == 0 || Hunger < 55)) Happen("饿了");   // 先喊一声饿，等不到你喂，到 55 才自己去捡（FetchStep）
            if (Mood > 85) Happen("心情很好"); else if (Mood < 22) Happen("心情很差");
        }
        if (played >= 8 && t - lastNote > 2.1) { played = 0; Feel(8, "弹了一曲"); Happen("弹完一曲"); }
        if (waiting != null && Sulking && (waiting == "盯着它看" || waiting == "你回来了" || waiting == "坐太久了")) waiting = null;
        if (waiting != null)
        {
            bool answer = waiting == "弹完一曲" || waiting == "盯着它看" || waiting == "你走开了" || waiting == "你回来了";   // 冲着你来的马上回，其他的隔 40 秒
            if (t > waitTill) waiting = null;
            else if (Idle && !Posing && Heat < 20 && !voice.Out.Playing && (answer || t - talkAt > 40) && Free()) { string e = waiting; waiting = null; React(e); }
        }
        if (asleep)
        {
            if (t > napTill && !senses.Away && (sleptAway || t - sleepAt > 60)) asleep = false;   // 你一动它就醒；凌晨自己困的多睡一会儿
            else if (t > zzz) { zzz = t + 240 + rnd.Next(120); if (Free() && !bubble.Active(t) && !voice.Out.Playing) bubble.Say("Zzz…", t, 2.5, false); }
        }
        FetchStep(t, dt);
    }


    // 它随口说的话 → 动作。连点的时候等手停下来再动，免得躲开鼠标
    void Heard(string words)
    {
        willDo = null; string[] act = Sets(words);
        God[] come = !set.Gods || Busy || turnAt > 0 || Now < guestNext || act != null && act.Any(a => a.StartsWith("变身")) ? new God[0] : table.Gods.Where(g => g.Words != null && g.Words.IsMatch(words)).ToArray();
        if (come.Length > 0) act = (act ?? new string[0]).Concat(new[] { "召唤:" + come[rnd.Next(come.Length)].Name }).ToArray();   // 说到谁谁就来
        if (Working && act != null && come.Length > 0) { act = act.Where(a => !a.StartsWith("召唤")).ToArray(); if (outside.Count < 3 && !outside.Contains(come[0].Name)) outside.Add(come[0].Name); }   // 开工呢，说到谁谁在外面等着
        if (act != null) { willDo = act; willAt = Now + .36; }
    }
    public string[] Sets(string words) { foreach (KeyValuePair<Regex, string[]> r in table.Say) if (r.Key.IsMatch(words)) return r.Value.Where(a => !a.StartsWith("原子弹")).ToArray(); return null; }   // 嘴上说说不算，不真扔

    // ---- 饿了自己走过去捡韭菜盒子吃，吃完走回来 ----
    double homeX = double.NaN, hop; Food goal;
    public bool Fetching { get { return !double.IsNaN(homeX); } }

    void FetchStep(double t, double dt)
    {
        Rectangle a = Scr.WorkingArea;
        if (down || Flying || Fleeing) { homeX = double.NaN; goal = null; hop = 0; return; }
        if (!Fetching)
        {
            if (Hunger < 55 || fy < a.Bottom - baseH * .6 || !Idle || Posing || asleep || Heat > 10 || !set.Fuss) return;
            goal = foods.FirstOrDefault(f => f.Landed && !f.Held && f.RestTime(t) > 1.5 && a.Contains(f.Center)); if (goal == null) return;
            homeX = fx;
        }
        if (goal != null && (goal.IsDisposed || goal.Held)) goal = null;
        double d = (goal != null ? goal.X : homeX) - fx, step = 300 * dpi * dt;
        if (Math.Abs(d) > Math.Max(step, goal != null ? BaseW * .15 : 1)) { fx += Math.Sign(d) * step; hop = Math.Abs(Math.Sin(t * 9)) * baseH * .07; return; }
        hop = 0;
        if (goal != null) { Food f = goal; goal = null; Eat(f); }
        else { fx = homeX; homeX = double.NaN; }
    }

    public double NextFood { get { return nextFood - Now; } } public void HurryFood() { nextFood = Now; }   // 测试用

    public string Status()
    {
        string food = Fullness > 4 ? "撑了" : Hunger > 70 ? "饿得慌" : Hunger > 45 ? "有点饿" : "不饿";
        string mood = asleep ? "睡着了" : Sulking ? "在跟你怄气，喂它一口就好" : Heat > 32 ? "急眼了" : Mood > 80 ? "心情很好" : Mood > 45 ? "心情还行" : Mood > 25 ? "有点丧" : "心情很差";
        return "道理现在：" + food + "，" + mood;
    }
}
