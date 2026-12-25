// 说的道理桌宠的台词：会记事的日记、一次能说好几句的台词本
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

// 日记：今天、昨天和一共发生过几次什么事
class Diary
{
    readonly string path; readonly SortedDictionary<string, Dictionary<string, int>> days = new SortedDictionary<string, Dictionary<string, int>>(StringComparer.Ordinal); bool dirty;
    readonly Dictionary<string, int> run = new Dictionary<string, int>(); readonly Dictionary<string, double> at = new Dictionary<string, double>(); readonly List<KeyValuePair<double, string>> log = new List<KeyValuePair<double, string>>();
    public Func<DateTime> Clock = () => DateTime.Now; public Action<string, int> Heard; readonly Dictionary<string, int> past = new Dictionary<string, int>();   // Heard：记一笔就喊一声（委托、奖状靠它）　past：九十天以前的合计
    static readonly string[][] Undo = { new[] { "中奖", "没中" }, new[] { "被偷", "打跑小偷" }, new[] { "扔它", "接住" } };
    // 说给 AI 听的说法
    public static readonly Dictionary<string, string> Told = new Dictionary<string, string> {
        { "点它", "主人戳你" }, { "扔它", "主人把你扔出去" }, { "接住", "主人在半空接住你" }, { "抓到", "你躲鼠标被主人抓到" }, { "喂它", "主人喂你韭菜盒子" }, { "撑了", "你吃撑" }, { "铜钱盒子", "你吃到铜钱韭菜盒子" }, { "中奖", "你转盘中奖" }, { "没中", "你转盘没中" },
        { "挨炸", "你挨原子弹" }, { "被偷", "小偷偷走你的韭菜盒子" }, { "打跑小偷", "主人帮你打跑小偷" }, { "帮忙赶走", "主人帮你赶走追你的古神" }, { "逃掉了", "你被古神追着跑" }, { "气急败坏", "你被点到气急败坏" }, { "喂古神", "主人拿你的韭菜盒子喂古神" },
        { "古神抓贼", "来串门的古神帮你抓住偷盒子的" }, { "古神打掩护", "来串门的古神给小偷打掩护，你的盒子被偷了" }, { "古神递吃的", "古神把捡到的韭菜盒子递给你吃" }, { "弹飞古神", "主人把来串门的古神弹飞" }, { "请走古神", "主人把来串门的古神请走" },
        { "接了委托", "主人替古神接下委托" }, { "办成委托", "主人办成古神托的事" }, { "心愿成了", "主人圆了你的心愿" }, { "评理", "主人给古神评理" }, { "补档", "主人补档重打一首" }, { "看打歌", "主人看你们打歌" }, { "翻译古神语", "主人翻译了古神语" }, { "送走尊尼", "主人吹唢呐送走带节奏的" }, { "看剧", "你和主人看了一集动物园小剧场" }, { "看完一出", "一出小剧场演完" }, { "AI写戏", "你写出一部新戏" },
        { "放大", "主人把你放大" }, { "缩小", "主人把你缩小" }, { "弹完一曲", "主人弹一曲哇袄" },
        { "古神送礼", "古神送你韭菜盒子吃" }, { "古神安慰", "古神专门来安慰你" }, { "古神还赃", "偷过盒子的古神把盒子还给你" }, { "古神赖账", "偷过盒子的古神不认账" }, { "古神显摆", "古神当着你的面吃独食" }, { "古神嘲笑", "古神笑话你" }, { "护食", "古神来讨吃的，你没给" }, { "说重了", "你跟古神道歉和好" } };

