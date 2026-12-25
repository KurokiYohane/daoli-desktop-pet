// 说的道理桌宠：连续剧。一出戏分好几集，隔一阵演一集，古神上门来演；到了岔路口问你怎么办，选什么后面就演什么。剧本在「连续剧.txt」，AI 写的在「AI连续剧.txt」
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

class Way { public string Text = "", To; public string[] Effects = new string[0]; }
class Episode { public string Id, Lead, With; public double Gap = 2; public readonly List<string[]> Lines = new List<string[]>(); public readonly List<Way> Ways = new List<Way>(); }
class Saga
{
    public string Raw;
    public string Name; public readonly List<string[]> Cast = new List<string[]>(); public readonly List<string[]> Need = new List<string[]>(); public readonly List<Episode> Parts = new List<Episode>();
    public Episode Part(string id) { return Parts.FirstOrDefault(p => p.Id == id); }

    // 读剧本。写错的那一出整出不要，bad 里说哪儿错了
    public static List<Saga> Read(IEnumerable<string> lines, List<string> bad)
    {
        List<Saga> all = new List<Saga>(); Saga s = null; Episode e = null; string wrong = null; Action end = () => { if (s == null) return; string w = wrong ?? s.Wrong(); if (w == null) all.Add(s); else bad.Add("《" + s.Name + "》" + w); };
        foreach (string raw in lines)
        {
            string x = raw.Trim('\uFEFF', ' ', '\t', '\u3000'); if (x == "" || x[0] == '#') continue; Match m;
            if ((m = Regex.Match(x, @"^《([^》|=~]{1,20})》$")).Success) { end(); s = new Saga { Name = m.Groups[1].Value }; e = null; wrong = null; continue; }
            if (s == null || wrong != null) continue;
            if ((m = Regex.Match(x, @"^开头\s*=\s*(.+)$")).Success) { foreach (string k in m.Groups[1].Value.Split('，', ',')) { string[] p = k.Trim().Split(' '); int n; if (p.Length == 2 && int.TryParse(p[1], out n)) s.Need.Add(p); else wrong = "开头写错了：" + k; } }
            else if ((m = Regex.Match(x, @"^角色\s*(\S+)\s*=\s*(\S+)$")).Success) s.Cast.Add(new[] { m.Groups[1].Value, m.Groups[2].Value });
            else if ((m = Regex.Match(x, @"^第(\S+?)集\s+(\S+?)(?:\s+带\s*(\S+?))?(?:\s+隔\s*(\d{1,3})\s*小时)?$")).Success) { e = new Episode { Id = m.Groups[1].Value, Lead = m.Groups[2].Value, With = m.Groups[3].Success ? m.Groups[3].Value : null }; if (m.Groups[4].Success) e.Gap = int.Parse(m.Groups[4].Value); s.Parts.Add(e); }
            else if (e == null) wrong = "还没写第几集就开演了：" + x;
            else if ((m = Regex.Match(x, @"^(?:[-－]\s*(\S.*?)\s*)?[>＞]\s*(\S+)\s*(.*)$")).Success) e.Ways.Add(new Way { Text = m.Groups[1].Value, To = m.Groups[2].Value.Trim('第', '集'), Effects = m.Groups[3].Value.Split(new[] { ' ', '\u3000' }, StringSplitOptions.RemoveEmptyEntries) });
            else if ((m = Regex.Match(x, @"^([^：:\s]{1,8})[：:]\s*(\S.*)$")).Success) e.Lines.Add(new[] { m.Groups[1].Value, m.Groups[2].Value });
            else wrong = "这行看不懂：" + x;
        }
        end(); return all;
    }
    static readonly Regex Eff = new Regex(@"^(?:(心情|轮椅|韭菜盒子|道理头|冰块)([+-]\d{1,3})|(盒子|铜钱|清静|闹贼)|奖状:(\S+)|(\S+?)&(\S+?)([+-]\d{1,2})|(\S+?)([+-]\d{1,2}))$");
    public static Match Effect(string s) { return Eff.Match(s); }
    string Wrong()
    {
        if (Parts.Count == 0) return "一集也没有"; if (Cast.Count == 0) return "没写角色"; HashSet<string> who = new HashSet<string>(Cast.Select(c => c[0])); if (Parts.Select(p => p.Id).Distinct().Count() < Parts.Count) return "有两集号码一样";
        foreach (Episode p in Parts)
        {
            if (!who.Contains(p.Lead) || p.With != null && !who.Contains(p.With)) return "第" + p.Id + "集的角色没写在前头"; if (p.Lines.Count == 0) return "第" + p.Id + "集没有词"; if (p.Ways.Count == 0) return "第" + p.Id + "集没写接下来演什么"; if (p.Ways.Count > 3) return "第" + p.Id + "集最多三个选项";
            if (p.Ways.Count > 1 && p.Ways.Any(w => w.Text == "")) return "第" + p.Id + "集的选项没写字"; foreach (string[] l in p.Lines) if (l[0] != "道理" && l[0] != "问" && !who.Contains(l[0])) return "第" + p.Id + "集里「" + l[0] + "」没写在角色里";
            foreach (Way w in p.Ways) { if (w.To != "完" && Part(w.To) == null) return "没有第" + w.To + "集"; foreach (string x in w.Effects) { Match m = Effect(x); if (!m.Success || m.Groups[5].Success && !(who.Contains(m.Groups[5].Value) && who.Contains(m.Groups[6].Value)) || m.Groups[8].Success && !who.Contains(m.Groups[8].Value)) return "结果看不懂：" + x; } }
        }
        return null;
    }
}

