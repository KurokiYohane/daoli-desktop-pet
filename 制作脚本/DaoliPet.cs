// 说的道理桌宠。只用系统自带的 .NET Framework，build.ps1 编译。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

static class Program
{
    public static readonly string Dir = AppDomain.CurrentDomain.BaseDirectory;

    // 关掉以后别拖着：电脑占满时系统一条条拆线程能拆十几秒，这期间安装包换不了文件。该存的都存完了，直接结束
    [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr p, int code);
    static void Gone() { Disk.Flush(); TerminateProcess((IntPtr)(-1), 0); }
    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length == 3 && args[0] == "--selftest") { Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException); Application.ThreadException += (o, e) => { SelfTest.Died(e.Exception); Environment.Exit(3); }; SelfTest.Run(args[1], args[2]); Gone(); return; }
        bool first; Fault.Watch();
        using (new Mutex(true, "DaoliDesktopPet", out first))
        {
            if (!first) return;
            try { File.Delete(Path.Combine(Dir, "说的道理桌宠（旧版）.exe")); } catch (Exception) { }   // 换新版时开着的那个 exe 只能先改名
            try { foreach (string f in Directory.GetFiles(Path.Combine(Dir, "压缩图"), "*.pet")) if (File.Exists(Path.ChangeExtension(f, ".px"))) File.Delete(f); } catch (Exception) { }   // 旧格式的小图，新版不用了
            try
            {
                Pet p = Fault.Pet = new Pet(new Settings(Path.Combine(Dir, "设置.ini"))); IntPtr h = p.Handle;
                using (EventWaitHandle quit = new EventWaitHandle(false, EventResetMode.AutoReset, "DaoliDesktopPetQuit"))   // 安装包升级、卸载时用它叫道理先下班
                {
                    ThreadPool.RegisterWaitForSingleObject(quit, delegate { try { p.BeginInvoke((Action)p.Close); } catch (InvalidOperationException) { } }, null, -1, true); Application.Run(p);
                }
            }
            catch (Exception e) { Fault.Note(e, false); MessageBox.Show(e.Message + "\n\n详细的记在旁边的「出错记录.txt」里。", "说的道理桌宠"); }
        }
        Gone();
    }
}

class Settings
{
    readonly string path; public string Path { get { return path; } }
    public int Volume = 70, Ghost = 25, Hunger = 35, Mood = 60, Height = 0, X = int.MinValue, Y = int.MinValue, Every = 5;
    public readonly List<DateTime> Alarms = new List<DateTime>();
    public bool Top = true, Greet = true, Drop = true, Fuss = true, Gods = true, Hinted, Light, Type = true, Sit = true, Job = true, Card = true, Duck = true, Print = true;   // Gods：古神来串门、来偷吃（以前归「自己闹」管）

