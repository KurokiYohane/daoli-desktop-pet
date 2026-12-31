// 说的道理桌宠：小卖部掌柜 NYN 姐贵。只待在小卖部那一页，关了页面就什么都不跑。
// 她守着「菓子工房」的柜台：真会没货（ないです），多磨几遍才从柜台底下翻出来；买多了成熟客，便宜，还给你跳舞；戳烦了拉卷帘门
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

// 一句原声。When：什么时候才能说　Hear：客人提到哪些词就想起这句　Next：一口气接着说的下一句
class NynLine
{
    public string Who = "", Voice = "", Jp = "", Cn = "", Act = "", When = "", Hear = ""; public NynLine Next;
    public bool Only { get { return When.Contains("事"); } }   // 只有真发生了才说，闲聊不用
    public static bool Meal(int h) { return h == 7 || h == 8 || h == 11 || h == 12 || h == 17 || h == 18 || h == 19; }
    static bool In(int v, string span) { string[] p = span.Split('-'); int a = int.Parse(p[0]), b = int.Parse(p[p.Length - 1]); return a <= b ? v >= a && v < b : v >= a || v < b; }
    public bool Fits(DateTime d)
    {
        foreach (string k in When.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string r = k.Substring(1); bool ok = k[0] == '时' ? In(d.Hour, r) : k[0] == '月' ? In(d.Month, r) || d.Month == int.Parse(r.Split('-')[1]) : k[0] == '日' ? r == d.Month + "-" + d.Day : k[0] == '周' ? r.Contains((d.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)d.DayOfWeek).ToString()) : k[0] != '餐' || Meal(d.Hour); if (!ok) return false;
        }
        return Next == null || Next.Fits(d);
    }
    public double Seconds { get { FileInfo f = new FileInfo(Nyn.At(Voice + ".mp3")); return Voice != "" && f.Exists ? f.Length / 7000.0 : 0; } }   // 56k 的 mp3，看大小就知道多长
}

// 台词和图片，都在「掌柜台词.txt」和「掌柜」文件夹里
static class Nyn
{
    public static string At(string f) { return Path.Combine(Path.Combine(Program.Dir, "掌柜"), f); } static string Book { get { return Path.Combine(Program.Dir, "掌柜台词.txt"); } }
    static Dictionary<string, List<NynLine>> all; static List<NynLine> voices; static DateTime read; static string Tape { get { return Path.Combine(Program.Dir, "掌柜原声.txt"); } }
    static string[] Get(string f) { return File.Exists(f) ? File.ReadAllLines(f, Encoding.UTF8) : new string[0]; }
    static void Fresh()
    {
        DateTime at = new[] { Book, Tape }.Where(File.Exists).Select(f => File.GetLastWriteTimeUtc(f)).DefaultIfEmpty().Max(); if (all != null && at == read) return; read = at;
        try
        {
            List<NynLine> v = new List<NynLine>(); string who = "";
            foreach (string s0 in Get(Tape))
            {
                string s = s0.Trim('\uFEFF', ' ', '\t'); if (s == "" || s[0] == '#') continue; if (s[0] == '[') { who = s.Trim('[', ']').Trim(); continue; } int i = s.IndexOf('='); if (i < 1) continue; string[] p = s.Substring(i + 1).Split('|').Select(x => x.Trim()).Concat(new[] { "", "", "", "" }).ToArray(); v.Add(new NynLine { Voice = s.Substring(0, i).Trim(), Who = who == "掌柜" ? "" : who, Jp = p[0], Cn = p[1], Act = p[2], When = p[3], Hear = p[4] });
            }
            Dictionary<string, NynLine> by = new Dictionary<string, NynLine>(); foreach (NynLine n in v) by[n.Voice] = n; Dictionary<string, List<NynLine>> d = new Dictionary<string, List<NynLine>>(); List<NynLine> now = null;
            foreach (string s0 in Get(Book))
            {
                string s = s0.Trim('\uFEFF', ' ', '\t'); if (s == "" || s[0] == '#') continue; if (s[0] == '[') { string k = s.Trim('[', ']').Trim(); if (!d.TryGetValue(k, out now)) d[k] = now = new List<NynLine>(); continue; } if (now == null) continue;
                foreach (string say in s.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)) { NynLine head = null; foreach (string one in say.Split('+').Reverse()) { string[] p = one.Split(':', '：'); NynLine n; if (!by.TryGetValue(p[0], out n)) continue; head = new NynLine { Voice = n.Voice, Who = n.Who, Jp = n.Jp, Cn = n.Cn, When = n.When, Hear = n.Hear, Act = p.Length > 1 ? p[1] : n.Act, Next = head }; } if (head != null) now.Add(head); }
            }
            voices = v; all = d;
        }
        catch (IOException) { if (all == null) { all = new Dictionary<string, List<NynLine>>(); voices = new List<NynLine>(); } }
    }
    // 改了表，下回开店就换成新的
    public static Dictionary<string, List<NynLine>> Lines { get { Fresh(); return all; } } public static List<NynLine> Voices { get { Fresh(); return voices; } }
    public static Dictionary<string, List<NynLine>> Parse(string[] raw)
    {
        Dictionary<string, List<NynLine>> d = new Dictionary<string, List<NynLine>>(); List<NynLine> now = null;
        foreach (string s0 in raw)
        {
            string s = s0.Trim('\uFEFF', ' ', '\t'); if (s == "" || s[0] == '#') continue; Match h = Regex.Match(s, @"^\[(.+)\]$"); if (h.Success) { if (!d.TryGetValue(h.Groups[1].Value.Trim(), out now)) d[h.Groups[1].Value.Trim()] = now = new List<NynLine>(); continue; }
            int i = s.IndexOf('='); if (now == null || i < 0) continue; string[] p = s.Substring(i + 1).Split('|', '｜').Select(x => x.Trim()).ToArray(); string v = s.Substring(0, i).Trim(); if (p[0] == "") continue; int at9 = v.IndexOf('@'); string who = at9 > 0 ? v.Substring(0, at9).Trim() : ""; if (at9 > 0) v = v.Substring(at9 + 1).Trim(); now.Add(new NynLine { Who = who, Voice = v == "-" ? "" : v, Jp = p[0], Cn = p.Length > 1 ? p[1] : "", Act = p.Length > 2 ? p[2] : "" });
        }
        if (!d.ContainsKey("没货一")) d["没货一"] = new List<NynLine> { new NynLine { Voice = "没有", Jp = "ないです", Cn = "没有", Act = "贴没有" } }; return d;
    }
    // 你跟她说的话里带了哪几个词
    public static NynLine Heard(string words, DateTime now, Func<string, bool> stale, Func<int, int> dice)
    {
        List<NynLine> best = new List<NynLine>(); int most = 0; foreach (NynLine v in Voices.Where(x => x.Who == "" && x.Hear != "" && x.Fits(now))) { int n = v.Hear.Split(' ').Where(k => k != "" && words.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0).Sum(k => k.Length * k.Length); if (n == 0 || n < most) continue; if (n > most) { most = n; best.Clear(); } best.Add(v); }
        NynLine[] fresh = best.Where(x => !stale(x.Voice)).ToArray(); return best.Count == 0 ? null : fresh.Length > 0 ? fresh[dice(fresh.Length)] : best[dice(best.Count)];
    }
}

