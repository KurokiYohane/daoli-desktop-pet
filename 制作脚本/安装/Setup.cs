// 说的道理桌宠的安装和卸载。同一份代码编译两次：带着 payload.zip 的是安装包，不带的是放进安装文件夹里的 卸载.exe
// 只装给当前用户，不要管理员权限。参数（平时用不着）：/S 不弹窗　/D=装到哪　/L=快捷方式放哪　/M=互斥名　/K=注册表里的名字　/N 装完不打开　/ALL 卸载时连日记设置一起删
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("说的道理桌宠")]
[assembly: AssemblyVersion("1.0.0.0")]

static class Setup
{
    public const string App = "说的道理桌宠", Exe = App + ".exe", Record = "安装记录.txt", Gone = "卸载.exe";
    // 你会自己改的：改过就不覆盖，新的另存一份「（新版）」
    static bool Yours(string f) { return f == "台词本.txt" || f == "道理的反应.txt" || f == "语音用法.txt" || f == "打工见闻.txt" || f == "语音心情.txt" || f == "古神价钱.txt" || f == "AI人设.txt" || f == "活字印刷\\读音.txt" || f.StartsWith("otto-copywriting\\"); }
    // 道理自己写的：升级不动，卸载时问过才删
    static readonly string[] Diary = { "设置.ini", "道理日记.txt", "古神关系.txt", "AI设置.ini", "AI记忆.txt", "道理记得的事.txt", "街坊.txt", "委托.txt", "街坊群.txt", "AI聊天.txt", "AI连续剧.txt" };
    static string mark = "DaoliDesktopPet", key = App, links; public static bool Quiet, NoRun; public static string Dir;

    [STAThread]
    static int Main(string[] args)
    {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); string from = null; bool all = false;
        foreach (string a in args)
        {
            if (a == "/S") Quiet = true; else if (a == "/N") NoRun = true; else if (a == "/ALL") all = true; else if (a.StartsWith("/D=")) Dir = a.Substring(3); else if (a.StartsWith("/L=")) links = a.Substring(3);
            else if (a.StartsWith("/M=")) mark = a.Substring(3); else if (a.StartsWith("/K=")) key = a.Substring(3); else if (a.StartsWith("/FROM=")) from = a.Substring(6);
        }
        try
        {
            using (Stream zip = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
            {
                if (zip == null) return Uninstall(from, all, args);
                if (Dir == null) Dir = Old() ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", App);
                if (Quiet) { if (!Stop()) return 2; Install(zip, true, false, delegate { }); if (!NoRun) Run(); return 0; }
                Application.Run(new Window(zip)); return 0;
            }
        }
        catch (Exception e) { if (!Quiet) MessageBox.Show(e.Message, App); else Console.Error.WriteLine(e); return 1; }
    }

