// 说的道理桌宠：陪你开工、帮你盯着、你打字它也跟着拍
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

// 别的程序的窗口：在哪、谁在最上面。只看位置和标题，不看内容
static class Wins
{
    delegate bool Each(IntPtr w, IntPtr p);
    [StructLayout(LayoutKind.Sequential)] struct Box4 { public int L, T, R, B; }
    [DllImport("user32.dll")] static extern bool EnumWindows(Each f, IntPtr p);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr w);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr w);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr w);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr w, out Box4 r);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr w, int i);
    [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr w, out int pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr w, StringBuilder s, int n);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr w, int a, out Box4 r, int n);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr w, int a, out int v, int n);
    static readonly int me = System.Diagnostics.Process.GetCurrentProcess().Id;
    static readonly string[] Shell = { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow" };

    public static int Pid(IntPtr w) { int p; GetWindowThreadProcessId(w, out p); return p; }
    public static bool Alive(IntPtr w) { return IsWindow(w); }

    // 看得见的边框（不算阴影）。没了、最小化了、藏起来了返回空
    public static Rectangle Frame(IntPtr w)
    {
        int hidden; Box4 r;
        if (!IsWindow(w) || !IsWindowVisible(w) || IsIconic(w) || DwmGetWindowAttribute(w, 14, out hidden, 4) == 0 && hidden != 0) return Rectangle.Empty;
        if (DwmGetWindowAttribute(w, 9, out r, 16) != 0 && !GetWindowRect(w, out r)) return Rectangle.Empty;
        return Rectangle.FromLTRB(r.L, r.T, r.R, r.B);
    }

    // 从上到下排好。自己的、桌面任务栏、小工具条、鼠标穿得过去的都不算
    public static IntPtr Own;   // 测试用：自己的这个窗口也算
    public static List<KeyValuePair<IntPtr, Rectangle>> All()
    {
        List<KeyValuePair<IntPtr, Rectangle>> l = new List<KeyValuePair<IntPtr, Rectangle>>(); StringBuilder s = new StringBuilder(80); int small = (int)(160 * Layered.dpi);
        EnumWindows(delegate(IntPtr w, IntPtr p)
        {
            if (!IsWindowVisible(w) || IsIconic(w) || w != Own && Pid(w) == me || (GetWindowLong(w, -20) & 0xA0) != 0) return true;   // TOOLWINDOW | TRANSPARENT
            Rectangle r = Frame(w); if (r.Width < small || r.Height < small / 2) return true;
            s.Length = 0; GetClassName(w, s, 80); if (!Shell.Contains(s.ToString())) l.Add(new KeyValuePair<IntPtr, Rectangle>(w, r));
            return true;
        }, IntPtr.Zero);
        return l;
    }
    public static IntPtr At(Point p) { foreach (KeyValuePair<IntPtr, Rectangle> k in All()) if (k.Value.Contains(p)) return k.Key; return IntPtr.Zero; }
    public static string Program(int pid)
    {
        try { using (System.Diagnostics.Process p = System.Diagnostics.Process.GetProcessById(pid)) return p.ProcessName; }
        catch (ArgumentException) { return ""; }
        catch (InvalidOperationException) { return ""; }
    }
}