// 柜台那一块画面：她在干嘛、说什么、店关没关。只有页面开着才有人来推它
class Stall
{
    readonly Pet pet; Reel reel; Pix pix; Bitmap pic, back; string act = ""; int shown = -1; double from, until; NynLine line; double lineTill = -1, chatAt, shutTill = -1; int shutShown = -1; readonly List<double> pokes = new List<double>();
    readonly Queue<string> recent = new Queue<string>(); public string Act { get { return act; } } public NynLine Line { get { return line; } } public bool Shut { get { return pet.Now < shutTill; } } public int ShutLeft { get { return Math.Max(0, (int)Math.Ceiling(shutTill - pet.Now)); } }
    public readonly List<string> Said = new List<string>(); double greeted = -999;
    public Stall(Pet pet) { this.pet = pet; }

    // 头一回最慢（读台词本、开动画、找日文字体）。动物园一开就在后台先走一遍，翻到她那页就不卡
    static int warm;
    public static void Warm()
    {
        if (System.Threading.Interlocked.Exchange(ref warm, 1) == 1) return;
        System.Threading.ThreadPool.QueueUserWorkItem(x => { try { int n = Nyn.Lines.Count; Reel r = new Reel(Nyn.At("招呼.pet")); try { Pix p = new Pix(r.W, r.H); r.Decode(0, p); using (Bitmap b = p.ToBitmap()) using (Bitmap o = new Bitmap(64, 64)) using (Graphics g = Graphics.FromImage(o)) using (Font f = new Font("Yu Gothic UI", 17, FontStyle.Bold, GraphicsUnit.Pixel)) { g.DrawImage(b, 0, 0, 64, 64); g.MeasureString("ないです", f, 300, new StringFormat(StringFormat.GenericTypographic)); g.DrawString("ないです", f, Brushes.Black, 0, 0); } } finally { r.Close(); } } catch (Exception e) { Fault.Note(e, false); } });
    }
    // 推开门
    public void Enter()
    {
        if (Shut) return; chatAt = pet.Now + 14 + pet.Dice(12); if (pet.Now - greeted < 90 && greeted > 0) { if (act == "") Do("待机", 6); return; } greeted = pet.Now; Say(pet.DoorKey());
    }
    // 说一句这个场合的。没写这个场合就不说
    public bool Say(string key) { List<NynLine> l; if (!Nyn.Lines.TryGetValue(key, out l)) return false; DateTime d = pet.Today(); NynLine[] can = l.Where(x => x.Fits(d)).ToArray(), fresh = can.Where(x => !Stale(x.Voice)).ToArray(); if (can.Length == 0) return false; Tell(fresh.Length > 0 ? fresh[pet.Dice(fresh.Length)] : can[pet.Dice(can.Length)]); Said.Add(key); return true; }
    public bool Stale(string voice) { return recent.Contains(voice); }
    // 照顺序说这几句
    public void Tell(params NynLine[] say) { play.Clear(); foreach (NynLine s in say) for (NynLine n = s; n != null; n = n.Next) play.Enqueue(n); if (play.Count > 0) Speak(play.Dequeue()); }
    // 一出戏：客人站在右边，一人一句往下演。她被戳了、你买东西了就散场
    readonly Queue<NynLine> play = new Queue<NynLine>(); string host = ""; Bitmap hostPic; public bool Playing { get { return play.Count > 0; } }
    public void Perform(string key) { List<NynLine> l; if (!Nyn.Lines.TryGetValue(key, out l) || l.Count == 0) return; play.Clear(); foreach (NynLine n in l) play.Enqueue(n); Said.Add(key); Speak(play.Dequeue()); }
    void Host(string who)
    {
        if (host == who) return; host = who; if (hostPic != null) { hostPic.Dispose(); hostPic = null; } string f = who == "" ? null : Nyn2.FaceOf(who); if (f == null || Pet.Blind) return; try { using (Animation a = new Animation(f)) { a.Seek(0, 260); hostPic = a.Now.ToBitmap(); } } catch (IOException) { }
    }
    public void Speak(NynLine n)
    {
        if (n.Who != "") Host(n.Who); else if (!Playing && pet.Now - lineTill > 1.5) Host(""); recent.Enqueue(n.Voice); while (recent.Count > 14) recent.Dequeue(); line = n; double s = Math.Max(Math.Max(play.Count > 0 ? 1.2 : 2.4, n.Seconds + (play.Count > 0 ? .35 : 1.1)), (n.Who == "" && play.Count > 0 ? .7 : 1.2) + n.Cn.Length * .1); lineTill = pet.Now + s; chatAt = Math.Max(chatAt, lineTill + 20 + pet.Dice(18)); if (n.Act != "") Do(n.Act, s + .4); shown = -1; if (n.Voice != "") pet.KeeperVoice(n.Voice);
    }
    public void Think(string s) { line = new NynLine { Jp = "……", Cn = s }; lineTill = pet.Now + 50; shown = -1; }
    public void Do(string name, double seconds)
    {
        int hour = pet.Today().Hour; if (name == "熬夜" && hour >= 5) name = "坐着"; if (!File.Exists(Nyn.At(name + ".pet"))) name = "待机"; from = pet.Now; until = pet.Now + seconds; if (act == name && reel != null) return; act = name; shown = -1; if (reel != null) reel.Close(); reel = null; pix = null;
        try { reel = new Reel(Nyn.At(name + ".pet")); pix = new Pix(reel.W, reel.H); if (reel.Count > 1 && name == "奶酪") until = Math.Max(until, from + reel.Count / (double)reel.Fps); } catch (IOException) { reel = null; }
    }
    static readonly string[] Dances = { "跳舞", "怪舞", "转圈", "踢腿", "蛋舞", "慢舞", "怪舞二", "吹喇叭", "钻头", "圆蛋", "绕圈", "扭扭", "扭扭二", "机械", "跟牛乳", "晃悠", "抱抱", "夜舞", "电舞", "电舞二", "电舞三", "一起走", "蹦跶" };
    // 半夜熬着、打瞌睡，午后犯困，平时站着坐着，隔一阵跳一段
    static readonly string[] Night = { "熬夜", "打瞌睡", "睡着", "坐着", "打游戏" }, Noon = { "打瞌睡", "待机", "坐着", "打游戏" }, Day = { "待机", "坐着", "待机", "那个那个", "打游戏" };
    void Next() { int h = pet.Today().Hour, r = pet.Dice(100); string[] rest = h < 5 ? Night : h == 13 || h == 14 || pet.Humor == "犯困" ? Noon : Day; if (r < (h < 5 ? 88 : 64)) Do(rest[pet.Dice(rest.Length)], 6 + pet.Dice(7)); else if (r < 86) Do(Dances[pet.Dice(Dances.Length)], 4 + pet.Dice(4)); else if (r < 90) Do("奶酪", 5); else if (r < 94) Do("推磨", 5); else if (r < 97) Do("摔倒", 3); else Do("敬礼", 3); }
    // 没人理她的时候自己嘀咕
    void Chat() { chatAt = pet.Now + 30 + pet.Dice(30); bool feb = pet.Today().Month == 2; string[] p = pet.ShopPlays.Where(k => feb || !Nyn.Lines[k].Any(x => x.Jp.Contains("バレンタイン"))).ToArray(); if (p.Length > 0 && pet.Dice(100) < 14) { Perform(p[pet.Dice(p.Length)]); return; } if (!Say(pet.ChatKey())) Say("闲"); }

