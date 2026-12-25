// 说的道理桌宠：AI 的脑子。记得住人、接得上昨天的话、能顺手办事、会自己挑话头，断网了也不哑
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

// AI记忆.txt：一行一条，新的前面带日子「2026-12-22｜主人养了一只猫」，老版本没有日子的照样认
class Memory1
{
    public string Day = "", Text; public static Memory1 Read(string s) { Match m = Regex.Match(s, @"^\uFEFF?(\d{4}-\d\d-\d\d)[｜|](.+)$"); return m.Success ? new Memory1 { Day = m.Groups[1].Value, Text = m.Groups[2].Value.Trim() } : new Memory1 { Text = s.Trim('\uFEFF', ' ') }; }
    public override string ToString() { return (Day == "" ? "" : Day + "｜") + Text; }
    static HashSet<string> Pairs(string s) { s = Regex.Replace(s, @"[\s，。！？、,.!?「」：:\d一二两三四五六七八九十]|主人", ""); HashSet<string> h = new HashSet<string>(); for (int i = 0; i + 1 < s.Length; i++) h.Add(s.Substring(i, 2)); return h; }
    // 两句话有多像：共同的两字词占短的那句几成
    public static double Like(string a, string b) { HashSet<string> x = Pairs(a), y = Pairs(b); int least = Math.Min(x.Count, y.Count); return least == 0 ? 0 : (double)x.Count(y.Contains) / least; }
    public static int Shared(string a, string b) { HashSet<string> y = Pairs(b); return Pairs(a).Count(y.Contains); }
}

