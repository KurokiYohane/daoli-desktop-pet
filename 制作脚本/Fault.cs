// 说的道理桌宠：出错了怎么办。记进「出错记录.txt」接着跑，不弹一堆英文；同一个错反复来，就存好档、说一声再关。记录只在本机，不上传
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

static class Fault
{
    public const string Version = "1.2.0"; const int Keep = 30, Enough = 40;
    static readonly Dictionary<string, int> seen = new Dictionary<string, int>(); static bool dying; static double firstAt;
    public static string File1 { get { return Path.Combine(Program.Dir, "出错记录.txt"); } }
    public static Pet Pet;

    public static void Watch()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (o, e) => Note(e.Exception, true);
        AppDomain.CurrentDomain.UnhandledException += (o, e) => { Note(e.ExceptionObject as Exception, false); try { if (Pet != null) Pet.SaveAll(); } catch (Exception) { } };
        System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (o, e) => { Note(e.Exception.GetBaseException(), false); e.SetObserved(); };
    }
    // 路径里会有用户名，抹掉再记，发给别人看也不怕
    public static string Clean(string s) { string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); return home.Length > 3 ? s.Replace(home, "（用户文件夹）") : s; }
    public static void Note(Exception e, bool ui)
    {
        if (e == null || dying) return; string text = Clean(e.ToString()); int n; lock (seen) { seen.TryGetValue(text, out n); seen[text] = ++n; if (seen.Count > 200) seen.Clear(); }
        double now = Environment.TickCount / 1000.0; if (n == 1) { firstAt = now; Write(text); }
        if (!ui || n < Enough) return;
        if (now - firstAt > 60) { lock (seen) seen[text] = 1; firstAt = now; return; }   // 隔很久才冒一次的不算反复
        dying = true; try { if (Pet != null) { Pet.SaveAll(); Pet.Halt(); } } catch (Exception) { }
        MessageBox.Show("道理反复出同一个错，先下班了。存档已经存好，重开一次试试。\n\n老这样的话，把旁边的「出错记录.txt」发给作者。", "说的道理桌宠"); Application.Exit();
    }
    static void Write(string text)
    {
        try
        {
            const string bar = "\r\n────────\r\n"; string[] old = File.Exists(File1) ? File.ReadAllText(File1, Encoding.UTF8).Split(new[] { bar }, StringSplitOptions.RemoveEmptyEntries) : new string[0];
            File.WriteAllText(File1, string.Join(bar, new[] { DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "　版本 " + Version + "　" + Environment.OSVersion.VersionString + "\r\n" + text }.Concat(old).Take(Keep).ToArray()) + bar, Encoding.UTF8);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
