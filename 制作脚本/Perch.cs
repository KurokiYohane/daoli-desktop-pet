// 说的道理桌宠：坐到窗口上，窗口拖着走它跟着晃，窗口收起来它就掉下去；你走开了它出门打工
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

partial class Pet
{
    // ---- 坐窗口：拖到窗口上沿松手，或者扔过去正好落在上面 ----
    IntPtr perch; double perchDx, perchLook, hiddenAt = -1, swing, swingV, windV, swayYell = -99; int perchX; public bool Sit; List<KeyValuePair<IntPtr, Rectangle>> roofs = new List<KeyValuePair<IntPtr, Rectangle>>(); double roofAt = -9;
    public bool Perched { get { return perch != IntPtr.Zero; } } public double Swing { get { return swing; } }
    bool CanSit { get { return (Watch || Sit) && set.Sit; } }

    // 这个窗口的上沿坐不坐得下：头顶还有地方，脚下那一点没被别的窗口挡住
    bool Roof(KeyValuePair<IntPtr, Rectangle> k, List<KeyValuePair<IntPtr, Rectangle>> all)
    {
        Rectangle r = k.Value; if (fx < r.Left + 8 * dpi || fx > r.Right - 8 * dpi) return false;
        Rectangle a = Scr.WorkingArea; if (r.Top - baseH * .6 < a.Top || r.Top > a.Bottom - 60 * dpi) return false;
        Point p = new Point((int)fx, r.Top + (int)(4 * dpi)); foreach (KeyValuePair<IntPtr, Rectangle> x in all) if (x.Value.Contains(p)) return x.Key == k.Key;
        return false;
    }
    IntPtr PerchNear(double up = 46, double down = 34)
    {
        if (!CanSit) return IntPtr.Zero; List<KeyValuePair<IntPtr, Rectangle>> all = Wins.All();
        foreach (KeyValuePair<IntPtr, Rectangle> k in all) if (fy > k.Value.Top - up * dpi && fy < k.Value.Top + down * dpi && Roof(k, all)) return k.Key;
        return IntPtr.Zero;
    }
    void SitOn(IntPtr w, bool say)
    {
        Rectangle r = Wins.Frame(w); if (r.IsEmpty) return;
        perch = w; perchDx = fx - r.Left; perchX = r.Left; fy = r.Top + 3 * dpi; swing = swingV = windV = 0; hiddenAt = -1; perchLook = Now + .5; if (!say) return;
        Squash(.25); if (!voice.Busy) Mark("坐上窗口", true);
    }
    public void Put(double x, double y) { fx = x; fy = y; LeavePerch(); }   // 测试用
    public void HurryFuss() { fussAt = 0; }
    void LeavePerch() { perch = IntPtr.Zero; swing = swingV = 0; }

    void PerchStep(double t, double dt)
    {
        if (perch == IntPtr.Zero)
        {
            if (t > perchLook) { perchLook = t + 1; if (CanSit && Idle && !asleep && fy < Scr.WorkingArea.Bottom - 40 * dpi) { IntPtr w = PerchNear(6, 6); if (w != IntPtr.Zero) SitOn(w, false); } }   // 被追着跑了一圈回来，接着坐
            return;
        }
        if (dragging && down || Flying || Fleeing || Scared || Fetching || heist != 0 || homeward || Leaving) { LeavePerch(); return; }
        Rectangle r = Wins.Frame(perch); bool gone = r.IsEmpty || r.Top - baseH * .5 < Scr.WorkingArea.Top || r.Width < Half;
        if (!gone && t > perchLook)
        {
            perchLook = t + .4; List<KeyValuePair<IntPtr, Rectangle>> all = Wins.All(); Rectangle now = r; double keep = fx; fx = Clamp(r.Left + perchDx, r.Left + 9 * dpi, r.Right - 9 * dpi); bool seen = Roof(new KeyValuePair<IntPtr, Rectangle>(perch, now), all); fx = keep;
            if (seen) hiddenAt = -1; else if (hiddenAt < 0) hiddenAt = t; else if (t - hiddenAt > 1) gone = true;   // 被别的窗口盖住了
        }
        if (gone) { LeavePerch(); asleep = false; Launch((rnd.NextDouble() - .5) * 300 * dpi, 0); Mark("掉下窗口", true); return; }
        double v = (r.Left - perchX) / Math.Max(.005, dt); perchX = r.Left; windV += (v - windV) * Math.Min(1, dt * 12);
        fx = Clamp(r.Left + perchDx, r.Left + 9 * dpi, r.Right - 9 * dpi); fy = r.Top + 3 * dpi;
        double want = Clamp(-windV / dpi / 28, -48, 48); swingV += ((want - swing) * 90 - swingV * 7) * Math.Min(dt, .03); swing += swingV * Math.Min(dt, .03); if (Math.Abs(swing) < .4 && Math.Abs(swingV) < 3 && want == 0) swing = swingV = 0;
        if (Math.Abs(windV) > 900 * dpi && t - swayYell > 14 && !voice.Out.Playing) { swayYell = t; Mark("窗口晃", true); }
    }