    public string Poke()
    {
        if (Shut) return "卷帘门拉着，还有 " + ShutLeft + " 秒"; double t = pet.Now; pokes.RemoveAll(x => t - x > 20); pokes.Add(t); pet.diary.Add("戳掌柜", t); int n = pokes.Count;
        if (n >= 9) { pokes.Clear(); shutTill = t + 30; line = null; shutShown = -1; Do("待机", 1); Said.Add("拉门"); pet.Thrown(); return "她把卷帘门拉下来了：おしまい（到此为止）。三十秒后再来"; }
        if (n == 7) Say("赶人"); else if (n == 4) Say("戳烦了"); else if (n == 1 || t > lineTill - .8) Say(n > 4 ? "戳烦了" : "戳"); return n >= 7 ? "再戳她真要关门了" : n >= 4 ? "她脸色不太好" : "你戳了掌柜一下";
    }
    // 只是她动了一下的话，重画她站的那一块就够，气泡和货架不用跟着重画
    string wasLine = ""; bool all = true; float reach; public bool Quiet { get { return line == null && pet.Now > until - 60 && pet.Now - lineTill > 6; } }
    public RectangleF Dirty(RectangleF b) { string now = (Shut ? "关" + ShutLeft : "") + (line == null ? "" : line.Jp + line.Cn) + act; bool part = !all && now == wasLine && !Shut && reach > 0 && (line == null || reach <= Edge * 480 * Math.Max(b.Height / 270f, Math.Min(b.Width, b.Height * 3.15f) / 480f) + 14 * Layered.dpi); wasLine = now; all = false; return part ? new RectangleF(b.X, b.Y, Math.Min(b.Width, reach), b.Height) : b; }
    // 走一格。返回 true：画面变了，要重画
    public bool Step()
    {
        double t = pet.Now; pet.KeeperHeard(); if (Swap()) { shown = -1; all = true; } if (Shut) { bool tick = ShutLeft != shutShown; shutShown = ShutLeft; return tick; } if (shutShown >= 0) { shutShown = -1; shutTill = -1; shown = -1; Say("重新开门"); }
        if (act == "") Do("待机", 6); if (t >= until && (line == null || t >= lineTill)) { from = t; Next(); } bool gone = line != null && t >= lineTill; if (gone) { line = null; if (play.Count > 0) { Speak(play.Dequeue()); return true; } Host(""); } if (line == null && t >= chatAt && chatAt > 0) Chat(); if (reel == null) return gone; int i = Frame(t); return i != shown || gone;
    }
    int Frame(double t) { double s = Math.Max(0, t - from); return act == "奶酪" || act == "笑弯" ? reel.IndexAt(Math.Min(s, (reel.Total - .5) / reel.Fps)) : reel.IndexAt(s); }
    public void Close() { wall = comp = self = new int[0]; wallOf = null; play.Clear(); Host(""); line = null; if (reel != null) reel.Close(); reel = null; act = ""; lock (recent) { hung++; built = false; wantW = wantH = 0; foreach (Bitmap b in new[] { pic, back, next }) if (b != null) b.Dispose(); pic = back = next = null; } }

