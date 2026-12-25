// 说的道理桌宠的曲库：从「表演才艺midi」里随便挑一首（.mid 或者 .zip 里的 .mid 都行），再挑一段旋律好听的
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

// 一段曲子。Notes 是主旋律（哇袄）：第几秒、第几个半音（0–35，低音 1 是 0）、力度；Low 是伴奏（嘟）；Pcm 是混好的声音。满音量弹 Full 秒，再淡出到 Len
class Piece { public string Title, Track; public int Lead; public double Full, Len, From, Bar, Sure; public List<double[]> Notes = new List<double[]>(), Low = new List<double[]>(); public short[] Pcm; }

static class Midi
{
    struct Ev { public double At, End; public int Pitch, Vel; }
    static Regex R(string s) { return new Regex(s, RegexOptions.IgnoreCase); }
    static readonly Regex Voice = R(@"vocal|voice|miku|teto|luka|gumi|\brin\b|\blen\b|mel(od|do)|\bvo\b|singer|sing\b|main lead|主|人声"), Main = R(@"^\W*(climax |main )?lead( 1)?\W*$|^main$|theme|solo"),
        Side = R(@"harm|back|\bsub|layer|echo|delay|stereo|chop|oct|\boc|-12|\+12|\(r\)|\(l\)|cut|choir|chorus|detun|arp|etc"),
        Drum = R(@"dru|sampl|kick|snare|hat|perc|cym|crash|tom\b|clap|fx|effect|noise|sweep|rise|\brev|glitch|trigger|midi out|temp"), Deep = R("ba+s|808"), Chord = R("pad|chord|choir"),
        Off = R(Drum + "|" + Deep + "|pad|chord|hit|drop");   // 这些轨里不会有主旋律
    static string Dir { get { return Path.Combine(Program.Dir, "表演才艺midi"); } }
    static readonly HashSet<string> Played = new HashSet<string>();

    // 每首：文件、压缩包里的名字（散的 .mid 是空）
    public static List<string[]> Songs()
    {
        List<string[]> r = new List<string[]>(); if (!Directory.Exists(Dir)) return r;
        foreach (string f in Directory.GetFiles(Dir, "*", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(f).StartsWith("._")) continue;   // 苹果电脑拷过来时带的空壳，不是曲子
            string e = Path.GetExtension(f).ToLowerInvariant(); if (e == ".mid" || e == ".midi") r.Add(new[] { f, null });
            else if (e == ".zip") try { using (ZipArchive z = ZipFile.OpenRead(f)) foreach (ZipArchiveEntry k in z.Entries) if (!k.Name.StartsWith("._") && Regex.IsMatch(k.FullName, @"\.midi?$", RegexOptions.IgnoreCase)) r.Add(new[] { f, k.FullName }); } catch (Exception) { }   // 坏了的压缩包跳过
        }
        return r;
    }
    static byte[] Load(string[] s)
    {
        if (s[1] == null) return File.ReadAllBytes(s[0]);
        using (ZipArchive z = ZipFile.OpenRead(s[0])) using (Stream i = z.GetEntry(s[1]).Open()) using (MemoryStream m = new MemoryStream()) { i.CopyTo(m); return m.ToArray(); }
    }
    static string Name(string[] s)   // 文件名去掉「ver 2」「(3)」「_4」这些尾巴
    {
        string n = Path.GetFileNameWithoutExtension((s[1] ?? s[0]).Replace('/', '\\')), c = Regex.Replace(n, @"([\s_]*(ver\.?\s*\d+(-\d+)?|v\d+|\((full)?\s*\d*\)|_\d*))+$", "", RegexOptions.IgnoreCase).Trim(' ', '_');
        if (c == "") c = n; return c.Length > 18 ? c.Substring(0, 17) + "…" : c;
    }