    // 往下掉的时候落在窗口上沿：快的弹一下，慢的就坐下
    bool LandOnRoof(double from)
    {
        if (!CanSit || vy <= 0) return false; double t = Now; if (t - roofAt > .3) { roofAt = t; roofs = Wins.All(); }
        foreach (KeyValuePair<IntPtr, Rectangle> k in roofs)
        {
            double top = k.Value.Top; if (from > top + 3 * dpi || fy < top || !Roof(k, roofs)) continue;
            fy = top; if (vy > 700 * dpi) { Hit(vy, .35); vy *= -.4; vx *= .7; return true; }
            Flying = false; SitOn(k.Key, true); Remember(); return true;
        }
        return false;
    }

    // ---- 出门打工：你走开了它也出门，你回来它跟着回来，带点东西，说一句今天跟谁干了什么 ----
    int outPhase; double outX, outFrom, outAt, outWant = -1; int outDir; string outPal; public bool Out { get { return outPhase > 0; } } public int OutPhase { get { return outPhase; } }
    public readonly List<string> Jobs = new List<string>(); public string LastJob = "", LastGift = "";
    readonly List<Gift> gifts = new List<Gift>(); public Gift[] Gifts { get { return gifts.ToArray(); } }

    bool WantOut() { if (!set.Job || Working || Guarding || rnd.Next(100) >= 65) return false; outWant = Now + rnd.Next(5, 40); return true; }
    public void GoOut()
    {
        if (Out || Leaving) return; LeavePerch(); asleep = false; poses.Clear(); script.Clear(); Rectangle a = Scr.WorkingArea; outX = fx; outDir = fx > a.Left + a.Width / 2 ? 1 : -1; outPhase = 1; outFrom = Now; homeX = double.NaN; goal = null;
        God[] g = table.Gods.Where(x => bonds.Peek(x.Name).Met > 0).OrderByDescending(x => bonds.Peek(x.Name).Love + rnd.Next(60)).Take(8).ToArray(); if (g.Length == 0) g = table.Gods.ToArray(); outPal = g.Length == 0 ? "栗子" : g[rnd.Next(g.Length)].Name;
        Mark("出门打工", true);
    }
    public void ComeBack() { if (!Out || outPhase == 3) return; if (outPhase == 2) { Rectangle a = ScreenAt(new Point((int)outX, (int)fy - 5)).WorkingArea; fx = outDir > 0 ? a.Right + Half : a.Left - Half; drawn = null; Show(); cube.Show(); } outPhase = 3; }
    public void Hours(double sec) { outFrom -= sec; }   // 测试用