    // ---- 画 ----
    const float Top = 216.5f / 270f, Edge = 204 / 480f;   // 柜台面多高、到哪儿为止（占原图几成）
    public void Paint(Graphics g, RectangleF b, float d)
    {
        int w = (int)b.Width, h = (int)b.Height; if (w < 8 || h < 8) return; if (Shut) { using (GraphicsPath edge = Sign.Round(b, 11 * d)) { g.SetClip(edge, CombineMode.Intersect); Roller(g, b, d); g.ResetClip(); using (System.Drawing.Pen p = new System.Drawing.Pen(Color.FromArgb(92, 58, 34), 2.4f * d)) g.DrawPath(p, edge); } return; }
        float k = Math.Max(h / 270f, Math.Min(w, h * 3.15f) / 480f), top = b.Y + 270 * k * Top - (270 * k - h); if (back == null || back.Width != w || back.Height != h) Hang(w, h, k, d);
        GraphicsState s = g.Save(); g.InterpolationMode = InterpolationMode.Bilinear; g.PixelOffsetMode = PixelOffsetMode.Half; if (back != null) g.DrawImage(back, (int)b.X, (int)b.Y, w, h); g.IntersectClip(b); Body(g, b, d, top, Edge * 480 * k, h); g.Restore(s); if (hostPic != null && g.ClipBounds.Right > b.X + reach + 4) { float tall = b.Height * .82f, wide = tall * hostPic.Width / hostPic.Height; if (wide > b.Width * .3f) { wide = b.Width * .3f; tall = wide * hostPic.Height / hostPic.Width; } hostLeft = b.Right - wide - 14 * d; g.DrawImage(hostPic, new RectangleF(hostLeft, b.Bottom - tall - 3 * d, wide, tall)); } else hostLeft = hostPic == null ? b.Right : hostLeft; if (line != null && g.ClipBounds.Right > b.X + reach + 4) Talk(g, b, d);
    }
    // 布景在后台搭，搭好之前先用旧的撑着，翻页不等它
    int hung, wantW, wantH; volatile bool built;
    void Hang(int w, int h, float k, float d)
    {
        if (wantW == w && wantH == h) return; wantW = w; wantH = h; int mine = ++hung;
        System.Threading.ThreadPool.QueueUserWorkItem(x => { Bitmap b = null; try { b = Wall(w, h, k, d); } catch (Exception e) { Fault.Note(e, false); return; } lock (recent) { if (mine != hung) { b.Dispose(); return; } if (next != null) next.Dispose(); next = b; built = true; } });
    }
    Bitmap next; bool Swap() { if (!built) return false; lock (recent) { built = false; if (next == null) return false; if (back != null) back.Dispose(); back = next; next = null; return true; } }
    // 整块背景只画一回：左边货架柜台，右边面粉袋和树，窗口拉宽了中间多出来的是墙；圆角和边框也画在里头，省得每一帧都裁
    Bitmap Wall(int w, int h, float k, float d)
    {
        Bitmap o = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        using (Bitmap whole = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Graphics.FromImage(whole)) { g.Clear(Color.FromArgb(236, 230, 226)); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; if (File.Exists(Nyn.At("店面.jpg"))) using (Bitmap shop = new Bitmap(Nyn.At("店面.jpg"))) { float u = shop.Width / 480f, y = h - 270 * k, more = w - 480 * k; Action<float, float, float, float> part = (from1, to1, x, wide) => g.DrawImage(shop, new RectangleF(x, y, wide, 270 * k), new RectangleF(from1 * u, 0, (to1 - from1) * u, shop.Height), GraphicsUnit.Pixel); if (more < 2) part(0, 480, 0, 480 * k); else { part(296, 300, 294 * k, more + 10 * k); part(0, 298, 0, 298 * k); part(298, 480, 298 * k + more, 182 * k); } } }
            using (Graphics g = Graphics.FromImage(o)) using (TextureBrush t = new TextureBrush(whole)) using (GraphicsPath p = Sign.Round(new RectangleF(1.2f * d, 1.2f * d, w - 2.4f * d, h - 2.4f * d), 11 * d)) using (System.Drawing.Pen e = new System.Drawing.Pen(Color.FromArgb(92, 58, 34), 2.4f * d)) { g.Clear(Sign.Wall); g.SmoothingMode = SmoothingMode.AntiAlias; g.FillPath(t, p); g.DrawPath(e, p); }
        }
        return o;
    }
    // 她一直在柜台后面：站着、坐着、跳舞都只露上半身，柜台盖在她前头
    void Body(Graphics g, RectangleF b, float d, float top, float counter, int h)
    {
        if (reel == null) { Do("待机", 6); if (reel == null) return; } int i = Frame(pet.Now); if (i != shown || pic == null) { reel.Decode(i, pix); if (pic != null) pic.Dispose(); pic = pix.ToBitmap(); shown = i; }
        RectangleF r; bool front = Place(b, d, top, counter, h, out r); g.DrawImage(pic, r); if (front || back == null) return; Rectangle from1 = new Rectangle(0, (int)(top - b.Y), (int)counter, h - (int)(top - b.Y)); g.PixelOffsetMode = PixelOffsetMode.None; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.DrawImage(back, new Rectangle((int)b.X, (int)b.Y + from1.Y, from1.Width, from1.Height), from1, GraphicsUnit.Pixel);
    }
    // 她站哪、多大。返回 true：在柜台前面，柜台不用盖上来（现在没有这种）
    bool Place(RectangleF b, float d, float top, float counter, int h, out RectangleF r)
    {
        bool half = act == "打瞌睡" || act == "睡着" || act == "拍桌", sit = act == "坐着" || act == "熬夜" || act == "敬礼" || act == "纸片" || act == "揽客", sticker = act.StartsWith("贴") || half, dance = Dances.Contains(act) && act != "蹦跶" || act == "笑弯" || act == "跑来" || act == "摔倒", cheese = act == "奶酪"; float tall = act == "睡着" ? (top - b.Y) * .56f : half ? (top - b.Y) * .86f : act == "摔倒" ? h * .36f : act == "一起走" ? h * .9f : dance ? h * 1.04f : sit ? (top - b.Y) * 1.24f : sticker ? (top - b.Y) * 1.02f : cheese ? (top - b.Y) * .98f : h * 1.06f, wide = tall * reel.W / reel.H; if (!cheese && wide > counter * .97f) { wide = counter * .97f; tall = wide * reel.H / reel.W; } float foot = act == "摔倒" ? top + tall * .15f : dance || sit ? Math.Max(b.Y + 5 * d + tall, top + tall * .18f) : sticker || cheese ? top + 6 * d : b.Y + 5 * d + tall, x = cheese ? b.X : b.X + counter * .52f - wide / 2; if (x < b.X + 2 * d && !cheese) x = b.X + 2 * d;
        reach = Math.Max(counter, x + wide - b.X) + 2 * d; r = new RectangleF(x, foot - tall, wide, tall); return false;
    }
    // 轻量模式：她只是换了一帧，就自己把那一小块拼好直接贴上窗口，不走整套重画（省九成）。拼不了返回 false，照老办法画
    int[] wall = new int[0], comp = new int[0], self = new int[0]; Bitmap wallOf; int wallW;
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr w); [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr w, IntPtr dc); [DllImport("gdi32.dll")] static extern int SetDIBitsToDevice(IntPtr dc, int x, int y, int w, int h, int sx, int sy, int first, int lines, int[] bits, int[] head, int use);
    public Bitmap Patch() { if (comp.Length == 0 || wallW == 0) return null; Bitmap b = new Bitmap(wallW, comp.Length / wallW, PixelFormat.Format32bppRgb); BitmapData l = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, b.PixelFormat); for (int y = 0; y < b.Height; y++) Marshal.Copy(comp, y * b.Width, l.Scan0 + y * l.Stride, b.Width); b.UnlockBits(l); return b; }   // 自测看图用
    public unsafe bool Quick(IntPtr window, RectangleF b, float d)
    {
        int w = (int)b.Width, h = (int)b.Height; if (Shut || reel == null || pix == null || back == null || back.Width != w || back.Height != h || hostPic != null && hostLeft < b.X + reach) return false;
        float k = Math.Max(h / 270f, Math.Min(w, h * 3.15f) / 480f), top = b.Y + 270 * k * Top - (270 * k - h), counter = Edge * 480 * k; RectangleF r; bool front = Place(b, d, top, counter, h, out r); int rw = Math.Min(w, (int)reach + 1), bx = (int)b.X, by = (int)b.Y;
        if (wallOf != back || wallW != rw) { wallOf = back; wallW = rw; wall = new int[rw * h]; BitmapData l = back.LockBits(new Rectangle(0, 0, rw, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); for (int y = 0; y < h; y++) Marshal.Copy(l.Scan0 + y * l.Stride, wall, y * rw, rw); back.UnlockBits(l); }
        int i = Frame(pet.Now); if (i != shown) { reel.Decode(i, pix); shown = i; if (pic != null) pic.Dispose(); pic = null; }
        int x0 = Math.Max(0, (int)Math.Floor(r.X) - bx), x1 = Math.Min(rw, (int)Math.Ceiling(r.Right) - bx + 1), y0 = Math.Max(0, (int)Math.Floor(r.Y) - by), y1 = Math.Min(h, (int)Math.Ceiling(r.Bottom) - by + 1), cut = front ? h : (int)(top - b.Y), n = x1 - x0; if (!front && r.Right <= bx + (int)counter) y1 = Math.Min(y1, cut); int m = y1 - y0; if (n < 1 || m < 1) return false;
        if (comp.Length != wall.Length) comp = new int[wall.Length]; Buffer.BlockCopy(wall, 0, comp, 0, wall.Length * 4); if (self.Length < n * m) self = new int[n * m];
        fixed (int* s0 = self) fixed (int* c0 = comp)
        {
            pix.Draw(s0, n, n, m, r.X + r.Width / 2 - bx - x0, r.Y + r.Height / 2 - by - y0, r.Width, r.Height, 0, false, null);
            for (int y = 0; y < m; y++)
            {
                uint* s = (uint*)s0 + y * n, o = (uint*)c0 + (y + y0) * rw + x0; int stop = n, x = 0; if (y + y0 >= cut) x = Math.Max(0, (int)counter - x0);
                for (; x < stop; x++) { uint v = s[x], a = v >> 24; if (a == 0) continue; if (a == 255) { o[x] = v; continue; } uint u = 256 - a, z = o[x]; o[x] = v + (((z & 0xFF00FF) * u >> 8 & 0xFF00FF) | ((z >> 8 & 0xFF00FF) * u & 0xFF00FF00)); }
            }
        }
        IntPtr dc = GetDC(window); if (dc == IntPtr.Zero) return false; int done = SetDIBitsToDevice(dc, bx, by, rw, h, 0, 0, 0, h, comp, new[] { 40, rw, -h, 1 | 32 << 16, 0, 0, 0, 0, 0, 0 }, 0); ReleaseDC(window, dc); return done != 0;
    }
    float hostLeft; static readonly StringFormat wrap = new StringFormat(StringFormat.GenericTypographic) { Trimming = StringTrimming.EllipsisCharacter };
    void Talk(Graphics g, RectangleF b, float d)
    {
        bool lots = line.Jp.Length > (line.Who != "" ? 14 : 30); string say = line.Who != "" && hostPic == null ? line.Who + "「" + line.Jp + "」" : line.Jp; using (Font jp = new Font("Yu Gothic UI", (lots ? 13 : 17) * d, FontStyle.Bold, GraphicsUnit.Pixel)) using (Font cn = new Font("Microsoft YaHei UI", (lots ? 12 : 14) * d, GraphicsUnit.Pixel))
        {
            float x = b.X + Edge * 480 * Math.Max(b.Height / 270f, Math.Min(b.Width, b.Height * 3.15f) / 480f) + 30 * d, most = Math.Max(90 * d, hostLeft - x - 34 * d); bool him = line.Who != ""; SizeF a = g.MeasureString(say, jp, (int)most, wrap), c = line.Cn == "" ? SizeF.Empty : g.MeasureString(line.Cn, cn, (int)most, wrap); a.Height = Math.Min(a.Height, (lots ? 96 : 52) * d); c.Height = Math.Min(c.Height, (lots ? 72 : 62) * d); float w = Math.Max(a.Width, c.Width) + 26 * d, h = a.Height + c.Height + 20 * d, y = b.Y + Math.Max(8 * d, (b.Height - h) * .36f); if (him) x = Math.Max(x, hostLeft - w - 12 * d); RectangleF r = new RectangleF(x, y, w, h);
            using (GraphicsPath p = Sign.Round(r, 10 * d)) using (GraphicsPath tail = new GraphicsPath()) using (System.Drawing.Pen e = new System.Drawing.Pen(Sign.Ink, 1.8f * d) { LineJoin = LineJoin.Round })
            {
                float ty = y + h * .55f; float tx = him ? x + w : x, u = him ? -d : d; tail.AddPolygon(new[] { new PointF(tx + 2 * u, ty - 8 * d), new PointF(tx - 14 * u, ty + 3 * d), new PointF(tx + 2 * u, ty + 8 * d) }); g.DrawPath(e, p); g.DrawPath(e, tail); g.FillPath(Brushes.White, p); g.FillPath(Brushes.White, tail);
            }
            using (Brush q = new SolidBrush(him ? Color.FromArgb(30, 84, 170) : Sign.Red)) g.DrawString(say, jp, q, new RectangleF(x + 13 * d, y + 9 * d, most + 2 * d, a.Height + 2 * d), wrap); using (Brush q = new SolidBrush(Sign.Ink)) g.DrawString(line.Cn, cn, q, new RectangleF(x + 13 * d, y + 11 * d + a.Height, most + 2 * d, c.Height + 2 * d), wrap);
        }
    }
    void Roller(Graphics g, RectangleF b, float d)
    {
        Sign.Fade(g, Color.FromArgb(186, 190, 196), Color.FromArgb(138, 142, 150), b); using (System.Drawing.Pen p = new System.Drawing.Pen(Color.FromArgb(112, 116, 124), 1.4f * d)) for (float y = b.Y + 10 * d; y < b.Bottom; y += 13 * d) g.DrawLine(p, b.X, y, b.Right, y);
        RectangleF r = new RectangleF(b.X + b.Width / 2 - 130 * d, b.Y + b.Height / 2 - 48 * d, 260 * d, 96 * d); Sign.Fill(g, r, 6 * d, Color.FromArgb(216, 172, 120), Color.FromArgb(92, 58, 34), 2.4f * d); Sign.Word(g, "おしまい", 30 * d, Sign.Red, r.X + r.Width / 2, r.Y + 32 * d, 1, r.Width - 20 * d); Sign.Word(g, "掌柜让你戳跑了，" + ShutLeft + " 秒后开门", 16 * d, Sign.Ink, r.X + r.Width / 2, r.Y + 70 * d, 1, r.Width - 20 * d);
    }
}

