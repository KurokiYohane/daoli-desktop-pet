// 说的道理桌宠：街坊群。古神们有个群，你的盒子丢了、菜熟了、擂台输了，它们都要说两句。你也能说话、发红包。没接 AI 用「群里的话.txt」，接了就现场编
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

class Msg { public string Who, Text; public DateTime At; public int Gift; }   // Gift：红包里还有几个能抢，抢过是 -1

class Crowd
{
    public const string You = "你", Sys = ""; public const int Most = 150; readonly string path, saysPath; DateTime stamp; bool dirty; public readonly List<Msg> Log = new List<Msg>(); Dictionary<string, List<string[]>> says = new Dictionary<string, List<string[]>>(); public readonly List<string> Bad = new List<string>(); public int Added;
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
    readonly Pet pet; readonly float d = Layered.dpi; readonly Sheet page; readonly TextBox box; readonly Button send, gift, mute; readonly Font name, text, small; readonly Timer tick = new Timer { Interval = 700 }; int seen = -1; float[] high = new float[0]; readonly Dictionary<string, Bitmap> faces = new Dictionary<string, Bitmap>();
    public GroupForm(Pet pet)
    {
        this.pet = pet; Text = "街坊群"; try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (ArgumentException) { } StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size((int)(460 * d), (int)(620 * d)); MinimumSize = new Size((int)(360 * d), (int)(360 * d)); BackColor = Color.FromArgb(236, 236, 230);
        name = new Font("Microsoft YaHei UI", 12 * d, GraphicsUnit.Pixel); text = new Font("Microsoft YaHei UI", 14.5f * d, GraphicsUnit.Pixel); small = new Font("Microsoft YaHei UI", 11.5f * d, GraphicsUnit.Pixel);
        Panel foot = new Panel { Dock = DockStyle.Bottom, Height = (int)(88 * d), BackColor = Color.FromArgb(248, 247, 242) }; box = new TextBox { Font = text, MaxLength = 200, BorderStyle = BorderStyle.FixedSingle }; send = Push("发", () => Send()); gift = Push("发红包 20", () => { string no = pet.SendGift(); if (no != null) Tip(no); }); mute = Push("", () => { pet.GroupMute = !pet.GroupMute; Names(); });
        foot.Controls.AddRange(new Control[] { box, send, gift, mute }); foot.Resize += delegate { int w = foot.Width; box.SetBounds((int)(10 * d), (int)(10 * d), w - (int)(90 * d), (int)(28 * d)); send.SetBounds(w - (int)(72 * d), (int)(9 * d), (int)(62 * d), (int)(30 * d)); gift.SetBounds((int)(10 * d), (int)(48 * d), (int)(110 * d), (int)(30 * d)); mute.SetBounds((int)(128 * d), (int)(48 * d), (int)(130 * d), (int)(30 * d)); };
        box.KeyDown += delegate(object o, KeyEventArgs e) { if (e.KeyCode == System.Windows.Forms.Keys.Enter) { e.SuppressKeyPress = true; Send(); } }; page = new Sheet { Dock = DockStyle.Fill, AutoScroll = true, BackColor = BackColor }; Controls.Add(page); Controls.Add(foot); page.Paint += Draw; page.Resize += delegate { seen = -1; Look1(); }; page.MouseDown += delegate(object o, MouseEventArgs e) { int i = Hit(e.Location); if (i >= 0) { string s = pet.Grab(pet.crowd.Log[i]); if (s != null) Tip(s); Look1(); } }; page.MouseMove += delegate(object o, MouseEventArgs e) { page.Cursor = Hit(e.Location) >= 0 ? Cursors.Hand : Cursors.Default; };
        tick.Tick += delegate { Look1(); }; tick.Start(); Names(); Shown += delegate { box.Focus(); Look1(); };
    }
    Button Push(string s, Action go) { Button b = new Button { Text = s, Font = name, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(255, 228, 140), Cursor = Cursors.Hand }; b.FlatAppearance.BorderSize = 0; b.Click += delegate { go(); Look1(); }; return b; }
    void Names() { mute.Text = pet.GroupMute ? "免打扰：开着" : "免打扰：关着"; }
    readonly ToolTip tip = new ToolTip(); void Tip(string s) { tip.Show(s, this, (int)(20 * d), ClientSize.Height - (int)(112 * d), 2500); }
    public void Send() { string s = box.Text.Trim(); if (s == "") return; box.Text = ""; pet.GroupSay(s); Look1(); }
    void Look1()
    {
        if (seen == pet.crowd.Added) return; bool end = seen < 0 || -page.AutoScrollPosition.Y + page.ClientSize.Height > page.AutoScrollMinSize.Height - 60 * d; seen = pet.crowd.Added; high = pet.crowd.Log.Select((m, i) => High(i)).ToArray(); page.AutoScrollMinSize = new Size(0, (int)(high.Sum() + 14 * d)); if (end) page.AutoScrollPosition = new Point(0, page.AutoScrollMinSize.Height); page.Invalidate(); if (Visible && WindowState != FormWindowState.Minimized) pet.GroupSeen();
    }
    int Wide { get { return (int)(page.ClientSize.Width - 130 * d); } }
    Size Words(string s) { return TextRenderer.MeasureText(s, text, new Size(Wide, 9999), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix); }
    bool Clock(int i) { List<Msg> l = pet.crowd.Log; return i == 0 || (l[i].At - l[i - 1].At).TotalMinutes > 20; }
    float High(int i) { Msg m = pet.crowd.Log[i]; float t = Clock(i) ? 24 * d : 0; if (m.Who == Crowd.Sys) return t + 24 * d; return t + (m.Who == Crowd.You ? 8 : 24) * d + (m.Gift != 0 ? 62 * d : Words(m.Text).Height + 16 * d) + 6 * d; }
    int Hit(Point p) { float y = 8 * d + page.AutoScrollPosition.Y; for (int i = 0; i < high.Length && i < pet.crowd.Log.Count; i++) { if (pet.crowd.Log[i].Gift > 0 && pet.crowd.Log[i].Who != Crowd.You && new RectangleF(58 * d, y, 230 * d, high[i]).Contains(p)) return i; y += high[i]; } return -1; }
    Bitmap FaceOf(string who) { Bitmap b; if (faces.TryGetValue(who, out b)) return b; return faces[who] = Pet.Face(who, (int)(38 * d)); }
    static GraphicsPath Round1(RectangleF r, float k) { GraphicsPath p = new GraphicsPath(); p.AddArc(r.X, r.Y, k * 2, k * 2, 180, 90); p.AddArc(r.Right - k * 2, r.Y, k * 2, k * 2, 270, 90); p.AddArc(r.Right - k * 2, r.Bottom - k * 2, k * 2, k * 2, 0, 90); p.AddArc(r.X, r.Bottom - k * 2, k * 2, k * 2, 90, 90); p.CloseFigure(); return p; }
    void Draw(object o, PaintEventArgs e)
    {
        Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit; float y = 8 * d + page.AutoScrollPosition.Y; List<Msg> l = pet.crowd.Log;
        using (StringFormat c = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) using (Brush mine = new SolidBrush(Color.FromArgb(158, 234, 106))) using (Brush red = new SolidBrush(Color.FromArgb(250, 157, 60))) using (Brush faded = new SolidBrush(Color.FromArgb(246, 208, 160)))
        {
            if (l.Count == 0) g.DrawString("群里还没人说话。你先说一句，或者等街上出点事", name, Brushes.Gray, new RectangleF(0, 0, page.ClientSize.Width, 120 * d), c);
            for (int i = 0; i < l.Count && i < high.Length; i++)
            {
                Msg m = l[i]; float h = high[i], top = y; y += h; if (y < 0 || top > page.ClientSize.Height) continue; if (Clock(i)) { g.DrawString((m.At.Date == DateTime.Today ? "" : m.At.ToString("M月d日 ")) + m.At.ToString("H:mm"), small, Brushes.Gray, new RectangleF(0, top, page.ClientSize.Width, 22 * d), c); top += 24 * d; }
                if (m.Who == Crowd.Sys) { g.DrawString(m.Text, small, Brushes.Gray, new RectangleF(10 * d, top, page.ClientSize.Width - 20 * d, 22 * d), c); continue; }
                bool me = m.Who == Crowd.You; if (!me) { Bitmap f = FaceOf(m.Who); if (f != null) g.DrawImage(f, 12 * d + (38 * d - f.Width) / 2, top + 4 * d + (38 * d - f.Height) / 2, f.Width, f.Height); g.DrawString(m.Who, name, Brushes.DimGray, 58 * d, top); top += 20 * d; }
                Size w = m.Gift != 0 ? new Size((int)(210 * d), (int)(44 * d)) : Words(m.Text); RectangleF b = new RectangleF(me ? page.ClientSize.Width - w.Width - 30 * d : 58 * d, top + 2 * d, w.Width + 16 * d, w.Height + 12 * d); using (GraphicsPath p = Round1(b, 7 * d)) g.FillPath(m.Gift > 0 ? red : m.Gift < 0 ? faded : me ? mine : Brushes.White, p);
                if (m.Gift != 0) { g.DrawString(m.Text, name, Brushes.White, b.X + 12 * d, b.Y + 8 * d); g.DrawString(m.Gift > 0 ? me ? "街坊们在抢" : "点一下抢红包" : "已经被领了", small, Brushes.White, b.X + 12 * d, b.Y + 30 * d); }
                else TextRenderer.DrawText(g, m.Text, text, new Rectangle((int)(b.X + 8 * d), (int)(b.Y + 6 * d), w.Width, w.Height), Color.Black, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            }
        }
    }
    protected override void OnFormClosed(FormClosedEventArgs e) { tick.Dispose(); tip.Dispose(); foreach (Bitmap b in faces.Values) if (b != null) b.Dispose(); name.Dispose(); text.Dispose(); small.Dispose(); base.OnFormClosed(e); }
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
        if (dues.Count > 0) return; if (t > idleAt && !senses.Away && Free()) { crowd.Refresh(); idleAt = t + 3000 + rnd.Next(2400); if (memo["群红包"] != Memo.Day(Today()) && !GroupQuiet && rnd.Next(100) < 35) GodGift(); else if (!(ai.Self && ai.Current.Ready && SelfLeft && groupAsk == null && !GroupQuiet && AskGroup(null))) Post("闲聊", null, null); }
        if (t > nudgeAt && Unread >= 4 && !GroupMute && groupWin == null && Idle && !asleep && !Sulking && !Working && !Posing && guest == null && !Asking && !voice.Out.Playing && !bubble.Active(t) && Free() && !HushNow) { nudgeAt = t + 7200; Msg last = crowd.Log.LastOrDefault(); bubble.Say(last != null && last.Text.Contains("@你") ? "群里" + last.Who + "喊你呢" : "群里 " + Unread + " 条没看，都聊疯了", Now, 3, false); Act("扭", true); }
    }