    public Settings(string p)
    {
        path = p; if (p != null) Disk.Flush(); Disk.Mend(p);
        if (p == null || !File.Exists(p)) return;
        foreach (string line in File.ReadAllLines(p))
        {
            int i = line.IndexOf('='), v;
            if (line.StartsWith("闹铃=")) { foreach (string s in line.Substring(3).Split(' ')) { DateTime a; if (DateTime.TryParseExact(s, "yyyyMMddHHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out a)) Alarms.Add(a); } continue; }
            if (i < 0 || !int.TryParse(line.Substring(i + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v)) continue;
            switch (line.Substring(0, i))
            {
                case "音量": Volume = Math.Max(0, Math.Min(100, v)); break;
                case "鬼叫比例": Ghost = Math.Max(0, Math.Min(100, v)); break;
                case "高度": Height = v; break;
                case "X": X = v; break;
                case "Y": Y = v; break;
                case "置顶": Top = v != 0; break;
                case "进出场": Greet = v != 0; break;
                case "掉韭菜盒子": Drop = v != 0; break;
                case "自己闹": Fuss = v != 0; break;
                case "古神": Gods = v != 0; break;
                case "轻量": Light = v != 0; break;
                case "跟着打字": Type = v != 0; break;
                case "坐窗口": Sit = v != 0; break;
                case "打工": Job = v != 0; break;
                case "战绩": Card = v != 0; break;
                case "自动小声": Duck = v != 0; break;
                case "活字印刷": Print = v != 0; break;
                case "闹间隔": Every = Math.Max(1, Math.Min(240, v)); break;
                case "饿": Hunger = Math.Max(0, Math.Min(100, v)); break;
                case "心情": Mood = Math.Max(0, Math.Min(100, v)); break;
                case "提示过": Hinted = v != 0; break;
            }
        }
    }

    public void Save()
    {
        if (path == null) return;
        try
        {
            Disk.Later(path, new[] { "音量=" + Volume, "鬼叫比例=" + Ghost, "高度=" + Height, "X=" + X, "Y=" + Y, "置顶=" + (Top ? 1 : 0), "进出场=" + (Greet ? 1 : 0),
                "掉韭菜盒子=" + (Drop ? 1 : 0), "自己闹=" + (Fuss ? 1 : 0), "古神=" + (Gods ? 1 : 0), "提示过=" + (Hinted ? 1 : 0), "轻量=" + (Light ? 1 : 0), "跟着打字=" + (Type ? 1 : 0), "坐窗口=" + (Sit ? 1 : 0), "打工=" + (Job ? 1 : 0), "战绩=" + (Card ? 1 : 0), "自动小声=" + (Duck ? 1 : 0), "活字印刷=" + (Print ? 1 : 0), "闹间隔=" + Every, "闹铃=" + string.Join(" ", Alarms.Select(a => a.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture)).ToArray()), "饿=" + Hunger, "心情=" + Mood }, Encoding.UTF8);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

class Clip { public string File, Text; public short[] Pcm = new short[0]; public int LeadMs; public string Error; public double Seconds { get { return Pcm.Length / 44100.0; } } }

// 用 Windows 自带解码器把 mp3 / wav / m4a / wma 解到内存（44100 单声道），并剪掉开头的空白
static class Decoder
{
    static readonly Guid Major = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"), Sub = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"),
        Audio = new Guid("73647561-0000-0010-8000-00AA00389B71"), Pcm = new Guid("00000001-0000-0010-8000-00AA00389B71"),
        Channels = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a"), Rate = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba"), Bits = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");
    static readonly int started = MFStartup(0x20070, 1);

    public static Clip Load(string file)
    {
        if (Layered.Blind) return Guess(file);
        lock (warm) { int i = warm.FindIndex(k => k.File == file); if (i >= 0) { Clip k = warm[i]; warm.RemoveAt(i); warm.Add(k); return new Clip { File = file, Pcm = k.Pcm, LeadMs = k.LeadMs }; } }
        Clip c = new Clip { File = file };
        try { c.Pcm = Trim(Decode(file), out c.LeadMs); if (c.Pcm.Length == 0) c.Error = "没有声音"; }
        catch (Exception e) { c.Error = e.Message; }
        if (c.Error == null && c.Seconds < 6) lock (warm) { if (!warm.Any(k => k.File == file)) warm.Add(new Clip { File = file, Pcm = c.Pcm, LeadMs = c.LeadMs }); if (warm.Count > 12) warm.RemoveAt(0); }
        return c;
    }
    static readonly List<Clip> warm = new List<Clip>();   // 最近念过的十二句短的留着，同一句再念不用重新解码

    // 盲跑：不解码，按文件头的码率估个长度，读过的记着
    static readonly Dictionary<string, Clip> guessed = new Dictionary<string, Clip>(); static readonly int[] Kbps = { 0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 128 }, Kbps2 = { 0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160, 64 };
    static Clip Guess(string file)
    {
        lock (guessed)
        {
            Clip c; if (guessed.TryGetValue(file, out c)) return c; c = new Clip { File = file }; if (!File.Exists(file)) { c.Error = "没有这个文件"; return c; }
            byte[] b = File.ReadAllBytes(file); double rate = 88200; int i = 0; if (b.Length > 10 && b[0] == 'I' && b[1] == 'D') i = 10 + (b[6] << 21 | b[7] << 14 | b[8] << 7 | b[9]);
            if (!file.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)) { while (i < b.Length - 4 && !(b[i] == 255 && (b[i + 1] & 0xE0) == 0xE0)) i++; if (i < b.Length - 4) rate = Math.Max(8, ((b[i + 1] >> 3 & 3) == 3 ? Kbps : Kbps2)[b[i + 2] >> 4]) * 125; }
            c.Pcm = new short[(int)(Math.Min(60, (b.Length - Math.Min(i, b.Length)) / rate) * 44100) + 1]; return guessed[file] = c;
        }
    }

    static short[] Decode(string file)
    {
        IReader r; IType t; const int stream = -3;   // 第一条音轨
        MFCreateSourceReaderFromURL(file, IntPtr.Zero, out r);
        MFCreateMediaType(out t);
        Guid k = Major, v = Audio; t.SetGUID(ref k, ref v);
        k = Sub; v = Pcm; t.SetGUID(ref k, ref v);
        r.SetCurrentMediaType(stream, IntPtr.Zero, t);
        IType got; int ch, rate, bits;
        r.GetCurrentMediaType(stream, out got);
        k = Channels; got.GetUINT32(ref k, out ch); k = Rate; got.GetUINT32(ref k, out rate); k = Bits; got.GetUINT32(ref k, out bits);
        MemoryStream all = new MemoryStream();
        while (true)
        {
            int actual, flags, len, max; long time; ISample s;
            r.ReadSample(stream, 0, out actual, out flags, out time, out s);
            if (s != null)
            {
                IBuffer b; IntPtr p;
                s.ConvertToContiguousBuffer(out b);
                b.Lock(out p, out max, out len);
                byte[] part = new byte[len]; Marshal.Copy(p, part, 0, len); all.Write(part, 0, len);
                b.Unlock(); Marshal.ReleaseComObject(b); Marshal.ReleaseComObject(s);
            }
            if ((flags & 3) != 0) break;   // 出错或到头
        }
        Marshal.ReleaseComObject(got); Marshal.ReleaseComObject(t); Marshal.ReleaseComObject(r);

        byte[] d = all.GetBuffer(); int bytes = bits / 8, frame = bytes * ch, n = (int)all.Length / frame;
        float[] mono = new float[n];
        for (int i = 0; i < n; i++)
        {
            float sum = 0;
            for (int j = 0; j < ch; j++)
            {
                int o = i * frame + j * bytes;
                sum += bytes == 1 ? (d[o] - 128) * 256 : (short)(d[o + bytes - 2] | d[o + bytes - 1] << 8);
            }
            mono[i] = sum / ch;
        }
        short[] y = new short[(int)((long)n * 44100 / rate)];
        for (int i = 0; i < y.Length; i++)
        {
            double x = (double)i * rate / 44100; int a = (int)x; double f = x - a;
            y[i] = (short)(mono[a] * (1 - f) + mono[Math.Min(n - 1, a + 1)] * f);
        }
        return y;
    }

    // 10ms 一格量响度。比最响处低 18 dB 以内、并且明显高过底噪，才算开始说话
    static short[] Trim(short[] a, out int leadMs)
    {
        const int w = 441; int n = a.Length / w; leadMs = 0;
        if (n < 4) return a;
        double[] db = new double[n];
        for (int i = 0; i < n; i++) { double e = 1; for (int j = 0; j < w; j++) { double s = a[i * w + j]; e += s * s; } db[i] = 10 * Math.Log10(e / w); }
        double[] o = db.OrderBy(x => x).ToArray();
        double loud = o[n * 95 / 100], need = Math.Min(loud - 6, Math.Max(loud - 18, o[n / 10] + 8));
        int at = 0;
        while (at < n - 1 && !(db[at] > need && Enumerable.Range(at, Math.Min(5, n - at)).Count(i => db[i] > need) >= Math.Min(3, n - at))) at++;
        if (at >= n - 1) at = 0;
        int cut = Math.Max(0, at * w - 220);   // 起音前留 5ms
        leadMs = cut * 1000 / 44100;
        short[] r = new short[a.Length - cut]; Array.Copy(a, cut, r, 0, r.Length);
        for (int i = 0; i < 88 && i < r.Length; i++) r[i] = (short)(r[i] * i / 88);   // 2ms 淡入防爆音
        return r;
    }

    [DllImport("mfplat.dll")] static extern int MFStartup(int version, int flags);
    [DllImport("mfplat.dll", PreserveSig = false)] static extern void MFCreateMediaType(out IType t);
    [DllImport("mfreadwrite.dll", PreserveSig = false, CharSet = CharSet.Unicode)] static extern void MFCreateSourceReaderFromURL(string url, IntPtr attr, out IReader r);

    // 只声明用得到的方法，其余占位（顺序必须和系统接口一致）
    [ComImport, Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IType
    {
        void a0(); void a1(); void a2(); void a3(); void GetUINT32(ref Guid key, out int v); void a5(); void a6(); void a7(); void a8(); void a9();
        void b0(); void b1(); void b2(); void b3(); void b4(); void b5(); void b6(); void b7(); void b8(); void b9();
        void c0(); void SetGUID(ref Guid key, ref Guid v);
    }
    [ComImport, Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IReader
    {
        void a0(); void a1(); void a2(); void GetCurrentMediaType(int stream, out IType t); void SetCurrentMediaType(int stream, IntPtr zero, IType t); void a5();
        void ReadSample(int stream, int control, out int actual, out int flags, out long time, out ISample s);
    }
    [ComImport, Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISample
    {
        void a0(); void a1(); void a2(); void a3(); void a4(); void a5(); void a6(); void a7(); void a8(); void a9();
        void b0(); void b1(); void b2(); void b3(); void b4(); void b5(); void b6(); void b7(); void b8(); void b9();
        void c0(); void c1(); void c2(); void c3(); void c4(); void c5(); void c6(); void c7(); void c8(); void c9();
        void d0(); void d1(); void d2(); void d3(); void d4(); void d5(); void d6(); void d7(); void ConvertToContiguousBuffer(out IBuffer b);
    }
    [ComImport, Guid("045FA593-8799-42b8-BC8D-8968C6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IBuffer { void Lock(out IntPtr p, out int max, out int len); void Unlock(); }
}

// 直接把整段声音交给声卡。设备开着不关，所以按下就响；20 秒没用再关掉，不妨碍电脑休眠
class Speaker
{
    // 碰声卡的活全在「声卡」这条线程上排队做。电脑忙的时候开、停、问进度都可能等上几秒，等的是它，画面不等。
    // 画面这边只看表：几点开始响的、多长，就知道放到哪、放完没有
    static readonly System.Collections.Concurrent.BlockingCollection<Action> jobs = new System.Collections.Concurrent.BlockingCollection<Action>(); static readonly List<Speaker> fresh = new List<Speaker>();
    static Speaker() { new Thread(Loop) { IsBackground = true, Name = "声卡", Priority = ThreadPriority.AboveNormal }.Start(); }
    static void Loop()
    {
        while (true)
        {
            Action a; if (jobs.TryTake(out a, fresh.Count > 0 ? 8 : -1)) try { a(); } catch (Exception) { }   // 声卡被拔掉之类的，这句不响就算了
            for (int i = fresh.Count - 1; i >= 0; i--) if (fresh[i].Heard()) fresh.RemoveAt(i);
        }
    }

    readonly object gate = new object(); int id; bool pending, want; long asked, began; short[] pcm = new short[0]; int from;   // 画面这边的账
    IntPtr dev, hdr, mem; int ran; long wrote;   // 只有声卡线程碰

    public static Func<double> Fake; double fakeTo, fakeFrom;   // 盲跑：不开声卡，按模拟的时间算有没有放完
    static double Since(long t) { return (Stopwatch.GetTimestamp() - t) / (double)Stopwatch.Frequency; }
    public void Ready() { if (Fake != null) return; lock (gate) { if (want) return; want = true; } jobs.Add(OpenDev); }
    void OpenDev()
    {
        if (dev != IntPtr.Zero) return; byte[] f = new byte[18];   // WAVEFORMATEX：PCM 单声道 44100 16 位
        BitConverter.GetBytes((short)1).CopyTo(f, 0); BitConverter.GetBytes((short)1).CopyTo(f, 2); BitConverter.GetBytes(44100).CopyTo(f, 4);
        BitConverter.GetBytes(88200).CopyTo(f, 8); BitConverter.GetBytes((short)2).CopyTo(f, 12); BitConverter.GetBytes((short)16).CopyTo(f, 14);
        if (waveOutOpen(out dev, -1, f, IntPtr.Zero, IntPtr.Zero, 0) != 0) dev = IntPtr.Zero;
    }

    public void Play(short[] data, double volume) { Start(data, 0, volume); }

    // 自动小声：所有喇叭一起乘。正在响的从当前位置接着放，三分之一秒里滑过去
    public static double Duck = 1; static readonly HashSet<Speaker> live = new HashSet<Speaker>(); double vol = 1, was = 1; static Speaker[] Live { get { lock (live) return live.ToArray(); } } public static bool Busy { get { return Live.Any(s => s.Playing); } }
    public static void SetDuck(double v) { if (Math.Abs(v - Duck) < .001) return; double old = Duck; Duck = v; foreach (Speaker s in Live) if (s.Playing) { s.was = old; s.SetVolume(s.vol); } }
    public double Gain { get { return vol * Duck; } }

    void Start(short[] data, int at, double volume)
    {
        if (Fake != null) { pcm = data; vol = volume; fakeFrom = Fake() - at / 44100.0; fakeTo = fakeFrom + data.Length / 44100.0; return; }
        double from0 = was == 1 && Duck < 1 && at == 0 ? Duck : was, duck = Duck; vol = volume; bool slide = at > 0 && from0 != duck; was = duck; int my;
        lock (gate) { my = ++id; pcm = data; from = at; pending = want = true; began = 0; asked = Stopwatch.GetTimestamp(); } lock (live) live.Add(this);
        jobs.Add(() => Run(my, data, at, volume, slide, from0, duck));
    }
    void Run(int my, short[] data, int at, double volume, bool slide, double from0, double duck)
    {
        lock (gate) { if (my != id) return; if (Since(asked) > Patience) { pending = false; return; } }   // 又有新的了；或者等太久，这句已经过时了
        Reset(); OpenDev(); if (dev == IntPtr.Zero) { Fail(my); return; }
        short[] s = new short[data.Length - at];
        for (int i = 0; i < s.Length; i++) s[i] = (short)(data[at + i] * volume * (slide && i < 14700 ? from0 + (duck - from0) * i / 14700.0 : duck));
        mem = Marshal.AllocHGlobal(s.Length * 2 + 2); Marshal.Copy(s, 0, mem, s.Length);
        hdr = Marshal.AllocHGlobal(48);
        for (int i = 0; i < 48; i++) Marshal.WriteByte(hdr, i, 0);
        Marshal.WriteIntPtr(hdr, mem); Marshal.WriteInt32(hdr, 8, s.Length * 2);
        if (waveOutPrepareHeader(dev, hdr, 48) != 0 || waveOutWrite(dev, hdr, 48) != 0) { Shut(); Fail(my); return; }   // 设备被拔掉了：下次重开
        ran = my; wrote = Stopwatch.GetTimestamp(); if (!fresh.Contains(this)) fresh.Add(this);
    }
    void Fail(int my) { lock (gate) if (my == id) { pending = false; began = 0; } }
    bool Heard()   // 真的出声了没有：出声了就把表对上，嘴型和音游都照这个走
    {
        lock (gate) if (ran != id || !pending) return true; if (dev == IntPtr.Zero || hdr == IntPtr.Zero) { Fail(ran); return true; }
        int[] t = { 2, 0, 0 }; waveOutGetPosition(dev, t, 12); int p = t[0] == 2 ? t[1] : t[1] / 2; if (p <= 0 && Since(wrote) < .5) return false;
        lock (gate) if (ran == id) { pending = false; began = Stopwatch.GetTimestamp() - (long)(p / 44100.0 * Stopwatch.Frequency); } return true;
    }

    const double Patience = 3;   // 声卡三秒都没理人，就当这句没说
    public int Position   // 这段声音放到第几个采样了
    {
        get { if (Fake != null) return (int)(Math.Max(0, Math.Min(fakeTo, Fake()) - fakeFrom) * 44100); lock (gate) return pending ? from : began == 0 ? 0 : (int)Math.Min(pcm.Length, from + Since(began) * 44100); }
    }
    public bool Playing { get { if (Fake != null) return Fake() < fakeTo; lock (gate) return pending ? Since(asked) < Patience : began != 0 && Since(began) < (pcm.Length - from) / 44100.0 + .02; } }
    public bool Open { get { lock (gate) return want; } }

    public void SetVolume(double v) { if (Fake != null) { vol = v; return; } if (Playing) Start(pcm, Position, v); }

    public void Stop()
    {
        fakeTo = 0; lock (live) live.Remove(this); lock (gate) { if (!pending && began == 0) return; id++; pending = false; began = 0; } jobs.Add(Reset);
    }
    void Reset()
    {
        if (hdr == IntPtr.Zero) return; waveOutReset(dev); waveOutUnprepareHeader(dev, hdr, 48);
        Marshal.FreeHGlobal(hdr); Marshal.FreeHGlobal(mem); hdr = mem = IntPtr.Zero;
    }
    void Shut() { Reset(); if (dev != IntPtr.Zero) waveOutClose(dev); dev = IntPtr.Zero; }
    public void Close() { Stop(); lock (gate) { if (!want) return; want = false; } jobs.Add(() => { lock (gate) if (want) return; Shut(); }); }

    [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h, int id, byte[] fmt, IntPtr cb, IntPtr inst, int flags);
    [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, int size);
    [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr h, IntPtr hdr, int size);
    [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h, IntPtr hdr, int size);
    [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h);
    [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);
    [DllImport("winmm.dll")] static extern int waveOutGetPosition(IntPtr h, [In, Out] int[] t, int size);
}

// 语音用法.txt：哪条语音在什么场合说、是什么意思
class Usage
{
    public class Item { public string Name, Hint; public string[] When; }
    readonly string path; DateTime stamp; double nextLook; public Dictionary<string, Item> All = new Dictionary<string, Item>(); public readonly List<string> Bad = new List<string>();
    public Usage(string path) { this.path = path; Read(); }
    public void Refresh(double t) { if (t < nextLook) return; nextLook = t + 3; if (File.GetLastWriteTimeUtc(path) != stamp) Read(); }
    void Read()
    {
        try
        {
            DateTime now = File.GetLastWriteTimeUtc(path); Dictionary<string, Item> d = new Dictionary<string, Item>(); Bad.Clear();
            if (File.Exists(path)) foreach (string raw in File.ReadAllLines(path))
            {
                string s = raw.Trim('\uFEFF', ' ', '\t'); if (s == "" || s[0] == '#') continue;
                int i = s.IndexOf(" = "); if (i < 1) { Bad.Add(s); continue; }
                string[] p = s.Substring(i + 3).Split(new[] { " / " }, 2, StringSplitOptions.None); string n = s.Substring(0, i).Trim();
                d[n] = new Item { Name = n, When = p[0].Replace('：', ':').Split(new[] { ' ', '\u3000' }, StringSplitOptions.RemoveEmptyEntries), Hint = p.Length > 1 ? p[1].Trim() : "" };
            }
            All = d; stamp = now;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    static string Of(string file) { return Path.GetFileNameWithoutExtension(file); }
    public bool Listed(string file) { return All.ContainsKey(Of(file)); }
    public bool In(string file, string when) { Item i; return All.TryGetValue(Of(file), out i) && i.When.Contains(when); }
    public bool Free(string file, string when) { return !Listed(file) || In(file, when); }   // 没写进表里的照旧随便抽
}

// 从 语音/鬼叫、语音/说话、语音/急眼 里抽。隔一会儿重新看一遍文件夹，新加的文件不用重开就能抽到
class Picker
{
    static readonly string[] Ext = { ".mp3", ".wav", ".m4a", ".wma" };
    readonly string root;
    readonly Random rnd = new Random();
    readonly List<string> recent = new List<string>();

    public readonly Usage Use;
    public readonly Moods Moods; public string Mood = "一般";
    public bool Fits(string f) { return Moods.Fits(f, Mood); }
    public Picker(string root) { this.root = root; Moods = new Moods(Path.Combine(Path.GetDirectoryName(root), "语音心情.txt")); Use = new Usage(Path.Combine(Path.GetDirectoryName(root), "语音用法.txt")); }
    string[] Loose(string kind, string when) { return Files(kind).Where(f => Use.Free(f, when)).ToArray(); }

    public string[] Files(string kind)
    {
        Seen s; lock (seen) seen.TryGetValue(kind, out s); if (s == null) return Look(kind);
        if (Environment.TickCount - s.At > 20000) { s.At = Environment.TickCount; Task.Run(() => Look(kind)); }   // 二十秒重翻一次文件夹，在后台翻，先用着上回的
        return (string[])s.All.Clone();
    }
    class Seen { public int At; public string[] All; } readonly Dictionary<string, Seen> seen = new Dictionary<string, Seen>();
    string[] Look(string kind)
    {
        string d = Path.Combine(root, kind); string[] all = new string[0];
        try { if (Directory.Exists(d)) all = Directory.GetFiles(d).Where(f => Ext.Contains(Path.GetExtension(f).ToLowerInvariant())).ToArray(); } catch (IOException) { }
        lock (seen) seen[kind] = new Seen { At = Environment.TickCount, All = all }; return (string[])all.Clone();
    }
    public string[] All { get { return Files("鬼叫").Concat(Files("说话")).Concat(Files("急眼")).Concat(Files("古神语")).ToArray(); } }

    bool calling;
    public string Next(int ghostPercent)
    {
        if (Mood == "差" && !calling && rnd.Next(100) < 40) { calling = true; try { return Angry(); } finally { calling = false; } }   // 有点急眼的时候，四成是急眼的话
        bool ghost = rnd.Next(100) < ghostPercent;
        return From(Now(Loose(ghost ? rnd.Next(3) == 0 && Files("古神语").Length > 0 ? "古神语" : "鬼叫" : "说话", "点它"))) ?? From(Now(Loose(ghost ? "说话" : "鬼叫", "点它")));
    }
    // 这个心情能说的；六成从「专门这个心情说」的里头挑，听得出差别
    string[] Now(string[] all) { string[] can = all.Where(Fits).ToArray(), own = can.Where(f => Moods.Only(f, Mood)).ToArray(); return own.Length > 3 && rnd.Next(100) < 60 ? own : can; }
    // 急眼：多半是急眼文件夹，三成是听着像急了的古神语，还有一些平时的话
    public string Angry()
    {
        int r = rnd.Next(100); string[] odd = r < 30 ? Files("古神语").Where(f => Use.In(f, "狂点")).ToArray() : r < 42 ? Files("说话").Concat(Files("鬼叫")).Where(f => Moods.Only(f, "急眼") && Use.Free(f, "狂点")).ToArray() : new string[0];
        return From(odd) ?? From(Loose("急眼", "狂点")) ?? Next(100);
    }

    // 最近放过的先不放：每类的一半以内不重复
    public string From(string[] all)
    {
        if (all.Length == 0) return null;
        HashSet<string> old = new HashSet<string>(all.Intersect(recent).OrderByDescending(f => recent.LastIndexOf(f)).Take(all.Length / 2));
        string[] fresh = all.Where(f => !old.Contains(f)).ToArray();
        string pick = fresh[rnd.Next(fresh.Length)];
        recent.Remove(pick); recent.Add(pick);
        return pick;
    }
}

// 接下来要放的几条在后台提前解码好，点下去直接出声；再点就打断换新的
class Voice
{
    // 玩法台词 → 文件名（不带后缀，三个语音文件夹里都找）。想换台词改这里，或者直接替换同名文件
    static readonly Dictionary<string, string[]> Cues = new Dictionary<string, string[]> {
        { "吃",   new[] { "啊好吃", "贼几把好吃", "贼几把好吃老好吃了", "韭菜盒子" } },
        { "撑",   new[] { "这不炫狗吗？你mlgb啊你吃猪食啊", "炫狗" } },
        { "冲",   new[] { "冲刺", "冲！", "冲刺，冲" } },
        { "送走", new[] { "嘟嘟嘟，给你马愉悦送走", "嘟嘟嘟嘟给你妈愉悦送走" } },
        { "你好", new[] { "大家好啊，我是电棍 欧内的手，好汉" } },
        { "别追", new[] { "别追啦！" } },
        { "抓到", new[] { "哥 我错了", "撤一下" } },
        { "原子弹", new[] { "原子弹" } },
        { "回来", new[] { "我的原子弹回来辣" } },
        { "梭哈", new[] { "All in" } },
        { "赢",   new[] { "奥利安费 All in" } },
        { "输",   new[] { "完了", "失败了", "我就白给了纯白给" } },
        { "饭点", new[] { "我们吃什么", "你饿不饿，你要饿就你吃", "我想吃什么就吃什么" } },
        { "深夜", new[] { "歇了兄弟们歇了歇了歇了", "拜拜" } },
        { "开工", new[] { "启动", "干就完了", "这把得拿下啊" } },
        { "盯着", new[] { "他在干嘛想拍真眼怎么", "好的" } },
        { "念叨", new[] { "念经", "古神语", "古神语_2", "电棍の笑" } },
    };

    readonly Picker picker;
    readonly Settings set;
    readonly Random rnd = new Random();
    readonly Dictionary<string, Task<Clip>> warm = new Dictionary<string, Task<Clip>>();
    readonly Queue<Task<Clip>> calm = new Queue<Task<Clip>>(), angry = new Queue<Task<Clip>>();
    readonly Stopwatch clock = Stopwatch.StartNew();
    public readonly Speaker Out = new Speaker();
    double busyUntil, idleAt;
    public Clip Playing;
    public Action<Clip> Said = delegate { };
    public bool Scripted;   // 玩法里的固定台词，不触发「说到」
    public bool Busy { get { return Out.Playing && clock.Elapsed.TotalSeconds < busyUntil; } }

    public Voice(Picker p, Settings s) { picker = p; set = s; Refill(); }

    static Task<Clip> Load(string file) { return file == null ? null : Layered.Blind ? Task.FromResult(Decoder.Load(file)) : Task.Run(() => Decoder.Load(file)); }

    void Refill()
    {
        while (calm.Count < 4) { Task<Clip> t = Load(picker.Next(set.Ghost)); if (t == null) break; calm.Enqueue(t); }
        while (angry.Count < 4) { Task<Clip> t = Load(picker.Angry()); if (t == null) break; angry.Enqueue(t); }
    }

    public void SetMood(string m, double t) { bool file = picker.Moods.Refresh(t); if (m == picker.Mood && !file) return; picker.Mood = m; GhostChanged(); }   // 心情变了，先备好的那几句作废
    public bool Suits(string f) { return picker.Fits(f); } public Moods Moods { get { return picker.Moods; } }
    public void GhostChanged() { calm.Clear(); Refill(); }

    public void Play() { Draw(calm, 0); }
    public void PlayAngry(double hold) { Draw(angry, hold); }

    void Draw(Queue<Task<Clip>> q, double hold)
    {
        Scripted = false;
        for (int i = 0; i < 6; i++)   // 坏文件跳过，换下一条
        {
            if (q.Count == 0) Refill();
            if (q.Count == 0) return;
            for (int k = 0; k < q.Count && !q.Peek().IsCompleted; k++) q.Enqueue(q.Dequeue());   // 先说已经解好的
            Task<Clip> t = q.Dequeue(); if (!t.IsCompleted) { Soon(t, hold, false); break; }
            if (t.Result.Error == null) { Start(t.Result, hold); break; }
        }
        Refill();
    }
    // 还没解码好：不干等，记着，好了马上说。三秒还没好就算了，话已经凉了
    Task<Clip> soon; double soonHold, soonBy; bool soonScript;
    void Soon(Task<Clip> t, double hold, bool scripted) { if (t.IsCompleted) { if (t.Result.Error == null) { Scripted = scripted; Start(t.Result, hold); } return; } soon = t; soonHold = hold; soonScript = scripted; soonBy = clock.Elapsed.TotalSeconds + 3; }
    void SoonStep() { if (soon == null) return; if (clock.Elapsed.TotalSeconds > soonBy) { soon = null; return; } if (!soon.IsCompleted) return; Task<Clip> t = soon; soon = null; Soon(t, soonHold, soonScript); }
    public static Clip Got(Task<Clip> t, int ms = 60) { return t != null && t.Wait(ms) ? t.Result : null; }   // 最多等一眨眼

    // hold 秒内连点不会把这句打断
    void Start(Clip c, double hold)
    {
        soon = null; Out.Play(c.Pcm, set.Volume / 100.0);
        Playing = c; busyUntil = clock.Elapsed.TotalSeconds + hold;
        idleAt = clock.Elapsed.TotalSeconds + c.Seconds + 20;
        Said(c);
    }

    string Find(string cue)
    {
        string[] hit = cue == "撞" ? picker.Files("鬼叫").Where(f => new FileInfo(f).Length < 40000).ToArray()   // 只要短的鬼叫
            : picker.All.Where(f => Cues[cue].Contains(Path.GetFileNameWithoutExtension(f)) && !picker.Use.Listed(f) || picker.Use.In(f, cue) || cue == "念叨" && f.Contains("\\古神语\\") && rnd.Next(12) == 0).ToArray();
        return hit.Length == 0 ? null : hit[rnd.Next(hit.Length)];
    }

    public void Warm(string cue)
    {
        if (warm.ContainsKey(cue)) return;
        Task<Clip> t = Load(Find(cue));
        if (t != null) warm[cue] = t;
    }

    public void Say(string cue, double hold)
    {
        Warm(cue);
        Task<Clip> t;
        if (!warm.TryGetValue(cue, out t)) return;
        warm.Remove(cue);
        Soon(t, hold, true);
    }

    // 反应表里的一类。平时不碰急眼的，除非写了 急眼/
    public string[] Matching(Regex topic)
    {
        bool angryToo = topic.ToString().Contains("急眼");
        return picker.All.Where(f => { string d = Path.GetFileName(Path.GetDirectoryName(f)); return (angryToo || d != "急眼") && (d != "古神语" || topic.ToString().Contains("古神语/")) && (topic.IsMatch(Path.GetFileNameWithoutExtension(f)) || topic.IsMatch(d + "/")); }).ToArray();
    }

    // 按文件名找，不带后缀，急眼的也找
    public string FileOf(string name) { return picker.All.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f) == name); }
    public string Chant() { return picker.From(picker.Files("古神语")); }   // 随便来一句古神语
    public string[] Lines { get { return picker.Files("说话").Concat(picker.Files("鬼叫")).Select(f => Path.GetFileNameWithoutExtension(f)).Where(s => s.Length < 16 && !Regex.IsMatch(s, @"[(_]")).ToArray(); } }

    // 这个场合能说的：表里写着的（急眼的也算）
    public string[] For(string when) { string[] a = picker.All.Where(f => picker.Use.In(f, when)).ToArray(), m = a.Where(picker.Fits).ToArray(); return m.Length > 0 ? m : a; }
    public Usage Use { get { return picker.Use; } } public static string[] CueNames { get { return Cues.Keys.ToArray(); } }
    public string Pick(string[] files) { return picker.From(files); }

    // name：反应表里的分类名。写进「语音用法」的只认表里写的场合，不再按文件名里的字去碰
    public string[] Suited(Regex topic, string name) { string[] m = Matching(topic); return name == null ? m : m.Where(f => !Use.Listed(f)).Concat(For(name)).ToArray(); }
    public void SayTopic(Regex topic, double hold, string name = null)
    {
        string f = picker.From(Suited(topic, name)); if (f == null) return;
        Soon(Load(f), hold, true);
    }

    public void SayClip(Clip c, double hold) { Scripted = true; Start(c, hold); }

    public void Stop() { soon = null; Out.Stop(); Playing = null; }
    public Action<double> Also = v => { };
    public void ApplyVolume() { Also(set.Volume / 100.0); Out.SetVolume(set.Volume / 100.0); }
    public void Rest() { SoonStep(); if (Out.Open && clock.Elapsed.TotalSeconds > idleAt) Out.Close(); }
    public void WakeUp() { Out.Ready(); idleAt = Math.Max(idleAt, clock.Elapsed.TotalSeconds + 20); }

    // 文件名 → 对话框里的字
    public static string Words(string file)
    {
        string s = Path.GetFileNameWithoutExtension(file);
        if (s.Contains(" - 1.")) s = s.Substring(s.IndexOf(" - 1.") + 3);
        s = Regex.Replace(s, @"(_\d+|\s*\(\d+\)|\s*全损)+$", "");
        s = Regex.Replace(s, @"\s+", " ").Trim(' ', '、').Replace("电棍 欧内", "电棍\n欧内");
        return s.Length > 70 ? s.Substring(0, 70) + "…" : s;
    }
}

// 透明、不进 Alt+Tab、不抢焦点的窗口
class Layered : Form
{
    public static readonly float dpi = Dpi();
    static float Dpi() { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiY / 96f; }

    protected Layered()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
    }

    // 轻量模式：换小图、少画几次。MovedAt：上次有东西在动的时间，没东西动时主循环就放慢
    // Blind：盲跑（自测用）。分层窗口没交过图系统就不显示，所以不交图、不解码、不开声卡，玩法照跑，屏幕上什么都没有
    public static bool Blind; public static bool Lite; public static int MovedAt = Environment.TickCount;
    bool ghost; protected virtual bool Real { get { return false; } }   // 盲跑时除了道理自己，别的窗口只记着「开没开」，不真建
    public new bool Visible { get { return Blind && !Real ? ghost : base.Visible; } set { base.Visible = value; } }
    protected override void SetVisibleCore(bool on) { if (Blind && !Real) ghost = on; else base.SetVisibleCore(on); }
    public new void Close() { if (!Blind || Real || IsHandleCreated) { base.Close(); return; } if (IsDisposed) return; ghost = false; OnFormClosed(new FormClosedEventArgs(CloseReason.UserClosing)); Dispose(); }
    protected static double Step(double angle) { return Lite ? Math.Round(angle) : Math.Round(angle * 2) / 2; }   // 转不到半度就不重画，轻量时 1 度一格
    protected static void Moved() { MovedAt = Environment.TickCount; }
    protected override void OnMove(EventArgs e) { Moved(); base.OnMove(e); }
    protected override void OnResize(EventArgs e) { Moved(); base.OnResize(e); }

    // 挪窗口。正常的 SetBounds 要走一整套消息，一次半毫秒；分层窗口可以直接告诉系统新位置，画图时连图带位置一次交过去
    bool pushed, drawing;
    protected override void SetBoundsCore(int x, int y, int w, int h, BoundsSpecified s)
    {
        if (Blind && !Real) { UpdateBounds(x, y, w, h); return; }
        if (!pushed || !IsHandleCreated || !drawing && (w != Width || h != Height)) { base.SetBoundsCore(x, y, w, h, s); return; }
        UpdateBounds(x, y, w, h); if (drawing || Blind) return; if (batch) { if (!moving.Contains(this)) moving.Add(this); return; }
        Point p = new Point(x, y); UpdateLayered(Handle, IntPtr.Zero, ref p, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero, 0);
    }
    // 一拍里要挪的窗攒到最后一起交，比一个个挪省一多半
    static bool batch; static readonly List<Layered> moving = new List<Layered>();
    protected static void Gather() { batch = true; }
    protected static void Settle()
    {
        batch = false; if (moving.Count == 0) return; IntPtr h = BeginDeferWindowPos(moving.Count);
        foreach (Layered f in moving) if (!f.IsDisposed && f.IsHandleCreated && h != IntPtr.Zero) h = DeferWindowPos(h, f.Handle, IntPtr.Zero, f.Left, f.Top, 0, 0, 0x71D);   // 不改大小、不换前后、不重画、不抢焦点
        if (h != IntPtr.Zero) EndDeferWindowPos(h); moving.Clear();
    }
    [DllImport("user32.dll")] static extern IntPtr BeginDeferWindowPos(int n);
    [DllImport("user32.dll")] static extern IntPtr DeferWindowPos(IntPtr h, IntPtr w, IntPtr after, int x, int y, int cx, int cy, int flags);
    [DllImport("user32.dll")] static extern bool EndDeferWindowPos(IntPtr h);
    protected void Go(int x, int y, int w, int h, bool draw)   // draw：紧接着就要画，位置跟图一起交
    {
        if (Left == x && Top == y && Width == w && Height == h) return;
        if (Lite && !draw && Width == w && Height == h && Math.Abs(Left - x) + Math.Abs(Top - y) <= 1 && Environment.TickCount - MovedAt < 400) return;   // 轻量：只差一个点的先不挪
        drawing = draw; try { SetBounds(x, y, w, h); } finally { drawing = false; }
    }

    // 现在在哪块屏幕上。Screen.FromPoint 每次都要问系统好几样东西，记住一秒
    static Screen near; static int nearAt;
    protected static Screen ScreenAt(Point p) { int n = Environment.TickCount; if (near == null || Math.Abs(n - nearAt) > 1000 || !near.Bounds.Contains(p)) { near = Screen.FromPoint(p); nearAt = n; } return near; }

    protected virtual bool ClickThrough { get { return false; } }
    protected override CreateParams CreateParams
    {
        get { CreateParams c = base.CreateParams; c.ExStyle |= 0x80000 | 0x80 | 0x08000000 | (ClickThrough ? 0x20 : 0); return c; }   // LAYERED | TOOLWINDOW | NOACTIVATE | TRANSPARENT
    }
    protected override bool ShowWithoutActivation { get { return true; } }

    // heat 0–1：越大越红；soot 0–1：越大越黑
    public static Bitmap Scale(Image src, Size size, float heat, float soot)
    {
        Bitmap b = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(b))
        using (ImageAttributes a = new ImageAttributes())
        {
            a.SetWrapMode(WrapMode.TileFlipXY);
            if (heat > 0 || soot > 0)
            {
                ColorMatrix m = new ColorMatrix(); float k = 1 - .8f * soot;
                m.Matrix00 = (1 + .12f * heat) * k; m.Matrix11 = (1 - .62f * heat) * k; m.Matrix22 = (1 - .66f * heat) * k;
                a.SetColorMatrix(m);
            }
            g.CompositingMode = CompositingMode.SourceCopy;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            g.DrawImage(src, new Rectangle(Point.Empty, size), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, a);
        }
        return b;
    }

    public static Graphics Pen(Bitmap b)
    {
        Graphics g = Graphics.FromImage(b);
        g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        return g;
    }

    [ThreadStatic] static FontFamily hei; public static FontFamily Hei { get { return hei ?? (hei = new FontFamily("Microsoft YaHei UI")); } }   // 按名字找字体要好几毫秒，每条线程留一个反复用
    public static GraphicsPath Round(RectangleF r, float d)
    {
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }

    // 每个窗口留一块画布反复用，不用每帧新建。返回第一个像素，每行 Stride 个
    IntPtr mem, dib, old, bits; int cw, ch; protected int Stride { get { return cw; } }
    protected unsafe int* Canvas(int w, int h)
    {
        if (w > cw || h > ch || (long)cw * ch > 4L * (w + 64) * (h + 64))
        {
            FreeCanvas(); cw = (w + 47) / 32 * 32; ch = (h + 47) / 32 * 32;   // 多留一点，压扁弹起时不用老换
            int[] head = { 40, cw, -ch, 1 | 32 << 16, 0, 0, 0, 0, 0, 0 };
            mem = CreateCompatibleDC(IntPtr.Zero); dib = CreateDIBSection(mem, head, 0, out bits, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero) { DeleteDC(mem); mem = IntPtr.Zero; cw = ch = 0; throw new OutOfMemoryException("画布开不出来 " + w + "x" + h); }
            old = SelectObject(mem, dib);
        }
        return (int*)bits;
    }
    void FreeCanvas() { if (mem == IntPtr.Zero) return; SelectObject(mem, old); DeleteObject(dib); DeleteDC(mem); mem = dib = IntPtr.Zero; cw = ch = 0; }
    protected override void Dispose(bool all) { FreeCanvas(); base.Dispose(all); }

    int lastW, lastH, lastAt;
    public unsafe Bitmap Picture()   // 自测截图用：现在画着的样子
    {
        if (mem == IntPtr.Zero || lastW < 1 || lastH < 1) return null; Bitmap b = new Bitmap(lastW, lastH, PixelFormat.Format32bppPArgb); BitmapData d = b.LockBits(new Rectangle(0, 0, lastW, lastH), ImageLockMode.WriteOnly, b.PixelFormat);
        for (int y = 0; y < lastH; y++) for (int x = 0; x < lastW; x++) ((int*)((byte*)d.Scan0 + y * d.Stride))[x] = ((int*)bits)[lastAt + y * cw + x]; b.UnlockBits(d); return b;
    }
    protected void Flush(int w, int h, int alpha, int sx = 0, int sy = 0)   // sx sy：从画布的哪儿开始取，挪一下就能抖，不用重画
    { lastW = w; lastH = h; lastAt = sy * cw + sx; if (Blind) { pushed = true; return; }
        Size size = new Size(w, h); Point src = new Point(sx, sy), dst = Location;
        int blend = 0x01000000 | alpha << 16;   // AC_SRC_OVER + AC_SRC_ALPHA，alpha = 整体不透明度
        if (moving.Count > 0) moving.Remove(this); UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref size, mem, ref src, 0, ref blend, 2); pushed = true;
    }
    // 两个窗口画出来的东西有没有真的叠在一起（透明的地方不算），隔 6 像素看一个点
    unsafe bool Solid(int x, int y) { return ((uint*)bits)[(y - Top) * cw + x - Left] >> 24 > 128; }
    protected bool Overlaps(Layered o)
    {
        if (o == null || o.IsDisposed || !o.Visible || !Visible || bits == IntPtr.Zero || o.bits == IntPtr.Zero) return false;
        Rectangle r = Rectangle.Intersect(Bounds, o.Bounds); r.Intersect(new Rectangle(Left, Top, cw, ch)); r.Intersect(new Rectangle(o.Left, o.Top, o.cw, o.ch)); int step = (int)(6 * dpi), hit = 0;
        for (int y = r.Top; y < r.Bottom; y += step) for (int x = r.Left; x < r.Right; x += step) if (Solid(x, y) && o.Solid(x, y) && ++hit > 3) return true;
        return false;
    }
    // 把画布当成一张图来画，擦干净了给你。盲跑时给张小的，画了也没人看
    protected unsafe Bitmap Sheet(int w, int h)
    {
        if (Blind) return new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        int* to = Canvas(w, h); for (int y = 0; y < h; y++) { long* o = (long*)(to + y * cw); for (int x = 0; x < (w + 1) / 2; x++) o[x] = 0; } return new Bitmap(w, h, cw * 4, PixelFormat.Format32bppPArgb, (IntPtr)to);
    }
    protected static int Even(int n) { return Lite ? (n + 31) / 32 * 32 : n; }   // 轻量：窗口大小取整到 32。大小一变系统就得换一块新的显存，转着晃的时候每一帧都在换
    protected unsafe void Push(Bitmap b, int alpha)
    {
        int w = b.Width, h = b.Height; if (Blind) { Flush(w, h, alpha); return; } int* to = Canvas(w, h);
        Copy(b, to); Flush(w, h, alpha);
    }
    protected unsafe void Copy(Bitmap b, int* to)
    {
        int w = b.Width, h = b.Height; BitmapData d = new BitmapData { Width = w, Height = h, Stride = cw * 4, PixelFormat = PixelFormat.Format32bppPArgb, Scan0 = (IntPtr)to };
        b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly | ImageLockMode.UserInputBuffer, PixelFormat.Format32bppPArgb, d); b.UnlockBits(d);
    }

    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr w, IntPtr dc, ref Point dst, ref Size size, IntPtr src, ref Point sp, int key, ref int blend, int flags);
    [DllImport("user32.dll", EntryPoint = "UpdateLayeredWindow")] static extern bool UpdateLayered(IntPtr w, IntPtr dc, ref Point dst, IntPtr size, IntPtr src, IntPtr sp, int key, IntPtr blend, int flags);
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, int[] head, int usage, out IntPtr bits, IntPtr section, int offset);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
}

// 一直转的轮椅 cube（贴图就是 PV 里那张 轮椅方块_面），点它出菜单
class Cube : Layered
{
    const int N = 120; static int SS { get { return Lite ? 2 : 3; } }
    readonly Bitmap face; readonly int size; readonly bool[] made = new bool[N]; int shown = -1;   // 所有角度竖着排在一张画布上，转到哪就从哪取，不用拷

    public Action<int> Wheeled = v => { };
    public Cube(Image tex, Action<Point> click)
    {
        size = (int)(58 * dpi); face = Scale(tex, new Size(size * 2, size * 2), 0, 0);
        Size = new Size(size, size); Cursor = Cursors.Hand; Text = "轮椅cube";
        MouseDown += delegate { click(new Point(Right, Top)); }; MouseWheel += delegate(object o, MouseEventArgs e) { Wheeled(e.Delta); };
    }

    public void Spin(double t)
    {
        int i = (int)(t * (Lite ? 17 : 34)) % N; if (Lite) i -= i % 2;   // 约 3.5 秒一圈；轻量时转慢一半，一圈 60 张
        if (i == shown) return;
        shown = i; Turn(i); Flush(size, size, 255, 0, i * size);
    }
    unsafe void Turn(int i) { int* to = Canvas(size, size * N); if (made[i]) return; made[i] = true; using (Bitmap b = Draw(i * 2 * Math.PI / N)) Copy(b, to + i * size * Stride); }

    // 正交投影，每个面正好是平行四边形。相机俯视 28 度
    Bitmap Draw(double a)
    {
        double e = 28 * Math.PI / 180, s = size * SS / 2.0 / 1.6;
        Func<double, double, double, PointF> at = (x, y, z) => new PointF((float)(size * SS / 2.0 + x * s), (float)(size * SS / 2.0 - (y * Math.Cos(e) - z * Math.Sin(e)) * s));
        using (Bitmap big = new Bitmap(size * SS, size * SS, PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Pen(big))
            {
                for (int k = 0; k < 5; k++)
                {
                    double q = a + (k < 4 ? k * Math.PI / 2 : 0), nx = Math.Sin(q), nz = Math.Cos(q), rx = nz, rz = -nx, light;
                    PointF tl, tr, bl;
                    if (k < 4)
                    {
                        if (nz < .01) continue;
                        tl = at(nx - rx, 1, nz - rz); tr = at(nx + rx, 1, nz + rz); bl = at(nx - rx, -1, nz - rz); light = .55 + .4 * nz;
                    }
                    else { tl = at(-rx - nx, 1, -rz - nz); tr = at(rx - nx, 1, rz - nz); bl = at(-rx + nx, 1, -rz + nz); light = 1; }
                    PointF br = new PointF(tr.X + bl.X - tl.X, tr.Y + bl.Y - tl.Y);
                    PointF[] poly = { tl, tr, br, bl };
                    using (Brush b = new SolidBrush(Color.FromArgb(16, 82, 214))) g.FillPolygon(b, poly);
                    g.DrawImage(face, new[] { tl, tr, bl });
                    using (Brush b = new SolidBrush(Color.FromArgb((int)(255 * (1 - light)), 0, 0, 30))) g.FillPolygon(b, poly);
                    using (System.Drawing.Pen p = new System.Drawing.Pen(Color.FromArgb(170, 190, 215, 255), SS * dpi * .7f)) { p.LineJoin = LineJoin.Round; g.DrawPolygon(p, poly); }
                }
            }
            return Scale(big, new Size(size, size), 0, 0);
        }
    }
}

// 带轮椅符号的对话框，尾巴指着头顶。鼠标可以穿过去
class Bubble : Layered
{
    readonly Bitmap icon; Bitmap img; double from, until; int tail, pushed = -1; bool put;
    protected override bool ClickThrough { get { return true; } }
    public string Words = "";
    public Bubble(Bitmap tex) { icon = Scale(tex, new Size((int)(30 * dpi), (int)(30 * dpi)), 0, 0); Text = "对话框"; }
    public bool Active(double t) { return img != null && t < until; }

    public void Say(string words, double t, double seconds, bool angry)
    {
        Words = words; from = t; until = t + Math.Max(1.3, seconds);
        float k = dpi, pad = 10 * k, th = 13 * k; tail = (int)th;
        using (GraphicsPath text = new GraphicsPath()) using (StringFormat sf = new StringFormat())
        using (System.Drawing.Pen edge = new System.Drawing.Pen(Color.FromArgb(0, 200, 40), 5.5f * k))   // 鬼畜字幕：白字、亮绿粗边
        {
            edge.LineJoin = LineJoin.Round;
            text.AddString(words, Layered.Hei, (int)FontStyle.Bold, 21 * k, new RectangleF(0, 0, 270 * k, 2000 * k), sf);
            RectangleF tb = text.PointCount == 0 ? new RectangleF(0, 0, 1, 1) : text.GetBounds();
            float tw = tb.Width + edge.Width, thigh = tb.Height + edge.Width;
            int w = (int)(tw + icon.Width + pad * 2 + 8 * k), h = (int)(Math.Max(thigh, icon.Height) + pad * 1.6f);
            Bitmap b = new Bitmap(w + 4, h + tail + 4, PixelFormat.Format32bppPArgb);
            using (Graphics g = Pen(b)) using (GraphicsPath p = Round(new RectangleF(2, 2, w - 1, h - 1), 22 * k))
            {
                Color line = angry ? Color.FromArgb(214, 40, 30) : Color.FromArgb(16, 82, 214), fill = angry ? Color.FromArgb(255, 236, 232) : Color.White;
                using (GraphicsPath t3 = new GraphicsPath()) using (Brush br = new SolidBrush(fill)) using (System.Drawing.Pen pen = new System.Drawing.Pen(line, 2.4f * k))
                {
                    float cx = w / 2f; pen.LineJoin = LineJoin.Round;
                    PointF[] tri = { new PointF(cx - 9 * k, h - 1), new PointF(cx + 2 * k, h + th - 1), new PointF(cx + 9 * k, h - 1) };
                    g.FillPath(br, p); g.DrawPath(pen, p);
                    g.FillPolygon(br, new[] { new PointF(tri[0].X, h - 3 * k), tri[0], tri[1], tri[2], new PointF(tri[2].X, h - 3 * k) }); g.DrawLines(pen, tri);
                }
                g.DrawImage(icon, pad + 2, 2 + (h - icon.Height) / 2f, icon.Width, icon.Height);
                using (Matrix move = new Matrix(1, 0, 0, 1, pad + icon.Width + 8 * k + edge.Width / 2 - tb.X, 2 + (h - tb.Height) / 2 - tb.Y)) text.Transform(move);
                g.DrawPath(edge, text); g.FillPath(Brushes.White, text);
            }
            if (img != null) img.Dispose();
            img = b; pushed = -1; put = false;
        }
    }

    public void Hush(double t) { until = Math.Min(until, t); }

    // tip = 尾巴尖要指的地方
    public void Follow(double t, Point tip, Rectangle area)
    {
        if (img == null || t > until + .25) { if (Visible) Hide(); return; }
        int x = Math.Max(area.Left, Math.Min(area.Right - img.Width, tip.X - img.Width / 2)), y = Math.Max(area.Top, tip.Y - img.Height);
        int near = Lite ? 1 : 0; if (Math.Abs(Left - x) > near || Math.Abs(Top - y) > near || Width != img.Width || Height != img.Height) SetBounds(x, y, img.Width, img.Height);   // 轻量：字别跟着一颠一颠，也省得老挪
        if (!Visible) Show();
        double a = Math.Min(Math.Min(1, (t - from) / .06 + .3), 1 - (t - until) / .25);
        int al = (int)(255 * Math.Max(0, Math.Min(1, a))); if (Lite && al > 0 && t < until) al = 255; if (al == pushed) return;   // 没变就不用再交一遍
        pushed = al; Moved(); if (put && !Blind) Flush(img.Width, img.Height, al); else { Push(img, al); put = true; }   // 只是变淡：图已经在画布上，不用再拷
    }
}

// 会掉下来的东西：韭菜盒子、原子弹、中奖时的小道理
class Prop : Layered
{
    protected readonly Bitmap img; readonly bool through; int drawn = -1;
    public double X, Y, VY; public bool Held, Landed, Taken; double landedAt; public double Stay = 2, Sink, Before;   // Taken：被脯蝠叼着
    protected override bool ClickThrough { get { return through; } }

    public Prop(Bitmap img, double x, double y, bool through)
    {
        this.img = img; this.through = through; X = x; Y = y; TopMost = true;
        SetBounds((int)(x - img.Width / 2), (int)(y - img.Height / 2), img.Width, img.Height);
    }
    public Point Center { get { return new Point((int)X, (int)Y); } }
    public void Fade(int alpha) { if (alpha != drawn) { drawn = alpha; Push(img, alpha); } }
    public double RestTime(double t) { return Landed ? t - landedAt : 0; }

    public void Carry(double x, double y) { X = x; Y = y; Place(); }
    public void Fall(double dt, double t, int floor, double g)
    {
        if (drawn < 0) Fade(255);
        if (Held || Landed) return;
        Before = Y; VY += g * dpi * dt; Y += VY * dt;
        double f = floor - img.Height / 2.0;
        if (Y >= f) { Y = f; if (VY > 220 * dpi) VY *= -.38; else { VY = 0; Landed = true; landedAt = t; } }
        Place();
    }
    // 发光：几张亮度不同的图来回换
    public Bitmap[] Shine; int shone = -1;
    public void Glow(double t)
    {
        if (Shine == null || drawn != 255) return;
        int n = Shine.Length * 2 - 2, i = (int)(t * (Lite ? 5 : 12)) % n; if (i >= Shine.Length) i = n - i; if (i == shone) return;
        shone = i; Push(Shine[i], 255);
    }
    protected void Place() { int x = (int)(X - img.Width / 2.0), y = (int)(Y - img.Height / 2.0); if (Left != x || Top != y) Location = new Point(x, y); }
}

// 韭菜盒子：拖到嘴边就被吃掉，右键丢掉
class Food : Prop
{
    readonly Func<Food, bool> eat; Point grab; public bool Special;   // 铜钱韭菜盒子
    public Food(Bitmap img, double x, double y, Func<Food, bool> eat) : base(img, x, y, false) { this.eat = eat; Text = "韭菜盒子"; Cursor = Cursors.Hand; }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right) { Close(); return; }
        Held = true; Taken = false; Landed = false; VY = 0; BringToFront();   // 从脯蝠嘴里抢回来也行
        Point c = Cursor.Position; grab = new Point((int)X - c.X, (int)Y - c.Y);
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!Held) return;
        Point c = Cursor.Position; X = c.X + grab.X; Y = c.Y + grab.Y; Place();
        if (eat(this)) Held = false;
    }
    protected override void OnMouseUp(MouseEventArgs e) { Held = false; }
    protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture && !Taken) Held = false; }   // 拖到一半弹出别的窗口，不会一直吊在半空
}