// 一个程序连同它开的小程序，这几秒用了多少处理器、读写了多少
class Load
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Entry { public int Size, Usage, Pid; public IntPtr Heap; public int Module, Threads, Parent, Pri, Flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Exe; }
    [StructLayout(LayoutKind.Sequential)] struct Io { public ulong R, W, O, RB, WB, OB; }
    [DllImport("kernel32.dll")] static extern IntPtr CreateToolhelp32Snapshot(int f, int p);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32FirstW(IntPtr s, ref Entry e);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32NextW(IntPtr s, ref Entry e);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int a, bool i, int p);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr h, out long a, out long b, out long k, out long u);
    [DllImport("kernel32.dll")] static extern bool GetProcessIoCounters(IntPtr h, out Io i);

    readonly int root; Dictionary<int, double[]> last = new Dictionary<int, double[]>(); int[] tree; int n; double at = -1;
    public double Cpu, Mb; public bool Gone;   // 用了几个核、每秒多少 MB
    public Load(int pid) { root = pid; tree = new[] { pid }; }

    static int[] Tree(int root)
    {
        List<int> all = new List<int> { root }; List<int[]> k = new List<int[]>(); IntPtr s = CreateToolhelp32Snapshot(2, 0); Entry e = new Entry(); e.Size = Marshal.SizeOf(typeof(Entry));
        if (Process32FirstW(s, ref e)) do k.Add(new[] { e.Pid, e.Parent }); while (Process32NextW(s, ref e)); CloseHandle(s);
        for (int i = 0; i < all.Count && all.Count < 60; i++) all.AddRange(k.Where(x => x[1] == all[i] && !all.Contains(x[0])).Select(x => x[0]).ToArray());
        return all.ToArray();
    }
    // 第一次只记个底，返回 false
    public bool Look(double t)
    {
        if (n++ % 5 == 0) tree = Tree(root);
        Dictionary<int, double[]> now = new Dictionary<int, double[]>(); double c = 0, b = 0;
        foreach (int p in tree)
        {
            IntPtr h = OpenProcess(0x1000, false, p); if (h == IntPtr.Zero) { if (p == root) Gone = true; continue; }
            long x, exit, kernel, user; Io i; GetProcessTimes(h, out x, out exit, out kernel, out user); GetProcessIoCounters(h, out i); CloseHandle(h); if (p == root && exit != 0) Gone = true;
            double[] v = { (kernel + user) / 1e7, (i.RB + i.WB) / 1e6 }, o; now[p] = v; if (last.TryGetValue(p, out o)) { c += Math.Max(0, v[0] - o[0]); b += Math.Max(0, v[1] - o[1]); }
        }
        bool ok = at >= 0 && t > at; if (ok) { Cpu = c / (t - at); Mb = b / (t - at); } at = t; last = now; return ok;
    }
}

// 看它忙不忙：先得忙过，后来比平时闲下来很多、连着闲够二十秒，才算完事
class Eye
{
    double c, b; int busy, quiet, seen; public bool Began { get { return busy >= 3; } }
    public string Feed(double cpu, double mb)
    {
        seen++; bool low = Began ? cpu < Math.Max(.05, c * .25) && mb < Math.Max(.3, b * .2) : cpu < .12 && mb < 1;
        if (!low) { busy++; quiet = 0; double k = 1.0 / Math.Min(busy, 60); c += (cpu - c) * k; b += (mb - b) * k; return "忙"; }
        quiet++; if (!Began) return seen >= 12 ? "没活" : "等";
        return quiet >= 10 ? "完事" : "闲";
    }
}

// 轮椅底下的小牌子：还剩几分钟、在盯谁
class Plate : Layered
{
    string shown; protected override bool ClickThrough { get { return true; } }
    public Plate() { Text = "小牌子"; }
    public void Put(string words, int cx, int top, Rectangle area)
    {
        if (words != shown)
        {
            shown = words; float d = dpi;
            using (GraphicsPath p = new GraphicsPath()) using (FontFamily f = new FontFamily("Microsoft YaHei UI")) using (System.Drawing.Pen e = new System.Drawing.Pen(Color.FromArgb(0, 200, 40), 4.5f * d))
            {
                e.LineJoin = LineJoin.Round; p.AddString(words, f, (int)FontStyle.Bold, 15 * d, PointF.Empty, StringFormat.GenericTypographic); RectangleF r = p.GetBounds();
                using (Bitmap b = new Bitmap((int)(r.Width + 8 * d), (int)(r.Height + 8 * d), PixelFormat.Format32bppPArgb))
                {
                    using (Graphics g = Pen(b)) { g.TranslateTransform(4 * d - r.X, 4 * d - r.Y); g.DrawPath(e, p); g.FillPath(Brushes.White, p); }
                    Size = b.Size; Push(b, 255);
                }
            }
        }
        Point c = new Point(Math.Max(area.Left, Math.Min(area.Right - Width, cx - Width / 2)), Math.Min(top, area.Bottom - Height)); if (Location != c) Location = c;
        if (!Visible) Show();
    }
}

