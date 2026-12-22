// 自检的后加部分：陪你开工、盯着、坐窗口、跟着打字、记得你、出门打工、图鉴
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

static partial class SelfTest
{
    public static readonly string[] More = { "work", "watch", "perch", "tap", "memo", "out", "dex", "chant", "usage", "ears", "cause", "mood", "human", "human2", "solo", "sky", "ears2", "layer", "coins", "nine", "bond", "bond2", "combo", "mate", "even", "combo2", "deeds", "deeds2", "deeds3", "load1", "fall", "stall", "strain" };
    public static readonly string[] Hooks = "点它 扔它 接住 抓到 喂它 撑了 铜钱盒子 中奖 没中 挨炸 被偷 打跑小偷 帮忙赶走 逃掉了 古神走了 喂古神 气急败坏 放大 缩小 出场 闲着 说完 古神来了 结伴来了 请走古神 弹飞古神 古神抓贼 古神打掩护 古神递吃的 古神送礼 古神安慰 古神还赃 古神赖账 古神显摆 古神嘲笑 护食 说重了 盒子被抢 开工 收工 撂挑子 盯着 盯完了 坐上窗口 掉下窗口 窗口晃 出门打工 打工回来 白跑一趟 今天头回见 熬夜 困死了 你生日 战绩".Split(' ');
    static bool Later(string part, string dir, Pet p, Settings set, List<string> said, Func<string> lines, string png, Rectangle wa)
    {
        Func<bool> floor = () => Math.Abs(p.Bottom - wa.Bottom) <= 3; Action quiet = () => Pump(9000, () => !p.voice.Out.Playing && !p.Posing && !p.bubble.Active(p.Seconds));
        if (part == "work")
        {
            set.Gods = true; for (int i = 0; i < 5; i++) p.CubeWheel(120); p.CubeWheel(-120); Pump(300, () => false); Log("还没开工（刚滚完）" + !p.Working); Pump(2500, () => p.Working); Pump(700, () => false); Wide(p, png);
            Log("开工 " + p.Working + "，剩 " + (p.WorkLeft / 60).ToString("0.0") + " 分（应约 20）：" + lines()); p.CubeWheel(120); Pump(1800, () => false); Log("再滚一格，剩 " + (p.WorkLeft / 60).ToString("0.0") + " 分（应 25）");
            set.Fuss = true; set.Every = 1; p.HurryFuss(); Pump(2500, () => false); Log("开工时来的都在外面：" + string.Join(" ", p.Outside) + "，屋里 " + (p.Guest ?? "没有")); quiet(); set.Fuss = false;
            p.ForceCoinPay = true; said.Clear(); p.HurryWork(.3); Pump(2000, () => p.Blowing); Pump(1500, () => false); Wide(p, Path.Combine(dir, "work1.png")); Log("收工吹唢呐 " + p.Blowing + "，盒子 " + p.foods.Count + "，是铜钱 " + (p.foods.Count > 0 && p.foods[0].Special));
            Pump(6000, () => !p.Blowing); Pump(3000, () => said.Count > 0); Log("收工说：" + lines() + "，今天干了 " + p.diary.Today("干活分钟") + " 分钟"); Pump(20000, () => p.Visit >= 0); Log("排队的进来了 " + p.Guest);
            p.GuestClick(MouseButtons.Right); Pump(8000, () => p.Visit < 0); quiet(); said.Clear(); p.CubeWheel(120); Pump(2500, () => p.Working); quiet(); said.Clear(); p.CubeWheel(-120); Pump(2500, () => !p.Working); Pump(1500, () => said.Count > 0); Log("撂挑子 " + !p.Working + "：" + lines());
        }
        else if (part == "watch")   // 开个小程序忙十秒再闲着，看它喊不喊
        {
            ProcessStartInfo i = new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"$t=Get-Date; while(((Get-Date)-$t).TotalSeconds -lt 12){}; Start-Sleep 90\"") { UseShellExecute = false, CreateNoWindow = true };
            using (Process q = Process.Start(i))
            {
                p.WatchOver(q.Id, "测试"); Pump(9500, () => false); Wide(p, png); Log("盯上了 " + p.Guarding + "：" + lines()); Stopwatch w = Stopwatch.StartNew(); Pump(60000, () => !p.Guarding); Pump(1500, () => false); Log("又过 " + w.ElapsedMilliseconds / 1000 + " 秒喊你（忙到第 12 秒，闲够 20 秒才算）：" + p.bubble.Text + " | " + lines()); Wide(p, Path.Combine(dir, "watch1.png")); if (!q.HasExited) q.Kill();
            }
            Eye e = new Eye(); string s = ""; for (int k = 0; k < 40 && s != "没活"; k++) s = e.Feed(.01, 0); Log("本来就闲着的 → " + s); e = new Eye(); for (int k = 0; k < 60; k++) s = e.Feed(k % 6 == 5 ? .05 : 2, 5); Log("中间偶尔歇一下的 → " + s);
        }
        else if (part == "perch")
        {
            using (Form f = new Form { Text = "测试窗口", StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(wa.Left + wa.Width / 2 - 400, wa.Top + wa.Height / 2, 800, 320), TopMost = true, ShowInTaskbar = false })
            {
                f.Show(); Wins.Own = f.Handle; p.Sit = true; Pump(400, () => false); Log("看得见这个窗口 " + Wins.All().Any(k => k.Key == f.Handle)); p.Put(f.Left + 300, f.Top - 260); p.Throw(0, 0); Pump(6000, () => p.Perched); Pump(1200, () => false);
                Log("掉下来坐上了 " + p.Perched + "，脚离上沿 " + (p.Bottom - Wins.Frame(f.Handle).Top) + "：" + lines()); Wide(p, png); double most = 0; Stopwatch w = Stopwatch.StartNew(); int x0 = f.Left;
                Pump(1600, () => { f.Left = x0 + (int)(Math.Sin(w.ElapsedMilliseconds / 260.0) * 260); most = Math.Max(most, Math.Abs(p.Swing)); return false; }); Snap(p, Path.Combine(dir, "perch1.png")); Log("窗口左右拖，最多歪 " + most.ToString("0") + " 度，还坐着 " + p.Perched + "，横着差 " + (p.Left + p.Width / 2 - f.Left)); Pump(3000, () => false); Log("停下以后歪 " + p.Swing.ToString("0.0")); said.Clear();
                f.WindowState = FormWindowState.Minimized; Pump(1500, () => !p.Perched); Pump(5000, () => floor() && !p.Flying); Log("收起窗口掉到地上 " + (floor() && !p.Perched) + "：" + lines()); f.WindowState = FormWindowState.Normal; Pump(500, () => false);
                p.Put(f.Left + 400, f.Top - 200); p.Throw(0, 1500); int hits = p.Hits; Pump(150, () => false); Pump(7000, () => p.Perched || floor()); Log("使劲砸下来 弹了 " + (p.Hits - hits) + " 次，最后坐着 " + p.Perched);
            }
        }
        else if (part == "tap")
        {
            Stopwatch w = Stopwatch.StartNew(); long next = 0; Pump(3000, () => { if (w.ElapsedMilliseconds > next) { next += 130; p.Tap(); } return false; }); Log("连着打字，伸手了 " + p.Tapping); Wide(p, png); Pump(4000, () => !p.Tapping); Log("停了就收手 " + !p.Tapping);
            for (int i = 0; i < 4; i++) { p.Tap(); Pump(900, () => false); } Log("偶尔按一下不伸 " + !p.Tapping);
        }
        else if (part == "memo")
        {
            DateTime day = new DateTime(2026, 3, 1, 9, 30, 0); p.Today = () => day; Func<int, int, DateTime> at = (d, h) => new DateTime(2026, 3, 1).AddDays(d - 1).AddHours(h);
            for (int d = 1; d <= 6; d++) { for (int h = 10; h <= 25; h += 1) { day = at(d, h); p.memo.Seen(day); } day = at(d, 12); for (int k = 0; k < 90; k++) p.diary.Add("在电脑前", 0); p.diary.Add("干活分钟", 0, 25); }
            day = at(7, 12); Log("平时几点来 " + Memo.Clock(p.memo.Usual(false, day) ?? -1) + "（应 10:00），几点歇 " + Memo.Clock(p.memo.Usual(true, day) ?? -1) + "（应 1:00）"); p.memo["认识"] = "2026-03-01"; Log("认识第 " + p.KnownDays + " 天（应 7）");
            foreach (string k in new[] { "奶龙", "哈基米" }) { Bond b = p.bonds.Get(k); b.Met = 5; b.Stole = k == "奶龙" ? 4 : 0; b.Love = k == "奶龙" ? -30 : 60; b.Flung = 3; } p.memo["生日"] = "03-09"; Log("能提起的：" + string.Join("；", p.Facts().Select(f => string.Join(" / ", f)).ToArray()));
            p.Recall(); Pump(600, () => false); Wide(p, png); Pump(9000, () => said.Count > 1); quiet(); Log("提了一件"); said.Clear();
            day = at(7, 15); p.Minute1(p.Seconds); Log("下午不困 " + (p.Tired == 0)); day = at(7, 25).AddMinutes(40); p.memo["战绩"] = "2026-03-07"; p.Minute1(p.Seconds); Log("比平时晚 40 分 困 " + p.Tired); Pump(4000, () => said.Count > 0); Pump(900, () => false); Snap(p, Path.Combine(dir, "memo1.png")); Log("  " + lines()); quiet(); said.Clear();
            set.Fuss = true; day = at(7, 25).AddMinutes(40); p.Minute1(p.Seconds); Log("开着自己闹，晚 40 分 困 " + p.Tired); day = at(7, 26).AddMinutes(30); p.Minute1(p.Seconds); Log("晚 90 分 困 " + p.Tired); Pump(4000, () => said.Count > 0); Log("  " + lines()); Pump(14000, () => p.Asleep); Log("自己先睡了 " + p.Asleep); set.Fuss = false; p.Poke(); quiet(); said.Clear();
            day = at(8, 14); p.diary.Add("点它", 0, 37); p.diary.Add("喂它", 0, 4); p.diary.Add("中奖", 0, 1); p.diary.Add("没中", 0, 3); p.diary.Add("被偷", 0, 2); p.diary.Add("小偷:奶龙", 0, 2); p.diary.Add("见古神", 0, 5); p.diary.Add("在电脑前", 0, 325); p.diary.Add("干活分钟", 0, 90); p.ShowCard(); Pump(9000, () => p.Board.Visible); Pump(400, () => false); Wide(p, Path.Combine(dir, "memo2.png")); Log("战绩：" + string.Join("；", p.Score().Select(r => string.Join(" ", r)).ToArray())); quiet(); said.Clear();
            if (p.Board != null) p.Board.Until = 0; Pump(600, () => p.Board == null); Log("战绩收起来了 " + (p.Board == null)); Log("打字告诉它生日 " + p.HeardBirthday("我生日是3月14号") + " " + p.memo["生日"] + "，不相干的 " + p.HeardBirthday("我生日过得很没意思")); quiet(); said.Clear();
            day = at(14, 15); p.Minute1(p.Seconds); Pump(1500, () => p.foods.Count == 3); Log("生日 盒子 " + p.foods.Count + "，铜钱 " + p.foods.Count(f => f.Special) + "：" + lines()); Wide(p, Path.Combine(dir, "memo3.png")); p.Minute1(p.Seconds); Log("同一天不再过第二次 " + (p.memo["生日过了"] == "2026"));
            string file = Path.Combine(dir, "memo_test.txt"); File.Delete(file); Memo m = new Memo(file); m["生日"] = "03-14"; m.Seen(day); m.Save(); Memo n = new Memo(file); Log("存盘再读 " + n["生日"] + " " + n["作息 2026-03-14"]);
        }
        else if (part == "out")
        {
            double x0 = p.Left + p.Width / 2.0; p.GoOut(); Pump(1200, () => false); Snap(p, png); Log("出门：" + lines()); Pump(12000, () => p.OutPhase == 2); Pump(400, () => false); Log("走了 " + (p.OutPhase == 2) + "，看不见了 " + !p.Visible); said.Clear();
            p.ComeBack(); Pump(9000, () => !p.Out); Pump(1500, () => false); Log("马上回来：" + p.bubble.Text + " | " + lines() + "，回到原位差 " + (p.Left + p.Width / 2.0 - x0).ToString("0")); quiet(); said.Clear();
            for (int i = 0; i < 3; i++)
            {
                p.GoOut(); Pump(12000, () => p.OutPhase == 2); p.Hours(3600); said.Clear(); p.ComeBack(); Pump(9000, () => !p.Out); Pump(9000, () => p.bubble.Text == p.LastJob); Pump(500, () => false); if (i == 0) Wide(p, Path.Combine(dir, "out1.png"));
                Log("回来：" + lines() + " → " + p.LastJob + "（带回 " + p.LastGift + "，地上 " + p.Gifts.Length + " 件、盒子 " + p.foods.Count + "）"); quiet(); foreach (Food f in p.foods.ToArray()) f.Close();
            }
        }
        else if (part == "dex")
        {
            int k = 0; foreach (God g in p.table.Gods) if (k++ % 3 == 0) { Bond b = p.bonds.Get(g.Name); b.Met = k % 7 + 1; b.Love = k * 37 % 200 - 100; b.Stole = k % 5 == 0 ? 3 : 0; } string tmp = Path.Combine(dir, "saw.txt"); File.Delete(tmp); Bonds w1 = new Bonds(tmp); w1.Get("甲").Saw = true; w1.Get("乙").Last = "来过"; w1.Get("乙").Day = "2026-01-01"; w1.Get("丙").Saw = true; w1.Get("丙").Last = "偷了盒子"; w1.Get("丙").Day = "2026-01-01"; w1.Save(); w1 = new Bonds(tmp); Log("照过面存盘再读 " + w1.Peek("甲").Saw + " " + w1.Peek("乙").Saw + " " + w1.Peek("乙").Last + " " + w1.Peek("丙").Saw + " " + w1.Peek("丙").Last + "；老格式 " + p.bonds.All.Count()); p.memo.Count("带回来 奶茶", 2); p.memo.Count("带回来 冰块", 1); p.OpenDex(); Stopwatch w = Stopwatch.StartNew(); Pump(20000, () => p.Album.Ready); Log("图鉴 " + p.Album.Seen + " / " + p.Album.Count + "，图全出来用了 " + w.ElapsedMilliseconds + " ms"); Pump(400, () => false); p.Album.TopMost = true; Pump(300, () => false);
            using (Bitmap b = new Bitmap(p.Album.Width, p.Album.Height)) { using (Graphics g = Graphics.FromImage(b)) g.CopyFromScreen(p.Album.Location, Point.Empty, b.Size); b.Save(png); p.Album.Roll((int)(1100 * Layered.dpi)); Pump(400, () => false); using (Graphics g = Graphics.FromImage(b)) g.CopyFromScreen(p.Album.Location, Point.Empty, b.Size); b.Save(Path.Combine(dir, "dex1.png")); } p.Album.Close();
        }
        else if (part == "chant")
        {
            Picker pk = new Picker(Path.Combine(Program.Dir, "语音")); int n = 0, g = 0; for (int i = 0; i < 1000; i++) { string f = pk.Next(100); if (f.Contains("\\古神语\\")) n++; else if (f.Contains("\\鬼叫\\")) g++; } Log("全鬼叫时：古神语 " + n + "，鬼叫 " + g); p.Summon("说的道莉"); List<string> heard = new List<string>(); string last = ""; Pump(45000, () => { string s = p.voice.Chant(); return p.Visit < 0; }); Log("串完门 " + (p.Visit < 0));
        }
        else if (part == "usage")   // 新语音用法：场合都认识、文件都在、每条真能被抽到
        {
            Usage u = p.voice.Use; string[] cues = Voice.CueNames, events = Hooks.Concat(p.table.When.Keys).Concat(new[] { "变身" }).ToArray(), special = { "点它", "狂点" };
            Log("用法 " + u.All.Count + " 条，看不懂的行 " + u.Bad.Count + "，没有文件的：" + string.Join(" ", u.All.Keys.Where(n => p.voice.FileOf(n) == null).ToArray()));
            Log("不认识的场合：" + string.Join(" ", u.All.Values.SelectMany(i => i.When).Distinct().Where(w => { string[] k = w.Split(':'); return k.Length == 2 ? !events.Contains(k[0]) || !p.table.Gods.Any(g => g.Name == k[1]) : !cues.Contains(w) && !events.Contains(w) && !p.table.Topics.ContainsKey(w) && !special.Contains(w); }).ToArray()));
            Log("各场合：" + string.Join("，", u.All.Values.SelectMany(i => i.When).GroupBy(w => w).OrderByDescending(g => g.Count()).Select(g => g.Key + " " + g.Count()).ToArray()));
            Picker pk = new Picker(Path.Combine(Program.Dir, "语音")); HashSet<string> calm = new HashSet<string>(), mad = new HashSet<string>(); for (int i = 0; i < 6000; i++) { calm.Add(Path.GetFileNameWithoutExtension(pk.Next(i % 101))); mad.Add(Path.GetFileNameWithoutExtension(pk.Angry())); }
            Log("平时混进不该说的：" + string.Join(" ", calm.Where(n => u.All.ContainsKey(n) && !u.All[n].When.Contains("点它")).ToArray()) + "；急眼混进的：" + string.Join(" ", mad.Where(n => u.All.ContainsKey(n) && !u.All[n].When.Contains("狂点")).ToArray()) + "；该抽到没抽到：" + string.Join(" ", u.All.Values.Where(i => i.When.Contains("点它") && !calm.Contains(i.Name) || i.When.Contains("狂点") && !mad.Contains(i.Name)).Select(i => i.Name).ToArray()));
            Log("分类混进没写的：" + string.Join(" ", p.table.Topics.SelectMany(t => p.voice.Suited(t.Value, t.Key).Select(Path.GetFileNameWithoutExtension).Where(n => u.All.ContainsKey(n) && !u.All[n].When.Contains(t.Key)).Select(n => t.Key + "→" + n)).ToArray()));
            foreach (string e in new[] { "掉下窗口", "没中", "开工", "打跑小偷" }) { Dictionary<string, int> got = new Dictionary<string, int>(); for (int i = 0; i < 60; i++) { said.Clear(); p.Mark(e, true); if (said.Count > 0) { int n; got.TryGetValue(said[0], out n); got[said[0]] = n + 1; } } Log(e + "：" + string.Join("，", got.OrderByDescending(k => k.Value).Select(k => k.Key + " " + k.Value).ToArray())); }
            string[] list = p.Voices(); Log("给 AI 的 " + list.Length + " 句，共 " + list.Sum(s => s.Length) + " 字：" + string.Join("｜", list.Take(12).ToArray())); HashSet<string> all = new HashSet<string>(); for (int i = 0; i < 60; i++) foreach (string s in p.Voices()) all.Add(s.Split('（')[0]); Log("六十次里轮到过的新语音 " + u.All.Keys.Count(all.Contains) + " / " + u.All.Count);
        }
        else return Third(part, dir, p, set, said, lines, png, wa);
        return true;
    }
}