partial class Pet
{
    Stall stall; public Stall Keeper { get { return stall ?? (stall = new Stall(this)); } } public int Dice(int n) { return rnd.Next(n); }
    public static readonly string[] Pantry = { "鸡蛋", "牛奶", "小麦粉", "板巧克力" }; static readonly string[] never = { "鸡蛋", "牛奶", "小麦粉" };   // 声剧里她说没有的那三样
    // ---- 熟不熟：看一共买过几回 ----
    static readonly int[] rankAt = { 0, 5, 20, 60 }; public static readonly string[] Terms = { "生客", "熟客", "老主顾", "自家人" }; static readonly double[] cheap = { 1, .85, .7, .55 };
    public int Term { get { int n = Lifetime("买东西"); return Array.FindLastIndex(rankAt, k => n >= k); } }

    // ---- 今天什么没货、什么推荐：按日子定的，关了重开也不变 ----
    string stockDay = ""; string[] gone = new string[0]; string pick1 = ""; readonly Dictionary<string, int> nag = new Dictionary<string, int>();
    void Stock()
    {
        DateTime d = Today(); string day = Memo.Day(d); if (day == stockDay) return; stockDay = day; nag.Clear(); Random r = new Random(d.Year * 1000 + d.DayOfYear); string[] things = Goods.Where(g => !g.Wear && !Pantry.Contains(g.Name)).Select(g => g.Name).ToArray(); List<string> no = new List<string> { never[r.Next(3)] }; if (r.Next(100) < 60) no.Add(things[r.Next(things.Length)]);
        if (d.Month == 2 && d.Day == 14) no = never.ToList(); if (d.Month == 8 && d.Day == 15) no.Clear(); gone = no.ToArray(); string[] can = Goods.Where(g => !no.Contains(g.Name) && !(g.Wear && memo["行头 " + g.Name] != null)).Select(g => g.Name).ToArray(); pick1 = d.Month == 2 && d.Day == 14 ? "板巧克力" : can[r.Next(can.Length)];
    }
    public string[] NoStock { get { Stock(); return gone; } } public string Special { get { Stock(); return pick1; } }
    bool Valentine { get { DateTime d = Today(); return d.Month == 2 && d.Day == 14; } } int Bars { get { string s = memo["情人节板巧"]; string[] p = (s ?? "").Split(' '); int n; return p.Length == 2 && p[0] == Memo.Day(Today()) && int.TryParse(p[1], out n) ? n : 0; } }
    bool Found(string name) { string day = Memo.Day(Today()); return memo["翻出来 " + name] == day || Treated; } bool Treated { get { return memo["掌柜吃上了"] == Memo.Day(Today()); } }
    public bool SoldOut(Good g) { return g.Name == "板巧克力" && Valentine ? Bars >= 2 : NoStock.Contains(g.Name) && !Found(g.Name); }
    public int PriceOf(Good g) { Stock(); double k = cheap[Term]; if (g.Name == pick1) k *= .7; else if (gone.Contains(g.Name) && Found(g.Name)) k *= .8; DateTime d = Today(); if (d.Month == 8 && d.Day == 15) k *= .8; k *= Deal; return Math.Max(1, (int)Math.Ceiling(g.Cost * k - 1e-6)); }
    // 没货的你非要按：说三四遍没有，才肯弯腰看一眼。熟客少磨一遍
    string Nag(Good g)
    {
        diary.Add("听说没有", Now); if (g.Name == "板巧克力" && Valentine) { Keeper.Say("没货二"); return "一共就两块，真没有了"; } int n; nag.TryGetValue(g.Name, out n); nag[g.Name] = ++n; int need = 3 + (Today().DayOfYear + g.Name.Length) % 2 - (Term >= 2 ? 1 : 0);
        if (n > need) { nag.Remove(g.Name); memo["翻出来 " + g.Name] = Memo.Day(Today()); memo.Save(); diary.Add("磨出货", Now); Keeper.Say("翻出来"); Post("磨出货", null, g.Name); return "翻出来了，今天便宜两成"; }
        Keeper.Say(n == 1 ? "没货一" : n == 2 ? "没货二" : Valentine ? "没货三：情人节" : Pantry.Contains(g.Name) ? "没货三：材料" : "没货三"); return n == 1 ? "ないです。" + g.Name + "没有" : n == 2 ? "她说真没有。真的吗" : "她往柜台底下瞟了一眼";
    }
    string lastBuy = ""; int sameBuy;
    void Bought(Good g, int cost, int was)
    {
        if (DayN("谈妥") > 0) DaySet("谈妥", 0); haggle = 0; if (g.Wear || cost >= 40) Note1("客人买了" + g.Name);         if (g.Name == "板巧克力" && Valentine) memo["情人节板巧"] = Memo.Day(Today()) + " " + (Bars + 1); if (g.Name == lastBuy) sameBuy++; else { lastBuy = g.Name; sameBuy = 1; } if (Term > was) { diary.Add("熟客升级", Now); if (!Keeper.Say("升级")) Keeper.Say("买了"); return; }
        string own = "买了：" + g.Name; Keeper.Say((sameBuy == 1 || g.Wear) && HasLines(own) ? own : g.Wear ? "买了：行头" : cost >= 40 ? "买了：贵的" : sameBuy >= 3 && sameBuy % 2 == 1 ? "买了：重复" : "买了");
    }
    // 戳到关门那一下
    public void Thrown() { diary.Add("被赶出店", Now); Medal("请你出去"); }
    string Dance1() { if (Keeper.Shut) return "门关着呢"; if (Term == 0) { Keeper.Say("不跳"); return "再买 " + (rankAt[1] - Lifetime("买东西")) + " 样，混成熟客她就跳"; } Keeper.Say("跳舞"); diary.Add("看掌柜跳舞", Now); return "她在柜台后面跳起来了"; }
    // 端菜给她，一天一回。吃到爱吃的，今天没有「没货」
    public static readonly string[] NynLoves = { "巧克力大雪糕", "曲奇☆", "手作巧克力", "蛋奶布丁" };
    public string FeedKeeper(string dish)
    {
        if (Plates(dish) == 0) return "没有这道菜"; if (Keeper.Shut) return "门关着呢"; if (memo["喂掌柜"] == Memo.Day(Today())) return "她今天吃过了，肚子也ないです"; PutPlate(dish, -1); memo.Mark("喂掌柜", Today()); bool love = NynLoves.Contains(dish); if (love) memo.Mark("掌柜吃上了", Today()); memo.Save(); diary.Add("喂掌柜", Now);
        if (dish == Dish.Mess) { Keeper.Say("吃到怪的"); return "她看了一眼答辩，往后退了一步"; } Keeper.Say(love ? "吃到爱吃的" : "吃了"); return love ? "她高兴坏了，今天样样有货" : "她吃了，说还行";
    }