    // 满音量弹 sec 秒，后面再接 Fade 秒淡出
    public const double Fade = 2.5;
    public static Piece Random(double sec, Random rnd)
    {
        List<string[]> all = Songs(); if (all.Count == 0) return null; if (Played.Count > all.Count / 2) Played.Clear();
        List<string[]> own = all.Where(k => k[1] == null).ToList();   // 自己一首首放进去的（不是压缩包里的）多挑一些，不然几百首里轮不到
        for (int i = 0; i < 30; i++)
        {
            string[] s = own.Count > 0 && rnd.Next(4) == 0 ? own[rnd.Next(own.Count)] : all[rnd.Next(all.Count)]; string key = s[0] + "|" + s[1]; if (!Played.Add(key)) continue;
            try { Piece p = Cut(Load(s), sec, rnd); if (p != null && (p.Sure > .4 || i > 20)) { p.Title = Name(s); return p; } } catch (Exception) { }   // 这首读不了就换一首
        }
        return null;
    }
    public static Piece Of(string[] s, double sec, Random rnd, double at = -1, bool loose = false) { Piece p = Cut(Load(s), sec, rnd, at, loose); if (p != null) p.Title = Name(s); return p; }   // 测试用

    // ---- 自己加歌：把 .mid（或者装着 .mid 的 .zip）拖到它身上，抄一份进「表演才艺midi/我加的」，马上弹给你听 ----
    static bool Zipped(string f) { try { using (ZipArchive z = ZipFile.OpenRead(f)) return z.Entries.Any(k => Regex.IsMatch(k.FullName, @"\.midi?$", RegexOptions.IgnoreCase)); } catch (Exception) { return false; } }
    public static string[] Among(System.Windows.Forms.IDataObject d)
    {
        string[] f = d.GetDataPresent(System.Windows.Forms.DataFormats.FileDrop) ? d.GetData(System.Windows.Forms.DataFormats.FileDrop) as string[] : null; if (f == null) return new string[0];
        return f.Where(x => File.Exists(x) && (Regex.IsMatch(x, @"\.midi?$", RegexOptions.IgnoreCase) || x.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && Zipped(x))).ToArray();
    }
    // 收下几首，返回第一首弹哪段；全都读不了就返回空。读不了的不抄进来
    public static Piece Import(string[] files, double sec, Random rnd, out int took)
    {
        Piece first = null; took = 0; string home = Path.Combine(Dir, "我加的");
        foreach (string f in files)
        {
            List<string[]> inside = new List<string[]>(); if (f.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) using (ZipArchive z = ZipFile.OpenRead(f)) foreach (ZipArchiveEntry k in z.Entries) { if (!k.Name.StartsWith("._") && Regex.IsMatch(k.FullName, @"\.midi?$", RegexOptions.IgnoreCase)) inside.Add(new[] { f, k.FullName }); } else inside.Add(new[] { f, null });
            Piece p = null; int good = 0; foreach (string[] s in inside) { if (p != null) { good++; continue; } try { p = Of(s, sec, rnd) ?? Of(s, 7, rnd) ?? Of(s, 7, rnd, -1, true); if (p != null) good++; } catch (Exception) { } }
            if (p == null) continue; if (first == null) first = p; took += good;
            string to = Path.Combine(home, Path.GetFileName(f)); if (Path.GetFullPath(f).StartsWith(Path.GetFullPath(Dir), StringComparison.OrdinalIgnoreCase)) continue;   // 本来就在歌单里
            Directory.CreateDirectory(home); for (int i = 2; File.Exists(to) && !File.ReadAllBytes(to).SequenceEqual(File.ReadAllBytes(f)); i++) to = Path.Combine(home, Path.GetFileNameWithoutExtension(f) + " (" + i + ")" + Path.GetExtension(f)); if (!File.Exists(to)) File.Copy(f, to);
        }
        return first;
    }