    static string Old()   // 以前装过：还装在老地方
    {
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Where)) { string d = k == null ? null : k.GetValue("InstallLocation") as string; return d != null && File.Exists(Path.Combine(d, Record)) ? d : null; }
    }
    static string Where { get { return @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + key; } }
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static void Run() { Process.Start(new ProcessStartInfo(Path.Combine(Dir, Exe)) { WorkingDirectory = Dir }); }

    // ---- 叫正在桌面上的道理先下班 ----
    static bool Awake { get { Mutex m; if (!Mutex.TryOpenExisting(mark, out m)) return false; m.Dispose(); return true; } }
    public static bool Stop()
    {
        EventWaitHandle quit; if (Awake && EventWaitHandle.TryOpenExisting(mark + "Quit", out quit)) using (quit) quit.Set();
        for (int i = 0; i < 60 && Awake; i++) Thread.Sleep(100);
        while (Awake) { if (Quiet || MessageBox.Show("桌面上还有一只旧的道理。\n右键它，点「退出」，等它飘走，再点「重试」。", App, MessageBoxButtons.RetryCancel) != DialogResult.Retry) return false; Thread.Sleep(300); }
        Thread.Sleep(300); return true;   // 互斥先放开，进程还要一会儿才走完
    }

    public static bool Foreign(string dir) { return Directory.Exists(dir) && !File.Exists(Path.Combine(dir, Record)) && Directory.EnumerateFileSystemEntries(dir).Any(); }
    static string Hash(byte[] b) { using (MD5 m = MD5.Create()) return BitConverter.ToString(m.ComputeHash(b)).Replace("-", ""); }
    static string HashOf(string f) { using (MD5 m = MD5.Create()) using (Stream s = File.OpenRead(f)) return BitConverter.ToString(m.ComputeHash(s)).Replace("-", ""); }
    static Dictionary<string, string> ReadRecord(string dir)
    {
        Dictionary<string, string> r = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); string f = Path.Combine(dir, Record);
        if (File.Exists(f)) foreach (string l in File.ReadAllLines(f)) { string[] p = l.Split(new[] { '|' }, 2); if (p.Length == 2) r[p[1]] = p[0]; } return r;
    }
    static string Inside(string dir, string name)   // 只许写在安装文件夹里面
    {
        string root = Path.GetFullPath(dir).TrimEnd('\\') + "\\", f = Path.GetFullPath(Path.Combine(root, name)); if (!f.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("路径不对：" + name); return f;
    }
    static void Write(string f, byte[] b)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(f)); for (int i = 0; ; i++) try { File.WriteAllBytes(f, b); return; } catch (IOException) { if (i > 15) throw; Thread.Sleep(200); }   // 刚退出的那只可能还没松手
    }

    public static void Install(Stream zip, bool desk, bool boot, Action<int> tell)
    {
        if (Foreign(Dir)) throw new IOException("文件夹里有别的东西，换个地方。");
        Directory.CreateDirectory(Dir); if (!File.Exists(Path.Combine(Dir, Record))) File.WriteAllText(Path.Combine(Dir, Record), "");   // 先占住，装到一半断了还能接着装
        Dictionary<string, string> was = ReadRecord(Dir), now = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); long total = 0;
        using (ZipArchive z = new ZipArchive(zip, ZipArchiveMode.Read, true))
        {
            long all = Math.Max(1, z.Entries.Sum(e => e.Length)); int shown = -1;
            foreach (ZipArchiveEntry e in z.Entries)
            {
                string name = e.FullName.Replace('/', '\\'); if (name.EndsWith("\\")) continue; string f = Inside(Dir, name); byte[] b = new byte[e.Length];
                using (Stream s = e.Open()) for (int k = 0; k < b.Length;) { int g = s.Read(b, k, b.Length - k); if (g <= 0) throw new InvalidDataException("安装包坏了，重新拿一份：" + name); k += g; }
                string h = Hash(b), old; now[name] = h; total += b.Length;
                if (Yours(name) && File.Exists(f))
                {
                    string mine = HashOf(f); was.TryGetValue(name, out old);
                    if (mine != h && mine != old) { if (old != h) { string extra = Path.Combine(Path.GetDirectoryName(name), Path.GetFileNameWithoutExtension(name) + "（新版）" + Path.GetExtension(name)); Write(Inside(Dir, extra), b); now[extra] = h; } }
                    else if (mine != h) Write(f, b);
                }
                else Write(f, b);
                int pc = (int)(total * 100 / all); if (pc != shown) tell(shown = pc);
            }
        }
        // 安装包旁边放着「表演才艺midi」文件夹的话，一起带进去
        string side = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "表演才艺midi");
        if (Directory.Exists(side)) foreach (string f in Directory.GetFiles(side, "*", SearchOption.AllDirectories)) { string name = "表演才艺midi" + f.Substring(side.Length); byte[] b = File.ReadAllBytes(f); Write(Inside(Dir, name), b); now[name] = Hash(b); }
        // 新版不要的旧文件：没被改过才清掉
        foreach (KeyValuePair<string, string> k in was) if (!now.ContainsKey(k.Key)) { string f = Inside(Dir, k.Key); if (!File.Exists(f)) continue; if (k.Key.StartsWith("表演才艺midi\\")) now[k.Key] = k.Value; else if (HashOf(f) == k.Value) File.Delete(f); }
        File.WriteAllLines(Path.Combine(Dir, Record), now.OrderBy(k => k.Key).Select(k => k.Value + "|" + k.Key).ToArray(), Encoding.UTF8);

        string exe = Path.Combine(Dir, Exe); foreach (string l in Links(desk)) Link.Make(l, exe, Dir);
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Where))
        {
            k.SetValue("DisplayName", App); k.SetValue("DisplayIcon", Path.Combine(Dir, Gone)); k.SetValue("InstallLocation", Dir); k.SetValue("DisplayVersion", File.GetLastWriteTime(Application.ExecutablePath).ToString("yyyy.MM.dd"));
            k.SetValue("UninstallString", "\"" + Path.Combine(Dir, Gone) + "\""); k.SetValue("EstimatedSize", (int)(total / 1024), RegistryValueKind.DWord); k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
        if (boot) using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) k.SetValue(key, "\"" + exe + "\"");
    }
    static IEnumerable<string> Links(bool desk)
    {
        if (desk) yield return Path.Combine(links ?? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), App + ".lnk");
        yield return Path.Combine(links == null ? Environment.GetFolderPath(Environment.SpecialFolder.Programs) : Path.Combine(links, "开始菜单"), App + ".lnk");
    }

    // ---- 卸载 ----
    static int Uninstall(string from, bool all, string[] args)
    {
        if (from == null)   // 自己删不掉自己：先抄一份到临时文件夹再开
        {
            string dir = Path.GetDirectoryName(Application.ExecutablePath); if (!File.Exists(Path.Combine(dir, Record))) { if (!Quiet) MessageBox.Show("这里没有「" + Record + "」，不知道装了哪些文件，什么也没删。", App); return 1; }
            string t = Path.Combine(Path.GetTempPath(), "daoli_" + Guid.NewGuid().ToString("N").Substring(0, 8)); Directory.CreateDirectory(t); string me = Path.Combine(t, Gone); File.Copy(Application.ExecutablePath, me);
            Process.Start(new ProcessStartInfo(me, string.Join(" ", args.Concat(new[] { "/FROM=" + dir }).Select(a => "\"" + a + "\"").ToArray())) { WorkingDirectory = t, UseShellExecute = false }); return 0;   // 不等它：自己不退出，它就删不掉这个 exe
        }
        if (!File.Exists(Path.Combine(from, Record))) return 1; Dir = from;
        if (!Quiet) using (Bye b = new Bye()) { if (b.ShowDialog() != DialogResult.OK) return 0; all = b.All; }
        if (!Stop()) return 2; int left = Remove(all); if (!Quiet) MessageBox.Show(left == 0 ? "道理送走了。" : "道理送走了。\n还留着你自己的 " + left + " 个文件，在：\n" + Dir, App);
        Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & rd /s /q \"" + Path.GetDirectoryName(Application.ExecutablePath) + "\"") { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
        return 0;
    }
    static int Remove(bool all)   // 只删记录里的；别人的文件一概不碰。返回还剩几个
    {
        foreach (KeyValuePair<string, string> k in ReadRecord(Dir))
        {
            string f = Inside(Dir, k.Key); if (!File.Exists(f) || !all && Yours(k.Key) && HashOf(f) != k.Value) continue;
            for (int i = 0; ; i++) try { File.Delete(f); break; } catch (UnauthorizedAccessException) { if (i > 15) break; Thread.Sleep(200); } catch (IOException) { if (i > 15) break; Thread.Sleep(200); }
        }
        if (all) foreach (string d in Diary) { File.Delete(Path.Combine(Dir, d)); File.Delete(Path.Combine(Dir, d + ".旧")); } File.Delete(Path.Combine(Dir, Record)); File.Delete(Path.Combine(Dir, App + "（旧版）.exe"));
        foreach (string d in Directory.GetDirectories(Dir, "*", SearchOption.AllDirectories).OrderByDescending(x => x.Length).Concat(new[] { Dir })) if (Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d);
        foreach (string l in Links(true)) if (File.Exists(l) && Link.Target(l).StartsWith(Dir, StringComparison.OrdinalIgnoreCase)) File.Delete(l);
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true)) { string v = k == null ? null : k.GetValue(key) as string; if (v != null && v.IndexOf(Dir + "\\", StringComparison.OrdinalIgnoreCase) >= 0) k.DeleteValue(key); }
        Registry.CurrentUser.DeleteSubKeyTree(Where, false);
        int left = Directory.Exists(Dir) ? Directory.GetFiles(Dir, "*", SearchOption.AllDirectories).Length : 0; if (left > 0) File.WriteAllText(Path.Combine(Dir, Record), "");   // 日记还在的话做个记号，以后重装认得出是自己家
        return left;
    }
}