    // ---- 出声。跟古神共用一张嘴，人家正说着就只出字 ----
    public string KeeperRang; public void KeeperVoice(string name)
    {
        string f = Nyn.At(name + ".mp3"); if (!File.Exists(f)) return; KeeperRang = name; if (Blind || set.Volume == 0 || HushNow || Leaving || guestOut.Playing && talker != "掌柜") return;
        Task.Run(() => { Clip c = Decoder.Load(f); try { BeginInvoke((Action)(() => { if (c.Error != null || Leaving || HushNow || pad == null) return; guestClip = c; talker = "掌柜"; guestOut.Play(c.Pcm, set.Volume / 100.0); guestRest = Now + c.Seconds + 8; })); } catch (InvalidOperationException) { } });
    }

    // ---- 搭话。她只有录过的那些话：接了 AI 就让 AI 从里头挑最接得上的，没接就按客人说到的词想 ----
    Task<string> keeperAsk; double keeperSent; string keeperFor; NynLine[] keeperCan = new NynLine[0]; readonly List<string> keeperLog = new List<string>(); public string LastKeeper { get; private set; }
    public NynLine[] Sayable { get { DateTime d = Today(); return Nyn.Voices.Where(v => v.Who == "" && !v.Only && v.Fits(d)).ToArray(); } }
    public string TalkToKeeper(string words)
    {
        words = (words ?? "").Trim(); if (words == "") return "你张了张嘴"; if (Keeper.Shut) return "隔着卷帘门，她听不见"; if (words.Length > 120) words = words.Substring(0, 120); diary.Add("跟掌柜搭话", Now); string heard = Overheard(words); if (!ai.Current.Ready || OffLine || keeperAsk != null) { ByHeart(words, heard != null); return "你：" + words; }
        PastTalk(); string talk = string.Join("\n", keeperLog.Skip(Math.Max(0, keeperLog.Count - 8)).ToArray()), ask = (talk == "" ? "" : "刚才聊的：\n" + talk + "\n\n") + "客人说：" + words; keeperCan = Sayable; string sys = KeeperSoul(keeperCan); LastKeeper = sys + "\n====\n" + ask; AiPick k = ai.Current; keeperFor = words; keeperSent = Now; Keeper.Think("（她在想）"); keeperAsk = Task.Run(() => AiClient.Say(k, sys, new[] { ask }, null)); return "你：" + words;
    }
    void ByHeart(string words, bool noted) { NynLine n = Nyn.Heard(words, Today(), Keeper.Stale, Dice); if (n != null) { Keeper.Tell(n); Keeper.Said.Add("答：" + n.Voice); } else Keeper.Say(noted ? "记下了" : "答不上"); }
    public void KeeperHeard()
    {
        if (keeperAsk == null) return; if (!keeperAsk.IsCompleted) { if (Now - keeperSent > 40) { Task<string> late = keeperAsk; late.ContinueWith(k => { Exception seen = k.Exception; }); keeperAsk = null; ByHeart(keeperFor, false); } return; }
        Task<string> done = keeperAsk; keeperAsk = null; if (done.IsFaulted) { Exception seen = done.Exception; offAt = Now; ByHeart(keeperFor, false); return; } AiAside(done.Result); NynLine[] n = KeeperPick(done.Result, keeperCan); if (n.Length == 0) { ByHeart(keeperFor, false); return; }
        keeperLog.Add("客人：" + keeperFor); keeperLog.Add("你：" + string.Join("，", n.Select(x => x.Cn).ToArray())); if (keeperLog.Count > 16) keeperLog.RemoveRange(0, 2); KeepTalk(); Keeper.Tell(n); Keeper.Said.Add("答：" + n[0].Voice);
    }
    // AI 回的是编号，最多两句；它要是把话写出来了，也只认录过的那句。编的一概不说
    public static NynLine[] KeeperPick(string raw, NynLine[] can)
    {
        string s = Regex.Replace(raw ?? "", "【[^】]*】", "").Trim(); int k = s.IndexOf('\n'); if (k > 0) s = s.Substring(0, k); List<NynLine> l = new List<NynLine>(); foreach (Match m in Regex.Matches(s, @"\d+")) { int i; if (int.TryParse(m.Value, out i) && i >= 1 && i <= can.Length && !l.Contains(can[i - 1]) && l.Count < 2) l.Add(can[i - 1]); }
        if (l.Count == 0 && s.Length > 1) { NynLine same = can.Where(v => v.Cn.Length > 1 && (s.Contains(Plain(v.Cn)) || s.Contains(Plain(v.Jp)))).OrderByDescending(v => v.Cn.Length).FirstOrDefault(); if (same != null) l.Add(same); } return l.Select(v => new NynLine { Voice = v.Voice, Jp = v.Jp, Cn = v.Cn, Act = v.Act }).ToArray();
    }
    static string Plain(string s) { return s.Trim(' ', '～', '~', '。', '！', '!', '？', '?', '…', '—', '♪'); }
    static string Clip1(string s, int most) { return s.Length > most ? s.Substring(0, most) + "…" : s; }
    // 道理和群里的古神也知道她
    string ShopBrief() { string[] no = Goods.Where(g => NoStock.Contains(g.Name) && !Found(g.Name)).Select(g => g.Name).ToArray(); return "\n小卖部掌柜叫 NYN 姐贵，一只看店的灰老鼠姑娘，口头禅「ないです」（没有）。今天" + (no.Length == 0 ? "样样有货" : string.Join("、", no) + "没货") + "，推荐" + Special + "，主人在她那儿是" + Terms[Term] + "。"; }