// 原子弹爆炸的烟火，1.1 秒
class Boom : Layered
{
    readonly double born; readonly float[][] puffs; public int Frames;
    protected override bool ClickThrough { get { return true; } }
    public Boom(Point c, double t)
    {
        born = t; TopMost = true; int s = (int)(560 * dpi); SetBounds(c.X - s / 2, c.Y - s / 2, s, s);
        Random r = new Random();
        puffs = Enumerable.Range(0, 34).Select(i => { double a = r.NextDouble() * Math.PI * 2, d = Math.Sqrt(r.NextDouble()); return new[] { (float)(Math.Cos(a) * d), (float)(Math.Sin(a) * d * .8), .07f + .08f * (float)r.NextDouble(), (float)r.NextDouble() }; }).ToArray();
    }
    public bool Play(double t)   // 放完返回 false
    {
        int cut = Lite ? 8 : 4; float p = (float)((t - born) / 1.1), s = Width / cut;   // 画四分之一大小再放大：快，边缘也软
        if (p >= 1) return false;
        Frames++; Moved();
        using (Bitmap b = new Bitmap(Width / cut, Height / cut, PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Pen(b))
                foreach (float[] f in puffs)
                {
                    float grow = 1 - (1 - p) * (1 - p), r = s * f[2] * (.5f + grow), x = s / 2 + f[0] * s * .25f * grow, y = s / 2 + f[1] * s * .22f * grow - s * .05f * p, q = Math.Min(1, p * 1.7f + f[3] * .35f);
                    int al = (int)(215 * Math.Min(1, (1 - p) * 2));
                    Color c = q < .5f ? Color.FromArgb(al, 250, (int)(205 - 200 * q), (int)(90 - 140 * q)) : Color.FromArgb(al, (int)(250 - 370 * (q - .5f)), (int)(105 - 70 * (q - .5f)), (int)(20 + 90 * (q - .5f)));
                    using (GraphicsPath e = new GraphicsPath())
                    {
                        e.AddEllipse(x - r, y - r, r * 2, r * 2);
                        using (PathGradientBrush br = new PathGradientBrush(e))   // 边缘虚化
                        { br.CenterColor = c; br.SurroundColors = new[] { Color.FromArgb(0, c) }; br.FocusScales = new PointF(.55f, .55f); g.FillPath(br, e); }
                    }
                }
            Blit(new Pix(b));
        }
        return true;
    }
    unsafe void Blit(Pix p) { p.Draw(Canvas(Width, Height), Stride, Width, Height, Width / 2.0, Height / 2.0, Width, Height, 0, false, null); Flush(Width, Height, 255); }
}

// All in：头顶三格转盘
class Slot : Layered
{
    static readonly double[] Stop = { .8, 1.3, 1.9 };
    readonly double born; readonly Bitmap[] sym; readonly int[] result; readonly Random rnd = new Random(); readonly int c; string drawn;
    public readonly bool Win; public string Note = "";   // 连抽时写第几次
    protected override bool ClickThrough { get { return true; } }
    public int Prize { get { return result[0]; } }   // 中了的话三格都是它，掉的也是它
    public Slot(Bitmap[] sym, bool win, int prize, double t)
    {
        this.sym = sym; Win = win; born = t; TopMost = true; c = sym[0].Width; Text = "All in";
        int a = rnd.Next(sym.Length), b = rnd.Next(sym.Length);
        result = win ? new[] { prize, prize, prize } : new[] { a, b, a == b ? (a + 1 + rnd.Next(sym.Length - 1)) % sym.Length : rnd.Next(sym.Length) };
        Size = new Size((int)(c * 3 + 40 * dpi), (int)(c + 20 * dpi));
    }
    public void SetNote(string s) { if (Note == "") Height += (int)(26 * dpi); Note = s; drawn = null; }
    public bool Done(double t) { return t - born > Stop[2]; }
    public double Age(double t) { return t - born; }
    public void Step(double t, Point bottom)
    {
        Location = new Point(bottom.X - Width / 2, bottom.Y - Height);
        int k = (int)(t * (Lite ? 14 : 16)); double age = t - born;
        int[] now = Enumerable.Range(0, 3).Select(i => age > Stop[i] ? result[i] : (k * (i + 1) + i) % sym.Length).ToArray();
        string key = string.Join(",", now) + (age > Stop[2] && Win && k / 3 % 2 == 0);
        if (key == drawn) return;
        drawn = key; float d = dpi;
        using (Bitmap b = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Pen(b)) using (GraphicsPath p = Round(new RectangleF(2, 2, Width - 5, c + 20 * d - 5), 20 * d))
            using (Brush blue = new SolidBrush(Color.FromArgb(16, 82, 214))) using (System.Drawing.Pen edge = new System.Drawing.Pen(key.EndsWith("True") ? Color.FromArgb(255, 210, 60) : Color.White, 3 * d))
            {
                g.FillPath(blue, p); g.DrawPath(edge, p);
                for (int i = 0; i < 3; i++)
                {
                    RectangleF r = new RectangleF(10 * d + i * (c + 10 * d), 10 * d, c, c);
                    using (GraphicsPath q = Round(r, 12 * d)) g.FillPath(Brushes.White, q);
                    Bitmap s = sym[now[i]]; g.DrawImage(s, r.X + (c - s.Width) / 2f, r.Y + (c - s.Height) / 2f, s.Width, s.Height);
                }
            }
            if (Note != "") using (Graphics g = Pen(b)) using (GraphicsPath p = new GraphicsPath()) using (StringFormat m = new StringFormat { Alignment = StringAlignment.Center }) using (System.Drawing.Pen e = new System.Drawing.Pen(Color.FromArgb(0, 200, 40), 5 * d))
            { e.LineJoin = LineJoin.Round; p.AddString(Note, Layered.Hei, (int)FontStyle.Bold, 18 * d, new RectangleF(0, c + 17 * d, Width, 30 * d), m); g.DrawPath(e, p); g.FillPath(Brushes.White, p); }
            Push(b, 255);
        }
    }
}

partial class Pet : Layered
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "说的道理桌宠";
    const string Help = @"狂点它：急眼，越点越红，到顶气急败坏
按住 Shift 点它：扔原子弹
按住不放：轮椅冲到头，AI 锐评你现在的样子
鼠标中键点它：打字问它，能 Ctrl+V 贴图，也能叫它写瑞平、标题、漫才；文字、图片、文件也能直接拖到它身上
（没接 AI 也能打字聊：它用本地的话接，还能办事，比如「20 分钟后提醒我喝水」「每天 22 点提醒我睡觉」「开工 25 分钟」「安静 30 分钟」「音量 50」「叫炫狗来」「猜拳」）
（锐评要先在菜单「台词 → 接 AI」里填 key；写好了用活字印刷念出来，不想听在「台词 → 活字印刷」关掉）
在它身上来回滑：别追啦，抓住它算你赢
拖着甩出去：满屏乱撞；抓着使劲左右摇：晕了，松手就倒
鼠标放到它身上，头旁边会冒出「我来弹」，
点了拿出琴，点琴键或者按 1–7 弹哇袄（按住 9 低八度，按住 0 高八度）
把 .mid 拖到它身上：收进歌单，马上挑出主旋律弹 20 秒，以后表演也会轮到这首
盯着它看五秒：你试试
滚轮：调大小

【陪着你】
在左上角的轮椅上滚滚轮：一格五分钟，定好就开工。开工以后它不闹，古神在外面排队；干完吹唢呐，发一个韭菜盒子，偶尔是铜钱的。中途再滚轮能加减，滚到 0 就是不干了，它要说你一句。
把它拖到正在忙的窗口上（导视频、下载、解压），停一秒，它说「松手，我就盯着」再松手：那个程序闲下来它就喊你。它是看程序忙不忙猜的，可能猜错。
拖到窗口上沿松手，或者扔到窗口上：它就坐那儿。窗口一拖它跟着晃，窗口收起来它就掉下去。
你打字打得快，它也伸手跟着拍。它只知道键盘动没动，不知道你按的什么。
你走开五分钟，它可能出门打工，你回来它也回来，带点东西，说说今天跟谁干了什么。
它会慢慢摸清你几点来、几点睡，太晚了自己先困。认识几天、你生日（菜单里告诉它）、一起干了多少活，它都记着，隔几天提一句。晚上报一次今天的战绩。
这些都只记在这台电脑的「道理记得的事.txt」里，不会发给 AI。
菜单里有「古神图鉴」：见过的有照片和交情，没见过的只有剪影。抽奖抽中一次给 10 到 50 个抽中的东西，攒够剪影底下标的数，点两下就能叫它来一次。

【动物园】右键菜单里有一层：
接活：古神来串门会开口托你办事，办成了它带货币来谢；道理自己每天也有个心愿。三天没办成就算了，不罚。
新闻：古神之间每天都出点事，早中晚各一件，交情跟着变。闹翻的那几件两天之内能请道理评理，你说谁占理就是谁，说得服气就和好。好友能闹翻，冤家能和好，以后谁跟谁来、谁抓谁都按这个来。
小剧场：古神上门连着演好几集，到岔路口问你怎么办，你选什么后面就演什么。剧本是「连续剧.txt」，能自己写；接了 AI 也能让它写。
小卖部：掌柜是 NYN 姐贵。她说「ないです」就是没货，多按几下她会从柜台底下翻出来，还便宜。买多了是熟客，有折扣。鸡蛋牛奶这些拿去韭菜地那页下锅。别老戳她，会关门。
认证：九十来个大红章，攒着看。
韭菜地：三个花盆，六样菜，按真实时间长，关了机也长。浇水、施肥、收菜，好友会来帮浇，馋的会来拔。收的菜两样一配就是一道菜，配方靠试。
ottomania：下落式音游。拿你曲库里的 MIDI 现扒谱，哇袄主旋律，嘟乐器伴奏，古神的头落到圈里按 D F J K。跟对面的古神比达成率，从初投稿打到古神段；输了能补档重打一回。每天前五首算分，一个月一届。不想打也能看它自己打。

动物园群：古神在里头聊园里的事，带「译」的古神语点一下能翻成人话。尊尼获架有时候进来带节奏，给他房管、屏蔽、吹唢呐送走，后果都不一样。你也能说话，能发红包能抢红包。没接 AI 用「群里的话.txt」里的句子，接了 AI 是现场聊的。嫌吵在群里点静音。
过年过节古神会来拜访，日子写在「节日.txt」。

【韭菜盒子】刷在它旁边。还在往下掉的时候把道理拖到底下，它自己张嘴接。拖到嘴边喂它，吃完六成抽一次奖，四成给你表演一段（哇袄弹主旋律，嘟嘟嘟伴奏）；中了奖也会自己弹一段庆祝。拿在它面前晃着不给，它会急得扑上来抢。喂多了会胖，过一阵自己瘦回来。
5% 会掉发光的铜钱韭菜盒子：一口变胖，连抽五次；轮到表演就弹满 20 秒。
放着不管会被古神偷：点小偷，或者直接抢回来。普通的被偷它只心疼一下。铜钱被偷它会自己追，没拦下来才彻底急眼，满屏乱跳，完了还要怪你，三分钟不理你，喂一口就好。

【古神】说到「哈比下」「欧西给」这些，对应的古神会来；平时也会自己来串门。
道理一半会说喜欢它，一半阴阳怪气，被惹急的会追着道理满屏跑：点古神帮它赶走，或者拿韭菜盒子哄。
点它再报一遍名字，点四下弹飞，右键请走。每只的性格不一样，交情记在「古神关系.txt」。
古神跟道理贴在一起超过半秒，会响起吉诗，分开就停。
来的古神都能喂韭菜盒子（小偷也行，吃了就不偷了），一半会道谢，道谢的里头两成回赠一个铜钱。把铜钱给别人吃，道理会吃醋。
古神之间有一家、好友、冤家、跟班：有时候结伴来，自己人一起跳舞、叠罗汉，冤家先吵一架。串门时碰上来偷的，自己人打掩护，冤家去抓。关系写在反应表的 [古神关系]。
菜单里「古神来访」可以单独关掉。
蚊子来了点掉它；不管它，道理会掏电蚊拍。

【交情】在它旁边冒的粉字就是交情变了多少。你能让它变好：
在它身上来回蹭是摸它（粘人的最爱，暴躁的不熟别摸）；它在的时候弹琴给它听；喂它韭菜盒子；道理阴阳它、跟它对骂的时候点一下道理，叫它别说了。
「古神图鉴」里点一只见过的：能送礼（有仇的是赔礼，涨得更多）、请它来（挺熟以上不要钱）。同一只一天送三回就不管用了。
交情差：来对骂、抢地方、藏盒子、拿冰块骗它。一般：猜拳、比跳高、搭话，好的坏的都有。挺熟：来击掌、撑腰、告诉你谁在记仇。
铁哥们（70 以上）：能合体，六种性格六个样，把道理拖到它身上也行；能请一只来常住，帮你抓偷盒子的；偶尔专门送铜钱的来。

【心情】右上角冒的红字就是它的心情为什么变：韭菜盒子被偷-5、中奖了+30。
长久下来一半时间平常，四分之一很好，四分之一有点急眼，说的话跟着变。喂它、陪它、中奖最管用；古神送它盒子，再不高兴也能哄好。
古神来都是有来由的：还你人情、算旧账、听说你盒子没了来安慰或者来笑话。没过节的不会追它。
你不理它的时候，它自己打盹、伸懒腰、颠盒子、推轮椅玩，不出声。
你看视频，或者电脑里正放着有人说话、唱歌的东西，它自己把声音减掉六成，停了再恢复。

点轮椅，或者右键点它：开「尊尼货架」（菜单）。里面能设闹铃，到点哇袄全屏跳脸。

