// 说的道理桌宠：不接 AI 也听得懂人话。能替你办的事（提醒、开工、音量、安静、叫古神……）在本地直接办，不花钱也不用联网；剩下的按真实的状态和旧账回一句
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

static class Words
{
    const string D = "零一二三四五六七八九";
    // 「二十五」「两」「半」「3.5」都认
    public static double? Num(string s)
    {
        s = (s ?? "").Trim().Replace('两', '二').Replace('〇', '零'); double v; if (s == "") return null; if (double.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out v)) return v; if (s == "半") return .5;
        if (s.EndsWith("个半")) { double? w = Num(s.Substring(0, s.Length - 2)); return w == null ? null : w + .5; } s = s.TrimEnd('个'); int all = 0, now = 0; if (s == "") return null;
        foreach (char c in s) { int i = D.IndexOf(c); if (i >= 0) now = i; else if (c == '十') { all += (now == 0 ? 1 : now) * 10; now = 0; } else if (c == '百') { all += (now == 0 ? 1 : now) * 100; now = 0; } else return null; } return all + now;
    }
    const string N = @"[\d.]+|[零一二两三四五六七八九十百]+(?:个半)?|半";
    static readonly Regex Later = new Regex(@"(?<n>" + N + @")\s*个?\s*(?<u>秒钟?|分钟?|小时|钟头)(?<h>半)?\s*(?:以后|之后|过后|后)?"), Clock = new Regex(@"(?<d>今天|今晚|明天|明早|明晚|后天)?\s*(?<p>凌晨|早上|上午|中午|下午|傍晚|晚上)?\s*(?<h>\d{1,2}|[零一二两三四五六七八九十]{1,3})\s*(?:[:：](?<m>\d{2})|[点时](?<m2>半|一刻|三刻|\d{1,2}|[零一二三四五六七八九十]{1,3})?\s*分?)");
    // 从一句话里找出时间。返回去掉时间以后剩下的话；没有时间是 null
    public static string When(string s, DateTime now, out DateTime at)
    {
        at = now; Match m = Later.Match(s); if (m.Success)
        {
            double? n = Num(m.Groups["n"].Value); if (n == null || n <= 0) return null; string u = m.Groups["u"].Value; double sec = n.Value * (u[0] == '秒' ? 1 : u[0] == '分' ? 60 : 3600) + (m.Groups["h"].Success ? u[0] == '分' ? 30 : 1800 : 0); if (sec > 86400 * 7) return null; at = now.AddSeconds(sec); return s.Remove(m.Index, m.Length);
        }
        m = Clock.Match(s); if (!m.Success) return null; double? h = Num(m.Groups["h"].Value), mi = 0; if (m.Groups["m"].Success) mi = Num(m.Groups["m"].Value); else if (m.Groups["m2"].Success) { string k = m.Groups["m2"].Value; mi = k == "半" ? 30 : k == "一刻" ? 15 : k == "三刻" ? 45 : Num(k); }
        if (h == null || mi == null || h > 24 || mi > 59) return null; int hour = (int)h.Value; string d = m.Groups["d"].Value, p = m.Groups["p"].Value + (d.EndsWith("晚") ? "晚上" : d.EndsWith("早") ? "早上" : "");
        if (hour < 12 && (p.Contains("下午") || p.Contains("傍晚") || p.Contains("晚上")) || p.Contains("中午") && hour < 3) hour += 12; at = now.Date.AddMinutes(hour * 60 + mi.Value); if (d.StartsWith("明")) at = at.AddDays(1); else if (d.StartsWith("后")) at = at.AddDays(2);
        else if (at <= now) { if (p == "" && hour < 12 && at.AddHours(12) > now) at = at.AddHours(12); else at = at.AddDays(1); }   // 没说上午下午：挑后面最近的那个
        return s.Remove(m.Index, m.Length);
    }
    // 「3加5乘2」「12*7」：只认加减乘除和括号
    public static double? Sum(string s)
    {
        s = s.Replace("加", "+").Replace("减", "-").Replace("乘以", "*").Replace("乘", "*").Replace("除以", "/").Replace("×", "*").Replace("÷", "/").Replace("（", "(").Replace("）", ")").Replace(" ", ""); Match m = Regex.Match(s, @"[\d.(][\d.+\-*/()]*[\d)]"); if (!m.Success || !Regex.IsMatch(m.Value, @"\d[+\-*/]+\(?\d|\)")) return null; int i = 0; string x = m.Value;
        try { double v = Add(x, ref i); return i == x.Length && !double.IsNaN(v) && !double.IsInfinity(v) ? v : (double?)null; } catch (FormatException) { return null; } catch (IndexOutOfRangeException) { return null; }
    }
    static double Add(string s, ref int i) { double v = Mul(s, ref i); while (i < s.Length && (s[i] == '+' || s[i] == '-')) { char c = s[i++]; double w = Mul(s, ref i); v = c == '+' ? v + w : v - w; } return v; }
    static double Mul(string s, ref int i) { double v = One(s, ref i); while (i < s.Length && (s[i] == '*' || s[i] == '/')) { char c = s[i++]; double w = One(s, ref i); v = c == '*' ? v * w : v / w; } return v; }
    static double One(string s, ref int i) { if (s[i] == '-') { i++; return -One(s, ref i); } if (s[i] == '(') { i++; double v = Add(s, ref i); if (s[i] != ')') throw new FormatException(); i++; return v; } int a = i; while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++; return double.Parse(s.Substring(a, i - a), CultureInfo.InvariantCulture); }
}

