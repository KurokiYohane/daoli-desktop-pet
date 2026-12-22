// 说的道理桌宠：它记得你——认识多久、你生日、一起干了多少活、你平时几点来几点睡。都只存在这台电脑上，也不会发给 AI
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

class Memo
{
    readonly string path; readonly SortedDictionary<string, string> all = new SortedDictionary<string, string>(StringComparer.Ordinal); bool dirty;
    public Memo(string path)
    {
        this.path = path; Disk.Flush(); Disk.Mend(path); if (path == null || !File.Exists(path)) return;
        try { foreach (string s in File.ReadAllLines(path)) { int i = s.IndexOf(" = "); if (i > 0 && s.TrimStart('\uFEFF')[0] != '#') all[s.Substring(0, i).Trim('\uFEFF', ' ')] = s.Substring(i + 3).Trim(); } }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    public string this[string k] { get { string v; return all.TryGetValue(k, out v) ? v : null; } set { if (this[k] == value) return; if (value == null) all.Remove(k); else all[k] = value; dirty = true; } }
    public DateTime? Date(string k) { DateTime d; return DateTime.TryParseExact(this[k] ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : (DateTime?)null; }
    public void Mark(string k, DateTime d) { this[k] = Day(d); }
    public static string Day(DateTime d) { return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
    public void Count(string k, int n) { int v; int.TryParse(this[k] ?? "0", out v); this[k] = (v + n).ToString(); }
    public KeyValuePair<string, string>[] With(string head) { return all.Where(k => k.Key.StartsWith(head)).Select(k => new KeyValuePair<string, string>(k.Key.Substring(head.Length), k.Value)).ToArray(); }

    // 作息：一天从早上五点算起，记这天第一次和最后一次动电脑是几点（离五点多少分钟）
    public static DateTime Today(DateTime now) { return now.AddHours(-5).Date; }
    public static int Minute(DateTime now) { return (int)(now - Today(now).AddHours(5)).TotalMinutes; }
    public static string Clock(int minute) { minute = (minute + 300) % 1440; return minute / 60 + ":" + (minute % 60).ToString("00"); }
    // 返回 true：今天头一回
    public bool Seen(DateTime now)
    {
        string k = "作息 " + Day(Today(now)), v = this[k]; int m = Minute(now); this[k] = (v == null ? m.ToString() : v.Split('-')[0]) + "-" + m; if (v != null) return false;
        foreach (KeyValuePair<string, string> old in With("作息 ").Reverse().Skip(21).ToArray()) this["作息 " + old.Key] = null;
        return true;
    }
    // 平时几点来、几点歇：最近两周的中位数，攒够四天才算数
    public int? Usual(bool rest, DateTime now)
    {
        string today = Day(Today(now)); int[] m = With("作息 ").Where(k => k.Key != today).Reverse().Take(14).Select(k => k.Value.Split('-')).Where(k => k.Length == 2).Select(k => { int v; return int.TryParse(k[rest ? 1 : 0], out v) ? v : -1; }).Where(v => v >= 0).OrderBy(v => v).ToArray();
        return m.Length < 4 ? (int?)null : m[m.Length / 2];
    }
    public void Save()
    {
        if (path == null || !dirty) return;
        try { Disk.Later(path, new[] { "# 道理记得的事。只存在这台电脑上，不会发给任何人。不想让它记哪条，删掉那行就行（先退出道理）" }.Concat(all.Select(k => k.Key + " = " + k.Value)).ToArray(), Encoding.UTF8); dirty = false; }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

// 今天的战绩：点一下收起来
class Card : Layered
{
    double from; readonly double born; readonly Bitmap img; int alpha = -1; public double Until;
    public Card(string title, List<string[]> rows, Bitmap face, Bitmap thief, double t)
    {
        from = born = t; Until = t + 25; Text = "今天的战绩"; Cursor = Cursors.Hand; float d = dpi, line = 31 * d; int w = (int)(330 * d), h = (int)(84 * d + rows.Count * line + 14 * d); img = new Bitmap(w, h, PixelFormat.Format32bppPArgb); Size = img.Size;
        using (Graphics g = Pen(img)) using (GraphicsPath p = Round(new RectangleF(3 * d, 3 * d, w - 6 * d, h - 6 * d), 26 * d)) using (Brush back = new SolidBrush(Color.FromArgb(16, 82, 214))) using (System.Drawing.Pen edge = new System.Drawing.Pen(Color.White, 4 * d))
        using (Font f = new Font("Microsoft YaHei UI", 17 * d, FontStyle.Bold, GraphicsUnit.Pixel)) using (Font big = new Font("Microsoft YaHei UI", 19 * d, FontStyle.Bold, GraphicsUnit.Pixel)) using (Brush gold = new SolidBrush(Color.FromArgb(255, 226, 90))) using (StringFormat right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center }) using (StringFormat left = new StringFormat { LineAlignment = StringAlignment.Center })
        {
            g.FillPath(back, p); g.DrawPath(edge, p); g.DrawImage(face, 16 * d, 12 * d, face.Width, face.Height);
            using (GraphicsPath q = new GraphicsPath()) using (System.Drawing.Pen e = new System.Drawing.Pen(Color.FromArgb(0, 200, 40), 6 * d)) { e.LineJoin = LineJoin.Round; q.AddString(title, f.FontFamily, (int)FontStyle.Bold, 26 * d, new PointF(26 * d + face.Width, 22 * d), StringFormat.GenericDefault); g.DrawPath(e, q); g.FillPath(Brushes.White, q); }
            for (int i = 0; i < rows.Count; i++)
            {
                float y = 80 * d + i * line; g.DrawString(rows[i][0], f, Brushes.White, new RectangleF(22 * d, y, w - 40 * d, line), left); float end = w - 22 * d;
                if (thief != null && rows[i].Length > 2) { g.DrawImage(thief, end - thief.Width, y + (line - thief.Height) / 2, thief.Width, thief.Height); end -= thief.Width + 6 * d; }
                g.DrawString(rows[i][1], big, gold, new RectangleF(22 * d, y, end - 22 * d, line), right);
            }
        }
        MouseDown += delegate { Until = 0; };
    }
    public bool Play(double t, Point at, bool talking)
    {
        if (talking && !Visible && t < born + 6) { from = t; Until = t + 25; return true; }   // 等它把开场白说完，不然盖住字
        double a = Math.Min(1, (t - from) / .2); if (Until == 0) Until = t; if (t > Until) a = 1 - (t - Until) / .25; if (a <= 0 && t > from + .1) return false;
        if (Location != at) Location = at; int n = (int)(255 * Math.Max(0, a)); if (n != alpha) { alpha = n; Push(img, n); } if (!Visible) Show(); return true;
    }
    protected override void OnFormClosed(FormClosedEventArgs e) { img.Dispose(); base.OnFormClosed(e); }
}

class BirthdayForm : Form
{
    readonly NumericUpDown m = new NumericUpDown { Minimum = 1, Maximum = 12 }, d = new NumericUpDown { Minimum = 1, Maximum = 31 }; public string Value { get { return ((int)m.Value).ToString("00") + "-" + ((int)d.Value).ToString("00"); } }
    public BirthdayForm(string old)
    {
        float k = Layered.dpi; Text = "你哪天生日？"; Font = new Font("Microsoft YaHei UI", 9.5f); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen; TopMost = true; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size((int)(290 * k), (int)(130 * k));
        Match o = Regex.Match(old ?? "", @"^(\d\d)-(\d\d)$"); if (o.Success) { m.Value = Math.Max(1, Math.Min(12, int.Parse(o.Groups[1].Value))); d.Value = Math.Max(1, Math.Min(31, int.Parse(o.Groups[2].Value))); }
        m.SetBounds((int)(20 * k), (int)(20 * k), (int)(64 * k), (int)(28 * k)); d.SetBounds((int)(120 * k), (int)(20 * k), (int)(64 * k), (int)(28 * k));
        Label a = new Label { Text = "月", AutoSize = true, Location = new Point((int)(90 * k), (int)(23 * k)) }, b = new Label { Text = "日", AutoSize = true, Location = new Point((int)(190 * k), (int)(23 * k)) }, c = new Label { Text = "只记在这台电脑上", AutoSize = true, ForeColor = Color.Gray, Location = new Point((int)(18 * k), (int)(56 * k)) };
        Button ok = new Button { Text = "记住了", DialogResult = DialogResult.OK }, no = new Button { Text = "取消", DialogResult = DialogResult.Cancel }; ok.SetBounds((int)(96 * k), (int)(88 * k), (int)(86 * k), (int)(30 * k)); no.SetBounds((int)(190 * k), (int)(88 * k), (int)(86 * k), (int)(30 * k));
        Controls.AddRange(new Control[] { m, d, a, b, c, ok, no }); AcceptButton = ok; CancelButton = no;
    }
}

partial class Pet
{
    public Memo memo; double memoAt = 20, helloAt = -1, tiredAt = -1, napAt = -1; int tired; Card card; public Card Board { get { return card; } } public int Tired { get { return tired; } }
    public int KnownDays { get { DateTime? d = memo.Date("认识"); return d == null ? 1 : Math.Max(1, (Today().Date - d.Value).Days + 1); } }
    static string Span(int min) { return min < 60 ? min + " 分钟" : min / 60 + " 小时" + (min % 60 == 0 ? "" : " " + min % 60 + " 分"); }

    void MemoryStep(double t)
    {
        if (card != null && !card.Play(t, CardSpot(), bubble.Active(t) || voice.Out.Playing)) { card.Close(); card = null; }
        if (t > helloAt && helloAt > 0 && Idle && !Posing && !voice.Out.Playing && Free()) { helloAt = -1; if (!Mark("今天头回见", true)) { } }
        if (tired > 0 && t > tiredAt && Idle && !Working && !asleep && !Posing && !voice.Out.Playing && Free())
        {
            tiredAt = t + 60 * rnd.Next(20, 35); Mark(tired > 1 ? "困死了" : "熬夜", true); if (tired > 1) napAt = t + 6;
        }
        if (napAt > 0 && t > napAt && script.Count == 0 && !voice.Out.Playing && !bubble.Active(t)) { napAt = -1; if (Idle && !Posing && !Working) Act("睡觉", true); }   // 说完就自己先睡了
        if (t < memoAt) return;
        memoAt = t + 60; if (Watch) Minute1(t);
    }

    // 每分钟记一笔，看看有没有该说的
    public void Minute1(double t)
    {
        DateTime now = Today(); if (memo["认识"] == null) { DateTime? first = diary.First(); memo.Mark("认识", first ?? now); memo.Mark("上次提起", now); }
        if (!senses.Away) { diary.Add("在电脑前", t); if (memo.Seen(now)) { if (KnownDays > 1) helloAt = t + 8; } }
        int m = Memo.Minute(now); int? rest = memo.Usual(true, now); int bed = rest ?? 1200;   // 还没摸清之前当你一点睡
        tired = senses.Away || m < 960 || !set.Fuss ? 0 : m > bed + 75 ? 2 : m > bed + 30 ? 1 : 0; if (tired > 0 && tiredAt < 0) tiredAt = t;
        if (!senses.Away && Idle && !Working && !voice.Out.Playing && Free())
        {
            string birth = memo["生日"], md = now.ToString("MM-dd", CultureInfo.InvariantCulture);
            if (FeteHello()) { }
            else if (birth != null && (birth == md || birth == "02-29" && md == "02-28" && !DateTime.IsLeapYear(now.Year)) && memo["生日过了"] != now.Year.ToString()) { memo["生日过了"] = now.Year.ToString(); Party(); }
            else if (set.Card && now.Hour >= 5 && memo["战绩"] != Memo.Day(now) && m >= Math.Min(Math.Max(900, bed - 25), 1110) && diary.Today("在电脑前") >= 30) { memo.Mark("战绩", now); ShowCard(); }
            else if (set.Fuss && memo.Date("上次提起") != null && (now.Date - memo.Date("上次提起").Value).Days >= 3 && rnd.Next(12) == 0) { memo.Mark("上次提起", now); Recall(); }
        }
        memo.Save();
    }

    // ---- 你生日：掉三个盒子，有一个是铜钱，再叫个朋友来 ----
    public void Party()
    {
        voice.Warm("赢"); if (!Mark("你生日", true)) bubble.Say("生日快乐", Now, 5, false);
        for (int i = 0; i < 3; i++) { if (i == 0) NextIsCoin(); DropFood(); } Hands(8); Show(7, false);
        God[] g = table.Gods.OrderByDescending(x => bonds.Peek(x.Name).Love).Take(5).ToArray(); if (set.Gods && g.Length > 0) { outside.Clear(); outside.Add(g[rnd.Next(g.Length)].Name); inviteAt = Now + 14; }
    }

    // ---- 隔几天自己提起一件以前的事 ----
    public List<string[]> Facts()
    {
        List<string[]> l = new List<string[]>(); DateTime now = Today(); int n = KnownDays; Action<string, string> add = (a, b) => l.Add(new[] { a, b });
        if (n >= 3) add("咱俩认识第 " + n + " 天了", n % 100 == 0 || n == 30 || n == 365 ? "这日子得吃个铜钱的" : "工资的事你是一个字不提");
        int w = diary.Sum("干活分钟", 7); if (w >= 30) add("这礼拜陪你干了 " + Span(w), "钱是你挣的，盒子是我吃的，公平");
        KeyValuePair<string, Bond> thief = bonds.All.OrderByDescending(k => k.Value.Stole).FirstOrDefault(); if (thief.Value != null && thief.Value.Stole >= 2) add(thief.Key + "前后偷了我 " + thief.Value.Stole + " 个盒子", "我不记仇，我记数");
        KeyValuePair<string, Bond> dear = bonds.All.OrderByDescending(k => k.Value.Love).FirstOrDefault(); if (dear.Value != null && dear.Value.Love >= 40) add("我跟" + dear.Key + "现在挺铁的", "它欠我俩盒子，不铁不行");
        KeyValuePair<string, Bond> fly = bonds.All.OrderByDescending(k => k.Value.Flung).FirstOrDefault(); if (fly.Value != null && fly.Value.Flung >= 3) add("你把" + fly.Key + "弹飞过 " + fly.Value.Flung + " 回", "它现在进门先看你在不在");
        int fed = diary.Total("喂它"); if (fed >= 20) add("你一共喂了我 " + fed + " 个盒子", "瘦是真瘦不下来了"); int poke = diary.Total("点它"); if (poke >= 200) add("你一共戳了我 " + poke + " 下", "我一下都没还手，因为没有手");
        int hungry = diary.Since("喂它"); if (hungry >= 3) add("你有 " + hungry + " 天没喂过我了", "我不饿，我就是算着玩");
        Match bd = Regex.Match(memo["生日"] ?? "", @"^(\d\d)-(\d\d)$"); if (bd.Success) { int mo = int.Parse(bd.Groups[1].Value), da = Math.Min(int.Parse(bd.Groups[2].Value), DateTime.DaysInMonth(now.Year, mo)); DateTime next = new DateTime(now.Year, mo, da); if (next < now.Date) next = new DateTime(now.Year + 1, mo, Math.Min(int.Parse(bd.Groups[2].Value), DateTime.DaysInMonth(now.Year + 1, mo))); int left = (next - now.Date).Days; if (left > 0 && left <= 4) add("再过 " + left + " 天你生日", "盒子我先替你尝了，没毒"); }
        return l;
    }
    public bool Recall()
    {
        List<string[]> l = Facts(); if (l.Count == 0) return false; string[] k = l[rnd.Next(l.Count)]; diary.Add("记起来", Now);
        return Tell(new Script { When = "记起来", Raw = "记起来 " + k[0], Says = new List<Seg> { new Seg { Text = k[0], Acts = new[] { "分析" } }, new Seg { Text = k[1] } } }, true);
    }

    // ---- 战绩 ----
    public List<string[]> Score()
    {
        List<string[]> l = new List<string[]>(); Func<string, int> n = k => diary.Today(k); Action<string, string> add = (a, b) => l.Add(new[] { a, b });
        if (n("在电脑前") > 0) add("你在电脑前", Span(n("在电脑前"))); if (n("干活分钟") > 0) add("陪你开工", Span(n("干活分钟"))); if (n("盯完了") > 0) add("帮你盯完", n("盯完了") + " 次");
        if (n("点它") > 0) add("戳我", n("点它") + " 下"); if (n("喂它") > 0) add("喂我", n("喂它") + " 个"); if (n("中奖") + n("没中") > 0) add("抽奖", n("中奖") + n("没中") + " 把中 " + n("中奖"));
        KeyValuePair<string, int> top = TopThief(); if (n("被偷") > 0) l.Add(top.Key == null ? new[] { "被偷", n("被偷") + " 个" } : new[] { "被偷", n("被偷") + " 个，多半是", top.Key });
        int met = n("见古神"); if (met > 0) add("来串门的", met + " 位"); if (n("打工回来") > 0) add("出门打工", n("打工回来") + " 趟"); if (l.Count == 0) add("今天", "还没开张"); return l;
    }
    KeyValuePair<string, int> TopThief() { return diary.On(Today()).Where(k => k.Key.StartsWith("小偷:")).Select(k => new KeyValuePair<string, int>(k.Key.Substring(3), k.Value)).OrderByDescending(k => k.Value).FirstOrDefault(); }
    public void ShowCard()
    {
        if (card != null) { card.Close(); card = null; } KeyValuePair<string, int> top = TopThief(); Bitmap pic = null; string f = top.Key == null ? null : Creature.PathOf(top.Key, ".pet"); if (f != null && File.Exists(f)) using (Animation a = new Animation(f)) { a.Seek(0, 60); using (Bitmap b = a.Now.ToBitmap()) pic = Fit(b, 30); }
        List<string[]> rows = Score(); if (pic == null) rows = rows.Select(r => r.Length > 2 ? new[] { r[0], diary.Today("被偷") + " 个" } : r).ToList(); card = new Card("今天的战绩", rows, faceImg, pic, Now) { Owner = this, TopMost = set.Top }; if (pic != null) pic.Dispose(); Mark("战绩", true);
    }
    Point CardSpot()
    {
        Rectangle a = Scr.WorkingArea; int x = (int)(lookX - Half - card.Width - 14 * dpi); if (x < a.Left) x = (int)(lookX + Half + 14 * dpi); int y = (int)(lookY - card.Height);
        return new Point(Math.Max(a.Left, Math.Min(a.Right - card.Width, x)), Math.Max(a.Top, Math.Min(a.Bottom - card.Height, y)));
    }
    void AskBirthday() { using (BirthdayForm f = new BirthdayForm(memo["生日"])) if (f.ShowDialog() == DialogResult.OK) SetBirthday(f.Value); }
    public void SetBirthday(string md) { memo["生日"] = md; memo["生日过了"] = null; memo.Save(); string[] p = md.Split('-'); bubble.Say("记住了，" + int.Parse(p[0]) + " 月 " + int.Parse(p[1]) + " 号", Now, 3, false); Act("跳", true); }
    // 打字告诉它也行：「我生日是3月14号」
    public bool HeardBirthday(string s) { Match m = Regex.Match(s ?? "", @"我.{0,4}生日.{0,4}?(\d{1,2})\s*[月./-]\s*(\d{1,2})"); int a, b; if (!m.Success || s.Length > 30 || !int.TryParse(m.Groups[1].Value, out a) || !int.TryParse(m.Groups[2].Value, out b) || a < 1 || a > 12 || b < 1 || b > 31) return false; SetBirthday(a.ToString("00") + "-" + b.ToString("00")); return true; }
}