    // ---- 你在群里说话 ----
    void DropTalk() { dues.RemoveAll(q => q.Gift == 0 && q.Who != Crowd.Sys); }   // 你一开口，它们没说完的就不说了；红包和谁抢到多少还得发
    public void GroupSay(string s)
    {
        crowd.Add(Crowd.You, s, Today()); crowd.Save(); diary.Add("群里说话", Now); GroupSeen(); DropTalk(); groupAt = 0; crowd.Refresh(); if (ai.Current.Ready && !OffLine && AskGroup(s)) return; GroupLocal(s);
    }
    public const string Dark = "不想活|活不下去|活着没意思|自杀|自残|轻生|结束生命";
    static string Meant(string s) { return Regex.IsMatch(s, "难过|伤心|想哭|emo|崩溃|烦死|难受|委屈|失恋|累死|好累|压力") ? "难过" : Regex.IsMatch(s, "谢谢|多谢|感谢|谢了|爱你|喜欢你|真棒|厉害|牛|可爱|好看") ? "夸" : Regex.IsMatch(s, "傻|笨|滚|垃圾|废物|闭嘴|sb|有病|丑|讨厌", RegexOptions.IgnoreCase) ? "骂" : Regex.IsMatch(s, "吃|饿|饭|盒子|外卖|奶茶") ? "吃" : Regex.IsMatch(s, "擂台|单挑|打架|约架|来打") ? "约架" : Regex.IsMatch(s, "^(大家|街坊们?|各位)?(早|晚安|晚上好|下午好|你们?好|好|hi|hello)([啊呀吗安]|$|[，,！!。~])|在吗|在不在|有人吗|睡了[吗没]", RegexOptions.IgnoreCase) ? "招呼" : Regex.IsMatch(s, "为什么|怎么|吗[?？]?$|[?？]$|谁|哪") ? "问" : Regex.IsMatch(s, "哈哈|233|笑死|草$|hhh", RegexOptions.IgnoreCase) ? "笑" : "别的"; }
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
        if (groupAsk != null) { if (about == null) return false; groupNext = about; return true; } if (about == null) { if (Now - threadAt < 1200 || ThreadsToday >= 16) return false; threadAt = Now; SelfUsed(); memo["群今天"] = Memo.Day(Today()) + " " + (ThreadsToday + 1); } string him = about == null ? null : GodIn(about); string[] cast = (him == null ? new string[0] : new[] { him }).Concat(Members().Where(n => n != him).OrderByDescending(n => rnd.Next(100) + bonds.Peek(n).Love / 2)).Take(6).ToArray(); if (cast.Length == 0) return false; string[] pals = cast; StringBuilder b = new StringBuilder(Persona()).Append("\n\n这回是群聊，上面「一句话」的规矩只管每条消息。你替群里的人说话，群名叫街坊群，里头有主人、道理和这些古神：\n");
        foreach (string n in cast) { Bond k = bonds.Peek(n); string[] tie = pals.Where(x => x != n && Math.Abs(TieOf(n, x)) >= 40).Select(x => (TieOf(n, x) > 0 ? "跟" + x + "好" : "跟" + x + "不对付")).Take(2).ToArray(); b.Append(n).Append("：").Append(TemperOf1(n)).Append("，").Append(k.Love >= Bro ? "主人和道理的铁哥们" : k.Love <= -20 ? "跟道理有仇" : k.Love >= Pally ? "熟人" : "一般熟").Append(tie.Length == 0 ? "" : "，" + string.Join("，", tie)).Append(k.Last == "" ? "" : "，上回" + k.Last).Append("\n"); }
        b.Append(MindFacts()).Append("\n写法：每行一条，「名字：内容」，名字只能用上面这些或者「道理」，别替主人说话。每条二十五字以内，像真的在群里打字，互相接话、拆台、跑题都行，按各自性格来，不写动作和旁白，不加引号。上面没写的事别当成真发生过。");
        string log = string.Join("\n", crowd.Log.Skip(Math.Max(0, crowd.Log.Count - 14)).Where(m => m.Who != Crowd.Sys).Select(m => (m.Who == Crowd.You ? "主人" : m.Who) + "：" + (m.Gift != 0 ? "（发了个红包）" : m.Text)).ToArray()), ask = "群里最近的消息：\n" + (log == "" ? "（还没人说话）" : log) + "\n\n" + (about == null ? "现在没人说话，写三四条，让他们自己聊起来，话头从街上的事里挑。" : "主人刚说了最后那句，写两到四条回他的话，先接他的意思，难过就好好说话。"); AiPick pick = ai.Current; string sys = b.ToString(); LastGroup = sys + "\n====\n" + ask; groupFor = about; groupSent = Now; groupAsk = Task.Run(() => AiClient.Say(pick, sys, new[] { ask }, null)); return true;
    }
    void GroupHeard()
    {
        if (!groupAsk.IsCompleted) { if (Now - groupSent > 45) { Task<string> late = groupAsk; late.ContinueWith(k => { Exception seen = k.Exception; }); groupAsk = null; if (groupFor != null || groupNext != null) GroupLocal(groupNext ?? groupFor); groupNext = null; } return; }
        Task<string> done = groupAsk; groupAsk = null; if (groupNext != null) { Exception skip = done.Exception; string next = groupNext; groupNext = null; if (skip != null) offAt = Now; if (skip != null || !AskGroup(next)) GroupLocal(next); return; } string[] ok = Members(); List<Due> got = new List<Due>(); double at = Now;
        if (!done.IsFaulted) foreach (string raw in done.Result.Split('\n')) { Match m = Regex.Match(raw.Trim().TrimStart('-', '*', ' '), @"^[【\[]?(.{1,10}?)[】\]]?\s*[：:]\s*(.+)$"); if (!m.Success) continue; string who = m.Groups[1].Value.Trim(), s = AiReply.Clean(m.Groups[2].Value).Trim('「', '」', ' '); if (who != Quests.Me && !ok.Contains(who) || s == "" || got.Count >= 5) continue; if (s.Length > 60) s = s.Substring(0, 60) + "…"; got.Add(new Due { At = at, Who = who, Text = s }); at += 2 + s.Length * .22; }
        else { Exception seen = done.Exception; if (groupFor != null) offAt = Now; }
        if (got.Count > 0) { dues.AddRange(got); Threads++; } else if (groupFor != null) GroupLocal(groupFor); else { threadAt = -9999; Post("闲聊", null, null); }
    }
    string MindFacts() { return TownBrief() + QuestBrief() + SagaBrief(true) + FarmBrief() + RingBrief(); }
    string GroupBrief() { Msg[] m = crowd == null ? new Msg[0] : crowd.Log.Skip(Math.Max(0, crowd.Log.Count - 4)).Where(x => x.Who != Crowd.Sys && x.Gift == 0 && (Today() - x.At).TotalHours < 12).ToArray(); return m.Length == 0 ? "" : "\n街坊群里最近的话：" + string.Join("；", m.Select(x => (x.Who == Crowd.You ? "主人" : x.Who) + "说" + x.Text).ToArray()) + "。"; }

    // ---- 红包 ----
    public const int PacketCost = 20;
    public string SendGift()
    {
        int kind = Array.IndexOf(Coffer, Coffer.Max()); if (Coffer[kind] < PacketCost) return "哪样货币都不够 " + PacketCost + " 个"; Pay(kind, PacketCost); Msg g = crowd.Add(Crowd.You, PacketCost + " 个" + Purse.Names[kind], Today(), PacketCost); diary.Add("发红包", Now); string[] l = Members().OrderBy(n => rnd.Next()).Take(5).ToArray(); int left = PacketCost; double at = Now + 1; List<int> parts = new List<int>();
        for (int i = 0; i < l.Length; i++) { int n = i == l.Length - 1 ? left : Math.Max(1, Math.Min(left - (l.Length - 1 - i), 1 + rnd.Next(Math.Max(1, left * 2 / (l.Length - i))))); left -= n; parts.Add(n); } int best = parts.IndexOf(parts.Max()), worst = parts.IndexOf(parts.Min()); bool first = memo["红包日"] != Memo.Day(Today()); memo["红包日"] = Memo.Day(Today());   // 交情一天只涨一回，不能拿钱刷
        DropTalk(); for (int i = 0; i < l.Length; i++) { dues.Add(new Due { At = at, Who = Crowd.Sys, Text = l[i] + "抢到 " + parts[i] + " 个" + (i == best ? "，手气最佳" : "") }); at += 1; if (first) Love(l[i], i == best ? 5 : 3); }
        string a = crowd.Pick("抢红包：最佳", TemperOf1(l[best]), rnd), z = crowd.Pick("抢红包：最少", TemperOf1(l[worst]), rnd); if (a != null) dues.Add(new Due { At = at += 1.5, Who = l[best], Text = a }); if (z != null && worst != best) dues.Add(new Due { At = at += 2.5, Who = l[worst], Text = z }); g.Gift = -1; crowd.Touch(); crowd.Save(); bonds.Save(); memo.Save(); groupAt = 0; if (Lifetime("发红包") >= 10) Medal("散财童子"); return null;
    }
    public bool GodGift() { string[] l = Members().Where(n => bonds.Peek(n).Love >= 0).ToArray(); if (l.Length == 0) return false; string n1 = l[rnd.Next(l.Length)]; memo["群红包"] = Memo.Day(Today()); memo.Save(); threadAt = Now; dues.Add(new Due { At = Now + 1, Who = n1, Text = "街坊们拿去花", Gift = 8 + rnd.Next(18) }); groupAt = 0; return true; }
    public string Grab(Msg m)
    {
        if (m == null || m.Gift <= 0 || m.Who == Crowd.You) return null; if ((Today() - m.At).TotalHours > 24) { m.Gift = -1; crowd.Touch(); crowd.Save(); return "过期了，手慢"; } int k = rnd.Next(4), n = m.Gift; m.Gift = -1; Pocket(k, n); crowd.Add(Crowd.Sys, "你抢到" + m.Who + "的 " + n + " 个" + Purse.Names[k], Today()); crowd.Save(); diary.Add("抢红包", Now); return null;
    }
}
