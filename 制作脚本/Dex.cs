// 说的道理桌宠：古神图鉴。见过的有照片和交情，没见过的是剪影，来过一次、或者花抽奖攒的东西叫来一次才揭开
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Dex : Form
{
    class Cell { public string Name; public Bond Tie; public Bitmap Pic; public bool Met; public int[] Price; }
    readonly List<Cell> cells = new List<Cell>(); readonly Action<string> say; readonly string bag; readonly float d = Layered.dpi; readonly Panel page; readonly System.Windows.Forms.Timer paint = new System.Windows.Forms.Timer { Interval = 120 }; int over = -1, armed = -1; string told = ""; DateTime toldAt; readonly Bonds bonds; readonly Bitmap[] icons; readonly Func<int[]> purse; readonly Func<string, string> hire; readonly Panel till; int[] have; volatile bool closed; volatile int loaded;
    int CellW { get { return (int)(132 * d); } } int CellH { get { return (int)(168 * d); } } int Cols { get { return Math.Max(1, (page.ClientSize.Width - (int)(16 * d)) / CellW); } }
    public int Seen { get { return cells.Count(c => c.Met); } } public int Count { get { return cells.Count; } } public bool Ready { get { return loaded == cells.Count; } }
    class Board : Panel { public Board() { DoubleBuffered = true; ResizeRedraw = true; } }

    public Dex(IEnumerable<string> names, Bonds bonds, string bag, Action<string> say, Bitmap[] icons, Func<int[]> purse, Func<string, string> hire, Pet pet)
    {
        this.pet = pet; this.bonds = bonds; this.icons = icons; this.purse = purse; this.hire = hire; have = purse(); this.say = say; this.bag = bag; foreach (string n in names) { Bond b = bonds.Peek(n); cells.Add(new Cell { Name = n, Tie = b, Met = b.Saw || b.Met + b.Stole + b.Chased + b.Fed > 0, Price = n == "Puff脯蝠" ? null : Purse.Price(n) }); }
        cells = cells.OrderByDescending(c => c.Met).ThenByDescending(c => c.Tie.Love).ThenBy(c => c.Price == null ? 9999 : c.Price.Sum()).ToList();
        Text = "古神图鉴　见过 " + Seen + " / " + Count; Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.None; Font = new Font("Microsoft YaHei UI", 9.5f); BackColor = Color.White;
        ClientSize = new Size((int)(132 * 6 * d + 40 * d), (int)(640 * d)); MinimumSize = new Size((int)(560 * d), (int)(420 * d));
        page = new Board { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White }; Controls.Add(page);
        till = new Board { Dock = DockStyle.Top, Height = (int)(46 * d), BackColor = Color.FromArgb(250, 243, 226) }; till.Paint += Till; Controls.Add(till); MakeCard();
        if (bag != "") Controls.Add(new Label { Dock = DockStyle.Bottom, Text = "打工带回来的：" + bag, AutoSize = false, Height = (int)(44 * d), Padding = new Padding((int)(10 * d), (int)(4 * d), (int)(10 * d), 0), BackColor = Color.FromArgb(236, 242, 255) });
        page.Paint += Draw; page.Resize += delegate { Fit(); }; page.MouseMove += delegate(object o, MouseEventArgs e) { int i = Hit(e.Location); if (i == over) return; over = i; if (armed != i) armed = -1; page.Cursor = i >= 0 && (cells[i].Met || Enough(cells[i])) ? Cursors.Hand : Cursors.Default; page.Invalidate(); };
        page.MouseDown += delegate(object o, MouseEventArgs e) { int i = Hit(e.Location); Poke(i); }; page.MouseEnter += delegate { page.Focus(); };
        Fit(); paint.Tick += delegate { if (!Ready) page.Invalidate(); else { paint.Interval = 700; Check(); } }; paint.Start();
        Task.Run(() => { foreach (Cell c in cells) { if (closed) return; c.Pic = Photo(c, c.Met); loaded++; } });
    }
    bool Enough(Cell c) { return !c.Met && c.Price != null && !c.Price.Where((v, i) => v > have[i]).Any(); }
    // 第一下问一声，第二下才花
    public void Poke(int i)
    {
        if (i < 0) return; Cell c = cells[i]; if (c.Met) { bool same = picked == c; Pick(c); if (same || loud) say(c.Name); return; } if (c.Price == null) return; have = purse();
        if (!Enough(c)) { armed = -1; Tell("还差 " + Lack(c)); }
        else if (armed != i) { armed = i; Tell(""); }
        else { armed = -1; string no = hire(c.Name); Tell(no ?? c.Name + " 来了"); Check(); }
        page.Invalidate();
    }
    string Lack(Cell c) { return string.Join("，", c.Price.Select((v, k) => v > have[k] ? Purse.Names[k] + " " + (v - have[k]) : null).Where(x => x != null).ToArray()); }
    void Tell(string s) { told = s; toldAt = DateTime.Now; till.Invalidate(); }
    public string Told { get { return told; } } public int Find(string name) { return cells.FindIndex(c => c.Name == name); } public bool MetAt(int i) { return cells[i].Met; }
    // 开着图鉴的时候来了新的，当场揭开；攒的东西变了也跟着变
    void Check()
    {
        if (told != "" && (DateTime.Now - toldAt).TotalSeconds > 4) Tell(""); int[] now = purse(); if (!now.SequenceEqual(have)) { have = now; till.Invalidate(); page.Invalidate(); } card.Invalidate();
        foreach (Cell c in cells) if (!c.Met) { Bond b = bonds.Peek(c.Name); if (!b.Saw && b.Met + b.Stole + b.Chased + b.Fed == 0) continue; c.Tie = b; c.Met = true; Bitmap old = c.Pic; c.Pic = Photo(c, true); if (old != null) old.Dispose(); Text = "古神图鉴　见过 " + Seen + " / " + Count; page.Invalidate(); }
    }
    void Till(object o, PaintEventArgs e)
    {
        Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; float x = 14 * d, mid = till.Height / 2f;
        using (Font f = new Font("Microsoft YaHei UI", 15 * d, FontStyle.Bold, GraphicsUnit.Pixel)) using (Font s = new Font("Microsoft YaHei UI", 12.5f * d, GraphicsUnit.Pixel)) using (StringFormat c = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
        {
            for (int i = 0; i < 4; i++) { x += Icon1(g, i, x, mid, 28 * d) + 4 * d; string n = have[i].ToString(); g.DrawString(n, f, Brushes.Black, x, mid, c); x += g.MeasureString(n, f).Width + 12 * d; }
            using (StringFormat r = new StringFormat(c) { Alignment = StringAlignment.Far }) g.DrawString(told != "" ? told : "抽奖抽中就有。没见过的能叫来，见过的点它", s, told != "" ? Brushes.Firebrick : Brushes.DimGray, new RectangleF(x, 0, till.Width - x - 14 * d, till.Height), r);
        }
    }
    float Icon1(Graphics g, int i, float x, float mid, float box) { Bitmap b = icons[i]; float k = box / Math.Max(b.Width, b.Height); g.DrawImage(b, x, mid - b.Height * k / 2, b.Width * k, b.Height * k); return b.Width * k; }
    // 价钱：图标加数，一行排中间
    void Cost(Graphics g, Cell c, Font f, float left, float width, float mid)
    {
        List<int> k = Enumerable.Range(0, 4).Where(i => c.Price[i] > 0).ToList(); float box = 17 * d; Func<int, float> w = i => icons[i].Width * box / Math.Max(icons[i].Width, icons[i].Height) + g.MeasureString(c.Price[i].ToString(), f, PointF.Empty, StringFormat.GenericTypographic).Width + 2 * d;
        float gap = 7 * d, x = left + (width - k.Sum(w) - gap * (k.Count - 1)) / 2;
        foreach (int i in k) { float at = x + Icon1(g, i, x, mid, box) + 2 * d; string n = c.Price[i].ToString(); SizeF z = g.MeasureString(n, f, PointF.Empty, StringFormat.GenericTypographic); g.DrawString(n, f, have[i] >= c.Price[i] ? Brushes.SeaGreen : Brushes.Gray, at, mid - z.Height / 2, StringFormat.GenericTypographic); x += w(i) + gap; }
    }
    Bitmap Photo(Cell c, bool seen)
    {
        string f = Creature.PathOf(c.Name, ".pet"); if (!File.Exists(f)) return null;
        using (Animation a = new Animation(f))
        {
            a.Seek(0, 110); using (Bitmap b = a.Now.ToBitmap())
            {
                float k = 104 * d / Math.Max(b.Width, b.Height); int w = Math.Max(1, (int)(b.Width * k)), h = Math.Max(1, (int)(b.Height * k)); Bitmap o = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(o)) using (ImageAttributes m = new ImageAttributes())
                {
                    if (!seen) { ColorMatrix x = new ColorMatrix(); x.Matrix00 = x.Matrix11 = x.Matrix22 = 0; m.SetColorMatrix(x); }   // 只留轮廓，让人猜
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(b, new Rectangle(0, 0, w, h), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, m);
                }
                return o;
            }
        }
    }
    public void Roll(int y) { page.AutoScrollPosition = new Point(0, y); page.Invalidate(); }   // 测试用
    void Fit() { int rows = (cells.Count + Cols - 1) / Cols; page.AutoScrollMinSize = new Size(0, rows * CellH + (int)(20 * d)); page.Invalidate(); }
    Rectangle Place(int i) { int left = (page.ClientSize.Width - Cols * CellW) / 2; return new Rectangle(left + i % Cols * CellW, (int)(10 * d) + i / Cols * CellH + page.AutoScrollPosition.Y, CellW, CellH); }
    int Hit(Point p) { for (int i = 0; i < cells.Count; i++) if (Place(i).Contains(p)) return i; return -1; }

    void Draw(object o, PaintEventArgs e)
    {
        Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; using (Font name = new Font("Microsoft YaHei UI", 13.5f * d, FontStyle.Bold, GraphicsUnit.Pixel)) using (Font small = new Font("Microsoft YaHei UI", 11.5f * d, GraphicsUnit.Pixel)) using (StringFormat mid = new StringFormat { Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) using (Brush hot = new SolidBrush(Color.FromArgb(232, 240, 255)))
            for (int i = 0; i < cells.Count; i++)
            {
                Rectangle r = Place(i); if (!r.IntersectsWith(e.ClipRectangle)) continue; Cell c = cells[i]; if (c.Met && (i == over || c == picked)) g.FillRectangle(hot, r); if (pet.Resident == c.Name) g.DrawString("常住", small, Brushes.SeaGreen, r.X + 6 * d, r.Y + 4 * d); Bitmap b = c.Pic;
                if (i == armed) using (Brush y = new SolidBrush(Color.FromArgb(255, 240, 196))) g.FillRectangle(y, r); else if (i == over && Enough(c)) g.FillRectangle(hot, r);
                if (b != null) g.DrawImage(b, r.X + (r.Width - b.Width) / 2, r.Y + (int)(6 * d) + ((int)(104 * d) - b.Height) / 2, b.Width, b.Height);
                g.DrawString(c.Met ? c.Name : "？？？", name, c.Met ? Brushes.Black : Brushes.Gray, new RectangleF(r.X, r.Y + 113 * d, r.Width, 20 * d), mid);
                if (!c.Met)
                {
                    if (c.Price == null) { g.DrawString("等它自己来偷盒子", small, Brushes.Gray, new RectangleF(r.X, r.Y + 134 * d, r.Width, 17 * d), mid); continue; }
                    Cost(g, c, small, r.X, r.Width, r.Y + 141 * d); if (Enough(c)) g.DrawString(i == armed ? "再点一下就来" : "够了，点它", small, Brushes.SeaGreen, new RectangleF(r.X, r.Y + 150 * d, r.Width, 17 * d), mid); continue;
                }
                g.DrawString(Feeling(c.Tie.Love), small, c.Tie.Love <= -20 ? Brushes.Firebrick : c.Tie.Love >= 30 ? Brushes.DeepPink : Brushes.DimGray, new RectangleF(r.X, r.Y + 132 * d, r.Width, 17 * d), mid);
                g.DrawString("来过 " + c.Tie.Met + (c.Tie.Stole > 0 ? "　偷 " + c.Tie.Stole : c.Tie.Fed > 0 ? "　吃 " + c.Tie.Fed : ""), small, c.Tie.Stole > 0 ? Brushes.Firebrick : Brushes.DimGray, new RectangleF(r.X, r.Y + 148 * d, r.Width, 17 * d), mid);
            }
    }
    public static string Feeling(int love) { return (love >= 70 ? "铁哥们" : love >= 30 ? "挺熟" : love > -20 ? "一般" : love > -60 ? "有仇" : "死对头") + " " + love; }
    protected override void OnFormClosed(FormClosedEventArgs e) { closed = true; paint.Dispose(); base.OnFormClosed(e); }
}

// 点一只见过的：下面出来它的那一栏。交情多少、喜欢什么、送礼、请来、常住
partial class Dex
{
    Pet pet; Panel card; Cell picked; int cardOver = -1; bool loud = true; class Row { public string Text, Note; public int Kind, Cost; public bool Can; public Func<string> Do; }
    public string Picked { get { return picked == null ? null : picked.Name; } }
    void MakeCard()
    {
        card = new Board { Dock = DockStyle.Bottom, Height = (int)(136 * d), BackColor = Color.FromArgb(250, 243, 226), Visible = false }; Controls.Add(card); card.Paint += Card;
        card.MouseMove += delegate(object o, MouseEventArgs e) { int i = HitRow(e.Location); if (i == cardOver) return; cardOver = i; card.Cursor = i >= 0 && Rows()[i].Can ? Cursors.Hand : Cursors.Default; card.Invalidate(); };
        card.MouseLeave += delegate { cardOver = -1; card.Invalidate(); }; card.MouseDown += delegate(object o, MouseEventArgs e) { Press(HitRow(e.Location)); };
    }
    void Pick(Cell c)
    {
        picked = c; cardOver = -1; if (!card.Visible) card.Visible = true; card.Invalidate(); Rectangle r = Place(cells.IndexOf(c)); int y = -page.AutoScrollPosition.Y;   // 别被这一栏挡住
        if (r.Bottom > page.ClientSize.Height) page.AutoScrollPosition = new Point(0, y + r.Bottom - page.ClientSize.Height + (int)(6 * d)); page.Invalidate();
    }
    // 0 送礼 1 请来 2 常住
    public string Press(int i)
    {
        if (i < 0 || picked == null) return null; Row r = Rows()[i]; string no = r.Do(); Tell(no ?? (i == 0 ? picked.Name + " 收下了" : i == 1 ? picked.Name + " 来了" : pet.Resident == picked.Name ? picked.Name + " 住下了" : picked.Name + " 回去了")); picked.Tie = bonds.Peek(picked.Name); Check(); page.Invalidate(); card.Invalidate(); return no;
    }
    List<Row> Rows()
    {
        string n = picked.Name; int kind = Pet.Fav(n), gain = pet.GiftGain(n), ck, cp = pet.CallPrice(n, out ck), love = bonds.Peek(n).Love; bool home = pet.Resident == n, foe = love <= -20;
        return new List<Row> {
            new Row { Text = foe ? "赔礼" : "送礼", Kind = kind, Cost = Pet.GiftCost, Note = love >= 100 ? "到头了" : gain == 0 ? "明天再送" : "交情 +" + Math.Min(gain, 100 - love), Can = gain > 0 && love < 100 && have[kind] >= Pet.GiftCost, Do = () => pet.Send(n) },
            new Row { Text = "请它来", Kind = cp == 0 ? -1 : ck, Cost = cp, Note = n == "Puff脯蝠" ? "请不动" : home ? "就在家里" : cp == 0 ? "熟了，不要钱" : "", Can = n != "Puff脯蝠" && !home && have[ck] >= cp, Do = () => pet.CallOver(n) },
            new Row { Text = home ? "送它回去" : "请来常住", Kind = -1, Note = home ? "" : love >= Pet.Bro ? "帮你看盒子" : "交情 70 才肯", Can = home || love >= Pet.Bro && n != "Puff脯蝠", Do = () => pet.Stay(n) } };
    }
    Rectangle RowAt(int i) { int w = (int)(236 * d), h = (int)(36 * d); return new Rectangle(card.Width - w - (int)(14 * d), (int)((10 + i * 40) * d), w, h); }
    int HitRow(Point p) { for (int i = 0; i < 3; i++) if (RowAt(i).Contains(p)) return i; return -1; }
    void Card(object o, PaintEventArgs e)
    {
        if (picked == null) return; Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; Bond b = bonds.Peek(picked.Name); string temper = pet.TemperNamed(picked.Name); Bitmap pic = picked.Pic;
        if (pic != null) g.DrawImage(pic, 12 * d + (104 * d - pic.Width) / 2, 16 * d + (104 * d - pic.Height) / 2, pic.Width, pic.Height); float x = 128 * d, w = RowAt(0).X - x - 16 * d;
        using (Font big = new Font("Microsoft YaHei UI", 17 * d, FontStyle.Bold, GraphicsUnit.Pixel)) using (Font mid = new Font("Microsoft YaHei UI", 13.5f * d, GraphicsUnit.Pixel)) using (Font small = new Font("Microsoft YaHei UI", 12 * d, GraphicsUnit.Pixel)) using (StringFormat cut = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) using (StringFormat c = new StringFormat(cut) { LineAlignment = StringAlignment.Center }) using (Brush pink = new SolidBrush(Color.FromArgb(236, 40, 120)))
        {
            g.DrawString(picked.Name, big, Brushes.Black, new RectangleF(x, 9 * d, w, 25 * d), cut); g.DrawString(Feeling(b.Love), mid, b.Love <= -20 ? Brushes.Firebrick : b.Love >= 30 ? pink : Brushes.DimGray, new RectangleF(x, 35 * d, w, 20 * d), cut);
            RectangleF bar = new RectangleF(x + 2 * d, 60 * d, Math.Min(w, 300 * d), 8 * d); using (Brush bed = new SolidBrush(Color.FromArgb(226, 214, 188))) g.FillRectangle(bed, bar);
            float zero = bar.X + bar.Width / 2, len = bar.Width / 2 * b.Love / 100f; g.FillRectangle(b.Love < 0 ? Brushes.Firebrick : pink, len < 0 ? zero + len : zero, bar.Y, Math.Abs(len), bar.Height);
            foreach (int m in new[] { 0, Pet.Pally, Pet.Bro }) { float at = zero + bar.Width / 2 * m / 100f; g.FillRectangle(Brushes.DimGray, at - d / 2, bar.Y - 3 * d, Math.Max(1, d), bar.Height + 6 * d); if (m == Pet.Bro) g.DrawString("合体", small, b.Love >= m ? pink : Brushes.Gray, at - 13 * d, bar.Bottom + 3 * d); else if (m == Pet.Pally) g.DrawString("熟", small, b.Love >= m ? pink : Brushes.Gray, at - 7 * d, bar.Bottom + 3 * d); }
            bool puff = picked.Name == "Puff脯蝠"; g.DrawString(puff ? "只认盒子，偷的时候喂它" : temper + "，" + Pet.Taste(temper) + (b.Love >= Pet.Bro ? "。会" + Pet.ComboName(temper) : ""), small, Brushes.Black, new RectangleF(x, 89 * d, w, 18 * d), cut);
            g.DrawString(string.IsNullOrEmpty(b.Last) ? "来过 " + b.Met + " 次" : "上回" + b.Last, small, Brushes.DimGray, new RectangleF(x, 108 * d, w, 18 * d), cut);
            List<Row> rows = Rows(); for (int i = 0; i < 3; i++)
            {
                Row r = rows[i]; Rectangle q = RowAt(i); Color bg = !r.Can ? Color.FromArgb(240, 232, 214) : i == cardOver ? Color.FromArgb(255, 214, 92) : Color.FromArgb(255, 228, 140); using (Brush f = new SolidBrush(bg)) g.FillRectangle(f, q);
                Brush ink = r.Can ? Brushes.Black : Brushes.Gray; float cy = q.Y + q.Height / 2f; g.DrawString(r.Text, mid, ink, new RectangleF(q.X + 10 * d, q.Y, 74 * d, q.Height), c); float at = q.X + 82 * d;
                if (r.Kind >= 0) { at += Icon1(g, r.Kind, at, cy, 22 * d) + 3 * d; g.DrawString(r.Cost.ToString(), mid, have[r.Kind] >= r.Cost ? Brushes.SeaGreen : Brushes.Firebrick, new RectangleF(at, q.Y, 34 * d, q.Height), c); at += 32 * d; }
                if (r.Note != "") g.DrawString(r.Note, small, r.Can ? Brushes.DimGray : Brushes.Gray, new RectangleF(at, q.Y, q.Right - at, q.Height), c);
            }
        }
    }
}

partial class Pet
{
    public string TemperNamed(string who) { God g = table.Gods.FirstOrDefault(x => x.Name == who); return g == null ? "" : TemperOf(g); }
    Bitmap[] coinPics; Dex dex; public Dex Album { get { return dex; } } readonly Speaker dexOut = new Speaker();
    public void OpenDex()
    {
        if (dex != null && !dex.IsDisposed) dex.Close();   // 重开一次，刚见过的才会揭开
        string bag = string.Join("　", memo.With("带回来 ").Select(k => k.Key + (k.Value == "1" ? "" : "×" + k.Value)).ToArray());
        dex = new Dex(table.Gods.Select(g => g.Name).Concat(new[] { "Puff脯蝠" }).Distinct(), bonds, bag, n => { System.Threading.Tasks.Task<Clip> l = Creature.Line(n); if (l != null && l.Result.Error == null) dexOut.Play(l.Result.Pcm, set.Volume / 100.0); }, coinPics ?? (coinPics = new[] { Fit(wheel, 40), Fit(foodImg, 40), Fit(faceImg, 40), Fit(iceImg, 40) }), () => Coffer, Hire, this) { TopMost = set.Top }; dex.FormClosed += delegate { dexOut.Close(); }; dex.Show();
    }
}
