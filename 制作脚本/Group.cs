// 说的道理桌宠：动物园群。古神们有个群，你的盒子丢了、菜熟了、打歌打崩了，它们都要说两句。你也能说话、发红包。没接 AI 用「群里的话.txt」，接了就现场编
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

class Msg { public string Who, Text; public DateTime At; public int Gift, For = -1; public Size Box; public bool Open; Elder old; bool asked; public Elder Old { get { if (!asked) { asked = true; old = Elder.In(Text); } return old; } } }   // Gift：红包里还有几个能抢，抢过是 -1；-10 是有人带节奏，处理完 -11　Box：在 For 这么宽里占多大　Old：里头的古神语　Open：翻译开着

class Crowd
{
    public const string You = "你", Sys = ""; public const int Most = 150, Troll = -10; readonly string path, saysPath; DateTime stamp; bool dirty; public readonly List<Msg> Log = new List<Msg>(); Dictionary<string, List<string[]>> says = new Dictionary<string, List<string[]>>(); public readonly List<string> Bad = new List<string>(); public int Added;
    public Crowd(string path, string saysPath)
    {
        this.path = path; this.saysPath = saysPath; Refresh(); Disk.Flush(); Disk.Mend(path); if (path == null || !File.Exists(path)) return;
        try { foreach (string s in File.ReadAllLines(path)) { string[] p = s.TrimStart('\uFEFF').Split(new[] { '|' }, 4); DateTime at; int g; if (p.Length == 4 && DateTime.TryParseExact(p[0], "yyyyMMddHHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out at) && int.TryParse(p[2], out g)) Log.Add(new Msg { At = at, Who = p[1], Gift = g, Text = p[3] }); } }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    public Msg Add(string who, string text, DateTime at, int gift = 0) { Msg m = new Msg { Who = who, Text = Regex.Replace(text, @"[\r\n]+", " ").Trim(), At = at, Gift = gift }; Log.Add(m); while (Log.Count > Most) Log.RemoveAt(0); Added++; dirty = true; return m; }
    public void Touch() { dirty = true; Added++; }
    public void Clear() { Log.Clear(); Touch(); }
    public void Save()
    {
        if (path == null || !dirty) return; try { Disk.Later(path, Log.Select(m => m.At.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture) + "|" + m.Who + "|" + m.Gift + "|" + m.Text).ToArray(), Encoding.UTF8); dirty = false; }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    // 群里的话.txt：[什么事]，下面一行一句，前面写了性格的只有那种性格会说
    public void Refresh()
    {
        try
        {
            if (saysPath == null || !File.Exists(saysPath)) return; DateTime now = File.GetLastWriteTimeUtc(saysPath); if (now == stamp) return; stamp = now; Dictionary<string, List<string[]>> all = new Dictionary<string, List<string[]>>(); List<string[]> to = null; Bad.Clear();
            foreach (string raw in File.ReadAllLines(saysPath))
            {
                string s = raw.Trim('\uFEFF', ' ', '\t', '\u3000'); if (s == "" || s[0] == '#') continue; if (s[0] == '[' && s.EndsWith("]")) { string k = s.Trim('[', ']'); if (!all.TryGetValue(k, out to)) all[k] = to = new List<string[]>(); continue; }
                Match m = Regex.Match(s, @"^(贪吃|暴躁|胆小|粘人|神经|稳重|道理)[：:](.+)$"); if (to == null) { Bad.Add(s); continue; } to.Add(m.Success ? new[] { m.Groups[1].Value, m.Groups[2].Value.Trim() } : new[] { "", s });
            }
            says = all;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    public bool Knows(string what) { return says.ContainsKey(what); } public IEnumerable<string> Topics { get { return says.Keys; } }
    // 这种性格碰上这件事能说什么。最近说过的不重
    public string Pick(string what, string temper, Random r)
    {
        List<string[]> l; if (!says.TryGetValue(what, out l)) return null; HashSet<string> near = new HashSet<string>(recent); string[] own = l.Where(k => k[0] == temper && !near.Contains(k[1])).Select(k => k[1]).ToArray(), any = temper == Quests.Me ? new string[0] : l.Where(k => k[0] == "" && !near.Contains(k[1])).Select(k => k[1]).ToArray();
        string[] from = own.Length > 0 && (any.Length == 0 || r.Next(100) < 65) ? own : any; if (from.Length == 0) { from = l.Where(k => k[0] == temper || k[0] == "" && temper != Quests.Me).Select(k => k[1]).OrderBy(k => Array.LastIndexOf(recent.ToArray(), k)).Take(1).ToArray(); if (from.Length == 0) return null; } string s = from[r.Next(from.Length)]; recent.Enqueue(s); while (recent.Count > 40) recent.Dequeue(); return s;
    }
    readonly Queue<string> recent = new Queue<string>();
}

class GroupForm : Form
{
    class Sheet : Panel { public Sheet() { DoubleBuffered = true; ResizeRedraw = true; } }
    readonly Pet pet; readonly float d = Layered.dpi; readonly Sheet page, head, foot; readonly TextBox box; readonly Font name, text, small, bold; readonly Timer tick = new Timer { Interval = 500 }; bool ready; int seen = -1, faces = -1, over = -1, overKey = -1, wideWas; float[] high = new float[0]; string tip = ""; DateTime tipAt;
    static readonly string[] Keys1 = { "发", "发红包 20", "哇袄！", "嘟嘟嘟", "" };
    public GroupForm(Pet pet)
    {
        this.pet = pet; Text = "动物园群"; try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (ArgumentException) { } StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size((int)(480 * d), Math.Min((int)(640 * d), Screen.PrimaryScreen.WorkingArea.Height - (int)(60 * d))); MinimumSize = new Size((int)(420 * d), (int)(380 * d)); BackColor = Sign.Wall;
        name = new Font("Microsoft YaHei UI", 12 * d, GraphicsUnit.Pixel); text = new Font("Microsoft YaHei UI", 14.5f * d, GraphicsUnit.Pixel); small = new Font("Microsoft YaHei UI", 11.5f * d, GraphicsUnit.Pixel); bold = new Font("Microsoft YaHei UI", 13 * d, FontStyle.Bold, GraphicsUnit.Pixel);
        head = new Sheet { Dock = DockStyle.Top, Height = (int)(50 * d), BackColor = Sign.Leek }; foot = new Sheet { Dock = DockStyle.Bottom, Height = (int)(92 * d), BackColor = Color.FromArgb(232, 214, 176) }; page = new Sheet { Dock = DockStyle.Fill, AutoScroll = true, BackColor = BackColor }; box = new TextBox { Font = text, MaxLength = 200, BorderStyle = BorderStyle.FixedSingle }; foot.Controls.Add(box); Controls.Add(page); Controls.Add(head); Controls.Add(foot);
        head.Paint += Top1; foot.Paint += Foot; Action put = () => box.SetBounds((int)(12 * d), (int)(13 * d), foot.Width - (int)(98 * d), (int)(28 * d)); foot.Resize += delegate { put(); }; put(); foot.MouseMove += delegate(object o, MouseEventArgs e) { int k = -1; for (int i = 0; i < Keys1.Length; i++) if (KeyBox(i).Contains(e.Location)) k = i; if (k == overKey) return; overKey = k; foot.Cursor = k >= 0 ? Cursors.Hand : Cursors.Default; foot.Invalidate(); }; foot.MouseLeave += delegate { overKey = -1; foot.Invalidate(); }; foot.MouseDown += delegate { Push(overKey); };
        box.KeyDown += delegate(object o, KeyEventArgs e) { if (e.KeyCode == System.Windows.Forms.Keys.Enter) { e.SuppressKeyPress = true; Send(); } }; page.Paint += Draw; page.Resize += delegate { Look1(); }; page.MouseDown += delegate(object o, MouseEventArgs e) { Tap(Hit(e.Location)); }; page.MouseMove += delegate(object o, MouseEventArgs e) { int h = Hit(e.Location); if (h == over) return; over = h; page.Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; page.Invalidate(); };
        tick.Tick += delegate { if (tip != "" && (DateTime.Now - tipAt).TotalSeconds > 4) { tip = ""; head.Invalidate(); } if (faces != Faces.Made) { faces = Faces.Made; page.Invalidate(); } Look1(); }; tick.Start(); Load += delegate { ready = true; Look1(); }; Shown += delegate { box.Focus(); Look1(); };
    }
    void Push(int k)
    {
        if (k == 0) Send(); else if (k == 1) { string no = pet.SendGift(); if (no != null) Tip(no); } else if (k == 2) { pet.Hear("哇袄", "哇袄——", "哇袄全损"); pet.GroupSay("哇袄！"); } else if (k == 3) { pet.Hear("嘟嘟嘟", "嘟嘟嘟_2", "嘟"); pet.GroupSay("嘟嘟嘟嘟"); } else if (k == 4) { pet.GroupMute = !pet.GroupMute; foot.Invalidate(); } if (k >= 0) Look1();
    }
    void Tip(string s) { tip = s; tipAt = DateTime.Now; head.Invalidate(); }
    public void Send() { string s = box.Text.Trim(); if (s == "") return; box.Text = ""; pet.GroupSay(s); Look1(); }
    // 点了哪条的哪块：下标 × 10 + 第几块
    public void Tap(int h) { if (h < 0 || h / 10 >= pet.crowd.Log.Count) return; Msg m = pet.crowd.Log[h / 10]; string s = m.Gift == Crowd.Troll ? pet.Settle(m, h % 10) : m.Gift > 0 ? pet.Grab(m) : pet.Decode(m); if (s != null) Tip(s); over = -1; Look1(); }
    // 只量新来的那几条，量过的记在消息上
    void Look1()
    {
        if (!ready) return; List<Msg> l = pet.crowd.Log; int w = Wide; if (seen == pet.crowd.Added && w == wideWas) return; bool end = seen < 0 || -page.AutoScrollPosition.Y + page.ClientSize.Height > page.AutoScrollMinSize.Height - 60 * d; seen = pet.crowd.Added; wideWas = w; if (high.Length != l.Count) high = new float[l.Count]; float all = 14 * d; for (int i = 0; i < l.Count; i++) all += high[i] = High(i);
        Size to = new Size(0, (int)all); if (page.AutoScrollMinSize != to) page.AutoScrollMinSize = to; if (end) page.AutoScrollPosition = new Point(0, to.Height); page.Invalidate(); head.Invalidate(); if (Visible && WindowState != FormWindowState.Minimized) pet.GroupSeen();
    }
    int Wide { get { return (int)(page.ClientSize.Width - 142 * d); } }
    Size Words(Msg m) { int w = Wide; if (m.For != w) { m.For = w; m.Box = TextRenderer.MeasureText(m.Text, text, new Size(w, 9999), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix); } return m.Box; }
    bool Clock(int i) { List<Msg> l = pet.crowd.Log; return i == 0 || (l[i].At - l[i - 1].At).TotalMinutes > 20; }
    float High(int i) { Msg m = pet.crowd.Log[i]; float t = Clock(i) ? 24 * d : 0; if (m.Who == Crowd.Sys) return t + 24 * d; return t + (m.Who == Crowd.You ? 8 : 24) * d + (m.Gift > 0 || m.Gift == -1 ? 62 * d : Words(m).Height + 16 * d) + (m.Gift == Crowd.Troll ? 40 * d : 0) + (m.Open ? 22 * d : 0) + 6 * d; }
    RectangleF Choice(float y, float h, int k) { return new RectangleF((58 + k * 88) * d, y + h - 42 * d, 82 * d, 32 * d); }
    int Hit(Point p)
    {
        float y = 8 * d + page.AutoScrollPosition.Y; for (int i = 0; i < high.Length && i < pet.crowd.Log.Count; y += high[i], i++)
        {
            if (p.Y < y || p.Y > y + high[i]) continue; Msg m = pet.crowd.Log[i]; if (m.Gift == Crowd.Troll) { for (int k = 0; k < 3; k++) if (Choice(y, high[i], k).Contains(p)) return i * 10 + k; return -1; }
            if (m.Who == Crowd.You || m.Who == Crowd.Sys) return -1; if (m.Gift > 0) return p.X > 58 * d && p.X < 288 * d ? i * 10 : -1; return m.Gift == 0 && m.Old != null && p.X > 58 * d && p.X < 58 * d + Words(m).Width + 46 * d ? i * 10 : -1;
        }
        return -1;
    }
    void Top1(object o, PaintEventArgs e)
    {
        Graphics g = e.Graphics; Sign.Smooth(g); float w = head.ClientSize.Width; Sign.Fade(g, Sign.LeekLit, Sign.Leek2, head.ClientRectangle); float x = 14 * d + Sign.Word(g, "动物园群", 24 * d, Sign.Cream, 14 * d, 23 * d); Sign.Text(g, tip != "" ? tip : pet.GroupSize + " 只在线，带「译」的点一下", small, tip != "" ? Color.Gold : Color.FromArgb(214, 224, 206), new RectangleF(x + 12 * d, 8 * d, w - x - 26 * d, 30 * d), 2); Sign.Shelf(g, 0, 46 * d, w, d);
    }
    RectangleF KeyBox(int i) { float w = foot.ClientSize.Width; if (i == 0) return new RectangleF(w - 78 * d, 10 * d, 66 * d, 34 * d); float each = (w - 24 * d - 3 * 8 * d) / 4; return new RectangleF(12 * d + (i - 1) * (each + 8 * d), 51 * d, each, 33 * d); }
    void Foot(object o, PaintEventArgs e) { Graphics g = e.Graphics; Sign.Smooth(g); Sign.Fade(g, Color.FromArgb(240, 226, 194), Color.FromArgb(218, 194, 148), foot.ClientRectangle); for (int i = 0; i < Keys1.Length; i++) Sign.Key(g, KeyBox(i), i == 4 ? pet.GroupMute ? "免打扰开着" : "免打扰关着" : Keys1[i], bold, true, i == overKey, d, i == 0 ? Color.FromArgb(74, 140, 92) : i == 1 ? Color.FromArgb(222, 84, 60) : i == 4 && pet.GroupMute ? Color.FromArgb(196, 186, 170) : (Color?)null); }
    void Draw(object o, PaintEventArgs e)
    {
        Graphics g = e.Graphics; Sign.Smooth(g); float y = 8 * d + page.AutoScrollPosition.Y, w0 = page.ClientSize.Width; List<Msg> l = pet.crowd.Log; Color edge = Color.FromArgb(222, 204, 168);
        if (l.Count == 0) Sign.Text(g, "群里还没人说话。你先哇袄一声，或者等园里出点事", name, Sign.Fog, new RectangleF(10 * d, 40 * d, w0 - 20 * d, 40 * d));
        for (int i = 0; i < l.Count && i < high.Length; i++)
        {
            Msg m = l[i]; float h = high[i], top = y; y += h; if (y < e.ClipRectangle.Top) continue; if (top > e.ClipRectangle.Bottom) break; if (Clock(i)) { Sign.Text(g, (m.At.Date == DateTime.Today ? "" : m.At.ToString("M月d日 ")) + m.At.ToString("H:mm"), small, Sign.Fog, new RectangleF(0, top, w0, 22 * d)); top += 24 * d; }
            if (m.Who == Crowd.Sys) { Sign.Text(g, m.Text, small, Sign.Fog, new RectangleF(10 * d, top, w0 - 20 * d, 22 * d)); continue; }
            bool me = m.Who == Crowd.You, pack = m.Gift > 0 || m.Gift == -1, troll = m.Gift <= Crowd.Troll; if (!me) { Sign.Pic(g, Faces.Get(m.Who, (int)(42 * d)), new RectangleF(9 * d, top + 2 * d, 42 * d, 42 * d)); Sign.Text(g, m.Who + (troll ? "　正在带节奏" : ""), name, troll ? Sign.Red : m.Who == Quests.Me ? Sign.Leek : Sign.Crust2, new RectangleF(60 * d, top, w0 - 80 * d, 18 * d), 0); top += 20 * d; }
            Size w = pack ? new Size((int)(214 * d), (int)(44 * d)) : Words(m); RectangleF b = new RectangleF(me ? w0 - w.Width - 30 * d : 58 * d, top + 2 * d, w.Width + 16 * d, w.Height + 12 * d); Color c = m.Gift > 0 ? Color.FromArgb(226, 78, 56) : m.Gift == -1 ? Color.FromArgb(222, 170, 150) : troll ? Color.FromArgb(255, 226, 210) : me ? Color.FromArgb(176, 224, 150) : m.Who == Quests.Me ? Color.FromArgb(255, 240, 190) : Color.FromArgb(255, 252, 242); Sign.Fill(g, b, 9 * d, c, pack ? (Color?)null : edge, d);
            if (pack) { using (Brush q = new SolidBrush(Color.FromArgb(250, 206, 90))) g.FillEllipse(q, b.X + 10 * d, b.Y + 12 * d, 32 * d, 32 * d); Sign.Word(g, "开", 20 * d, Color.FromArgb(180, 50, 30), b.X + 26 * d, b.Y + 28 * d, 1); Sign.Text(g, m.Text, bold, Color.White, new RectangleF(b.X + 50 * d, b.Y + 8 * d, b.Width - 60 * d, 20 * d), 0); Sign.Text(g, m.Gift > 0 ? me ? "它们在抢" : "点一下抢" : "抢没了", small, Color.White, new RectangleF(b.X + 50 * d, b.Y + 30 * d, b.Width - 60 * d, 16 * d), 0); continue; }
            TextRenderer.DrawText(g, m.Text, text, new Rectangle((int)(b.X + 8 * d), (int)(b.Y + 6 * d), w.Width, w.Height), m.Text.Contains("@你") ? Sign.Red : Sign.Ink, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            if (!me && m.Old != null && !troll) { RectangleF q = new RectangleF(b.Right + 5 * d, b.Y + (b.Height - 22 * d) / 2, 24 * d, 22 * d); Sign.Key(g, q, "译", small, !m.Open, over == i * 10, d, Color.FromArgb(120, 96, 170)); if (m.Open) Sign.Text(g, "翻译：" + m.Old.Mean, name, Color.FromArgb(108, 84, 160), new RectangleF(b.X + 4 * d, b.Bottom + 2 * d, w0 - b.X - 16 * d, 18 * d), 0); }
            if (m.Gift == Crowd.Troll) for (int k = 0; k < 3; k++) Sign.Key(g, Choice(y - h, h, k), new[] { "给他房管", "屏蔽了吧", "吹唢呐" }[k], bold, true, over == i * 10 + k, d, k == 2 ? Color.FromArgb(222, 84, 60) : (Color?)null);
        }
    }
    protected override void OnFormClosed(FormClosedEventArgs e) { tick.Dispose(); name.Dispose(); text.Dispose(); small.Dispose(); bold.Dispose(); base.OnFormClosed(e); }
}

partial class Pet
{
    class Due { public double At; public string Who, Text; public int Gift; }
    public Crowd crowd; GroupForm groupWin; readonly List<Due> dues = new List<Due>(); double groupAt = 5, threadAt = -9999, idleAt = 900, nudgeAt = 600; public int Threads; public GroupForm GroupWindow { get { return groupWin; } } public int Waiting { get { return dues.Count; } }
    public bool GroupMute { get { return memo["群免打扰"] != null; } set { memo["群免打扰"] = value ? "1" : null; memo.Save(); } }
    public int Unread { get { return Num1("群没看"); } } public void GroupSeen() { if (memo["群没看"] == null) return; memo["群没看"] = null; memo.Save(); }
    public void OpenGroup() { if (groupWin != null && !groupWin.IsDisposed) { groupWin.Activate(); return; } groupWin = new GroupForm(this) { TopMost = set.Top }; groupWin.FormClosed += delegate { groupWin = null; }; groupWin.Show(); GroupSeen(); }
    // 群里有谁：见过的。刚开始谁也不认识，就先拉几个热闹的
    string[] Members() { string[] m = table.Gods.Where(g => bonds.Peek(g.Name).Met > 0 || bonds.Peek(g.Name).Stole > 0).Select(g => g.Name).ToArray(); return m.Length >= 4 ? m : m.Concat(new[] { "炫狗", "说的老理", "奶龙", "鹅", "说的道莉" }.Where(n => table.Gods.Any(g => g.Name == n))).Distinct().ToArray(); }
    string FillSay(string s, string who, string what, string me) { return s.Replace("{谁}", who ?? "有人").Replace("{啥}", what ?? "东西").Replace("{货币}", Purse.Names[rnd.Next(4)]); }

    // ---- 街上出了事，群里冒出两三句。一天最多十六回，两回至少隔六分钟，夜里不吵 ----
    static readonly Dictionary<string, string> GroupOn = new Dictionary<string, string> { { "被偷", "被偷" }, { "打跑小偷", "打跑小偷" }, { "中奖", "中奖" }, { "看完一出", "看完一出" }, { "办成委托", "办成委托" }, { "挨炸", "挨炸" }, { "过节", "过节" }, { "气急败坏", "气急败坏" }, { "打工回来", "打工回来" }, { "弹完一曲", "弹完一曲" } };
    void GroupHears(string e) { string k; if (GroupOn.TryGetValue(e, out k)) Post(k, e == "被偷" ? lastThief : null, null); }
    bool GroupQuiet { get { int h = Today().Hour; return !set.Gods || h < 7; } }
    int ThreadsToday { get { string[] v = (memo["群今天"] ?? "").Split(' '); int n; return v.Length == 2 && v[0] == Memo.Day(Today()) && int.TryParse(v[1], out n) ? n : 0; } }
    public bool Post(string kind, string who, string what)
    {
        if (crowd == null || GroupQuiet || !crowd.Knows(kind) || ThreadsToday >= 16 || Now - threadAt < (kind == "闲聊" ? 1200 : 360) || dues.Count > 0) return false; List<string> l = Members().Where(n => n != who).OrderBy(n => rnd.Next()).ToList(); if (l.Count == 0) return false; threadAt = Now; idleAt = Now + 3000 + rnd.Next(2400); Threads++; memo["群今天"] = Memo.Day(Today()) + " " + (ThreadsToday + 1);
        double at = Now + 2 + rnd.Next(4); bool said = false; if (who != null && l.Count > 0 && table.Gods.Any(g => g.Name == who)) { string own = crowd.Pick(kind + "：本人", TemperOf1(who), rnd); if (own != null && rnd.Next(100) < 60) { dues.Add(new Due { At = at, Who = who, Text = FillSay(own, who, what, who) }); at += 5 + rnd.Next(8); said = true; } }
        int n1 = 2 + rnd.Next(2); foreach (string n in l) { if (n1 <= 0) break; string s = crowd.Pick(kind, TemperOf1(n), rnd); if (s == null) continue; dues.Add(new Due { At = at, Who = n, Text = FillSay(s, who, what, n) }); at += 4 + s.Length * .35 + rnd.Next(9); n1--; said = true; }
        if (said && rnd.Next(100) < 55) { string s = crowd.Pick(kind, Quests.Me, rnd); if (s != null) dues.Add(new Due { At = at, Who = Quests.Me, Text = FillSay(s, who, what, Quests.Me) }); } return said;
    }
    void GroupStep(double t)
    {
        if (t < groupAt || crowd == null) return; groupAt = t + (dues.Count > 0 || groupAsk != null ? 1 : 10); if (groupAsk != null) GroupHeard();
        Due[] now = dues.Where(q => q.At <= t).OrderBy(q => q.At).Take(1).ToArray(); foreach (Due q in now) { dues.Remove(q); crowd.Add(q.Who, q.Text, Today(), q.Gift); if (groupWin == null || groupWin.IsDisposed) memo.Count("群没看", 1); if (q.Text.Contains("@你") && groupWin == null && !GroupMute) nudgeAt = Math.Min(nudgeAt, t + 5); } if (now.Length > 0) { crowd.Save(); memo.Save(); }
        if (dues.Count > 0) return; if (t > idleAt && !senses.Away && Free()) { crowd.Refresh(); idleAt = t + 3000 + rnd.Next(2400); if (memo["带过节奏"] != Memo.Day(Today()) && !GroupQuiet && Today().Hour > 8 && rnd.Next(100) < 45 && Provoke()) { } else if (memo["群红包"] != Memo.Day(Today()) && !GroupQuiet && rnd.Next(100) < 35) GodGift(); else if (!(ai.Self && ai.Current.Ready && SelfLeft && groupAsk == null && !GroupQuiet && AskGroup(null))) Post("闲聊", null, null); }
        if (t > nudgeAt && Unread >= 4 && !GroupMute && groupWin == null && Idle && !asleep && !Sulking && !Working && !Posing && guest == null && !Asking && !voice.Out.Playing && !bubble.Active(t) && Free() && !HushNow) { nudgeAt = t + 7200; Msg last = crowd.Log.LastOrDefault(); bubble.Say(last != null && last.Text.Contains("@你") ? "群里" + last.Who + "喊你呢" : "群里 " + Unread + " 条没看，都红温了", Now, 3, false); Act("扭", true); }
    }

    // ---- 你在群里说话 ----
    void DropTalk() { dues.RemoveAll(q => q.Gift == 0 && q.Who != Crowd.Sys); }   // 你一开口，它们没说完的就不说了；红包和谁抢到多少还得发
    public void GroupSay(string s)
    {
        crowd.Add(Crowd.You, s, Today()); crowd.Save(); diary.Add("群里说话", Now); GroupSeen(); DropTalk(); groupAt = 0; crowd.Refresh(); if (ai.Current.Ready && !OffLine && AskGroup(s)) return; GroupLocal(s);
    }
    public const string Dark = "不想活|活不下去|活着没意思|自杀|自残|轻生|结束生命";
    static string Meant(string s) { return Regex.IsMatch(s, "哇[袄嗷]|欧内|哈比下|米浴|奥利安费|阿米诺|欧西给|嘟嘟") ? "古神语" : Regex.IsMatch(s, "难过|伤心|想哭|emo|崩溃|烦死|难受|委屈|失恋|累死|好累|压力") ? "难过" : Regex.IsMatch(s, "谢谢|多谢|感谢|谢了|爱你|喜欢你|真棒|厉害|牛|可爱|好看") ? "夸" : Regex.IsMatch(s, "傻|笨|滚|垃圾|废物|闭嘴|sb|有病|丑|讨厌", RegexOptions.IgnoreCase) ? "骂" : Regex.IsMatch(s, "吃|饿|饭|盒子|外卖|奶茶") ? "吃" : Regex.IsMatch(s, "擂台|ottomania|音游|打歌|音MAD|音mad|单挑|约架|来打") ? "约架" : Regex.IsMatch(s, "^(大家|街坊们?|各位|国民们?)?(早|晚安|晚上好|下午好|你们?好|好|hi|hello)([啊呀吗安]|$|[，,！!。~])|在吗|在不在|有人吗|睡了[吗没]", RegexOptions.IgnoreCase) ? "招呼" : Regex.IsMatch(s, "为什么|怎么|吗[?？]?$|[?？]$|谁|哪") ? "问" : Regex.IsMatch(s, "哈哈|233|笑死|草$|hhh", RegexOptions.IgnoreCase) ? "笑" : "别的"; }
    void GroupLocal(string s)
    {
        if (Regex.IsMatch(s, Dark)) { dues.Add(new Due { At = Now + 1, Who = Quests.Me, Text = "先别一个人待着，给信得过的人打个电话，现在就打" }); dues.Add(new Due { At = Now + 4, Who = Quests.Me, Text = "真撑不住就打 12356，有人接。我只是个桌宠，可你在我这儿很要紧" }); return; }
        string k = "答：" + Meant(s), him = GodIn(s); List<string> l = new List<string>(); if (him != null) l.Add(him); bool me = Regex.IsMatch(s, "道理(?!我)") && him == null; double at = Now + 1.5 + rnd.NextDouble() * 2;
        if (me) { string w = crowd.Pick(k, Quests.Me, rnd) ?? crowd.Pick("答：别的", Quests.Me, rnd); if (w != null) { dues.Add(new Due { At = at, Who = Quests.Me, Text = FillSay(w, null, null, null) }); at += 4; } } l.AddRange(Members().Where(n => n != him).OrderByDescending(n => rnd.Next(100) + bonds.Peek(n).Love / 2).Take((him == null ? 2 : 1) + (rnd.Next(3) == 0 ? 1 : 0) - (me ? 1 : 0)));
        foreach (string n in l) { string w = crowd.Pick(k, TemperOf1(n), rnd) ?? crowd.Pick("答：别的", TemperOf1(n), rnd); if (w == null) continue; dues.Add(new Due { At = at, Who = n, Text = FillSay(w, null, null, n) }); at += 2.5 + w.Length * .3 + rnd.Next(4); }
    }

    // ---- 接了 AI：一次请求编出好几个人的话。about 是 null 就是它们自己聊起来 ----
    Task<string> groupAsk; string groupFor, groupNext; double groupSent; public string LastGroup { get; private set; }
    bool AskGroup(string about)
    {
        if (groupAsk != null) { if (about == null) return false; groupNext = about; return true; } if (about == null) { if (Now - threadAt < 1200 || ThreadsToday >= 16) return false; threadAt = Now; SelfUsed(); memo["群今天"] = Memo.Day(Today()) + " " + (ThreadsToday + 1); } string him = about == null ? null : GodIn(about); string[] cast = (him == null ? new string[0] : new[] { him }).Concat(Members().Where(n => n != him).OrderByDescending(n => rnd.Next(100) + bonds.Peek(n).Love / 2)).Take(6).ToArray(); if (cast.Length == 0) return false; string[] pals = cast; StringBuilder b = new StringBuilder(Persona()).Append("\n\n这回是群聊，上面「一句话」的规矩只管每条消息。你替群里的人说话，群名叫动物园群，里头有主人、道理和这些古神。群里爱接梗：古神语（哈比下、欧西给、米浴说的道理）、电棍音MAD（原曲不使用、你调的是牛魔、豪放派和婉约派、嘟乐器、凤鸣、唢呐、搓碟、尾杀、补档）、ottomania 音游企划、音MAD 评论区的口气（爽！太爽！、天才、我怎么在天上飞、被低估的神作、我缺的尾杀这块谁给我补、第一次做不太会见谅、听完鸟加了、你就是做这个的、「速猛棍哥（指越来越快）」这种谐音加括号）、漏送的韭菜盒子、红温、哇袄。别聊英雄联盟，别提毒品、赌博和真人作者的名字，点到为止，别每句都用：\n");
        foreach (string n in cast) { Bond k = bonds.Peek(n); string[] tie = pals.Where(x => x != n && Math.Abs(TieOf(n, x)) >= 40).Select(x => (TieOf(n, x) > 0 ? "跟" + x + "好" : "跟" + x + "不对付")).Take(2).ToArray(); b.Append(n).Append("：").Append(TemperOf1(n)).Append("，").Append(k.Love >= Bro ? "主人和道理的铁哥们" : k.Love <= -20 ? "跟道理有仇" : k.Love >= Pally ? "熟人" : "一般熟").Append(tie.Length == 0 ? "" : "，" + string.Join("，", tie)).Append(k.Last == "" ? "" : "，上回" + k.Last).Append("\n"); }
        b.Append(MindFacts()).Append("\n写法：每行一条，「名字：内容」，名字只能用上面这些或者「道理」，别替主人说话。每条二十五字以内，像真的在群里打字，互相接话、拆台、跑题都行，按各自性格来，不写动作和旁白，不加引号。上面没写的事别当成真发生过。");
        string log = string.Join("\n", crowd.Log.Skip(Math.Max(0, crowd.Log.Count - 14)).Where(m => m.Who != Crowd.Sys).Select(m => (m.Who == Crowd.You ? "主人" : m.Who) + "：" + (m.Gift > 0 || m.Gift == -1 ? "（发了个红包）" : m.Text)).ToArray()), ask = "群里最近的消息：\n" + (log == "" ? "（还没人说话）" : log) + "\n\n" + (about == null ? "现在没人说话，写三四条，让他们自己聊起来，话头从园里的事里挑。" : "主人刚说了最后那句，写两到四条回他的话，先接他的意思，难过就好好说话。"); AiPick pick = ai.Current; string sys = b.ToString(); LastGroup = sys + "\n====\n" + ask; groupFor = about; groupSent = Now; groupAsk = Task.Run(() => AiClient.Say(pick, sys, new[] { ask }, null)); return true;
    }
    void GroupHeard()
    {
        if (!groupAsk.IsCompleted) { if (Now - groupSent > 45) { Task<string> late = groupAsk; late.ContinueWith(k => { Exception seen = k.Exception; }); groupAsk = null; if (groupFor != null || groupNext != null) GroupLocal(groupNext ?? groupFor); groupNext = null; } return; }
        Task<string> done = groupAsk; groupAsk = null; if (groupNext != null) { Exception skip = done.Exception; string next = groupNext; groupNext = null; if (skip != null) offAt = Now; if (skip != null || !AskGroup(next)) GroupLocal(next); return; } string[] ok = Members(); List<Due> got = new List<Due>(); double at = Now;
        if (!done.IsFaulted) foreach (string raw in done.Result.Split('\n')) { Match m = Regex.Match(raw.Trim().TrimStart('-', '*', ' '), @"^[【\[]?(.{1,10}?)[】\]]?\s*[：:]\s*(.+)$"); if (!m.Success) continue; string who = m.Groups[1].Value.Trim(), s = AiReply.Clean(m.Groups[2].Value).Trim('「', '」', ' '); if (who != Quests.Me && !ok.Contains(who) || s == "" || got.Count >= 5) continue; if (s.Length > 60) s = s.Substring(0, 60) + "…"; got.Add(new Due { At = at, Who = who, Text = s }); at += 2 + s.Length * .22; }
        else { Exception seen = done.Exception; if (groupFor != null) offAt = Now; }
        if (got.Count > 0) { dues.AddRange(got); Threads++; } else if (groupFor != null) GroupLocal(groupFor); else { threadAt = -9999; Post("闲聊", null, null); }
    }
    string MindFacts() { return TownBrief() + QuestBrief() + SagaBrief(true) + FarmBrief() + RingBrief() + ShopBrief(); }
    string GroupBrief() { Msg[] m = crowd == null ? new Msg[0] : crowd.Log.Skip(Math.Max(0, crowd.Log.Count - 4)).Where(x => x.Who != Crowd.Sys && x.Gift == 0 && (Today() - x.At).TotalHours < 12).ToArray(); return m.Length == 0 ? "" : "\n动物园群里最近的话：" + string.Join("；", m.Select(x => (x.Who == Crowd.You ? "主人" : x.Who) + "说" + x.Text).ToArray()) + "。"; }

    public int GroupSize { get { return Members().Length + 1; } }
    // 点了带「译」的：翻成人话，有原声就放一声
    public string Decode(Msg m) { if (m.Old == null || m.Open) return null; m.Open = true; crowd.Added++; if (m.Old.Clip != null) Hear(m.Old.Clip); diary.Add("翻译古神语", Now); return null; }
    // 有人进群带节奏：给房管、屏蔽、吹唢呐送走，三样后果不一样。一天一回
    public const string Zunni = "尊尼获架";
    public bool Provoke() { string s = crowd.Pick("带节奏", "神经", rnd); if (s == null || !table.Gods.Any(g => g.Name == Zunni)) return false; memo["带过节奏"] = Memo.Day(Today()); memo.Save(); threadAt = Now; dues.Add(new Due { At = Now + 1, Who = Zunni, Text = s, Gift = Crowd.Troll }); groupAt = 0; return true; }
    public string Settle(Msg m, int k)
    {
        if (m == null || m.Gift != Crowd.Troll) return null; m.Gift = Crowd.Troll - 1; DropTalk(); string say;
        if (k == 0) { Love(Zunni, 8); Past(Zunni, "带节奏带成了房管"); LockUp(6); crowd.Add(Crowd.Sys, Zunni + " 成了房管，六小时内小偷都绕着走", Today()); Chorus("给了房管"); Medal("房管发放处"); Hear("行了拿下"); say = "工牌给他了"; }
        else if (k == 1) { Love(Zunni, -6); Past(Zunni, "在群里让主人屏蔽了"); Pocket(1, 10); crowd.Add(Crowd.Sys, Zunni + " 被屏蔽，没收节奏，折合 10 个韭菜盒子", Today()); Chorus("封了尊尼"); Hear("给他屏蔽了吧"); say = "清净了"; }
        else { Love(Zunni, -1); Feel(8, "吹唢呐送走了" + Zunni); crowd.Add(Crowd.Sys, "唢呐响了，" + Zunni + " 被愉悦送走", Today()); Chorus("送走尊尼"); Hear("嘟嘟嘟", "嘟嘟嘟_2", "一月送走"); if (Idle && !Sulking) Act("跳", true); diary.Add("送走尊尼", Now); say = "愉悦送走"; }
        crowd.Save(); bonds.Save(); memo.Save(); groupAt = 0; return say;
    }
    void Chorus(string what) { double at = Now + 1.5; foreach (string n in Members().Where(n => n != Zunni).OrderBy(n => rnd.Next()).Take(2).Concat(new[] { Quests.Me })) { string s = crowd.Pick(what, n == Quests.Me ? n : TemperOf1(n), rnd); if (s == null) continue; dues.Add(new Due { At = at, Who = n, Text = FillSay(s, Zunni, null, n) }); at += 2.5 + s.Length * .2; } }

    // ---- 红包 ----
    public const int PacketCost = 20;
    public string SendGift()
    {
        int kind = Array.IndexOf(Coffer, Coffer.Max()); if (Coffer[kind] < PacketCost) return "哪样货币都不够 " + PacketCost + " 个"; Pay(kind, PacketCost); Msg g = crowd.Add(Crowd.You, PacketCost + " 个" + Purse.Names[kind], Today(), PacketCost); diary.Add("发红包", Now); string[] l = Members().OrderBy(n => rnd.Next()).Take(5).ToArray(); int left = PacketCost; double at = Now + 1; List<int> parts = new List<int>();
        for (int i = 0; i < l.Length; i++) { int n = i == l.Length - 1 ? left : Math.Max(1, Math.Min(left - (l.Length - 1 - i), 1 + rnd.Next(Math.Max(1, left * 2 / (l.Length - i))))); left -= n; parts.Add(n); } int best = parts.IndexOf(parts.Max()), worst = parts.IndexOf(parts.Min()); bool first = memo["红包日"] != Memo.Day(Today()); memo["红包日"] = Memo.Day(Today());   // 交情一天只涨一回，不能拿钱刷
        DropTalk(); for (int i = 0; i < l.Length; i++) { dues.Add(new Due { At = at, Who = Crowd.Sys, Text = l[i] + "抢到 " + parts[i] + " 个" + (i == best ? "，手气最佳" : "") }); at += 1; if (first) Love(l[i], i == best ? 5 : 3); }
        string a = crowd.Pick("抢红包：最佳", TemperOf1(l[best]), rnd), z = crowd.Pick("抢红包：最少", TemperOf1(l[worst]), rnd); if (a != null) dues.Add(new Due { At = at += 1.5, Who = l[best], Text = a }); if (z != null && worst != best) dues.Add(new Due { At = at += 2.5, Who = l[worst], Text = z }); g.Gift = -1; crowd.Touch(); crowd.Save(); bonds.Save(); memo.Save(); groupAt = 0; if (Lifetime("发红包") >= 10) Medal("散财童子"); return null;
    }
    public bool GodGift() { string[] l = Members().Where(n => bonds.Peek(n).Love >= 0).ToArray(); if (l.Length == 0) return false; string n1 = l[rnd.Next(l.Length)]; memo["群红包"] = Memo.Day(Today()); memo.Save(); threadAt = Now; dues.Add(new Due { At = Now + 1, Who = n1, Text = Any(rnd, "国王请客，拿去花", "各位水友，别抢，都有", "补营养的，一人一口"), Gift = 8 + rnd.Next(18) }); groupAt = 0; return true; }
    public string Grab(Msg m)
    {
        if (m == null || m.Gift <= 0 || m.Who == Crowd.You) return null; if ((Today() - m.At).TotalHours > 24) { m.Gift = -1; crowd.Touch(); crowd.Save(); return "过期了，手慢"; } int k = rnd.Next(4), n = m.Gift; m.Gift = -1; Pocket(k, n); crowd.Add(Crowd.Sys, "你抢到" + m.Who + "的 " + n + " 个" + Purse.Names[k], Today()); crowd.Save(); diary.Add("抢红包", Now); return null;
    }
}