    public Diary(string path)
    {
        this.path = path; Disk.Flush(); Disk.Mend(path); if (path == null || !File.Exists(path)) return;
        try
        {
            foreach (string s in File.ReadAllLines(path))
            {
                Match m = Regex.Match(s, @"^\uFEFF?(\d{4}-\d\d-\d\d|以前)：(.*)$"); if (!m.Success) continue;
                Dictionary<string, int> d = m.Groups[1].Value == "以前" ? past : Day(m.Groups[1].Value); foreach (Match k in Regex.Matches(m.Groups[2].Value, @"([^，\s]+) (\d{1,7})")) d[k.Groups[1].Value] = int.Parse(k.Groups[2].Value);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    Dictionary<string, int> Day(string k) { Dictionary<string, int> d; if (!days.TryGetValue(k, out d)) days[k] = d = new Dictionary<string, int>(); return d; }
    static string Key(DateTime d) { return d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture); }
    int Of(DateTime d, string e) { Dictionary<string, int> k; int n; return days.TryGetValue(Key(d), out k) && k.TryGetValue(e, out n) ? n : 0; }
    public int Today(string e) { return Of(Clock(), e); }
    public int Yesterday(string e) { return Of(Clock().AddDays(-1), e); }
    public int Total(string e) { int o; return (past.TryGetValue(e, out o) ? o : 0) + days.Values.Sum(d => { int n; return d.TryGetValue(e, out n) ? n : 0; }); }
    public int Run(string e) { int n; return run.TryGetValue(e, out n) ? n : 0; }
    public double Ago(string e, double t) { double a; return at.TryGetValue(e, out a) ? t - a : 1e9; }

    public DateTime? First() { DateTime d; foreach (string k in days.Keys) if (days[k].Count > 0 && DateTime.TryParse(k, out d)) return d; return null; }
    public int Sum(string e, int n) { return Enumerable.Range(0, n).Sum(i => Of(Clock().AddDays(-i), e)); }
    public int Since(string e) { for (int i = 0; i < 60; i++) if (Of(Clock().AddDays(-i), e) > 0) return i; return 0; }   // 几天没有过了；从来没有过算 0
    public Dictionary<string, int> On(DateTime d) { Dictionary<string, int> k; return days.TryGetValue(Key(d), out k) ? k : new Dictionary<string, int>(); }
    public void Add(string e, double t, int many = 1)
    {
        run[e] = Ago(e, t) < 120 ? Run(e) + 1 : 1; at[e] = t; dirty = true;
        foreach (string[] k in Undo) for (int i = 0; i < 2; i++) if (k[i] == e) run[k[1 - i]] = 0;   // 中一次，连着没中就从头数
        int n = Today(e); Day(Key(Clock()))[e] = n + many; log.Add(new KeyValuePair<double, string>(t, e)); if (log.Count > 60) log.RemoveAt(0); if (Heard != null) Heard(e, many);
    }
    public void Save()
    {
        if (path == null || !dirty) return;
        foreach (string k in days.Where(d => d.Value.Count > 0).Reverse().Skip(90).Select(d => d.Key).ToArray()) { foreach (KeyValuePair<string, int> v in days[k]) { int o; past.TryGetValue(v.Key, out o); past[v.Key] = o + v.Value; } days.Remove(k); }   // 太久的并成一行，「一共」才不会越用越少
        try { Disk.Later(path, (past.Count == 0 ? new string[0] : new[] { "以前：" + string.Join("，", past.Select(k => k.Key + " " + k.Value).ToArray()) }).Concat(days.Where(d => d.Value.Count > 0).Select(d => d.Key + "：" + string.Join("，", d.Value.Select(k => k.Key + " " + k.Value).ToArray()))).ToArray(), Encoding.UTF8); dirty = false; }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    static string List(IEnumerable<KeyValuePair<string, int>> d) { return string.Join("，", d.Where(k => Told.ContainsKey(k.Key)).OrderByDescending(k => k.Value).Select(k => Told[k.Key] + " " + k.Value + " 次").ToArray()); }
    public string Tell(double t)
    {
        StringBuilder s = new StringBuilder(); string now = List(Day(Key(Clock()))), old = List(Day(Key(Clock().AddDays(-1))));
        if (now != "") s.Append("今天：").Append(now).Append("。"); if (old != "") s.Append("昨天：").Append(old).Append("。");
        string[] near = log.Where(k => t - k.Key < 600 && Told.ContainsKey(k.Value)).Select(k => Told[k.Value]).Reverse().Distinct().Take(5).ToArray();
        if (near.Length > 0) s.Append("十分钟内的事，最近的在前：").Append(string.Join("，", near)).Append("。");
        return s.ToString();
    }
}

// 台词本：什么时候、什么情况下，连着说哪几句
class Seg { public short[] Pcm; public string Say, Text; public string[] Acts = new string[0]; }
class Script { public string When, Raw; public Regex After; public List<string[]> If = new List<string[]>(); public List<Seg> Says = new List<Seg>(); public double Said = -1e9; }
class Book
{
    readonly string path; DateTime stamp; double nextLook; public List<Script> All = new List<Script>(); public readonly List<string> Bad = new List<string>();
    static readonly string[] Plain = { "凌晨", "早上", "中午", "晚上", "周末", "工作日", "胖", "饿", "开心", "低落", "一般", "有客人", "没客人", "熟", "仇", "偷过", "喂过", "弹飞过", "追过", "头回", "常客", "有同伴", "来早了", "来晚了", "熬夜" };
    public Book(string path) { this.path = path; Read(); }
    public void Refresh(double t) { if (t < nextLook) return; nextLook = t + 3; if (File.GetLastWriteTimeUtc(path) != stamp) Read(); }
    void Read()
    {
        string[] lines;
        try { DateTime now = File.GetLastWriteTimeUtc(path); lines = File.ReadAllLines(path); stamp = now; }
        catch (IOException) { return; }
        catch (UnauthorizedAccessException) { return; }
        All = new List<Script>(); Bad.Clear();
        foreach (string raw in lines)
        {
            string s = raw.Trim('\uFEFF', ' ', '\t', '\u3000'); if (s == "" || s[0] == '#') continue;
            Script k = Parse(s); if (k == null) Bad.Add(s); else All.Add(k);
        }
    }
    static string Part(string s, string key) { Match m = Regex.Match(s, key + @"[:：](.*?)(?=\s+[说字做][:：]|$)"); return m.Success ? m.Groups[1].Value.Trim() : null; }
    public static Script Parse(string s)
    {
        char[] gap = { ' ', '\t', '\u3000' }; Match m = Regex.Match(s, @"^(.+?)\s*(?:\[([^\]]*)\])?\s+=\s*(.+)$"); if (!m.Success) return null;
        Script k = new Script { When = m.Groups[1].Value.Trim(), Raw = s };
        if (Regex.IsMatch(k.When, "^说完[:：]")) { try { k.After = new Regex(k.When.Substring(3)); } catch (ArgumentException) { return null; } k.When = "说完"; }
        foreach (string c in m.Groups[2].Value.Split(gap, StringSplitOptions.RemoveEmptyEntries))
        {
            Match n = Regex.Match(c, @"^(第|每|满|连着|一共|几率)(\d{1,6})次?$"), d = Regex.Match(c, @"^(刚才|今天有|今天没|昨天有|昨天没|客人|性格|同伴|走向)[:：](.+)$");
            if (n.Success) k.If.Add(new[] { n.Groups[1].Value, n.Groups[2].Value });
            else if (d.Success) k.If.Add(new[] { d.Groups[1].Value, d.Groups[2].Value });
            else if (Plain.Contains(c)) k.If.Add(new[] { c, "" });
            else return null;
        }
        foreach (string part in Regex.Split(m.Groups[3].Value, @"\s+>\s+"))
        {
            string act = Part(part, "做"); Seg g = new Seg { Say = Part(part, "说"), Text = Part(part, "字") }; if (act != null) g.Acts = act.Split(gap, StringSplitOptions.RemoveEmptyEntries);
            if (g.Say == null && g.Text == null && g.Acts.Length == 0) return null;
            k.Says.Add(g);
        }
        return k;
    }
}

partial class Pet
{
    public Book book = new Book(Path.Combine(Program.Dir, "台词本.txt")); public Diary diary; readonly Queue<Seg> script = new Queue<Seg>(); double segAt, segDrop, diaryAt, wheelAt = -1; int wheelWay; Trick trick; string lastGuest = "它";
    readonly Dictionary<string, string> actWord = new Dictionary<string, string>(); public readonly List<string> Told = new List<string>();
    public string Unsaid = "";   // 上次为什么没说完
    public bool Scripting { get { return script.Count > 0; } }
    public bool Tricking { get { return trick != null && trick.Visible; } }
    public int TrickFrames { get { return trick == null ? 0 : trick.Frames; } }

    // 出了一件事：记进日记，再看台词本里有没有合适的话。now = 马上说；不然等这会儿的话说完再接
    static readonly string[] GodNews = { "古神抓贼", "古神递吃的", "弹飞古神", "帮忙赶走" };
    public bool Mark(string e, bool now)
    {
        double t = Now; bool near = diary.Ago(e, t) < 180; if (e != "闲着" && e != "出场") diary.Add(e, t);
        if (GodNews.Contains(e) && !Leaving && AiEvent(e)) return true;   // 古神的大事让 AI 说一句，没开或者还在冷却就照台词本来
        return !Leaving && !Sulking && thinking == null && Tell(Fitting(e, Choose(e, null, near)), now);
    }
    // 台词本里没有合适的，或者抽中三成五，就从「语音用法」里挑一条写着这个场合的原声
    public bool OnlyBook;   // 测试用
    Script Fitting(string e, Script s)
    {
        if (OnlyBook || e == "点它" || s != null && (s.If.Any(c => c[0] != "几率") || rnd.Next(100) >= 35)) return s;
        string who = e == "古神来了" && god != null ? voice.Pick(voice.For(e + ":" + god.Name)) : null, f = who != null && rnd.Next(2) == 0 ? who : voice.Pick(voice.For(e)); if (f == null) f = who; if (f == null) return s;
        string n = Path.GetFileNameWithoutExtension(f); return new Script { When = e, Raw = "语音用法 " + n, Says = new List<Seg> { new Seg { Say = n } } };
    }
    // 条件都对上的里面，挑条件最细的；一样细就随便挑。说过的五分钟内不再说
    public Script Choose(string e, string after, bool near)
    {
        Script best = null; int top = -1, same = 0;
        foreach (Script s in book.All)
        {
            if (s.When != e || after != null && !s.After.IsMatch(after)) continue;
            bool exact = s.If.Any(c => c[0] == "第" || c[0] == "每" || c[0] == "连着" || c[0] == "一共");
            if (!exact && Now - s.Said < 300 || !s.If.All(c => Fits(c, e, near))) continue;
            int w = s.If.Count(c => c[0] != "几率") + (exact ? 3 : 0); if (w < top) continue;
            if (w > top) { top = w; same = 0; }
            if (rnd.Next(++same) == 0) best = s;
        }
        return best;
    }
    bool Fits(string[] c, string e, bool near)
    {
        DateTime d = Today(); double t = Now; int n; int.TryParse(c[1], out n);
        switch (c[0])
        {
            case "几率": return rnd.Next(100) < n;
            case "第": return diary.Today(e) == n;
            case "每": return n > 0 && diary.Today(e) % n == 0;
            case "满": return diary.Today(e) >= n;
            case "连着": return diary.Run(e) == n;
            case "一共": return diary.Total(e) == n;
            case "刚才": return c[1] == e ? near : diary.Ago(c[1], t) < 180;
            case "今天有": return diary.Today(c[1]) > 0;
            case "今天没": return diary.Today(c[1]) == 0;
            case "昨天没": return diary.Yesterday(c[1]) == 0;
            case "昨天有": return diary.Yesterday(c[1]) > 0;
            case "客人": return lastGuest == c[1];
            case "性格": return god != null && Temper == c[1];
            case "熟": return god != null && Tie.Love >= 30;
            case "仇": return god != null && Tie.Love <= -20;
            case "偷过": return god != null && Tie.Stole > 0;
            case "喂过": return god != null && Tie.Fed > 0;
            case "弹飞过": return god != null && Tie.Flung > 0;
            case "追过": return god != null && Tie.Chased > 0;
            case "头回": return god != null && Tie.Met <= 1;
            case "常客": return god != null && Tie.Met >= 5;
            case "有同伴": return pal != null;
            case "同伴": return pal != null && (palLink == c[1] || c[1] == "自己人" && Friendly(palLink));   // 同伴:冤家 同伴:一家 同伴:自己人
            case "走向": return fate != null && (c[1] == "喜欢" ? fate == "喜欢" || fate == "互相喜欢" : fate == c[1]);   // 道理这次怎么回：喜欢 阴阳 急眼
            case "有客人": return guest != null;
            case "没客人": return guest == null;
            case "来早了": int? u1 = memo.Usual(false, d); return u1 != null && Memo.Minute(d) < u1 - 50;
            case "来晚了": int? u2 = memo.Usual(false, d); return u2 != null && Memo.Minute(d) > u2 + 70;
            case "熬夜": return tired > 0;
            case "凌晨": return d.Hour < 5;
            case "早上": return d.Hour >= 5 && d.Hour < 10;
            case "中午": return d.Hour >= 11 && d.Hour < 14;
            case "晚上": return d.Hour >= 18;
            case "周末": return d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday;
            case "工作日": return d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday;
            case "胖": return Fat > 1;
            case "饿": return Hunger > 65;
            case "开心": return MoodLevel == "好";
            case "低落": return MoodLevel == "差";
            case "一般": return MoodLevel == "一般";
        }
        return false;
    }
    public bool Tell(Script s, bool now)
    {
        if (s == null) return false;
        s.Said = Now; Told.Add(s.Raw); script.Clear(); foreach (Seg g in s.Says) script.Enqueue(g);
        segAt = Now; segDrop = Now + 14; if (now) Speak(script.Dequeue());
        return true;
    }
    // 它随口说完一句，自己接自己的梗
    void Follow(string file) { if (Heat < 32 && !Scripting && !Leaving && !Sulking) Tell(Choose("说完", file, false), false); }

    static readonly string[] Grunts = { "哼", "嗯", "哦", "哎 (1)", "哎 (2)", "哎 (3)", "唉", "啊 (1)", "啊 (2)" };   // 自己编的话没有原声，先哼一声
    void Speak(Seg s)
    {
        string words = s.Text == null ? null : Fill(s.Text), file = s.Say ?? (words == null ? null : Grunts[rnd.Next(Grunts.Length)]), f = file == null ? null : voice.FileOf(file);
        double len = words == null ? .1 : 1.2 + words.Length * .15; asleep = false;
        Clip c = s.Pcm != null ? new Clip { File = "活字印刷\\这句.wav", Pcm = s.Pcm } : f == null ? null : Decoder.Load(f); if (c != null && c.Error == null) voice.SayClip(new Clip { File = c.File, Pcm = c.Pcm, Text = words }, 1);
        if (words != null) bubble.Say(words, Now, Math.Max(len, c == null ? 0 : c.Seconds), false);
        segAt = Now + len; segDrop = segAt + (c == null ? 0 : c.Seconds) + 14; willDo = null;
        string[] acts = s.Acts.Length > 0 ? s.Acts : s.Say != null ? Sets(s.Say) : null; if (acts != null) foreach (string a in acts) Act(a, true);
    }
    public string Fill(string s)
    {
        s = Regex.Replace(s, @"\{(今天|昨天|一共|连着)[:：]([^}]+)\}", m =>
        {
            string e = m.Groups[2].Value;
            switch (m.Groups[1].Value) { case "今天": return diary.Today(e).ToString(); case "昨天": return diary.Yesterday(e).ToString(); case "一共": return diary.Total(e).ToString(); default: return diary.Run(e).ToString(); }
        });
        return s.Replace("{客人}", lastGuest).Replace("{小偷}", lastThief ?? "小偷").Replace("{同伴}", lastPal).Replace("{天数}", KnownDays.ToString()).Replace("{程序}", watchName).Replace("{几点}", Memo.Clock(memo.Usual(true, Today()) ?? 1200)).Replace("{排队}", string.Join("、", outside.ToArray()));
    }
    void ScriptStep(double t)
    {
        book.Refresh(t); if (t > diaryAt) { diaryAt = t + 30; diary.Save(); }
        if (wheelAt > 0 && t > wheelAt + .7) { wheelAt = -1; if (Idle && !voice.Out.Playing) Mark(wheelWay > 0 ? "放大" : "缩小", true); }
        if (script.Count == 0) return;
        if (t > segDrop) { Unsaid = (voice.Out.Playing ? "在出声 " : "") + (down ? "被按着 " : "") + (Flying ? "飞着 " : "") + (Fleeing ? "在躲鼠标 " : "") + (Scared ? "被追 " : "") + (furyUntil > 0 ? "在发火 " : "") + (heist > 0 ? "追小偷 " : "") + (Heat > 45 ? "红温 " : "") + (Posing ? "动作没完 " : ""); script.Clear(); return; }
        if (t < segAt || voice.Out.Playing || down || Flying || Fleeing || Scared || bomb != null || boom != null || furyUntil > 0 || Heat > 45 || heist > 0 || thinking != null || answer != null || Posing && t < segAt + 1.6) return;
        Speak(script.Dequeue());
    }

    // 身上那层画跟着它走，没得画就收起来
    void TrickStep(double t)
    {
        List<KeyValuePair<string, double[]>> now = poses.Where(k => Trick.Names.Contains(k.Key)).Select(k => new KeyValuePair<string, double[]>(k.Key, new[] { t - k.Value, Math.Min(1, (t - k.Value) / PoseLen[k.Key]) })).ToList();
        if (now.Count == 0 || Leaving) { if (trick != null && trick.Visible) trick.Hide(); return; }
        if (trick == null) { trick = new Trick { Owner = this }; Trick.Box = foodImg; Trick.Chair = wheel; }
        trick.TopMost = set.Top; bool ground = poses.ContainsKey("起浪") || poses.ContainsKey("回城");   // 这两样画在地上，不跟着跳
        trick.Play(t, new PointF((float)(ground ? fx : lookX), (float)(ground ? fy : lookY)), (float)Math.Min(baseH * bodyK, 480 * dpi), now, actWord, fx + baseH * 1.1 > Scr.Bounds.Right ? -1 : 1);
    }

    // 打码：把画好的身子一块一块抹平
    static unsafe void Blur(int* p, int stride, int w, int h, int n)
    {
        for (int y = 0; y < h; y += n)
            for (int x = 0; x < w; x += n)
            {
                int x1 = Math.Min(w, x + n), y1 = Math.Min(h, y + n); uint a = 0, r = 0, g = 0, b = 0, c = 0;
                for (int j = y; j < y1; j += 2) for (int i = x; i < x1; i += 2) { uint v = (uint)p[j * stride + i]; a += v >> 24; r += v >> 16 & 255; g += v >> 8 & 255; b += v & 255; c++; }
                int all = (int)(a / c << 24 | r / c << 16 | g / c << 8 | b / c);
                for (int j = y; j < y1; j++) for (int i = x; i < x1; i++) p[j * stride + i] = all;
            }
    }
}