partial class Pet
{
    Plate plate;
    void TagStep(double t)
    {
        string s = workAt >= 0 ? null : Working ? "还剩 " + Math.Max(1, (int)Math.Ceiling(WorkLeft / 60)) + " 分" : watch != null && eye.Began ? "盯着 " + watchName : null;
        if (s == null || Leaving) { if (plate != null && plate.Visible) plate.Hide(); return; }
        if (plate == null) plate = new Plate { Owner = this }; plate.TopMost = set.Top; plate.Put(s, cube.Left + cube.Width / 2, cube.Bottom, Scr.Bounds);
    }

    // ---- 陪你开工：在轮椅上滚滚轮定时间，一格五分钟。开工以后不自己闹，来串门的古神在外面排队 ----
    int workSet; double workAt = -1, workFrom = double.NaN, workFor; readonly List<string> outside = new List<string>(); public string[] Outside { get { return outside.ToArray(); } }
    public bool Working { get { return !double.IsNaN(workFrom); } }
    public double WorkLeft { get { return Working ? workFor - (Wall - workFrom) : 0; } }
    public void HurryWork(double left) { workFrom = Wall - workFor + left; }   // 测试用

    public void CubeWheel(int delta)
    {
        if (Leaving || Out) return; double t = Now; if (Sulking) { Snub(); return; }
        int now = workAt >= 0 ? workSet : Working ? (int)Math.Ceiling(WorkLeft / 300) * 5 : 0;
        workSet = Math.Max(0, Math.Min(180, now + (delta > 0 ? 5 : -5))); workAt = t; asleep = false;
        bubble.Say(workSet > 0 ? (Working ? "改成 " : "开工 ") + workSet + " 分钟" : Working ? "不干了？" : "不开工", t, 2.2, false);
    }