【电脑卡了】它会停下来等，缓过来接着演，不会漏看。一直卡就先画糙一点，也不来新的古神。
【台词】很多话配了专门的小动画：说到怀表就变金身，说到屏蔽就把自己打码。
它会记事：今天戳了几下、刚才有没有扔它、转盘连着几把没中，说的话都不一样。没事也会自己演一段。
要自己加：连着说的写在「台词本.txt」，说到什么做什么写在「道理的反应.txt」，菜单里都能打开。";
    readonly Settings set;
    Animation ani = new Animation(Path.Combine(Program.Dir, "说的道理.pet"));
    public readonly Voice voice;
    readonly Bitmap wheel, foodImg, faceImg, bombImg, handImg, iceImg; readonly Bitmap[] coinImgs;
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly Random rnd = new Random();
    public readonly Cube cube; public readonly Bubble bubble;

    double last, aniTime;
    int alpha = 255; string drawn;
    double fx, fy; int baseH;                       // 脚底中点 + 不胖不抖时的高度
    Point downAt; double grabX, grabY, downTime; bool down, dragging, held;
    readonly List<KeyValuePair<double, Point>> trail = new List<KeyValuePair<double, Point>>();
    public double Heat { get; private set; } double lastPoke = -9, rageUntil;
    readonly List<double> turns = new List<double>(); int rubX = int.MinValue, rubDir; double rubOk;   // 来回滑
    public readonly List<Food> foods = new List<Food>(); double nextFood = 20, lastFood = -99, digestAt, slimAt, chewUntil; public int Fullness, Fat;
    public bool Flying; public int Hits; double vx, vy, lastHit;
    double squash, squashAt;
    double fleeUntil = -1, dashAt, dashX, dashY;
    Prop bomb; Boom boom; double sootUntil = -1, backAt = -1, blastAt = -1;
    public Slot slot; bool settled; readonly List<Prop> rain = new List<Prop>(); int rainLeft; double rainAt;
    double fussAt; string chimed = "";
    double byeAt = -1, byeX, byeY;
    public Func<DateTime> Today = () => DateTime.Now;   // 测试时换成假时间
    public Func<bool> Free = UserFree;

    public string Press { get { return (down ? "按着 " : "") + (dragging ? "拖着 " : "") + (held ? "按满了 " : "") + (Flying ? "飞着 " : "") + (Fleeing ? "躲着 " : "") + (Sulking ? "怄气 " : "") + (Leaving ? "要走 " : "") + (Now - downTime).ToString("0.0") + " 秒前按下"; } }
    // 道理的时间。两拍之间最多走 cap 秒：电脑卡住、睡眠的时候它也停住，醒来接着演，不会一下跳过去
    double lost, warp, beat, cap = .15; public double Wall { get { return clock.Elapsed.TotalSeconds + warp; } } public double Now { get { return Math.Min(Wall - lost, beat + cap); } } public double Lost { get { return lost; } } public double Worst;   // Worst：最慢的一拍，毫秒
    public double Seconds { get { return Now; } }
    public bool Leaving { get { return byeAt >= 0; } }
    public bool Fleeing { get { return Now < fleeUntil; } }
    public string Using { get { return ani.Now.W + "x" + ani.Now.H; } }
    public bool Raging { get { return Now < rageUntil; } }
    public bool Sooty { get { return Now < sootUntil; } }
    public bool Idle { get { return !Leaving && !Out && suona == null && !Flying && !down && !Fleeing && slot == null && bomb == null && boom == null && !Playing && !Fetching && !Scared && heist == 0 && furyUntil < 0 && !Merged && !Dizzy && thinking == null && answer == null && script.Count == 0; } }

    protected override bool Real { get { return true; } }
    public Pet(Settings s)
    {
        set = s; home = ani; Lite = s.Light; Manners(s.Light);
        ani.Seek(0, 60); using (Bitmap b = ani.Now.ToBitmap()) faceImg = Fit(b, 54);
        using (Bitmap b = new Bitmap(Path.Combine(Program.Dir, "轮椅.png"))) wheel = Scale(b, b.Size, 0, 0);
        using (Bitmap b = new Bitmap(Path.Combine(Program.Dir, "韭菜盒子.png"))) foodImg = Fit(b, 92);
        coinImgs = Coins(); bonds = new Bonds(s.Path == null ? null : Path.Combine(Program.Dir, "古神关系.txt")); diary = new Diary(s.Path == null ? null : Path.Combine(Program.Dir, "道理日记.txt")) { Clock = () => Today() }; memo = new Memo(s.Path == null ? null : Path.Combine(Program.Dir, "道理记得的事.txt")); Rename.Run(memo); Wardrobe();
        town = new Town(s.Path == null ? null : Path.Combine(Program.Dir, "街坊.txt"), Path.Combine(Program.Dir, "街坊事.txt")); quests = new Quests(s.Path == null ? null : Path.Combine(Program.Dir, "委托.txt")); crowd = new Crowd(s.Path == null ? null : Path.Combine(Program.Dir, "街坊群.txt"), Path.Combine(Program.Dir, "群里的话.txt")); diary.Heard = Counted;
        bombImg = DrawBomb(); handImg = new Bitmap(Path.Combine(Program.Dir, "欧内的手.png")); iceImg = new Bitmap(Path.Combine(Program.Dir, "冰.png"));
        keys = new Keys(i => Note(Octave(1), i, true)) { Owner = this }; stage = new Stage(StageClick) { Owner = this };   // 认了主人，点道理的时候才不会被它盖住
        Hunger = set.Hunger; Mood = set.Mood;
        voice = new Voice(new Picker(Path.Combine(Program.Dir, "语音")), set);
        Text = "说的道理";
        baseH = set.Height > 0 ? set.Height : DefaultHeight;
        Size size = new Size(BaseW, baseH);
        Rectangle wa = Screen.PrimaryScreen.WorkingArea;
        Rectangle r = new Rectangle(set.X, set.Y, size.Width, size.Height);
        if (set.X == int.MinValue || !OnSomeScreen(r)) r = new Rectangle(wa.Right - size.Width - (int)(40 * dpi), wa.Bottom - size.Height, size.Width, size.Height);
        fx = r.X + r.Width / 2.0; fy = r.Bottom;
        Bounds = r;

        cube = new Cube(wheel, CubeClick) { Wheeled = CubeWheel }; cube.Owner = this;
        bubble = new Bubble(wheel); bubble.Owner = this;
        voice.Also = v => band.SetVolume(v);
        voice.Said = delegate(Clip c)
        {
            string w = c.Text ?? Voice.Words(c.File); Text = w;
            asleep = false; if (!voice.Scripted) Heard(Path.GetFileNameWithoutExtension(c.File));
            bubble.Say(w, Now, w.Contains("\n") ? 3 : c.Seconds, Path.GetFileName(Path.GetDirectoryName(c.File)) == "急眼");
            if (!voice.Scripted) Follow(Path.GetFileNameWithoutExtension(c.File));
        };
        TopMost = cube.TopMost = bubble.TopMost = set.Top; AllowDrop = true;
        CheckMissed();
        tray.Text = "说的道理桌宠";
        tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        tray.Visible = !Blind;
        tray.MouseClick += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Poke(); else if (e.Button == MouseButtons.Right) { if (MenuOpen) ShutMenu(); else OpenMenu(true); } };
        timer.Interval = 15;
        timer.Tick += delegate { Gather(); try { Step(); } finally { Settle(); } };
    }

    static Bitmap Fit(Bitmap b, int box)
    {
        float k = box * dpi / Math.Max(b.Width, b.Height);
        return Scale(b, new Size((int)(b.Width * k), (int)(b.Height * k)), 0, 0);
    }

    Bitmap DrawBomb()
    {
        float d = dpi; Bitmap b = new Bitmap((int)(56 * d), (int)(104 * d), PixelFormat.Format32bppPArgb);
        using (Graphics g = Pen(b)) using (Brush body = new SolidBrush(Color.FromArgb(52, 58, 52))) using (Brush fin = new SolidBrush(Color.FromArgb(200, 50, 40)))
        {
            g.FillPolygon(fin, new[] { new PointF(6 * d, 2 * d), new PointF(50 * d, 2 * d), new PointF(36 * d, 34 * d), new PointF(20 * d, 34 * d) });
            g.FillEllipse(body, 4 * d, 20 * d, 48 * d, 82 * d);
            g.DrawImage(wheel, 14 * d, 46 * d, 28 * d, 28 * d);
        }
        return b;
    }

    int DefaultHeight { get { return (int)(220 * dpi); } }
    int BaseW { get { return Math.Max(1, (int)(baseH * bodyK * ani.W / ani.H)); } }
    double FatScale { get { return 1 + .16 * fatShow; } }
    Screen Scr { get { return ScreenAt(new Point((int)fx, (int)(fy - baseH / 2.0))); } }

    // 中心点还在某个屏幕里才算看得见（拔掉副屏后会回到默认位置）
    static bool OnSomeScreen(Rectangle r)
    {
        Point c = new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
        return Screen.AllScreens.Any(s => s.Bounds.Contains(c));
    }

    // 程序里的代码头一回用到才现编译，电脑忙的时候这一下能顿半秒：头一次戳它、头一次开小卖部都赶上。站稳以后在后台一点点先编好
    public static string EarlyDone = "";
    static void Early()
    {
        Thread th = new Thread(() =>
        {
            Thread.Sleep(2500); Stopwatch all = Stopwatch.StartNew(), w = Stopwatch.StartNew(); int n = 0;
            foreach (Type k in typeof(Pet).Assembly.GetTypes().OrderBy(k => k == typeof(Pet) ? 0 : k.Name == "Pad" || k.Name == "Stall" || k.Name == "Creature" ? 1 : 2))
            {
                if (k.ContainsGenericParameters || k.IsInterface || k.FullName.StartsWith("SelfTest") || k.FullName.StartsWith("Costs")) continue;
                foreach (System.Reflection.MethodInfo m in k.GetMethods(System.Reflection.BindingFlags.DeclaredOnly | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
                {
                    if (m.IsAbstract || m.ContainsGenericParameters || (m.Attributes & System.Reflection.MethodAttributes.PinvokeImpl) != 0) continue;
                    try { System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle); n++; } catch (Exception) { }
                    if (w.ElapsedMilliseconds > 4) { Thread.Sleep(12); w.Restart(); }
                }
            }
            EarlyDone = n + " 个，" + all.ElapsedMilliseconds + " ms";
        }) { IsBackground = true, Name = "先编好", Priority = ThreadPriority.AboveNormal }; th.Start();
    }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        last = Now; fussAt = Now + FussWait();
        Step(); cube.Show(); timer.Start(); if (!Blind) Early();
        if (set.Greet) { voice.Say("你好", 0); Squash(.25); Hands(3.6); Mark("出场", false); }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer.Stop(); if (ears != null) ears.Dispose(); if (board != null) board.Close(); Arm(false); voice.Stop(); voice.Out.Close(); guestOut.Close(); tray.Visible = false; tray.Dispose();
        if (!Leaving) Remember();
        memo.Save(); if (dex != null) dex.Close(); dexOut.Close(); if (pad != null) pad.Close(); if (ring != null) ring.Close(); if (groupWin != null) groupWin.Close(); if (pots != null) pots.Close(); crowd.Save(); diary.Save(); bonds.Save(); town.Save(); quests.Save(); Disk.Flush(); ClearProps(); CloseMore(); band.Close(); keys.Close(); stage.Close();
        base.OnFormClosed(e);
    }

    void ClearProps()
    {
        DropHands(); DropAsk(); if (hat != null) hat.Hide(); DropGuests(); DropWork(); LeavePerch(); foreach (Gift g in gifts.ToArray()) g.Close(); if (card != null) { card.Close(); card = null; } band.Stop(); StopShow(); asleep = false; keys.Hide(); stage.Hide(); script.Clear(); if (trick != null) trick.Hide(); poses.Clear(); willDo = null; homeX = double.NaN; goal = null; hop = 0;
        foreach (Form f in foods.Cast<Form>().Concat(rain.Cast<Form>()).Concat(new Form[] { bomb, boom, slot }).ToArray()) if (f != null) f.Close();
        foods.Clear(); rain.Clear(); rainLeft = 0; bomb = null; boom = null; slot = null;
    }

    // 平时也存：以前心情、饿不饿、站哪儿只在退出时存，断电、被系统杀掉就回到上次开机的样子
    double keepAt = 120;
    void KeepStep(double t) { if (t < keepAt) return; keepAt = t + 300; if (!down && !Flying && !Out && !Merged) Remember(); bonds.Save(); memo.Save(); diary.Save(); town.Save(); quests.Save(); }
    public void SaveAll() { if (!Leaving && !Out) Remember(); bonds.Save(); memo.Save(); diary.Save(); town.Save(); quests.Save(); crowd.Save(); Disk.Flush(); }
    public void Halt() { timer.Stop(); tray.Visible = false; }
    void Remember()
    {
        set.Hunger = (int)Hunger; set.Mood = (int)Mood;
        set.X = (int)Math.Round((Fetching ? homeX : Out ? outX : fx) - baseH * home.W / home.H / 2); set.Y = (Perched ? Scr.WorkingArea.Bottom : (int)Math.Round(fy)) - baseH; set.Height = baseH;
        set.Save();
    }

    // ---- 鼠标：点 = 出声，按住 Shift 点 = 原子弹，按住 = All in，来回滑 = 别追啦，甩 = 扔出去 ----
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); if (!Leaving) { voice.WakeUp(); band.Ready(); } rubX = int.MinValue; }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (timer.Interval > 30) timer.Interval = 15;   // 慢着的时候点它，马上醒过来
        if (e.Button == MouseButtons.Middle) { if (Sulking) Snub(); else OpenAsk(); return; }
        if (e.Button == MouseButtons.Right && !down) { CubeClick(Point.Empty); return; }
        if (e.Button != MouseButtons.Left || Leaving) return;
        if ((ModifierKeys & System.Windows.Forms.Keys.Shift) != 0 && ShiftNuke()) return;
        bool caught = Fleeing, grabbed = Flying; script.Clear(); StopSolo();
        down = true; dragging = held = false; Flying = false; downTime = Now;   // 飞着的时候按住就是接住
        downAt = Cursor.Position; grabX = fx - downAt.X; grabY = fy - downAt.Y;
        trail.Clear(); turns.Clear(); sways.Clear(); swayX = int.MinValue; Wait();
        if (caught) { fleeUntil = -1; rubOk = Now + 4; held = true; Squash(.3); if (!Mark("抓到", true)) voice.Say("抓到", 1); }
        else if (!grabbed || !Mark("接住", true)) Poke();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        Point c = Cursor.Position;
        if (!down) { Rub(c.X); return; }
        if (!dragging && Math.Abs(c.X - downAt.X) + Math.Abs(c.Y - downAt.Y) < 6 * dpi) return;
        if (!dragging) { voice.Warm("冲"); voice.Warm("撞"); willDo = null; StopSolo(); poses.Clear(); }
        dragging = true;
        fx = c.X + grabX; fy = c.Y + grabY; Sway(c.X);
        trail.Add(new KeyValuePair<double, Point>(Now, c));
        if (trail.Count > 60) trail.RemoveAt(0);
        Render();
    }

    // 1.8 秒内左右来回换向 6 次
    public void Rub(int x)
    {
        if (rubX == int.MinValue) { rubX = x; rubDir = 0; return; }
        if (Math.Abs(x - rubX) < 10 * dpi) return;
        int dir = Math.Sign(x - rubX); rubX = x;
        if (dir == rubDir) return;
        rubDir = dir; double t = Now; turns.Add(t); turns.RemoveAll(q => t - q > 1.8);
        if (turns.Count >= 6 && t > rubOk && Idle) { turns.Clear(); Flee(); }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || !down) return;
        down = false;
        if (!dragging) return;
        if (Dizzy) { dizzyUntil = -1; Act("倒下", true); Launch(0, 0); return; }   // 晕着，松手就倒
        // 松手前 0.1 秒的平均速度够快才算扔
        double t = Now;
        List<KeyValuePair<double, Point>> tail = trail.Where(k => t - k.Key < .1).ToList();
        if (tail.Count >= 2)
        {
            KeyValuePair<double, Point> a = tail[0], b = tail[tail.Count - 1];
            double dt = Math.Max(.02, t - a.Key), x = (b.Value.X - a.Value.X) / dt, y = (b.Value.Y - a.Value.Y) / dt;
            if (Math.Sqrt(x * x + y * y) > 900 * dpi) { restOn = IntPtr.Zero; if (Mark("扔它", true)) { Feel(-4, "被扔出去"); Launch(x, y); } else Throw(x, y); return; }
        }
        if (DroppedOn(t)) { Remember(); return; }
        if (!Dropped()) { IntPtr roof = PerchNear(); if (roof != IntPtr.Zero) SitOn(roof, true); }
        Remember();
    }

    protected override void OnMouseWheel(MouseEventArgs e) { if (Leaving) return; SetHeight((int)(baseH * (e.Delta > 0 ? 1.1 : 1 / 1.1))); wheelAt = Now; wheelWay = e.Delta; }

    // 以脚底中点为准缩放，坐在任务栏上时不会陷下去
    public void SetHeight(int h)
    {
        baseH = Math.Max((int)(60 * dpi), Math.Min(home.H * 2, h));
        Render(); Remember();
    }

    // ---- 红温：连点越快越红，红了以后只说急眼的，到顶气急败坏 ----
    public void Poke()
    {
        if (Leaving) return;
        double t = Now; if (Sulking) { Snub(); return; } if (Shush()) return;
        performing = asleep = false; band.Stop(); willDo = null; script.Clear(); StopSolo(); foreach (string s in poses.Keys.Where(k => Trick.Names.Contains(k)).ToArray()) poses.Remove(s);   // 新的一句演新的
        Heat = Math.Min(100, Heat + 9); lastPoke = t; Wait();
        if (Heat >= 100)
        {
            Feel(-8, "被戳急眼");  Heat = 55; rageUntil = t + 1.6; voice.PlayAngry(1.5); Shake(); Mark("气急败坏", false);
        }
        else if (Heat < 32) { Feel(.7, "有人陪"); if (!Mark("点它", true)) voice.Play(); }
        else { diary.Add("点它", t); if (!voice.Busy) voice.PlayAngry(.6); }
        lastPoke = Now;   // 声卡刚打开时会卡半秒，不能算进两下点击的间隔
    }

    void Shake() { Act("抖", true); }   // 只抖它自己，不晃屏幕

    // ---- 韭菜盒子：隔一阵从屏幕上面随机掉一个 ----
    public void DropFood()
    {
        if (foods.Count >= 3) return;   // 屏幕上最多三个
        lastFood = Now; nextFood = Now + rnd.Next(30, 91);   // 平均一分钟一个
        Rectangle a = Scr.WorkingArea; int m = (int)(70 * dpi);
        bool rare = coinNext ?? rnd.Next(20) == 0; coinNext = null; Bitmap look = rare ? coinImgs[0] : foodImg;   // 5% 是发光的铜钱韭菜盒子
        double keep = Half + look.Width / 2.0 + 20 * dpi; List<int> at = Enumerable.Range(0, 40).Select(i => rnd.Next(a.Left + m, a.Right - m)).ToList();   // 刷在道理旁边，不刷在它头顶
        MakeFood(rare, at.Where(x => Math.Abs(x - fx) > keep).DefaultIfEmpty(at[0]).First(), a.Top - look.Height / 2);
    }
    // 正往下掉的盒子到了嘴边，跟道理在同一个位置（它走过来了、你拖它过来接）：直接吃了
    public int Snapped; bool Catch(Food f)
    {
        if (f.Landed || f.Held || f.Taken || Leaving || Out || Sulking || Merged || f.IsDisposed) return false; Point c = f.Center;
        if (Math.Abs(c.X - fx) > Half * .75 || c.Y < Mouth.Y - baseH * .12 || f.Before > fy) return false; asleep = false; Snapped++; Eat(f); return true;
    }

    public Point Mouth { get { return new Point((int)(fx + BaseW * FatScale * .1), (int)(fy - baseH * .42)); } }
    bool Near(Point p) { double dx = (p.X - Mouth.X) / FatScale, dy = p.Y - Mouth.Y; return dx * dx + dy * dy < baseH * baseH * .055; }

    public bool TryEat(Food f)
    {
        if (f.Held && FeedGuest(f)) return true;
        if (Leaving || !Near(f.Center)) return false;
        Eat(f); return true;
    }

    void Eat(Food f)
    {
        bool fed = f.Held || down || Flying; f.Close(); Hunger = Math.Max(0, Hunger - 25);   // 自己捡来吃的不算你喂的
        Feel(6, "吃韭菜盒子"); Calm(); eaten++; sulkUntil = blameAt = -1; bool show = fed && (ForceShow ?? rnd.NextDouble() < ShowChance);   // 你喂的四成表演，六成抽奖；自己捡来吃的只抽奖
        if (!show) { draws = Math.Min(12, draws + (f.Special ? 5 : 1)); if (f.Special) burst = draws; } else Show(f.Special ? 20 : 7, true);
        if (f.Special) { digestAt = slimAt = Now; chewUntil = Now + 1.7; Wait(); Puff(); Mark("铜钱盒子", false); return; }
        Fullness++; digestAt = slimAt = Now; chewUntil = Now + .9; Wait();
        if (Fullness > 4)
        {
            if (Fat < 5) Fat++;
            Squash(.3); if (!Mark("撑了", true)) voice.Say("撑", 1.5); voice.Warm("撑");
        }
        else { if (!fed || !Mark("喂它", true)) voice.Say("吃", 1); voice.Warm(Fullness == 4 ? "撑" : "吃"); }
    }

    // ---- 扔出去 ----
    public void Throw(double x, double y) { Feel(-4, "被扔出去"); voice.Say("冲", 0); Launch(x, y); }

    void Launch(double x, double y)
    {
        double v = Math.Max(1, Math.Sqrt(x * x + y * y)), k = Math.Min(1, 5000 * dpi / v);
        vx = x * k; vy = y * k; Flying = true; Hits = 0; lastHit = Now; voice.Warm("撞");
    }

    void Fly(double dt)
    {
        double half = BaseW * FatScale / 2, g = dpi;
        Rectangle b = Scr.WorkingArea;
        vy += 2600 * g * dt; double from = fy; fx += vx * dt; fy += vy * dt; if (LandOnRoof(from)) return;
        if (fx - half < b.Left && vx < 0) { fx = b.Left + half; Hit(-vx, -.35); vx *= -.72; }
        if (fx + half > b.Right && vx > 0) { fx = b.Right - half; Hit(vx, -.35); vx *= -.72; }
        if (fy - baseH < b.Top && vy < 0) { fy = b.Top + baseH; Hit(-vy, .35); vy *= -.72; }
        if (fy > b.Bottom && vy > 0)
        {
            fy = b.Bottom; Hit(vy, .35);
            vy = vy < 260 * g ? 0 : vy * -.6; vx *= vy == 0 ? Math.Exp(-6 * dt) : .85;
            if (vy == 0 && Math.Abs(vx) < 40 * g) { Flying = false; Remember(); }
        }
    }

    void Hit(double speed, double amount)
    {
        if (speed < 420 * dpi) return;
        Hits++; Squash(amount);
        if (Now - lastHit < .3 || voice.Busy) return;
        lastHit = Now;
        voice.Say("撞", 0); voice.Warm("撞");
    }

    void Squash(double amount) { squash = amount; squashAt = Now; }

    // ---- 别追啦：躲着鼠标跑 9 秒，这期间按住它就算抓到 ----
    public void Flee() { fleeUntil = Now + 9; dashAt = 0; dashX = fx; dashY = fy; voice.Say("别追", 1.2); voice.Warm("别追"); voice.Warm("抓到"); }

    void Run(double t, double dt)
    {
        Rectangle b = Scr.WorkingArea; Point m = Cursor.Position; double half = BaseW * FatScale / 2, cy = fy - baseH / 2.0;
        if (Math.Sqrt((m.X - fx) * (m.X - fx) + (m.Y - cy) * (m.Y - cy)) < baseH * 1.1 && t > dashAt)
        {
            for (int i = 0; i < 12; i++)   // 找一个离鼠标远的地方
            {
                dashX = b.Left + half + rnd.NextDouble() * Math.Max(1, b.Width - 2 * half); dashY = b.Top + baseH + rnd.NextDouble() * Math.Max(1, b.Height - baseH);
                if (Math.Abs(dashX - m.X) + Math.Abs(dashY - m.Y) > 600 * dpi) break;
            }
            dashAt = t + .45;
            if (!voice.Busy) { voice.Say("别追", 1.2); voice.Warm("别追"); }
        }
        double dx = dashX - fx, dy = dashY - fy, d = Math.Sqrt(dx * dx + dy * dy), step = Math.Min(d, 1900 * dpi * dt);
        if (d > 1) { fx += dx / d * step; fy += dy / d * step; }
    }

    // ---- 原子弹：只有按住 Shift 点它，或者打字叫它扔，才会来 ----
    public bool ShiftNuke() { if (!Idle) return false; willDo = null; StopSolo(); Wait(); Nuke(); return true; }
    public void Nuke() { Nuke(false); }
    void Nuke(bool quiet)
    {
        Feel(-6, "挨了原子弹"); if (!quiet) voice.Say("原子弹", 1); voice.Warm("回来");
        bomb = new Prop(bombImg, fx, Scr.WorkingArea.Top - bombImg.Height / 2, true); bomb.Show();
    }

    void NukeStep(double t, double dt)
    {
        if (bomb != null)
        {
            bomb.X = fx; bomb.Fall(dt, t, int.MaxValue / 4, 2400);
            if (bomb.Y > fy - baseH * .75)
            {
                bomb.Close(); bomb = null;
                Shake();
                boom = new Boom(new Point((int)fx, (int)(fy - baseH * .5)), t); boom.Show(); boom.BringToFront();
                sootUntil = t + 7; backAt = t + 2.8; blastAt = t + .6; BlowAway();
            }
        }
        if (blastAt > 0 && t > blastAt) { blastAt = -1; if (!down) Launch((rnd.NextDouble() - .5) * 900 * dpi, -1500 * dpi); }   // 从烟里飞出来
        if (boom != null && !boom.Play(t)) { boom.Close(); boom = null; }
        if (backAt > 0 && t > backAt) { backAt = -1; if (!Mark("挨炸", true)) voice.Say("回来", 1); }
    }

    // ---- All in ----
    public int? ForcePrize;   // 测试用
    public void AllIn(bool win) { AllIn(win, false); }
    Bitmap[] signs; void AllIn(bool win, bool quiet)
    {
        if (win) Bell(); slot = new Slot(signs ?? (signs = new[] { Fit(wheel, 54), Fit(foodImg, 54), faceImg, Letter("寄"), Fit(iceImg, 43) }), win, ForcePrize ?? new[] { 0, 1, 2, 4 }[rnd.Next(4)], Now) { Owner = this };   // 「寄」不算中奖
        settled = false; slot.Show();
        if (!quiet) voice.Say("梭哈", 1.5); voice.Warm(win ? "赢" : "输");
    }

    static Bitmap Letter(string s)
    {
        int n = (int)(54 * dpi); Bitmap b = new Bitmap(n, n, PixelFormat.Format32bppPArgb);
        using (Graphics g = Pen(b)) using (Font f = new Font("Microsoft YaHei UI", n * .66f, FontStyle.Bold, GraphicsUnit.Pixel)) using (StringFormat c = new StringFormat())
        { c.Alignment = c.LineAlignment = StringAlignment.Center; g.DrawString(s, f, Brushes.Black, new RectangleF(-n * .2f, 0, n * 1.4f, n), c); }
        return b;
    }

    void SlotStep(double t, double dt)
    {
        if (slot != null)
        {
            slot.Step(t, new Point((int)fx, (int)(fy - baseH - 8 * dpi)));
            if (slot.Done(t) && !settled) { settled = true; if (slot.Win) slot.SetNote(Purse.Names[Purse.Of(slot.Prize)] + " +" + Earn(slot.Prize));  voice.Say(slot.Win ? "赢" : "输", 1.5); Squash(slot.Win ? .4 : .2); if (slot.Win) Win(); else Feel(-1, "没中奖"); Mark(slot.Win ? "中奖" : "没中", false); }
            if (slot.Age(t) > (draws > 0 && slot.Note != "" ? 3.3 : 4.5)) { slot.Close(); slot = null; }
        }
        PrizeStep(t, dt);
    }

    // ---- 自己闹 ----
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);
    // 全屏游戏、放幻灯片、锁屏的时候不自己闹，也不掉东西
    static bool UserFree() { int s; return SHQueryUserNotificationState(out s) != 0 || s == 5 || s == 6; }

    void Fuss(double t)
    {
        if (!Idle || Heat > 20 || asleep || MenuOpen || Asking || HushNow || Joyful) return;
        if (Working) { nextFood = Math.Max(nextFood, t + 20); if (t > fussAt) { fussAt = t + FussWait(); LineUp(); } return; }   // 陪你干活呢，谁也别来
        if (set.Drop && t > nextFood)
        {
            nextFood = t + (Seen || !Free() ? rnd.Next(30, 91) : 5);   // 卡着、人不在：先不掉，回来了再掉
            if (Seen) DropFood();
        }
        if (!set.Fuss && !set.Gods || t < 5) return;
        DateTime d = Today(); int hm = d.Hour * 100 + d.Minute;
        string when = hm >= 1130 && hm < 1300 ? "午饭" : hm >= 1730 && hm < 1900 ? "晚饭" : (hm >= 2300 || hm < 200) && memo.Usual(true, d) == null ? "深夜" : "";   // 摸清你几点睡以后，按你的作息来劝
        if (chimed == null) chimed = memo["报过饭点"] == Memo.Day(d) + when ? when : "";
        if (set.Fuss && when != "" && chimed != when && !voice.Out.Playing && Free())
        {
            chimed = when; memo["报过饭点"] = Memo.Day(d) + when; fussAt = t + FussWait();
            voice.Say(when == "深夜" ? "深夜" : "饭点", 1); Squash(.2);
            if (when != "深夜" && set.Drop) for (int i = 0; i < 3; i++) DropFood();
            return;
        }
        if (when == "") chimed = "";
        if (t > fussAt)
        {
            if (!Seen && Free()) { fussAt = t + 10; return; }   // 卡着、人不在：往后推，不白演
            if (Free() && (Busy || Posing || voice.Out.Playing)) { fussAt = t + 5; return; }   // 有客人、正说着：等它完了接着来，不作废
            fussAt = t + FussWait(); if (!Free()) return;
            if (set.Fuss && t - lastPoke > 600 && !Sulking && rnd.Next(2) == 0) { soloAt = 0; return; }   // 十分钟没人理：一半时候安静待着，不出声
            if (!set.Fuss || Sulking) return;   // 串门的有自己的钟，在 CallStep
            if (!AiWhim() && (rnd.Next(3) != 0 || !Mark("闲着", true))) Whim(NextWhim());
        }
    }

    public readonly List<int> Whims = new List<int>();   // 自检数次数用
    // 自己找什么事做：安静待着有 SoloStep 管，串门有 CallStep 管，这里只抽真会动的，不和上一样重复。蚊子天黑才有
    int NextWhim() { int h = Today().Hour; List<int> can = new List<int> { 0, 1, 3, 4, 5, 6, 7 }; if (h >= 19 || h < 6) can.Add(8); int was = Whims.Count == 0 ? -1 : Whims[Whims.Count - 1]; can.RemoveAll(w => w == was || was % 4 == 0 && was < 8 && w % 4 == 0 && w < 8); return can[rnd.Next(can.Count)]; }
    public void Whim(int which)
    {
        Whims.Add(which);
        if (which == 0 || which == 4) voice.Say("念叨", 1);
        else if (which == 1) { voice.Play(); Squash(.35); }
        else if (which == 2) soloAt = 0;   // 以前会自己甩出去满屏撞，太闹，改成安静待着
        else if (which == 3) AllIn(Lucky());
        else if (which == 5 && UsingApp() != null && rnd.Next(2) == 0) Topic(UsingApp());   // 你正在玩游戏、剪片子、看 B 站：就着这个说
        else if (which == 5) { Topic(Mood > 65 ? "高兴" : Mood < 40 ? "低落" : "打气"); Act(Mood > 65 ? "跳" : Mood < 40 ? "变灰" : "扭", true); }
        else if (which == 6) { voice.Say("你好", 1); Hands(3.6); }
        else if (which == 7) Turn(null);
        else if (which == 8) { int h = Today().Hour; if (h >= 19 || h < 6) Mosquito(); else soloAt = 0; }   // 天黑了才有蚊子
        else if (!Invite()) soloAt = 0;   // 串门最常见；没谁有理由来，就自己安静待着
    }
    string UsingApp() { string app = Senses.Which(table, senses.Program); Table.Reply r; return app != null && table.When.TryGetValue("打开" + app, out r) ? r.Topic : null; }
    void Topic(string name) { Regex r; if (table.Topics.TryGetValue(name, out r)) voice.SayTopic(r, 1, name); }

    // ---- 唢呐送走 ----
    public void SeeOff()
    {
        if (!set.Greet || Leaving) { Close(); return; }   // 送走途中再点一次退出就直接关
        Remember(); if (Out) { if (outPhase == 2) { fx = outX; Show(); } outPhase = 0; }
        ClearProps(); CloseMore(); cube.Hide();
        down = Flying = false; Heat = 0; fleeUntil = sootUntil = -1; byeX = fx; byeY = fy;
        voice.Stop(); voice.Say("送走", 99);
        byeAt = Now;
    }

    // 返回整体不透明度
    int FloatAway()
    {
        double len = voice.Playing == null ? 3 : Math.Max(3, Math.Min(7.5, voice.Playing.Seconds)), t = Now - byeAt, p = t / len;
        if (p >= 1) { Close(); return 0; }
        fx = byeX + Math.Sin(t * 3) * 36 * dpi * Math.Min(1, t);
        fy = byeY - (byeY - Screen.FromPoint(new Point((int)byeX, (int)byeY - baseH / 2)).Bounds.Top) * p * p;
        return (int)(255 * Math.Min(1, (1 - p) / .35));
    }

    public int Ticks; public int TickGap { get { return timer.Interval; } }   // 自测量卡不卡用
    double calmAt, livelyAt; bool calm, dark;   // dark：锁屏、全屏独占的游戏、放幻灯片，根本看不见它
    // ---- 每一拍 ----
    void Step()
    {
        Ticks++; double wall = Wall, t = Now, dt = Math.Min(.1, t - last), skip = wall - lost - t; last = beat = t;
        if (skip > 0) { lost += skip; if (piece != null && band.Tuning) pieceAt -= skip; }   // 曲子没停，琴键跟上去
        StrainStep(wall, skip);
        if (!Leaving && OutStep(t, dt)) { timer.Interval = 250; cap = .5; return; }
        if (!Frozen) aniTime += dt * (asleep ? .25 : Joyful || Scared ? 2 : 1 + Heat / 100);   // 越急笑得越快
        FatStep(t, dt);
        if (t - lastPoke > .8) Heat = Math.Max(0, Heat - 8 * dt);
        if (Fullness > 0 && t - digestAt > 45) { Fullness--; digestAt = t; }
        if (Fat > 0 && t - slimAt > 120) { Fat--; slimAt = t; }
        if (!Leaving)
        {
            if (fleeUntil > 0 && !down) { if (Fleeing) Run(t, dt); else { fleeUntil = -1; rubOk = t + 4; Launch(0, 0); } }
            if (Flying) Fly(dt);
            NukeStep(t, dt); SlotStep(t, dt); Fuss(t); CallStep(t); HoverStep(t); PerformStep(t); BrainStep(t, dt); GuestStep(t, dt); AiStep(t); MoreStep(t, dt); WorkStep(t); GuardStep(t); TellStep(t); PerchStep(t, dt); MemoryStep(t); GiftStep(t, dt); ScriptStep(t);
            TossStep(t); SoloStep(t); AskStep(t); TownStep(t); QuestStep(t); MedalStep(t); DailyStep(t); MindStep(t); FarmStep(t); GroupStep(t); KeepStep(t);
            foreach (Food f in foods.ToArray())
            {
                f.Fall(dt, t, ScreenAt(f.Center).WorkingArea.Bottom - (int)f.Sink, 1500); f.Glow(t); if (Catch(f)) continue;
                if ((dragging && down || Flying) && !f.Held) TryEat(f);   // 拖着它或者它飞过去，也能吃到
            }
            if (!set.Hinted && t > 1 && !bubble.Active(t)) { set.Hinted = true; set.Save(); bubble.Say("点左上角的轮椅看怎么玩", t, 6, false); }
        }
        alpha = Leaving ? FloatAway() : 255;
        voice.Rest(); band.Rest(); spin += dt * (t < spinFast ? 9 : 1);
        if (IsDisposed) return;
        if (!dark || down || Hovering || Leaving) { Render(); HatStep(t); } TagStep(t); HeartStep(t); TapStep(t); TrickStep(t); HandsStep(t); KeysStep(t); if (!Leaving) HoldStep(t);
        // 有东西在动才跑满，站着笑就跟着视频的帧率走。弹琴的拍子靠这个计时，不能慢
        bool quick = down || !asleep && Environment.TickCount - MovedAt < 250; double spent = (Wall - wall) * 1000; Worst = Math.Max(Worst, spent);
        if (t > calmAt) { calmAt = t + 2; int n; dark = SHQueryUserNotificationState(out n) == 0 && (n == 1 || n == 3 || n == 4) && Watch; calm = dark || senses.Away; }   // 人走开了，或者轻量模式下有全屏的游戏、视频、幻灯片：再慢一档
        bool busy = quick || Playing || performing; if (busy || Hovering || guest != null) livelyAt = t;
        int next = (int)Math.Ceiling(ani.Wait(aniTime) * 1000);   // 站着的时候，等到视频下一张再醒
        // 飞、追、拖、掉、走进来：跑满。站着聊天、做小动作：一半就够
        bool fast = Flying || Fleeing || Scared || homeward || Fetching || merging || heist != 0 || bat != null || bomb != null || boom != null || rainLeft > 0 || guest != null && (visit == 0 || visit == 4 || visit == 5 || visit == 8 && going) || matePhase != 0 && mate != null || foods.Any(f => !f.Landed || f.Held) || rain.Any(p => !p.Landed) || bug != null || outPhase != 0;
        // 帧率不许压：轻量、开着小卖部、古神在场、全屏、电脑忙，都是做动作一秒三十下、站着跟着视频一张不落。要省就省在每一下画得便宜
        int gap = down || Playing && !performing ? 15 : quick && fast ? Lite ? 30 : 15 : quick || performing ? 30 : dark ? 1000 : senses.Away ? 250 : guest != null ? 30 : t - livelyAt > (Lite ? 1 : 15) ? Math.Max(30, Math.Min(60, next)) : 30;
        cap = gap / 1000.0 + .1;
        if (timer.Interval != gap) timer.Interval = gap;
    }

    void Render()
    {
        double t = Now, q = squash * Math.Exp(-6 * (t - squashAt)) * Math.Cos(22 * (t - squashAt));
        if (Math.Abs(q) < .004) q = 0;
        Look k = LookNow(t); k.Angle = Step(k.Angle + comboTilt); double sx = FatScale * (1 + q * .7) * k.Size, sy = (1 - q) * k.Size;
        if (t < chewUntil) sy *= 1 - .1 * Math.Abs(Math.Sin((chewUntil - t) * 14));
        double heat = t < rageUntil ? 1 : Math.Max(0, (Heat - 10) / 90), shake = t < rageUntil ? 12 * dpi : Math.Max(0, (Heat - 32) / 68) * 7 * dpi; shake += k.Shake; lookX = fx + k.X; lookY = fy + k.Y - hop; shownTilt = k.Angle;
        int w = Math.Max(1, (int)(BaseW * sx)), h = Math.Max(1, (int)(baseH * bodyK * sy)), hot = (int)(heat * 40), soot = (int)(20 * Math.Max(0, Math.Min(1, (sootUntil - t) / 2)));
        Size body = new Size(w, h), box = Turned(body, k.Angle); w = box.Width; h = box.Height;
        int x = (int)Math.Round(lookX - w / 2.0 + (rnd.NextDouble() * 2 - 1) * shake), y = (int)Math.Round(lookY) - h + (int)((rnd.NextDouble() * 2 - 1) * shake * .5), tall = h;
        // 歪着晃、压扁弹起的时候窗口大小取整：大小一变系统就换一块显存，比画一帧还贵。四周多出来的是透明的
        if (k.Angle != 0 || q != 0) { int ew = (w + 63) / 64 * 64, eh = (h + 63) / 64 * 64; x -= (ew - w) / 2; y -= (eh - h) / 2; w = ew; h = eh; }

        shownBody = body; shownMid = new PointF(x + w / 2f, y + h / 2f); string i = Blind ? "" : ani.Seek(aniTime, baseH * bodyK);
        string key = i + "," + w + "," + h + "," + hot + "," + alpha + "," + soot + "," + k.Angle.ToString("0.0") + "," + k.Grey.ToString("0.00") + "," + k.Ice.ToString("0.00") + "," + k.Purple.ToString("0.00") + "," + k.Gold.ToString("0.00") + k.Mosaic + Sulking;
        Go(x, y, w, h, key != drawn);
        if (key != drawn)
        {
            drawn = key; Blit(w, h, body, k.Angle, Tint(hot / 40f, soot / 20f, k), k.Mosaic);
        }

        Rectangle area = Scr.Bounds;
        if (cube.Visible)
        {
            Point c = new Point((int)(lookX - BaseW * FatScale / 2 - cube.Width * .15), (int)(lookY - baseH * bodyK - cube.Height * .05));
            c.X = Math.Max(area.Left, Math.Min(area.Right - cube.Width, c.X)); c.Y = Math.Max(area.Top, Math.Min(area.Bottom - cube.Height, c.Y));
            if (cube.Location != c) cube.Location = c;
            cube.Spin(spin);
        }
        if (tag != null) tag.Follow(t, new Point((int)(lookX + BaseW * .34), (int)(lookY - tall * .8)), area, !Out && !Leaving);
        bubble.Follow(t, new Point((int)(lookX + BaseW * .1), (int)(lookY - tall - 2 * dpi) - (slot != null ? slot.Height + (int)(10 * dpi) : 0)), area);
    }

    unsafe void Blit(int w, int h, Size body, double angle, float[] tint, bool mosaic) { if (Blind) { Flush(w, h, alpha); return; } ani.Now.Draw(Canvas(w, h), Stride, w, h, w / 2.0, h / 2.0, body.Width, body.Height, angle, Sulking, tint); if (mosaic) Blur(Canvas(w, h), Stride, w, h, Math.Max(6, h / 13)); Flush(w, h, alpha); }   // 怄气时背过身去

    public int BaseHeight { get { return baseH; } } public bool Greeting { get { return set.Greet; } } public int Volume { get { return set.Volume; } set { set.Volume = value; } }   // 测试用
    public void SetLight(bool on) { set.Light = on; Lite = on || strained; drawn = null; Manners(set.Light); }
    // 连着几秒每一拍都来晚，就算电脑忙不过来：临时按轻量画，也不排新的古神、盒子、小偷。顺了十五秒再恢复
    bool strained; double strainAt, smoothAt, lateBy; int lastGap = 15; double lastWall; public bool? ForceStrain; public bool Strained { get { return strained; } }
    void StrainStep(double wall, double skip)
    {
        double late = Math.Min(400, Math.Max(0, (wall - lastWall) * 1000 - lastGap - 16)); lastWall = wall; lastGap = timer.Interval; double w = Math.Min(1, (lastGap + late) / 2500.0); lateBy += (late - lateBy) * w;
        bool bad = ForceStrain ?? lateBy > 45; if (bad) { smoothAt = wall; if (strainAt < 0) strainAt = wall; } else if (lateBy < 20) strainAt = -1;
        bool want = strained ? wall - smoothAt < (ForceStrain.HasValue ? 1 : 15) : bad && strainAt >= 0 && wall - strainAt > (ForceStrain.HasValue ? 0 : 3); if (want == strained) return;
        strained = want; Lite = set.Light || strained; drawn = null;
    }
    // 现在演了你看得见吗：没全屏、没锁屏、人在、电脑不卡
    bool Seen { get { return !strained && !senses.Away && Free(); } }
