// 自检：来由、心情、人情、安静待着、听人声
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

static partial class SelfTest
{
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, int flags, IntPtr extra);
    static void Album(System.Windows.Forms.Form f, string file) { for (int k = 0; k < 3; k++) { using (System.Drawing.Bitmap w = new System.Drawing.Bitmap(f.Width, f.Height)) f.DrawToBitmap(w, new System.Drawing.Rectangle(System.Drawing.Point.Empty, w.Size)); Pump(15000, () => !Faces.Busy); } Pump(250, () => false); using (System.Drawing.Bitmap b = new System.Drawing.Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new System.Drawing.Rectangle(System.Drawing.Point.Empty, b.Size)); b.Save(file); } }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, int cmd);
    static bool Third(string part, string dir, Pet p, Settings set, List<string> said, Func<string> lines, string png, Rectangle wa)
    {
        Action calm = () => { p.DropAll(); Pump(9000, () => p.Visit < 0 && !p.Furious && !p.voice.Out.Playing && !p.Scripting && !p.Posing); said.Clear(); };
        if (part == "ears")   // 听得准不准：先拿文件比对，再真的从声卡里听（音量压到几乎听不见）
        {
            Ear e = new Ear(Path.Combine(Program.Dir, "听人声.bin"));
            foreach (string n in new[] { "song", "inst", "talk" }) { byte[] b = File.ReadAllBytes(Path.Combine(dir, "ear_" + n + ".wav")); List<string> r = new List<string>(); Stopwatch w = Stopwatch.StartNew(); for (int a = 44; a + Ear.Len * 2 <= b.Length; a += Ear.Rate * 2) { float[] x = new float[Ear.Len]; for (int i = 0; i < x.Length; i++) x[i] = BitConverter.ToInt16(b, a + i * 2) / 32768f; r.Add(e.Voice(x).ToString("0.00")); } Log(n + "（每次 " + (w.ElapsedMilliseconds / (double)r.Count).ToString("0.0") + " ms）：" + string.Join(" ", r.ToArray())); }
            string[] yes = { "chrome|【电棍】说的道理_哔哩哔哩_bilibili - Google Chrome", "msedge|something - YouTube - Microsoft Edge", "PotPlayerMini64|a.mkv - PotPlayer", "firefox|初音ミク - ニコニコ動画 — Mozilla Firefox" }, no = { "chrome|哔哩哔哩 (゜-゜)つロ 干杯~-bilibili - Google Chrome", "chrome|YouTube - Google Chrome", "msedge|怎么做菜 - 百度搜索 - Microsoft Edge", "cloudmusic|歌名 - 歌手", "AfterFX|a.aep", "explorer|视频" };
            Log("像看视频的认对 " + yes.Count(s => Listen.IsVideo(s.Split('|')[0], s.Split('|')[1])) + " / " + yes.Length + "，不像的认错 " + no.Count(s => Listen.IsVideo(s.Split('|')[0], s.Split('|')[1])) + " / " + no.Length);
            foreach (string n in new[] { "low_inst", "low_talk", "low_song" })
            {
                using (Listen l = new Listen(Path.Combine(Program.Dir, "听人声.bin")) { Quietest = .001f })
                {
                    Pump(1500, () => false); string was = l.Why; ProcessStartInfo i = new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"(New-Object Media.SoundPlayer '" + Path.Combine(dir, n + ".wav") + "').PlaySync()\"") { UseShellExecute = false, CreateNoWindow = true };
                    using (Process q = Process.Start(i)) { Stopwatch w = Stopwatch.StartNew(); double at = -1; string got = "", trace = ""; Pump(25000, () => { if (l.Why != "" && at < 0) { at = w.Elapsed.TotalSeconds; got = l.Why; } if (l.Trace != "") trace = l.Trace; return q.HasExited; }); w.Restart(); Pump(16000, () => l.Why == ""); Log(n + "：放之前「" + was + "」，" + (at < 0 ? "一直没判成有人声" : at.ToString("0.0") + " 秒判成 " + got) + "，放完 " + w.Elapsed.TotalSeconds.ToString("0.0") + " 秒后「" + l.Why + "」；" + trace); }
                }
            }
            Log("减六成："); Speaker s0 = new Speaker(); short[] z = new short[44100 * 3]; s0.Play(z, .5); double g0 = s0.Gain; Speaker.SetDuck(.4); Pump(300, () => false); Log("  正在放的 " + g0 + " → " + s0.Gain + "，没断 " + s0.Playing); Speaker.SetDuck(1); Log("  恢复 " + s0.Gain); s0.Close();
        }
        else if (part == "ears2")   // 声音由别的程序放（自己开的子进程也算自己的，听不见），这里只记每秒判成什么
        {
            using (Listen l = new Listen(Path.Combine(Program.Dir, "听人声.bin")) { Quietest = .001f }) { Stopwatch w = Stopwatch.StartNew(); string was = "-"; int sec = 0; Pump(80000, () => { if (l.Why != was) { was = l.Why; Log("  " + w.Elapsed.TotalSeconds.ToString("0.0") + " 秒 →「" + was + "」 " + l.Trace); } if (w.Elapsed.TotalSeconds > sec) { sec += 6; Log("    " + sec + " " + l.Trace); } return File.Exists(Path.Combine(dir, "ears2.stop")); }); }
        }
        else if (part == "cause")   // 每只来访的都有来由；没过节不追人；隔得够久
        {
            p.CalmUntil = 1e9; Log("刚走一只就再来 " + p.Invite()); p.CalmUntil = 0; Dictionary<string, int> n = new Dictionary<string, int>(); List<Cause> all = p.Causes(); Log("新用户：" + string.Join("，", all.GroupBy(c => c.Kind).Select(g => g.Key + " " + g.Count()).ToArray()));
            p.bonds.Get("炫狗").Grudge = 1; p.bonds.Get("粥").Favor = 1; p.bonds.Get("鹅").Stole = 2; p.bonds.Get("鹅").Love = 5; p.bonds.Get("栗子").Met = 4; p.bonds.Get("栗子").Love = 40; p.bonds.Get("栗子").Last = "吃了主人给的盒子"; p.bonds.Get("鸥").Met = 2; p.bonds.Get("鸥").Love = -40; p.SetMood(20); set.Drop = true; Log("有旧账、心情差：" + string.Join("，", p.Causes().Where(c => c.Kind != "头回").Select(c => c.Kind + " " + c.Who + (c.Hunt ? "（追）" : "") + "「" + c.Words + "」").ToArray())); set.Drop = false;
            foreach (string k in new[] { "串门", "还情", "算账" }) { calm(); set.Drop = true; p.SetMood(55); p.ForceCause = k; p.CalmUntil = 0; Log(k + " 来了 " + p.Invite() + " " + p.Guest); set.Drop = false; string words = ""; Stopwatch w = Stopwatch.StartNew(); int treats = p.Treats; Pump(14000, () => { if (p.WhyCome != null && p.TalkWords != "" && p.WhyCome.EndsWith(p.TalkWords.Replace("\n", ""))) words = p.TalkWords; return words != "" || p.Visit < 0; }); if (k == "串门") Wide(p, png); string line = "  进门说「" + words + "」" + w.Elapsed.TotalSeconds.ToString("0.0") + " 秒"; bool chased = false; Pump(22000, () => { chased |= p.Visit == 6; return p.Visit < 0 || k == "还情" && p.Treats > treats && w.Elapsed.TotalSeconds > 8; }); Log(line + "；追人 " + chased + "，吃到送的 " + (p.Treats - treats) + "，心情 " + p.Mood.ToString("0") + "，做了 " + string.Join(" ", p.Did.ToArray()) + "：" + lines()); p.Did.Clear(); }
            p.ForceCause = null; int mad = 0, like = 0; for (int i = 0; i < 400; i++) { string f = p.TestDecide("哈比虾"); if (f == "急眼") mad++; else if (f.EndsWith("喜欢")) like++; } Log("没过节的 400 次：急眼 " + mad + "，喜欢 " + like);
        }
        else if (part == "mood")   // 红字：位置、一秒就没；各种心情说的话
        {
            p.TestFeel(-5, "韭菜盒子被偷"); Pump(250, () => false); Wide(p, png); Log("红字「" + p.tag.Words + "」，在道理右上 " + (p.tag.Left > p.Left + p.Width / 2 && p.tag.Top < p.Top + p.Height / 2)); Stopwatch w = Stopwatch.StartNew(); Pump(4000, () => !p.tag.Visible); Log("又过 " + (w.ElapsedMilliseconds / 1000.0).ToString("0.00") + " 秒没了（一共应 1 秒）");
            Moods m = new Moods(Path.Combine(Program.Dir, "语音心情.txt")); Log("语音心情 " + string.Join("，", Moods.Names.Select(k => k + " " + m.All.Values.Count(v => v.Contains(k))).ToArray()) + "，看不懂 " + m.Bad.Count + "，没文件 " + string.Join(" ", m.All.Keys.Where(k => p.voice.FileOf(k) == null).ToArray()));
            foreach (double v in new[] { 90.0, 55, 20 }) { p.SetMood(v); Dictionary<string, int> got = new Dictionary<string, int>(); for (int i = 0; i < 60; i++) { said.Clear(); p.Mark("喂它", true); if (said.Count > 0) { int n; got.TryGetValue(said[0], out n); got[said[0]] = n + 1; } } Log(p.MoodLevel + "，喂它：" + string.Join("，", got.OrderByDescending(k => k.Value).Take(8).Select(k => k.Key + " " + k.Value).ToArray())); }
            Picker pk = new Picker(Path.Combine(Program.Dir, "语音")); foreach (string k in new[] { "好", "一般", "差" }) { pk.Mood = k; int only = 0, wrong = 0; List<string> eg = new List<string>(); for (int i = 0; i < 500; i++) { string f = pk.Next(0); if (m.Only(f, k)) only++; if (!m.Fits(f, k)) wrong++; if (i % 60 == 0) eg.Add(Path.GetFileNameWithoutExtension(f)); } Log("随便点，心情" + k + "：专属的 " + only / 5 + "%，说错心情的 " + wrong + "；比如 " + string.Join("｜", eg.ToArray())); }
        }
        else if (part.StartsWith("human"))   // 人情：八种都演一遍
        {
            string[] ks = part == "human" ? Pet.Human.Take(4).ToArray() : Pet.Human.Skip(4).ToArray(); set.Drop = true; p.PalChance = 0; p.Stale = 1e9;
            foreach (string k in ks) { calm(); p.SetMood(k == "安慰" ? 15 : 55); double m0 = p.Mood; int tr = p.Treats; p.ForceHuman = k; p.Preset = "聊过"; p.Summon("炫狗"); p.Fate = "聊过"; p.Preset = null; Pump(9000, () => p.Doing == k); List<string> talk = new List<string>(); int shot = 0; Stopwatch w = Stopwatch.StartNew(); Pump(16000, () => { string s = p.TalkWords; if (s != "" && (talk.Count == 0 || talk[talk.Count - 1] != s)) talk.Add(s); if (w.ElapsedMilliseconds > 2600 && shot++ == 0) Wide(p, Path.Combine(dir, "human_" + k + ".png")); return p.Doing != k; }); p.ForceHuman = null; Pump(2500, () => false); Log(k + "：它说 " + string.Join(" → ", talk.ToArray()) + "；吃到 " + (p.Treats - tr) + "，心情 " + m0.ToString("0") + " → " + p.Mood.ToString("0") + "；道理：" + lines() + "；上回记的「" + p.bonds.Peek("炫狗").Last + "」"); }
        }
        else if (part == "solo")   // 没人管：八样都不出声、演完回原处
        {
            Pump(1500, () => false); foreach (string q in Pet.Quiet) { said.Clear(); double x = p.Left; p.Solo(q); Pump(1500, () => false); Wide(p, Path.Combine(dir, "solo_" + q + ".png")); Stopwatch w = Stopwatch.StartNew(); double far = 0; Pump(14000, () => { far = Math.Max(far, Math.Abs(p.Left - x)); return !p.Posing; }); Pump(200, () => false); Log(q + "：" + (1.5 + w.ElapsedMilliseconds / 1000.0).ToString("0.0") + " 秒，挪了 " + far.ToString("0") + "，回到原处 " + (Math.Abs(p.Left - x) < 4) + "，出声 " + said.Count); }
        }
        else if (part == "layer")   // 道理被点到最上面以后，琴、牌子、转盘还在它前面吗
        {
            Func<System.Windows.Forms.Form, bool> front = f => { for (IntPtr w = GetWindow(p.Handle, 3); w != IntPtr.Zero; w = GetWindow(w, 3)) if (w == f.Handle) return true; return false; };   // 3：往上数一扇
            foreach (string k in new[] { "普通", "刚被点过", "关了总在最前再开" })
            {
                p.ForceShow = true; foreach (Food q in p.foods.ToArray()) q.Close(); p.NextIsCoin(false); p.DropFood(); Food f = p.foods[0]; f.Held = true; f.X = p.Mouth.X; f.Y = p.Mouth.Y; p.TryEat(f); Pump(20000, () => p.keys.Visible); Pump(300, () => false); if (k == "刚被点过") p.BringToFront(); if (k[0] == '关') { p.OnTop(false); Pump(200, () => false); p.OnTop(true); } Pump(300, () => false);
                Log(k + "：琴 " + p.keys.Visible + " 在道理前面 " + front(p.keys)); Wide(p, Path.Combine(dir, "layer_" + k + ".png")); Pump(25000, () => !p.Performing && !p.keys.Visible);
            }
            p.Hovering = true; Pump(3000, () => p.stage.Visible); p.BringToFront(); Pump(200, () => false); Log("「我来弹」牌子 " + p.stage.Visible + " 在前面 " + front(p.stage)); p.Hovering = false; p.AllIn(true); Pump(500, () => p.slot != null); p.BringToFront(); Pump(200, () => false); Log("转盘在前面 " + (p.slot != null && front(p.slot)));
        }
        else if (part == "nine")   // 真按一次 9 和 0。只有这些键已经归它管的时候才按，不会打进别的程序
        {
            p.Hovering = true; Pump(3000, () => p.Armed > 0); Pump(300, () => false); Log("接管 " + p.Armed + " / 28");
            if (p.Armed == 28) foreach (byte h in new byte[] { 0, 0x39, 0x30, 0 }) { p.NoteLog.Clear(); if (h != 0) keybd_event(h, 0, 0, IntPtr.Zero); Pump(150, () => false); keybd_event(0x33, 0, 0, IntPtr.Zero); keybd_event(0x33, 0, 2, IntPtr.Zero); Pump(200, () => false); if (h != 0) { Wide(p, Path.Combine(dir, "hold_" + (char)h + ".png")); keybd_event(h, 0, 2, IntPtr.Zero); } Pump(100, () => false); Log("真的" + (h == 0 ? "什么都不按" : "按住 " + (char)h) + "再敲 3：" + string.Join(" ", p.NoteLog.ToArray())); }
            p.Hovering = false; Pump(2000, () => p.Armed == 0); Log("移开以后占着 " + p.Armed);
        }
        else if (part == "coins")   // 抽奖给货币、图鉴剪影、花货币叫古神
        {
            Log("价钱表里没有的古神：" + string.Join(" ", p.table.Gods.Where(g => !File.ReadAllText(Path.Combine(Program.Dir, "古神价钱.txt")).Contains("\n" + g.Name + " = ")).Select(g => g.Name).ToArray()) + "；写错的行 " + (Purse.Parse("冰块 六十") == null) + "，两种 " + string.Join(",", Purse.Parse("冰块 30 + 轮椅 35").Select(v => "" + v).ToArray()));
            int[] at = { 0, 1, 2, 4 }; int lo = 99, hi = 0; for (int i = 0; i < 4; i++) { int was = p.Coffer[i]; p.ForcePrize = at[i]; if (i == 0) { p.AllIn(true); Pump(2600, () => false); Log("转盘下面写着「" + p.slot.Note + "」"); Wide(p, Path.Combine(dir, "coins_slot.png")); Pump(5000, () => p.slot == null); } else p.TestEarn(at[i]); int got = p.Coffer[i] - was; Log(Purse.Names[i] + " +" + got); }
            for (int i = 0; i < 4000; i++) { int was = p.Coffer[0]; p.TestEarn(0); int got = p.Coffer[0] - was; lo = Math.Min(lo, got); hi = Math.Max(hi, got); } Log("四千次：最少 " + lo + " 最多 " + hi);
            Action<int[]> put = v => { for (int i = 0; i < 4; i++) p.memo["货币 " + Purse.Names[i]] = v[i].ToString(); }; Pump(12000, () => !p.Joyful && !p.Performing); p.bonds.Get("炫狗").Met = 3; p.bonds.Get("鹅").Met = 1;
            string who = "哇袄碎冰冰"; int[] cost = Purse.Price(who); put(cost.Select(v => Math.Max(0, v - 1)).ToArray()); p.OpenDex(); Pump(20000, () => p.Album.Ready); int k = p.Album.Find(who); p.Album.Poke(k); Log("差一个：" + p.Album.Told + "，客人 " + p.Visit); Album(p.Album, png);
            put(cost.Select((v, i) => v + (i == 3 ? 40 : 7)).ToArray()); p.Album.Poke(k); Pump(200, () => false); Log("点第一下：没扣 " + (p.Coffer[3] == cost[3] + 40) + "，没来 " + (p.Visit < 0)); Album(p.Album, Path.Combine(dir, "coins_ask.png"));
            p.Album.Poke(k); Pump(300, () => false); Log("点第二下：" + p.Album.Told + "，来的是 " + p.Visitor + "，剩 " + string.Join(",", p.Coffer.Select(v => "" + v).ToArray()) + "，揭开 " + p.Album.MetAt(k)); Album(p.Album, Path.Combine(dir, "coins_met.png"));
            int o = p.Album.Find("冰棍"); put(new[] { 999, 999, 999, 999 }); p.Album.Poke(o); p.Album.Poke(o); Log("有客人时再叫：" + p.Album.Told + "，没扣 " + (p.Coffer.Sum() == 3996)); Pump(12000, () => p.TalkWords.Contains("攒") || p.TalkWords.Contains("花钱") || p.TalkWords.Contains("钱我")); Log("它进门说：" + p.TalkWords); p.Album.Close();
        }
        else if (part == "sky")   // 快进 200 小时：没人理、平常用、一直玩、老被偷，四种用法各看比例
        {
            foreach (string k in new[] { "没人理", "平常用", "一直玩", "老被偷" }) { double[] all = { 0, 0, 0 }; int turns = 0; string last = ""; double t = 0; Random r = new Random(3); p.ResetSky(); for (; t < 720000; t += .5) { p.TestSky(t, .5); double gap = k == "没人理" ? 1e9 : k == "平常用" ? 600 : k == "一直玩" ? 90 : 240; if (r.NextDouble() < .5 / gap) { int n = r.Next(100); p.TestFeel(k == "老被偷" ? n < 70 ? -5 : n < 75 ? -10 : 6 : n < 60 ? 6 : n < 75 ? 30 : n < 90 ? -5 : -10, null); } string l = p.MoodLevel; all[l == "差" ? 0 : l == "一般" ? 1 : 2] += 1; if (l != last) { turns++; last = l; } } double s = all.Sum(); Log(k + "：很好 " + (all[2] * 100 / s).ToString("0.0") + "%　平常 " + (all[1] * 100 / s).ToString("0.0") + "%　有点急眼 " + (all[0] * 100 / s).ToString("0.0") + "%，平均 " + (t / 60 / turns).ToString("0.0") + " 分钟换一次"); }
        }
        else if (part == "bond")   // 图鉴里：送礼、赔礼、请来、熟了免费、常住要 70
        {
            Action<int> put = v => { foreach (string k in Purse.Names) p.memo["货币 " + k] = v.ToString(); }; put(100); int sum = 0, lo = 99, hi = 0; int[] kinds = { 0, 0, 0, 0 };
            foreach (God g in p.table.Gods) { int k, n = p.CallPrice(g.Name, out k); sum += n; lo = Math.Min(lo, n); hi = Math.Max(hi, n); kinds[k]++; } Log("请来的价钱：平均 " + (sum / (double)p.table.Gods.Count).ToString("0.0") + "，" + lo + "–" + hi + "，四种各 " + string.Join(" ", kinds.Select(x => "" + x).ToArray()));
            string a = "炫狗", b = "鹅"; p.bonds.Get(a).Met = 3; p.bonds.Get(b).Met = 2; p.bonds.Get(b).Love = -40; p.bonds.Get(b).Grudge = 1; p.OpenDex(); Pump(20000, () => p.Album.Ready); p.Album.Poke(p.Album.Find(a)); Album(p.Album, png);
            for (int i = 0; i < 4; i++) { int was = p.Coffer.Sum(); string no = p.Album.Press(0); Log("送礼第 " + (i + 1) + " 次：" + (no ?? "成了") + "，花 " + (was - p.Coffer.Sum()) + "，交情 " + p.bonds.Peek(a).Love); }
            p.Album.Poke(p.Album.Find(b)); Album(p.Album, Path.Combine(dir, "bond_foe.png")); p.Album.Press(0); Log("赔礼：交情 " + p.bonds.Peek(b).Love + "，仇 " + p.bonds.Peek(b).Grudge); Log("没到 70 请常住：" + p.Album.Press(2) + "，常住 " + p.Resident);
            int kind, cost = p.CallPrice(b, out kind), had = p.Coffer[kind]; Log("请来：" + (p.Album.Press(1) ?? "成了") + "，标价 " + cost + "，花 " + (had - p.Coffer[kind]) + "，来的 " + p.Visitor); had = p.Coffer.Sum(); Log("有客人再请：" + p.CallOver(a) + "，没扣 " + (had == p.Coffer.Sum())); Pump(9000, () => p.Visit > 1); Pump(2500, () => false); Log("它说「" + p.TalkWords + "」"); calm();
            p.bonds.Get(a).Love = 45; put(0); int z; Log("熟了标价 " + p.CallPrice(a, out z) + "，一分没有也请来：" + (p.CallOver(a) ?? "成了") + "，来的 " + p.Visitor); p.Album.Poke(p.Album.Find(a)); Album(p.Album, Path.Combine(dir, "bond_pal.png")); calm();
            Log("没钱请不熟的：" + p.CallOver(b) + "；没钱送：" + p.Send(b)); p.bonds.Get(a).Love = 90; p.Album.Poke(p.Album.Find(a)); Log("请常住：" + (p.Album.Press(2) ?? "成了")); Pump(4000, () => false); Log("在屏幕上 " + (p.MateWindow != null)); Album(p.Album, Path.Combine(dir, "bond_bro.png")); p.Album.Press(2); Pump(5000, () => p.MateWindow == null); Log("送走后 " + (p.MateWindow == null) + "，常住 " + (p.Resident ?? "没有")); p.Album.Close();
        }
        else if (part == "bond2")   // 摸、弹琴、拦住道理、拖过去还不熟
        {
            foreach (string k in new[] { "粘人", "暴躁", "胆小", "稳重" })
            {
                string who = p.table.Gods.First(g => p.TemperNamed(g.Name) == k).Name; p.bonds.Get(who).Love = 0; p.Preset = "聊过"; p.Summon(who); p.Fate = "聊过"; p.Preset = null; Pump(15000, () => p.Visit == 8); List<int> l = new List<int>();
                for (int r = 0; r < 4; r++) { for (int i = 0; i < 9; i++) { p.Stroke(who, i % 2 == 0 ? 0 : 60); Pump(60, () => false); } l.Add(p.bonds.Peek(who).Love); if (r == 0) Wide(p, Path.Combine(dir, "bond2_" + k + ".png")); Pump(2600, () => false); } Log("摸" + k + "的 " + who + "：" + string.Join(" → ", l.Select(x => "" + x).ToArray()) + "，「" + p.TalkWords + "」"); calm();
            }
            string s = p.table.Gods.First(g => p.TemperNamed(g.Name) == "神经").Name; p.bonds.Get(s).Love = 0; p.Preset = "聊过"; p.Summon(s); p.Fate = "聊过"; p.Preset = null; Pump(15000, () => p.Visit == 8); for (int i = 0; i < 12; i++) { p.Note(0, i % 7, true); Pump(180, () => false); } Log("弹琴给 " + s + "：交情 " + p.bonds.Peek(s).Love + "，它在 " + p.Doing); Wide(p, Path.Combine(dir, "bond2_琴.png")); Pump(3000, () => false); Log("  「" + p.TalkWords + "」"); calm();
            p.Preset = "阴阳"; p.bonds.Get(s).Love = 0; p.Summon(s); Pump(15000, () => p.Visit == 3); Pump(300, () => false); p.Poke(); Log("道理阴阳时点它：交情 " + p.bonds.Peek(s).Love + "，下场 " + p.Fate); p.Preset = null; calm();
        }
        else if (part == "combo")   // 六种性格各合体一次，中间拍几张
        {
            foreach (string k in new[] { "粘人", "暴躁", "胆小", "贪吃", "神经", "稳重" })
            {
                string who = p.table.Gods.First(g => p.TemperNamed(g.Name) == k).Name; p.bonds.Get(who).Love = 80; int had = p.Combos; p.Preset = "聊过"; p.Summon(who); p.Fate = "聊过"; p.Preset = null; p.Plan.Clear(); p.Plan.Enqueue("合体"); Pump(20000, () => p.Merged); int x0 = p.Left, y0 = p.Top; Stopwatch w = Stopwatch.StartNew(); int shot = 0;
                Pump(12000, () => { if (shot < 5 && w.ElapsedMilliseconds > 500 + shot * 750) { Wide(p, Path.Combine(dir, "combo_" + k + shot + ".png")); shot++; } return !p.Merged; });
                Pump(900, () => false); Log(k + " " + who + "（" + Pet.ComboName(k) + "）：" + (w.ElapsedMilliseconds / 1000.0 - .9).ToString("0.0") + " 秒，做完 " + (p.Combos > had) + "，位置差 " + (p.Left - x0) + "," + (p.Top - y0) + "，心情 " + (int)p.Mood); calm();
            }
        }
        else if (part == "mate")   // 常住：站另一边、抓贼、让客人、铁哥们都不在时不来
        {
            string who = "炫狗"; p.bonds.Get(who).Love = 90; p.bonds.Get(who).Met = 5; Log("住下：" + (p.Stay(who) ?? "成了")); Pump(5000, () => false); Wide(p, png); p.MateNerve = 1; int caught = 0, tries = 4;
            foreach (string t in new[] { "鹅", "冰棍", "哇袄碎冰冰", null }) { p.NextIsCoin(false); p.DropFood(); Pump(5000, () => p.foods.Any(f => f.Landed)); int c0 = p.MateCaught; p.Steal(t); bool there = p.BatPhase >= 0; bool shot = false; Pump(14000, () => { if (!shot && p.MatePhase == 1) { shot = true; Wide(p, Path.Combine(dir, "mate_run.png")); } return p.BatPhase < 0; }); if (p.MateCaught > c0) caught++; Log("小偷 " + (t ?? "随便") + " 来了 " + there + "，抓住 " + (p.MateCaught > c0) + "，盒子还在 " + p.foods.Count); Pump(2500, () => false); foreach (Food f in p.foods.ToArray()) f.Close(); }
            Log("抓住 " + caught + " / " + tries + "，抓住的不算偷过 " + (p.Robber == null || p.StolenToday > 0)); string guest = "鹅"; p.Preset = "聊过"; p.Summon(guest); p.Fate = "聊过"; p.Preset = null; Pump(12000, () => p.Visit == 8); Pump(1500, () => false); Wide(p, Path.Combine(dir, "mate_guest.png")); Log("有客人时还在 " + (p.MateWindow != null) + "，跟客人叠着 " + p.MateWindow.Bounds.IntersectsWith(p.GuestWindow.Bounds)); calm(); Pump(4000, () => p.MateWindow != null); Log("回来 " + (p.MateWindow != null)); p.Stay(who); Pump(5000, () => p.MateWindow == null); Log("送走 " + (p.MateWindow == null));
        }
        else if (part == "even")   // 好感 0：两边都随机，跟心情、性格没关系；铁哥们会来送铜钱的
        {
            set.Drop = true;
            foreach (string k in new[] { "粘人", "暴躁", "胆小" }) foreach (double m in new[] { 20.0, 55, 90 })
            {
                string who = p.table.Gods.First(g => p.TemperNamed(g.Name) == k).Name; Bond b = p.bonds.Get(who); b.Love = 0; b.Grudge = 0; b.Stole = 0; p.SetMood(m); int like = 0, mad = 0; for (int i = 0; i < 2000; i++) { string f = p.TestDecide(who); if (f.EndsWith("喜欢")) like++; else if (f == "急眼") mad++; }
                Dictionary<string, int> got = new Dictionary<string, int>(); for (int i = 0; i < 2000; i++) { string h = p.TestHuman(who) ?? "没事"; int n; got.TryGetValue(h, out n); got[h] = n + 1; } Log(k + " 心情 " + m + "：道理喜欢它 " + like / 20.0 + "%，急眼 " + mad / 20.0 + "%；它 " + string.Join(" ", got.OrderByDescending(x => x.Value).Select(x => x.Key + x.Value / 20.0 + "%").ToArray()));
            }
            p.SetMood(55); string bro = "炫狗"; p.bonds.Get(bro).Love = 85; p.bonds.Get(bro).Met = 4; int kinds = 0, coin = 0; for (int i = 0; i < 400; i++) { List<Cause> all = p.Causes(); double sum = all.GroupBy(c => c.Kind).Sum(g => g.Max(c => c.W)), it = all.Where(c => c.Kind == "送铜钱").Select(c => c.W).DefaultIfEmpty(0).Max(); if (i == 0) Log("有一只铁哥们时，来客里为送铜钱来的占 " + (100 * it / sum).ToString("0") + "%"); kinds++; if (it > 0) coin++; }
            p.memo["合体 " + bro] = "1"; p.ForceCause = "送铜钱"; Log("来了 " + p.Invite(true) + " " + p.Visitor); p.ForceCause = null; Pump(20000, () => p.foods.Any(f => f.Special)); bool saw = p.foods.Any(f => f.Special); Wide(p, png); Pump(4000, () => (p.slot != null)); Log("递了铜钱的 " + saw + "，道理吃了开始抽 " + (p.slot != null) + "，说「" + p.WhyCome + "」"); Log("当天还会再送吗 " + p.Causes().Any(c => c.Kind == "送铜钱"));
        }
        else if (part == "combo2")   // 拖过去、刚好到 70、合体半路被抓、常住的在场
        {
            Action<string, int> come = (w, l) => { p.bonds.Get(w).Love = l; p.memo["合体 " + w] = "1"; p.Preset = "聊过"; p.Summon(w); p.Fate = "聊过"; p.Preset = null; Pump(15000, () => p.Visit == 8); Pump(600, () => false); }; string who = "炫狗"; int had;
            come(who, 10); bool took = p.TestDrop(); Pump(400, () => false); Log("交情 10 拖过去：接住 " + took + "，合体 " + p.Merged + "，说「" + p.TalkWords + "」"); calm();
            come(who, 68); had = p.Combos; p.Love(who, 5); Log("旁边冒字「" + p.HeartWords + "」"); Wide(p, png); Pump(9000, () => p.Merged); Log("刚到 70 自己就合体 " + p.Merged); Pump(8000, () => p.Combos > had); Log("  做完 " + (p.Combos > had)); calm();
            p.Stay("鹅"); Log("交情不够请常住没请成 " + (p.Resident == null)); p.bonds.Get("鹅").Love = 95; p.Stay("鹅"); Pump(3500, () => false); come(who, 80); had = p.Combos; took = p.TestDrop(); Pump(700, () => false); Log("铁哥们拖过去：接住 " + took + "，合体 " + p.Merged + "，常住的还在 " + (p.MateWindow != null)); Wide(p, Path.Combine(dir, "combo2_mate.png")); Pump(8000, () => p.Combos > had); calm();
            come(who, 80); had = p.Combos; if (!p.Merged) p.TestDrop(); Pump(3000, () => p.Merged); Pump(1200, () => false); p.GuestWindow.Close(); p.DropAll(); Pump(500, () => false); Log("半路客人没了：合体 " + p.Merged + "，没算做完 " + (p.Combos == had) + "，道理落回地上 " + (Math.Abs(p.Bottom - wa.Bottom) < 40)); Wide(p, Path.Combine(dir, "combo2_cut.png"));
        }
        else if (part.StartsWith("deeds"))   // 三档交情各自的互动，一样演一遍
        {
            set.Drop = true; p.memo["合体 炫狗"] = "1"; int love = part == "deeds" ? 60 : part == "deeds2" ? 0 : -60; Bond foe = p.bonds.Get("鹅"); foe.Love = -40; foe.Flung = 1;
            foreach (string k in part == "deeds" ? new[] { "击掌", "讨公道", "通风报信" } : part == "deeds2" ? new[] { "猜拳", "比跳高", "搭话" } : new[] { "对骂", "抢地方", "藏盒子", "假送礼" })
            {
                if (k == "讨公道") p.TestRob("鹅"); if (k == "藏盒子") { p.NextIsCoin(false); p.DropFood(); Pump(5000, () => p.foods.Any(f => f.Landed)); }
                p.bonds.Get("炫狗").Love = love; p.bonds.Get("炫狗").Grudge = 0; p.SetMood(55); p.Preset = "聊过"; p.Summon("炫狗"); p.Fate = "聊过"; p.Preset = null; p.Plan.Clear(); p.Plan.Enqueue(k); Pump(15000, () => p.Doing == k); int x0 = p.Left; said.Clear(); List<string> words = new List<string>(); int shot = 0; Stopwatch w = Stopwatch.StartNew(); double m0 = p.Mood; love = p.bonds.Peek("炫狗").Love;
                Pump(26000, () => { if (p.TalkWords != "" && !words.Contains(p.TalkWords)) words.Add(p.TalkWords); if (shot < 4 && w.ElapsedMilliseconds > 900 + shot * 1500) { Wide(p, Path.Combine(dir, "deed_" + k + shot + ".png")); shot++; } return p.Doing != k; });
                Log(k + "：" + (w.ElapsedMilliseconds / 1000.0).ToString("0.0") + " 秒，它说 " + string.Join(" → ", words.Select(x => x.Replace("\n", " ")).ToArray()) + "；道理 " + lines() + "；交情 " + love + " → " + p.bonds.Peek("炫狗").Love + "，心情 " + (int)m0 + " → " + (int)p.Mood + "，挪了 " + (p.Left - x0) + "，记的「" + p.bonds.Peek("炫狗").Last + "」"); love = part == "deeds" ? 60 : part == "deeds2" ? 0 : -60;
                p.DropPrizes(); calm(); foreach (Food f in p.foods.ToArray()) f.Close();
            }
        }
        else if (part == "fall")   // 盒子刷在旁边；掉的时候在同一个位置就接住吃
        {
            set.Drop = true; int over = 0, n = 0; double near = 1e9; p.NextIsCoin(false);
            for (int i = 0; i < 200; i++) { foreach (Food k in p.foods.ToArray()) k.Close(); if (i == 100) { p.Fat = 5; Pump(1500, () => false); } p.NextIsCoin(i % 2 == 0); p.DropFood(); Food f = p.foods[0]; double gap = Math.Max(f.Left - p.Right, p.Left - f.Right); near = Math.Min(near, gap); if (gap < 0) over++; n++; } foreach (Food k in p.foods.ToArray()) k.Close(); Log("刷了 " + n + " 个，压在道理身上的 " + over + "，最近隔 " + (int)near + " 像素"); p.Fat = 0; Pump(3000, () => false);
            p.NextIsCoin(false); p.DropFood(); Food s = p.foods[0]; Pump(6000, () => s.Landed); Pump(500, () => false); Log("掉在旁边的没被吃 " + (!s.IsDisposed && p.Snapped == 0)); foreach (Food k in p.foods.ToArray()) k.Close();
            foreach (double off in new[] { 0, .5, 1.6 }) { int c0 = p.Snapped; p.NextIsCoin(false); p.DropFood(); Food f = p.foods[0]; p.TestMove(f, off); bool shot = false; Pump(5000, () => { if (!shot && f.Bottom > p.Top - 60) { shot = true; Wide(p, Path.Combine(dir, "fall" + off + ".png")); } return f.Landed || f.IsDisposed; }); Log("道理挪到离盒子 " + off + " 个半身宽：接住 " + (p.Snapped > c0) + "，没落地 " + !f.Landed); Pump(20000, () => p.slot == null && !p.Performing && !p.Joyful && p.foods.All(k => k.Landed)); foreach (Food k in p.foods.ToArray()) k.Close(); p.DropPrizes(); }
        }
        else if (part == "stall")   // 电脑卡住：画面停住等一等，不跳过去
        {
            p.voice.Out.Close(); p.Worst = 0; p.Preset = "聊过"; p.Summon("炫狗"); Pump(2500, () => false); Log("古神进场最慢的一拍 " + p.Worst.ToString("0") + " ms"); p.Fate = "聊过"; p.Preset = null; Pump(8000, () => p.Visit == 8);
            p.Plan.Clear(); p.Plan.Enqueue("比跳高"); Pump(9000, () => p.Doing == "比跳高"); Pump(1500, () => false);
            foreach (int ms in new[] { 400, 3000, 6000 }) { int v = p.Visit, gx = p.GuestWindow.Left; string d = p.Doing, w = p.TalkWords; double t0 = p.Now, real = p.Wall; Thread.Sleep(ms); Pump(60, () => false); Log("卡 " + ms + " ms：它的时间走了 " + (p.Now - t0).ToString("0.00") + " 秒（真实 " + (p.Wall - real).ToString("0.00") + "），还在 " + v + "/" + d + " → " + p.Visit + "/" + p.Doing + "，挪了 " + (p.GuestWindow.Left - gx) + "，话还是那句 " + (w == p.TalkWords)); Pump(300, () => false); }
            Pump(16000, () => p.Doing != "比跳高"); Log("卡完接着演到底 " + (p.Doing != "比跳高")); p.DropAll(); p.HurryWork(300); double left = p.WorkLeft; Thread.Sleep(2000); Pump(50, () => false); Log("开工的钟照走：少了 " + (left - p.WorkLeft).ToString("0.0") + " 秒");
        }
        else if (part == "strain")   // 电脑一直忙：先省着画，不排新节目，顺了再恢复
        {
            set.Drop = true; Pump(1000, () => false); string a = p.Using; p.ForceStrain = true; Pump(700, () => p.Strained); p.HurryFood(); Pump(3000, () => false); Log("忙：" + p.Strained + "，画面 " + a + " → " + p.Using + "，掉盒子 " + p.foods.Count);
            p.ForceStrain = false; Pump(2500, () => !p.Strained); Pump(100, () => false); Log("顺了：" + !p.Strained + "，画面 " + p.Using); Pump(7000, () => p.foods.Count > 0); Log("缓过来才掉 " + (p.foods.Count > 0)); p.ForceStrain = null;
            Stopwatch w = Stopwatch.StartNew(); double on = -1, off = -1; Pump(9000, () => { Thread.Sleep(130); if (p.Strained) on = w.ElapsedMilliseconds / 1000.0; return p.Strained; }); w.Restart(); Pump(26000, () => { if (!p.Strained) off = w.ElapsedMilliseconds / 1000.0; return !p.Strained; }); Log("真卡（每拍多 130 ms）" + on.ToString("0.0") + " 秒后省着画，顺了 " + off.ToString("0.0") + " 秒后恢复");
        }
        else return false;
        return true;
    }
}