    // 上回干到一半关了、或者电脑重启了：还没到点就问一声接不接着干，过了点就算了
    double resumeAt = 6; public void TestResume(double min) { memo["开着工"] = Stamp(Today().AddMinutes(min)) + " 60"; resumeAt = Now; }   // 测试用
    void ResumeWork(double t)
    {
        if (resumeAt < 0 || t < resumeAt) return; string[] v = (memo["开着工"] ?? "").Split(' '); if (Working || v.Length != 2) { resumeAt = -1; return; }
        if (Busy || !Idle || askCard != null) { resumeAt = t + 2; return; } resumeAt = -1; DateTime end; int all; double left = DateTime.TryParseExact(v[0], "yyyyMMddHHmm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out end) && int.TryParse(v[1], out all) ? (end - Today()).TotalMinutes : 0;
        if (left < 2 || left > 180) { memo["开着工"] = null; memo.Save(); return; }
        AskYou("上回那趟活还剩 " + (int)Math.Ceiling(left) + " 分钟，接着干？", new[] { "接着干", "不干了" }, 1, i => { double now = (end - Today()).TotalMinutes; if (i == 0 && now > 0) { workFrom = Wall; workFor = now * 60; outside.Clear(); if (!Mark("开工", true)) voice.Say("开工", 1); } else { memo["开着工"] = null; memo.Save(); } });
    }

    void WorkStep(double t)
    {
        ResumeWork(t);
        if (workAt >= 0 && t > workAt + 1.4)
        {
            workAt = -1;
            if (workSet == 0) { if (Working) GiveUp(); }
            else if (Working) { workFor = Wall - workFrom + workSet * 60; memo["开着工"] = Stamp(Today().AddMinutes(workSet)) + " " + (int)(workFor / 60); }
            else { workFrom = Wall; workFor = workSet * 60; memo["开着工"] = Stamp(Today().AddMinutes(workSet)) + " " + workSet; memo.Save(); outside.Clear(); foreach (string s in poses.Keys.ToArray()) poses.Remove(s); if (guest != null && visit != 4 && visit != 5) Bye(); if (!Mark("开工", true)) voice.Say("开工", 1); }
        }
        if (Working && WorkLeft <= 0) WorkDone(t);
        SuonaStep(t);
        if (inviteAt > 0 && t > inviteAt && !Busy && suona == null && script.Count == 0 && !voice.Out.Playing) { inviteAt = -1; if (outside.Count > 0) { Come(new Cause { Who = outside[0], Kind = "等着", Clip = "", Words = "你可算忙完了，我在外头等半天了" }); outside.Clear(); } }
    }

    void GiveUp() { memo["开着工"] = null; int done = (int)((Wall - workFrom) / 60); workFrom = double.NaN; outside.Clear(); if (done > 0) diary.Add("干活分钟", Now, done); Mark("撂挑子", true); }

    double inviteAt = -1; public bool? ForceCoinPay;   // 测试用
    void WorkDone(double t)
    {
        memo["开着工"] = null; int min = (int)Math.Round(workFor / 60); workFrom = double.NaN; diary.Add("干活分钟", t, min); Feel(12, "活干完了");
        if (foods.Count < 3) { NextIsCoin(ForceCoinPay ?? rnd.Next(100) < (min >= 45 ? 35 : 15)); DropFood(); }   // 收工发一个，干得久的更容易是铜钱
        Suona(); if (outside.Count > 0) inviteAt = t + 9; Mark("收工", false);
    }
    // 外面排队的：开工时本来要来串门的
    void LineUp() { God[] g = table.Gods.Where(x => !lately.Contains(x.Name) && !outside.Contains(x.Name)).ToArray(); if (set.Gods && g.Length > 0 && outside.Count < 3) outside.Add(g[rnd.Next(g.Length)].Name); }

    // ---- 吹唢呐：收工时从旁边冒出来吹一段 ----
    Creature suona; double suonaAt, suonaLen; int suonaSide; public bool Blowing { get { return suona != null; } }
    public void Suona()
    {
        if (suona != null || !File.Exists(Creature.PathOf("唢呐电棍", ".pet"))) return;
        Task<Clip> line = Creature.Line("唢呐电棍"); suona = new Creature("唢呐电棍", baseH * .95, null, 0, set.Top); suonaAt = Now; suonaLen = 4;
        Rectangle a = Scr.WorkingArea; suonaSide = a.Right - fx > fx - a.Left ? 1 : -1; voice.Stop(); guestOut.Stop();
        if (line != null && line.Result.Error == null) { guestClip = line.Result; talker = "唢呐电棍"; suonaLen = Math.Max(3, guestClip.Seconds + .3); guestOut.Play(guestClip.Pcm, set.Volume / 100.0); guestRest = Now + suonaLen + 20; }
    }
    void SuonaStep(double t)
    {
        if (suona == null) return;
        double p = t - suonaAt, grow = p < .5 ? Back(p / .5) : 1 - Clamp((p - suonaLen) / .4, 0, 1); if (p > suonaLen + .4) { suona.Close(); suona = null; return; }
        suona.Put(t, Clamp(fx + suonaSide * (Half + suona.W * .5), Scr.WorkingArea.Left + suona.W / 2, Scr.WorkingArea.Right - suona.W / 2), fy + suona.H * (1 - grow), 1, 1 + .04 * Math.Sin(t * 14), 3 * Math.Sin(t * 7), suonaSide > 0, 0, 255, fy);
    }

    // ---- 帮你盯着：拖到一个窗口上停一秒，它问一声，松手就盯。看那个程序还忙不忙，闲下来就喊你 ----
    Load watch; Eye eye; string watchName = ""; double watchAt, watchNext, restAt; Point restSpot; IntPtr restOn; public bool Guarding { get { return watch != null; } } public string Guarded { get { return watchName; } }
    static readonly Dictionary<string, string> Nick = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "AfterFX", "AE" }, { "aerender", "AE" }, { "Adobe Premiere Pro", "PR" }, { "Adobe Media Encoder", "ME" }, { "Photoshop", "PS" }, { "chrome", "浏览器" }, { "msedge", "浏览器" }, { "firefox", "浏览器" }, { "explorer", "文件夹" }, { "7zFM", "压缩包" }, { "7zG", "压缩包" }, { "WinRAR", "压缩包" }, { "Bandizip", "压缩包" }, { "WindowsTerminal", "终端" }, { "powershell", "终端" }, { "cmd", "终端" }, { "devenv", "VS" }, { "Code", "VS Code" }, { "blender", "Blender" }, { "BaiduNetdisk", "百度网盘" }, { "Thunder", "迅雷" }, { "QuarkCloudDrive", "夸克网盘" }, { "steam", "Steam" }, { "steamwebhelper", "Steam" } };

    void HoldStill(double t)   // 拖着它停在一个窗口上
    {
        if (!down || !dragging || Dizzy) { restOn = IntPtr.Zero; restAt = t; return; }
        Point c = Cursor.Position; if (Math.Abs(c.X - restSpot.X) + Math.Abs(c.Y - restSpot.Y) > 14 * dpi) { restSpot = c; restAt = t; if (restOn != IntPtr.Zero) { restOn = IntPtr.Zero; bubble.Hush(t); } return; }
        if (restOn != IntPtr.Zero || t - restAt < .9 || !Watch || PerchNear() != IntPtr.Zero) return;
        IntPtr w = Wins.At(new Point((int)fx, (int)(fy - baseH / 2.0))); if (w == IntPtr.Zero) { restAt = t + 1e6; return; }
        restOn = w; string n = Wins.Program(Wins.Pid(w)), s; watchName = n == "" ? "它" : Nick.TryGetValue(n, out s) ? s : n; bubble.Say("松手，我就盯着 " + watchName, t, 6, false);
    }
    // 松手的时候问：是要它盯着吗
    bool Dropped() { if (restOn == IntPtr.Zero) return false; IntPtr w = restOn; restOn = IntPtr.Zero; WatchOver(Wins.Pid(w), watchName); return true; }
    public void WatchOver(int pid, string name) { watch = new Load(pid); eye = new Eye(); watchName = name; watchAt = watchNext = Now; if (!Mark("盯着", true)) voice.Say("盯着", 1); }

    void GuardStep(double t)
    {
        HoldStill(t); if (watch == null || t < watchNext) return;
        watchNext = t + 2; if (!watch.Look(t)) return;
        string s = watch.Gone ? eye.Began ? "完事" : "没活" : eye.Feed(watch.Cpu, watch.Mb); if (s != "完事" && s != "没活") return;
        watch = null; asleep = false; if (Out) ComeBack(); int m = (int)((t - watchAt) / 60);
        if (s == "没活") { bubble.Say(watchName + "好像没在忙啊", t, 5, false); return; }
        watchTold = watchName + "好像完事了" + (m > 0 ? "，盯了 " + m + " 分钟" : ""); Mark("盯完了", true); Act("跳", true); tellUntil = t + 3600;   // 你不在就一直挂着，回来看见为止
    }
    string watchTold = ""; double tellUntil = -1;
    void TellStep(double t)
    {
        if (tellUntil < 0 || script.Count > 0 || bubble.Active(t) || voice.Out.Playing) return;
        if (t > tellUntil || !senses.Away && t > watchNext + 9) { tellUntil = -1; return; }
        bubble.Say(watchTold, t, 8, false);
    }

    // ---- 你打字它也跟着拍：系统只告诉它「刚才动过键盘或者鼠标」，再减掉鼠标自己报的（挪、点、滚轮、触控板），剩下的就是键盘。不看按的是哪个键 ----
    Hand[] taps; readonly double[] tapAt = { -9, -9 }; readonly List<double> tapLog = new List<double>(); uint tapTick; Point tapSpot; int tapNext; double tapUntil = -1; public bool Tapping { get { return taps != null; } }
    public void Tap()
    {
        double t = Now; tapLog.Add(t); tapLog.RemoveAll(x => t - x > 4); if (taps == null ? tapLog.Count < 6 : tapLog.Count(x => t - x < 1.6) < 2) return;   // 连着敲才伸手；伸着的时候零星一下留不住它
        tapUntil = t + 1.3; tapAt[tapNext ^= 1] = t;
    }
    // 鼠标动没动，让系统直接报。只订鼠标，键盘的一概不要
    [StructLayout(LayoutKind.Sequential)] struct RawFrom { public ushort Page, Kind; public int Flags; public IntPtr To; }
    [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(RawFrom[] d, int n, int size);
    bool mice; int miceAt; uint heldTick; double heldAt = -1, tapSeen = -9; public void Mouse1() { miceAt = Environment.TickCount; if (miceAt == 0) miceAt = 1; }
    void Mice(bool on) { if (mice == on || Blind) return; mice = on; RegisterRawInputDevices(new[] { new RawFrom { Page = 1, Kind = 2, Flags = on ? 0x100 : 1, To = on ? Handle : IntPtr.Zero } }, 1, Marshal.SizeOf(typeof(RawFrom))); }
    // 系统说「动过了」的那一下（tick），到底是不是键盘。鼠标那边前后 60 毫秒里报过就是鼠标；隔得太匀太密的是按住不放在连发，也不算一下一下打字
    public bool Typed(uint tick, int mouse, double sinceLast) { return (mouse == 0 || Math.Abs((int)tick - mouse) > 60) && sinceLast > .045; }
    public int TapWait = 30;
    void TapStep(double t)
    {
        if (Watch)
        {
            bool may = set.Type && !dark && !Out; Mice(may && (taps != null || tapLog.Count(x => t - x < 4) > 1)); uint n = Senses.LastTick(); Point c = Cursor.Position;
            if (heldAt >= 0) { if (Typed(heldTick, miceAt, t - tapSeen)) Tap(); tapSeen = t; heldAt = -1; }   // 晚一拍再判，等鼠标那边的消息先到
            if (n != tapTick) { if (may && c == tapSpot && MouseButtons == MouseButtons.None) { heldTick = n; heldAt = t; } tapTick = n; tapSpot = c; }
        }
        bool on = t < tapUntil && set.Type && !Leaving && !Out && !down && !Flying && !Fleeing && !Scared && !asleep && hands == null && !Posing && !keys.Visible && slot == null && Free();
        if (!on) { if (taps != null) { foreach (Hand h in taps) h.Close(); taps = null; tapLog.Clear(); } return; }
        if (taps == null) { int h = (int)(baseH * .5); taps = new[] { new Hand(handImg, -1, h) { Owner = this }, new Hand(handImg, 1, h) { Owner = this } }; foreach (Hand each in taps) each.TopMost = set.Top; }
        for (int i = 0; i < 2; i++)
        {
            double q = t - tapAt[i], hit = q < .16 ? 1 - q / .16 : 0, side = i * 2 - 1;
            taps[i].Put(lookX + side * Half * .62, lookY - baseH * (.1 - .07 * hit), 1, 8 - 34 * hit); if (!taps[i].Visible) taps[i].Show();
        }
    }
    void DropWork() { if (taps != null) { foreach (Hand h in taps) h.Close(); taps = null; } if (plate != null) plate.Hide(); if (suona != null) { suona.Close(); suona = null; } inviteAt = -1; }
}