    // at：从第几秒那一小节弹起（-1 自己挑）；loose：旋律稀稀拉拉也凑合弹
    static Piece Cut(byte[] b, double sec, Random rnd, double at0 = -1, bool loose = false)
    {
        if (b.Length < 14 || b[0] != 'M' || b[1] != 'T') return null;
        int div = b[12] << 8 | b[13], p = 8 + Int(b, 4), sig = 4 * div; if (div == 0 || div >= 0x8000) return null;
        List<long[]> tempo = new List<long[]> { new long[] { 0, 500000 } }; List<string> names = new List<string>(); List<List<int[]>> ticks = new List<List<int[]>>(); bool signed = false;
        while (p + 8 <= b.Length)
        {
            int q = p + 8, end = Math.Min(b.Length, q + Int(b, p + 4)), t = 0, run = 0; bool track = b[p] == 'M' && b[p + 1] == 'T' && b[p + 2] == 'r'; p = end; if (!track) continue;
            string name = ""; List<int[]> on = new List<int[]>(); Dictionary<int, int[]> held = new Dictionary<int, int[]>();
            while (q < end)
            {
                t += Var(b, ref q); int s = b[q]; if (s >= 128) q++; else s = run;
                if (s == 0xFF)
                {
                    int m = b[q++], n = Var(b, ref q);
                    if (m == 0x51 && n == 3) tempo.Add(new long[] { t, b[q] << 16 | b[q + 1] << 8 | b[q + 2] });
                    else if (m == 3) name = Encoding.UTF8.GetString(b, q, n);
                    else if (m == 0x58 && !signed) { signed = true; sig = Math.Max(div, b[q] * 4 * div >> b[q + 1]); }
                    q += n; continue;
                }
                if (s == 0xF0 || s == 0xF7) { int n = Var(b, ref q); q += n; continue; }
                run = s; if (s >> 4 == 12 || s >> 4 == 13) { q++; continue; }
                int key = (s & 15) << 8 | b[q]; int[] h; if ((s >> 4 == 8 || s >> 4 == 9) && held.TryGetValue(key, out h)) { h[2] = t; held.Remove(key); }
                if (s >> 4 == 9 && b[q + 1] > 0 && (s & 15) != 9) { on.Add(held[key] = new[] { t, b[q], t + div / 4, b[q + 1], s & 15 }); } q += 2;
            }
            if (on.Count > 0) { ticks.Add(on); names.Add(name); }
        }
        if (ticks.Count == 1 && ticks[0].Select(n => n[4]).Distinct().Count() > 1)   // 整首挤在一条轨里的，按通道拆开，不然左右手混成一条
        { string n0 = names[0]; ticks = ticks[0].GroupBy(n => n[4]).OrderBy(g => g.Key).Select(g => g.ToList()).ToList(); names = ticks.Select(k => n0 + " 通道" + (k[0][4] + 1)).ToList(); }
        // 拍子换成秒
        tempo = tempo.OrderBy(k => k[0]).ToList(); double[] at = new double[tempo.Count]; for (int i = 1; i < at.Length; i++) at[i] = at[i - 1] + (tempo[i][0] - tempo[i - 1][0]) * tempo[i - 1][1] / 1e6 / div;
        Func<int, double> time = k => { int i = tempo.FindLastIndex(x => x[0] <= k); return at[i] + (k - tempo[i][0]) * tempo[i][1] / 1e6 / div; };
        List<List<Ev>> raw = ticks.Select(k => k.OrderBy(n => n[0]).ThenByDescending(n => n[1]).Select(n => new Ev { At = time(n[0]), End = time(n[2]), Pitch = n[1], Vel = n[3] }).ToList()).ToList();
        double[] every = raw.SelectMany(k => k).Select(k => k.At).OrderBy(k => k).ToArray(); if (every.Length == 0) return null;
        int last = ticks.Max(k => k.Max(n => n[0])); double[] bars = Enumerable.Range(0, last / sig + 1).Select(k => time(k * sig)).ToArray();

        // 挑主旋律：先看轨名，没写名字的看弹得像不像主旋律（响、一步一步走、节奏有长有短、音区合适）。
        // 这几个权重是拿 126 首写明了人声轨的曲子训练的，不看轨名也能挑对八成多
        List<int> lead = Enumerable.Range(0, raw.Count).Where(k => !Off.IsMatch(names[k])).ToList(); if (lead.Count == 0) lead = Enumerable.Range(0, raw.Count).Where(k => !Drum.IsMatch(names[k])).ToList();
        Dictionary<int, List<Ev>> tops = lead.ToDictionary(k => k, k => Top(raw[k])); Dictionary<int, double[]> when = tops.ToDictionary(k => k.Key, k => k.Value.Select(e => e.At).ToArray()), all = lead.ToDictionary(k => k, k => raw[k].Select(e => e.At).ToArray());
        List<KeyValuePair<double, Piece>> found = new List<KeyValuePair<double, Piece>>();
        double[] energy = bars.Select(k => (double)(Low(every, k + sec) - Low(every, k))).ToArray(); double busiest = Math.Max(1, energy.Max());
        for (int i = 0; i < bars.Length; i++)
        {
            if (at0 >= 0 && Math.Abs(bars[i] - at0) > .1) continue; double from = bars[i] - .02, len = sec + Fade;
            Dictionary<int, List<Ev>> here = new Dictionary<int, List<Ev>>(); foreach (int k in lead) { int a = Low(when[k], from), z = Low(when[k], from + len); if (z - a >= 5) here[k] = tops[k].GetRange(a, z - a); }
            if (here.Count == 0) continue;
            double loud = here.Values.Max(g => g.Average(e => e.Vel)), high = here.Values.Max(g => Mid(g)), one = -99, two = -99; int pick = -1;
            foreach (KeyValuePair<int, List<Ev>> h in here)
            {
                string n = names[h.Key]; double v = Tune(h.Value, len, (Low(all[h.Key], from + len) - Low(all[h.Key], from)) / (double)h.Value.Count, loud, high, here.Where(o => o.Key != h.Key).Select(o => o.Value));
                v += Side.IsMatch(n) ? -2 : Voice.IsMatch(n) ? 4 : Main.IsMatch(n) ? 1.2 : 0; if (v > one) { two = one; one = v; pick = h.Key; } else if (v > two) two = v;
            }
            // 这一段好不好听：旋律够密、音够多、没有大空档，而且挑得有把握
            List<Ev> t = here[pick]; double d = t.Count / len, gap = 0; for (int n = 1; n < t.Count; n++) gap = Math.Max(gap, t[n].At - t[n - 1].At);
            int kinds = t.Select(e => e.Pitch).Distinct().Count(); if (!loose && (d < 1.4 || d > 9 || kinds < 4 || t[0].At - bars[i] > .6 || gap > (sec > 10 ? 2 : 1.4) || from + len - t[t.Count - 1].At > 1.7)) continue;
            double same = 0; for (int n = 1; n < t.Count; n++) if (t[n].Pitch == t[n - 1].Pitch) same++;
            double score = 1.2 * Math.Min(2.5, one - two) + 1.2 * energy[i] / busiest + 1.5 * (1 - Math.Abs(d - 4) / 5) + Math.Min(kinds, 8) * .12 - 1.5 * same / t.Count + (Voice.IsMatch(names[pick]) && !Side.IsMatch(names[pick]) ? 3 : 0);
            Piece r = new Piece { Track = names[pick], Lead = pick, Sure = one - two, Full = sec, Len = len, From = bars[i], Bar = i + 1 < bars.Length ? bars[i + 1] - bars[i] : 2 }; foreach (Ev e in t) r.Notes.Add(new[] { Math.Max(0, e.At - bars[i]), e.Pitch, e.Vel / 127.0 }); found.Add(new KeyValuePair<double, Piece>(score, r));
        }
        if (found.Count == 0) return null;
        Piece pick2 = found.OrderByDescending(k => k.Key).ElementAt(rnd.Next(Math.Min(found.Count, Math.Max(2, Math.Min(6, found.Count / 15))))).Value; int up = Fit(pick2.Notes); Back(pick2, raw, names, up, div, sig); return pick2;
    }

