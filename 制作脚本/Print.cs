// 活字印刷：把一句话拆成一个个字，用电棍念过的单字拼起来；碰到整句的原声就直接放原声。素材在「活字印刷」文件夹，念法在里面的 读音.txt
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

static class Print
{
    const double Most = .195, Lap = .012;   // 一个字最长念多久；前后两个字叠多少
    static readonly object gate = new object(); static Dictionary<char, string> how; static List<KeyValuePair<string, string>> whole; static readonly Dictionary<string, short[]> cache = new Dictionary<string, short[]>();   // whole：整句原声（以 * 开头）和多音的词，长的在前
    static string Dir { get { return Path.Combine(Program.Dir, "活字印刷"); } }
    public static bool Has { get { return File.Exists(Path.Combine(Dir, "读音.txt")); } }

    static void Learn()
    {
        if (how != null) return; Dictionary<char, string> h = new Dictionary<char, string>(); List<KeyValuePair<string, string>> w = new List<KeyValuePair<string, string>>(); string part = "";
        foreach (string raw in File.ReadAllLines(Path.Combine(Dir, "读音.txt")))
        {
            string s = raw.Trim(); if (s == "" || s[0] == '#') continue; if (s[0] == '[') { part = s; continue; }
            int i = s.IndexOf(' '); if (i < 1) continue; string a = s.Substring(0, i), b = s.Substring(i + 1).Trim();
            if (part == "") foreach (char c in b) h[c] = a; else if (part == "[词]") w.Add(new KeyValuePair<string, string>(a, b)); else if (part == "[字母]") h[a[0]] = b; else if (part == "[原声]") foreach (string k in b.Split('|')) w.Add(new KeyValuePair<string, string>(k, "*" + a));
        }
        for (int i = 0; i < 10; i++) if (h.ContainsKey("零一二三四五六七八九"[i])) h["0123456789"[i]] = h["零一二三四五六七八九"[i]];
        whole = w.OrderByDescending(k => k.Key.Length).ToList(); how = h;
    }
    static short[] Get(string file)
    {
        short[] r; if (cache.TryGetValue(file, out r)) return r; string f = Path.Combine(Dir, file); if (!File.Exists(f)) return cache[file] = new short[0];
        r = Decoder.Load(f).Pcm; return cache[file] = r;
    }

    // Marks：每一小截从第几秒开始、对应原文第几个字起、几个字。配字幕用
    public static short[] Make(string text, List<double[]> marks = null)
    {
        lock (gate)
        {
            if (!Has) return null; Learn(); string s = text.ToLowerInvariant(); List<short> all = new List<short>(); int i = 0, said = 0;
            while (i < s.Length && all.Count < 44100 * 240)
            {
                KeyValuePair<string, string> hit = whole.FirstOrDefault(k => string.CompareOrdinal(s, i, k.Key, 0, k.Key.Length) == 0); string say; int n = 1;
                if (hit.Key != null) { n = hit.Key.Length; say = hit.Value; } else if (!how.TryGetValue(s[i], out say))
                {
                    if (",，、;；:：".IndexOf(s[i]) >= 0) Rest(all, .10); else if ("。.!！?？…~\n".IndexOf(s[i]) >= 0) Rest(all, .19); i++; continue;
                }
                if (marks != null) marks.Add(new[] { all.Count / 44100.0, i, n }); said++;
                if (say[0] == '*') Join(all, Get("原声\\" + say.Substring(1) + ".wav"), 9); else foreach (string p in say.Split(' ')) Join(all, Get("单字\\" + p + ".wav"), Most);
                i += n;
            }
            return said == 0 ? null : all.ToArray();
        }
    }
    static void Rest(List<short> all, double sec) { if (all.Count > 0) all.AddRange(new short[(int)(sec * 44100)]); }
    static void Join(List<short> all, short[] a, double most)   // 太长的字收个尾，和前一个字叠一点点，听着才连得起来
    {
        int n = Math.Min(a.Length, (int)(most * 44100)), lap = Math.Min(Math.Min(n / 3, all.Count), (int)(Lap * 44100)), tail = Math.Min(n / 3, 1500), at = all.Count - lap;
        for (int i = 0; i < n; i++) { double v = a[i] * (i > n - tail ? (n - i) / (double)tail : 1); if (i < lap) all[at + i] = (short)Math.Max(-32768, Math.Min(32767, all[at + i] + v)); else all.Add((short)v); }
    }
}
