// 说的道理桌宠：街坊。古神之间的交情会变，每天都有新闻；谁跟谁好、谁跟谁不对付，会影响谁带谁来、谁抓谁、AI 怎么说
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

// 一条街坊事的写法：什么情况下、谁跟谁、交情变多少
class Gossip { public string When, Text; public int Change; }
class News { public string Day, A, B, Text; public int Change; public bool Told; }

class Town
{
    readonly string path, saysPath; DateTime stamp; readonly Dictionary<string, int> ties = new Dictionary<string, int>(); public readonly List<News> Log = new List<News>(); bool dirty;
    public List<Gossip> Says = new List<Gossip>(); public readonly List<string> Bad = new List<string>();
    public static readonly string[] Kinds = { "好友", "一家", "跟班", "冤家", "生人", "贪吃", "暴躁", "胆小", "粘人", "神经", "稳重" };   // 性格的说的是甲

    public Town(string path, string saysPath)
    {
        this.path = path; this.saysPath = saysPath; Refresh(); Disk.Flush(); Disk.Mend(path); if (path == null || !File.Exists(path)) return;
        try
        {
            foreach (string raw in File.ReadAllLines(path))
            {
                string s = raw.TrimStart('\uFEFF'); int v; Match m = Regex.Match(s, @"^交情\|(.+?)\|(.+?)\|(-?\d+)$"); if (m.Success && int.TryParse(m.Groups[3].Value, out v)) { ties[Key(m.Groups[1].Value, m.Groups[2].Value)] = Cut(v); continue; }
                string[] p = s.Split('|'); if (p.Length == 7 && p[0] == "新闻" && int.TryParse(p[4], out v)) Log.Add(new News { Day = p[1], A = p[2], B = p[3], Change = v, Told = p[5] == "1", Text = p[6] });
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    static int Cut(int v) { return Math.Max(-100, Math.Min(100, v)); }
    static string Key(string a, string b) { return string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a; }
    public static int Base(string link) { return link == null ? 0 : link == "一家" ? 60 : link == "冤家" ? -60 : link == "好友" ? 50 : 45; }
    // fixedLink：「古神关系」里写的。还没出过事就是写的那样
    public int Of(string a, string b, string fixedLink) { int v; return ties.TryGetValue(Key(a, b), out v) ? v : Base(fixedLink); }
    public bool Moved(string a, string b) { return ties.ContainsKey(Key(a, b)); }
    // 交情变多了，关系也跟着变：处久了成好友，闹翻了成冤家
    public string Link(string a, string b, string fixedLink)
    {
        int v; if (!ties.TryGetValue(Key(a, b), out v)) return fixedLink;
        if (fixedLink == "冤家") return v >= 30 ? "好友" : v > -20 ? null : "冤家"; if (fixedLink != null) return v <= -30 ? "冤家" : v < 5 ? null : fixedLink; return v >= 40 ? "好友" : v <= -40 ? "冤家" : null;
    }
    // 返回关系变成什么了；没变是 null
    public string Change(string a, string b, int d, string fixedLink)
    {
        if (a == b || d == 0) return null; string was = Link(a, b, fixedLink); ties[Key(a, b)] = Cut(Of(a, b, fixedLink) + d); dirty = true; string now = Link(a, b, fixedLink); return was == now ? null : now ?? "没什么关系";
    }
    public News Add(DateTime day, string a, string b, int change, string text)
    {
        News n = new News { Day = Memo.Day(day), A = a, B = b, Change = change, Text = Regex.Replace(text, @"[|\r\n]", " ") }; Log.Add(n); while (Log.Count > 60) Log.RemoveAt(0); dirty = true; return n;
    }
    public void Tell(News n) { n.Told = true; dirty = true; }
    public News[] On(DateTime day) { string k = Memo.Day(day); return Log.Where(n => n.Day == k).ToArray(); }
    public News[] Fresh(DateTime day) { string a = Memo.Day(day), b = Memo.Day(day.AddDays(-1)); return Log.Where(n => !n.Told && (n.Day == a || n.Day == b)).ToArray(); }
    public IEnumerable<string[]> Pairs { get { return ties.OrderByDescending(k => Math.Abs(k.Value)).Select(k => k.Key.Split('|').Concat(new[] { k.Value.ToString() }).ToArray()); } }
    public void Save()
    {
        if (path == null || !dirty) return;
        try { Disk.Later(path, new[] { "# 古神之间后来的交情和这阵子的街坊新闻。程序自己记的，删掉就回到「道理的反应.txt」里写的关系" }.Concat(ties.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => "交情|" + k.Key + "|" + k.Value)).Concat(Log.Select(n => "新闻|" + n.Day + "|" + n.A + "|" + n.B + "|" + n.Change + "|" + (n.Told ? 1 : 0) + "|" + n.Text)).ToArray(), Encoding.UTF8); dirty = false; }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    // 「街坊事.txt」：哪一对会出什么事
    public void Refresh()
    {
        try
        {
            if (saysPath == null || !File.Exists(saysPath)) return; DateTime now = File.GetLastWriteTimeUtc(saysPath); if (now == stamp) return; stamp = now; List<Gossip> all = new List<Gossip>(); Bad.Clear(); string when = null;
            foreach (string raw in File.ReadAllLines(saysPath))
            {
                string s = raw.Trim('\uFEFF', ' ', '\t', '\u3000'); if (s == "" || s[0] == '#') continue;
                if (s[0] == '[' && s.EndsWith("]")) { when = s.Trim('[', ']'); if (!Kinds.Contains(when)) { Bad.Add(s); when = null; } continue; }
                Match m = Regex.Match(s, @"^([+-]?\d{1,2})\s+(.*\{甲\}.*)$"); if (when == null || !m.Success) { Bad.Add(s); continue; } all.Add(new Gossip { When = when, Change = int.Parse(m.Groups[1].Value.TrimStart('+')), Text = m.Groups[2].Value });
            }
            Says = all;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

partial class Pet
{
    public Town town; public int NewsMade;
    public int TieOf(string a, string b) { return town.Of(a, b, FixedLink(a, b)); }
    // 两只古神之间出了事。big：值得当新闻讲
    void Between(string a, string b, int d, string text)
    {
        if (a == null || b == null || a == b || !table.Gods.Any(g => g.Name == a) || !table.Gods.Any(g => g.Name == b)) return;
        string now = town.Change(a, b, d, FixedLink(a, b)); if (text != null || now != null) { News n = town.Add(Today(), a, b, d, text ?? a + "跟" + b + (now == "好友" ? "处成好友了" : now == "冤家" ? "结下梁子了" : "关系变了")); n.Told = true; } town.Save();   // 你亲眼看见的，不用别人再来讲
        if (now == "冤家") Medal("街坊：看着两只闹翻"); if (now == "好友") Medal("街坊：看着两只成了好友");
    }

    // ---- 每天出两三件街坊事。道理没开的日子也补上昨天的一件 ----
    double townAt = 25; 
    void TownStep(double t)
    {
        if (t < townAt) return; townAt = t + 60; town.Refresh(); if (!set.Gods || town.Says.Count == 0) return; DateTime now = Today(); string day = Memo.Day(now); int m = Memo.Minute(now), done; string[] v = (memo["街坊事"] ?? "").Split(' ');
        if (v.Length != 2 || v[0] != day || !int.TryParse(v[1], out done)) done = 0; int due = m < 60 ? 0 : m < 420 ? 1 : m < 780 ? 2 : 3; if (done >= due) return;   // 早上六点一件，中午一件，傍晚一件
        MakeNews(now); memo["街坊事"] = day + " " + due; memo.Save();
    }
    public News MakeNews(DateTime day)
    {
        God[] gods = table.Gods.Where(g => bonds.Peek(g.Name).Met > 0 || bonds.Peek(g.Name).Stole > 0).ToArray(); if (gods.Length < 6) gods = table.Gods.ToArray(); string[] near = town.Log.Skip(Math.Max(0, town.Log.Count - 12)).SelectMany(n => new[] { n.A, n.B }).ToArray();
        for (int i = 0; i < 40; i++)
        {
            God a = gods[rnd.Next(gods.Length)]; if (near.Contains(a.Name)) continue; string link = null; God[] kin = table.Gods.Where(g => g.Name != a.Name && Link(a.Name, g.Name) != null).ToArray(); God b = kin.Length > 0 && rnd.Next(100) < 70 ? kin[rnd.Next(kin.Length)] : gods[rnd.Next(gods.Length)]; if (a == b) continue;
            link = Link(a.Name, b.Name) ?? "生人"; string temper = TemperOf(a), when = link == "头" ? "跟班" : link; if (link == "头") { God c = a; a = b; b = c; }
            Gossip[] can = town.Says.Where(g => (g.When == when || g.When == temper) && !town.Log.Any(n => n.Text == Tale(g, a.Name, b.Name))).ToArray(); if (can.Length == 0) continue; Gossip s = can[rnd.Next(can.Length)];
            string turned = town.Change(a.Name, b.Name, s.Change, FixedLink(a.Name, b.Name)), text = Tale(s, a.Name, b.Name); if (turned == "冤家") text += "，这回是真翻脸了"; else if (turned == "好友") text += "，俩人算是处上了"; NewsMade++; News made = town.Add(day, a.Name, b.Name, s.Change, text); town.Save(); return made;
        }
        return null;
    }
    static string Tale(Gossip g, string a, string b) { return g.Text.Replace("{甲}", a).Replace("{乙}", b); }

    // 来串门的捎个信：挑一条它自己没份的新鲜事
    News Hearsay(string who) { News[] f = town.Fresh(Today()).Where(n => n.A != who && n.B != who).ToArray(); return f.Length == 0 ? null : f[rnd.Next(f.Length)]; }
    string TownBrief()
    {
        News[] n = town.Log.Skip(Math.Max(0, town.Log.Count - 5)).ToArray(); if (n.Length == 0) return "";
        return "\n街坊最近的事（爱传闲话，但别把没有的事说成有）：" + string.Join("；", n.Select(x => (x.Day == Memo.Day(Today()) ? "今天" : x.Day.Substring(5)) + x.Text).ToArray()) + "。";
    }
}
