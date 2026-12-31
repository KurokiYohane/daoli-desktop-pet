// 占用：几种平常的场面各占一个核多少。按 CPU 周期算，等消息时真睡着。PET_PROF=1 再报每条线各占多少、主线程忙在哪个函数
using System; using System.Drawing; using System.Diagnostics; using System.Runtime.InteropServices; using System.Windows.Forms; using System.Collections.Generic; using System.Linq; using System.Threading;
static class Costs
{
    [DllImport("kernel32.dll")] static extern bool QueryProcessCycleTime(IntPtr p, out ulong c); [DllImport("user32.dll")] static extern bool WaitMessage();
    [DllImport("kernel32.dll")] static extern bool QueryThreadCycleTime(IntPtr t, out ulong c); [DllImport("kernel32.dll")] static extern IntPtr OpenThread(int a, bool i, int id); [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h); [DllImport("kernel32.dll")] static extern int GetCurrentThreadId();
    static Dictionary<int, ulong> Threads() { Dictionary<int, ulong> d = new Dictionary<int, ulong>(); foreach (ProcessThread t in Process.GetCurrentProcess().Threads) { IntPtr h = OpenThread(0x40, false, t.Id); if (h == IntPtr.Zero) continue; ulong c; if (QueryThreadCycleTime(h, out c)) d[t.Id] = c; CloseHandle(h); } return d; }
    public static void Run(Pet p, Action<string> log)
    {
        IntPtr me = (IntPtr)(-1); Func<ulong> cyc = () => { ulong c; QueryProcessCycleTime(me, out c); return c; }; Stopwatch w = Stopwatch.StartNew(); ulong c0 = cyc(); while (w.ElapsedMilliseconds < 250) { } double hz = (cyc() - c0) / w.Elapsed.TotalSeconds;
        bool prof = Environment.GetEnvironmentVariable("PET_PROF") == "1", over = false, idle = false; string scene = ""; Dictionary<string, int> hot = new Dictionary<string, int>(); Thread main = Thread.CurrentThread; int mine = GetCurrentThreadId(), beats = 0;
#pragma warning disable 618
        if (prof) new Thread(() => { while (!over) { Thread.Sleep(1); if (idle || scene == "") continue; StackTrace st = null; main.Suspend(); try { st = new StackTrace(main, false); } catch (Exception) { } finally { main.Resume(); } if (st == null || idle) continue; HashSet<string> had = new HashSet<string>(); for (int i = 0; i < st.FrameCount; i++) { var m = st.GetFrame(i).GetMethod(); if (m == null || m.DeclaringType == null) continue; string k = scene + "｜" + m.DeclaringType.Name + "." + m.Name; if (!had.Add(k)) continue; int n; hot.TryGetValue(k, out n); hot[k] = n + 1; } } }) { IsBackground = true, Priority = ThreadPriority.Highest }.Start();
#pragma warning restore 618
        Action<int> wait = ms => { Stopwatch q = Stopwatch.StartNew(); while (q.ElapsedMilliseconds < ms) { idle = true; WaitMessage(); idle = false; beats++; Application.DoEvents(); } };
        Action<string, int> see = (n, ms) =>
        {
            Dictionary<int, ulong> t0 = prof || Environment.GetEnvironmentVariable("PET_THREADS") == "1" ? Threads() : null; ulong a = cyc(); beats = 0; Stopwatch q = Stopwatch.StartNew(); scene = n; wait(ms); scene = ""; double s = q.Elapsed.TotalSeconds; log(n + " " + ((cyc() - a) / hz / s * 100).ToString("0.00") + "%" + (prof ? " 醒 " + (beats / s).ToString("0") + "/秒" : "")); if (Environment.GetEnvironmentVariable("PET_THREADS") != "1" && !prof) return;
            Dictionary<int, ulong> t1 = Threads(); log("    各线程 " + string.Join(" ", t1.Select(k => new { k.Key, V = (k.Value - (t0.ContainsKey(k.Key) ? t0[k.Key] : 0)) / hz / s * 100 }).Where(k => k.V > .03).OrderByDescending(k => k.V).Select(k => (k.Key == mine ? "主" : k.Key.ToString()) + "=" + k.V.ToString("0.00")).ToArray()));
            log("    " + string.Join(" ", hot.Where(k => k.Key.StartsWith(n + "｜") && !k.Key.Contains("DisplayClass") && !k.Key.Contains("SelfTest") && !k.Key.Contains("Costs") && !k.Key.Contains("Program.")).OrderByDescending(k => k.Value).Take(38).Select(k => k.Key.Substring(n.Length + 1) + "=" + k.Value).ToArray()));
        };
        if (Environment.GetEnvironmentVariable("PET_SCENE") == "客人")   // 三位古神，进门方式定死，从进门到待着各八秒
        {
            wait(6000); foreach (string[] a in new[] { new[] { "奶龙", "走进来" }, new[] { "炫狗", "掉下来" }, new[] { "哈比虾", "走进来" } }) { p.Preset = "聊过"; p.Fate = "聊过"; p.Summon(a[0]); p.How = a[1]; see(a[0], 8000); p.DropAll(); wait(1200); } return;
        }
        if (Environment.GetEnvironmentVariable("PET_SCENE") == "拆") { wait(9000); p.bubble.Hush(0); wait(500); log(p.Split()); return; }
        if (Environment.GetEnvironmentVariable("PET_SCENE") == "久站") { for (int i = 0; i < 7; i++) { int k0 = p.Ticks; see("站 编好" + Pet.EarlyDone, 5000); log("  一秒 " + (p.Ticks - k0) / 5 + " 下"); } return; }
        if (Environment.GetEnvironmentVariable("PET_SCENE") == "退") { wait(6000); return; }
        if (Environment.GetEnvironmentVariable("PET_SCENE") == "占满")   // 外面的脚本把 CPU 占满，这里量每一拍比该来的时候晚了多少、点一下隔多久有反应
        {
            Action<string, int, Action> jam = (n, ms, go) =>
            {
                List<double> late = new List<double>(); Stopwatch q = Stopwatch.StartNew(); double at = 0; int tick = p.Ticks, gap = p.TickGap; if (go != null) go(); double first = q.Elapsed.TotalMilliseconds;
                while (q.ElapsedMilliseconds < ms) { WaitMessage(); Application.DoEvents(); if (p.Ticks == tick) continue; double now = q.Elapsed.TotalMilliseconds; late.Add(Math.Max(0, now - at - gap)); at = now; tick = p.Ticks; gap = p.TickGap; }
                double[] s = late.OrderBy(x => x).ToArray(); if (s.Length > 0) log(n + "：一秒 " + (s.Length * 1000.0 / ms).ToString("0") + " 下，晚了 中位 " + s[s.Length / 2].ToString("0") + " / 95% " + s[s.Length * 95 / 100].ToString("0") + " / 最长 " + s.Last().ToString("0") + " ms，晚过 0.2 秒的 " + s.Count(x => x > 200) + " 次；动手本身 " + first.ToString("0") + " ms" + (p.Strained ? "（已临时转省）" : ""));
            };
            log("从点开到能动 " + (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalSeconds.ToString("0.0") + " 秒"); wait(11000); log("先编好 " + Pet.EarlyDone); jam("站着", 6000, null); p.memo["戴着"] = "魔理沙的帽子"; jam("戴帽子摇晃", 3000, () => p.Act("摇晃", true)); jam("戳一下", 2500, () => p.Poke()); p.Preset = "聊过"; jam("古神进来", 6000, () => p.Summon("炫狗")); p.DropAll(); wait(500); jam("打开小卖部", 4000, () => p.OpenPad(3)); jam("翻页", 3000, () => ((Pad)p.PadWindow).Go(0)); p.PadWindow.Close(); return;
        }
        if (Environment.GetEnvironmentVariable("PET_SCENE") == "平时")
        {
            wait(12000); p.bubble.Hush(0); see("站着", 5000); p.Act("摇晃", true); wait(300); see("自己晃", 3000); p.OpenPad(3); wait(2500); see("开着小卖部", 7000); return;
        }
        wait(3000); p.bubble.Say("大家好啊，我是奶龙", p.Seconds, 2, false); wait(9000); p.bubble.Hush(0); see("站着", 5000); p.Act("摇晃", true); wait(300); see("自己晃", 3000);
        p.Preset = "聊过"; p.Summon("奶龙"); see("古神进来", 2500); wait(2500); see("古神在旁边", 5000); p.DropAll(); wait(600);
        p.OpenPad(3); wait(2500); see("开着小卖部", 5000); p.PadWindow.Close(); wait(500); p.Free = () => false; wait(2200); see("开着全屏的东西", 4000); GC.Collect(); log("托管 " + GC.GetTotalMemory(true) / 1048576 + " 内存 " + Process.GetCurrentProcess().PrivateMemorySize64 / 1048576 + " MB"); over = true;
    }
}

partial class Pet
{
    // 一拍拆开看，各花多少毫秒
    public unsafe string Split()
    {
        if (Environment.GetEnvironmentVariable("PET_TALL") != null) baseH = int.Parse(Environment.GetEnvironmentVariable("PET_TALL")); System.Text.StringBuilder o = new System.Text.StringBuilder(); int n = 150, k = 0, h = (int)(baseH * bodyK), w = BaseW; Size body = new Size(w, h), box = Turned(body, 6);
        Action<string, Action> took = (what, go) => { for (int i = 0; i < 20; i++) go(); Stopwatch q = Stopwatch.StartNew(); for (int i = 0; i < n; i++) go(); o.Append(what + " " + (q.Elapsed.TotalMilliseconds / n).ToString("0.000") + "  "); };
        o.Append(w + "x" + h + " "); took("取帧", () => ani.Seek(k++ / 15.0, h)); took("画正", () => ani.Now.Draw(Canvas(w, h), Stride, w, h, w / 2.0, h / 2.0, w, h, 0, false, null)); took("交正", () => Flush(w, h, 255));
        took("画歪", () => ani.Now.Draw(Canvas(box.Width, box.Height), Stride, box.Width, box.Height, box.Width / 2.0, box.Height / 2.0, w, h, 6, false, null)); took("交歪", () => Flush(box.Width, box.Height, 255)); took("交歪变大小", () => Flush(box.Width - k++ % 3, box.Height, 255)); took("上色画正", () => ani.Now.Draw(Canvas(w, h), Stride, w, h, w / 2.0, h / 2.0, w, h, 0, false, new float[] { 1.1f, 0, 0, 0, .9f, 0, 0, 0, .9f }));
        took("轮椅", () => cube.Spin(k++ * 2 / 17.0)); drawn = null; took("整拍", () => { drawn = null; aniTime += 1 / 15.0; Step(); }); took("空拍", () => Step());
        Dictionary<string, Action> each = new Dictionary<string, Action>(); double t = Now;
        foreach (KeyValuePair<string, Action> a in new Dictionary<string, Action> { { "Fuss", () => Fuss(t) }, { "Hover", () => HoverStep(t) }, { "Brain", () => BrainStep(t, .01) }, { "Guest", () => GuestStep(t, .01) }, { "More", () => MoreStep(t, .01) }, { "Work", () => WorkStep(t) }, { "Guard", () => GuardStep(t) }, { "Perch", () => PerchStep(t, .01) }, { "Town", () => TownStep(t) }, { "Farm", () => FarmStep(t) }, { "Mind", () => MindStep(t) }, { "Hands", () => HandsStep(t) }, { "Keys", () => KeysStep(t) }, { "Trick", () => TrickStep(t) }, { "Heart", () => HeartStep(t) }, { "Look", () => LookNow(t) }, { "Strain", () => StrainStep(Wall, 0) }, { "Rest", () => { voice.Rest(); band.Rest(); } } }) took(a.Key, a.Value);
        return o.ToString();
    }
}