// 问你一句，两三个选项，点一个
class AskCard : Layered
{
    readonly string ask; readonly string[] opts; readonly Bitmap img; readonly RectangleF[] rows; int over = -1, drew = -2; readonly double born; readonly double wait; public int Picked = -1;
    public AskCard(string ask, string[] opts, double t, double wait)
    {
        this.ask = ask; this.opts = opts; born = t; this.wait = wait; Text = "问你"; Cursor = Cursors.Hand; float d = dpi; int w = (int)(316 * d); float y;
        using (Bitmap b = new Bitmap(1, 1)) using (Graphics g = Graphics.FromImage(b)) using (Font f = new Font("Microsoft YaHei UI", 15 * d, FontStyle.Bold, GraphicsUnit.Pixel)) y = g.MeasureString(ask, f, w - (int)(36 * d)).Height + 22 * d;
        rows = opts.Select((o, i) => new RectangleF(16 * d, y + i * 38 * d, w - 32 * d, 32 * d)).ToArray(); img = new Bitmap(w, (int)(y + opts.Length * 38 * d + 12 * d), PixelFormat.Format32bppPArgb); Size = img.Size;
        MouseMove += delegate(object o, MouseEventArgs e) { over = Hit(e.Location); }; MouseLeave += delegate { over = -1; }; MouseDown += delegate(object o, MouseEventArgs e) { int i = Hit(e.Location); if (i >= 0) Picked = i; };
    }
    int Hit(Point p) { return Array.FindIndex(rows, r => r.Contains(p)); }
    public double Left1(double t) { return wait - (t - born); }
    public void Follow(double t, Point at)
    {
        if (Location != at) Location = at; int key = over * 100 + (int)(Math.Max(0, Left1(t)) / wait * 50); if (key != drew && !Blind) { drew = key; Paint1(t); } if (!Visible) Show();
    }
    void Paint1(double t)
    {
        float d = dpi; using (Graphics g = Pen(img)) using (GraphicsPath p = Round(new RectangleF(2 * d, 2 * d, img.Width - 4 * d, img.Height - 4 * d), 16 * d)) using (Brush back = new SolidBrush(Color.FromArgb(252, 246, 230))) using (System.Drawing.Pen e = new System.Drawing.Pen(Color.FromArgb(16, 82, 214), 3 * d)) using (Font f = new Font("Microsoft YaHei UI", 15 * d, FontStyle.Bold, GraphicsUnit.Pixel)) using (StringFormat c = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
        {
            g.Clear(Color.Transparent); g.FillPath(back, p); g.DrawPath(e, p); g.DrawString(ask, f, Brushes.Black, new RectangleF(18 * d, 12 * d, img.Width - 36 * d, rows[0].Y - 14 * d));
            for (int i = 0; i < rows.Length; i++) using (GraphicsPath q = Round(rows[i], 12 * d)) using (Brush b = new SolidBrush(i == over ? Color.FromArgb(255, 206, 70) : Color.FromArgb(255, 230, 150))) { g.FillPath(b, q); g.DrawString(opts[i], f, Brushes.Black, rows[i], c); }
            float left = (float)Math.Max(0, Left1(t) / wait); using (Brush b = new SolidBrush(Color.FromArgb(0, 170, 60))) g.FillRectangle(b, 18 * d, img.Height - 9 * d, (img.Width - 36 * d) * left, 3 * d);   // 还剩多久
        }
        Push(img, 255);
    }
    protected override void OnFormClosed(FormClosedEventArgs e) { img.Dispose(); base.OnFormClosed(e); }
}

partial class Pet
{
    // ---- 问你一句 ----
    static string Asks(string k) { switch (k) { case "认识": return "认识满几天"; case "熟人": return "交情过 20 的古神"; case "铁哥们": return "铁哥们"; case "仇人": return "跟你有仇的古神"; case "见过": return "见过的古神"; case "被偷": return "盒子被偷过"; case "点它": return "戳过道理"; case "看完一出": return "看完的小剧场"; case "收菜": return "收过的菜"; case "擂台赢了": return "打歌赢过"; default: return k; } }
    AskCard askCard; Action<int> askDone; int askQuiet; public int? ForceAnswer; public int Asked;   // ForceAnswer：测试用，马上替你选
    public bool Asking { get { return askCard != null; } }
    void AskYou(string ask, string[] opts, int quiet, Action<int> done) { DropAsk(); Asked++; askQuiet = quiet; askDone = done; askCard = new AskCard(ask, opts, Now, 40) { Owner = this, TopMost = set.Top }; }   // 四十秒没理它就按 quiet 算
    void DropAsk() { if (askCard != null) askCard.Close(); askCard = null; askDone = null; }
    void AskStep(double t)
    {
        if (askCard == null) return; int pick = askCard.Picked; if (pick < 0 && ForceAnswer != null) pick = ForceAnswer.Value < 0 ? rnd.Next(100) % 2 : ForceAnswer.Value; if (pick < 0 && askCard.Left1(t) <= 0) pick = askQuiet;
        if (pick >= 0) { Action<int> go = askDone; DropAsk(); if (go != null) go(pick); return; }
        Rectangle a = Scr.WorkingArea; int x = (int)(lookX - askCard.Width / 2), y = (int)(lookY - baseH * bodyK - askCard.Height - 16 * dpi); if (y < a.Top) { y = (int)Math.Min(lookY - askCard.Height, a.Bottom - askCard.Height); x = (int)(lookX + (side > 0 ? -1 : 1) * (Half + askCard.Width / 2 + 12 * dpi) - askCard.Width / 2); }
        askCard.Follow(t, new Point(Math.Max(a.Left, Math.Min(a.Right - askCard.Width, x)), Math.Max(a.Top, Math.Min(a.Bottom - askCard.Height, y))));
    }

