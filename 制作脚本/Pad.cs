// 说的道理桌宠：动物园。接活、新闻、小剧场、小卖部、认证、韭菜地、ottomania，都在这一个窗口里。门脸跟右键菜单的尊尼货架是一套
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Windows.Forms;

// 一行。Head：小标题　Bar：进度 0–1　Kind：按钮上画哪种货币　Do 返回提示　Face：左边站着谁　Art：自己画一整块（Tall 高），Sig 变了才重画；带 Do 的整块都能点　Nag：灰着也能按，按了她有话说
class PadRow
{
    public string Title = "", Note = "", Right = "", Button, Button2, Face, Face2, Hat, Sig = ""; public double Bar = -1; public int Kind = -1, Tall; public bool Can = true, Dim, Head, Nag; public Func<string> Do, Do2; public Action<Graphics, RectangleF, float> Art;
    public string Key { get { return Title + "\t" + Note + "\t" + Right + "\t" + Button + "\t" + Button2 + "\t" + Can + Dim + Kind + "\t" + Hat + Sig + (Bar < 0 ? "" : Bar.ToString("0.00")) + "\n"; } }
}

class Pad : Form
{
    class Sheet : Panel { public Sheet() { DoubleBuffered = true; ResizeRedraw = true; } }
    public static readonly string[] Tabs = { "接活", "新闻", "小剧场", "小卖部", "认证", "韭菜地", "ottomania" }; public const int Shop = 3, Farm = 5, Arena = 6; static readonly string[] Signs = { "说的真理", "哇袄鹅窝", "猿神", "掌柜", "说的老理", "小花花", "唢呐电棍" };
    static readonly string[] Tips = { "古神来串门会托你办事，办成了它带货币来谢", "园里早中晚各出一件事，闹翻的那几件等你评理", "古神上门连着演，走到岔路口听你的", "NYN 姐贵看店。她说「ないです」别信，多问两遍", "干过的事攒出来的，灰的还没到手", "三个花盆，菜两样一配就是一道", "原曲不使用，原图不使用，D F J K" };
    readonly Pet pet; readonly Bitmap[] icons; readonly float d = Layered.dpi; readonly Sheet page, top, foot; readonly Timer tick = new Timer { Interval = 300 }, live = new Timer { Interval = Layered.Lite ? 200 : 80 }; int tab, over = -1, overTab = -1, beat, faces = -1, laidW = -1; List<PadRow> rows = new List<PadRow>(); float[] tops = new float[0], highs = new float[0]; string said = "", sig = "", purse = ""; DateTime saidAt;
    readonly Font big, mid, small; readonly Dictionary<string, int> measured = new Dictionary<string, int>();
    public Pad(Pet pet, Bitmap[] icons, int tab)
    {
        this.pet = pet; this.icons = icons; this.tab = tab; Text = "动物园"; try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (ArgumentException) { } StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.None; int tall = Math.Min((int)(660 * d), Screen.PrimaryScreen.WorkingArea.Height - (int)(60 * d)); ClientSize = new Size((int)(620 * d), tall); MinimumSize = new Size((int)(520 * d), (int)(380 * d)); BackColor = Sign.Wall;
        big = new Font("Microsoft YaHei UI", 15 * d, FontStyle.Bold, GraphicsUnit.Pixel); mid = new Font("Microsoft YaHei UI", 14 * d, FontStyle.Bold, GraphicsUnit.Pixel); small = new Font("Microsoft YaHei UI", 12.5f * d, GraphicsUnit.Pixel);
        page = new Sheet { Dock = DockStyle.Fill, AutoScroll = true, BackColor = BackColor }; top = new Sheet { Dock = DockStyle.Top, Height = (int)(130 * d), BackColor = Sign.Leek }; foot = new Sheet { Dock = DockStyle.Bottom, Height = (int)(34 * d), BackColor = Sign.Leek2 }; Controls.Add(page); Controls.Add(top); Controls.Add(foot); page.Paint += Draw; top.Paint += Head; foot.Paint += Foot;
        page.MouseMove += delegate(object o, MouseEventArgs e) { Over(Hit(e.Location)); }; page.MouseLeave += delegate { Over(-1); }; page.MouseDown += delegate(object o, MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; int h = Hit(e.Location); if (h >= 0) { if (h % 2 == 0) Press(h / 2); else Press2(h / 2); } }; page.MouseEnter += delegate { if (ContainsFocus) page.Focus(); }; page.Resize += delegate { Lay(); };
        top.MouseMove += delegate(object o, MouseEventArgs e) { int i = -1; for (int k = 0; k < Tabs.Length; k++) if (TabBox(k).Contains(e.Location)) i = k; if (i == overTab) return; overTab = i; top.Cursor = i >= 0 ? Cursors.Hand : Cursors.Default; top.Invalidate(); foot.Invalidate(); }; top.MouseLeave += delegate { overTab = -1; top.Invalidate(); foot.Invalidate(); }; top.MouseDown += delegate { if (overTab >= 0) Go(overTab); };
        tick.Tick += delegate { Beat(); }; tick.Start(); live.Tick += delegate { Alive(); }; Load1(true); Stall.Warm(); Door();
    }
    // 小卖部开着才有掌柜：只重画柜台那一块，滚出去了、最小化了就不画
    public void Roll(int y) { page.AutoScrollPosition = new Point(0, y); } public bool Tap(string title) { int i = rows.FindIndex(r => r.Title == title); Roll((int)Math.Max(0, tops[i] - 40)); RectangleF q = rows[i].Art != null ? RowBox(i) : Btn(i, false); Point at = Point.Round(new PointF(q.X + q.Width / 2, q.Y + q.Height / 2)); int hit = Hit(at); if (hit != i * 2) return false; Press(i); return true; }   // 自测用
    void Door() { if (tab == Shop) { pet.Keeper.Enter(); live.Start(); } else if (live.Enabled) { live.Stop(); pet.Keeper.Close(); } }
    void Alive() { if (tab != Shop || !Visible || WindowState == FormWindowState.Minimized || rows.Count == 0 || tops.Length == 0 || rows[0].Art == null) return; bool moved = pet.Keeper.Step(); RectangleF b = RowBox(0); if (moved && b.Bottom > 0) { RectangleF part = pet.Keeper.Dirty(b); if (!Layered.Lite || part.Width >= b.Width || !pet.Keeper.Quick(page.Handle, b, d)) page.Invalidate(Rectangle.Round(RectangleF.Inflate(part, 2, 2))); } int gap = 50;   // 她的动画一秒十张，勤看一眼才不掉张；没换张就不画
        if (live.Interval != gap) live.Interval = gap; }
    // 三分之一秒看一眼：有头像读好了就画上；内容一秒对一次，没变就一笔不动
    void Beat()
    {
        if (WindowState == FormWindowState.Minimized || !Visible) return; beat++; if (said != "" && (DateTime.Now - saidAt).TotalSeconds > 5) { said = ""; foot.Invalidate(); }
        if (faces != Faces.Made) { faces = Faces.Made; page.Invalidate(); top.Invalidate(); } bool still = tab == 1 || tab == 3 || tab == 4; if (beat % (still ? 15 : 4) == 0) Load1(false);
    }
    public void Go(int i) { tab = i; over = -1; page.AutoScrollPosition = Point.Empty; Load1(true); Door(); top.Invalidate(); foot.Invalidate(); }
    void Load1(bool force)
    {
        List<PadRow> now = pet.PadRows(tab); StringBuilder b = new StringBuilder(); foreach (PadRow r in now) b.Append(r.Key); string k = b.ToString(), money = string.Join(" ", pet.Coffer.Select(v => v.ToString()).ToArray()); rows = now; if (money != purse) { purse = money; top.Invalidate(); }
        if (!force && k == sig) return; sig = k; laidW = -1; Lay(); page.Invalidate();
    }
    int Tall(string s, int wide) { string k = wide + "|" + s; int h; if (measured.TryGetValue(k, out h)) return h; if (measured.Count > 500) measured.Clear(); return measured[k] = TextRenderer.MeasureText(s, small, new Size(wide, 9999), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height; }
    float TextX(PadRow r) { return 12 * d + (r.Face2 != null ? 78 * d : r.Face != null || r.Hat != null ? 56 * d : 0); }
    int NoteW(PadRow r) { return (int)Math.Max(80 * d, page.ClientSize.Width - 24 * d - TextX(r) - 12 * d - (r.Button == null ? 0 : 118 * d)); }
    float High(PadRow r)
    {
        if (r.Head) return 36 * d; if (r.Art != null) return r.Tall * d; float h = 40 * d + (r.Note == "" ? 0 : Tall(r.Note, NoteW(r)) + 3 * d) + (r.Bar >= 0 ? 11 * d : 0); return Math.Max(h, (r.Button2 != null ? 80 : r.Face != null || r.Hat != null ? 64 : 42) * d);
    }
    // 每行多高只在内容或者窗口宽窄变了的时候算一遍，画和点都查表
    void Lay()
    {
        int w = page.ClientSize.Width; if (w == laidW && tops.Length == rows.Count) return; laidW = w; tops = new float[rows.Count]; highs = new float[rows.Count]; float y = 8 * d; for (int i = 0; i < rows.Count; i++) { tops[i] = y; highs[i] = High(rows[i]); y += highs[i] + 7 * d; }
        Size all = new Size(0, (int)(y + 8 * d)); if (page.AutoScrollMinSize != all) page.AutoScrollMinSize = all;
    }
    RectangleF RowBox(int i) { return new RectangleF(12 * d, tops[i] + page.AutoScrollPosition.Y, page.ClientSize.Width - 24 * d, highs[i]); }
    RectangleF Btn(int i, bool second) { RectangleF r = RowBox(i); bool two = rows[i].Button2 != null; float h = 32 * d, y = two ? r.Y + r.Height / 2 + (second ? 3 * d : -h - 3 * d) : r.Y + (r.Height - h) / 2; return new RectangleF(r.Right - 118 * d, y, 108 * d, h); }
    int Hit(Point p) { for (int i = 0; i < rows.Count && i < tops.Length; i++) { if (rows[i].Do != null && (rows[i].Art != null ? RowBox(i).Contains(p) : rows[i].Button != null && (rows[i].Can || rows[i].Nag) && Btn(i, false).Contains(p))) return i * 2; if (rows[i].Do2 != null && Btn(i, true).Contains(p)) return i * 2 + 1; } return -1; }
    void Over(int h) { if (h == over) return; foreach (int k in new[] { over, h }) if (k >= 0 && k / 2 < rows.Count) page.Invalidate(Rectangle.Round(RectangleF.Inflate(Btn(k / 2, k % 2 == 1), 3 * d, 3 * d))); over = h; page.Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; }
    public string Press(int i) { return i < 0 || i >= rows.Count ? null : Push1(rows[i].Do); }
    public string Press2(int i) { return i < 0 || i >= rows.Count ? null : Push1(rows[i].Do2); }
    string Push1(Func<string> go) { if (go == null) return null; string s = go(); if (IsDisposed) return s; said = s ?? "好了"; saidAt = DateTime.Now; over = -1; Load1(true); foot.Invalidate(); return s; }
    public string Overflow()   // 自测用：有没有哪行的按钮出了格、哪行叠到下一行
    {
        for (int i = 0; i < rows.Count; i++) { RectangleF r = RowBox(i); if (i + 1 < rows.Count && r.Bottom > RowBox(i + 1).Y) return Tabs[tab] + " 第" + i + "行压到下一行"; if (rows[i].Button != null && (!r.Contains(Btn(i, false)) || rows[i].Button2 != null && !r.Contains(Btn(i, true)))) return Tabs[tab] + "「" + rows[i].Title + "」的按钮出格"; }
        for (int i = 0; i < Tabs.Length; i++) if (!new RectangleF(0, 0, top.Width, top.Height).Contains(TabBox(i))) return "分类牌出格"; return null;
    }
    RectangleF TabBox(int i) { float w = (top.ClientSize.Width - 16 * d) / Tabs.Length; return new RectangleF(8 * d + i * w, 46 * d, w, 76 * d); }
    void Head(object o, PaintEventArgs e)
    {
        Graphics g = e.Graphics; Sign.Smooth(g); float w = top.ClientSize.Width; Sign.Fade(g, Sign.LeekLit, Sign.Leek, new RectangleF(0, 0, w, 44 * d)); Sign.Word(g, "动物园", 25 * d, Sign.Cream, 14 * d, 22 * d);
        int[] have = pet.Coffer; float x = w - 12 * d; for (int i = 3; i >= 0; i--) { string n = have[i] > 99999 ? have[i] / 10000 + "万" : have[i].ToString(); x -= g.MeasureString(n, big).Width; g.DrawString(n, big, Brushes.White, x, 12 * d); float cw = 25 * d; x -= cw; Sign.Pic(g, icons[i], new RectangleF(x, 9 * d, cw, cw)); x -= 9 * d; }
        Sign.Fade(g, Color.FromArgb(252, 246, 228), Color.FromArgb(226, 208, 172), new RectangleF(0, 44 * d, w, 80 * d));
        for (int i = 0; i < Tabs.Length; i++)
        {
            RectangleF b = TabBox(i); bool on = i == tab, hot = i == overTab; float cx = b.X + b.Width / 2; if (on) using (GraphicsPath p = new GraphicsPath()) { p.AddPolygon(new[] { new PointF(cx - 14 * d, 44 * d), new PointF(cx + 14 * d, 44 * d), new PointF(cx + 38 * d, 122 * d), new PointF(cx - 38 * d, 122 * d) }); using (LinearGradientBrush q = new LinearGradientBrush(new RectangleF(0, 43 * d, w, 82 * d), Color.FromArgb(235, 255, 252, 200), Color.FromArgb(60, 255, 236, 150), 90f)) g.FillPath(q, p); }
            float s = (on ? 48 : hot ? 45 : 39) * d; Sign.Pic(g, Faces.Get(Signs[i], (int)(48 * d)), new RectangleF(cx - s / 2, 96 * d - s, s, s)); Sign.Word(g, Tabs[i], (on ? 17 : 15) * d, on ? Sign.Red : hot ? Sign.Leek : Sign.Ink, cx, 109 * d, 1, b.Width - 4 * d);
        }
        Sign.Shelf(g, 0, 124 * d, w, d);
    }
    void Foot(object o, PaintEventArgs e) { Graphics g = e.Graphics; Sign.Smooth(g); Sign.Fade(g, Sign.Leek, Sign.Leek2, foot.ClientRectangle); Sign.Text(g, said != "" ? said : Tips[overTab >= 0 ? overTab : tab], small, said != "" ? Color.Gold : Color.FromArgb(214, 224, 206), new RectangleF(14 * d, 4 * d, foot.ClientSize.Width - 28 * d, foot.ClientSize.Height - 8 * d)); }
    void Draw(object o, PaintEventArgs e)
    {
        Graphics g = e.Graphics; Sign.Smooth(g); Rectangle clip = e.ClipRectangle; Color line = Color.FromArgb(222, 204, 168);
        for (int i = 0; i < rows.Count && i < tops.Length; i++)
        {
            PadRow r = rows[i]; RectangleF b = RowBox(i); if (b.Bottom < clip.Top) continue; if (b.Y > clip.Bottom) break;
            if (r.Head) { float w = Sign.Word(g, r.Title, 17 * d, Color.Transparent, b.X, -99); w = Math.Min(w + 26 * d, b.Width); RectangleF q = new RectangleF(b.X, b.Y + 6 * d, w, 25 * d); Sign.Fill(g, q, 5 * d, Sign.Leek); Sign.Word(g, r.Title, 17 * d, Sign.Cream, q.X + 13 * d, q.Y + 13 * d, 0, b.Width - 26 * d); using (System.Drawing.Pen p = new System.Drawing.Pen(line, 2 * d)) if (q.Right + 8 * d < b.Right) g.DrawLine(p, q.Right + 8 * d, q.Y + 13 * d, b.Right, q.Y + 13 * d); continue; }
            if (r.Art != null) { GraphicsState s = g.Save(); r.Art(g, b, d); g.Restore(s); continue; }
            Sign.Fill(g, new RectangleF(b.X, b.Y + 2 * d, b.Width, b.Height), 9 * d, Color.FromArgb(r.Dim ? 24 : 46, 92, 58, 22)); Sign.Fill(g, b, 9 * d, r.Dim ? Color.FromArgb(240, 230, 206) : Color.FromArgb(255, 252, 242), line, d);
            float x = b.X + TextX(r); if (r.Face != null) { Bitmap f = Faces.Get(r.Face, (int)(46 * d)), f2 = Faces.Get(r.Face2, (int)(46 * d)); float cy = b.Y + b.Height / 2; Sign.Pic(g, f, new RectangleF(b.X + 9 * d, cy - 23 * d, 46 * d, 46 * d)); if (f2 != null) Sign.Pic(g, f2, new RectangleF(b.X + 44 * d, cy - 17 * d, 40 * d, 40 * d), true); }
            if (r.Hat != null) { Sign.Pic(g, Faces.Get("说的道理", (int)(46 * d)), new RectangleF(b.X + 10 * d, b.Y + b.Height - 46 * d, 44 * d, 42 * d)); Bitmap me = Faces.Get("说的道理", (int)(46 * d)); if (me != null) { float kk = Math.Min(44 * d / me.Width, 42 * d / me.Height); Hat.Draw(g, r.Hat, me, new RectangleF(b.X + 32 * d - me.Width * kk / 2, b.Y + b.Height - 25 * d - me.Height * kk / 2, me.Width * kk, me.Height * kk)); } }
            float right = r.Button == null ? b.Right - 12 * d : b.Right - 126 * d, side = r.Right == "" ? 0 : Math.Min((right - x) * .62f, g.MeasureString(r.Right, small).Width); TextRenderer.DrawText(g, r.Title, mid, Rectangle.Round(new RectangleF(x, b.Y + 9 * d, right - x - side - 4 * d, 24 * d)), r.Dim ? Sign.Fog : Sign.Ink, TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding); if (side > 0) Sign.Text(g, r.Right, small, Sign.Crust2, new RectangleF(right - side, b.Y + 10 * d, side, 20 * d), 2);
            if (r.Note != "") TextRenderer.DrawText(g, r.Note, small, Rectangle.Round(new RectangleF(x - 2 * d, b.Y + 32 * d, NoteW(r), b.Height - 32 * d)), Color.FromArgb(104, 88, 70), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            if (r.Bar >= 0) { RectangleF q = new RectangleF(x, b.Bottom - 13 * d, right - x, 7 * d); Sign.Fill(g, q, 4 * d, Color.FromArgb(226, 212, 184)); float w = q.Width * (float)Math.Min(1, r.Bar); if (w > 7 * d) Sign.Fill(g, new RectangleF(q.X, q.Y, w, q.Height), 4 * d, r.Bar >= 1 ? Color.FromArgb(232, 160, 40) : Color.FromArgb(76, 166, 82)); }
            if (r.Button != null) { RectangleF q = Btn(i, false); bool can = r.Can && r.Do != null; if (r.Kind >= 0) { Sign.Key(g, q, "", mid, can, over == i * 2, d); Sign.Pic(g, icons[r.Kind], new RectangleF(q.X + 14 * d, q.Y + 4 * d, 21 * d, 21 * d)); Sign.Text(g, r.Button, mid, can ? Sign.Ink : Sign.Fog, new RectangleF(q.X + 38 * d, q.Y, q.Width - 46 * d, q.Height - 3 * d)); } else Sign.Key(g, q, r.Button, mid, can, over == i * 2, d); }
            if (r.Button2 != null) Sign.Key(g, Btn(i, true), r.Button2, mid, r.Do2 != null, over == i * 2 + 1, d);
        }
    }
    protected override void OnFormClosed(FormClosedEventArgs e) { tick.Dispose(); live.Dispose(); pet.Keeper.Close(); big.Dispose(); mid.Dispose(); small.Dispose(); base.OnFormClosed(e); }
}

partial class Pet
{
    Pad pad; public Pad Book1 { get { return pad; } }
    public void OpenPad(int tab) { if (pad != null && !pad.IsDisposed) { pad.Go(tab); pad.Activate(); return; } pad = new Pad(this, coinPics ?? (coinPics = new[] { Fit(wheel, 40), Fit(foodImg, 40), Fit(faceImg, 40), Fit(iceImg, 40) }), tab) { TopMost = set.Top }; pad.FormClosed += delegate { pad = null; }; pad.Show(); }
    static PadRow Head1(string s) { return new PadRow { Title = s, Head = true }; }
    // 每一页写什么
    public List<PadRow> PadRows(int tab)
    {
        List<PadRow> l = new List<PadRow>(); string today = Memo.Day(Today());
        if (tab == 0)
        {
            Quest[] open = quests.Open.OrderByDescending(q => q.Mine).ToArray(), owed = quests.Owed; if (open.Length > 0) l.Add(Head1("手上的活")); foreach (Quest q0 in open) { Quest q = q0; l.Add(new PadRow { Title = q.Mine ? "道理自己想要" : q.Who, Face = q.Who, Note = "「" + q.Say + "」\n" + q.Brief + "　谢礼 " + q.Pay + " 个" + Purse.Names[q.PayKind], Right = q.Have + " / " + q.Need, Bar = (double)q.Have / q.Need, Button = q.Mine ? null : "鸽了它", Do = q.Mine ? (Func<string>)null : () => { quests.Drop(q); quests.Save(); Past(q.Who, "托主人办事，主人没应"); return q.Who + "那边，寄了"; } }); }
            if (owed.Length > 0) l.Add(Head1("办成了，等它来谢")); foreach (Quest q in owed) l.Add(new PadRow { Title = q.Who, Face = q.Who, Note = q.Brief, Right = q.Pay + " 个" + Purse.Names[q.PayKind], Dim = true }); if (l.Count == 0) l.Add(new PadRow { Title = "现在没人派活", Face = Quests.Me, Note = "古神来串门的时候，有时会开口托你办点事。道理自己每天也有一样想要的", Dim = true });
            l.Add(new PadRow { Title = "一共办成 " + Lifetime("办成委托") + " 件，圆了道理 " + Lifetime("心愿成了") + " 回", Dim = true });
        }
        else if (tab == 1)
        {
            foreach (IGrouping<string, News> g in town.Log.AsEnumerable().Reverse().GroupBy(n => n.Day).Take(10)) { l.Add(Head1(g.Key == today ? "今天" : g.Key == Memo.Day(Today().AddDays(-1)) ? "昨天" : g.Key.Substring(5))); foreach (News n0 in g) { News n = n0; bool sue = CanJudge(n); l.Add(new PadRow { Title = n.A + " 和 " + n.B, Face = n.A, Face2 = n.B, Note = n.Text, Right = (n.Change > 0 ? "交情 +" : "交情 ") + n.Change + "，现在 " + TieOf(n.A, n.B), Button = sue ? n.A + "有理" : null, Button2 = sue ? n.B + "有理" : null, Do = sue ? () => Judge(n, true) : (Func<string>)null, Do2 = sue ? () => Judge(n, false) : (Func<string>)null }); } }
            if (l.Count == 0) l.Add(new PadRow { Title = "园里还没出过事", Face = Quests.Me, Note = "早中晚各出一件。写在「街坊事.txt」里，可以自己加", Dim = true });
        }
        else if (tab == 2)
        {
            Show1 r = Running(); if (r != null) { l.Add(Head1("正在演")); l.Add(new PadRow { Title = "《" + r.S.Name + "》", Face = r.Who[r.E.Lead], Note = string.Join("　", r.S.Cast.Select(c => r.Who[c[0]] + " 饰 " + c[0]).ToArray()) + (memo["剧里选了 " + r.S.Name] == null ? "" : "\n上回你选了：" + memo["剧里选了 " + r.S.Name]), Right = Today() < r.At ? "下一集 " + Clock(r.At, Today()) : "随时开演" }); }
            l.Add(Head1("片单")); foreach (Saga s in Sagas) { int n = Times(s); if (r != null && r.S == s) continue; string need = string.Join("，", s.Need.Where(k => Seen1(k[0]) < int.Parse(k[1])).Select(k => Asks(k[0]) + " " + Seen1(k[0]) + "/" + k[1]).ToArray()); l.Add(new PadRow { Title = "《" + s.Name + "》", Face = PosterOf(s), Note = need != "" ? "还差：" + need : n > 0 ? "看过 " + n + " 遍，重播会换一批演员" : "没播过", Dim = need != "", Button = r == null && need == "" ? "播这个" : null, Do = r != null || need != "" ? (Func<string>)null : () => StartSaga(s.Name) ? "开播，等演员上门" : "凑不齐演员" }); }
            l.Add(new PadRow { Title = "让 AI 编一出新的", Note = SagaSaid ?? (ai.Current.Ready ? "编完先验格式，存进「AI连续剧.txt」" : "没接 AI 也能自己写：改「连续剧.txt」就行"), Button = ai.Current.Ready ? "开编" : null, Can = Writing == null, Do = ai.Current.Ready ? () => WriteSaga(null) : (Func<string>)null });
            foreach (string b in SagaBad) l.Add(new PadRow { Title = "剧本写错了", Note = b, Dim = true });
        }
        else if (tab == 3)
        {
            l.AddRange(ShopRows());
        }
        else if (tab == Pad.Farm) return FarmRows(); else if (tab == Pad.Arena) return RingRows(); else return MedalRows();
        return l;
    }
    string PosterOf(Saga s) { string n = s.Cast.Select(c => c[1]).FirstOrDefault(x => table.Gods.Any(g => g.Name == x)); return n ?? new[] { "哇袄鹅窝", "战损的首里", "大炫蜂", "说的夜鹭", "说的基米", "花棉袄哇袄" }[(s.Name[0] + s.Name.Length) % 6]; }

    // 认证：四个一排的大红章，没到手的是灰的
    List<PadRow> MedalRows()
    {
        List<PadRow> l = new List<PadRow> { Head1("攒了 " + Badge.All.Count(b => HasMedal(b.Name)) + " / " + Badge.All.Length + " 个") }; var all = Badge.All.Select(b => new { b, has = HasMedal(b.Name), n = b.Need == 0 ? 0 : Has(b) }).OrderByDescending(x => x.has).ThenByDescending(x => x.b.Need == 0 ? 0 : (double)x.n / x.b.Need).ToArray();
        for (int i = 0; i < all.Length; i += 4) { var four = all.Skip(i).Take(4).Select(x => new Seal { Name = x.has || x.b.Need > 0 ? x.b.Name : "？？？", How = x.has || x.b.Need > 0 ? x.b.How : "撞上了才知道", Has = x.has, Part = x.has || x.b.Need == 0 ? -1 : Math.Min(1, (double)x.n / x.b.Need), Say = x.has ? memo["奖状 " + x.b.Name] : x.b.Need > 0 ? Math.Min(x.n, x.b.Need) + " / " + x.b.Need : "" }).ToArray(); l.Add(new PadRow { Title = string.Join("、", four.Select(x => x.Name).ToArray()), Tall = 118, Sig = string.Join("|", four.Select(x => x.Say).ToArray()), Art = (g, b, d) => Seals(g, b, d, four) }); }
        return l;
    }
    class Seal { public string Name, How, Say; public bool Has; public double Part; }
    static void Seals(Graphics g, RectangleF b, float d, Seal[] four)
    {
        float w = (b.Width - 3 * 8 * d) / 4; using (Font f = new Font("Microsoft YaHei UI", 11.5f * d, GraphicsUnit.Pixel)) using (Font f2 = new Font("Microsoft YaHei UI", 10.5f * d, GraphicsUnit.Pixel)) for (int i = 0; i < four.Length; i++)
        {
            Seal s = four[i]; RectangleF r = new RectangleF(b.X + i * (w + 8 * d), b.Y, w, b.Height); Sign.Fill(g, r, 9 * d, s.Has ? Color.FromArgb(255, 250, 232) : Color.FromArgb(236, 226, 202), Color.FromArgb(222, 204, 168), d); Color ink = s.Has ? Sign.Red : Color.FromArgb(168, 154, 130); GraphicsState k = g.Save(); g.TranslateTransform(r.X + r.Width / 2, r.Y + 30 * d); if (s.Has) g.RotateTransform((s.Name[0] % 7 - 3) * 1.6f);
            RectangleF q = new RectangleF(-r.Width / 2 + 9 * d, -17 * d, r.Width - 18 * d, 34 * d); using (GraphicsPath p = Sign.Round(q, 7 * d)) using (System.Drawing.Pen e = new System.Drawing.Pen(ink, 2.2f * d)) g.DrawPath(e, p); if (s.Has) using (GraphicsPath p = Sign.Round(RectangleF.Inflate(q, -3.5f * d, -3.5f * d), 5 * d)) using (System.Drawing.Pen e = new System.Drawing.Pen(Color.FromArgb(120, ink), d)) g.DrawPath(e, p);
            Sign.Word(g, s.Name, 17 * d, ink, 0, 0, 1, q.Width - 14 * d); g.Restore(k); TextRenderer.DrawText(g, s.How, f, Rectangle.Round(new RectangleF(r.X + 6 * d, r.Y + 54 * d, r.Width - 12 * d, 36 * d)), Color.FromArgb(104, 88, 70), TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            Sign.Text(g, s.Say, f2, Sign.Crust2, new RectangleF(r.X + 6 * d, r.Bottom - 25 * d, r.Width - 12 * d, 14 * d)); if (s.Part >= 0) { RectangleF t = new RectangleF(r.X + 12 * d, r.Bottom - 10 * d, r.Width - 24 * d, 4 * d); Sign.Fill(g, t, 2 * d, Color.FromArgb(214, 200, 172)); if (s.Part > .03) Sign.Fill(g, new RectangleF(t.X, t.Y, t.Width * (float)s.Part, t.Height), 2 * d, Color.FromArgb(76, 166, 82)); }
        }
    }

    // ---- 评理：闹翻的新闻，两天之内能判一回。说得服气就和好，不服就接着吵 ----
    public bool CanJudge(News n) { return n.Change < 0 && !n.Text.Contains("（评理") && (n.Day == Memo.Day(Today()) || n.Day == Memo.Day(Today().AddDays(-1))); }
    public string Judge(News n, bool first)
    {
        if (!CanJudge(n)) return "这事评过了"; string good = first ? n.A : n.B, bad = first ? n.B : n.A; bool fair = rnd.Next(100) < 62; town.Tell(n); n.Text += "（评理：" + good + "说的道理）"; Love(bad, -3); Love(good, 4); Between(n.A, n.B, fair ? 16 : -6, null); town.Save(); bonds.Save(); Past(bad, "跟人评理没评过"); diary.Add("评理", Now); memo.Save(); Hear("说的道理", "米浴说的道理", "对不对");
        return fair ? Any(rnd, bad + "倒着听了一遍，发现是自己没理。和好了", "道理一张嘴，俩人都忘了吵什么。交情回来了", good + "说的道理，" + bad + "给它调了个和声，散会") : Any(rnd, bad + "不服，说这理调的是牛魔", bad + "当场红温，一声哇袄，又吵起来了", good + "赢了理，输了朋友，" + bad + "要出一期瑞平");
    }
    // 放一声原声。正忙着就算了；后台解码，不堵
    public string Rang; public void Hear(params string[] names)
    {
        string[] have = names.Where(n => voice.FileOf(n) != null).ToArray(); if (have.Length == 0) return; string name = Rang = have[rnd.Next(have.Length)], file = voice.FileOf(name); if (Blind || set.Volume == 0 || HushNow || Leaving) return;
        System.Threading.Tasks.Task.Run(() => { Clip c = Decoder.Load(file); try { BeginInvoke((Action)(() => { if (c.Error != null || Leaving || HushNow) return; guestClip = c; talker = "动物园"; guestOut.Play(c.Pcm, set.Volume / 100.0); guestRest = Now + c.Seconds + 20; })); } catch (InvalidOperationException) { } });
    }
}