// 别的程序把 CPU、内存吃满的时候也别僵住：画面这条线程稍微靠前排（它一秒只干几毫秒，抢不了谁的），整个程序也稍微靠前，后台的线不能调低：低的那条会饿上几秒，画面要等它；再请系统给它留住四十兆内存，不用每动一下都从硬盘捞回来
    static void Manners(bool light)
    {
        Thread.CurrentThread.Priority = ThreadPriority.AboveNormal; if (Blind) return;
        try { using (Process me = Process.GetCurrentProcess()) { me.PriorityClass = ProcessPriorityClass.AboveNormal; me.MinWorkingSet = (IntPtr)(40 << 20); } } catch (Exception e) { if (!(e is System.ComponentModel.Win32Exception || e is InvalidOperationException || e is ArgumentException)) throw; }
    }

    // ---- 菜单在 Board.cs（只放设置，玩法都靠动作触发）----
    static object AutoRun() { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) return k == null ? null : k.GetValue(RunName); }

    static void ToggleAutoRun()
    {
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
            if (k.GetValue(RunName) == null) k.SetValue(RunName, "\"" + Application.ExecutablePath + "\""); else k.DeleteValue(RunName);
    }

    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr w);
}

// 说的道理桌宠.exe --selftest <文件夹> <项目>，音量为 0。各项互不依赖，可以同时跑：
//   pick 抽取比例　frame 每一帧　voice1/4 … voice4/4 每条语音能否解码、开头是否还有空白　click 出声延迟
//   hands 出场和欧内的手　keys 演奏　brain 反应表　hover 鼠标放上去　acts 每个动作
//   heat 急眼　feed 掉落和喂食　throw 扔　bye 送走　nuke 原子弹　slot 转盘　flee 别追啦　auto 自己闹（这些会在屏幕上演一遍）
//   ai ai2 锐评（端口在 PET_AI_PORT）　hold 长按　alarm 闹铃　menu 菜单　chase chase2 追人　doors doors2 来法　plan plan2 串门做什么　fate 几率　gift gift2 喂古神　coin 铜钱　heist heist2 追小偷　tease 逗和摇　wild 三连偷　soak 放着不管（PET_SOAK 分钟）
//   load 占用　lite 切换画质。自检一律用轻量模式跑（lite 要试切换，从正常画质开始）；真要看正常画质才设 PET_LIGHT=0
//   visits 串门和小偷的比例　day 快进一天，数每种事几次（PET_EVERY PET_POKE PET_FEED PET_HOUR PET_SOAK）　mend 存档坏了用上一次的顶上　wild2 铜钱被偷
static partial class SelfTest
{
    static string report; public static void Died(Exception e) { Log("!! 中途出错 " + e); }
    static void Log(string s) { File.AppendAllText(report, s + "\r\n", Encoding.UTF8); }

    // PET_SPY=秒：每隔几秒把主线程正停在哪儿写进报告，查卡在哪里
#pragma warning disable 618
    static void Spy()
    {
        int sec = Env("PET_SPY", 0); if (sec <= 0) return; Thread main = Thread.CurrentThread;
        new Thread(() => { while (true) { Thread.Sleep(sec * 1000); main.Suspend(); StackTrace s; try { s = new StackTrace(main, false); } finally { main.Resume(); } Log("-- " + string.Join(" < ", s.GetFrames().Take(14).Select(f => f.GetMethod().Name).ToArray())); } }) { IsBackground = true }.Start();
    }
#pragma warning restore 618
    static void Pump(int ms, Func<bool> done)
    {
        Stopwatch w = Stopwatch.StartNew();
        while (w.ElapsedMilliseconds < ms && !done()) { Application.DoEvents(); Thread.Sleep(1); }
    }

    public static void Run(string dir, string part)
    {
        report = Path.Combine(dir, part.Replace('/', '_') + ".txt");
        File.Delete(report); Spy();
        Picker pk = new Picker(Path.Combine(Program.Dir, "语音"));
        Stopwatch all = Stopwatch.StartNew();
        try
        {
            if (part == "pick") Pick(pk);
            else if (part == "frame") Frames(dir);
            else if (part == "click") Click(pk);
            else if (part.StartsWith("voice")) { string[] k = part.Substring(5).Split('/'); Voices(pk, int.Parse(k[0]) - 1, int.Parse(k[1])); }
            else Toy(part, dir);
        }
        catch (Exception e) { Log("出错 " + e); }
        Log("用时 " + all.ElapsedMilliseconds + " ms，完成");
    }

    static void Pick(Picker pk)
    {
        foreach (int pct in new[] { 0, 25, 70, 100 })
        {
            int g = 0, rep = 0, bad = 0; string last = null;
            for (int i = 0; i < 1000; i++) { string f = pk.Next(pct); if (f.Contains("\\鬼叫\\")) g++; if (f.Contains("\\急眼\\")) bad++; if (f == last) rep++; last = f; }
            Log("设定 " + pct + "% → 实际 " + (g / 10.0).ToString("0.0") + "%，连续重复 " + rep + "，平时混进急眼 " + bad);
        }
        Log("急眼 60 次抽到不同的 " + Enumerable.Range(0, 60).Select(i => pk.Angry()).Distinct().Count());
    }

    static void Frames(string dir)
    {
        foreach (string f in new[] { "说的道理.pet", "压缩图\\说的道理.中.px", "压缩图\\说的道理.轻.px" })
        {
            Reel r = new Reel(Path.Combine(Program.Dir, f)); Pix x = new Pix(r.W, r.H); int[] to = new int[512 * 512]; Stopwatch d = Stopwatch.StartNew(); for (int i = 0; i < r.Count; i++) r.Decode(i, x); double dec = d.Elapsed.TotalMilliseconds / r.Count;
            Func<double, float[], string> draw = (angle, tint) => { Stopwatch q = Stopwatch.StartNew(); unsafe { fixed (int* o = to) for (int i = 0; i < 200; i++) x.Draw(o, 512, angle == 0 ? 292 : 400, angle == 0 ? 275 : 400, angle == 0 ? 146 : 200, angle == 0 ? 137.5 : 200, 292, 275, angle, false, tint); } return (q.Elapsed.TotalMilliseconds / 200).ToString("0.00"); };
            Log(f + "：解一帧 " + dec.ToString("0.00") + " ms，画一帧 " + draw(0, null) + "，转着画 " + draw(20, null) + "，转着上色 " + draw(20, new[] { .5f, .3f, .2f, .3f, .5f, .2f, .3f, .3f, .4f }));
        }
        Reel a = new Reel(Path.Combine(Program.Dir, "说的道理.pet")); Stopwatch w = Stopwatch.StartNew(); Pix b = new Pix(a.W, a.H); for (int i = 0; i < a.Count; i++) a.Decode(i, b);
        double each = w.Elapsed.TotalMilliseconds / a.Count, still = 0, run = 0; int prev = -1;
        for (double t = 0; t < a.Total / 30.0 * 2; t += 1 / 30.0) { int i = a.IndexAt(t); run = i == prev ? run + 1 / 30.0 : 0; prev = i; still = Math.Max(still, run); }
        Log("帧 " + a.Count + "，平均每帧 " + each.ToString("0.0") + " ms，一轮 " + (a.Total / 30.0).ToString("0.0") + " 秒，连看两轮最长停顿 " + still.ToString("0.00") + " 秒");
    }

    static void Voices(Picker pk, int shard, int shards)
    {
        List<string> mine = pk.All.Where((f, i) => i % shards == shard).ToList();
        int bad = 0, late = 0, cut = 0; long slow = 0; Stopwatch w = new Stopwatch();
        foreach (string f in mine)
        {
            w.Restart(); Clip c = Decoder.Load(f); slow = Math.Max(slow, w.ElapsedMilliseconds);
            if (c.Error != null) { bad++; Log("坏：" + Path.GetFileName(f) + " " + c.Error); continue; }
            if (c.LeadMs > 100) cut++;
            // 剪完后，前 60ms 里就该有接近整段音量的声音
            double peak = c.Pcm.Max(s => Math.Abs((int)s)), head = c.Pcm.Take(2646).Max(s => Math.Abs((int)s));
            if (head < peak * .08) { late++; Log("开头仍偏轻：" + Path.GetFileName(f) + " " + (20 * Math.Log10(head / peak)).ToString("0") + " dB，已剪 " + c.LeadMs + " ms"); }
            if (c.LeadMs > 1000) Log("剪得多：" + Path.GetFileName(f) + " " + c.LeadMs + " ms，剩 " + c.Seconds.ToString("0.0") + " 秒");
        }
        Log("语音 " + mine.Count + " 条，坏 " + bad + "，开头仍偏轻 " + late + "，剪掉 0.1 秒以上的 " + cut + "，解码最慢 " + slow + " ms");
    }

    static void Click(Picker pk)
    {
        Settings set = new Settings(null); set.Volume = 0; set.Light = true;
        Voice v = new Voice(pk, set); v.WakeUp(); Pump(800, () => false);
        foreach (int gap in new[] { 500, 90 })
        {
            List<string> call = new List<string>(), move = new List<string>(); int same = 0; Stopwatch w = new Stopwatch();
            for (int i = 0; i < 12; i++)
            {
                Clip before = v.Playing; w.Restart(); v.Play(); call.Add(w.Elapsed.TotalMilliseconds.ToString("0.0"));
                while (v.Out.Position == 0 && w.ElapsedMilliseconds < 500) Thread.Sleep(1);
                move.Add(w.ElapsedMilliseconds.ToString()); if (v.Playing == before) same++;
                Pump(gap, () => false);
            }
            Log("每 " + gap + " ms 点一次：交给声卡 ms " + string.Join(" ", call.ToArray()) + "；声卡开始走 ms " + string.Join(" ", move.ToArray()) + "；没换新的 " + same);
        }
        v.Out.Close();
        for (int i = 0; i < 3; i++) { Stopwatch w = Stopwatch.StartNew(); Speaker[] five = Enumerable.Range(0, 5).Select(k => new Speaker()).ToArray(); string ms = ""; foreach (Speaker k in five) { long a = w.ElapsedMilliseconds; k.Ready(); ms += " " + (w.ElapsedMilliseconds - a); } Log("打开五路声卡 ms" + ms); foreach (Speaker k in five) k.Close(); Pump(700, () => false); }
    }

    static void Snap(Form f, string file)
    {
        Rectangle r = f.Bounds; r = new Rectangle(r.X - 120, r.Y - 230, r.Width + 240, r.Height + 250);
        using (Bitmap b = new Bitmap(r.Width, r.Height))
        {
            using (Graphics g = Graphics.FromImage(b)) Grab(g, r);
            b.Save(file);
        }
    }