partial class Pet
{
    public string LocalSaid; double quietUntil = -1; string chatWas; readonly Dictionary<string, int> chatN = new Dictionary<string, int>(); public bool HushNow { get { return Now < quietUntil; } }
    void Reply1(string a, string b = null, string act = null, string clip = null)
    {
        LocalSaid = a + (b == null ? "" : b); if (mute) return; List<Seg> s = new List<Seg> { new Seg { Say = clip, Text = a, Acts = act == null ? new string[0] : new[] { act } } }; if (b != null) s.Add(new Seg { Text = b }); asleep = false; Tell(new Script { When = "聊天", Raw = "聊天 " + a, Says = s }, true);
    }
    static bool Has(string s, string r) { return Regex.IsMatch(s, r, RegexOptions.IgnoreCase); }
    // 同一类话轮着答，不老是那句
    string Turn1(string key, params string[] s) { int n; if (!chatN.TryGetValue(key, out n)) n = rnd.Next(s.Length); chatN[key] = n + 1; return s[n % s.Length]; }

    // ---- 能替你办的事。办了返回 true ----
    public bool Order(string raw)
    {
        string s = raw.Trim().TrimEnd('。', '！', '!', '~', '，'); if (s.Length > 60 || s == "") return false; DateTime now = Today(), at; Match m; string rest;
        if (Has(s, "取消|不用|删掉|别") && Has(s, "提醒|闹钟|闹铃") && !Has(s, "别忘")) { DateTime only; if (Words.When(s, now, out only) != null) { int had = set.Alarms.RemoveAll(a => a.Hour == only.Hour && a.Minute == only.Minute); string daily = "每天提醒 " + only.ToString("HHmm"); if (memo[daily] != null) { memo[daily] = null; had++; } foreach (KeyValuePair<string, string> k in memo.With("提醒 ").Where(k => k.Key.EndsWith(only.ToString("HHmm"))).ToArray()) memo["提醒 " + k.Key] = null; set.Save(); memo.Save(); Reply1(had == 0 ? only.ToString("HH:mm") + " 本来就没有提醒" : only.ToString("HH:mm") + " 的取消了", null, had == 0 ? "问号" : "跳"); return true; }   // 说了几点就只取消那个
            int n = set.Alarms.Count + memo.With("每天提醒 ").Length; set.Alarms.Clear(); set.Save(); foreach (KeyValuePair<string, string> k in memo.With("提醒 ").ToArray()) memo["提醒 " + k.Key] = null; foreach (KeyValuePair<string, string> k in memo.With("每天提醒 ").ToArray()) memo["每天提醒 " + k.Key] = null; memo.Save(); Reply1(n == 0 ? "本来就没有提醒，你取消了个寂寞" : n + " 个提醒全取消了，睡过了别怪我"); return true; }
        if (Has(s, @"^(我)?(有|还有)?(什么|哪些|几个)(提醒|闹钟|闹铃)|提醒列表")) { string[] l = set.Alarms.Take(4).Select(a => Clock(a, now) + " " + (memo["提醒 " + Stamp(a)] ?? "")).Concat(memo.With("每天提醒 ").Select(k => "每天 " + k.Key.Insert(2, ":") + " " + k.Value)).ToArray(); Reply1(l.Length == 0 ? "没有，你现在自由得很" : string.Join("\n", l)); return true; }
        if ((m = Regex.Match(s, @"每天(.*)")).Success && Has(s, "提醒|叫我|喊我|闹钟|闹铃") && (rest = Words.When(m.Groups[1].Value, now, out at)) != null) { string what = Bare(rest); memo["每天提醒 " + at.ToString("HHmm")] = what == "" ? "到点了" : what; memo["每天响过 " + at.ToString("HHmm")] = now.TimeOfDay >= at.TimeOfDay ? Memo.Day(now) : null; memo.Save(); Reply1("好的，每天 " + at.ToString("HH:mm") + (what == "" ? " 叫你" : " 喊你" + what), "风雨无阻，除非你把我关了", "跳", "好的"); return true; }
        if (Has(s, "提醒|叫我|叫醒|喊我|闹钟|闹铃|别忘了") && (rest = Words.When(s, now, out at)) != null) { string what = Bare(rest); Remember1(at, what); Reply1("好的，" + Clock(at, now) + (what == "" ? " 叫你" : " 喊你" + what), null, "跳", "好的"); return true; }
        if ((m = Regex.Match(s, @"^(?:开工|专注|干活|番茄钟?|陪我(?:干活|学习|工作|写作业))\s*(.*)$")).Success && s.Length < 20) { if (Working) { Reply1("已经在干了，还剩 " + Math.Max(1, (int)(WorkLeft / 60)) + " 分钟"); return true; } double min = 25; if (Words.When(m.Groups[1].Value, now, out at) != null) min = (at - now).TotalMinutes; StartWork((int)Math.Max(5, Math.Min(180, Math.Round(min)))); return true; }
        if (Working && Has(s, "^(收工|不干了|别干了|停工|不学了|休息)")) { GiveUp(); return true; }
        if (Has(s, "^(闭嘴|安静|别吵|别说话|别闹|小点声别闹|嘘)")) { double min = 30; if (Words.When(s, now, out at) != null) min = Math.Min(600, (at - now).TotalMinutes); Quiet1(min); return true; }
        if (HushNow && Has(s, "可以说话|不用安静|出声|解除")) { quietUntil = -1; Reply1("憋死我了", "刚才有八件事想说，全忘了", "跳"); return true; }
        if ((m = Regex.Match(s, @"音量\D{0,4}(\d{1,3})")).Success) { SetVolume(int.Parse(m.Groups[1].Value)); return true; }
        if (Has(s, "^(大声|大点声|声音大|音量大|调大)")) { SetVolume(set.Volume + 20); return true; } if (Has(s, "^(小声|小点声|声音小|音量小|调小|太吵)")) { SetVolume(set.Volume - 20); return true; } if (Has(s, "^静音")) { SetVolume(0); return true; }
        if ((m = Regex.Match(s, @"^(?:把|叫|喊|请|让)\s*(\S{1,8}?)\s*(?:叫来|喊来|请来|过来|来|来玩|出来)(?:一趟|一下|玩|吧)?$")).Success) { string who = FindGod(m.Groups[1].Value); if (who != null) { string no = bonds.Peek(who).Met + bonds.Peek(who).Stole == 0 ? "没见过" + who + "，得去图鉴里花钱请" : CallOver(who); Reply1(no ?? "喊了，" + who + "这就到", null, null); return true; } }
        if (guest != null && Has(s, "^(送客|让它走|请它走|别来了|叫它走)")) { GuestClick(System.Windows.Forms.MouseButtons.Right); return true; }
        if (Has(s, "^(睡觉|去睡|睡吧|你睡)")) { Reply1("那我睡了，有盒子叫我"); After(2.5, () => { if (Idle) { Act("睡觉", true); if (asleep) napTill = Now + 1800; } }); return true; } if (asleep && Has(s, "^(起床|醒醒|别睡|起来)")) { asleep = false; Reply1("醒了醒了，我没睡，我在想事", null, "跳"); return true; }
        if (Has(s, "^(唱|弹|来|放)(一)?(首|曲|个曲|段)|^唱歌|^弹琴|表演(个|一个)?才艺")) { Show(12, true); LocalSaid = "唱"; return true; }
        if ((m = Regex.Match(s, @"^(?:你?给我|来个?|你)?(转圈|跳一?下|跳个?舞|变大|变小|飘起来|冲刺|倒下|变身|回城|闪现|墨镜|皇冠|投降|转轮椅)(?:看看|一下|一个|吧)?$")).Success) { string a = m.Groups[1].Value; a = a.StartsWith("跳") ? a.Contains("舞") ? "扭" : "跳" : a == "投降" ? "白旗:投了" : a; Reply1(Turn1("演", "看好了，就一遍", "这个我熟", "行，不收你钱"), null, a); return true; }
        if ((m = Regex.Match(s, @"^(?:记住|记一下|帮我记|你要记得|记着)[：:，, ]*(.{2,40})$")).Success) { Remind(m.Groups[1].Value, Today()); Reply1("记住了", "忘了算我的，反正我没有脑子", "分析"); return true; }
        if ((m = Regex.Match(s, @"^(?:忘掉|忘了|别记|不要记得?)[：:，, ]*(.{1,20})$")).Success) { int n = Forget(m.Groups[1].Value); Reply1(n > 0 ? "忘了 " + n + " 条，什么来着？" : "我本来就没记这个"); return true; }
        if (Has(s, "^(清空|清掉|忘掉|忘了|删掉)(刚才|刚刚|之前|所有|全部)?(的)?(聊天|对话|聊的)(记录)?$")) { ClearTalk(); Reply1("刚才聊什么来着", "真忘了，你别考我"); return true; }
        if (Has(s, "^(看看|检查)?(有没有|有)?(新版本?|更新)(没有|吗)?$|^检查更新$")) { LookNew(); LocalSaid = "更新"; return true; }
        if (Has(s, "^(战绩|今天(的)?战绩|看战绩)")) { ShowCard(); LocalSaid = "战绩"; return true; } if (Has(s, "^(打开)?(动物园|街坊本|本子|委托|接活)$")) { OpenPad(0); LocalSaid = "本子"; return true; } if (Has(s, "^(打开)?(小卖部|杂货铺|商店|买东西)$")) { OpenPad(3); LocalSaid = "铺子"; return true; } if (Has(s, "^(打开)?图鉴$")) { OpenDex(); LocalSaid = "图鉴"; return true; }
        if (Has(s, "^(去|帮我|给)?(花盆|地里|菜)?浇(一?下)?(水|花|地|菜)")) { string no = WaterAll(); Reply1(no ?? "都浇上了，喝得咕咚咕咚的", null, no == null ? "跳" : null); return true; } if (Has(s, "^(去|帮我)?(收菜|收一?下菜|割韭菜|收韭菜|摘菜)")) { string no = HarvestAll(); if (no != null || !bubble.Active(Now)) Reply1(no ?? "收了，在篮子里"); LocalSaid = "收菜"; return true; }
        if ((m = Regex.Match(s, "^(?:去|帮我)?种(?:点|一盆|盆|个)?(\\S{1,4})$")).Success && Crop.Of(m.Groups[1].Value) != null) { GrowAll(); int i = Array.FindIndex(Land, x => x.Empty); string no = i < 0 ? "三盆都种着呢" : Sow(i, Crop.Of(m.Groups[1].Value).Name); Reply1(no ?? Crop.Of(m.Groups[1].Value).Name + "种下了，记得浇水"); return true; }
        if (Has(s, "^(打开)?(韭菜地|菜地|花盆|灶台|菜谱|做饭|做菜)$")) { OpenPad(Pad.Farm); LocalSaid = "韭菜地"; return true; } if (Has(s, "^(打开|去|来|玩)?(ottomania|OTTOMANIA|音游|打歌|音MAD|音mad|来一首)$|^(去|上|打开?|看看?)?(打)?擂台$")) { OpenPad(Pad.Arena); LocalSaid = "音游"; return true; } if (Has(s, "^(打开|看看?)?(街坊|动物园)?群(聊|里)?$")) { OpenGroup(); LocalSaid = "群"; return true; }
        if (Has(s, "^(猜拳|石头剪刀布|剪刀石头布)")) { Finger(); return true; }
        return false;
    }
    static string Stamp(DateTime d) { return d.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture); }
    static string Bare(string s) { return Regex.Replace(s, @"请|麻烦|帮我|设个?|定个?|提醒一?下?我?|叫醒我?|叫我|喊我|的?闹[钟铃]|别忘了|到时候|记得|^[\s，,的后要去]+|[\s，,。]+$", "").Trim('，', ',', ' ', '。', '的'); }
    void Remember1(DateTime at, string what) { at = at.AddSeconds(at.Second > 0 ? 60 - at.Second : 0); if (what != "") memo["提醒 " + Stamp(at)] = what; memo.Save(); set.Alarms.Add(at); set.Alarms.Sort(); set.Save(); }
    // 响的时候要说的事；说过就删
    string AlarmWords(DateTime when) { string k = "提醒 " + Stamp(when), w = memo[k]; if (w != null) { memo[k] = null; memo.Save(); } return w; }
    double dailyAt = 20; void DailyStep(double t)
    {
        if (t < dailyAt) return; dailyAt = t + 15; DateTime now = Today(); string day = Memo.Day(now); foreach (KeyValuePair<string, string> k in memo.With("提醒 ").Where(k => string.CompareOrdinal(k.Key, Stamp(now.AddDays(-2))) < 0).ToArray()) memo["提醒 " + k.Key] = null;
        foreach (KeyValuePair<string, string> k in memo.With("每天提醒 ").ToArray()) { int hm; if (k.Key.Length != 4 || !int.TryParse(k.Key, out hm)) continue; DateTime at = now.Date.AddMinutes(hm / 100 * 60 + hm % 100); if (at > now || memo["每天响过 " + k.Key] == day) continue; memo["每天响过 " + k.Key] = day; memo.Save(); if ((now - at).TotalMinutes > 30) continue; memo["提醒 " + Stamp(at)] = k.Value; Ring(at); break; }   // 开机晚了半小时以上就不补响
    }
    public void StartWork(int min) { asleep = false; workSet = min; workAt = Now - 1.5; LocalSaid = "开工"; bubble.Say("开工 " + min + " 分钟", Now, 2.2, false); }
    void Quiet1(double min) { quietUntil = Now + min * 60; Hush(); script.Clear(); LocalSaid = "安静"; bubble.Say("行，" + Span((int)Math.Max(1, Math.Round(min))) + "不说话，憋着", Now, 2.4, false); Rest(min * 60); fussAt = Math.Max(fussAt, quietUntil); }
    void SetVolume(int v) { set.Volume = Math.Max(0, Math.Min(100, v)); voice.ApplyVolume(); set.Save(); if (set.Volume == 0) { LocalSaid = "静音"; bubble.Say("（张嘴，没声）", Now, 2, false); } else Reply1("音量 " + set.Volume + Turn1("音量", "，听得见吗", "，再大邻居来了", "，刚刚好")); }
    string FindGod(string s) { s = s.Trim(); return (table.Gods.FirstOrDefault(g => g.Name == s) ?? (s.Length < 2 ? null : table.Gods.Where(g => g.Name.Contains(s) || s.Contains(g.Name)).OrderByDescending(g => bonds.Peek(g.Name).Met).FirstOrDefault()) ?? new God()).Name; }
    string GodIn(string s) { return table.Gods.Where(g => s.Contains(g.Name)).OrderByDescending(g => g.Name.Length).Select(g => g.Name).FirstOrDefault(); }
    void Finger()
    {
        string[] f = { "石头", "剪刀", "布" }; LocalSaid = "猜拳"; AskYou("我没有手，你先出，我看着", f, 0, i => { int me = rnd.Next(3), r = (me - i + 3) % 3; memo.Count("猜拳 " + (r == 0 ? "平" : r == 1 ? "你赢" : "它赢"), 1); memo.Save(); Feel(r == 1 ? -2 : r == 2 ? 4 : 0, "猜拳"); Reply1("我出" + f[me], r == 0 ? "平了，咱俩心有灵犀" : r == 1 ? Turn1("输", "你赢了，我让的", "三局两胜，刚才是热身", "我没有手，出慢了") : Turn1("赢", "看见没，没手都能赢你", "这叫实力", "输给一张脸，什么感觉"), r == 1 ? "抖" : r == 2 ? "跳" : null); });
    }

    // ---- 没接 AI 也能聊：按真实的状态和旧账回一句。总有话说 ----
    public void Gab(string raw)
    {
        string s = raw.Trim(), g = GodIn(s), last = chatWas; chatWas = s; int h = Today().Hour; double? sum;
        if (g != null && Has(s, "关系|怎么样|好不好|认识|是谁|熟|讨厌|喜欢|觉得|欠|偷"))
        {
            Bond b = bonds.Peek(g); if (b.Met + b.Stole + b.Fed == 0) { Reply1(g + "？听过，没见过", "图鉴里花点钱能请来"); return; } string how = b.Love >= Bro ? g + "是我铁哥们，它说话比你好使" : b.Love >= Pally ? "我跟" + g + "挺熟的" : b.Love > -20 ? "跟" + g + "一般，见面点个头" : b.Love > -60 ? g + "？别提它，提了我来气" : g + "跟我是死对头，见一次吵一次";
            Reply1(how, b.Stole > 0 ? "它偷过我 " + b.Stole + " 个盒子，我记着呢" : b.Last != "" ? "上回它" + b.Last.Replace("主人", "你").Replace("道理", "我") : "来过 " + b.Met + " 次，每次都空着手", b.Love < -20 ? "乌云" : null); return;
        }
        if (Has(s, "谁.{0,4}偷|盒子.{0,4}(呢|哪|丢)|小偷")) { int n = diary.Today("被偷"); Reply1(n > 0 ? "今天丢了 " + n + " 个，最近一个是" + (lastThief ?? "没看清是谁") + "拿的" : Locked ? "锁着呢，今天没人敢来" : "今天还没丢，你这么一问我有点慌", n > 0 ? "你下次早点点它" : null, n > 0 ? "乌云" : null); return; }
        if (Has(s, "新鲜事|八卦|新闻|(街坊|园里|动物园).{0,4}(事|怎)|最近.{0,4}(发生|怎么样)")) { News[] k = town.On(Today()).Concat(town.Log.AsEnumerable().Reverse()).Distinct().Take(6).ToArray(); if (k.Length == 0) Reply1("今天园里什么事没有", "太平得我都不习惯"); else { News n = k[rnd.Next(k.Length)]; town.Tell(n); town.Save(); Reply1(n.Text, Turn1("闲话", "你别说是我说的", "我也是听来的", "真假你自己品")); } return; }
        if (Has(s, "委托|有什么事(干|做)|任务|找点事")) { Quest q = quests.Open.FirstOrDefault(); if (q == null) Reply1("现在没人托事，清闲", "闲着也是闲着，点我两下"); else Reply1((q.Mine ? "我自己有个心愿：" : q.Who + "托你") + q.Brief, "现在 " + q.Have + "/" + q.Need + "，加把劲"); return; }
        if (Has(s, "大戏|小剧场|连续剧|剧情|下一集|后来(怎|呢)")) { string b = SagaBrief(false); Reply1(b == null ? "现在没有在播的，等着，园里迟早出事" : b); return; }
        if (Has(s, "饿|吃(了|什么|饭)|盒子")) { Reply1(Fullness > 4 ? "撑着呢，看见盒子都想绕着走" : Hunger > 70 ? "饿得能听见自己笑里有回音" : Hunger > 45 ? "有点饿，不多，就两个盒子那么饿" : "不饿，但是可以吃", "今天吃了 " + eaten + " 个，" + (eaten == 0 ? "零个，你听听这像话吗" : "不算多")); return; }
        if (Has(s, "(你|心情).{0,3}(怎么样|好吗|开心|高兴|还好|如何)|心情")) { string why = felt.Count == 0 ? null : felt[felt.Count - 1].Value.Split('，')[0]; Reply1(Mood > 65 ? "好着呢，看我这个脸，像不高兴吗" : Mood < 40 ? "不怎么样，但是脸长这样，没办法" : "还行，不咸不淡的", why == null ? null : "主要是因为" + why.Replace("你", "你"), Mood > 65 ? "跳" : Mood < 40 ? "乌云" : null); return; }
        if (Has(s, Dark)) { Feel(-1, "担心你"); Reply1("先别一个人待着，给信得过的人打个电话，现在就打", "真撑不住就打 12356，有人接。我只是个桌宠，可你在我这儿很要紧"); return; }   // 这种话不抖机灵
        if (Has(s, "难过|伤心|想哭|emo|崩溃|绝望|不开心|烦死|难受|委屈|失恋|分手|被骂")) { Feel(-2, "你不高兴"); Reply1(Turn1("安慰", "谁惹你了，名字给我，我记着", "过来，靠着我，我脸大", "难受就难受会儿，我又不催你"), Turn1("安慰2", "我嘴笨，但是我一直在这儿笑，你看着我笑也行", "晚点吃个盒子，盒子治一切", "天塌下来有我这张脸顶着"), "爱心"); return; }
        if (Has(s, "累|困|不想(上班|上学|干|学)|加班|熬夜")) { Reply1(h < 6 || h >= 23 ? "这个点了还不睡，你是古神吗" : "累了就歇会儿，活又不会自己跑", working1() ?? Turn1("累", "眼睛离屏幕远点，看我也别凑这么近", "起来走两步，水杯空了吧", "我替你盯着，你去躺十分钟")); return; }
        if (Has(s, "几点|时间")) { Reply1(Today().ToString("H 点 mm") + "，" + (h < 5 ? "该睡了" : h < 11 ? "还早" : h < 14 ? "该吃饭了" : h < 18 ? "再熬熬" : h < 23 ? "天黑了" : "真不早了")); return; } if (Has(s, "(今天|明天).{0,3}(几号|星期|周几|日子)")) { DateTime d = Today().AddDays(s.Contains("明天") ? 1 : 0); Fete f = Fete.On(d); Reply1(d.ToString("M 月 d 号") + "，周" + "日一二三四五六"[(int)d.DayOfWeek] + (f == null ? "" : "，" + f.Name), d.DayOfWeek == DayOfWeek.Monday ? "周一，节哀" : null); return; }
        if (Has(s, "记得我|了解我|我是谁|我叫什么")) { string[] k = Recalls("", 40); if (k.Length == 0) Reply1("你是喂我的那个", "别的你没说过，说「记住：」我就记"); else Reply1("你跟我说过，" + k[rnd.Next(k.Length)], "我记着 " + k.Length + " 条呢"); return; }
        if (Has(s, "认识.{0,4}(多久|几天)|多久了")) { Reply1("第 " + KnownDays + " 天了", KnownDays > 30 ? "你戳了我 " + diary.Total("点它") + " 下，我都算利息了" : "还早，日子长着呢"); return; }
        if (Has(s, "(多少|有).{0,3}(钱|货币|家当|存款)|穷")) { int[] c = Coffer; Reply1(string.Join("，", c.Select((v, i) => Purse.Names[i] + " " + v).ToArray()), c.Sum() > 200 ? "够在街上横着走了" : "够买两根韭菜"); return; }
        if (Has(s, "奖状|成就|认证")) { Reply1("一共 " + Medals + " 个认证，满分 " + Badge.All.Length, "都盖动物园里了"); return; }
        if (Has(s, "骰子|掷")) { int n = rnd.Next(1, 7); Reply1(n + " 点", n == 6 ? "我吹过气的" : n == 1 ? "这骰子不是我的" : null, "转圈"); return; } if (Has(s, "硬币|正面|反面")) { Reply1(rnd.Next(2) == 0 ? "正面" : "反面", "不满意可以重扔，我不说出去", "转圈"); return; }
        Match or = Regex.Match(s, @"^(?:你说|我)?(?:是|该|应该)?(.{1,12}?)还是(.{1,12}?)[?？]?$"); if (or.Success) { string a = or.Groups[1].Value.TrimEnd('呢', '，'), b = or.Groups[2].Value.TrimEnd('呢', '好', '啊'); Reply1(rnd.Next(5) == 0 ? "都行，都不行" : rnd.Next(2) == 0 ? a : b, Turn1("选", "没有理由，直觉", "错了别找我", "我用脸想的"), "分析"); return; }
        if ((sum = Words.Sum(s)) != null) { Reply1(sum.Value.ToString("0.####", CultureInfo.InvariantCulture), Turn1("算", "看我干嘛，对的", "心算，用的是你的电脑", "这题值一个盒子"), "分析"); return; }
        if (Has(s, "笑话|段子|讲个|无聊|没意思")) { Reply1(Joke(), Turn1("笑", "好笑吗，不好笑我先笑了", "笑点在你那边，自己找", "行了，散会")); return; }
        if (Has(s, "天气|下雨|温度")) { Reply1("我看不见窗户，我就看得见你的窗口", "你那儿下没下雨，你自己伸手试试"); return; }
        if (Has(s, "你(是谁|叫什么|是什么)")) { Reply1("我是说的道理", "说的，道理。前两个字是说，后两个字是我", "封神"); return; } if (Has(s, "你.{0,3}(能|会)(干|做|什么)|怎么用|帮助|help")) { Reply1("提醒你、陪你开工、看盒子、弹琴、猜拳、算数，还能替你叫古神", "试试说「二十分钟后提醒我喝水」"); return; }
        if (Has(s, "爱你|喜欢你|可爱|厉害|真棒|好看|牛|聪明|乖")) { Feel(5, "你夸它"); Reply1(Turn1("夸", "你再说一遍，刚才风大", "这话我爱听，展开讲讲", "我知道，但是你说出来我更知道"), null, "爱心"); return; } if (Has(s, "傻|笨|丑|滚|讨厌|垃圾|废物|烦人|sb|有病")) { Feel(-4, "你骂它"); Reply1(Turn1("骂", "你骂吧，我脸皮厚，字面意思的厚", "你说的是我还是镜子", "行，这句我记日记里了"), Mood < 35 ? "今天别想看我转圈" : null, "抖"); return; }
        if (Has(s, "谢谢|多谢|谢了|辛苦")) { Feel(3, "你谢它"); Reply1(Turn1("谢", "客气什么，盒子折现就行", "应该的，我反正也走不了", "记账上了"), null, "扭"); return; } if (Has(s, "对不起|抱歉|我错了")) { Feel(5, "你道歉了"); Reply1("行，原谅你了", "主要是我也忘了因为什么"); return; }
        if (Has(s, "^(早|早上好|早安)")) { Reply1(h < 11 ? "早，今天也别点太狠" : "早？都 " + h + " 点了，你这个早是哪天的早", null, "跳"); return; } if (Has(s, "晚安|睡了|去睡")) { Reply1("睡吧，灯我帮你看着", "梦里别点我"); return; } if (Has(s, "^(你好|在吗|在不在|hi|hello|哈喽|嗨|喂)")) { Reply1(Turn1("在", "在呢，一直在，我又没有腿", "在，有盒子吗", "喊我干嘛，我刚要忙起来"), null, "跳"); return; } if (Has(s, "再见|拜拜|走了|下班")) { Reply1("走吧，关机轻点", "明天见，记得带盒子"); return; }
        if (Has(s, "^(哈|嘿|呵|h|233|笑死|草$|乐)")) { Feel(1, "你笑了"); Reply1(Turn1("跟笑", "你笑什么，说出来让我也笑笑", "笑得没我好看，我天天这么笑", "别笑了，嘴咧到我这么大就收不回去了"), null, "扭"); return; }
        if (Has(s, "(你)?(喜欢|最爱|最讨厌|讨厌)谁")) { string foe = Pals(false).FirstOrDefault(), pal = Pals(true).FirstOrDefault(); if (Has(s, "讨厌")) Reply1(foe == null ? "暂时没有，名单空着，你要不要报名" : foe + "，" + (bonds.Peek(foe).Stole > 0 ? "它偷过我 " + bonds.Peek(foe).Stole + " 个盒子" : "别问，问就是它")); else Reply1(pal == null ? "喜欢盒子，盒子不会跑" : pal + "还行，也就还行", pal == null ? null : "别告诉它"); return; }
        if (Has(s, "(今天|最近|这两天).{0,3}(过得|怎么样|开心|忙)|过得(怎么样|好吗)")) { string d = diary.Tell(Now); Reply1(d == "" ? "今天什么也没发生" : "今天啊，" + Cut1(d, 40), Mood > 65 ? "总的来说，美" : Mood < 40 ? "总的来说，别提了" : "总的来说，凑合"); return; }
        if (Has(s, "帮我(写|做|搬|买|洗|改)")) { Reply1(Turn1("帮忙", "我没有手，你说怎么写", "我出脸，你出力，功劳平分", "行，我精神上帮你写完了"), "真要干活就说「开工 25 分钟」，我陪着"); return; }
        if (Has(s, "为什么|怎么办|怎么|吗[?？]?$|[?？]$")) { Reply1(Turn1("问", "这个问题问得好，下一个问题", "我有答案，但是说出来就没意思了", "你问我，我问谁，问" + (Loved().FirstOrDefault() ?? "转盘") + "吧", "道理我都懂，就是说不出来", "先别急，急也没用，我试过"), last != null && last == s ? "你问两遍了，答案不会变" : null, "问号"); return; }
        string bit = s.Length > 8 ? s.Substring(0, 8) : s; Reply1(Turn1("别的", "「" + bit + "」，有点意思，然后呢", "你接着说，我听着，脸朝你呢", "这话放桌面上说合适吗", "嗯，有道理。我说的是我", "我记下了，记在脸上了", "说得好，但是盒子呢"), rnd.Next(3) == 0 && Hunger > 50 ? "聊半天了，饿了" : null, "扭");
    }
    string working1() { return Working ? "开工还剩 " + Math.Max(1, (int)(WorkLeft / 60)) + " 分钟，撑住" : null; }
    static readonly string[] Jokes = { "两个盒子过马路，一个被车压了，另一个说：哟，变饼了", "我去面试，人家问我特长，我说脸，人家说那是特宽", "小偷偷了我的转盘，三天后还回来了，说一次没中", "我跟镜子猜拳，平了一下午", "有人问我为什么一直笑，我说你先看看你点了我几下", "蚊子叮了我一口，飞走的时候说：全是皮", "我减肥第一天，盒子瘦了", "古神开会，会议纪要就一个字：啊", "轮椅跟我说它想休息，我说你坐会儿，它说它就是坐的", "昨天做梦中了头奖，奖品是再睡五分钟", "医生说我没有心，我说你往下看，我也没有身子" };
    static string Cut1(string d, int most) { if (d.Length <= most) return d; int i = d.LastIndexOfAny(new[] { '，', '；', '。' }, most); return d.Substring(0, i > 8 ? i : most); }
    string Joke() { return Turn1("段子", Jokes); }
}