// 快捷方式。用 Unicode 的接口，日文、英文系统上中文名也不会乱
static class Link
{
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class Shell { }
    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
    interface IShellLink
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int n, IntPtr fd, int flags); void GetIDList(out IntPtr p); void SetIDList(IntPtr p);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetHotkey(out short k); void SetHotkey(short k); void GetShowCmd(out int c); void SetShowCmd(int c);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n, out int i); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int i);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, int r); void Resolve(IntPtr w, int flags); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
    }
    public static void Make(string file, string target, string dir)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)); IShellLink l = (IShellLink)new Shell(); l.SetPath(target); l.SetWorkingDirectory(dir); l.SetDescription("大家好啊，我是说的道理"); ((System.Runtime.InteropServices.ComTypes.IPersistFile)l).Save(file, true);
    }
    public static string Target(string file)
    {
        IShellLink l = (IShellLink)new Shell(); ((System.Runtime.InteropServices.ComTypes.IPersistFile)l).Load(file, 0); StringBuilder s = new StringBuilder(1000); l.GetPath(s, s.Capacity, IntPtr.Zero, 4); return s.ToString();
    }
}

class Page : Form
{
    protected static readonly float d = Scale0(); static float Scale0() { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiY / 96f; }
    protected static int S(double v) { return (int)Math.Round(v * d); }
    protected static Font F(float px, FontStyle s = FontStyle.Regular) { return new Font("Microsoft YaHei UI", px * d, s, GraphicsUnit.Pixel); }
    protected static readonly Color Blue = Color.FromArgb(16, 82, 214);
    protected Page(string title, int w, int h)
    {
        AutoScaleMode = AutoScaleMode.None; Text = title; ClientSize = new Size(S(w), S(h)); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; BackColor = Color.White; Font = F(14);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        PictureBox p = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom, Image = Image.FromStream(Assembly.GetExecutingAssembly().GetManifestResourceStream("栗子头.png")) }; p.SetBounds(S(24), S(28), S(150), S(170)); Controls.Add(p);
    }
    protected T Put<T>(T c, int x, int y, int w, int h) where T : Control { c.SetBounds(S(x), S(y), S(w), S(h)); Controls.Add(c); return c; }
    protected Button Big(string s) { Button b = new Button { Text = s, Font = F(17, FontStyle.Bold), BackColor = Blue, ForeColor = Color.White, FlatStyle = FlatStyle.Flat }; b.FlatAppearance.BorderSize = 0; return b; }
}