    static double Mid(List<Ev> g) { int[] a = new int[g.Count]; for (int i = 0; i < a.Length; i++) a[i] = g[i].Pitch; Array.Sort(a); return a[a.Length / 2]; }
    // 只留最上面那条线：同时按下的取最高的；高音还按着时的低音、突然掉下去一大截的（左手）都不算
    static List<Ev> Top(List<Ev> raw)
    {
        List<Ev> r = new List<Ev>(), q = new List<Ev>();
        foreach (Ev e in raw)
        {
            if (r.Count == 0 || e.At - r[r.Count - 1].At > .035) r.Add(e); else if (e.Pitch > r[r.Count - 1].Pitch) { Ev k = e; k.At = r[r.Count - 1].At; r[r.Count - 1] = k; }
        }
        Ev e2; foreach (Ev e in r)
        {
            if (q.Count > 0) { Ev b = q[q.Count - 1]; if (e.At - b.At < .07) { if (e.End - e.At > 2 * (b.End - b.At)) { e2 = e; e2.At = b.At; q[q.Count - 1] = e2; } continue; }   // 一串装饰音只留最后落定的长音
                if (b.End > e.At + .06 && b.Pitch - e.Pitch > 5) continue; }
            int near = 0; double sum = 0; for (int i = q.Count - 1; i >= 0 && i >= q.Count - 12 && e.At - q[i].At < 3; i--) { near++; sum += q[i].Pitch; }
            if (near >= 4 && sum / near - e.Pitch > 14) continue; q.Add(e);
        }
        return q;
    }
    static double Tune(List<Ev> t, double len, double poly, double loud, double high, IEnumerable<List<Ev>> others)
    {
        int n = t.Count; double[] gap = new double[n - 1]; double leg = 0, small = 0, same = 0, big = 0;
        for (int i = 1; i < n; i++) { double g = gap[i - 1] = t[i].At - t[i - 1].At, s = Math.Abs(t[i].Pitch - t[i - 1].Pitch); leg += Math.Min(1.2, (t[i - 1].End - t[i - 1].At) / Math.Max(g, .03)); if (s <= 2) small++; if (s == 0) same++; if (s > 7) big++; }
        double[] row = (double[])gap.Clone(); Array.Sort(row); double m = row[row.Length / 2] + 1e-6, vary = -gap.GroupBy(x => Math.Round(x / m * 2)).Select(x => x.Count() / (double)gap.Length).Sum(x => x * Math.Log(x)), twin = 0, c = n - 1, d = n / len, mid = Mid(t), avg = t.Average(e => e.Vel);
        foreach (List<Ev> o in others) { int j = 0, hit = 0; foreach (Ev e in t) { while (j < o.Count && o[j].At < e.At - .03) j++; if (j < o.Count && o[j].At < e.At + .03 && (o[j].Pitch - e.Pitch) % 12 == 0) hit++; } twin = Math.Max(twin, hit / (double)n); }
        return .0914 * (avg - loud) + .394 * Math.Max(-1.5, -Math.Abs(d - 3.6) / 3) - .996 * (Math.Min(poly, 4) - 1) + .686 * vary + 1.981 * leg / c - .59 * twin + 1.993 * small / c + .555 * same / c - 1.756 * big / c
            - 1.248 / 7 * t.Select(e => e.Pitch % 12).Distinct().Count() - .0686 * Math.Abs(mid - 73) - .0122 * (mid - high) - .168 * Math.Min(3, gap.Max()) + .0293 * Math.Sqrt(t.Average(e => (e.Vel - avg) * (e.Vel - avg)));
    }