    void AskKeeper() { if (pad == null || Blind) return; Rectangle r = pad.Bounds; new AskBox(new Point(r.X + r.Width / 2, r.Y + (int)(400 * dpi)), Scr.WorkingArea, (s, p) => { TalkToKeeper(s); }, false, ai.Current.Ready ? "跟掌柜说点什么" : "跟掌柜说：有鸡蛋吗 / 便宜点 / 你好可爱").Show(); }
    // 小卖部这一页
    IEnumerable<PadRow> ShopRows()
    {
        List<PadRow> l = new List<PadRow>(); Stock(); int n = Lifetime("买东西"), r = Term; bool shut = Keeper.Shut; l.Add(new PadRow { Title = "柜台", Tall = 196, Art = (g, b, d) => Keeper.Paint(g, b, d), Do = () => Keeper.Poke() });
        l.Add(new PadRow { Title = "NYN 姐贵（今天" + Humor + "）", Face = "掌柜", Right = Terms[r] + (r == 0 ? "" : "，" + (cheap[r] * 100 % 10 == 0 ? (cheap[r] * 10).ToString("0") : (cheap[r] * 100).ToString("0")) + " 折"), Note = r < 3 ? "再买 " + (rankAt[r + 1] - n) + " 样就是" + Terms[r + 1] + (r == 0 ? "，便宜，还给你跳舞" : "，更便宜") : "买了 " + n + " 样了，拿你当自家人", Bar = r < 3 ? (n - rankAt[r]) / (double)(rankAt[r + 1] - rankAt[r]) : 1, Button = "搭话", Button2 = "跳一个", Do = () => { if (Keeper.Shut) return "卷帘门拉着呢"; AskKeeper(); return "想说什么"; }, Do2 = Dance1 });
        string[] plates = memo["喂掌柜"] == stockDay ? new string[0] : Dishes.Select(d => d.Name).Where(x => Plates(x) > 0).OrderByDescending(x => NynLoves.Contains(x)).Take(1).ToArray(); foreach (string p0 in plates) { string p = p0; l.Add(new PadRow { Title = "请掌柜吃「" + p + "」", Note = NynLoves.Contains(p) ? "她馋这个很久了" : "一天一盘。做点甜的她更高兴", Button = "端给她", Do = () => FeedKeeper(p) }); }
        l.AddRange(PlayRows()); foreach (int part in new[] { 0, 1, 2 })
        {
            l.Add(Head1(part == 0 ? "做点心的材料" : part == 1 ? "尊尼获架上的货" : "Cookie☆ 行头，买了就是你的"));
            foreach (Good g0 in Goods.Where(x => (x.Wear ? 2 : Pantry.Contains(x.Name) ? 0 : 1) == part).OrderBy(x => x.Name == Special ? 0 : 1))
            {
                Good g = g0; bool own = g.Wear && memo["行头 " + g.Name] != null, on = Wearing == g.Name, no = !own && SoldOut(g), star = !own && !no && g.Name == Special, dug = !own && !no && NoStock.Contains(g.Name); int cost = PriceOf(g), have = part == 0 ? Bag(g.Name) : 0;
                l.Add(new PadRow { Title = g.Name, Face = g.Face, Hat = g.Wear ? g.Name : null, Right = star ? "今日推荐" : dug ? "柜台底下翻的" : have > 0 ? "有 " + have + " 份" : "", Note = own ? on ? "正戴着" : "在柜子里" : no ? "掌柜说没有。真没有？多问两遍" : g.Name == LockGood && Locked ? "在岗，到 " + Clock(DateTime.ParseExact(memo["锁到"], "yyyyMMddHHmm", null), Today()) : g.Tip, Kind = own || no ? -1 : g.Kind, Button = own ? on ? "摘下来" : "戴上" : no ? "ないです" : cost.ToString(), Can = !shut && (own || !no && Coffer[g.Kind] >= cost), Nag = !shut, Do = () => Shop(g.Name) });
            }
        }
        return l;
    }
}
