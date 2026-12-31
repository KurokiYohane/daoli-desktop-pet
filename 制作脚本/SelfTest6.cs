// 自测：街坊那一摊。words 本地聊天　town 街坊事　quest 每种委托走一遍　saga 每出戏演到完　shop 杂货铺　week 快进几天　mind 记性和 AI 办事（假接口）
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

static partial class SelfTest
{
    static void Run6(Pet p, double sec, Func<bool> stop) { double end = p.Now + sec; for (int i = 0; p.Now < end && !stop(); i++) { p.Skip(Step6); if (i % 40 == 0) Application.DoEvents(); } }
    static double Step6 = .05; static int bad6; static void Must(bool ok, string s) { if (!ok) bad6++; Log((ok ? "对  " : "错  ") + s); }
    static bool Later6(string part, string into, Pet p, Settings set)
    {
        bad6 = 0; double t0 = p.Now; DateTime from = new DateTime(2026, 3, 11, 14, 0, 0); double skew = 0; if (new[] { "words", "town", "quest", "saga", "shop", "mind" }.Contains(part)) p.Today = () => from.AddSeconds(p.Now - t0 + skew);
        if (part == "words")
        {
            set.Drop = set.Fuss = set.Gods = false; Action<string, string> say = (q, want) => { p.LocalSaid = null; p.Ask(q, null, true); string a = p.LocalSaid ?? "（没接话）走着 " + p.Leaving + " 怄气 " + p.Sulking + " 心情 " + p.Mood + "，气泡 " + p.bubble.Words; bool ok = p.LocalSaid != null && (want == null || System.Text.RegularExpressions.Regex.IsMatch(a, want)); Must(ok, q + " → " + a.Replace("\n", " / ")); Run6(p, 12, () => false); };
            say("20分钟后提醒我喝水", "14:2\\d.*喝水|喝水"); say("明天早上8点叫我", "8:00|08:00"); say("晚上10点半提醒我吃药", "22:30.*吃药"); say("每天22点提醒我睡觉", "每天 22:00.*睡觉"); say("半小时后叫我", "14:3\\d"); Log("定了 " + set.Alarms.Count + " 个：" + string.Join("，", set.Alarms.Select(a => a.ToString("MM-dd HH:mm")).ToArray()));
            say("有什么提醒", "喝水"); say("取消晚上10点半的提醒", "22:30 的取消"); int left = set.Alarms.Count; Must(left == 3, "只取消了那一个，还剩 " + left); say("取消提醒", null); Must(set.Alarms.Count == 0, "都取消了");
            say("音量30", "30"); Must(set.Volume == 30, "音量真的是 " + set.Volume); say("记住：我喜欢吃辣", null); say("你记得我什么", "吃辣"); say("忘掉吃辣", "忘了 1"); foreach (string s in new[] { "你好", "在吗", "今天几号", "现在几点", "12*8等于几", "吃火锅还是烧烤", "讲个笑话", "你真可爱", "你好丑", "谢谢", "我好累", "我失恋了", "你是谁", "你叫什么", "饿不饿", "晚安", "为什么天是蓝的", "有多少钱", "炫狗怎么样", "明天天气怎么样", "哈哈哈哈", "帮我写作业", "asdfgh", "。。。", "你喜欢谁", "今天过得怎么样", "街坊有什么新鲜事", "对不起", "再见", "你会什么", "帮助" }) say(s, null);
            if (p.Working) p.HurryWork(0); Run6(p, 40, () => !p.Working && !p.Blowing); p.TestResume(20); p.ForceAnswer = 0; Run6(p, 60, () => p.Working); Must(p.Working && p.WorkLeft > 17 * 60 && p.WorkLeft <= 20 * 60, "重启以后接着干，还剩 " + (int)(p.WorkLeft / 60) + " 分"); p.HurryWork(0); Run6(p, 40, () => !p.Working && !p.Blowing);
            p.Ask("去睡", null, true); Run6(p, 20, () => p.Asleep); Run6(p, 200, () => !p.Asleep); Must(p.Asleep, "叫它睡就真睡着"); p.Ask("起床", null, true); Must(!p.Asleep, "叫得醒"); Run6(p, 5, () => false);
            p.TestResume(-5); Run6(p, 8, () => false); Must(!p.Working && !p.Asking, "过了点的不再问"); p.ForceAnswer = null;
            string w0 = null; int same = 0; for (int i = 0; i < 6; i++) { p.Ask("嗯嗯今天路上看见一只猫" + i, null, true); if (p.LocalSaid == w0) same++; w0 = p.LocalSaid; Run6(p, 9, () => false); } Must(same == 0, "连说六句没有重样的回话"); p.Ask("安静10分钟", null, true); Must(p.HushNow, "安静了"); Run6(p, 660, () => false); Must(!p.HushNow, "十分钟后又能说了"); p.Ask("开工25分钟", null, true); Run6(p, 6, () => false); Must(p.Working, "开工了"); Log("错了 " + bad6 + " 处"); return true;
        }
        if (part == "town")
        {
            for (int d = 0; d < 40; d++) { skew = d * 86400.0; for (int i = 0; i < 3; i++) { News n = p.MakeNews(p.Today()); if (n == null) { bad6++; continue; } if (d < 5) Log(n.Day.Substring(5) + " " + n.Text + "（" + n.Change + "，现在 " + p.TieOf(n.A, n.B) + "）"); if (n.Text.Contains("{") || n.A == n.B) { bad6++; Log("错  " + n.Text); } } }
            List<string[]> ties = p.town.Pairs.ToList(); Log("四十天后 " + ties.Count + " 对有往来，最好 " + string.Join(" ", ties.First()) + "；深交 " + ties.Count(k => int.Parse(k[2]) >= 40) + "，结仇 " + ties.Count(k => int.Parse(k[2]) <= -40) + "；新闻留着 " + p.town.Log.Count + " 条，剧本写错 " + p.town.Bad.Count); foreach (string b in p.town.Bad) Log("错  " + b);
            foreach (string s in new[] { "2026-01-01", "2026-02-16", "2026-02-17", "2026-03-03", "2026-06-19", "2026-09-25", "2026-12-25" }) { Fete f = Fete.On(DateTime.Parse(s)); Log(s + " " + (f == null ? "平常日子" : f.Name)); } Log("错了 " + bad6 + " 处"); return true;
        }
        if (part == "quest")
        {
            set.Drop = set.Gods = set.Sit = true; set.Fuss = false; p.PalChance = 0; foreach (string n in new[] { "炫狗", "奶龙", "鱼大嘴", "说的道莉" }) { p.bonds.Get(n).Met = 3; p.bonds.Get(n).Love = 30; }
            foreach (Job j in Job.All.Where(k => !k.Mine))
            {
                p.DropAll(); p.memo["托事"] = null; foreach (Quest o in p.quests.All.ToArray()) p.quests.Drop(o); p.ForceJob = j.Kind; p.ForceAnswer = 0; string who = p.quests.All.Count == 0 && j.Foe ? "鱼大嘴" : "炫狗"; p.bonds.Get("鱼大嘴").Love = -30; if (!p.Summon(who)) { Must(false, j.Kind + "：没来"); continue; }
                string d0 = null; List<string> did = new List<string>(); Run6(p, 120, () => { string d = p.Visit + (p.Doing ?? "") + "<" + p.Fate1 + ">"; if (d != d0) { d0 = d; did.Add(((int)p.Now) + ":" + d); } return p.quests.All.Count > 0 || p.Guest != who; }); Quest q = p.quests.All.FirstOrDefault(); if (q == null) { Log("跳过 " + j.Kind + "：" + who + " 在 " + p.Visit + " 做 " + p.Doing + " 听 " + p.TalkWords + " 贼 " + p.Thief + " 做过 " + string.Join("｜", did.ToArray())); continue; } int had = p.Coffer.Sum(); p.ForceJob = null; p.Counts(q.Event, q.Need); Must(q.Done, j.Kind + "：" + q.Who + " " + q.Brief + " " + q.Have + "/" + q.Need);
                Run6(p, 500, () => p.quests.All.Count == 0); Must(p.quests.All.Count == 0 && p.Coffer.Sum() >= had + q.Pay, "   谢礼到了 " + (p.Coffer.Sum() - had) + "（说好 " + q.Pay + "）");
            }
            p.DropAll(); foreach (Job j in Job.All.Where(k => k.Mine)) { p.bubble.Hush(p.Now); foreach (Quest o in p.quests.All.ToArray()) p.quests.Drop(o); p.Hunger = 50; p.ForceJob = j.Kind; bool on = p.Wish(Memo.Day(p.Today())); Quest q = p.quests.All.FirstOrDefault(); if (q == null) { Log("跳过心愿 " + j.Kind + " " + on); continue; } Run6(p, 10, () => false); int had = p.Coffer.Sum(); p.Counts(q.Event, q.Need); Run6(p, 40, () => p.quests.All.Count == 0); Must(p.quests.All.Count == 0 && p.Coffer.Sum() >= had + q.Pay, "心愿 " + j.Kind + "：「" + q.Say + "」" + q.Brief); }
            Log("错了 " + bad6 + " 处"); return true;
        }
        if (part == "saga")
        {
            set.Gods = true; set.Drop = set.Fuss = false; p.PalChance = 0; foreach (string n in new[] { "炫狗", "奶龙", "鱼大嘴", "说的道莉" }) { p.bonds.Get(n).Met = 3; p.bonds.Get(n).Stole = 1; p.bonds.Get(n).Love = 30; } p.bonds.Get("鱼大嘴").Love = -30;
            p.CalmUntil = 0; Must(p.SagaBad.Count == 0 && p.Sagas.Count >= 10, "读到 " + p.Sagas.Count + " 出，写错 " + string.Join("；", p.SagaBad.ToArray())); foreach (Saga s in p.Sagas) { HashSet<string> to = new HashSet<string>(s.Parts.SelectMany(e => e.Ways).Select(w => w.To)); foreach (Episode e in s.Parts.Skip(1)) if (!to.Contains(e.Id)) Must(false, s.Name + " 第" + e.Id + "集没人走得到"); }
            string only = Environment.GetEnvironmentVariable("PET_SAGA"); foreach (Saga s in p.Sagas.Where(x => string.IsNullOrEmpty(only) || only.Split(',').Contains(x.Name)).ToArray()) foreach (int pick in new[] { 0, 1 })
            {
                p.DropAll(); p.ForceAnswer = pick; bool ok = p.StartSaga(s.Name); int parts = 0; string at = null; double start = p.Now; List<string> path = new List<string>(); string seen = null;
                for (int i = 0; i < 9 && p.memo["连载"] != null; i++) { skew += 20 * 3600; at = p.memo["连载"].Split('|')[1]; path.Add(at); p.DropAll(); p.CalmUntil = 0; if (!p.Invite()) { Run6(p, 20, () => false); p.CalmUntil = 0; if (!p.Invite()) { Must(false, s.Name + " " + at + " 请不来人：" + p.WhyNot); break; } } string now = p.memo["连载"], d0 = null; List<string> did = new List<string>(); Run6(p, 260, () => { string d = p.Visit + (p.Doing ?? "") + "<" + p.Fate1 + ">" + p.Thief; if (d != d0) { d0 = d; did.Add(((int)p.Now) + ":" + d); } if (did.Count > 3 && p.Guest == null) return true; if (p.OnAir != null) seen = p.OnAir; return p.memo["连载"] != now; }); if (p.memo["连载"] == now) { Must(false, s.Name + " 第" + at + "集没演成 " + string.Join("｜", did.ToArray())); break; } parts++; }
                Must(ok && p.memo["连载"] == null && parts > 0, "《" + s.Name + "》选" + (pick + 1) + "：" + string.Join("→", path.ToArray()) + "，演了 " + ((p.Now - start) / 60).ToString("0.0") + " 分钟"); p.memo["连载"] = null;
            }
            Log("错了 " + bad6 + " 处"); return true;
        }
        if (part == "shop")
        {
            set.Drop = set.Gods = true; set.Fuss = false; Must(p.Shop("香炉") != null, "没钱买不了：" + p.Shop(Pet.Goods[0].Name)); foreach (Good g in Pet.Goods) { p.DropAll(); Run6(p, 2, () => false); p.memo["货币 " + Purse.Names[g.Kind]] = "999"; int cost9 = p.PriceOf(g); string no = p.Shop(g.Name); int paid = 999 - p.Coffer[g.Kind]; Must(no == null ? paid == cost9 : paid == 0, g.Name + "：" + (no ?? "买成了") + "，花了 " + paid + (g.Wear ? "，头上 " + p.Wearing : "")); Run6(p, 3, () => false); if (g.Wear) { int c9 = p.Coffer[g.Kind]; p.Shop(g.Name); Must(p.Wearing == null && p.Shop(g.Name) == null && p.Coffer[g.Kind] == c9, "   摘了再戴不要钱"); } }
            for (int i = 0; i < Pad.Tabs.Length; i++) { List<PadRow> r = p.PadRows(i); Must(r.Count > 0, Pad.Tabs[i] + " " + r.Count + " 行：" + string.Join("｜", r.Take(4).Select(x => x.Title + (x.Right == "" ? "" : " " + x.Right)).ToArray())); } Log("错了 " + bad6 + " 处"); return true;
        }
        if (part == "pics")   // 看一眼画面：街坊本五页、每顶帽子、提问牌。只存自己的窗口，不截桌面
        {
            set.Fuss = set.Gods = set.Drop = false; Pump(2500, () => false); foreach (string n in Purse.Names) p.memo["货币 " + n] = "999"; p.bubble.Hush(0);
            for (int i = 0; i < Pad.Tabs.Length; i++) { p.OpenPad(i); Album(p.PadWindow, Path.Combine(into, "pad" + i + ".png")); } p.PadWindow.Close();
            Good[] hats = Pet.Goods.Where(g => g.Wear).ToArray(); int W = 260, H = 380; using (Bitmap sheet = new Bitmap(W * 7, H * 3)) using (Graphics g = Graphics.FromImage(sheet))
            {
                g.Clear(Color.FromArgb(120, 150, 170)); Action<int, Layered[]> put = (i, l) => { Point o = new Point(p.Left + p.Width / 2 - W / 2, p.Bottom - H + 6); g.SetClip(new Rectangle(i % 7 * W, i / 7 * H, W, H)); foreach (Layered x in l) if (x != null && x.Visible) using (Bitmap b = x.Picture()) if (b != null) g.DrawImageUnscaled(b, i % 7 * W + x.Left - o.X, i / 7 * H + x.Top - o.Y); };
                for (int i = 0; i < hats.Length; i++) { p.Shop(hats[i].Name); Pump(600, () => false); p.bubble.Hush(0); Pump(250, () => false); put(i, new Layered[] { p, p.HatWindow }); } p.Shop(hats[hats.Length - 1].Name); sheet.Save(Path.Combine(into, "hats.png"));
            }
            string[] fresh = Directory.GetFiles(Path.Combine(Program.Dir, "新素材", "古神"), "*.pet"); if (fresh.Length > 0) using (Bitmap sheet = new Bitmap(fresh.Length * 150, 480)) using (Graphics g = Graphics.FromImage(sheet))
            {
                g.Clear(Color.FromArgb(120, 150, 170)); for (int i = 0; i < fresh.Length; i++) using (Animation a = new Animation(fresh[i])) for (int k = 0; k < 3; k++) { a.Seek(k * .9, 300); using (Bitmap b = a.Now.ToBitmap()) { float z = Math.Min(145f / b.Width, 155f / b.Height); g.DrawImage(b, i * 150, k * 160, b.Width * z, b.Height * z); } }
                sheet.Save(Path.Combine(into, "gods.png")); Log(string.Join(" ", fresh.Select(f => Path.GetFileNameWithoutExtension(f)).ToArray()));
            }
            p.Ask("猜拳", null, true); Pump(500, () => p.AskWindow != null); Pump(400, () => false); using (Bitmap b = p.AskWindow.Picture()) b.Save(Path.Combine(into, "ask.png")); Log("画完 " + hats.Length + " 顶"); return true;
        }
        if (part == "week")   // 每天开机几段，数一数这几天都发生了什么。PET_DAYS　PET_SOAK 每段几分钟
        {
            int days = Env("PET_DAYS", 5), soak = Env("PET_SOAK", 25), feed = Env("PET_FEED", 60); set.Drop = set.Fuss = set.Gods = true; set.Every = Env("PET_EVERY", 5); p.ForceStrain = false; p.PalChance = .3; p.ForceAnswer = -1; Step6 = .1; int[] at = { 9, 14, 21 };
            for (int d = 0; d < days; d++)
            {
                int a0 = p.Asked, n0 = p.NewsMade; string done0 = p.diary.Total("办成委托") + "/" + p.diary.Total("接了委托"); int m0 = p.Medals, c0 = p.Coffer.Sum(); List<string> why = new List<string>(); string g0 = null;
                foreach (int h in at) { DateTime b = new DateTime(2026, 2, 14).AddDays(d).AddHours(h); double s0 = p.Now, nf = s0 + feed; p.Today = () => b.AddSeconds(p.Now - s0); Run6(p, soak * 60, () => { double t = p.Now; if (feed > 0 && t > nf) nf = t + (p.TestFeed() ? feed : 5); if (p.Guest != g0) { g0 = p.Guest; if (g0 != null && p.WhyCome != null) why.Add(p.WhyCome.Split('：')[0]); } return false; }); }
                Log(p.Today().ToString("M/d") + " 客 " + why.Count + "（" + Tally(why) + "）；问你 " + (p.Asked - a0) + "，新闻 " + (p.NewsMade - n0) + "，办成/接下 " + done0 + "→" + p.diary.Total("办成委托") + "/" + p.diary.Total("接了委托") + "，集数 " + p.Aired + "，奖状 +" + (p.Medals - m0) + "，家当 " + c0 + "→" + p.Coffer.Sum() + "，心情 " + p.Mood.ToString("0") + " 饿 " + p.Hunger.ToString("0"));
            }
            int[] l = p.Loves; Log("好感 " + l.Length + " 只，平均 " + l.Average().ToString("0.0") + "，≤-20 " + l.Count(v => v <= -20) + "，≥30 " + l.Count(v => v >= 30) + "；奖状 " + string.Join("、", p.memo.With("奖状 ").Select(k => k.Key).ToArray())); return true;
        }
        if (part == "mind")
        {
            string dir = Path.GetDirectoryName(report); set.Drop = set.Fuss = set.Gods = false; File.WriteAllLines(Pet.MemoPath, new[] { "主人叫小明", "主人养了一只橘猫" }, Encoding.UTF8); for (int i = 0; i < 40; i++) Pet.Remind("第" + i + "件事：买了" + (char)('甲' + i * 7) + (char)('子' + i * 11), p.Today()); Pet.Remind("主人养了两只橘猫", p.Today()); string[] r = Pet.Recalls("橘猫今天又拆家了", 14); Must(r.Length == 14 && r.Contains("主人养了两只橘猫") && !r.Contains("主人养了一只橘猫"), "同一件事换成新的，聊到猫想得起来"); Must(r.Contains("主人叫小明"), "称呼常带着"); Must(Pet.Forget("橘猫") == 1 && Pet.Forget("我") == 0, "忘得掉，一个字的不乱删");
            List<string> bad = new List<string>(); string first = File.ReadAllText(Path.Combine(Program.Dir, "连续剧.txt")).Replace("\r", ""); int a = first.IndexOf("\n《") + 1, b = first.IndexOf("\n《", a); string one = first.Substring(a, b - a); Must(Pet.Check("好的，剧本如下\n" + one, bad, new string[0]) != null, "剧本前面有废话也认 " + string.Join("；", bad.ToArray())); bad.Clear(); Must(Pet.Check(one.Replace("+8", "+800"), bad, new string[0]) == null, "数字太大不收：" + bad.FirstOrDefault());
            string f = Path.Combine(dir, "mind.ini"); File.Delete(f); p.ai = new AiConfig(f); p.ai.Save(new AiPick { Site = "DeepSeek", Url = "http://127.0.0.1:" + Environment.GetEnvironmentVariable("PET_AI_PORT") + "/v1", Model = "a-model", Key = "k" });
            Action<string, bool> ask = (q, typed) => { p.Ask(q, null, typed); Pump(8000, () => !p.Thinking); Run6(p, 14, () => p.Asking); }; int al = set.Alarms.Count; ask("办事测试", true); Must(set.Alarms.Count == al + 1 && p.Handled.Count == 1, "AI 定上了提醒 " + string.Join("，", p.Handled.ToArray())); Must(p.bubble.Words.Contains("行") || p.LastAnswer.Contains("行"), "嘴上说的是 AI 那句：" + p.LastAnswer);
            ask("办事测试", false); Must(set.Alarms.Count == al + 1, "不是主人打的字不办事"); ask("选择测试", true); Must(p.Asking, "弹出按钮"); p.ForceAnswer = 1; Run6(p, 1, () => false); Pump(8000, () => !p.Thinking); Must((p.LastAsk ?? "").Contains("我选「乙」"), "点了就接着聊：" + p.LastAsk); p.ForceAnswer = null; Run6(p, 10, () => false);
            string s1 = p.LastSystem; p.Ask("再来", null, true); Pump(8000, () => !p.Thinking); Must(s1.Split('\u0001')[0] == p.LastSystem.Split('\u0001')[0] && s1.Split('\u0001')[0].Length > 2000, "开头 " + s1.Split('\u0001')[0].Length + " 字每次一样，能缓存；后面变的 " + s1.Split('\u0001')[1].Length + " 字");
            HashSet<string> topics = new HashSet<string>(); string was = null; int same = 0; for (int i = 0; i < 40; i++) { string t = p.Topic1(); if (t == was) same++; was = t; topics.Add(t.Substring(0, Math.Min(8, t.Length))); } Log("四十次话头 " + topics.Count + " 种，连着一样 " + same + " 次"); p.ai.Save(new AiPick { Site = "DeepSeek", Url = "http://127.0.0.1:1/v1", Model = "a-model", Key = "k" }); p.LocalSaid = null; ask("你好啊", true); Must(p.OffLine && p.LocalSaid != null, "断网了用本地的话顶上：" + p.LocalSaid); Log("错了 " + bad6 + " 处"); return true;
        }
        return false;
    }
}
partial class Pet { public string Fate1 { get { return fate + " 计划 " + string.Join(",", plan.ToArray()); } } public string WhyNot { get { return "Tied " + Tied() + " Busy " + Busy + " Scared " + Scared + " calm " + (calmUntil - Now) + " due " + SagaDue() + " hour " + Today(); } } }