    // ---- 连续剧 ----
    List<Saga> sagas; DateTime sagaStamp; double sagaLook; public readonly List<string> SagaBad = new List<string>(); static string SagaPath { get { return Path.Combine(Program.Dir, "连续剧.txt"); } } static string AiSagaPath { get { return Path.Combine(Program.Dir, "AI连续剧.txt"); } }
    public List<Saga> Sagas
    {
        get
        {
            if (sagas != null && Now < sagaLook) return sagas; sagaLook = Now + 30; DateTime now = File.GetLastWriteTimeUtc(SagaPath).AddTicks(File.GetLastWriteTimeUtc(AiSagaPath).Ticks % 10000000000000); if (sagas != null && now == sagaStamp) return sagas; sagaStamp = now; SagaBad.Clear(); sagas = new List<Saga>();
            foreach (string f in new[] { SagaPath, AiSagaPath }) try { if (File.Exists(f)) sagas.AddRange(Saga.Read(File.ReadAllLines(f), SagaBad).Where(s => !sagas.Any(o => o.Name == s.Name)).ToArray()); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            return sagas;
        }
    }
    // 记在「道理记得的事」里：连载 = 剧名|第几集|几点以后演|角色=谁;角色=谁
    class Show1 { public Saga S; public Episode E; public DateTime At; public Dictionary<string, string> Who; }
    Show1 Running()
    {
        string[] p = (memo["连载"] ?? "").Split('|'); if (p.Length != 4) return null; Saga s = Sagas.FirstOrDefault(x => x.Name == p[0]); Episode e = s == null ? null : s.Part(p[1]); DateTime at; Dictionary<string, string> who = p[3].Split(';').Select(x => x.Split('=')).Where(x => x.Length == 2).GroupBy(x => x[0]).ToDictionary(g => g.Key, g => g.First()[1]);
        if (e == null || !DateTime.TryParseExact(p[2], "yyyyMMddHHmm", null, System.Globalization.DateTimeStyles.None, out at) || s.Cast.Any(c => !who.ContainsKey(c[0]) || !table.Gods.Any(g => g.Name == who[c[0]]))) { memo["连载"] = null; return null; }   // 剧本改了、古神没了：这出就不演了
        return new Show1 { S = s, E = e, At = at, Who = who };
    }
    void Air(Saga s, string part, DateTime at, Dictionary<string, string> who) { memo["连载"] = s.Name + "|" + part + "|" + at.ToString("yyyyMMddHHmm") + "|" + string.Join(";", who.Select(k => k.Key + "=" + k.Value).ToArray()); memo.Save(); }
    int Seen1(string what) { Func<string, int> n = e => Math.Max(diary.Total(e), Tallied(e)); return what == "认识" ? KnownDays : what == "熟人" ? bonds.All.Count(k => k.Value.Love >= 20) : what == "仇人" ? bonds.All.Count(k => k.Value.Love <= -20) : n(what); }
    // 按眼下真实的交情挑演员
    Dictionary<string, string> CastFor(Saga s)
    {
        Dictionary<string, string> r = new Dictionary<string, string>(); God[] known = table.Gods.Where(g => bonds.Peek(g.Name).Met + bonds.Peek(g.Name).Stole > 0).ToArray();
        foreach (string[] c in s.Cast)
        {
            string k = c[1], of = null; int i = k.IndexOf(':'); if (i > 0) { r.TryGetValue(k.Substring(i + 1), out of); k = k.Substring(0, i); } Func<God, bool> free = g => !r.ContainsValue(g.Name) && g.Name != Resident;
            God[] fit = k == "熟" ? known.Where(g => free(g) && bonds.Peek(g.Name).Love >= 15).ToArray() : k == "仇" ? known.Where(g => free(g) && bonds.Peek(g.Name).Love <= -10).ToArray() : k == "偷过" ? known.Where(g => free(g) && bonds.Peek(g.Name).Stole > 0).ToArray()
                : k == "冤家" ? table.Gods.Where(g => free(g) && Link(of, g.Name) == "冤家").ToArray() : k == "自己人" ? table.Gods.Where(g => free(g) && Friendly(Link(of, g.Name))).ToArray() : k == "任何" ? known.Where(free).ToArray() : table.Gods.Any(g => g.Name == k) ? table.Gods.Where(g => g.Name == k && free(g)).ToArray() : table.Gods.Where(g => free(g) && TemperOf(g) == k).ToArray();
            if (fit.Length > 3) { God[] met = fit.Where(g => known.Contains(g)).ToArray(); if (met.Length > 0) fit = met; } if (fit.Length == 0) fit = table.Gods.Where(g => free(g)).ToArray(); if (fit.Length == 0) return null; r[c[0]] = fit[rnd.Next(fit.Length)].Name;
        }
        return r;
    }
    // 该演下一集了吗？没在演就看看要不要开一出新的（上一出完了歇半天）
    bool SagaDue()
    {
        if (!set.Gods || Sagas.Count == 0) return false; Show1 r = Running(); DateTime now = Today(); if (r != null) return now >= r.At; DateTime rest; if (memo["歇场"] != null && DateTime.TryParseExact(memo["歇场"], "yyyyMMddHHmm", null, System.Globalization.DateTimeStyles.None, out rest) && now < rest && (rest - now).TotalDays < 2) return false;
        if (bonds.All.Count(k => k.Value.Met > 0) < 3) return false;   // 刚装上，街坊还没认全，先别开戏
        Saga[] can = Sagas.Where(s => s.Need.All(n => Seen1(n[0]) >= int.Parse(n[1]))).ToArray(); if (can.Length == 0) return false; int least = can.Min(s => Times(s)); can = can.Where(s => Times(s) == least).ToArray(); return StartSaga(can[rnd.Next(can.Length)].Name);   // 没看过的先演，都看过了再重播（换一批演员）
    }
    int Times(Saga s) { int n; return int.TryParse(memo["看完 " + s.Name] ?? "0", out n) ? n : 0; }
    public bool StartSaga(string name) { Saga s = Sagas.FirstOrDefault(x => x.Name == name); Dictionary<string, string> who = s == null ? null : CastFor(s); if (who == null) return false; Air(s, s.Parts[0].Id, Today(), who); return true; }
    static readonly System.Text.RegularExpressions.Regex Role = new System.Text.RegularExpressions.Regex(@"\{(\S+?)\}"); string Cue(string s, Dictionary<string, string> who) { return Role.Replace(s, m => who.ContainsKey(m.Groups[1].Value) ? who[m.Groups[1].Value] : m.Value); }
    bool ComeSaga()
    {
        Show1 r = Running(); if (r == null) return false; string lead = r.Who[r.E.Lead], old = ForcePal; if (r.E.With != null) ForcePal = r.Who[r.E.With]; bool first = r.E == r.S.Parts[0], ok;
        try { ok = Come(new Cause { Who = lead, Kind = "剧情", Clip = "", Words = first ? Any(rnd, "出事了，你先别忙", "有个事，我得找人说说") : Any(rnd, "上回那事，还没完呢", "接着上回的说", "有下文了，坐稳") }); } finally { ForcePal = old; }
        if (!ok) return false; fate = "剧情"; plan.Enqueue("剧情"); return true;
    }

    Show1 play; int playAt; double playNext; bool playEnd; public int Aired; public string OnAir { get { return play == null ? null : play.S.Name + " " + play.E.Id; } }
    void SagaBegin() { play = Running(); playAt = 0; playNext = Now + .3; playEnd = false; }
    bool SagaStep(double t, double p)
    {
        if (play == null || p > 240) { play = null; return true; } if (t < playNext || Asking || script.Count > 0 && t < playNext + 6 || voice.Out.Playing && t < playNext + 6) return false; if (playEnd) { play = null; return true; }
        Episode e = play.E; string n = god.Name;
        while (playAt < e.Lines.Count)
        {
            string[] l = e.Lines[playAt++]; string w = Cue(l[1], play.Who); double sec = 1.3 + w.Length * .15; if (l[0] == "问") { playNext = t; continue; }
            if (l[0] == "道理") { if (down || Flying) { playNext = t + 1; playAt--; return false; } Speak(new Seg { Text = w, Acts = new[] { rnd.Next(3) == 0 ? "抖" : "扭" } }); playNext = t + sec; return false; }
            string who = play.Who[l[0]]; if (who == n) { hopAt = t; Utter(w, null, sec, w.EndsWith("！"), n); } else if (pal != null && palStep == 1 && palGod.Name == who) { palHop = t; Utter(w, null, sec, w.EndsWith("！"), who); } else { hopAt = t; Utter("（学" + who + "）" + w, null, sec, false, n); }   // 那位没到场，客人替它学一遍
            playNext = t + sec + .1; return false;
        }
        Way only = e.Ways[0]; if (e.Ways.Count == 1) { SagaGo(only); return false; }
        string ask = e.Lines.Where(l => l[0] == "问").Select(l => Cue(l[1], play.Who)).LastOrDefault() ?? "怎么办？"; AskYou(ask, e.Ways.Select(w => Cue(w.Text, play.Who)).ToArray(), e.Ways.Count - 1, i => SagaGo(e.Ways[i])); playNext = t + .3; return false;
    }
    void SagaGo(Way w)
    {
        if (play == null) return; Aired++; playEnd = true; playNext = Now + 1.2; diary.Add("看剧", Now); foreach (string x in w.Effects) Effect1(x, play.Who); if (w.Text != "") memo["剧里选了 " + play.S.Name] = Cue(w.Text, play.Who);
        if (w.To == "完") { memo["连载"] = null; memo["歇场"] = Today().AddHours(7 + rnd.Next(8)).ToString("yyyyMMddHHmm"); memo.Count("看完 " + play.S.Name, 1); diary.Add("看完一出", Now); string name = play.S.Name; After(4, () => { if (Idle && !Sulking && !bubble.Active(Now)) bubble.Say("《" + name + "》，完", Now, 3, false); }); }
        else { Episode next = play.S.Part(w.To); Air(play.S, w.To, Today().AddMinutes(next.Gap * 60 * (.8 + rnd.NextDouble() * .5)), play.Who); string at = next.Gap >= 12 ? "明天" : "过一阵"; playNext = Now + 1.5; After(3, () => { if (Idle && !Sulking && !bubble.Active(Now)) bubble.Say("欲知后事，" + at + "再说", Now, 2.4, false); }); }
        memo.Save(); bonds.Save();
    }
    void Effect1(string x, Dictionary<string, string> who)
    {
        Match m = Saga.Effect(x); if (!m.Success) return; Func<int, int> v = i => int.Parse(m.Groups[i].Value.TrimStart('+'));
        if (m.Groups[1].Success) { if (m.Groups[1].Value == "心情") Feel(v(2), "戏里的事"); else { int k = Array.IndexOf(Purse.Names, m.Groups[1].Value), n = v(2); if (n < 0) n = -Math.Min(-n, Coffer[k]); Pocket(k, n); } }
        else if (m.Groups[3].Success) { string g = m.Groups[3].Value; if (g == "盒子" || g == "铜钱") { if (guest != null && set.Drop && !down) Give(gx, gy - guest.H, g == "铜钱", god.Name, null); } else if (g == "清静") LockUp(6); else stealAt = Now + 10; }
        else if (m.Groups[4].Success) Medal(m.Groups[4].Value); else if (m.Groups[5].Success) Between(who[m.Groups[5].Value], who[m.Groups[6].Value], v(7), null); else { string g = who[m.Groups[8].Value]; Love(g, v(9)); Past(g, "在《" + (play == null ? "戏" : play.S.Name) + "》里演过一出"); }
    }
    // 上回演到哪儿，写在动物园里，也讲给 AI 听
    string SagaBrief(bool toAi)
    {
        Show1 r = Running(); if (r == null) return toAi ? "" : null; int at = r.S.Parts.IndexOf(r.E); string cast = string.Join("，", r.S.Cast.Select(c => c[0] + "是" + r.Who[c[0]]).ToArray()), pick = memo["剧里选了 " + r.S.Name];
        return toAi ? "\n正在连载的动物园小剧场《" + r.S.Name + "》（" + cast + "），" + (at == 0 ? "还没开演" : "演了几集了") + (pick == null ? "" : "，主人上回选了「" + pick + "」") + "。" : "《" + r.S.Name + "》  " + cast + (Today() < r.At ? "　下一集大约 " + r.At.ToString("M月d日 H 点") : "　下一集随时开演");
    }
}