partial class Pet
{
    // ---- 记性：最多两百条，说到同一件事就换成新的那条；每次只带沾边的和最近的给 AI，不整本塞过去 ----
    const int MemoMost = 200;
    static Memory1[] Mems() { return Memos().Select(Memory1.Read).Where(m => m.Text != "").ToArray(); }
    static void PutMems(IEnumerable<Memory1> m) { try { Disk.Write(MemoPath, m.Reverse().Take(MemoMost).Reverse().Select(k => k.ToString()).ToArray(), Encoding.UTF8); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    public static void Remind(string s, DateTime day)
    {
        s = Regex.Replace(s, @"[\r\n｜|]+", " ").Trim(); if (s == "") return; List<Memory1> old = Mems().ToList(); if (old.Any(m => m.Text == s)) return;
        old.RemoveAll(m => m.Text.Length < s.Length + 8 && Memory1.Like(m.Text, s) >= .75); old.Add(new Memory1 { Day = Memo.Day(day), Text = s }); PutMems(old);
    }
    // 忘掉沾着这几个字的，返回忘了几条
    public static int Forget(string about)
    {
        about = Regex.Replace(about.Trim(), "^(关于|我说的|我的?)|(的事|这件事|这事)$", ""); if (about.Length < 2) return 0; List<Memory1> old = Mems().ToList(); int n = old.RemoveAll(m => m.Text.Contains(about) || Memory1.Like(m.Text, about) >= .8); if (n > 0) PutMems(old); return n;
    }
    public static string[] Recalls(string about, int most)
    {
        Memory1[] all = Mems(); if (all.Length <= most) return all.Select(m => m.Text).ToArray(); int[] near = all.Select(m => Memory1.Shared(m.Text, about)).ToArray();
        return Enumerable.Range(0, all.Length).OrderByDescending(i => Math.Min(4, near[i]) * 100 + (all[i].Text.Contains("叫") && all[i].Text.Length < 10 ? 60 : 0) + i * 50.0 / all.Length).Take(most).OrderBy(i => i).Select(i => all[i].Text).ToArray();   // 沾边的先挑，怎么称呼主人的常带着，剩下挑新的
    }

    // ---- 昨天聊到哪儿：关掉再开，三天内的话还接得上 ----
    static string TalkPath { get { return Path.Combine(Path.GetDirectoryName(MemoPath), "AI聊天.txt"); } } bool talkRead;
    void OpenTalk()
    {
        if (talkRead) return; talkRead = true; if (set.Path == null) return;
        try { if (File.Exists(TalkPath) && DateTime.Now - File.GetLastWriteTime(TalkPath) < TimeSpan.FromDays(3)) { string[] l = File.ReadAllLines(TalkPath); if (l.Length % 2 == 0) talkLog.AddRange(l.Select(s => s.TrimStart('\uFEFF').Replace("\\n", "\n")).Reverse().Take(16).Reverse()); } } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
    void ClearTalk() { talkRead = true; talkLog.Clear(); if (set.Path == null) return; Disk.Flush(); foreach (string f in new[] { TalkPath, TalkPath + ".旧" }) try { File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    void SaveTalk() { if (set.Path == null) return; try { Disk.Later(TalkPath, talkLog.Select(s => (s.Length > 600 ? s.Substring(0, 600) + "…" : s).Replace("\r", "").Replace("\n", "\\n")).ToArray(), Encoding.UTF8); } catch (IOException) { } catch (UnauthorizedAccessException) { } }

    // ---- 它听懂了要办事，就照本地那套口令去办（只认主人亲手打的字）----
    bool mute; public readonly List<string> Handled = new List<string>();
    void Errands(AiReply r)
    {
        foreach (string j in r.Jobs.Take(2)) { mute = true; try { if (!Regex.IsMatch(j, "取消|删掉|退出") && Order(j)) Handled.Add(j); else if (Regex.IsMatch(j, "取消.*(提醒|闹)") && Regex.IsMatch(asked ?? "", "取消|不用|别|删") && Order(j)) Handled.Add(j); } finally { mute = false; } }
        foreach (string f in r.Drop) if (Forget(f) > 0) Handled.Add("忘掉" + f);
    }
    // 它想让主人挑：说完话弹出来
    void Choose(AiReply r) { if (r.Choice == null || Asking || Leaving) return; string[] o = r.Choice; double wait = r.Pcm == null ? 1.5 : r.Pcm.Length / 44100.0; string say = r.Text; After(wait, () => { if (Asking || Leaving || thinking != null) return; AskYou(say, o, 99, i => { if (i < o.Length) Ask("我选「" + o[i] + "」", null, true); }); }); }

    // ---- 自己开口：每天有个数，话头从真发生过的事里挑，不重样 ----
    const int SelfMost = 24;
    bool SelfLeft { get { string[] k = (memo["AI自己开口"] ?? "").Split(' '); int n; return k.Length < 2 || k[0] != Memo.Day(Today()) || !int.TryParse(k[1], out n) || n < SelfMost; } }
    void SelfUsed() { string[] k = (memo["AI自己开口"] ?? "").Split(' '); int n = 0; if (k.Length == 2 && k[0] == Memo.Day(Today())) int.TryParse(k[1], out n); memo["AI自己开口"] = Memo.Day(Today()) + " " + (n + 1); }
    string topicWas = "";
    public string Topic1()
    {
        List<string[]> k = new List<string[]>(); DateTime now = Today(); Action<string, string> add = (id, s) => { if (id != topicWas) k.Add(new[] { id, s }); };
        Memory1[] mem = Mems(); Memory1[] old = mem.Where(m => m.Day != "" && m.Day != Memo.Day(now)).ToArray(); if (old.Length > 0) { Memory1 m = old[rnd.Next(old.Length)]; add("记得", "你想起主人" + (int)(now.Date - DateTime.Parse(m.Day)).TotalDays + " 天前说过的事：「" + m.Text + "」。顺着问一句后来怎么样了，或者拿它打趣，别复述原话"); add("记得", "你想起一件主人的事：「" + mem[rnd.Next(mem.Length)].Text + "」。借它起个话头"); }
        foreach (News n in town.On(now).Take(2)) add("街坊", "动物园里刚传开一件事：" + n.Text + "。拿来跟主人嚼舌根");
        Quest q = quests.Open.OrderByDescending(x => (double)x.Have / x.Need).FirstOrDefault(); if (q != null) add("委托", (q.Mine ? "你有个心愿" : q.Who + "托主人的事") + "：" + q.Brief + "，现在 " + q.Have + "/" + q.Need + "。催一句，或者替它说情");
        string land1 = FarmBrief(); if (land1 != "") add("地", "说一句花盆里的菜：" + land1.Trim()); if (Num1("擂台分") > 0) add("音游", "聊一句 ottomania，吹自己调的音或者嫌弃上回那首：" + RingBrief().Trim()); string saga = SagaBrief(true); if (saga != "") add("小剧场", "聊聊连载的小剧场，猜猜后面怎么演。" + saga.Trim());
        string foe = Pals(false).FirstOrDefault(), pal = Pals(true).FirstOrDefault(); if (foe != null) add("仇", "说一句" + foe + "的坏话，要有来由：" + Ledger(bonds.Get(foe))); if (pal != null) add("友", "念叨一句" + pal + "，想它了，或者吹一吹你俩的交情");
        if (Wearing != null) add("行头", "你头上戴着「" + Wearing + "」，得意或者嫌弃一句"); string day = diary.Tell(Now); if (day != "") add("日记", "从今天的经历里挑一件说：" + day);
        int min = senses.Minutes(Now); if (min > 40) add("久坐", "主人连着用了 " + min + " 分钟电脑，绕着弯劝一句，别说教"); if (Hunger > 60) add("饿", "你饿了，地上有 " + foods.Count + " 个盒子，拐着弯要吃的"); add("闲", "说一句你趴在桌面上这会儿注意到的小事，只许说桌面、钟点、你自己这张脸");
        add("吹", "吹嘘一件你的本事，一听就是假的那种，吹到一半自己圆不回来"); add("歪理", "拿眼前一件小事讲个歪理，讲得一本正经"); add("考", "出一道歪题考主人，一句话问完，别给答案");
        if (k.Count == 0) { topicWas = null; return Topic1(); }   // 只剩上回那个话头，就再说一遍
        string[] r = k[rnd.Next(k.Count)]; topicWas = r[0]; return r[1];
    }

    // 新加的处境：街坊、委托、大戏、行头、节日
    string Around()
    {
        StringBuilder s = new StringBuilder(MindFacts()).Append(GroupBrief()); if (Wearing != null) s.Append("\n你头上戴着「").Append(Wearing).Append("」。"); Fete f = Fete.On(Today()); if (f != null) s.Append("\n今天是").Append(f.Name).Append("。");
        if (Medals > 0) s.Append("\n你俩一共攒了 ").Append(Medals).Append(" 个认证。"); string[] a = set.Alarms.Where(x => x > Today()).OrderBy(x => x).Take(3).Select(x => Clock(x, Today()) + " " + (AlarmWords(x) ?? "闹铃")).ToArray(); if (a.Length > 0) s.Append("\n主人定过：").Append(string.Join("；", a)).Append("。"); return s.ToString();
    }

    // ---- 没接 AI，或者断网了：靠本地这点见识来评 ----
    void Eyeball()
    {
        string app = senses.Program == "" ? null : Senses.Which(table, senses.Program); int min = senses.Minutes(Now), h = Today().Hour; List<string[]> k = new List<string[]>();
        if (h < 5) k.Add(new[] { "都 " + Today().ToString("H:mm") + " 了", "你和月亮，总得有一个先下班" }); if (min > 60) k.Add(new[] { "你盯着屏幕 " + min + " 分钟了", "屏幕都让你盯得不好意思了" }); if (Working) k.Add(new[] { "干活呢，别按我", "还剩 " + Math.Max(1, (int)(WorkLeft / 60)) + " 分钟，撑住" });
        if (app != null) k.Add(new[] { "又是" + app, Turn1("看程序", "我替你数着呢，今天不是头一回了", "它给你发工资吗", "行，这很符合你") }); if (foods.Count > 5) k.Add(new[] { "地上 " + foods.Count + " 个盒子", "你是养我还是开分店" }); if (stolenToday > 2) k.Add(new[] { "今天丢了 " + stolenToday + " 个盒子", "你在旁边看着，下酒呢" });
        k.Add(new[] { Turn1("看你", "你按着我不放", "让我看看你", "我端详了一下"), Turn1("看你2", "有话直说，我脸不能当方向盘", "嗯，像个会点我的人", "五官都在，挺好，比我强，我只有五官") }); string[] r = k[rnd.Next(Math.Max(1, k.Count - 1))]; Reply1(r[0], r[1], "分析");
    }
    void Glance(string words)
    {
        if (words.StartsWith("主人按住你")) { Eyeball(); return; } Match f = Regex.Match(words, @"^锐评一下(这几个文件|这个文件)：([^\n]*)");
        if (f.Success) { string name = f.Groups[2].Value, ext = Path.GetExtension(name.Split('、')[0]).ToLowerInvariant(); int n = name.Split('、').Length; Reply1(n > 1 ? "一次拖来 " + n + " 个，我是垃圾桶吗" : name.Length > 24 ? "这文件名比我脸还长" : "「" + name + "」，我看看", Regex.IsMatch(name, "最终|final|新建|副本|改\\d", RegexOptions.IgnoreCase) ? "叫这个名字的，后面一定还有一版" : ".png.jpg.jpeg.gif.bmp".Contains(ext) && ext != "" ? "图不错，差我一张脸" : ".mp4.mkv.flv.mov".Contains(ext) && ext != "" ? "先说好，片子里有没有我" : ".xlsx.xls.docx.doc.pptx".Contains(ext) && ext != "" ? "上班的东西别往我脸上贴" : ".txt.md.py.cs.js".Contains(ext) && ext != "" ? "字我都认识，凑一块就不认识了" : "收到，放我这儿跟丢了一样安全", "分析"); return; }
        string s = Regex.Replace(words, "^锐评一下：", "").Trim(); int len = s.Length; Reply1(len > 400 ? len + " 个字，你当我是编辑" : len > 60 ? "我看完了，看完了等于没看" : "就这么几个字", len > 400 ? "中间那段删了，前后那段也删了，就好了" : Regex.IsMatch(s, "[!！]{2,}") ? "感叹号先还给人家几个" : Regex.IsMatch(s, "[?？]") ? "问得好，我也想知道" : Turn1("评字", "话糙理不糙，理呢", "有道理，说的是我", "建议配张我的脸一起发"), "分析");
    }

    // ---- 让 AI 给街坊写一出新戏：写完先按剧本格式验一遍，写错退回去改一次，还不行就不要 ----
    public Task<Saga> Writing { get; private set; } public string SagaSaid { get; private set; }
    static string SagaRules() { string[] all = File.ReadAllLines(SagaPath); int a = Array.FindIndex(all, l => l.StartsWith("《")), b = Array.FindIndex(all, a + 1, l => l.StartsWith("《")); return string.Join("\n", all.Take(a).Where(l => l.StartsWith("#")).ToArray()) + "\n\n样例：\n" + string.Join("\n", all.Skip(a).Take((b < 0 ? all.Length : b) - a).ToArray()); }
    public static Saga Check(string raw, List<string> bad, ICollection<string> names)
    {
        Match m = Regex.Match(raw.Replace("\r", ""), @"《[^》\n]{1,12}》\s*\n.*", RegexOptions.Singleline); if (!m.Success) { bad.Add("没有《剧名》那一行"); return null; } string text = Regex.Replace(m.Value, "```.*", "", RegexOptions.Singleline); List<Saga> l = Saga.Read(text.Split('\n'), bad); if (bad.Count > 0 || l.Count != 1) { if (bad.Count == 0) bad.Add("一次只写一出"); return null; }
        Saga s = l[0]; if (names.Contains(s.Name)) bad.Add("剧名和已有的重了：" + s.Name); if (s.Parts.Count < 2 || s.Parts.Count > 8) bad.Add("要 2 到 8 集"); foreach (Match n in Regex.Matches(text, @"[+-](\d+)")) if (int.Parse(n.Groups[1].Value.PadLeft(1, '0').Substring(0, Math.Min(6, n.Groups[1].Length))) > 40) { bad.Add("加减都别超过 40"); break; }   // 写错一个数就把家底改没了，拦住
        if (Regex.IsMatch(text, "(?m)^.{61,}$")) bad.Add("有的台词超过六十个字，气泡放不下"); if (bad.Count > 0) return null; s.Raw = text.Trim(); return s;
    }
    public string WriteSaga(string wish)
    {
        if (!ai.Current.Ready) return "得先接上 AI（右键 → AI 设置）"; if (Writing != null) return "正在写，别催"; AiPick k = ai.Current; string rules = SagaRules(), ties = TownBrief(); string[] names = Sagas.Select(s => s.Name).ToArray();
        string system = "你给桌宠「说的道理」写动物园小剧场的剧本。道理是桌面上一张咧嘴笑的脸，爱吃韭菜盒子，嘴硬心软；古神是动物园里一群会串门的怪东西，各有脾气，爱说古神语（哈比下、欧西给、米浴说的道理、欧内的手好汉）。梗从这些里挑：漏送的韭菜盒子和「缺的营养谁补」、带节奏和给房管、电棍音MAD 和 ottomania（原曲不使用、你调的是牛魔、嘟乐器、凤鸣、尾杀、豪放派婉约派、补档、被低估的神作、第一次参赛不太会做见谅）、红温、哇袄。别用英雄联盟的梗、吹唢呐送走、我喜欢你你喜欢我。好笑靠一本正经地较真和前后照应，不靠喊口号，也不写真人、时政和下流话。\n\n格式必须照下面来，程序要读：\n" + rules + "\n\n只交剧本本身，不要解释，不用 markdown。";
        List<string> talk = new List<string> { "写一出新的，3 到 5 集，至少一处分岔，每集 4 到 7 句台词，每句三十字以内，角色用「= 熟、仇、贪吃」这类条件来选，别写死名字。「开头」那行不写。剧名别和这些重：" + string.Join("、", names) + "。" + (ties == "" ? "" : "可以借街上真有的事：" + ties.Trim()) + (string.IsNullOrEmpty(wish) ? "" : "\n主人点的题：" + wish) };
        SagaSaid = "正在写…"; Writing = Task.Run(() => { for (int i = 0; ; i++) { string raw = AiClient.Say(k, system, talk, null, true); List<string> bad = new List<string>(); Saga s = Check(raw, bad, names); if (s != null) return s; if (i == 1) throw new AiError("写了两遍都不合格式：" + bad[0]); talk.Add(raw); talk.Add("程序读不了：" + string.Join("；", bad.Take(5).ToArray()) + "。改好，整出重新交。"); } });
        return "写着呢，好了喊你";
    }
    void MindStep(double t)
    {
        if (Writing != null && Writing.IsCompleted)
        {
            Task<Saga> w = Writing; Writing = null; if (w.IsFaulted) { SagaSaid = w.Exception.InnerException.Message; return; } Saga s = w.Result; SagaSaid = "写好了《" + s.Name + "》";
            try { File.AppendAllText(AiSagaPath, (File.Exists(AiSagaPath) ? "\r\n" : "# AI 写的小剧场，格式和「连续剧.txt」一样，不想要哪出就整段删掉\r\n\r\n") + s.Raw.Replace("\n", "\r\n") + "\r\n", Encoding.UTF8); sagaLook = 0; memo.Mark("AI写戏", Today()); Diary1("AI写戏"); } catch (IOException) { SagaSaid = "写好了，但是存不下"; return; } catch (UnauthorizedAccessException) { SagaSaid = "写好了，但是存不下"; return; }
            if (!Asking && Idle && !Busy) Reply1("新戏写好了，叫《" + s.Name + "》", "等它们上门，咱们搬板凳看", "跳");
        }
    }
    void Diary1(string e) { diary.Add(e, Now); }
    // 开了「自己开口」的，看完旧戏、歇着的时候，三天写一出
    bool SagaIdea() { DateTime? d = memo.Date("AI写戏"); if (!ai.Self || !ai.Current.Ready || Writing != null || Running() != null || d != null && (Today() - d.Value).TotalDays < 3 || Sagas.Any(s => Times(s) == 0)) return false; WriteSaga(null); return true; }
}