    // 剩下的给「嘟」：Bass 照原来的节奏，和弦跟着拍子嘟嘟嘟。Low：第几秒、多长、半音（0 是琴上的 1）、多响
    static void Back(Piece p, List<List<Ev>> raw, List<string> names, int up, int div, int sig)
    {
        double a = p.From - .02, z = a + p.Len; HashSet<double> tune = new HashSet<double>(p.Notes.Select(n => Math.Round(n[0], 3)));
        List<int> rest = Enumerable.Range(0, raw.Count).Where(k => k != p.Lead && !Drum.IsMatch(names[k])).ToList(); Func<Ev, int> pc = e => ((e.Pitch + up) % 12 + 12) % 12;
        Func<int, IEnumerable<Ev>> part = k => raw[k].Where(e => e.End > a && e.At < z);
        List<Ev> low = rest.Where(k => Deep.IsMatch(names[k]) && part(k).Any()).OrderBy(k => part(k).Average(e => e.Pitch)).Take(1).SelectMany(part).ToList();
        List<Ev> spare = part(p.Lead).Where(e => e.Pitch < 72 && !tune.Contains(Math.Round(Math.Max(0, e.At - p.From), 3))).ToList();   // 主旋律那条轨里压在下面的和弦、左手
        if (low.Count < 2) low = spare.Concat(rest.SelectMany(part)).Where(e => e.Pitch < 55).ToList();
        double last = -9; foreach (Ev e in low.OrderBy(e => Math.Round(e.At, 2)).ThenBy(e => e.Pitch)) { double at = Math.Max(0, e.At - p.From); if (e.At < a || at - last < .11) continue; last = at; p.Low.Add(new[] { at, Math.Min(e.End - e.At, .56), pc(e), .85 }); }
        for (int i = 0; i + 1 < p.Low.Count; i++) p.Low[i][1] = Math.Min(p.Low[i][1], p.Low[i + 1][0] - p.Low[i][0]);
        List<Ev> pad = rest.Where(k => Chord.IsMatch(names[k])).SelectMany(part).ToList(); if (pad.Count < 3) pad = spare.Concat(rest.Where(k => !Deep.IsMatch(names[k])).SelectMany(part)).ToList();
        double beat = p.Bar * div / sig; while (beat > .52) beat /= 2; while (beat < .24) beat *= 2;
        for (double at = 0; at < p.Len - .1; at += beat)
        {
            int[] c = pad.Where(e => e.At <= p.From + at + .04 && e.End > p.From + at + .06).OrderBy(e => e.Pitch).Select(pc).Distinct().Take(4).ToArray(); if (c.Length > 3) c = c.Skip(1).ToArray();   // 四个音时根音让给 Bass
            foreach (int k in c) p.Low.Add(new[] { at, beat * .62, 12 + k, .45 });
        }
    }