    // 返回 true：人不在，这一拍别的都不用管
    bool OutStep(double t, double dt)
    {
        if (outWant > 0) { if (!senses.Away && Watch) outWant = -1; else if (t > outWant && Idle && guest == null && !Working && !Guarding) { outWant = -1; GoOut(); } }
        if (outPhase == 0) return false;
        if (outPhase == 2)
        {
            AlarmStep(t); TagStep(t); if (t > outAt) { outAt = t + 1; if (Watch && senses.Look(t, table, Today()).Contains("你回来了")) { talkAt = t; ComeBack(); } if (t > diaryAt) { diaryAt = t + 30; diary.Save(); } }
            return outPhase == 2;
        }
        if (down) { if (dragging) { outPhase = 0; hop = 0; } return false; }   // 半路被你抓住，不去了
        double to = outPhase == 3 ? outX : outDir > 0 ? Scr.Bounds.Right + Half * 1.3 : Scr.Bounds.Left - Half * 1.3, step = (outPhase == 3 ? 900 : 480) * dpi * dt; hop = Math.Abs(Math.Sin(t * 11)) * baseH * .08;
        if (voice.Out.Playing && outPhase == 1 && t - outFrom < 1.2) return false;
        if (Math.Abs(to - fx) > step) { fx += Math.Sign(to - fx) * step; return false; }
        fx = to; hop = 0;
        if (outPhase == 1) { DropMate(); outPhase = 2; outAt = t; script.Clear(); bubble.Hide(); keys.Hide(); stage.Hide(); cube.Hide(); Hide(); return true; }
        outPhase = 0; Home(t); return false;
    }

    static string[] Tales() { string f = Path.Combine(Program.Dir, "打工见闻.txt"); try { return File.ReadAllLines(f).Select(s => s.Trim('\uFEFF', ' ')).Where(s => s != "" && s[0] != '#' && s.Contains("|")).ToArray(); } catch (IOException) { return new string[0]; } }
    void Home(double t)
    {
        if (t - outFrom < 90) { if (!Mark("白跑一趟", true)) bubble.Say("刚到门口你就回来了", t, 3, false); return; }
        string[] all = Tales(), fresh = all.Where(s => !Jobs.Contains(s)).ToArray(); if (fresh.Length == 0) { Jobs.Clear(); fresh = all; } if (fresh.Length == 0) fresh = new[] { "跟{古神}搬了一天砖 | 韭菜盒子" };
        string pick = fresh[rnd.Next(fresh.Length)]; Jobs.Add(pick); string[] p = pick.Split('|'); LastJob = p[0].Trim().Replace("{古神}", outPal); LastGift = p[1].Trim(); bonds.Get(outPal).Love = Math.Min(100, bonds.Get(outPal).Love + 3); bonds.Save(); lastGuest = outPal;
        if (!Mark("打工回来", true)) Tell(new Script { When = "打工回来", Raw = "打工回来", Says = new List<Seg> { new Seg { Say = "棍哥我们回来了，我们立功了" } } }, true);
        script.Enqueue(new Seg { Text = LastJob }); segDrop = Now + 20;
        bool coin = LastGift == "铜钱"; string pic = Creature.PathOf(LastGift, ".pet");
        if (coin || LastGift == "韭菜盒子" || !File.Exists(pic)) { if (foods.Count < 3) { NextIsCoin(coin); DropFood(); } }
        else
        {
            memo.Count("带回来 " + LastGift, 1); Bitmap b; using (Animation a = new Animation(pic)) { a.Seek(0, 90); using (Bitmap full = a.Now.ToBitmap()) b = Fit(full, 84); }
            Rectangle s = Scr.WorkingArea; double x = Clamp(fx + (fx > s.Left + s.Width / 2 ? -1 : 1) * (Half + b.Width * .8), s.Left + b.Width / 2, s.Right - b.Width / 2); Gift g = new Gift(b, x, fy - baseH, LastGift) { TopMost = set.Top };
            g.FormClosed += delegate { gifts.Remove(g); }; g.Taken1 = delegate { Feel(4, "收到" + g.Text); if (!voice.Busy) bubble.Say(g.Text + "归你了", Now, 2.5, false); }; gifts.Add(g); g.Show();
        }
        Feel(6, "打工回来");
    }
    void GiftStep(double t, double dt) { foreach (Gift g in gifts.ToArray()) { g.Fall(dt, t, ScreenAt(g.Center).WorkingArea.Bottom, 1500); if (g.RestTime(t) > 180) g.Close(); } }
}

// 打工带回来的小东西：掉在旁边，点一下收下，三分钟没人要就没了。收过什么图鉴里看得到
class Gift : Prop
{
    public Action Taken1 = delegate { };
    public Gift(Bitmap b, double x, double y, string name) : base(b, x, y, false) { Text = name; Cursor = Cursors.Hand; }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Taken1(); Close(); }
}