    static void Toy(string part, string dir)
    {
        WindowsFormsSynchronizationContext.AutoInstall = false; SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());   // 自测靠 DoEvents 转，不钉住的话回调会跑到别的线程去
        string[] parts = { "heat", "feed", "throw", "bye", "nuke", "slot", "flee", "auto", "hands", "keys", "stage", "midi", "show", "touch", "book", "skits", "skits2", "brain", "acts", "hover", "guest", "ways", "turn", "steal", "bug", "choir", "auto2", "ai", "load", "lite", "hold", "alarm", "menu", "chase", "chase2", "chase3", "doors", "doors2", "plan", "plan2", "fate", "gift", "gift2", "coin", "coin2", "heist", "heist2", "tease", "wild", "wild2", "soak", "ai2", "pals", "guard" }; parts = parts.Concat(More).Concat(new[] { "visits", "day", "mend" }).ToArray();
        Settings set = new Settings(null); set.Volume = 0; set.Hinted = true; set.Light = part != "lite" && Environment.GetEnvironmentVariable("PET_LIGHT") != "0"; set.Greet = part == "bye" || part == "hands"; set.Drop = part == "feed" || part == "steal"; set.Fuss = part == "steal" || part == "auto" || part == "keys" || part == "brain" || part == "hover";
        Rectangle wa = Screen.PrimaryScreen.WorkingArea;
        set.Height = 275; set.X = wa.Left + 40 + Array.IndexOf(parts, part) % 8 * (wa.Width - 360) / 7; set.Y = wa.Bottom - 275;
        Layered.Blind = Environment.GetEnvironmentVariable("PET_BLIND") == "1"; Pet p = null; if (Layered.Blind) Speaker.Fake = () => p == null ? 0 : p.Wall;
        p = new Pet(set) { ai = new AiConfig(Path.Combine(dir, "no_ai.ini")) }; Pet.MemoPath = Path.Combine(dir, part + "_memo.txt"); File.Delete(Pet.MemoPath); p.Free = () => true; p.Watch = false; p.Calls = part == "visits" || part == "day" || part == "soak" || part == "week"; p.Today = () => new DateTime(2026, 1, 1, 15, 0, 0);
        List<string> said = new List<string>(); Action<Clip> old = p.voice.Said;
        p.voice.Said = delegate(Clip c) { said.Add((c.File.Contains("\\急眼\\") ? "[急]" : "") + Voice.Words(c.File)); old(c); };
        Func<string> lines = () => string.Join(" / ", said.ToArray());
        if (part != "pals") p.PalChance = 0;   // 老项目别冒出结伴来的同伴，结果才跟以前一样能比
        Func<bool> floor = () => Math.Abs(p.Bottom - wa.Bottom) <= 3;
        string png = Path.Combine(dir, part + ".png");
        p.Show(); Pump(900, () => false);
        if (Later4(part, dir, p, set, lines, png) || Later5(part, p, set) || Later6(part, dir, p, set) || Later7(part, dir, p, set) || Later8(part, dir, p, set) || Later9(part, dir, p, set)) { } else if (Later(part, dir, p, set, said, lines, png, wa)) { }
        else if (part == "heat")
        {
            int n = 0; bool shook = false;
            while (!shook && n < 30) { p.Poke(); n++; shook = p.Raging; if (n == 10) Snap(p, png); Pump(160, () => false); }
            Log("连点 " + n + " 下到顶：" + lines());
            Pump(2500, () => !p.Raging); Log("火气已过 " + !p.Raging);
            double h = p.Heat; Pump(9000, () => p.Heat == 0); Log("消气 " + h.ToString("0") + " → " + p.Heat.ToString("0") + "，狂点没误触原子弹 " + !p.Sooty);
            said.Clear(); for (int i = 0; i < 4; i++) { p.Poke(); Pump(1500, () => false); } Log("慢慢点：" + lines());
        }
        else if (part == "feed")
        {
            p.ForceShow = false; for (int i = 0; i < 9; i++) p.DropFood(); Log("连掉 9 次，屏幕上 " + p.foods.Count + " 个"); foreach (Food k in p.foods.ToArray()) k.Close();
            double due = p.NextFood; Log("下一个隔 " + due.ToString("0") + " 秒（应在 30–90）"); p.HurryFood(); Pump(3000, () => p.foods.Count > 0); Log("自己掉出韭菜盒子 " + (p.foods.Count > 0));
            Food f = p.foods[0]; double x0 = f.X; Pump(4000, () => f.Landed); Log("落到底部 " + (f.Bottom == wa.Bottom) + (f.Special ? "（铜钱的，光晕多出一圈）" : "") + "，没被吃 " + !f.IsDisposed + "，落点 x " + (int)x0);
            int w0 = p.Width;
            for (int i = 0; i < 7; i++)
            {
                if (p.foods.Count == 0) p.DropFood();
                Food k = p.foods[0]; k.Held = true; k.X = p.Mouth.X - 500; if (p.TryEat(k)) Log("离得远也吃了");
                k.X = p.Mouth.X; k.Y = p.Mouth.Y; if (!p.TryEat(k)) Log("没吃到 " + i);
                if (i == 6) Snap(p, png); Pump(900, () => false);
            }
            Log(lines()); Log("胖 " + p.Fat + " 级，宽 " + w0 + " → " + p.Width);
            set.Drop = false; foreach (Food k in p.foods.ToArray()) k.Close(); p.HurryFood(); Pump(4000, () => p.foods.Count > 0); Log("关掉后到点也没再掉 " + (p.foods.Count == 0));
        }
        else if (part == "throw")
            foreach (Point v in new[] { new Point(-4000, -2500), new Point(9000, -6000), new Point(300, -3500) })
            {
                said.Clear(); int outside = 0; Stopwatch w = Stopwatch.StartNew(); p.Throw(v.X, v.Y);
                while (p.Flying && w.ElapsedMilliseconds < 9000) { Pump(15, () => false); if (!wa.Contains(p.Left + p.Width / 2, p.Top + p.Height / 2)) outside++; }
                Log("扔 " + v + "：撞 " + p.Hits + " 次，" + w.ElapsedMilliseconds + " ms 停下，落地 " + floor() + "，出界 " + outside + "：" + lines());
            }
        else if (part == "bye")
        {
            Log("开场：" + lines()); said.Clear();
            Stopwatch w = Stopwatch.StartNew(); p.SeeOff(); Pump(1500, () => false); Snap(p, png);
            Pump(9000, () => p.IsDisposed); Log("送走：" + lines() + "，" + w.ElapsedMilliseconds + " ms 后关闭 " + p.IsDisposed);
        }
        else if (part == "nuke")
        {
            Stopwatch pw = Stopwatch.StartNew(); p.Poke(); Pump(150, () => false); p.Poke(); Pump(900, () => false); Log("双击只说话：" + lines()); Pump(15000, () => p.ShiftNuke());
            Pump(3000, () => p.Sooty); Log("炸到了 " + p.Sooty); Form bm = Application.OpenForms.OfType<Boom>().First(); Pump(200, () => false); Snap(bm, png); Pump(350, () => false); Snap(bm, Path.Combine(dir, "nuke1.png")); Pump(300, () => false); Snap(p, Path.Combine(dir, "nuke1b.png")); Pump(1000, () => false); Log("爆炸 1.1 秒画了 " + ((Boom)bm).Frames + " 帧");
            Pump(2800, () => false); Snap(p, Path.Combine(dir, "nuke2.png")); Pump(6000, () => false); Log(lines() + "，回到地上 " + floor() + "，洗干净了 " + !p.Sooty);
        }
        else if (part == "slot")
            foreach (int kind in new[] { -1, 0, 1, 2, 4 })
            {
                bool win = kind >= 0; p.DropPrizes(); if (win) p.ForcePrize = kind;
                said.Clear(); p.AllIn(win); Pump(2600, () => false); Snap(p, Path.Combine(dir, win ? "slot_win.png" : "slot_lose.png"));
                int most = 0; List<int> curve = new List<int>(); Pump(9000, () => p.RainDone); if (win) for (int i = 0; i < 5; i++) { curve.Add(Application.OpenForms.OfType<Prop>().Count()); Pump(3000, () => false); } most = curve.Count == 0 ? 0 : curve[0];
                int left = Application.OpenForms.OfType<Prop>().Count(); if (win) Wide(p, Path.Combine(dir, "prize" + kind + ".png")); if (win) Pump(20000, () => !Application.OpenForms.OfType<Prop>().Any());
                Log((win ? "中奖 " + kind + "，掉的图案 " + p.PrizeKinds : "没中") + "：" + lines() + "，落完有 " + most + " 个，之后每 3 秒还剩 " + string.Join(" ", curve.Select(k => k.ToString()).ToArray()) + "，最后 " + left + "，都收掉了 " + (!Application.OpenForms.OfType<Prop>().Any() && p.slot == null));
            }
        else if (part == "flee")
        {
            for (int i = 0; i < 10; i++) p.Rub(1000 + i * 30);
            Log("只往一个方向滑不触发 " + !p.Fleeing);
            for (int i = 0; i < 10; i++) { p.Rub(1500 + i % 2 * 60); Pump(60, () => false); }
            Log("来回滑触发 " + p.Fleeing + "：" + lines()); Snap(p, png);
            Pump(14000, () => !p.Fleeing && !p.Flying && floor()); Log("跑完落回地上 " + floor() + "：" + lines());
        }
        else if (part == "auto")
        {
            Pump(5000, () => false); Log("平时不报时 " + (said.Count == 0));
            foreach (int h in new[] { 12, 18, 23 }) { p.Today = () => new DateTime(2026, 1, 1, h, 5, 0); said.Clear(); Pump(3000, () => said.Count > 0); p.voice.Stop(); Pump(700, () => false); Log(h + " 点：" + lines()); }
            for (int i = 0; i < 7; i++) { said.Clear(); p.Whim(i); Pump(i == 4 ? 12000 : 5500, () => false); Log("随机 " + i + "：" + lines()); }
            p.Free = () => false; p.Today = () => new DateTime(2026, 1, 1, 12, 5, 0); said.Clear(); p.voice.Stop(); Pump(2500, () => false); Log("全屏时不闹 " + (said.Count == 0));
        }
        else if (part == "hands")
        {
            Hand[] h = p.HandWindows; double mid = p.Left + p.Width / 2.0;
            Log("出场：" + lines().Replace("\n", " / ") + "；左右手离中线 " + (mid - h[0].Left - h[0].Width / 2.0) + " 和 " + (h[1].Left + h[1].Width / 2.0 - mid) + "，高度一样 " + (h[0].Top == h[1].Top));
            Wide(p, png); Pump(4000, () => p.HandWindows == null); Log("手收走了 " + (p.HandWindows == null)); p.Close();
            foreach (int x in new[] { wa.Left, wa.Right - 230 })
            {
                set.X = x; Pet e = new Pet(set); e.Free = () => true; e.Watch = false; e.Show(); Pump(900, () => false); h = e.HandWindows; mid = e.Left + e.Width / 2.0;
                Log("贴边 " + x + "：离中线 " + (mid - h[0].Left - h[0].Width / 2.0) + " 和 " + (h[1].Left + h[1].Width / 2.0 - mid)); Wide(e, Path.Combine(dir, x == wa.Left ? "hands_l.png" : "hands_r.png")); e.Close();
            }
        }
        else if (part == "stage")   // 弹琴和才艺的两个牌子
        {
            p.Hovering = true; Pump(3000, () => p.stage.Visible); Pump(200, () => false); Log("放上去冒牌子 " + p.stage.Visible + "，和它的头重叠 " + (p.stage.Left < p.Left + p.Width / 2)); Wide(p, Path.Combine(dir, "stage0.png"));
            Action hit = () => { SendMessage(p.stage.Handle, 0x201, (IntPtr)1, (IntPtr)((10 << 16) | 20)); SendMessage(p.stage.Handle, 0x202, IntPtr.Zero, (IntPtr)0); };
            hit(); Pump(400, () => false); Log("我来弹 → 琴出来 " + p.keys.Visible); Wide(p, Path.Combine(dir, "stage1.png")); Pump(4000, () => false); Log("四秒没弹还在 " + p.keys.Visible); p.Note(1, 2, true); Pump(200, () => false); Log("弹了 " + string.Join(" ", p.NoteLog.ToArray()));
            hit(); Pump(300, () => false); Log("再点收起 " + !p.keys.Visible); p.Hovering = false; Pump(3000, () => !p.stage.Visible); Log("移开收牌子 " + !p.stage.Visible);
        }
        else if (part == "book")   // 台词本和日记
        {
            string[] files = new Picker(Path.Combine(Program.Dir, "语音")).All.Select(k => Path.GetFileNameWithoutExtension(k)).ToArray(), hooks = Hooks;
            Log("台词 " + p.book.All.Count + " 段，看不懂的行 " + p.book.Bad.Count + "：" + string.Join(" / ", p.book.Bad.ToArray())); List<Seg> segs = p.book.All.SelectMany(k => k.Says).ToList();
            Log("没有的语音：" + string.Join(" / ", segs.Where(k => k.Say != null && !files.Contains(k.Say)).Select(k => k.Say).Distinct().ToArray()) + "；不认识的动作：" + string.Join(" ", segs.SelectMany(k => k.Acts).Where(k => !Pet.Known(k)).ToArray()));
            Log("原声太长的（超过 7 秒）：" + string.Join(" / ", segs.Where(k => k.Say != null && p.voice.FileOf(k.Say) != null).Select(k => k.Say).Distinct().Select(k => new { k, s = Decoder.Load(p.voice.FileOf(k)).Seconds }).Where(k => k.s > 7).OrderByDescending(k => k.s).Select(k => k.k + " " + k.s.ToString("0")).ToArray()));
            Log("没有的时候：" + string.Join(" ", p.book.All.Select(k => k.When).Distinct().Where(k => !hooks.Contains(k) && !p.table.When.ContainsKey(k)).ToArray()) + "；接不上的：" + string.Join(" ", p.book.All.Where(k => k.After != null && !files.Any(f => k.After.IsMatch(f))).Select(k => k.Raw).ToArray()));
            Log("没有的客人：" + string.Join(" ", p.book.All.SelectMany(k => k.If).Where(k => k[0] == "客人" && !p.table.Gods.Any(g => g.Name == k[1])).Select(k => k[1]).ToArray()) + "；没填上的空：" + string.Join(" ", segs.Where(k => k.Text != null).Select(k => p.Fill(k.Text)).Where(k => k.Contains("{")).ToArray()));
            string df = Path.Combine(dir, "diary.txt"); File.WriteAllText(df, "2025-12-30：点它 5\r\n2025-12-31：点它 41，没中 7\r\n", Encoding.UTF8); p.diary = new Diary(df) { Clock = () => p.Today() }; Log("昨天点了 " + p.diary.Yesterday("点它") + "，一共 " + p.diary.Total("点它"));
            Func<string> last = () => p.Told.Count == 0 ? "没有" : p.Told[p.Told.Count - 1]; Action poke = () => { p.Poke(); Pump(300, () => false); };
            poke(); Log("第一下 → " + last() + "　字幕「" + p.bubble.Words + "」"); Pump(12000, () => !p.Scripting); Log("第二句「" + p.bubble.Words + "」，墨镜 " + p.Tricking); Pump(700, () => false); Wide(p, Path.Combine(dir, "book0.png")); Pump(9000, () => !p.voice.Out.Playing && !p.Posing); Log("演完收起来 " + !p.Tricking);
            for (int i = 0; i < 8; i++) p.diary.Add("点它", p.Now); poke(); Log("第十下 → " + last()); poke(); Log("再点就打断 " + !p.Scripting); Pump(4000, () => p.Heat == 0);
            for (int i = 0; i < 88; i++) p.diary.Add("点它", p.Now); poke(); Log("第 " + p.diary.Today("点它") + " 下 → " + last()); Pump(9000, () => !p.Scripting); Pump(200, () => false); Log("接「" + p.bubble.Words + "」");
            Pump(6000, () => !p.voice.Out.Playing); for (int i = 0; i < 2; i++) { p.diary.Add("没中", p.Now); } p.Mark("没中", false); Log("连着没中 " + p.diary.Run("没中") + " → " + last()); p.diary.Add("中奖", p.Now); Log("中一次以后连着没中 " + p.diary.Run("没中"));
            Pump(12000, () => !p.Scripting && !p.voice.Out.Playing); p.Throw(1500, -1200); p.Mark("扔它", false); int n = 0; bool early = false; while (p.Flying && n++ < 200) { Pump(50, () => false); if (p.Told.Count > 0 && !p.Scripting && p.Flying) early = true; } Log("飞着的时候不插嘴 " + !early + "：" + last());
            p.diary.Save(); Diary d2 = new Diary(df) { Clock = () => p.Today() }; Log("存盘再读：今天点它 " + d2.Today("点它") + "，昨天 " + d2.Yesterday("点它") + "　" + File.ReadAllLines(df).Last()); Log("给 AI 看：" + p.diary.Tell(p.Now));
            AiReply r = new AiReply("【动作:白旗:投了 格式化硬盘】这桌面乱得，【停】【动作:变灰】我都没地方站【停】散会"); Log("AI 分拍：" + r.Text + "｜" + string.Join("｜", r.Rest.Select(k => k.Text + "（" + string.Join(" ", k.Acts) + "）").ToArray()) + "；动作 " + string.Join(" ", r.Acts.ToArray()) + "；记下的 " + r.Full);
        }
        else if (part == "skits" || part == "skits2")   // 闲着自己演的，一段一段过
        {
            p.diary.Add("点它", 0); p.diary.Add("没中", 0); Script[] all = p.book.All.Where(k => k.When == "闲着").ToArray(); int half = all.Length / 2, no = part == "skits" ? 0 : half; List<string> said2 = new List<string>();
            foreach (Script s in part == "skits" ? all.Take(half) : all.Skip(half))
            {
                said.Clear(); double t0 = p.Now; p.Tell(s, true); int f0 = p.TrickFrames; Pump(1500, () => false); Wide(p, Path.Combine(dir, "skit" + no + ".png")); Pump(20000, () => !p.Scripting); Pump(700, () => false); Wide(p, Path.Combine(dir, "skit" + no++ + "b.png"));
                Pump(8000, () => !p.voice.Out.Playing && !p.Posing && !p.Fetching); Log((p.Now - t0).ToString("0.0") + " 秒，画了 " + (p.TrickFrames - f0) + " 帧：" + lines() + "｜末句「" + p.bubble.Words + "」" + (p.Unsaid == "" ? "" : "　没说完：" + p.Unsaid)); p.Unsaid = ""; if (p.Asleep) p.Poke(); Pump(2500, () => !p.voice.Out.Playing);
            }
        }
        else if (part == "keys")
        {
            p.Arm(true); Log("接管到的键 " + p.Armed + " / 28"); List<string> ms = new List<string>();
            p.band.Ready(); Pump(600, () => false);
            for (int o = 0; o < 3; o++) for (int k = 0; k < 7; k++)
            {
                Stopwatch w = Stopwatch.StartNew(); SendMessage(p.Handle, 0x312, (IntPtr)(100 + o * 10 + k), IntPtr.Zero); ms.Add(w.Elapsed.TotalMilliseconds.ToString("0.0")); Pump(150, () => false);
                if (o == 1 && k == 2 || o == 2 && k == 6) Wide(p, Path.Combine(dir, "keys" + o + ".png"));
            }
            Log("弹出 " + string.Join(" ", p.NoteLog.ToArray())); Log("按下到交给声卡 ms " + string.Join(" ", ms.ToArray()));
            p.NoteLog.Clear(); foreach (int h in new[] { -1, 0, 1 }) { p.ForceHold = h; SendMessage(p.Handle, 0x312, (IntPtr)112, IntPtr.Zero); int at = ((int)((p.keys.Strip + 20) * 1.0) << 16) | (p.keys.Width / 2); SendMessage(p.keys.Handle, 0x201, (IntPtr)1, (IntPtr)at); SendMessage(p.keys.Handle, 0x202, IntPtr.Zero, (IntPtr)at); Pump(120, () => false); Wide(p, Path.Combine(dir, "keys_hold" + h + ".png")); } p.ForceHold = null; int n0 = p.NoteLog.Count; SendMessage(p.keys.Handle, 0x201, (IntPtr)1, (IntPtr)((4 << 16) | 60)); SendMessage(p.keys.Handle, 0x202, IntPtr.Zero, (IntPtr)0);
            Log("按住 9 / 不按 / 按住 0，键盘 3 和鼠标点中间：" + string.Join(" ", p.NoteLog.ToArray()) + "；点小字不出声 " + (p.NoteLog.Count == n0));
            foreach (int k in new[] { 0, 2, 4 }) p.Note(1, k, true); Log("和弦同时在响 " + p.band.Sounding); Pump(200, () => false); p.Note(1, 0, true); Log("接着弹只剩 " + p.band.Sounding);
            said.Clear(); Pump(5000, () => said.Count > 0); Log("弹完一曲：" + lines()); p.Arm(false); Log("放开后占着的键 " + p.Armed);
            Pump(9000, () => !p.voice.Out.Playing && !p.Posing); p.NoteLog.Clear(); for (int i = 0; i < 6; i++) { p.Whim(4); Pump(400, () => false); } Log("自己闹不再表演 " + (!p.Performing && p.Showing == 0 && p.NoteLog.Count == 0));
        }
        else if (part == "brain")
        {
            Log("看不懂的行 " + p.table.Bad.Count + "：" + string.Join(" / ", p.table.Bad.ToArray()));
            foreach (KeyValuePair<string, Regex> k in p.table.Topics) Log("分类 " + k.Key + " " + p.voice.Matching(k.Value).Length + " 条");
            Log("不认识的动作：" + string.Join(" ", p.table.When.Values.SelectMany(k => k.Acts).Concat(p.table.Say.SelectMany(k => k.Value)).Where(k => !Pet.Known(k)).ToArray()) + "；没有的分类：" + string.Join(" ", p.table.When.Values.Where(k => k.Topic != null && !p.table.Topics.ContainsKey(k.Topic)).Select(k => k.Topic).ToArray()));
            string[] all = new Picker(Path.Combine(Program.Dir, "语音")).All.Select(k => Path.GetFileNameWithoutExtension(k)).ToArray();
            Log("语音 " + all.Length + " 条，带动作的 " + all.Count(k => p.Sets(k) != null)); foreach (var g in all.GroupBy(k => string.Join("+", p.Sets(k) ?? new[] { "无" })).OrderByDescending(g => g.Count())) Log("  " + g.Key + " " + g.Count() + "：" + string.Join(" / ", g.Take(4).ToArray()));
            foreach (string k in new[] { "AfterFX\nAdobe After Effects", "chrome\n大家好啊_哔哩哔哩_bilibili", "League of Legends\n", "explorer\n下载", "QQ\n" }) Log("认程序 " + k.Replace("\n", " · ") + " → " + Senses.Which(p.table, k));
            foreach (string s in new[] { "1155665-4433221-", "3~(2)2-", "1'5,0" }) Log("谱 " + s + " → " + string.Join(" ", Table.Tune(s).Select(k => k[0] + ":" + (k[1] + 1) + "x" + k[2]).ToArray()));
            double x0 = p.Left; p.Hunger = 90; set.Drop = true; p.DropFood(); set.Drop = false; Pump(20000, () => p.Fetching); Log("饿了自己去捡 " + p.Fetching);
            Pump(25000, () => !p.Fetching); Log("吃了 " + p.Fullness + " 个，饿 90 → " + p.Hunger.ToString("0") + "，走回原位 " + (Math.Abs(p.Left - x0) < 3) + "：" + lines());
            Pump(6000, () => !p.voice.Out.Playing);
        }
        else if (part == "hover")   // 不动鼠标：把道理放到鼠标底下
        {
            p.Close(); Point c = Cursor.Position; set.X = Math.Max(wa.Left - 130, Math.Min(wa.Right - 160, c.X - 110)); set.Y = Math.Max(wa.Top - 130, c.Y - 150); Pet h = new Pet(set); h.Free = () => true; h.Watch = false; h.Show(); Pump(1200, () => h.Armed > 0); if (h.Armed == 0) Log(h.Under(c)); Point c1 = Cursor.Position; if (c1 != c) Log("鼠标自己动了 " + (c1.X - c.X) + "," + (c1.Y - c.Y));
            Log("鼠标放上去接管的键 " + h.Armed); h.Hide(); Pump(700, () => h.Armed == 0); Log("离开后占着的键 " + h.Armed); h.Close();
            foreach (string e in new[] { "盯着它看", "打开剪辑", "你走开了", "你回来了" })
            {
                set.X = wa.Left + 900; set.Y = wa.Bottom - 275; Pet q = new Pet(set) { Free = () => true, Watch = false }; q.Show(); string line = "";
                Action<Clip> o2 = q.voice.Said; q.voice.Said = delegate(Clip k) { line = Voice.Words(k.File); o2(k); };
                q.Happen(e); Pump(2500, () => q.Reacted.Count > 0); q.Happen(e); Pump(300, () => false); Log(e + " → " + string.Join(" ", q.Reacted.ToArray()) + "：" + line + "，睡着 " + q.Asleep + "，在做动作 " + (q.Posing || q.HandWindows != null)); q.Close();
            }
            string f = Path.Combine(dir, "table_test.ini"); File.WriteAllText(f, "[说到]\n冰 = 抖\n乱写一行\n( = 跳"); Table tb = new Table(f); int n0 = tb.Say.Count, bad = tb.Bad.Count;
            Pump(50, () => false); File.WriteAllText(f, "[说到]\n冰 = 抖\n火 = 跳"); tb.Refresh(10); Log("改表 " + n0 + " 条（坏 " + bad + " 行跳过）→ 自动重读后 " + tb.Say.Count + " 条");
        }
        else if (part == "acts")
        {
            foreach (string a in Pet.Poses) { p.Act(a, true); Pump(a == "变灰" || a == "古神附体" || a == "倒下" || a == "冻住" ? 1300 : a == "跳" ? 230 : a == "转圈" ? 400 : 550, () => false); Wide(p, Path.Combine(dir, "act_" + a + ".png")); Pump(5000, () => !p.Posing); }
            Pump(100, () => false); Log("动作做完回到原位 " + floor()); p.Act("睡觉", true); Pump(900, () => false); Log("睡着 " + p.Asleep); Wide(p, Path.Combine(dir, "act_睡觉.png")); p.Poke(); Log("点一下就醒 " + !p.Asleep);
        }
        else if (part == "guest")   // 每个古神的画面和声音都读一遍，再看哪句话召谁
        {
            Log("看不懂的行 " + p.table.Bad.Count + "：" + string.Join(" / ", p.table.Bad.ToArray()) + "；古神 " + p.table.Gods.Count + " 个，会变的 " + p.table.Shapes.Length); int silent = 0;
            foreach (string f in Directory.GetFiles(Path.Combine(Program.Dir, "古神"), "*.pet"))
            {
                string n = Path.GetFileNameWithoutExtension(f); Reel a = new Reel(f); Stopwatch w = Stopwatch.StartNew(); Pix b = new Pix(a.W, a.H); for (int i = 0; i < a.Count; i++) a.Decode(i, b); if (!File.Exists(Path.Combine(Program.Dir, "压缩图", n + ".轻.px"))) Log(n + " 没有轻量图");
                double each = w.Elapsed.TotalMilliseconds / a.Count; var l = Creature.Line(n); if (l == null) { silent++; Log(n + " 没有声音文件"); } else if (l.Result.Error != null) Log(n + " 声音坏 " + l.Result.Error);
                if (each > 9) Log(n + " 每帧 " + each.ToString("0.0") + " ms"); if (!p.table.Gods.Any(g => g.Name == n)) Log(n + " 不在 [古神] 表里");
            }
            foreach (var g in new Picker(Path.Combine(Program.Dir, "语音")).All.Select(k => Path.GetFileNameWithoutExtension(k)).GroupBy(k => string.Join("+", p.table.Gods.Where(q => q.Words != null && q.Words.IsMatch(k)).Select(q => q.Name).ToArray())).OrderByDescending(g => g.Count())) Log((g.Key == "" ? "不召唤" : g.Key) + " " + g.Count() + "：" + string.Join(" / ", g.Take(3).Select(k => k.Length > 14 ? k.Substring(0, 14) : k).ToArray()));
        }
        else if (part == "ways")   // 每种来法一个
            foreach (string n in (Environment.GetEnvironmentVariable("PET_GODS") ?? "哈比虾 b三狼 鸥 猿神 克苏鲁之眼 虫∽刺").Split(' '))
            {
                said.Clear(); Stopwatch w = Stopwatch.StartNew(); bool ok = false; Pump(60000, () => ok = p.Summon(n)); bool twice = p.Summon("炫狗"); Pump(700, () => false); Wide(p, Path.Combine(dir, "way_" + n + "_0.png")); Pump(9000, () => p.Visit == 2); Pump(600, () => false); Wide(p, Path.Combine(dir, "way_" + n + "_1.png"));
                if (n == "鸥" || Environment.GetEnvironmentVariable("PET_GODS") != null) { for (int i = 0; i < 4; i++) { p.PokeGuest(); Pump(300, () => false); } Log("点四下 → 弹飞 " + (p.Visit == 5)); Wide(p, Path.Combine(dir, "way_" + n + "_2.png")); }
                Pump(50000, () => p.Visit < 0); if (p.Visit >= 0) { Log(n + " 五十秒了还在，正在 " + p.Doing6); Pump(90000, () => p.Visit < 0); } Log(n + " 来了 " + ok + "，同时再叫一个 " + twice + "，道理回 " + lines() + "，共 " + (w.ElapsedMilliseconds / 1000.0).ToString("0.0") + " 秒，走了 " + (p.Visit < 0) + "，窗口剩 " + Application.OpenForms.OfType<Creature>().Count());
            }
        else if (part == "turn")
        {
            int w0 = p.Width; double mid = p.Left + p.Width / 2.0;
            foreach (string n in new[] { "鱼大嘴", "说的道理海豹", "说的道梨" }) { said.Clear(); p.Act("变身:" + n, true); Pump(3000, () => p.Shape != null); Pump(900, () => false); Log("变成 " + p.Shape + "，" + p.Width + "x" + p.Height + "，中线差 " + (p.Left + p.Width / 2.0 - mid) + "，在地上 " + floor()); Wide(p, Path.Combine(dir, "turn_" + n + ".png")); Pump(24000, () => p.Shape == null); Pump(1000, () => false); Log("变回来 " + (p.Shape == null && p.Width == w0) + "：" + lines()); }
        }
        else if (part == "steal")
        {
            p.Stale = 1; p.CalmUntil = 0;   // 刚启动的一分半本来不来贼
            for (int round = 0; round < 3; round++)
            {
                said.Clear(); foreach (Food k in p.foods.ToArray()) k.Close(); p.Hunger = 0; p.DropFood(); Pump(5000, () => p.foods[0].Landed); if (round > 0) Pump(60000, () => { p.Steal(); return p.BatPhase >= 0; });
                Pump(round == 0 ? 62000 : 16000, () => p.BatPhase == 1); Pump(350, () => false); Food f = p.foods[0]; Log("第 " + round + " 次叼走了 " + (p.BatPhase == 1 && f.Taken) + "，道理：" + lines()); if (round == 0) Wide(f, Path.Combine(dir, "steal.png"));
                if (round == 1) { p.BatHit(); Pump(3000, () => f.Landed); Log("点它 → 掉回来 " + (f.Landed && !f.IsDisposed && !f.Taken)); }
                if (round == 2) { SendMessage(f.Handle, 0x201, (IntPtr)1, (IntPtr)0x200020); Pump(60, () => false); Log("抢回来 " + (!f.Taken && p.BatPhase == 2)); SendMessage(f.Handle, 0x202, IntPtr.Zero, (IntPtr)0x200020); }
                Pump(12000, () => p.BatPhase < 0); Log("脯蝠走了 " + (p.BatPhase < 0) + "，剩 " + p.foods.Count + " 个：" + lines()); Pump(9000, () => !p.voice.Out.Playing && !p.Posing && p.Heat == 0);
            }
        }
        else if (part == "bug")
        {
            p.Mosquito(); Pump(2500, () => false); Wide(p, Path.Combine(dir, "bug0.png")); Pump(9000, () => p.Bites > 0); Log("叮了 " + p.Bites + " 口：" + lines()); p.Swat(0); Pump(300, () => false); Wide(p, Path.Combine(dir, "bug1.png")); Pump(4000, () => p.BugPhase < 0); Log("点死了 " + (p.BugPhase < 0) + "：" + lines()); Pump(4000, () => !p.voice.Out.Playing);
            said.Clear(); p.Mosquito(); Pump(30000, () => p.Racket); Log("叮 " + p.Bites + " 口后掏拍子 " + p.Racket + "：" + lines()); Pump(800, () => false); Wide(p, Path.Combine(dir, "bug2.png")); Pump(5000, () => p.BugPhase == 3); Pump(60, () => false); Wide(p, Path.Combine(dir, "bug3.png")); Pump(6000, () => p.BugPhase < 0 && !p.Racket); Log("拍死收工 " + (p.BugPhase < 0 && !p.Racket) + "，窗口剩 " + Application.OpenForms.OfType<Creature>().Count());
        }
        else if (part == "ai")   // 对着本机的假接口（端口在环境变量 PET_AI_PORT），不联网
        {
            string root = "http://127.0.0.1:" + Environment.GetEnvironmentVariable("PET_AI_PORT"), f = Path.Combine(dir, "ai_test.ini"); File.Delete(f);
            Func<string, string, string, AiPick> pick = (site, url, key) => new AiPick { Site = site, Url = url, Model = site == "Claude" ? "claude-opus-5-5" : "a-model", Key = key };
            AiConfig c = new AiConfig(f); c.Save(pick("DeepSeek", root + "/v1", "test-key-123")); c.Save(pick("Claude", root + "/anthropic/v1/", "test-key-456")); AiConfig c2 = new AiConfig(f);
            Log("存盘再读 " + (c2.Now == "Claude" && c2.Get("DeepSeek").Key == "test-key-123" && c2.Current.Key == "test-key-456") + "，文件里看不到 key " + !File.ReadAllText(f).Contains("test-key"));
            Log("模型列表 " + string.Join(" ", AiClient.Models(c2.Get("DeepSeek")))); Log("Claude：" + AiClient.Ask(c2.Current, "人设", new[] { "你好" }).Text);
            foreach (AiPick k in new[] { pick("DeepSeek", root + "/v1", "bad-key"), pick("DeepSeek", root + "/html", "k"), pick("DeepSeek", "http://127.0.0.1:1/v1", "k"), pick("DeepSeek", "http://example.com/v1", "k"), pick("DeepSeek", "乱写", "k"), pick("Claude", root + "/v1", "k") })
                try { Log("不该成功：" + AiClient.Ask(k, "x", new[] { "拒绝" }).Text); } catch (AiError e) { Log("报错 → " + e.Message.Replace("\n", " / ")); }
            p.ai = c2; c2.Save(c2.Get("DeepSeek")); said.Clear(); p.Ask("锐评一下：我的投稿标题"); Pump(400, () => false); Log("在想 " + p.Thinking + "：" + p.bubble.Words); Pump(6000, () => p.bubble.Words == p.LastAnswer); Pump(200, () => false); Wide(p, png); Log("先说 " + lines() + " → 锐评：" + p.LastAnswer); Pump(9000, () => p.Visit == 2); Log("锐评里提到的古神来了 " + p.Guest);
            p.Ask("再来"); Pump(9000, () => !p.Thinking); p.ai = new AiConfig(f); p.ai.Save(pick("DeepSeek", root + "/v1", "bad-key")); Pump(8000, () => p.Visit < 0); p.Ask("x"); Pump(3000, () => !p.Thinking); Log("key 错了对话框写：" + p.bubble.Words.Replace("\n", " / "));
            Pump(9000, () => p.bubble.Words == "" || !p.voice.Out.Playing); p.ai.Save(pick("DeepSeek", root + "/v1", "test-key-123")); foreach (string s0 in new[] { "锐评我的投稿标题", "写一篇卡拉苏向夜奔去的瑞平", "帮我想三个标题", "来个漫才", "这歌怎么样", "改短点" }) Log("「" + s0 + "」要成稿 " + Skill.Wants(s0, false) + "，刚写过时 " + Skill.Wants(s0, true)); string lp = Skill.Long("写一篇卡拉苏的瑞平");
            Log("技能装上 " + Skill.Ready + "，一句话的写法 " + Skill.Short("").Length + " 字，聊到歌 " + Skill.Short("这歌怎么样").Length + " 字，成稿的写法 " + lp.Length + " 字，带了卡拉苏那节 " + lp.Contains("space.bilibili.com/7761588") + "，没带别人的 " + !lp.Contains("space.bilibili.com/2088874781") + "，翻文件那节去掉了 " + !lp.Contains("## 按稿件取材料") + "，人设还在 " + (lp.Contains("不骂主人的家人") && Skill.Short("").Contains("写出那股戏谑劲"))); string l2 = Skill.Long("帮我想三个标题"); Log("新词库：评论用词 " + lp.Contains("先学动词，再学名词") + "，采样词库 " + lp.Contains("按声音找素材") + "，听感词 " + lp.Contains("三次改写") + "，标题不带听感词 " + !l2.Contains("三次改写") + "，一句话带楼里说法 " + Skill.Short("").Contains("怎么说才像在楼里") + "，没让它翻文件 " + !(lp + Skill.Short("歌")).Contains("](references/") + "，评论用词里没网址 " + (lp.Contains("|《国玉的战争》 欧透本人") && !lp.Contains("[《国玉的战争》]")));
            p.Ask("写一篇瑞平，评我刚剪的这条", null, true); Log("等的时候写：" + p.bubble.Words); Pump(9000, () => p.Sheet != null); Pump(1500, () => false); Log("稿子窗口 " + (p.Sheet != null) + "，" + (p.Sheet == null ? "" : p.Sheet.Box.Text.Length + " 字，没被截断 " + p.Sheet.Box.Text.Contains("它还在嘟") + "，星号去掉了 " + !p.Sheet.Box.Text.Contains("*")) + "；道理说「" + p.bubble.Words + "」"); if (p.Sheet != null) { Wide(p, Path.Combine(dir, "ai_paper0.png")); using (Bitmap b = new Bitmap(p.Sheet.Width, p.Sheet.Height)) { p.Sheet.DrawToBitmap(b, new Rectangle(Point.Empty, p.Sheet.Size)); b.Save(Path.Combine(dir, "ai_paper.png")); } p.Sheet.Close(); }
            DataObject o = new DataObject(); o.SetText("一段字"); Log("拖文字 → " + Pet.Dropped(o)); string txt = Path.Combine(dir, "拖进来.txt"); File.WriteAllText(txt, "文件里的话", Encoding.UTF8); o = new DataObject(DataFormats.FileDrop, new[] { txt }); Log("拖文件 → " + Pet.Dropped(o).Replace("\n", " / ")); Log("拖别的 → " + (Pet.Dropped(new DataObject("别的", 1)) ?? "不收"));
            SendMessage(p.Handle, 0x207, (IntPtr)16, (IntPtr)0x200020); Pump(500, () => false); Wide(p, Path.Combine(dir, "ai_ask.png")); Log("中键弹出提问框 " + Application.OpenForms.OfType<AskBox>().Any()); foreach (AskBox b in Application.OpenForms.OfType<AskBox>().ToArray()) b.Close();
            using (AiForm g = new AiForm(new AiConfig(f))) { g.Show(); Pump(500, () => false); using (Bitmap b = new Bitmap(g.Width, g.Height)) { g.DrawToBitmap(b, new Rectangle(Point.Empty, g.Size)); b.Save(Path.Combine(dir, "ai_form.png")); } }
        }
        else if (part == "hold")   // 长按：轮椅冲到头触发锐评（假接口）
        {
            string f = Path.Combine(dir, "hold.ini"); p.ai = new AiConfig(f); p.ai.Save(new AiPick { Site = "DeepSeek", Url = "http://127.0.0.1:" + Environment.GetEnvironmentVariable("PET_AI_PORT") + "/v1", Model = "a-model", Key = "k" }); IntPtr at = (IntPtr)(p.Width / 2 | p.Height / 2 << 16);
            SendMessage(p.Handle, 0x201, (IntPtr)1, at); Pump(900, () => false); double half = p.HoldP; Wide(p, png); SendMessage(p.Handle, 0x202, IntPtr.Zero, at); Pump(600, () => p.HoldP < 0); Log("按到一半 " + half.ToString("0.00") + " 松手，条收了 " + (p.HoldP < 0) + "，没触发 " + !p.Thinking);
            Pump(4000, () => !p.voice.Out.Playing); SendMessage(p.Handle, 0x201, (IntPtr)1, at); Pump(1400, () => false); Wide(p, Path.Combine(dir, "hold1.png")); Stopwatch w = Stopwatch.StartNew(); Pump(1500, () => p.Thinking); Log("按满触发锐评 " + p.Thinking + "，转盘没开 " + (p.slot == null) + "；" + p.Press + "：" + lines()); SendMessage(p.Handle, 0x202, IntPtr.Zero, at); Log("问的是：" + p.LastAsk); Pump(8000, () => p.LastAnswer != null); Log("锐评：" + p.LastAnswer);
        }
        else if (part == "ai2")   // 记号、记忆、看图、怄气、自己开口、和古神拌嘴（假接口）
        {
            string root = "http://127.0.0.1:" + Environment.GetEnvironmentVariable("PET_AI_PORT") + "/v1", f = Path.Combine(dir, "ai2.ini"); File.Delete(f); Func<string, AiPick> pick = m => new AiPick { Site = "DeepSeek", Url = root, Model = m, Key = "k" };
            p.ai = new AiConfig(f); p.ai.Save(pick("a-model")); Action<string, List<byte[]>, bool> ask = (s, im, typed) => { AiReply was = p.LastReply; p.Ask(s, im, typed); Pump(9000, () => p.LastReply != was); };
            p.diary.Add("扔它", p.Now); ask("记号测试", null, true); AiReply r = p.LastReply; Log("提示词里有日记 " + p.LastSystem.Contains("主人把你扔出去 1 次") + "，教了分拍 " + p.LastSystem.Contains("【停】") + "；后一拍 " + string.Join(" ", r.Rest.Select(k => k.Text + "／" + string.Join(" ", k.Acts)).ToArray())); Log("动作 " + string.Join(" ", r.Acts.ToArray()) + "（格式化硬盘被挡掉）　召唤 " + r.Call + "　心情 " + r.Mood + "　原声 " + r.Clip + "　要说的「" + r.Text + "」"); Pump(9000, () => p.bubble.Words == r.Text); Pump(300, () => false); Wide(p, png); Log("先放原声 " + lines() + "，古神来了 " + p.Guest); Pump(12000, () => !p.Scripting); Pump(300, () => false); Wide(p, Path.Combine(dir, "beat2.png")); Log("后一拍说了「" + p.bubble.Words + "」，盖章 " + p.Tricking); Log("记住了：" + string.Join(" / ", Disk.Read(Pet.MemoPath)));
            Pump(30000, () => p.Visit < 0 && !p.Scared); ask("记号测试，这次是拖进来的", null, false); Log("拖进来的东西不许写记忆：" + Disk.Read(Pet.MemoPath).Length + " 条"); ask("再问一句", null, true); Log("下一问带着记忆 " + p.LastSystem.Contains("主人叫阿强") + "，带着处境 " + p.LastSystem.Contains("韭菜盒子") + "，提示词 " + p.LastSystem.Length + " 字");
            string pic = Path.Combine(dir, "大图.png"); using (Bitmap b = new Bitmap(3000, 1500)) { using (Graphics g = Graphics.FromImage(b)) g.Clear(Color.Orange); b.Save(pic); } string bad = Path.Combine(dir, "坏图.png"); File.WriteAllText(bad, "不是图"); DataObject o = new DataObject(DataFormats.FileDrop, new[] { pic, bad }); List<byte[]> im2 = Pet.Pictures(o); using (Image i = Image.FromStream(new MemoryStream(im2[0]))) Log("拖图：收 " + im2.Count + " 张，缩到 " + i.Width + "x" + i.Height + "，" + im2[0].Length / 1024 + " KB；坏图跳过");
            Pump(30000, () => p.Visit < 0 && !p.Scared); ask("评这张图", im2, false); Log("能看图的：" + p.LastReply.Text + "，Blind " + p.LastReply.Blind); p.ai.Save(pick("blind")); ask("评这张图", im2, false); Log("看不了图的：" + p.LastReply.Text + "，Blind " + p.LastReply.Blind); Pump(6000, () => p.bubble.Words.Contains("看不了图")); Log("气泡「" + p.bubble.Words.Replace("\n", " / ") + "」");
            Pump(25000, () => p.Visit < 0 && !p.Scared && !p.voice.Out.Playing && !p.Posing); p.ai.Self = true; p.ai.Save(pick("a-model")); Log("开关存盘 " + new AiConfig(f).Self + new AiConfig(f).Tell); p.Fate = null; Log("来串门 " + p.Summon("炫狗")); Pump(12000, () => p.Visit == 9); Pump(9000, () => p.TalkWords.Contains("我是你爹")); Wide(p, Path.Combine(dir, "ai2_skit.png")); Log("拌嘴 " + p.Skits + " 段，走向 " + p.Fate + "，它说「" + p.TalkWords + "」"); Pump(12000, () => p.bubble.Words.Contains("只差一步")); Log("道理回「" + p.bubble.Words + "」"); Pump(40000, () => p.Visit < 0 && !p.Scared); Log("演完走了 " + (p.Visit < 0));
            AiReply w0 = p.LastReply; bool went = false; for (int i = 0; i < 12 && !went; i++) went = p.AiWhim(); Pump(6000, () => p.LastReply != w0); Pump(4000, () => p.bubble.Words == p.LastAnswer); Log("自己找话说 " + went + "「" + p.bubble.Words + "」，问法：" + p.LastAsk + "；没往记忆里写 " + (Disk.Read(Pet.MemoPath).Length == 1) + "；十分钟内不再开口 " + !Enumerable.Range(0, 20).Any(i => p.AiWhim()));
        }
        else if (part == "alarm")
        {
            string f = Path.Combine(dir, "alarm_test.ini"); File.Delete(f); Settings s1 = new Settings(f) { Every = 20 }; DateTime now = new DateTime(2026, 1, 1, 15, 0, 0); s1.Alarms.Add(now.AddMinutes(5)); s1.Alarms.Add(now.AddHours(-2)); s1.Save(); Settings s2 = new Settings(f); Log("存盘再读：间隔 " + s2.Every + " 分钟，闹铃 " + string.Join(" ", s2.Alarms.Select(a => a.ToString("MM-dd HH:mm")).ToArray()));
            Log("14:59 设 15:00 → " + AlarmForm.At(now.AddMinutes(-1), 15, 0).ToString("dd HH:mm") + "；15:00 设 15:00 → " + AlarmForm.At(now, 15, 0).ToString("dd HH:mm"));
            Rectangle one = new Rectangle(wa.Left + 60, wa.Top + 60, 640, 360), two = new Rectangle(wa.Left + 740, wa.Top + 60, 320, 180); p.ScareOn = new[] { one, two }; p.SetAlarm(now.AddMinutes(3)); Pump(1200, () => false); Log("没到点不响 " + !p.Scaring); p.Today = () => now.AddMinutes(3); Pump(1500, () => p.Scaring); Log("到点响 " + p.Scaring + "，窗口 " + p.Scares.Length + " 个，闹铃用掉了 " + (set.Alarms.Count == 0));
            for (int i = 0; i < 4; i++) { Pump(i == 0 ? 60 : 220, () => false); using (Bitmap b = new Bitmap(one.Width, one.Height)) { using (Graphics g = Graphics.FromImage(b)) g.CopyFromScreen(one.Location, Point.Empty, one.Size); b.Save(Path.Combine(dir, "alarm" + i + ".png")); } }
            Pump(2300, () => false); SendMessage(p.Scares[1].Handle, 0x201, (IntPtr)1, (IntPtr)0x200020); Pump(300, () => !p.Scaring); Log("点第二个屏幕也全关 " + !p.Scaring + "，气泡「" + p.bubble.Words + "」");
            using (Bitmap face = new Bitmap(Path.Combine(Program.Dir, "跳脸.png"))) using (Scare big = new Scare(new Rectangle(0, 0, Screen.PrimaryScreen.Bounds.Width, Screen.PrimaryScreen.Bounds.Height), face, "15:03 到了！点它一下关掉", null)) { IntPtr h0 = big.Handle; Stopwatch w = Stopwatch.StartNew(); for (int n = 0; n < 12; n++) big.Paint(1 + n * .01); double full = w.ElapsedMilliseconds / 12.0; w.Restart(); for (int n = 0; n < 60; n++) big.Paint(1); Log("整屏 " + big.Width + "x" + big.Height + " 放大时一帧 " + full.ToString("0.0") + " ms，抖的时候一帧 " + (w.ElapsedMilliseconds / 60.0).ToString("0.0") + " ms"); }
        }
        else if (part == "menu")
        {
            Form cu = Application.OpenForms.OfType<Cube>().First(); Action<Form, int, Point> tap = (f, m, at) => { IntPtr l = (IntPtr)(at.Y << 16 | at.X); PostMessage(f.Handle, m, (IntPtr)1, l); PostMessage(f.Handle, m + 1, IntPtr.Zero, l); Pump(350, () => false); };
            p.ShowMenu(); Pump(400, () => false); Board b = p.Menu; Log("牌子开了 " + p.MenuOpen + p.ShutWhy + " " + b.Bounds + "，边长 " + b.Side + "，道理高 " + p.BaseHeight + "，是它的 " + (b.Side / (double)p.BaseHeight).ToString("0.00") + " 倍，盖住道理 " + b.Bounds.IntersectsWith(new Rectangle(p.Left + p.Width / 4, p.Top, p.Width / 2, p.Height)));
            foreach (string n in b.Pages) { b.GoTo(n); Pump(150, () => false); Pump(6000, () => b.Stocked); Pump(120, () => false); b.Picture.Save(Path.Combine(dir, "board_" + n + ".png")); Log((b.Shown.Length > 9 ? "超出一页！" : "  ") + n + "：" + string.Join(" ", b.Shown.Select(k => k.Name + (k.On == null ? "" : k.On() ? "√" : "×")).ToArray())); } b.Page = 0; Pump(200, () => false); Wide(p, png);
            p.DropFood(); p.Summon("炫狗"); Pump(900, () => false); p.bubble.Say("测试", p.Seconds, 1, false); Pump(600, () => false); Log("掉盒子、来古神以后还开着 " + p.MenuOpen);
            tap(b, 0x201, b.Spot(3)); Log("点左边第四格 → " + b.PageName); tap(b, 0x201, b.Spot(5)); bool was = p.Greeting; tap(b, 0x201, b.Spot(103)); Log("点「进出场」开关 " + was + " → " + p.Greeting + "，还开着 " + p.MenuOpen); tap(b, 0x201, b.Spot(103)); tap(b, 0x201, b.Spot(0)); int v0 = p.Volume; tap(b, 0x201, b.Spot(200)); Log("点音量杆中间 " + v0 + " → " + p.Volume); p.Volume = v0;
            tap(b, 0x201, b.Spot(3)); tap(b, 0x201, b.Spot(100)); string at0 = b.PageName; tap(b, 0x201, b.Spot(100)); Log("陪你 → " + at0 + "，点五分钟以后有 " + b.Shown.Length + " 格（应 7）"); tap(b, 0x201, b.Spot(106)); Log("点掉取消以后 " + b.Shown.Length + " 格（应 6）");
            p.ClickedAt(new Point(b.Left + 30, b.Top + 9), b.Handle); Log("点牌子里面不关 " + p.MenuOpen); p.ClickedAt(new Point(b.Left - 40, b.Top + 9), IntPtr.Zero); Log("点外面关了 " + !p.MenuOpen);
            for (int n = 0; n < 4; n++) { tap(cu, 0x201, new Point(20, 20)); Log("点轮椅第 " + (n + 1) + " 下，开着 " + p.MenuOpen); } if (p.MenuOpen) tap(cu, 0x201, new Point(20, 20)); tap(p, 0x204, new Point(p.Width / 2, p.Height / 2)); Log("右键点道理，开着 " + p.MenuOpen);
        }
        else if (part.StartsWith("chase"))   // 急眼了追：四种结局
        {
            string[] who = part == "chase3" ? new[] { "粘人", "暴躁", "胆小", "贪吃", "稳重", "神经" }.Select(k => p.table.Gods.Where(g => Pet.TemperOf(g) == k).Last().Name).ToArray() : part == "chase" ? new[] { "炫狗", "哈比虾" } : new[] { "b三狼", "克苏鲁之眼" }; int shot = 0;
            for (int i = 0; i < who.Length; i++)
            {
                said.Clear(); double x0 = p.Left + p.Width / 2.0; Stopwatch w = Stopwatch.StartNew(); int outside = 0, stuck = 0, all = 0; double close = 1e9; p.Summon(who[i], true); Pump(9000, () => p.Visit == 6); Log(who[i] + " 追起来了 " + (p.Visit == 6) + "（" + (w.ElapsedMilliseconds / 1000.0).ToString("0.0") + " 秒）"); w.Restart(); double lo = 1e9, hi = -1e9;
                Pump(i == 0 || part == "chase3" ? 7000 : 1500, () => { double x = p.Left + p.Width / 2.0; lo = Math.Min(lo, x); hi = Math.Max(hi, x); if (x < wa.Left || x > wa.Right || p.Bottom > wa.Bottom + 3) outside++; if (p.Visit == 6) { all++; if (p.Gap < 0) stuck++; close = Math.Min(close, p.Gap); if (all % 14 == 1 && shot < 24) Wide(p, Path.Combine(dir, part + "_f" + (shot++).ToString("00") + ".png")); } return p.Visit != 6; }); Log("追了 " + (w.ElapsedMilliseconds / 1000.0).ToString("0.0") + " 秒，贴着的时间 " + (100.0 * stuck / Math.Max(1, all)).ToString("0") + "%，从头上跳过 " + p.Leaps + " 次"); Wide(p, Path.Combine(dir, part + i + ".png"));
                if (part == "chase" && i == 1) { p.PokeGuest(); Pump(100, () => false); Log("点它 → 赶走 " + (p.Visit == 5)); }
                else if (part == "chase2" && i == 1) { p.ForceThanks = 1; p.DropFood(); Food f = p.foods[p.foods.Count - 1]; f.Held = true; f.X = p.GuestWindow.Left + p.GuestWindow.Width / 2; f.Y = p.GuestWindow.Top + p.GuestWindow.Height / 2; f.Fall(0, 0, 9999, 0); Log("喂它 → 哄好 " + p.TryEat(f) + "，接着 " + p.Visit + " 气泡「" + p.TalkWords + "」"); }
                Pump(22000, () => p.Visit < 0 && !p.Scared); Log("跑了 " + (hi - lo).ToString("0") + " 像素宽，出界 " + outside + "，撞上 " + p.Bumps + " 次，喊：" + lines()); Log("古神走了 " + (p.Visit < 0) + "，回到原位差 " + (p.Left + p.Width / 2.0 - x0).ToString("0") + "，落地 " + floor() + "，一共 " + (w.ElapsedMilliseconds / 1000.0).ToString("0.0") + " 秒"); Pump(3000, () => !p.voice.Out.Playing);
            }
        }
        else if (part == "doors" || part == "doors2")   // 每种来法拍四张
        {
            string[] ks = { "走", "滚", "冲过头", "探头", "砸", "弹", "背后", "冒", "飞", "飘", "传送", "荡", "绕圈", "游" }; ks = part == "doors" ? ks.Take(7).ToArray() : ks.Skip(7).ToArray(); string[] by = { "哈比虾", "哈比虾", "b三狼", "b三狼", "哈比虾", "鸥", "猿神", "猿神", "鸥", "克苏鲁之眼", "鸥", "鸥", "克苏鲁之眼", "虫∽刺" };
            for (int i = 0; i < ks.Length; i++)
            {
                p.Summon(by[Array.IndexOf(ks, ks[i]) + (part == "doors" ? 0 : 7)]); p.How = ks[i]; int n = 0; Stopwatch w = Stopwatch.StartNew(); foreach (int ms in new[] { 350, 800, 1300, 2700 }) { Pump((int)(ms - w.ElapsedMilliseconds), () => false); Wide(p, Path.Combine(dir, "door_" + ks[i] + "_" + n++ + ".png")); }
                Creature g0 = p.GuestWindow; bool stand = p.Visit > 0; p.PokeGuest(); Pump(20, () => false); if (g0 != null) SendMessage(g0.Handle, 0x204, (IntPtr)2, (IntPtr)0x200020); Pump(7000, () => p.Visit < 0); Log(ks[i] + " 站住了 " + stand + "，走了 " + (p.Visit < 0) + "，怎么走 " + p.How);
            }
        }
        else if (part.StartsWith("plan"))
        {
            string[] ks = { "逛", "跳舞", "绕", "瞌睡", "跟着鼠标", "瞬移", "躲猫猫", "撞一下", "送礼", "捡吃的" }; ks = part == "plan" ? ks.Take(5).ToArray() : ks.Skip(5).ToArray(); p.Preset = "聊过";
            foreach (string k in ks)
            {
                said.Clear(); p.Did.Clear(); foreach (Food q in p.foods.ToArray()) q.Close(); if (k == "捡吃的") { set.Drop = true; p.DropFood(); Pump(5000, () => p.foods[0].Landed); set.Drop = false; }
                p.Fate = null; p.Summon(k == "瞬移" || k == "绕" ? "鸥" : "炫狗"); p.Fate = "聊过"; p.Preset = null; p.Plan.Enqueue(k); int had = p.foods.Count, stolen = p.StolenToday; Stopwatch w = Stopwatch.StartNew(); Pump(9000, () => p.Doing == k); Pump(k == "躲猫猫" ? 2400 : k == "捡吃的" ? 1000 : 900, () => p.Doing != k); Wide(p, Path.Combine(dir, "plan_" + k + ".png")); Pump(12000, () => p.Visit < 0);
                Log(k + "：做了 " + string.Join(" ", p.Did.ToArray()) + "，" + (w.ElapsedMilliseconds / 1000.0).ToString("0.0") + " 秒，走了 " + (p.Visit < 0) + "，韭菜盒子 " + had + " → " + p.foods.Count + "，被拿 " + (p.StolenToday - stolen) + "：" + lines()); Pump(8000, () => !p.Furious && !p.voice.Out.Playing);
            }
        }
        else if (part == "fate")
        {
            Random r = new Random(7); foreach (string temper in new[] { "稳重", "暴躁", "胆小" }) foreach (int love in new[] { 0, 100, -100 }) { var c = Enumerable.Range(0, 40000).Select(i => Pet.Roll(r.NextDouble, love, temper)).GroupBy(k => k).ToDictionary(k => k.Key, k => k.Count() / 400.0); Log(temper + " 好感 " + love + "：" + string.Join("　", new[] { "互相喜欢", "喜欢", "急眼", "阴阳" }.Select(k => k + " " + (c.ContainsKey(k) ? c[k] : 0).ToString("0.0") + "%").ToArray())); }
            var th = Enumerable.Range(0, 40000).Select(i => Pet.Thank(r.NextDouble)).GroupBy(k => k).ToDictionary(k => k.Key, k => k.Count() / 400.0); Log("喂古神：不谢 " + th[0].ToString("0.0") + "%　口头谢 " + th[1].ToString("0.0") + "%　回赠铜钱 " + th[2].ToString("0.0") + "%"); int rare = 0; for (int i = 0; i < 600; i++) { p.DropFood(); if (p.foods[0].Special) rare++; p.foods[0].Close(); } Log("掉 600 个里铜钱 " + rare + " 个（该在 30 上下）");
            string bf = Path.Combine(dir, "bond.txt"); File.Delete(bf); Bonds b1 = new Bonds(bf); b1.Get("虫∽刺").Love = -35; b1.Get("虫∽刺").Stole = 4; b1.Save(); Bonds b2 = new Bonds(bf); Log("关系存盘再读 " + b2.Get("虫∽刺").Love + " " + b2.Get("虫∽刺").Stole + "；性格 " + string.Join("　", p.table.Gods.GroupBy(k => Pet.TemperOf(k)).Select(k => k.Key + k.Count()).ToArray()));
            foreach (string way in new[] { "走", "冒", "飞" }) Log(way + " 的来法 " + string.Join(" ", Pet.Doors(way).Distinct().ToArray()));
            foreach (KeyValuePair<string, Regex> k in p.table.Topics) if (new[] { "阴阳怪气", "求饶", "晕了", "追小偷", "高兴", "要吃的", "疑惑" }.Contains(k.Key)) Log(k.Key + " " + p.voice.Matching(k.Value).Length + " 条：" + string.Join(" / ", p.voice.Matching(k.Value).Select(x => Path.GetFileNameWithoutExtension(x)).ToArray()));
        }
        else if (part == "gift" || part == "gift2")   // 喂古神
        {
            Action<Creature> give = g => { Food f = p.foods[p.foods.Count - 1]; f.Held = true; f.X = g.Left + g.Width / 2; f.Y = g.Top + g.Height / 2; f.Fall(0, 0, 9999, 0); bool ok = p.TryEat(f); Log("  喂到了 " + ok + "，它说「" + p.TalkWords + "」，道理没得抽奖 " + (p.Draws == 0)); };
            if (part == "gift") for (int i = 0; i < 3; i++)
            {
                said.Clear(); p.ForceThanks = i; foreach (Food q in p.foods.ToArray()) q.Close(); if (i == 1) p.NextIsCoin(); p.DropFood(); p.Summon("炫狗"); p.Fate = "聊过"; Pump(9000, () => p.Visit == 2 || p.Visit == 8); Pump(300, () => false); Log(new[] { "不谢", "喂铜钱，口头谢", "回赠" }[i]); give(p.GuestWindow); Pump(300, () => false); Wide(p, Path.Combine(dir, "gift" + i + ".png")); Pump(i == 1 ? 3200 : 5000, () => i == 1 && p.bubble.Words.StartsWith("铜钱") || i == 2 && p.foods.Count > 0); Pump(250, () => false); Wide(p, Path.Combine(dir, "gift" + i + "b.png"));
                Log("  道理：" + lines() + "「" + p.bubble.Words + "」；地上 " + p.foods.Count + " 个，铜钱 " + p.foods.Count(q => q.Special)); Pump(20000, () => p.Visit < 0);
            }
            else for (int i = 0; i < 2; i++)
            {
                p.ForceThanks = 1; foreach (Food q in p.foods.ToArray()) q.Close(); p.Hunger = 0; p.DropFood(); Food a = p.foods[0]; Pump(5000, () => a.Landed); p.Steal(i == 0 ? "哈比虾" : "Puff脯蝠"); Pump(9000, () => p.BatPhase == i); if (i == 0) Pump(500, () => false); p.DropFood(); string who = p.Thief; Log((i == 0 ? "还没偷到就喂 " : "叼走了再喂 ") + who); give(p.ThiefWindow); Pump(200, () => false); Wide(p.ThiefWindow, Path.Combine(dir, "gift_thief" + i + ".png")); Pump(6000, () => p.BatPhase < 0 && a.Landed); Log("  小偷走了 " + (p.BatPhase < 0) + "，赃物留下了 " + (!a.IsDisposed && !a.Taken && a.Landed) + "，被偷数 " + p.StolenToday);
                HashSet<string> seen = new HashSet<string>(); if (i == 1) { for (int j = 0; j < 40; j++) { p.Steal(); if (p.Thief != null) seen.Add(p.Thief); p.DropThief(); } Log("  再来 40 次小偷，" + seen.Count + " 种，没有喂过的 " + !seen.Overlaps(p.Thankful) + "（喂过 " + string.Join(" ", p.Thankful.ToArray()) + "）"); }
            }
        }
        else if (part == "pals")   // 结伴串门：一家叠罗汉、冤家吵架、跟班跟着走；喂同伴、点飞同伴
        {
            string[][] pairs = { new[] { "说的道莉", "说的老理" }, new[] { "炫狗", "奶龙" }, new[] { "哈姆触手古神", "宝宝哈姆" } };
            Log("关系：哈姆触手古神→宝宝哈姆 " + p.Link("哈姆触手古神", "宝宝哈姆") + "，反过来 " + p.Link("宝宝哈姆", "哈姆触手古神") + "；猫的道理→鼠的道理 " + p.Link("猫的道理", "鼠的道理") + "；哈比虾→鸥 " + (p.Link("哈比虾", "鸥") ?? "无") + "；反应表看不懂的行 " + p.table.Bad.Count + "，台词本看不懂的 " + p.book.Bad.Count);
            foreach (string s in p.table.Bad.Concat(p.book.Bad)) Log("  看不懂：" + s);
            for (int i = 0; i < pairs.Length; i++)
            {
                said.Clear(); foreach (Food q in p.foods.ToArray()) q.Close(); p.ForcePal = pairs[i][1]; p.Summon(pairs[i][0]); p.ForcePal = null; Stopwatch w = Stopwatch.StartNew();
                Log(pairs[i][0] + " 带了 " + (p.Pal ?? "没带") + "（" + p.PalLink + "）");
                List<string> steps = new List<string>(); string was = ""; Func<bool> watch = () => { string s = p.Visit + "/" + p.Doing + "/" + p.PalState; if (s != was) { was = s; steps.Add((w.ElapsedMilliseconds / 1000.0).ToString("0.0") + "s " + s); } return false; };
                Pump(20000, () => watch() || p.Visit == 8); Pump(100, () => false); Log("  经过：" + string.Join("，", steps.ToArray()));
                Log("  " + (w.ElapsedMilliseconds / 1000.0).ToString("0.0") + " 秒聊完，同伴在 " + p.PalState + "，道理说：" + lines() + "，接下来：" + p.Doing + " " + string.Join(" ", p.Plan.ToArray()));
                Pump(9000, () => watch() || p.Doing == "叠罗汉" || p.Doing == "吵架"); Pump(p.Doing == "吵架" ? 4200 : 1500, () => watch()); Wide(p, Path.Combine(dir, "pals" + i + ".png"));
                if (i == 0 && p.PalWindow != null) { p.ForceThanks = 1; p.DropFood(); Food f = p.foods[p.foods.Count - 1]; Creature c = p.PalWindow; f.Held = true; f.X = c.Left + c.Width / 2; f.Y = c.Top + c.Height / 2; f.Fall(0, 0, 9999, 0); Log("  喂同伴 " + p.TryEat(f) + "，它说「" + p.TalkWords + "」"); p.ForceThanks = null; }
                if (i == 2) { for (int k = 0; k < 4; k++) p.PokePal(false); Pump(300, () => false); Log("  点四下同伴 → 弹飞 " + (p.PalState == 3) + "，客人说「" + p.TalkWords + "」"); }
                Pump(30000, () => watch() || p.Visit < 0 && p.Pal == null); Log("  经过：" + string.Join("，", steps.ToArray())); Log("  都走了 " + (p.Visit < 0 && p.Pal == null) + "，一共 " + (w.ElapsedMilliseconds / 1000.0).ToString("0.0") + " 秒，做了 " + string.Join(" ", p.Did.ToArray()) + "；叠罗汉 " + p.Stacks + " 吵架 " + p.Quarrels + "，道理：" + lines());
                p.Did.Clear(); Pump(4000, () => !p.voice.Out.Playing);
            }
            p.PalChance = 1; int brought = 0, alone = 0; for (int k = 0; k < 30; k++) { p.DropAll(); p.Summon(null); if (p.Pal != null) brought++; else alone++; } p.DropAll(); Log("必带的时候随便叫 30 只：带了 " + brought + "，没带 " + alone + "（没关系或者站不下的不带）");
        }
        else if (part == "guard")   // 串门的古神碰上小偷：好友打掩护、冤家去抓、胆小的躲；打了它朋友它急眼
        {
            p.PalChance = 0; p.Stale = 1e9; string[][] cases = { new[] { "哈比虾", "欧西龟" }, new[] { "哈比虾", "鱼大嘴" }, new[] { "哈比虾", "草斯鲵" }, new[] { "鸡蛋", "Puff脯蝠" } };   // 只放这几个小偷；偷成的只有两次，别把道理气到扔原子弹
            for (int i = 0; i < cases.Length; i++)
            {
                said.Clear(); foreach (Food q in p.foods.ToArray()) q.Close(); p.Hunger = 0; p.DropFood(); Food a = p.foods[0]; Pump(5000, () => a.Landed);
                p.Preset = "聊过"; p.Summon(cases[i][0]); p.Fate = "聊过"; p.Preset = null; p.Plan.Enqueue("瞌睡"); p.Plan.Enqueue("瞌睡"); p.Plan.Enqueue("瞌睡"); Pump(9000, () => p.Visit == 8); Pump(300, () => false);
                int caught = p.Caught, stolen = p.StolenToday; Pump(4000, () => { if (p.BatPhase < 0) p.Steal(cases[i][1]); return p.BatPhase >= 0; }); if (p.BatPhase < 0) Log("  叫不来小偷：" + p.Why + " 客人 " + p.Visit); Pump(400, () => false);
                Log(cases[i][0] + (p.Guest == cases[i][0] ? "" : "（没来！）") + " 碰上 " + p.Thief + "（" + (p.Link(cases[i][0], cases[i][1]) ?? "无关") + "）→ " + p.Stance + "，在做 " + p.Doing);
                if (i == 2) { Pump(1500, () => false); p.BatHit(); Pump(400, () => false); Log("  你打跑了它朋友 → 客人 " + (p.Visit == 6 ? "急眼追道理" : "「" + p.TalkWords + "」，" + (p.Visit == 4 ? "气走了" : "还在 " + p.Visit))); }
                Pump(1400, () => false); Wide(p, Path.Combine(dir, "guard" + i + ".png"));
                List<string> steps = new List<string>(); string was = ""; Stopwatch sw = Stopwatch.StartNew(); Pump(16000, () => { string s = p.BatPhase + "/" + p.Doing + "/" + p.foods.Count + (a.IsDisposed ? "x" : a.Taken ? "t" : "") + "/" + p.Visit; if (s != was) { was = s; steps.Add((sw.ElapsedMilliseconds / 1000.0).ToString("0.0") + "s " + s); } return p.BatPhase < 0; }); Log("  经过（小偷/客人在做/盒子/客人）：" + string.Join("，", steps.ToArray()));
                Log("  小偷走了 " + (p.BatPhase < 0) + "，客人抓到 " + (p.Caught - caught) + "，被偷 " + (p.StolenToday - stolen) + "，地上还有 " + p.foods.Count + "，道理：" + lines() + "「" + p.bubble.Words + "」");
                p.DropAll(); Pump(9000, () => !p.Furious && !p.voice.Out.Playing && !p.Scripting);
            }
            {   // 交情好的捡到盒子递给道理，不算偷
                said.Clear(); foreach (Food q in p.foods.ToArray()) q.Close(); p.DropFood(); Food a = p.foods[0]; Pump(5000, () => a.Landed); p.bonds.Get("炫狗").Love = 60; int stolen = p.StolenToday; double hunger = p.Hunger = 50;
                p.Preset = "聊过"; p.Summon("炫狗"); p.Fate = "聊过"; p.Preset = null; p.Plan.Enqueue("递吃的"); Pump(9000, () => p.Doing == "递吃的"); Pump(2500, () => a.Taken); Pump(400, () => false); Wide(p, Path.Combine(dir, "guard_hand.png"));
                Pump(15000, () => a.IsDisposed); Log("炫狗（好感 60）递吃的：盒子叼起来又递到 " + a.IsDisposed + "，道理饿 " + hunger + " → " + p.Hunger.ToString("0") + "，算被偷 " + (p.StolenToday - stolen) + "，抽奖 " + p.Draws + "，道理：" + lines());
                Pump(20000, () => p.Visit < 0 && !p.Scripting); Log("  之后：" + lines() + "「" + p.bubble.Words + "」");
            }
        }
        else if (part == "midi")   // 曲库：每首都试一遍，不出声
        {
            Random r = new Random(7); List<string[]> songs = Midi.Songs(); int ok = 0, bad = 0; double slow = 0, over = 0; List<string> none = new List<string>(); StringBuilder dump = new StringBuilder();
            foreach (string[] s in songs) foreach (bool coin in new[] { false, true })
            {
                Stopwatch w = Stopwatch.StartNew(); Piece q = null; try { q = Midi.Of(s, coin ? 20 : 7, r); } catch (Exception e) { bad++; Log("读不了 " + s[1] + " " + e.Message); } slow = Math.Max(slow, w.Elapsed.TotalMilliseconds);
                if (q == null) { none.Add((coin ? "20秒 " : "7秒 ") + (s[1] ?? Path.GetFileName(s[0]))); continue; } ok++; over = Math.Max(over, Math.Abs(q.Full - (coin ? 20 : 7)) + Math.Abs(q.Len - q.Full - Midi.Fade));
                dump.AppendLine((coin ? "20" : "7") + "\t" + q.Title + "\t" + q.Track.Replace('\t', ' ').Replace('\n', ' ') + "\t" + q.From.ToString("0.00") + "\t" + q.Len.ToString("0.00") + "\t" + q.Sure.ToString("0.00") + "\t" + q.Low.Count(n => n[2] < 12) + "\t" + q.Low.Count(n => n[2] >= 12) + "\t" + string.Join(" ", q.Notes.Select(n => n[0].ToString("0.000") + ":" + n[1]).ToArray()));
            }
            File.WriteAllText(Path.Combine(dir, "midi.tsv"), dump.ToString());
            Random r2 = new Random(5); for (int i = 0; i < 8; i++)   // 存几段混好的声音，看主旋律压不压得住伴奏
            {
                Piece q = Midi.Random(i < 5 ? 7 : 20, r2); Stopwatch w = Stopwatch.StartNew(); short[] all = p.band.Mix(q); double ms = w.Elapsed.TotalMilliseconds; List<double[]> low = q.Low; q.Low = new List<double[]>(); short[] top = p.band.Mix(q); q.Low = low;
                Func<Func<int, double>, double> rms = f => Math.Sqrt(Enumerable.Range(0, all.Length).Average(j => f(j) * f(j))) / 32768; Log("混音 " + i + " " + q.Title + "（" + q.Track + "）" + ms.ToString("0") + " ms，主旋律 " + rms(j => top[j]).ToString("0.000") + "，伴奏 " + rms(j => all[j] - top[j]).ToString("0.000") + "，最响 " + (all.Max(v => Math.Abs((int)v)) / 32768.0).ToString("0.00") + "，每秒音量 " + string.Join(" ", Enumerable.Range(0, (int)(q.Len * 2)).Select(k => (Math.Sqrt(all.Skip(k * 22050).Take(22050).Average(v => (double)v * v)) / 328).ToString("0")).ToArray()));
                using (BinaryWriter o = new BinaryWriter(File.Create(Path.Combine(dir, "mix" + i + ".wav")))) { o.Write(Encoding.ASCII.GetBytes("RIFF")); o.Write(36 + all.Length * 2); o.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); o.Write(16); o.Write((short)1); o.Write((short)1); o.Write(44100); o.Write(88200); o.Write((short)2); o.Write((short)16); o.Write(Encoding.ASCII.GetBytes("data")); o.Write(all.Length * 2); foreach (short v in all) o.Write(v); }
            } Log("曲子 " + songs.Count + "，挑出 " + ok + " 段，读不了 " + bad + "，最慢 " + slow.ToString("0") + " ms，长度不对 " + over); Log("挑不出来 " + none.Count + "：" + string.Join(" / ", none.Take(30).ToArray()));
        }
        else if (part == "show")   // 喂了表演：普通 7 秒、铜钱 20 秒；中奖以后也弹
        {
            Action<bool> give = coin => { foreach (Food q in p.foods.ToArray()) q.Close(); if (coin) p.NextIsCoin(); else p.NextIsCoin(false); p.DropFood(); Food f = p.foods[0]; f.Held = true; f.X = p.Mouth.X; f.Y = p.Mouth.Y; p.TryEat(f); };
            foreach (int k in new[] { 0, 1, 2 })
            {
                p.NoteLog.Clear(); said.Clear(); if (k < 2) { p.ForceShow = true; give(k == 1); } else p.AllIn(true);
                double hot = 0; Pump(30000, () => { hot = Math.Max(hot, p.Heat); return p.NoteLog.Count > 0; }); Stopwatch w = Stopwatch.StartNew(); if (hot > 0) Log("（等的时候被鼠标点了，这次不算）"); Log((k == 0 ? "普通" : k == 1 ? "铜钱" : "中奖") + "：♪ " + (p.Song == null ? "没有" : p.Song.Title + "（" + p.Song.Track + "，应为 " + p.Song.Len.ToString("0.00") + " 秒）") + "，转盘 " + (p.slot != null) + "，还剩抽奖 " + p.Draws); Pump(1500, () => false); Wide(p, Path.Combine(dir, "show" + k + ".png"));
                Pump(26000, () => !p.Performing); Log("  演了 " + (w.ElapsedMilliseconds / 1000.0).ToString("0.00") + " 秒，" + p.NoteLog.Count + "/" + (p.Song == null ? 0 : p.Song.Notes.Count) + " 个音：" + string.Join("", p.NoteLog.Select(q => q.Trim()).ToArray()) + "；" + lines()); Pump(9000, () => !p.Joyful && !p.voice.Out.Playing);
            }
            p.ForceShow = false; give(true); Log("六成那边：抽奖 " + p.Draws + "，表演 " + p.Showing); p.DropDraws(); p.ForceShow = null; int shows = 0; for (int i = 0; i < 400; i++) { give(false); if (p.Showing > 0) shows++; p.DropDraws(); p.DropShow(); } Log("喂 400 次表演 " + shows + " 次（应在 130–190）");
        }
        else if (part == "touch")   // 古神碰到身体：满半秒放吉诗，分开就停
        {
            p.voice.Say("吃", 99); foreach (string who in new[] { "奶龙", "哈比虾", "鸥" })
            {
                p.Preset = "聊过"; p.Summon(who); Pump(15000, () => p.Visit > 0); Pump(2500, () => false); Log(who + " 站在旁边：碰着 " + p.Touching + "，在放 " + p.Chanting);
                p.Push1(0); Stopwatch w = Stopwatch.StartNew(); Pump(3000, () => p.Chanting); Log("  叠上以后 " + w.ElapsedMilliseconds + " ms 开始放 " + p.Chanting); Pump(1200, () => false); Wide(p, Path.Combine(dir, "touch_" + who + ".png")); bool on = p.Chanting; p.Push1(900); w.Restart(); Pump(3000, () => !p.Chanting); Log("  一直叠着还在放 " + on + "，分开 " + w.ElapsedMilliseconds + " ms 停 " + !p.Chanting);
                int had = p.Chants; for (int i = 0; i < 4; i++) { p.Push1(0); Pump(300, () => false); p.Push1(900); Pump(300, () => false); } Log("  碰 0.3 秒就走，四次都没放 " + (p.Chants == had)); p.Push1(null); p.DropAll(); Pump(500, () => false);
            }
        }
        else if (part == "coin" || part == "coin2")   // coin2：五次全中，抽完再表演一段。铜钱：发光、一口胖、连抽五次、慢慢瘦
        {
            if (part == "coin2") p.ForceLuck = true; p.ForceShow = false; p.NextIsCoin(); p.DropFood(); Food f = p.foods[0]; Pump(5000, () => f.Landed); Log("铜钱 " + f.Special + "，落地 " + f.Landed); for (int i = 0; i < 2; i++) { Wide(f, Path.Combine(dir, "coin_glow" + i + ".png")); Pump(500, () => false); }
            f.Held = true; f.X = p.Mouth.X; f.Y = p.Mouth.Y; int w0 = p.Width; Log("吃到 " + p.TryEat(f)); foreach (int ms in new[] { 200, 450, 450, 450, 700 }) { Pump(ms, () => false); Log("  胖到 " + p.FatShown.ToString("0.00")); Wide(p, Path.Combine(dir, "coin_fat" + ms + "_" + p.FatShown.ToString("0.0") + ".png")); }
            HashSet<string> notes = new HashSet<string>(); int wins = 0; Slot last = null; Stopwatch w = Stopwatch.StartNew(); bool shot = false; double tell = 0; Pump(45000, () => { if (w.ElapsedMilliseconds > tell) { tell += 5000; Log("  " + tell + " " + p.Why); } if (p.slot != null && p.slot != last) { last = p.slot; notes.Add(last.Note); if (last.Win) wins++; } if (!shot && notes.Count == 2 && last.Age(p.Seconds) > 2) { shot = true; Wide(p, Path.Combine(dir, "coin_slot.png")); } return notes.Count == 5 && p.slot == null; });
            Log("连抽：" + string.Join("、", notes.ToArray()) + "，中 " + wins + " 次，用了 " + (w.ElapsedMilliseconds / 1000.0).ToString("0") + " 秒"); if (part == "coin2") { p.NoteLog.Clear(); Pump(15000, () => p.NoteLog.Count > 0); w.Restart(); Pump(12000, () => !p.Performing); Log("抽完表演 " + p.NoteLog.Count + " 个音，" + (w.ElapsedMilliseconds / 1000.0).ToString("0.0") + " 秒 " + p.Why); } int fat = p.Fat; p.Slim(130); Pump(1500, () => false); Log("过两分钟 胖 " + fat + " → " + p.Fat + "（画面 " + p.FatShown.ToString("0.0") + "）"); for (int i = 0; i < 6; i++) { p.Slim(130); Pump(300, () => false); } Pump(1500, () => false); Log("  " + p.Fat + " " + p.FatShown + " 宽 " + w0 + " → " + p.Width + " 狂喜 " + p.Joyful); Log("瘦回来 " + (p.Fat == 0 && p.FatShown == 0 && Math.Abs(p.Width - w0) < 3));
        }
        else if (part == "heist" || part == "heist2")   // 铜钱被抢：追上 / 追丢
        {
            bool get = part == "heist"; p.ForceHeist = get ? 1 : -1; foreach (string who in new[] { "鸥", "哈比虾" })
            {
                said.Clear(); Pump(25000, () => p.Visit < 0 && p.Thief == null); foreach (Food q in p.foods.ToArray()) q.Close(); p.Hunger = 0; p.NextIsCoin(false); p.DropFood(); Food plain = p.foods[0]; Pump(5000, () => plain.Landed); p.NextIsCoin(); p.DropFood(); Food f = p.foods[1]; Pump(5000, () => f.Landed); Pump(25000, () => { p.Steal(who); return p.Thief != null; }); double x0 = p.Left + p.Width / 2.0; Pump(9000, () => p.BatPhase == 1); Log(who + " 先偷铜钱 " + (f.Taken && !plain.Taken) + "（phase " + p.BatPhase + " 贼 " + p.Thief + " 铜钱 " + f.Special + f.Taken + f.Held + f.Landed + f.IsDisposed + " 普通 " + plain.Special + plain.Taken + plain.IsDisposed + "，地上 " + p.foods.Count + "，来客 " + p.Guest + "），道理去追 " + (p.Heist != 0)); Pump(700, () => false); Wide(p, Path.Combine(dir, part + "_" + who + ".png"));
                if (get) { Pump(5000, () => !f.Taken); Pump(100, () => false); Wide(p, Path.Combine(dir, part + "_" + who + "b.png")); Pump(8000, () => f.Landed && p.BatPhase < 0 && !p.Scared); Log("  截回来了 " + (!f.IsDisposed && f.Landed) + "，不怄气 " + !p.Sulking + "：" + lines()); }
                else
                {
                    Pump(14000, () => p.BatPhase < 0); Log("  追丢了 " + f.IsDisposed + "：" + lines()); said.Clear(); Pump(45000, () => p.Sulking); if (!p.Sulking) Log(p.State); Log("  喷完你怄气 " + p.Sulking + "「" + p.bubble.Words + "」：" + lines()); said.Clear(); Pump(500, () => false); Wide(p, Path.Combine(dir, part + "_" + who + "c.png")); p.Poke(); Pump(600, () => false); Log("  点它 「" + p.bubble.Words + "」，出声 " + said.Count); p.Judge(); Log("  长按也不理 " + !p.Thinking); plain.Held = true; plain.X = p.Mouth.X; plain.Y = p.Mouth.Y; Log("  喂一口 " + p.TryEat(plain) + "，和好 " + !p.Sulking); p.DropDraws();
                }
                Pump(9000, () => p.BatPhase < 0 && !p.Scared && !p.voice.Out.Playing && p.slot == null); Log("  回原位差 " + (p.Left + p.Width / 2.0 - x0).ToString("0") + "，落地 " + floor());
            }
        }
        else if (part == "tease")
        {
            p.DropFood(); Food f = p.foods[0]; f.Held = true; Stopwatch w = Stopwatch.StartNew(); Pump(9000, () => { f.X = p.Mouth.X + 210 + Math.Sin(w.ElapsedMilliseconds / 300.0) * 40; f.Y = p.Mouth.Y - 130; if (w.ElapsedMilliseconds > 1400 && w.ElapsedMilliseconds < 1420) Wide(p, png); return f.IsDisposed; }); Log("逗了 " + (w.ElapsedMilliseconds / 1000.0).ToString("0.0") + " 秒，扑上来抢走了 " + f.IsDisposed + "：" + lines()); int n = 0; Pump(16000, () => { if (p.slot != null && n == 0) n = 1; return n == 1 && p.slot == null; }); Log("吃完自己抽奖 " + (n == 1) + "，还剩 " + p.Draws + " 次");
            said.Clear(); Pump(9000, () => !p.voice.Out.Playing && !p.Posing && !p.Joyful); for (int i = 0; i < 10; i++) { p.Sway(i % 2 * 200); Pump(110, () => false); } Pump(500, () => false); Wide(p, Path.Combine(dir, "dizzy.png")); Log("摇晕了 " + p.Dizzy + "：" + lines()); Pump(8000, () => !p.Dizzy); Log("自己缓过来 " + !p.Dizzy);
        }
        else if (part == "wild" || part == "wild2")   // 普通的连着被偷四个不发疯；wild2：铜钱落地 25 秒以后才招贼，被偷又没拦下来才彻底急眼
        {
            for (int i = part == "wild" ? 0 : 4; i < (part == "wild" ? 4 : 5); i++)
            {
                bool coin = i == 4; p.ForceHeist = -1; p.NextIsCoin(coin); p.DropFood(); Food f = p.foods[p.foods.Count - 1]; Pump(5000, () => f.Landed); Stopwatch lay = Stopwatch.StartNew(); Pump(coin ? 40000 : 20000, () => { p.Steal(); return p.Thief != null; }); if (coin) Log("铜钱落地 " + (lay.ElapsedMilliseconds / 1000.0).ToString("0") + " 秒才来贼"); string who = p.Thief; int n = p.StolenToday; double x = p.Left; Pump(20000, () => p.StolenToday > n); Pump(700, () => false);
                Log((coin ? "铜钱" : "普通第 " + (i + 1) + " 个") + "被 " + who + " 偷走，彻底急眼 " + p.Wild + "，热度 " + p.Heat.ToString("0") + "，心情 " + p.Mood.ToString("0") + "，红字 " + p.tag.Words.Replace("\n", " / ") + "：" + lines()); said.Clear(); if (coin) break;
                bool fly = false; Pump(5000, () => { fly |= p.Flying; return false; }); Log("  之后五秒自己乱飞 " + fly);
            }
            Pump(1500, () => false); Wide(p, png); bool sooty = false; Pump(16000, () => { sooty |= p.Sooty; return !p.Wild; }); Log("急眼完 " + !p.Wild + "，炸了原子弹 " + sooty); Pump(30000, () => p.Sulking); Log("怪完你开始怄气 " + p.Sulking + "，回到地上 " + floor());
        }
        else if (part == "soak")   // 放着不管十分钟：掉的和被偷的
        {
            set.Drop = set.Fuss = true; set.Every = 60; int drops = 0, last = 0; double empty = 0, tl = p.Seconds; Food[] seen = new Food[0]; int mins = int.Parse(Environment.GetEnvironmentVariable("PET_SOAK") ?? "10"); Dictionary<string, int> who = new Dictionary<string, int>();
            Pump(mins * 60000, () => { foreach (Food f in p.foods) if (!seen.Contains(f)) drops++; seen = p.foods.ToArray(); if (p.Thief != null) who[p.Thief] = 1; double t = p.Seconds; if (seen.Length == 0) empty += t - tl; tl = t; if (p.StolenToday != last) { last = p.StolenToday; Log(((int)t) + " 秒：掉过 " + drops + "，被偷 " + last + "，还剩 " + seen.Length); } return false; });
            Log(mins + " 分钟：掉 " + drops + " 个，被偷 " + p.StolenToday + " 个，剩 " + p.foods.Count + "，地上空着 " + (empty / 60).ToString("0.0") + " 分钟，来过的贼 " + string.Join(" ", who.Keys.ToArray()));
        }
        else if (part == "auto2")   // 后加的几种随机闹，外加占多少 CPU
        {
            Func<Func<bool>, int, double> cpu = (stop, ms) => { Process me = Process.GetCurrentProcess(); TimeSpan a = me.TotalProcessorTime; Stopwatch w = Stopwatch.StartNew(); Pump(ms, stop); me.Refresh(); return (me.TotalProcessorTime - a).TotalMilliseconds / w.ElapsedMilliseconds * 100; };
            Log("平时占一个核的 " + cpu(() => false, 4000).ToString("0") + "%"); p.Summon("哈姆触手古神"); Log("哈姆触手古神在的时候 " + cpu(() => p.Visit < 0, 15000).ToString("0") + "%");
            p.Whim(7); Pump(3000, () => p.Shape != null); Log("随机 7 变身 " + p.Shape); p.Whim(9); Log("随机 9 串门 " + p.Guest); Pump(20000, () => p.Visit < 0); p.Whim(8); Pump(1500, () => false); Log("随机 8 蚊子 " + (p.BugPhase >= 0) + "；来过 " + string.Join(" ", p.Company.ToArray()));
        }
        else if (part == "lite")   // 现场切换画质、存盘、放大
        {
            Func<string> now = () => p.Using + (Layered.Lite ? " 轻量" : " 正常"); string f = Path.Combine(dir, "lite_test.ini"); Pump(600, () => false); string a = now(); p.SetLight(true); Pump(300, () => false); string b = now(); p.Summon("哈比虾"); Pump(6000, () => p.Visit == 2); p.SetLight(false); Pump(300, () => false);
            Log("切换：" + a + " → " + b + " → " + now()); Settings s1 = new Settings(f); s1.Light = true; s1.Save(); bool on = new Settings(f).Light; s1.Light = false; s1.Save(); Log("存盘再读 " + (on && !new Settings(f).Light));
            p.SetHeight(700); Pump(300, () => false); Wide(p, png); Log("放大到 700：" + now()); p.SetLight(true); Pump(300, () => false); Wide(p, Path.Combine(dir, "lite_big.png")); Log("放大再切轻量：" + now()); p.SetHeight(275); p.SetLight(false); Pump(300, () => false); Log("缩回来：" + now());
        }
        else if (part.StartsWith("load"))   // 占用：按 CPU 周期算，等消息时真睡着，量的就是平时的样子。load 站着说话　load1 扭、有客人
        {
            Func<ulong> cyc = () => { ulong c; QueryProcessCycleTime(Process.GetCurrentProcess().Handle, out c); return c; }; Stopwatch cal = Stopwatch.StartNew(); ulong c0 = cyc(); while (cal.ElapsedMilliseconds < 300) { } double hz = (cyc() - c0) / cal.Elapsed.TotalSeconds;
            Func<int, string> cpu = ms => { ulong a = cyc(); Stopwatch w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < ms) { WaitMessage(); Application.DoEvents(); } return ((cyc() - a) / hz / w.Elapsed.TotalSeconds * 100).ToString("0.00") + "%"; };
            Pump(4500, () => false); p.bubble.Hush(0); Pump(600, () => false);
            if (part == "load") { Log("站着 " + cpu(6000)); Pump(13000, () => false); Log("站了一阵 " + cpu(8000)); p.bubble.Say("占用测试", p.Seconds, 20, false); Log("说着话 " + cpu(5000)); p.bubble.Hush(0); p.Free = () => false; Pump(4000, () => false); Log("有全屏的东西 " + cpu(8000)); }
            else
            {
                p.Act("摇晃", true); Pump(300, () => false); Log("一直晃 " + cpu(5000)); foreach (string who in new[] { "哈姆触手古神", "炫狗" }) { p.Preset = "聊过"; p.Summon(who); Log(who + " 进来 " + cpu(2500)); p.Fate = "聊过"; Pump(12000, () => p.Visit == 8); p.Plan.Clear(); Log(who + " 待着 " + cpu(6000)); p.DropAll(); Pump(500, () => false); }
            }
            GC.Collect(); Process q = Process.GetCurrentProcess(); Log("内存 MB " + q.PrivateMemorySize64 / 1048576);
        }
        else if (part == "choir")
        {
            p.band.Ready(); Pump(500, () => false); for (int i = 0; i < 14; i++) { p.Note(i % 5 == 4 ? 2 : 1, i % 7, true); Pump(i == 13 ? 120 : 230, () => false); }
            Creature[] c = p.Choir; double mid = p.Left + p.Width / 2.0; Log("合唱来了 " + (c != null)); if (c != null) Log("离中线 " + (mid - c[0].Left - c[0].Width / 2.0) + " 和 " + (c[1].Left + c[1].Width / 2.0 - mid)); Wide(p, Path.Combine(dir, "choir.png")); Pump(4000, () => p.Choir == null); Log("停手就走 " + (p.Choir == null));
            p.Summon("炫狗"); Pump(9000, () => p.Visit == 2); p.Nuke(); Pump(4000, () => p.Visit == 5); Log("原子弹炸飞客人 " + (p.Visit == 5)); Pump(100, () => false); Wide(p, Path.Combine(dir, "blow.png")); Pump(3000, () => p.Visit < 0);
            p.Summon("说的道鸡"); Pump(1200, () => false); p.SeeOff(); Pump(200, () => false); Log("退出时客人收掉 " + !Application.OpenForms.OfType<Creature>().Any());
        }
        if (!p.IsDisposed) p.Close();
    }

    [DllImport("kernel32.dll")] static extern bool QueryProcessCycleTime(IntPtr p, out ulong c); [DllImport("user32.dll")] static extern bool WaitMessage();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr w, int m, IntPtr a, IntPtr b);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr w, int m, IntPtr a, IntPtr b);

    // 截屏。在看不见的桌面上跑自测时截不了，就把几个窗口的画布叠起来
    static void Grab(Graphics g, Rectangle r)
    {
        try { g.CopyFromScreen(r.Location, Point.Empty, r.Size); }
        catch (System.ComponentModel.Win32Exception) { g.Clear(Color.SteelBlue); foreach (Layered w in Application.OpenForms.OfType<Layered>().Where(x => x.Visible).ToArray()) using (Bitmap b = w.Picture()) if (b != null) g.DrawImage(b, w.Left - r.X, w.Top - r.Y, b.Width, b.Height); }
    }
    static void Wide(Form f, string file)
    {
        Rectangle r = new Rectangle(f.Left + f.Width / 2 - 420, f.Bottom - 560, 840, 620);
        using (Bitmap b = new Bitmap(r.Width, r.Height)) { using (Graphics g = Graphics.FromImage(b)) Grab(g, r); b.Save(file); }
    }
}