    // 移调：琴上只有 1–7，挑升号最少的调；再整段搬到三个八度里，还出去的音单独折回来
    static int Fit(List<double[]> n)
    {
        int best = 0, most = -1; int[] major = { 0, 2, 4, 5, 7, 9, 11 };
        for (int k = 0; k < 12; k++) { int hit = n.Count(e => major.Contains(((int)e[1] + k) % 12)); if (hit > most) { most = hit; best = k; } }
        double mid = n.Select(e => e[1]).OrderBy(e => e).ElementAt(n.Count / 2) + best; int oct = (int)Math.Round((18 - mid) / 12) * 12;
        foreach (double[] e in n) { e[1] += best + oct; while (e[1] < 0) e[1] += 12; while (e[1] > 35) e[1] -= 12; }
        return best;
    }
    static int Low(double[] a, double v) { int i = Array.BinarySearch(a, v); if (i < 0) return ~i; while (i > 0 && a[i - 1] == v) i--; return i; }
    static int Int(byte[] b, int p) { return b[p] << 24 | b[p + 1] << 16 | b[p + 2] << 8 | b[p + 3]; }
    static int Var(byte[] b, ref int p) { int v = 0; while (true) { int c = b[p++]; v = v << 7 | c & 127; if (c < 128) return v; } }
}