class Window : Page
{
    readonly Label where, say; readonly LinkLabel pick; readonly CheckBox desk, boot; readonly Button go; readonly ProgressBar bar; bool done, busy;
    public Window(Stream zip) : base("安装 说的道理桌宠", 560, 290)
    {
        Put(new Label { Text = "说的道理桌宠", Font = F(26, FontStyle.Bold), ForeColor = Blue }, 196, 26, 340, 40);
        say = Put(new Label { Text = File.Exists(Path.Combine(Setup.Dir, Setup.Record)) ? "以前装过，点一下就换成新的。日记和你改过的台词都留着。" : "点一下就装好，不用管理员权限。" }, 198, 70, 340, 24);
        where = Put(new Label { Text = Setup.Dir, ForeColor = Color.Gray, Font = F(12), AutoEllipsis = true }, 198, 100, 262, 20);
        pick = Put(new LinkLabel { Text = "换个地方", Font = F(12), TextAlign = ContentAlignment.TopRight }, 462, 100, 74, 20);
        desk = Put(new CheckBox { Text = "桌面放个图标", Checked = true }, 198, 130, 150, 26); boot = Put(new CheckBox { Text = "开机自动启动" }, 352, 130, 160, 26);
        go = Put(Big("一键安装"), 198, 172, 338, 46); bar = Put(new ProgressBar { Visible = false }, 198, 232, 338, 10);
        AcceptButton = go; Shown += delegate { go.Focus(); };
        pick.LinkClicked += delegate { using (FolderBrowserDialog f = new FolderBrowserDialog { Description = "装到哪个文件夹里？会在里面新建「" + Setup.App + "」" }) if (f.ShowDialog(this) == DialogResult.OK) where.Text = Setup.Dir = Path.GetFileName(f.SelectedPath) == Setup.App && !Setup.Foreign(f.SelectedPath) ? f.SelectedPath : Path.Combine(f.SelectedPath, Setup.App); };
        FormClosing += delegate(object o, FormClosingEventArgs e) { if (busy) e.Cancel = true; };   // 装到一半别关
        go.Click += delegate
        {
            if (done) { Close(); return; }
            go.Enabled = pick.Enabled = desk.Enabled = boot.Enabled = false; go.Text = "正在装…"; go.Refresh(); if (!Setup.Stop()) { Again("还没装，道理还在桌面上。"); return; }
            busy = bar.Visible = true; bool a = desk.Checked, b = boot.Checked; TaskScheduler ui = TaskScheduler.FromCurrentSynchronizationContext();
            Task.Run(() => { zip.Position = 0; Setup.Install(zip, a, b, v => BeginInvoke((Action)(() => bar.Value = v))); }).ContinueWith(t =>
            {
                busy = false; if (t.IsFaulted) { string why = "没装成：" + t.Exception.InnerException.Message; Again(why.Length > 24 ? "没装成。" : why); if (why.Length > 24) MessageBox.Show(this, why, Setup.App); return; }
                bar.Visible = false; done = true; say.Text = "装好了，道理马上出来。"; go.Text = "好的"; go.Enabled = true; try { if (!Setup.NoRun) Setup.Run(); } catch (Exception e) { say.Text = "装好了，但是没打开：" + e.Message; }
            }, ui);
        };
    }
    void Again(string why) { say.Text = why; bar.Visible = false; go.Text = "再试一次"; go.Enabled = pick.Enabled = desk.Enabled = boot.Enabled = true; }
}

class Bye : Page
{
    readonly CheckBox all; public bool All { get { return all.Checked; } }
    public Bye() : base("卸载 说的道理桌宠", 560, 230)
    {
        Put(new Label { Text = "要把道理送走吗？", Font = F(24, FontStyle.Bold), ForeColor = Blue }, 196, 30, 340, 38);
        all = Put(new CheckBox { Text = "日记、设置、AI key 和改过的台词也一起删" }, 198, 84, 340, 26);
        Button yes = Put(Big("送走"), 198, 140, 160, 44), no = Put(new Button { Text = "再留他一会儿", Font = F(15) }, 372, 140, 164, 44); yes.DialogResult = DialogResult.OK; no.DialogResult = DialogResult.Cancel; CancelButton = no;
    }
}
