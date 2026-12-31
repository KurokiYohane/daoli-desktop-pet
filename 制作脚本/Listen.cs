// 说的道理桌宠：你在看视频、电脑里正放着有人声的东西，它就把自己的声音减六成
// 全在本机算：只看「哪个程序在出声」「窗口标题像不像在放视频」，和最近两秒声音的形状；不录音、不存盘、不上网
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

// 一段两秒的声音里有没有人声。小网络，三层卷积，自己拿分轨过的歌训练的（听人声.bin）
class Ear
{
    public const int Rate = 16000, Len = 32000; const int N = 1024, H = 320, Mel = 48, T = (Len - N) / H + 1;
    readonly float[][] w = new float[8][]; readonly float[] win = new float[N], cos = new float[N / 2], sin = new float[N / 2]; readonly float[][] bank = new float[Mel][]; readonly int[] low = new int[Mel];
    public Ear(string file)
    {
        byte[] b = File.ReadAllBytes(file); int at = 8; for (int i = 0; i < 8; i++) { int n = BitConverter.ToInt32(b, at); float s = BitConverter.ToSingle(b, at + 4); at += 8; w[i] = new float[n]; for (int k = 0; k < n; k++, at += 2) w[i][k] = BitConverter.ToInt16(b, at) * s; }
        for (int i = 0; i < N; i++) win[i] = (float)(.5 - .5 * Math.Cos(2 * Math.PI * i / N)); for (int i = 0; i < N / 2; i++) { cos[i] = (float)Math.Cos(2 * Math.PI * i / N); sin[i] = (float)-Math.Sin(2 * Math.PI * i / N); }
        Func<double, double> mel = f => 2595 * Math.Log10(1 + f / 700); double a = mel(60), z = mel(7600), d = (z - a) / (Mel + 1);
        for (int m = 0; m < Mel; m++)
        {
            double l = a + m * d, c = l + d, r = c + d; List<float> v = new List<float>(); int from = -1; for (int k = 0; k <= N / 2; k++) { double q = mel(k * (double)Rate / N), x = Math.Min((q - l) / d, (r - q) / d); if (x <= 0) { if (from >= 0) break; continue; } if (from < 0) from = k; v.Add((float)x); }
            float sum = v.Sum() + 1e-9f; bank[m] = v.Select(x => x / sum).ToArray(); low[m] = Math.Max(0, from);
        }
    }
    void Fft(float[] re, float[] im)
    {
        for (int i = 1, j = 0; i < N; i++) { int bit = N >> 1; for (; (j & bit) != 0; bit >>= 1) j ^= bit; j ^= bit; if (i < j) { float t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; } }
        for (int len = 2; len <= N; len <<= 1) { int half = len / 2, step = N / len; for (int i = 0; i < N; i += len) for (int k = 0; k < half; k++) { float c = cos[k * step], s = sin[k * step]; int p = i + k, q = p + half; float x = re[q] * c - im[q] * s, y = re[q] * s + im[q] * c; re[q] = re[p] - x; im[q] = im[p] - y; re[p] += x; im[p] += y; } }
    }
    static float[] Conv(float[] x, int cin, ref int t, float[] w, float[] b, int cout)   // 核 5 步 2，过 ReLU
    {
        int n = (t - 5) / 2 + 1; float[] o = new float[cout * n];
        for (int c = 0; c < cout; c++) for (int i = 0; i < n; i++) { float s = b[c]; for (int k = 0, at = c * cin * 5; k < cin; k++, at += 5) { int p = k * t + i * 2; s += x[p] * w[at] + x[p + 1] * w[at + 1] + x[p + 2] * w[at + 2] + x[p + 3] * w[at + 3] + x[p + 4] * w[at + 4]; } o[c * n + i] = s > 0 ? s : 0; }
        t = n; return o;
    }
    public double Voice(float[] pcm)   // 0–1
    {
        float[] f = new float[Mel * T], re = new float[N], im = new float[N], pw = new float[N / 2 + 1]; float top = 0;
        for (int t0 = 0; t0 < T; t0++)
        {
            for (int i = 0; i < N; i++) { re[i] = pcm[t0 * H + i] * win[i]; im[i] = 0; } Fft(re, im); for (int k = 0; k <= N / 2; k++) pw[k] = re[k] * re[k] + im[k] * im[k];
            for (int m = 0; m < Mel; m++) { float s = 0; float[] q = bank[m]; for (int k = 0; k < q.Length; k++) s += pw[low[m] + k] * q[k]; f[m * T + t0] = s; if (s > top) top = s; }
        }
        double sum = 0; float floor = top * 1e-6f + 1e-9f; for (int i = 0; i < f.Length; i++) { f[i] = (float)Math.Log10(Math.Max(f[i], floor)); sum += f[i]; } float mean = (float)(sum / f.Length); for (int i = 0; i < f.Length; i++) f[i] -= mean;
        int t = T, c = w[1].Length; float[] x = Conv(f, Mel, ref t, w[0], w[1], c); x = Conv(x, c, ref t, w[2], w[3], c); x = Conv(x, c, ref t, w[4], w[5], c);
        double z = w[7][0]; for (int k = 0; k < c; k++) { float s = 0, g = 0; for (int i = 0; i < t; i++) { float v = x[k * t + i]; s += v; if (v > g) g = v; } z += s / t * w[6][k] + g * w[6][c + k]; }
        return 1 / (1 + Math.Exp(-z));
    }
}

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDevs { void X0(); [PreserveSig] int GetDefault(int flow, int role, out IDev d); }
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class DevsClass { }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDev { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
[ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISessions { void X0(); void X1(); [PreserveSig] int GetEnum(out ISessionList l); }
[ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISessionList { [PreserveSig] int Count(out int n); [PreserveSig] int Get(int i, [MarshalAs(UnmanagedType.IUnknown)] out object s); }
[ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISession { void X0(); void X1(); void X2(); void X3(); void X4(); void X5(); void X6(); void X7(); void X8(); void X9(); void X10(); [PreserveSig] int Pid(out int id); [PreserveSig] int IsSystem(); }
[ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMeter { [PreserveSig] int Peak(out float v); }
[ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAudio { [PreserveSig] int Init(int mode, int flags, long dur, long period, [MarshalAs(UnmanagedType.LPArray)] byte[] fmt, IntPtr id); void X1(); void X2(); void X3(); void X4(); void X5(); void X6(); [PreserveSig] int Start(); [PreserveSig] int Stop(); void X9(); [PreserveSig] int SetEvent(IntPtr h); [PreserveSig] int Service(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
[ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ICapture { [PreserveSig] int Get(out IntPtr data, out int frames, out int flags, out long a, out long b); [PreserveSig] int Release(int frames); [PreserveSig] int Next(out int frames); }
[ComImport, Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAsk { [PreserveSig] int Result(out int hr, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
[ComImport, Guid("41D949AB-9862-444A-80F6-C261334DA5EB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDone { void Done(IAsk a); }
[ComImport, Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAgile { }

// 听别的程序在放什么。Windows 10 2004 以后能把自己的声音排除在外；老系统听整个声卡，自己出声的时候不算
class Tap : IDisposable
{
    class Waiter : IDone, IAgile { public readonly ManualResetEvent Ok = new ManualResetEvent(false); public object Got; public void Done(IAsk a) { int hr; object o; if (a.Result(out hr, out o) == 0 && hr == 0) Got = o; Ok.Set(); } }
    [DllImport("Mmdevapi.dll", CharSet = CharSet.Unicode)] static extern int ActivateAudioInterfaceAsync(string path, ref Guid iid, IntPtr p, IDone done, out IAsk op);
    readonly IAudio audio; readonly ICapture cap; public readonly bool Alone; public readonly float[] Ring = new float[Ear.Len]; public long Got; public Func<bool> Mine = () => false; bool dirty; readonly AutoResetEvent ring = new AutoResetEvent(false); readonly Thread feed; volatile bool done;   // Alone：已经把自己排除了
    public Tap(IDevs devs)
    {
        Guid ia = typeof(IAudio).GUID, ic = typeof(ICapture).GUID; object o = null; byte[] f = new byte[18]; BitConverter.GetBytes((short)1).CopyTo(f, 0); BitConverter.GetBytes((short)1).CopyTo(f, 2); BitConverter.GetBytes(Ear.Rate).CopyTo(f, 4); BitConverter.GetBytes(Ear.Rate * 2).CopyTo(f, 8); BitConverter.GetBytes((short)2).CopyTo(f, 12); BitConverter.GetBytes((short)16).CopyTo(f, 14);
        IntPtr args = Marshal.AllocHGlobal(12), var = Marshal.AllocHGlobal(24);
        try
        {
            Marshal.WriteInt32(args, 0, 1); Marshal.WriteInt32(args, 4, Process.GetCurrentProcess().Id); Marshal.WriteInt32(args, 8, 1); for (int i = 0; i < 24; i += 8) Marshal.WriteInt64(var, i, 0); Marshal.WriteInt16(var, 0, 65); Marshal.WriteInt32(var, 8, 12); Marshal.WriteIntPtr(var, 16, args);
            Waiter w = new Waiter(); IAsk op; if (ActivateAudioInterfaceAsync("VAD\\Process_Loopback", ref ia, var, w, out op) == 0 && w.Ok.WaitOne(3000)) o = w.Got;
        }
        catch (Exception) { }
        finally { Marshal.FreeHGlobal(var); Marshal.FreeHGlobal(args); }
        Alone = o != null; if (o == null) { IDev d; if (devs.GetDefault(0, 1, out d) != 0 || d.Activate(ref ia, 23, IntPtr.Zero, out o) != 0) throw new InvalidOperationException("没有声卡"); }
        audio = (IAudio)o; int hr = audio.Init(0, 0x20000 | 0x40000 | unchecked((int)0x80000000) | 0x8000000, 5000000, 0, f, IntPtr.Zero); if (hr != 0) throw new InvalidOperationException("听不了 " + hr.ToString("X"));
        object c; if (audio.Service(ref ic, out c) != 0) throw new InvalidOperationException("听不了"); cap = (ICapture)c; audio.SetEvent(ring.SafeWaitHandle.DangerousGetHandle()); audio.Start();
        feed = new Thread(() => { while (!done) { ring.WaitOne(200); if (!done) try { lock (Ring) Pull(); } catch (Exception) { return; } } }) { IsBackground = true, Name = "取声音" }; feed.SetApartmentState(ApartmentState.MTA); feed.Start();   // 一有数据就取，晚了系统就丢
    }
    void Pull()
    {
        int n; while (cap.Next(out n) == 0 && n > 0)
        {
            IntPtr p; int k, flags; long a, b; if (cap.Get(out p, out k, out flags, out a, out b) != 0) return; dirty |= !Alone && Mine(); short[] s = new short[k]; if ((flags & 2) == 0) Marshal.Copy(p, s, 0, k); cap.Release(k);
            if (dirty) { dirty = false; Got = 0; continue; } for (int i = 0; i < k; i++) Ring[(Got + i) % Ear.Len] = s[i] / 32768f; Got += k;
        }
    }
    public float[] Last() { float[] o = new float[Ear.Len]; lock (Ring) for (int i = 0; i < o.Length; i++) o[i] = Ring[(Got + i) % Ear.Len]; return o; }
    public void Dispose() { done = true; ring.Set(); feed.Join(1000); try { audio.Stop(); } catch (Exception) { } Marshal.ReleaseComObject(cap); Marshal.ReleaseComObject(audio); }
}

class Listen : IDisposable
{
    readonly Thread th; volatile bool stop; volatile string why = ""; public string Why { get { return why; } } public volatile bool On = true; public Func<bool> Mine = () => false; public float Quietest = .004f; public string Trace = "";
    readonly int me = Process.GetCurrentProcess().Id; Ear ear; Tap tap; IDevs devs; double video, silent, tapRetry; readonly Queue<double> heard = new Queue<double>(); double lastEar; long fed; bool talking; double talkedAt;
    public Listen(string weights) { try { ear = new Ear(weights); } catch (IOException) { } catch (ArgumentException) { } th = new Thread(Loop) { IsBackground = true, Name = "听人声", Priority = ThreadPriority.BelowNormal }; th.SetApartmentState(ApartmentState.MTA); th.Start(); }
    public void Dispose() { stop = true; bell.Set(); th.Join(1500); }

    // 播放器一开着出声就算看视频；浏览器要窗口标题是某个视频的页面，首页、搜索页不算
    static readonly Regex Players = new Regex(@"^(PotPlayer.*|vlc|mpv.*|mpc-(hc|be).*|wmplayer|Video\.UI|Microsoft\.Media\.Player|SMPlayer|KMPlayer.*|QQLive|QyClient|QyPlayer|YoukuDesktop|哔哩哔哩|bilibili|QQPlayer|XLPlayer|StormPlayer)$", RegexOptions.IgnoreCase);
    static readonly Regex Web = new Regex(@"^(chrome|msedge|firefox|brave|opera|vivaldi|360se.*|360chrome.*|QQBrowser|SogouExplorer|liebao|zen|librewolf|arc)$", RegexOptions.IgnoreCase);
    static readonly Regex Pages = new Regex(@"_哔哩哔哩_bilibili|\S.* - YouTube( |$|\))|\S.* - ニコニコ|\S.* - niconico|_腾讯视频|_高清.*在线观看|-电影-高清|_爱奇艺|优酷视频|\S.* - Twitch|\S.* - 抖音|_斗鱼|_虎牙|\S.* \| Netflix|西瓜视频|AcFun弹幕视频网", RegexOptions.IgnoreCase);
    public static bool IsVideo(string exe, string title) { return Players.IsMatch(exe) || Web.IsMatch(exe) && Pages.IsMatch(title); }

    delegate bool Each(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(Each f, IntPtr l); [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h); [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(IntPtr h, StringBuilder s, int n); [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    readonly Dictionary<int, string> names = new Dictionary<int, string>(); double namesAt;   // 问程序名很慢，记一分钟
    string NameOf(int pid) { string n; if (!names.TryGetValue(pid, out n)) names[pid] = n = Ask(pid); return n; }
    static string Ask(int pid) { try { using (Process p = Process.GetProcessById(pid)) return p.ProcessName; } catch (ArgumentException) { return ""; } catch (InvalidOperationException) { return ""; } }

    void Loop()
    {
        Stopwatch w = Stopwatch.StartNew(); double last = 0;
        while (!stop)
        {
            double t = w.Elapsed.TotalSeconds, dt = t - last; last = t; if (!On) { Shut(); why = ""; video = 0; talking = false; Nap(1000); continue; }
            try { Once(t, dt); } catch (Exception e) { Trace = e.Message; Shut(); devs = null; meter = null; Nap(3000); }   // 拔耳机、换声卡：过一会儿重来
            Nap(tap != null ? 250 : 1000);
        }
        Shut();
    }
    readonly ManualResetEvent bell = new ManualResetEvent(false); void Nap(int ms) { bell.WaitOne(ms); }
    void Shut() { if (tap != null) { tap.Dispose(); tap = null; } heard.Clear(); }

    // 先问声卡一句「现在响不响」，一点声都没有就不用挨个去问程序。十五秒重新认一次默认声卡，换了耳机也跟得上
    IMeter meter; double meterAt = -99;
    bool Still(double t)
    {
        if (meter == null || t - meterAt > 15)
        {
            meterAt = t; if (meter != null) Marshal.ReleaseComObject(meter); meter = null; if (devs == null) devs = (IDevs)new DevsClass(); IDev d; if (devs.GetDefault(0, 1, out d) != 0) return true;
            Guid id = typeof(IMeter).GUID; object o; int hr = d.Activate(ref id, 23, IntPtr.Zero, out o); Marshal.ReleaseComObject(d); if (hr != 0) return false; meter = (IMeter)o;
        }
        float v; if (meter.Peak(out v) != 0) { Marshal.ReleaseComObject(meter); meter = null; return false; } return v < 1e-5f;
    }
    Dictionary<string, float> Loud()   // 正在出声的程序（不算自己和系统提示音）
    {
        Dictionary<string, float> r = new Dictionary<string, float>(); if (devs == null) devs = (IDevs)new DevsClass(); IDev d; if (devs.GetDefault(0, 1, out d) != 0) return r; Guid id = typeof(ISessions).GUID; object o; if (d.Activate(ref id, 23, IntPtr.Zero, out o) != 0) return r;
        ISessionList l; ((ISessions)o).GetEnum(out l); int n; l.Count(out n);
        for (int i = 0; i < n; i++) { object s; if (l.Get(i, out s) != 0) continue; int pid; ISession k = (ISession)s; if (k.Pid(out pid) >= 0 && pid != me && pid != 0 && k.IsSystem() != 0) { float v; if (((IMeter)s).Peak(out v) == 0 && v > Quietest) { string name = NameOf(pid); float was; r.TryGetValue(name, out was); r[name] = Math.Max(was, v); } } Marshal.ReleaseComObject(s); }
        Marshal.ReleaseComObject(l); Marshal.ReleaseComObject(o); Marshal.ReleaseComObject(d); return r;
    }
    string Watching(ICollection<string> loud)
    {
        string got = null; StringBuilder b = new StringBuilder(400);
        EnumWindows((h, x) => { if (!IsWindowVisible(h) || IsIconic(h)) return true; int pid; GetWindowThreadProcessId(h, out pid); string e = NameOf(pid); if (!loud.Contains(e)) return true; b.Length = 0; if (GetWindowTextW(h, b, 400) == 0) return true; string t = b.ToString(); if ( !IsVideo(e, t)) return true; got = e; return false; }, IntPtr.Zero);
        return got;
    }
    double lookAt = -9; Dictionary<string, float> loud = new Dictionary<string, float>();
    void Once(double t, double dt)
    {
        if (t - lookAt > (Layered.Lite && loud.Count > 0 ? 1.9 : .95))
        {
            if (t - namesAt > 60) { namesAt = t; names.Clear(); }
            double gone = Math.Min(2, t - lookAt); lookAt = t; loud = Still(t) ? new Dictionary<string, float>() : Loud(); silent = loud.Count > 0 ? 0 : silent + gone;
            string v = loud.Count == 0 ? null : Watching(loud.Keys); video = v != null ? Math.Min(8, video + gone) : Math.Max(0, video - gone);   // 连着出声三秒才算，停下八秒才算完
            if (v != null && video >= 3) { why = "在看视频（" + v + "）"; watching = true; } else if (video <= 0) watching = false;
        }
        if (watching) { Shut(); talking = false; return; }
        if (silent > 10 || ear == null) { Shut(); talking = false; why = ""; return; }
        if (tap == null) { if (loud.Count == 0 || t < tapRetry) { why = talking && t - talkedAt < 8 ? why : ""; return; } try { tap = new Tap(devs) { Mine = () => Mine() }; } catch (InvalidOperationException e) { Trace = e.Message; tapRetry = t + 60; return; } }
        if (tap.Got < Ear.Len || t - lastEar < 1) return; if (tap.Got == fed) { heard.Enqueue(0); while (heard.Count > 6) heard.Dequeue(); lastEar = t; } else { fed = tap.Got; lastEar = t; float[] x = tap.Last(); float top = 0; foreach (float q in x) top = Math.Max(top, Math.Abs(q));
        heard.Enqueue(top < Quietest * .5f ? 0 : ear.Voice(x)); while (heard.Count > 6) heard.Dequeue(); } double avg = heard.Average();
        if (heard.Count >= 6 && avg > .75) { talking = true; talkedAt = t; } else if (talking && avg > .55) talkedAt = t; else if (talking && t - talkedAt > 8) talking = false;   // 六秒平均够高才算，间奏八秒以内不来回变
        why = talking ? "有人声（" + string.Join("、", loud.Keys.ToArray()) + "）" : ""; Trace = (tap.Alone ? "" : "整个声卡 ") + "人声 " + string.Join(" ", heard.Select(q => q.ToString("0.00")).ToArray());
    }
    bool watching;
}

partial class Pet
{
    public Listen ears; double duckAt; public bool Ducked { get { return Speaker.Duck < 1; } }
    bool AnySound { get { return Speaker.Busy; } }
    void EarStep(double t)
    {
        if (t < duckAt) return; duckAt = t + .3; if (ears == null) { if (t < 3 || ForceEars == false) return; ears = new Listen(Path.Combine(Program.Dir, "听人声.bin")) { Mine = () => Speaker.Busy }; }
        ears.On = set.Duck; senses.Viewing = ears.Why.StartsWith("在看视频"); Speaker.SetDuck(set.Duck && ears.Why != "" ? .4 : 1);
    }
    public static bool? ForceEars;
}
