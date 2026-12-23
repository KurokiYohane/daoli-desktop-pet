// 说的道理桌宠：街坊本。委托办到哪了、街上出了什么事、大戏演到第几集、杂货铺、奖状，都在这一个窗口里
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

class PadRow { public string Title, Note = "", Right = "", Button; public double Bar = -1; public int Kind = -1; public bool Can = true, Dim, Head; public Func<string> Do; public string Hat; }   // Head：小标题　Bar：进度 0–1　Kind：按钮上画哪种货币　Do 返回提示

class Pad : Form
{
    class Sheet : Panel { public Sheet() { DoubleBuffered = true; ResizeRedraw = true; } }
    public static readonly string[] Tabs = { "委托", "街坊事", "大戏", "杂货铺", "奖状", "韭菜地", "擂台" }; public const int Farm = 5, Arena = 6;
    readonly Pet pet; readonly Bitmap[] icons; readonly float d = Layered.dpi; readonly Sheet page, top; readonly Timer tick = new Timer { Interval = 1000 }; int tab, over = -1, overTab = -1; List<PadRow> rows = new List<PadRow>(); string said = ""; DateTime saidAt;
    readonly Font big, mid, small;
    public Pad(Pet pet, Bitmap[] icons, int tab)
    {
        this.pet = pet; this.icons = icons; this.tab = tab; Text = "街坊本"; try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (ArgumentException) { } StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size((int)(560 * d), (int)(600 * d)); MinimumSize = new Size((int)(440 * d), (int)(360 * d)); BackColor = Color.FromArgb(252, 247, 233);
        big = new Font("Microsoft YaHei UI", 15 * d, FontStyle.Bold, GraphicsUnit.Pixel); mid = new Font("Microsoft YaHei UI", 14 * d, FontStyle.Bold, GraphicsUnit.Pixel); small = new Font("Microsoft YaHei UI", 12.5f * d, GraphicsUnit.Pixel);
        page = new Sheet { Dock = DockStyle.Fill, AutoScroll = true, BackColor = BackColor }; top = new Sheet { Dock = DockStyle.Top, Height = (int)(84 * d), BackColor = Color.FromArgb(38, 84, 58) }; Controls.Add(page); Controls.Add(top); page.Paint += Draw; top.Paint += Head;
        page.MouseMove += delegate(object o, MouseEventArgs e) { int i = Hit(e.Location); if (i == over) return; over = i; page.Cursor = i >= 0 ? Cursors.Hand : Cursors.Default; page.Invalidate(); }; page.MouseLeave += delegate { over = -1; page.Invalidate(); }; page.MouseDown += delegate(object o, MouseEventArgs e) { Press(Hit(e.Location)); }; page.MouseEnter += delegate { page.Focus(); }; page.Resize += delegate { Fit(); };
        top.MouseMove += delegate(object o, MouseEventArgs e) { int i = Array.FindIndex(Enumerable.Range(0, Tabs.Length).ToArray(), k => TabBox(k).Contains(e.Location)); if (i == overTab) return; overTab = i; top.Cursor = i >= 0 ? Cursors.Hand : Cursors.Default; top.Invalidate(); }; top.MouseLeave += delegate { overTab = -1; top.Invalidate(); }; top.MouseDown += delegate { if (overTab >= 0) Go(overTab); };
        tick.Tick += delegate { if (said != "" && (DateTime.Now - saidAt).TotalSeconds > 4) said = ""; Load1(); }; tick.Start(); Load1();
    }
    public void Go(int i) { tab = i; over = -1; page.AutoScrollPosition = Point.Empty; Load1(); }
    void Load1() { rows = pet.PadRows(tab); Fit(); page.Invalidate(); top.Invalidate(); }
    float High(PadRow r) { return r.Head ? 34 * d : (r.Note == "" ? 40 : 58) * d + (r.Bar >= 0 ? 8 * d : 0) + Extra(r); }
    float Extra(PadRow r) { if (r.Head || r.Note == "") return 0; int wide = (int)(page.ClientSize.Width - 48 * d - (r.Button == null ? 0 : 124 * d)); return Math.Max(0, TextRenderer.MeasureText(r.Note, small, new Size(Math.Max(80, wide), 999), TextFormatFlags.WordBreak).Height - 20 * d); }
    void Fit() { page.AutoScrollMinSize = new Size(0, (int)(rows.Sum(r => High(r) + 6 * d) + 16 * d)); }
    RectangleF RowBox(int i) { float y = 10 * d + page.AutoScrollPosition.Y; for (int k = 0; k < i; k++) y += High(rows[k]) + 6 * d; return new RectangleF(12 * d, y, page.ClientSize.Width - 24 * d, High(rows[i])); }
    RectangleF Btn(RectangleF r) { return new RectangleF(r.Right - 120 * d, r.Y + r.Height / 2 - 16 * d, 108 * d, 32 * d); }
    int Hit(Point p) { for (int i = 0; i < rows.Count; i++) if (rows[i].Do != null && rows[i].Can && Btn(RowBox(i)).Contains(p)) return i; return -1; }
    public string Press(int i) { if (i < 0 || i >= rows.Count || rows[i].Do == null) return null; string s = rows[i].Do(); said = s ?? "好了"; saidAt = DateTime.Now; Load1(); return s; }
    RectangleF TabBox(int i) { float w = (top.ClientSize.Width - 24 * d) / Tabs.Length; return new RectangleF(12 * d + i * w, 46 * d, w, 38 * d); }
    void Head(object o, PaintEventArgs e)
    {
        Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit; float x = 14 * d; int[] have = pet.Coffer;
        using (StringFormat c = new StringFormat { LineAlignment = StringAlignment.Center }) using (StringFormat m = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            for (int i = 0; i < 4; i++) { x += Coin(g, i, x, 23 * d, 26 * d) + 4 * d; g.DrawString(have[i].ToString(), big, Brushes.White, x, 23 * d, c); x += g.MeasureString(have[i].ToString(), big).Width + 10 * d; }
            using (StringFormat r = new StringFormat(c) { Alignment = StringAlignment.Far, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) g.DrawString(said, small, Brushes.Gold, new RectangleF(x, 0, top.ClientSize.Width - x - 14 * d, 46 * d), r);
            for (int i = 0; i < Tabs.Length; i++) { RectangleF b = TabBox(i); if (i == tab) using (Brush q = new SolidBrush(BackColor)) using (GraphicsPath p = Top1(b, 10 * d)) g.FillPath(q, p); g.DrawString(Tabs[i], mid, i == tab ? Brushes.Black : i == overTab ? Brushes.Gold : Brushes.White, b, m); }
        }
    }
    static GraphicsPath Top1(RectangleF r, float k) { GraphicsPath p = new GraphicsPath(); p.AddArc(r.X, r.Y, k * 2, k * 2, 180, 90); p.AddArc(r.Right - k * 2, r.Y, k * 2, k * 2, 270, 90); p.AddLine(r.Right, r.Bottom, r.X, r.Bottom); p.CloseFigure(); return p; }
    float Coin(Graphics g, int i, float x, float y, float box) { Bitmap b = icons[i]; float k = box / Math.Max(b.Width, b.Height); g.DrawImage(b, x, y - b.Height * k / 2, b.Width * k, b.Height * k); return b.Width * k; }
    void Draw(object o, PaintEventArgs e)
    {
        Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        using (Brush card = new SolidBrush(Color.White)) using (Brush dim = new SolidBrush(Color.FromArgb(244, 238, 222))) using (Brush gold = new SolidBrush(Color.FromArgb(255, 228, 140))) using (Brush hot = new SolidBrush(Color.FromArgb(255, 206, 70))) using (Brush green = new SolidBrush(Color.FromArgb(58, 160, 70))) using (Pen line = new Pen(Color.FromArgb(228, 216, 188), d)) using (StringFormat c = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) using (StringFormat one = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            for (int i = 0; i < rows.Count; i++)
            {
                PadRow r = rows[i]; RectangleF b = RowBox(i); if (b.Bottom < 0 || b.Y > page.ClientSize.Height) continue; if (r.Head) { g.DrawString(r.Title, big, Brushes.SaddleBrown, b.X + 2 * d, b.Y + 8 * d); continue; }
                using (GraphicsPath p = Round1(b, 9 * d)) { g.FillPath(r.Dim ? dim : card, p); g.DrawPath(line, p); } float x = b.X + 12 * d; if (r.Hat != null) { GraphicsState s = g.Save(); g.TranslateTransform(b.X + 34 * d, b.Y + b.Height * .66f); g.ScaleTransform(.38f * d, .38f * d); Hat.Draw(g, r.Hat); g.Restore(s); x += 52 * d; }
                float right = r.Button == null ? b.Right - 12 * d : Btn(b).X - 8 * d; SizeF side = g.MeasureString(r.Right, small); g.DrawString(r.Title, mid, r.Dim ? Brushes.Gray : Brushes.Black, new RectangleF(x, b.Y + 9 * d, right - x - (r.Right == "" ? 0 : side.Width + 6 * d), 22 * d), one); if (r.Right != "") g.DrawString(r.Right, small, Brushes.DimGray, right - side.Width, b.Y + 11 * d);
                if (r.Note != "") g.DrawString(r.Note, small, Brushes.DimGray, new RectangleF(x, b.Y + 32 * d, right - x, b.Height - 34 * d)); if (r.Bar >= 0) { RectangleF q = new RectangleF(x, b.Bottom - 12 * d, right - x, 5 * d); g.FillRectangle(dim, q); g.FillRectangle(green, q.X, q.Y, q.Width * (float)Math.Min(1, r.Bar), q.Height); }
                if (r.Button != null) { RectangleF q = Btn(b); using (GraphicsPath p = Round1(q, 8 * d)) g.FillPath(!r.Can ? dim : i == over ? hot : gold, p); if (r.Kind >= 0) { Coin(g, r.Kind, q.X + 12 * d, q.Y + q.Height / 2, 20 * d); q.X += 22 * d; q.Width -= 22 * d; } g.DrawString(r.Button, mid, r.Can ? Brushes.Black : Brushes.Gray, q, c); }
            }
    }
    static GraphicsPath Round1(RectangleF r, float k) { GraphicsPath p = new GraphicsPath(); p.AddArc(r.X, r.Y, k * 2, k * 2, 180, 90); p.AddArc(r.Right - k * 2, r.Y, k * 2, k * 2, 270, 90); p.AddArc(r.Right - k * 2, r.Bottom - k * 2, k * 2, k * 2, 0, 90); p.AddArc(r.X, r.Bottom - k * 2, k * 2, k * 2, 90, 90); p.CloseFigure(); return p; }
    protected override void OnFormClosed(FormClosedEventArgs e) { tick.Dispose(); big.Dispose(); mid.Dispose(); small.Dispose(); base.OnFormClosed(e); }
}

partial class Pet
{
    Pad pad; public Pad Book1 { get { return pad; } }
    public void OpenPad(int tab) { if (pad != null && !pad.IsDisposed) { pad.Go(tab); pad.Activate(); return; } pad = new Pad(this, coinPics ?? (coinPics = new[] { Fit(wheel, 40), Fit(foodImg, 40), Fit(faceImg, 40), Fit(iceImg, 40) }), tab) { TopMost = set.Top }; pad.FormClosed += delegate { pad = null; }; pad.Show(); }
    static PadRow Head1(string s) { return new PadRow { Title = s, Head = true }; }
    // 街坊本每一页写什么
    public List<PadRow> PadRows(int tab)
    {
        List<PadRow> l = new List<PadRow>(); string today = Memo.Day(Today());
        if (tab == 0)
        {
            Quest[] open = quests.Open.OrderByDescending(q => q.Mine).ToArray(), owed = quests.Owed; if (open.Length > 0) l.Add(Head1("手上的事")); foreach (Quest q0 in open) { Quest q = q0; l.Add(new PadRow { Title = q.Mine ? "道理的心愿" : q.Who + "托的", Note = q.Brief + "\n「" + q.Say + "」", Right = q.Have + " / " + q.Need + "　谢礼 " + q.Pay + " 个" + Purse.Names[q.PayKind], Bar = (double)q.Have / q.Need, Button = q.Mine ? null : "推掉", Do = q.Mine ? (Func<string>)null : () => { quests.Drop(q); quests.Save(); Past(q.Who, "托主人办事，主人没应"); return q.Who + "那边，推掉了"; } }); }
            if (owed.Length > 0) l.Add(Head1("办成了，等它来谢")); foreach (Quest q in owed) l.Add(new PadRow { Title = q.Who, Note = q.Brief, Right = q.Pay + " 个" + Purse.Names[q.PayKind], Dim = true }); if (l.Count == 0) l.Add(new PadRow { Title = "现在没人托事", Note = "古神来串门的时候，有时会开口托你办点小事。道理自己每天也有一个心愿", Dim = true });
            l.Add(new PadRow { Title = "一共办成 " + Lifetime("办成委托") + " 件，圆了 " + Lifetime("心愿成了") + " 个心愿", Dim = true });
        }
        else if (tab == 1)
        {
            foreach (IGrouping<string, News> g in town.Log.AsEnumerable().Reverse().GroupBy(n => n.Day).Take(10)) { l.Add(Head1(g.Key == today ? "今天" : g.Key == Memo.Day(Today().AddDays(-1)) ? "昨天" : g.Key.Substring(5))); foreach (News n in g) l.Add(new PadRow { Title = n.A + " 和 " + n.B, Note = n.Text, Right = "它俩 " + (n.Change > 0 ? "+" : "") + n.Change + "，现在 " + TieOf(n.A, n.B) }); }
            if (l.Count == 0) l.Add(new PadRow { Title = "街上还没出过事", Note = "每天早、中、晚各有一件。写在「街坊事.txt」里，可以自己加", Dim = true });
        }
        else if (tab == 2)
        {
            Show1 r = Running(); if (r != null) { l.Add(Head1("正在演")); l.Add(new PadRow { Title = "《" + r.S.Name + "》", Note = string.Join("，", r.S.Cast.Select(c => c[0] + "：" + r.Who[c[0]]).ToArray()) + (memo["剧里选了 " + r.S.Name] == null ? "" : "\n上回你选了：" + memo["剧里选了 " + r.S.Name]), Right = Today() < r.At ? "下一集 " + Clock(r.At, Today()) : "随时开演" }); }
            l.Add(Head1("戏单")); foreach (Saga s in Sagas) { int n = Times(s); if (r != null && r.S == s) continue; string need = string.Join("，", s.Need.Where(k => Seen1(k[0]) < int.Parse(k[1])).Select(k => Asks(k[0]) + " " + Seen1(k[0]) + "/" + k[1]).ToArray()); l.Add(new PadRow { Title = "《" + s.Name + "》", Note = need != "" ? "还差：" + need : n > 0 ? "看过 " + n + " 遍，重演会换一批演员" : "还没演过", Dim = n > 0 || need != "", Button = r == null && need == "" ? "点这出" : null, Do = r != null || need != "" ? (Func<string>)null : () => StartSaga(s.Name) ? "这就开演，等人上门" : "凑不齐演员" }); }
            l.Add(new PadRow { Title = "让 AI 写一出新的", Note = SagaSaid ?? (ai.Current.Ready ? "写完会先验格式，存进「AI连续剧.txt」" : "没接 AI 也能自己写：改「连续剧.txt」就行"), Button = ai.Current.Ready ? "开写" : null, Can = Writing == null, Do = ai.Current.Ready ? () => WriteSaga(null) : (Func<string>)null });
            foreach (string b in SagaBad) l.Add(new PadRow { Title = "剧本写错了", Note = b, Dim = true });
        }
        else if (tab == 3)
        {
            foreach (bool wear in new[] { false, true }) { l.Add(Head1(wear ? "行头" : "吃的用的")); foreach (Good g0 in Goods.Where(g => g.Wear == wear)) { Good g = g0; bool own = wear && memo["行头 " + g.Name] != null, on = Wearing == g.Name; l.Add(new PadRow { Title = g.Name, Note = own ? on ? "正戴着" : "在柜子里" : g.Name == "看门锁" && Locked ? "锁着呢，到 " + Clock(DateTime.ParseExact(memo["锁到"], "yyyyMMddHHmm", null), Today()) : g.Tip, Hat = wear ? g.Name : null, Kind = own ? -1 : g.Kind, Button = own ? on ? "摘下来" : "戴上" : g.Cost.ToString(), Can = own || Coffer[g.Kind] >= g.Cost, Do = () => Shop(g.Name) }); } }
        }
        else if (tab == Pad.Farm) return FarmRows(); else if (tab == Pad.Arena) return RingRows();
        else { l.Add(Head1("攒了 " + Medals + " / " + Badge.All.Length + " 张")); foreach (Badge b in Badge.All.OrderByDescending(b => HasMedal(b.Name)).ThenByDescending(b => b.Need == 0 ? 0 : (double)Has(b) / b.Need)) { bool has = HasMedal(b.Name); l.Add(new PadRow { Title = has || b.Need > 0 ? b.Name : "？？？", Note = has || b.Need > 0 ? b.How : "得撞上了才知道", Right = has ? memo["奖状 " + b.Name] : b.Need > 0 ? Math.Min(Has(b), b.Need) + " / " + b.Need : "", Bar = has || b.Need == 0 ? -1 : (double)Has(b) / b.Need, Dim = !has }); } }
        return l;
    }
}
