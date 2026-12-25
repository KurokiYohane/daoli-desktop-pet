// 说的道理桌宠：来串门的古神。怎么来怎么走、性格、好感、来了做什么、和道理的对话、急眼了追着跑、偷韭菜盒子
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

// 古神记得和道理的交情，存在 古神关系.txt，可以自己改
class Bond { public bool Saw; public int Love, Met, Fed, Flung, Stole, Chased, Grudge, Favor; public string Last = "", Day = ""; }   // Grudge 没算的账　Favor 欠的人情　Last 上回的事　Saw 没进过门，但是来偷的时候照过面
class Bonds
{
    readonly string path; readonly Dictionary<string, Bond> all = new Dictionary<string, Bond>();
    public Bonds(string path)
    {
        this.path = path; Disk.Flush(); Disk.Mend(path); if (path == null || !File.Exists(path)) return;
        foreach (string s in File.ReadAllLines(path))
        {
            Match m = Regex.Match(s, @"^(.+?) = 好感 (-?\d+)，来过 (\d+)，被喂 (\d+)，被弹飞 (\d+)，偷过 (\d+)，追过 (\d+)(?:，要算的账 (\d+)，欠的人情 (\d+)(?<saw>，照过面)?(?:，上回 (\S+) (.+))?)?"); if (!m.Success) continue;
            Func<int, int> n = i => { int v; return int.TryParse(m.Groups[i].Value, out v) ? v : 0; };
            all[m.Groups[1].Value] = new Bond { Love = Math.Max(-100, Math.Min(100, n(2))), Met = n(3), Fed = n(4), Flung = n(5), Stole = n(6), Chased = n(7), Grudge = n(8), Favor = n(9), Day = m.Groups[10].Value, Last = m.Groups[11].Value, Saw = m.Groups["saw"].Success };
        }
    }
    public IEnumerable<KeyValuePair<string, Bond>> All { get { return all; } }
    public Bond Peek(string name) { Bond b; return all.TryGetValue(name, out b) ? b : new Bond(); }   // 只看，不往账本里添
    public Bond Get(string name) { Bond b; if (!all.TryGetValue(name, out b)) all[name] = b = new Bond(); return b; }
    public void Save()
    {
        if (path == null) return;
        try { Disk.Later(path, all.OrderByDescending(k => k.Value.Love).Select(k => k.Key + " = 好感 " + k.Value.Love + "，来过 " + k.Value.Met + "，被喂 " + k.Value.Fed + "，被弹飞 " + k.Value.Flung + "，偷过 " + k.Value.Stole + "，追过 " + k.Value.Chased + "，要算的账 " + k.Value.Grudge + "，欠的人情 " + k.Value.Favor + (k.Value.Saw ? "，照过面" : "") + (k.Value.Last == "" ? "" : "，上回 " + k.Value.Day + " " + k.Value.Last)).ToArray(), Encoding.UTF8); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

partial class Pet
{
    // visit：0 进来 1 等道理说完 2 报名字 3 道理回应 4 走 5 被弹飞 6 追着道理跑 7 跑掉 8 自己找事做 9 AI 编的对话
    Creature guest; God god; Task<Clip> greet; int visit, side, pokes, door, face; double visitAt, gx, gy, talkEnd, hopAt = -9, flyX, flyY, turnV, lean, guestNext, spotX, spotY; bool landed, hunter; string how, fate; readonly List<string> lately = new List<string>();
    public string Guest { get { return guest == null ? null : god.Name; } }
    public int Visit { get { return guest == null ? -1 : visit; } }
    public Creature GuestWindow { get { return guest; } }
    public string How { get { return how; } set { how = value; } }
    public string Fate { get { return fate; } set { fate = value; } }
    public string Doing { get { return doing; } }
    public Bonds bonds; Bond Tie { get { return bonds.Get(god.Name); } }
    void Fond(int d) { Love(god.Name, d); }

    // ---- 性格：反应表里写了就用写的，没写就按名字定一个，不会变 ----
    public static readonly string[] Tempers = { "粘人", "暴躁", "胆小", "贪吃", "神经", "稳重" };
    public static string TemperOf(God g)
    {
        if (g.Temper != null) return g.Temper;
        uint h = 17; foreach (char c in g.Name) h = h * 31 + c;
        return Tempers[(h >> 3) % Tempers.Length];
    }
    string Temper { get { return TemperOf(god); } }

    // ---- 怎么来、怎么走 ----
    public static string[] Doors(string way)
    {
        if (way == "走" || way == "爬") return new[] { way, way, "滚", "冲过头", "探头", "砸", "背后" };
        if (way == "冒") return new[] { "冒", "冒", "背后", "砸", "传送", "弹" };
        return new[] { way, way, "荡", "绕圈", "探头", "传送", "弹" };
    }
    double DoorTime(string k, double from, double to)
    {
        switch (k)
        {
            case "冒": return .6;
            case "飞": case "飘": return 1.7;
            case "滚": return Clamp(Math.Abs(from - to) / (700 * dpi), 1, 2.4);
            case "冲过头": return 1.9;
            case "探头": case "荡": return 2.6;
            case "砸": return 1;
            case "传送": return .7;
            case "绕圈": return 2.8;
            case "背后": return 1.7;
            case "弹": return 1.5;
            default: return Clamp(Math.Abs(from - to) / (560 * dpi), .9, 2.6);
        }
    }
    // 走到 q（0 = 屏幕外，1 = 站好了）时在哪、什么姿势。走的时候倒着放
    void Pass(string k, double q, double X, double Y, Rectangle a, ref double angle, ref double sx, ref double sy, ref double clip, ref int alpha)
    {
        double w = guest.W, h = guest.H, o = 1 - q, outX = door > 0 ? a.Right + w * .6 : a.Left - w * .6, soft = 1 - o * o; gx = X; gy = Y;
        switch (k)
        {
            case "冒": gy = a.Bottom + h * 1.05 * (1 - (visit == 0 ? Back(q) : 1 - o * o)); clip = a.Bottom; break;
            case "飘": gy = Mix(a.Top - 4, Y, soft); break;
            case "飞": gx = Mix(outX, X, soft); gy = Mix(a.Top + h * .4, Y, soft); break;
            case "游": gx = Mix(outX, X, soft); break;
            case "滚": gx = Mix(outX, X, soft); angle += (gx - X) / (Math.Min(w, h) / 2) * 57.3; break;
            case "冲过头":
                double past = Clamp(X - door * (Half * 2 + w * 1.6), a.Left + w / 2, a.Right - w / 2);
                gx = q < .5 ? Mix(outX, past, q / .5) : q < .68 ? past : Mix(past, X, (q - .68) / .32);
                angle += q < .5 ? -door * 14 : q < .68 ? door * 12 * Math.Sin((q - .5) / .18 * Math.PI) : 0; break;
            case "探头":
                double peek = door > 0 ? a.Right + w * .08 : a.Left - w * .08;
                gx = q < .15 ? Mix(outX, peek, q / .15) : q < .45 ? peek : q < .55 ? Mix(peek, outX, (q - .45) / .1) : q < .65 ? outX : Mix(outX, X, (q - .65) / .35);
                if (q > .15 && q < .45) angle += -door * 16 * Math.Sin((q - .15) / .3 * Math.PI * 2); break;
            case "砸":
                if (q < .5) gy = Mix(a.Top - 4, Y, q * q * 4);
                else
                {
                    double b = (q - .5) * 2, s = .42 * Math.Exp(-4 * b) * Math.Cos(b * 14); sy = 1 - s; sx = 1 + s * .7;
                    if (visit == 0 && !landed) { landed = true; Shake(); Squash(-.3); }
                }
                break;
            case "弹": gx = Mix(outX, X, q); gy = Y - Math.Abs(Math.Cos(q * Math.PI * 2.5)) * a.Height * .55 * o; angle += o * door * 200; break;   // 一路蹦进来，越蹦越低
            case "传送": sx = sy = Math.Max(.03, Back(q)); angle += 720 * o * o; alpha = (int)(255 * Math.Min(1, q * 2)); gy = Y - h * (1 - sy) / 2; break;
            case "荡":
                double top = a.Top - 60 * dpi, len = Math.Max(h * .5, Y - h / 2 - top), th = door * 1.25 * o * Math.Cos(q * Math.PI * 3);
                gx = X + Math.Sin(th) * len; gy = top + Math.Cos(th) * len + h / 2; angle += -th * 57.3; alpha = (int)(255 * Math.Min(1, q * 6)); break;
            case "绕圈":
                double f = o * Math.PI * 2.5; gx = fx + (X - fx) * Math.Cos(f) * (1 + 1.2 * o); gy = Y - Math.Sin(f) * baseH * (.6 + o * .5); alpha = (int)(255 * Math.Min(1, q * 5)); break;
            case "背后":
                double hide = fx + door * Half * .3;
                if (q < .55) { gx = hide; gy = Mix(a.Bottom + h, fy - baseH * .55, Math.Min(1, q / .25)); angle += q > .25 ? Math.Sin((q - .25) * 40) * 9 : 0; clip = a.Bottom; }
                else { double r = (q - .55) / .45; gx = Mix(hide, X, r); gy = Mix(fy - baseH * .55, Y, r * r) - Math.Sin(r * Math.PI) * h * .35; }
                break;
            default: gx = Mix(outX, X, q); break;   // 走 爬
        }
    }

    // name 为空 = 随便来一个最近没来过的；hunt = 一来就追
    public bool Summon(string name) { return Summon(name, false); }
    public bool Summon(string name, bool hunt)
    {
        if (Leaving || Busy || Scared || table.Gods.Count == 0) return false;
        God[] pool = table.Gods.Where(g => g.Name != Resident && (name == null ? !lately.Contains(g.Name) : g.Name == name)).ToArray(); if (pool.Length == 0) return false;
        god = pool[rnd.Next(pool.Length)]; Lately(god.Name);
        guest = new Creature(god.Name, Math.Min(baseH * 1.05 * god.Size, 620 * dpi), GuestClick, 0, set.Top); { string who = god.Name; guest.MouseMove += delegate { Stroke(who, Cursor.Position.X); }; } greet = Creature.Line(god.Name); lastGuest = god.Name; Company.Add(god.Name); guests++; Tie.Met++; diary.Add("见古神", Now); Counted("见:" + god.Name, 1);
        Rectangle a = Scr.WorkingArea; double r = a.Right - fx - Half, l = fx - Half - a.Left, need = guest.W + 20 * dpi;
        side = r > need && l > need ? rnd.Next(2) * 2 - 1 : r > l ? 1 : -1; door = side;
        string[] doors = Doors(god.Way); how = doors[rnd.Next(doors.Length)]; if (how == "背后") BringToFront();
        visit = 0; visitAt = Now; pokes = 0; gx = -99999; fate = null; hunter = hunt; landed = false; plan.Clear(); doing = null; skit = null; skitAsk = null; leftHow = null; guarded = null; covering = false; cause = null;
        BringPal(); return true;   // 有时候带一只熟人来
    }
    string leftHow;   // 怎么走的：古神走了 / 请走古神 / 弹飞古神；追完跑掉的已经记过「逃掉了」
    void Lately(string name) { lately.Remove(name); lately.Add(name); while (lately.Count > table.Gods.Count * 3 / 4) lately.RemoveAt(0); }   // 四分之三的都来过一轮才会重复

    public void GuestClick(MouseButtons b)
    {
        if (visit == 4 || visit == 5 || visit == 7) return;
        if (b == MouseButtons.Right) { if (visit == 6) homeward = true; Bye(); leftHow = "请走古神"; guestOut.Stop(); if (talk != null) talk.Hush(Now); return; }
        hopAt = Now;
        if (visit == 6) { Fling(); leftHow = null; homeward = true; Past(god.Name, "追道理没追上，被主人弹飞了"); Feel(5, "你帮忙赶走" + god.Name); if (!Mark("帮忙赶走", true)) Topic("高兴"); return; }   // 帮道理赶走了
        if (++pokes >= 4) { Fond(-8); Tie.Flung++; Tie.Grudge++; Past(god.Name, "被主人弹飞了"); Fling(); return; }
        if (visit == 3) SpeakAs(god.Name, greet);   // 道理正在回话：只再报一遍名字，别把「我喜欢你你喜欢我」和急眼跳过去
        else if (visit > 0 && visit < 4) { talkEnd = Now + SpeakAs(god.Name, greet) + .25; visit = 2; }   // 再报一遍名字
        else if (visit == 8) { doing = null; if (Temper == "暴躁" && pokes == 3 && !down) StartChase(true); else if (Temper == "胆小") side = -side; }
    }
    public void PokeGuest() { if (guest != null) GuestClick(MouseButtons.Left); }

    public string Doing6 { get { return visit + " " + (doing ?? "没事干") + "，在场 " + (Now - visitAt).ToString("0") + " 秒"; } }   // 自测用
    void Fling() { DropCarry(); covering = false; leftHow = "弹飞古神"; visit = 5; visitAt = Now; guestOut.Stop(); if (talk != null) talk.Hush(Now); door = gx > fx ? 1 : -1; flyX = door * 1500 * dpi; flyY = -1250 * dpi; turnV = door * 900; doing = null; }
    void Bye()
    {
        Rectangle a = Scr.WorkingArea; DropCarry(); covering = false; if (visit != 7) leftHow = "古神走了"; visit = 4; visitAt = Now; spotX = gx; spotY = gy; door = gx > a.Left + a.Width / 2 ? 1 : -1; doing = null; guest.Red = 0;
        string[] k = Doors(god.Way).Where(x => x != "冲过头" && x != "背后" && x != "砸").ToArray(); how = k[rnd.Next(k.Length)];
    }
    void EndVisit(double t)
    {
        DropCarry(); DropSnack(); covering = false; Regret(god.Name, fate); guest.Close(); guest = null; cause = null; Rest(rnd.Next(30, 60)); callAt = t + CallWait(); guestNext = t + 6; doing = null; if (talk != null && talker == god.Name) talk.Hush(t); bonds.Save();
        string e = leftHow; leftHow = null; if (e != null) Note(e);   // 被弹飞、被请走、自己走，道理说的不一样；不闲着也记进日记
    }

    // ---- 道理怎么回：一半喜欢（其中一半对方也喜欢），一半阴阳怪气（其中约四成急眼）。交情好坏会偏一点 ----
    public static string Roll(Func<double> r, int love, string temper)
    {
        double k = love / 100.0 * .15;
        if (r() < .5 + k) return r() < .5 + k ? "互相喜欢" : "喜欢";
        return r() < .4 - k + (temper == "暴躁" ? .1 : temper == "胆小" ? -.1 : 0) ? "急眼" : "阴阳";
    }
    void Respond(double t)
    {
        visit = 3; visitAt = t; if (!Idle || asleep) return;
        if (fate == null) fate = Decide();
        // 先看台词本：按旧账（偷过、喂过、弹飞过、头回来、带了谁）打招呼；没有合适的再照常回
        bool said = pal != null && palStep == 1 && Mark("结伴来了", true) || Mark("古神来了", true);
        if (fate == "喜欢" || fate == "互相喜欢") { Fond(fate == "喜欢" ? 4 : 8); if (!said) SayFile("我喜欢你"); Act("扭", true); return; }
        Fond(-5); Act(fate == "急眼" ? "变大" : rnd.Next(2) == 0 ? "墨镜" : "扭", true);   // 阴阳人的时候是得意，不是急
        if (said) return;
        if (god.Reply != null && rnd.Next(3) == 0 && voice.Matching(god.Reply).Length > 0) voice.SayTopic(god.Reply, 1); else Topic("阴阳怪气");   // 有时候学它说话
    }
    void SayFile(string name) { string f = voice.FileOf(name); if (f == null) return; Clip c = Decoder.Load(f); if (c.Error == null) voice.SayClip(c, 1); }

    void VisitStep(double t, double dt)
    {
        if (homeward) GoHome(t, dt);
        if (guest == null) return;
        Rectangle a = Scr.WorkingArea; string way = god.Way; double w = guest.W, h = guest.H, p = t - visitAt, angle = 0, lift = 0, sx = 1, sy = 1, clip = 1e6; int alpha = 255; bool ground = way == "走" || way == "爬" || way == "冒";
        double tx = Clamp(fx + side * (Half + w / 2 + 16 * dpi), a.Left + w / 2, Math.Max(a.Left + w / 2, a.Right - w / 2)), ty = ground ? a.Bottom : Clamp(fy - baseH * (way == "飞" ? .5 : .16), a.Top + h, a.Bottom);
        bool moving = visit == 0 || visit == 4 || visit == 6 || visit == 7 || visit == 8 && going; double v = Loud(), edge = door > 0 ? a.Right + w * .6 : a.Left - w * .6;
        face = visit == 4 ? door : gx < fx ? 1 : -1;

        if (visit == 0)
        {
            double q = p / DoorTime(how, edge, tx); Pass(how, Clamp(q, 0, 1), tx, ty, a, ref angle, ref sx, ref sy, ref clip, ref alpha);
            if (q >= 1) { visit = 1; visitAt = t; }
        }
        else if (visit == 4)
        {
            double q = 1 - p / DoorTime(how, edge, spotX); if (q <= 0) { EndVisit(t); return; }
            Pass(how, q, spotX, spotY, a, ref angle, ref sx, ref sy, ref clip, ref alpha);
        }
        else if (visit < 4 || visit == 9)
        {
            double k = Math.Min(1, dt * 6); if (!(down && dragging) || Math.Abs(fx - gx) > (Half + w) * 1.6) { gx += (tx - gx) * k; gy += (ty - gy) * k; }   // 道理被拖走它也跟着；靠过来就站住
            Talk(t, p);
        }
        else if (visit == 5)
        {
            flyY += 2600 * dpi * dt; gx += flyX * dt; gy += flyY * dt; angle = turnV * p; alpha = (int)(255 * Clamp((1.6 - p) / .5, 0, 1));
            if (p > 1.6) { EndVisit(t); return; }
        }
        else if (visit == 6) ChaseStep(t, dt, a);
        else if (visit == 7) { gx += door * 900 * dpi * Clamp((p - .35) * 3, 0, 1) * dt; face = door; if (gx < a.Left - w || gx > a.Right + w) { EndVisit(t); return; } }
        else if (visit == 8) PlanStep(t, dt, a, tx, ty, ref angle, ref lift, ref sx, ref sy, ref clip, ref alpha);
        if (guest == null) return;

        double s = moving ? 1 : .35, fast = visit == 6 ? 1.7 : 1;
        if (visit == 5 || doing == "瞌睡" || (visit == 0 || visit == 4) && (how == "滚" || how == "传送" || how == "弹" || how == "荡" || how == "砸")) s = 0;
        if (s > 0)
        {
            if (way == "走") { angle += Math.Sin(t * 9 * fast) * 4 * s; lift += Math.Abs(Math.Sin(t * 9 * fast)) * h * .06 * s; }
            else if (way == "爬") angle += Math.Sin(t * 17 * fast) * 3 * (moving ? 1 : .25);
            else if (way == "飞") { angle += Math.Sin(t * 5) * 5; lift += Math.Sin(t * 3.4) * h * .07; }
            else if (way == "游") { angle += Math.Sin(t * 4 * fast) * 6; lift += Math.Sin(t * 2.6) * h * .08; }
            else if (way == "飘") { angle += Math.Sin(t * 1.9 * fast) * 7; lift += Math.Sin(t * 1.4) * h * .06; }
            else angle += Math.Sin(t * 11) * 4 * v + (moving && visit != 0 && visit != 4 ? Math.Sin(t * 14) * 7 : 0);
        }
        double jump = t - hopAt; if (jump < .45) lift += Math.Sin(Math.PI * jump / .45) * h * .3;
        guest.Put(t, pushTo == null ? gx : fx + pushTo.Value * dpi, gy - lift, sx * (1 - .05 * v), sy * (1 + .1 * v), angle, god.Face != 0 && god.Face != face, 0, alpha, clip);
        if (talker == god.Name) talkTip = new Point((int)gx, (int)(gy - lift - h * (1 + .1 * v) - 2 * dpi));
    }

    // 站着说话的那几步
    void Talk(double t, double p)
    {
        if (visit == 1 && (!voice.Out.Playing || p > 4 || hunter)) { talkEnd = t + SpeakAs(god.Name, greet) + .25; visit = 2; visitAt = t; if (!hunter) AskSkit(); }
        else if (visit == 2 && t > talkEnd)
        {
            if (SayCause(t)) return;     // 说为什么来
            if (PalHello(t)) return;   // 带来的同伴也报个名字
            if (hunter) StartChase(false);
            else if (skitAsk != null || skit != null) { visit = 9; visitAt = t; }
            else if (fate != null && fate != Preset) { visit = 8; visitAt = t; }   // 已经聊过了
            else Respond(t);
            Preset = null;
        }
        else if (visit == 9) SkitStep(t);
        else if (visit == 3 && p > .5 && (!voice.Out.Playing || p > 7) && !(down && p < 8))
        {
            if (fate == "互相喜欢") { fate = "回过了"; hopAt = t; talkEnd = t + SayAs("我喜欢你 你喜欢我", "我喜欢你，你喜欢我", false) + .2; if (set.Drop) { string lover = god.Name; talkEnd += 1.4; After(talkEnd - t - 1.3, () => { if (guest == null || god.Name != lover) return; hopAt = Now; Give(gx, gy - guest.H, false, lover, () => Mark("古神送礼", false)); }); } visit = 2; visitAt = t; if (!asleep) Act("跳", true); }
            else if (fate == "急眼" && Idle) StartChase(true);
            else { visit = 8; visitAt = t; }
        }
    }
    public string Preset;   // 测试用：指定这次的走向

    // 往一个地方去，到了返回 true
    bool Go(double x, double y, double speed, double dt)
    {
        double dx = x - gx, dy = y - gy, d = Math.Sqrt(dx * dx + dy * dy), step = speed * dpi * dt; if (d <= Math.Max(step, 1)) { gx = x; gy = y; return true; }
        gx += dx / d * step; gy += dy / d * step; if (Math.Abs(dx) > 2) face = Math.Sign(dx);
        return false;
    }

    // ---- 聊完了自己找事做：按性格和交情挑一到三样 ----
    readonly Queue<string> plan = new Queue<string>(); string doing; double doAt, doX; bool going, didIt; public readonly List<string> Did = new List<string>(); public Queue<string> Plan { get { return plan; } }
    static readonly Dictionary<string, string> Likes = new Dictionary<string, string> {   // 性格 → 爱做的事，写得多的几率大
        { "粘人", "绕 跳舞 跟着鼠标 送礼 送礼 躲猫猫 跳舞" }, { "暴躁", "逛 撞一下 撞一下 捡吃的 跟着鼠标 逛" }, { "胆小", "躲猫猫 躲猫猫 瞌睡 逛 送礼" },
        { "贪吃", "捡吃的 躲猫猫 跳舞 瞌睡 逛" }, { "神经", "瞬移 瞬移 绕 跳舞 撞一下 躲猫猫" }, { "稳重", "瞌睡 逛 逛 跳舞 跳舞 送礼 跟着鼠标" } };
    Food Loose() { return foods.FirstOrDefault(f => f.Landed && !f.Held && !f.Taken && f != goal && f != loot); }
    double napSaid;
    double holdOn;
    void MakePlan()
    {
        List<string> can = Likes[Temper].Split(' ').ToList(), pick = new List<string>(); int love = Tie.Love;
        if (love > 30) can.AddRange(new[] { "送礼", "跳舞" }); if (love < -30) can.AddRange(new[] { "撞一下", "捡吃的" });
        if (love < -10 || !set.Drop) can.RemoveAll(x => x == "送礼"); if (Loose() == null) can.RemoveAll(x => x == "捡吃的");
        if (love >= 30) can = can.Select(x => x == "捡吃的" ? "递吃的" : x).ToList();   // 交情好的捡到了不自己吃，递给道理
        if (Mood < 40 && love > 0) can.RemoveAll(x => x == "撞一下");
        for (int n = 1 + rnd.Next(2); n > 0 && can.Count > 0; n--) { string k = can[rnd.Next(can.Count)]; pick.Add(k); can.RemoveAll(x => x == k); }
        if (pal != null && palStep == 1)   // 带了同伴：冤家一定吵一架，自己人多半叠个罗汉
        {
            string must = palLink == "冤家" ? "吵架" : rnd.Next(10) < 6 ? "叠罗汉" : "跳舞"; pick.Remove(must); pick.Insert(0, must);
        }
        string human = ForceHuman ?? Errand() ?? PickHuman(); if (human != null) pick.Remove(human); if (human != null) pick.Insert(pal != null && palStep == 1 ? 1 : 0, human);
        if (love >= Bro && !Perched && (memo["合体 " + god.Name] == null || rnd.Next(100) < 45)) pick.Insert(pal != null && palStep == 1 ? 1 : 0, "合体");
        string street = ForceHuman == null ? StreetErrand() : null; if (street != null) { if (street != "谢礼" && pick.Count > 1) pick.RemoveAt(pick.Count - 1); pick.Insert(street == "谢礼" ? 0 : pick.Count, street); }   // 谢礼先给，别的事玩完了再开口
        foreach (string k in pick) plan.Enqueue(k);
    }
    void Do(string what, double t) { if (what != "递吃的") DropCarry(); if (what != "掩护") covering = false; if (doing == "合体") EndMerge(false); DropShow(); doing = what; doAt = t; didIt = guarded1 = false; Did.Add(what); }

    void PlanStep(double t, double dt, Rectangle a, double tx, double ty, ref double angle, ref double lift, ref double sx, ref double sy, ref double clip, ref int alpha)
    {
        double w = guest.W, h = guest.H; Point c = Cursor.Position;
        Guard(t);   // 有小偷来：打掩护、去抓、或者躲
        if (doing == null)
        {
            going = false; if (visitAt >= 0) { visitAt = -1; if (plan.Count == 0) MakePlan(); else if (!plan.Any(Street.Contains)) { string more = StreetErrand(); if (more != null) plan.Enqueue(more); } holdOn = t + 20; }
            if (plan.Any(Street.Contains) && (down || asleep || Flying) && t < holdOn) { asleep = false; return; }   // 有正事要说：叫醒道理，被你拿在手里就等一会儿，不扭头就走
            if (plan.Count == 0 || down || asleep || Flying) { Bye(); return; }
            Do(plan.Dequeue(), t); doX = Clamp(gx + (rnd.Next(2) * 2 - 1) * rnd.Next(250, 800) * dpi, a.Left + w / 2, a.Right - w / 2);
            if (doing == "跳舞" && Idle) { Topic("高兴"); Act("扭", true); Fond(2); } else if (doing == "瞌睡" && t > napSaid) { napSaid = t + 1200; Utter("Zzz…", null, 3, false); }   // 打瞌睡看样子就懂，二十分钟最多写一次
            else if ((doing == "逛" || doing == "跟着鼠标" || doing == "绕") && rnd.Next(5) < 2 && !voice.Out.Playing) { string f = voice.Chant(); if (f != null) SayAs(Path.GetFileNameWithoutExtension(f), Voice.Words(f), false); }   // 自言自语几句古神语
        }
        if (Temper == "胆小" && Tie.Love < 15 && doing != "合体" && doing != "躲猫猫" && doing != "躲开" && Math.Abs(c.X - gx) < w * .8 && Math.Abs(c.Y - (gy - h / 2)) < h * .8) { hopAt = t; side = gx < fx ? 1 : -1; Do("躲开", t); }   // 鼠标靠近就躲到道理另一边
        double p = t - doAt; bool over = false;
        if (doing == "跳舞" || doing == "绕" || doing == "瞌睡" || doing == "送礼" || doing == "撞一下" || doing == "瞬移" || doing == "叠罗汉" || doing == "吵架") gy += (ty - gy) * Math.Min(1, dt * 5);   // 这几样不管高低：跟着鼠标飞上去的，回到平时的高度再做
        switch (doing)
        {
            case "叠罗汉": over = StackStep(t, p, ref sy); break;
            case "吵架": over = QuarrelStep(t, p); break;
            case "抓贼": over = CatchStep(t, p, dt, ref angle); break;
            case "掩护": over = CoverStep(t, p, dt, ref angle, ref lift); break;
            case "合体": over = ComboStep(t, p, dt, tx, ty, ref angle, ref lift, ref sx, ref sy, ref alpha); break;
            case "递吃的": over = HandStep(t, p, dt, ty); break;
            case "逛":
                if (!didIt) { going = !Go(doX, ty, 330, dt) && p < 6; if (!going) { didIt = true; doAt = t; } }
                else { face = (int)(p * 2) % 2 == 0 ? 1 : -1; over = p > 1.4; }
                break;
            case "躲开": going = !Go(tx, ty, 900, dt); over = !going || p > 2; break;
            case "跳舞":
                gx += (tx - gx) * Math.Min(1, dt * 5); lift += Math.Abs(Math.Sin(t * 7)) * h * .16; angle += Math.Sin(t * 7) * 13; face = (int)(p / .9) % 2 == 0 ? 1 : -1;
                if (p > 1.9 && !didIt) { didIt = true; if (Idle) Act("跳", true); }
                over = p > 3.6; break;
            case "绕":
                double f0 = p / 3.6 * Math.PI * 4, r0 = Half + w * .6; gx = fx + side * Math.Cos(f0) * r0; lift += Math.Max(0, Math.Sin(f0)) * baseH * .5 + Math.Max(0, -Math.Sin(f0)) * baseH * .15;
                face = Math.Sin(f0) * side > 0 ? -1 : 1; going = true; over = p > 3.6; break;
            case "瞌睡": angle += 9 * Math.Sin(t * 1.1) + 7; sy = 1 - .05 * Math.Sin(t * 2.2); over = p > 5; if (over) hopAt = t; break;
            case "跟着鼠标":
                bool air = god.Way == "飞" || god.Way == "飘" || god.Way == "游"; going = !Go(Clamp(c.X, a.Left + w / 2, a.Right - w / 2), air ? Clamp(c.Y + h * 1.1, a.Top + h, a.Bottom) : ty, 420, dt);
                if (!going && !didIt) { didIt = true; hopAt = t; }
                over = p > 4.5; break;
            case "瞬移":
                double b = p % 1.1;
                if (b < .16) { sx = sy = Math.Max(.03, 1 - b / .16); alpha = (int)(255 * sx); didIt = false; }
                else { if (!didIt) { didIt = true; gx = Clamp(fx + (rnd.NextDouble() * 2 - 1) * 900 * dpi, a.Left + w / 2, a.Right - w / 2); } sx = sy = Math.Min(1, (b - .16) / .16 + .03); }
                over = p > 3.25; break;
            case "躲猫猫":
                if (p < .4) { gy = a.Bottom + h * 1.05 * (p / .4); clip = a.Bottom; }
                else if (p < 1.9)
                {
                    gy = a.Bottom + h * 2; clip = a.Bottom; if (didIt) break;
                    didIt = true; if (Idle && !voice.Out.Playing) Topic("疑惑");
                    double nx = fx - side * (Half + w / 2 + 16 * dpi); if (nx >= a.Left + w / 2 && nx <= a.Right - w / 2) side = -side;   // 换到另一边冒出来
                }
                else
                {
                    double q = Math.Min(1, (p - 1.9) / .35); gx = tx; gy = Mix(a.Bottom, ty, q) + h * 1.05 * (1 - Back(q)); clip = q < 1 ? a.Bottom : 1e6;
                    if (q >= 1 && didIt) { didIt = false; if (Idle) { Act("跳", true); Squash(.3); } }
                    over = p > 3;
                }
                break;
            case "撞一下":   // 助跑，把道理撞一个趔趄
                if (didIt) { gx += (tx - gx) * Math.Min(1, dt * 5); over = p > 1; }
                else if (p < .5) { gx += side * 200 * dpi * dt; angle += side * 10; }
                else if (Math.Abs(gx - fx) > Half * .8 + w * .3 && p < 3) { going = true; gx += Math.Sign(fx - gx) * 1300 * dpi * dt; angle += Math.Sign(fx - gx) * 14; }
                else { going = false; didIt = true; doAt = hopAt = t; if (Idle) { Squash(.4); voice.Say("撞", 0); Act("抖", true); Feel(-1, "被" + god.Name + "撞了"); } }
                break;
            case "送礼":
                if (p > .7 && !didIt)
                {
                    didIt = true; hopAt = t; Fond(6); Give(gx, gy - h, false, god.Name, () => Mark("古神送礼", false));
                }
                over = p > 2.6; break;
            case "送铜钱":
                if (p > .7 && !didIt)
                {
                    didIt = true; hopAt = t; memo.Mark("送铜钱 " + god.Name, Today()); Past(god.Name, "送了道理一个铜钱韭菜盒子"); Give(gx, gy - h, true, god.Name, () => Mark("古神送礼", false)); Company.Add("送铜钱");
                }
                over = p > 2.6; break;
            case "捡吃的":
                if (didIt) { sy = 1 - .1 * Math.Abs(Math.Sin(t * 14)); over = p > 1.4; break; }
                if (GuardFood()) { over = true; break; }
                Food f = Loose(); if (f == null || p > 9) { over = true; break; }
                bool low = god.Way == "走" || god.Way == "爬" || god.Way == "冒";   // 飞的要落到盒子那儿才吃得到
                going = !Go(f.X, low ? ty : f.Y + f.Height / 2.0, 380, dt); if (!going) { didIt = true; doAt = t; f.Close(); Tie.Stole++; Fond(-4); Stolen(god.Name); }
                break;
            default: over = HumanStep(doing, t, p, dt, tx, ty, ref lift, ref angle, ref sy); if (over) DropSnack(); break;
        }
        if (over) { doing = null; going = false; }
    }

    // ---- 喂古神：把韭菜盒子拖到它身上，串门的、追人的、来偷的都行（不抽奖）。一半会道谢，道谢的里头两成回赠一个铜钱 ----
    public int? ForceThanks;   // 测试用：0 不谢 1 口头谢 2 回赠
    public static int Thank(Func<double> r) { return r() < .5 ? r() < .2 ? 2 : 1 : 0; }
    static readonly string[][] Thanks = { new[] { "啊好吃", "啊，好吃！谢了兄弟" }, new[] { "贼几把好吃老好吃了", "老好吃了！谢谢款待" }, new[] { "aiyao舒服", "哎哟舒服，谢谢啊" }, new[] { "好的", "好的，谢谢" } };
    bool FeedGuest(Food f)
    {
        if (FeedMate(f)) return true; if (FeedPal(f)) return true;   // 喂到了带来的同伴
        bool visitor = guest != null && visit != 5 && visit != 7 && guest.Bounds.Contains(f.Center), robber = !visitor && bat != null && batPhase < 3 && bat.Bounds.Contains(f.Center); if (!visitor && !robber) return false;
        bool coin = f.Special; string name = visitor ? god.Name : bat.Text; Bond b = bonds.Get(name); b.Fed++; b.Favor++; b.Grudge = 0; Past(name, "吃了主人给的盒子"); Love(name, coin ? 35 : 15); f.Close();
        int thank = ForceThanks ?? Thank(rnd.NextDouble); double t = Now, sec = 1; Point from = visitor ? new Point((int)gx, (int)(gy - guest.H)) : new Point((int)bx, (int)(by - bat.H / 2));
        if (thank > 0) { string[] w = Thanks[rnd.Next(Thanks.Length)]; sec = SayAs(w[0], w[1], false, name); } else if (visitor) sec = SpeakAs(name, greet);
        if (robber) { Thankful.Add(name); Food mine = loot; if (batPhase == 1) Free1(); loot = null; if (batPhase < 2) { batPhase = 2; batAt = t; } if (mine != null && !mine.IsDisposed) stealAt = t + rnd.Next(40, 90); }   // 吃了你的就不偷了，这次开着期间都不会再来偷
        else if (visit == 6) { visit = 8; visitAt = -1; doing = null; plan.Clear(); plan.Enqueue(coin ? "瞌睡" : "跳舞"); guest.Red = 0; homeward = true; if (!coin) Topic("高兴"); }
        else if (visit == 8) { if (coin) { plan.Clear(); Do("瞌睡", t); } }   // 吃撑了睡一觉，让道理好好吃醋
        else if (visit != 8) { if (visit == 4 || visit == 0) { gx = Clamp(gx, Scr.WorkingArea.Left - guest.W, Scr.WorkingArea.Right + guest.W); } skit = null; skitAsk = null; if (fate == null || fate == "急眼" || fate == "阴阳") fate = "喜欢"; visit = 2; visitAt = t; talkEnd = t + sec + .2; if (coin) { plan.Clear(); plan.Enqueue("瞌睡"); } }
        hopAt = t; if (!coin && visitor) After(sec + .4, () => Mark("喂古神", false)); else diary.Add("喂古神", t); Counted("喂:" + name, 1);
        if (coin) After(sec + .1, () => { Feel(-8, "铜钱给了" + name); if (down || Flying || Sulking) return; voice.Stop(); Topic("阴阳怪气"); bubble.Say("铜钱的给" + name + "，我呢？", Now, 3.5, true); Act("抖", true); });   // 吃醋
        if (thank == 2) After(sec + (coin ? 3.2 : .3), () => Repay(from, name));
        bonds.Save(); return true;
    }
    public readonly HashSet<string> Thankful = new HashSet<string>();
    void Repay(Point from, string who) { bonds.Get(who).Favor = 0; Past(who, "拿铜钱还了礼"); Rectangle a = Scr.WorkingArea; Give(Clamp(from.X, a.Left + 60 * dpi, a.Right - 60 * dpi), Clamp(from.Y, a.Top + 60 * dpi, a.Bottom - 100 * dpi), true, who, () => Act("跳", true)); }   // 回赠的铜钱直接扔给道理
    readonly List<KeyValuePair<double, Action>> later = new List<KeyValuePair<double, Action>>();
    void After(double sec, Action what) { later.Add(new KeyValuePair<double, Action>(Now + sec, what)); }
    void LaterStep(double t) { foreach (KeyValuePair<double, Action> k in later.ToArray()) if (t >= k.Key) { later.Remove(k); k.Value(); } }

    // ---- 急眼了：追三秒左右。道理贴着地跑，古神隔一个身位在后面撵；到了屏幕边，道理从它头上跳过去往回跑，它刹不住车再掉头 ----
    double chaseEnd, bumpAt, screamAt, scareX, scareY, blinkAt, runV, gv, leapAt, leapBase, leapTop; int runDir; bool homeward; public int Bumps; public bool Scared { get { return guest != null && visit == 6 || homeward; } }
    public int Leaps; public double Gap { get { return guest == null ? 1e9 : Math.Max(Math.Abs(fx - gx) - Half - guest.W / 2, Math.Max(fy - baseH - gy, gy - guest.H - fy)); } }   // 两边身子之间空多少，负的是贴上了
    public void StartChase(bool said)
    {
        double t = Now; if (down || Leaving) { Bye(); return; }
        DropCarry(); covering = false; visit = 6; visitAt = t; doing = null; homeX = double.NaN; goal = null; if (performing) band.Stop(); performing = false; willDo = null; asleep = false;
        if (!homeward) { scareX = fx; scareY = fy; } homeward = false; Bumps = Leaps = 0;
        chaseEnd = t + (Temper == "暴躁" ? 3.3 : Temper == "胆小" ? 2.6 : 3); runDir = fx >= gx ? 1 : -1; runV = gv = 0; leapAt = -1; bumpAt = Temper == "暴躁" ? t + 1.5 : 1e18; blinkAt = Temper == "神经" ? t + 1.3 : 1e18; screamAt = t + .5;
        guest.Red = 1; Tie.Chased++; Tie.Grudge = 0; chaseRest = t + 900; Past(god.Name, "追着道理跑了一圈"); Fond(-6); hopAt = t; Company.Add("追道理");
        voice.Stop(); if (said) SayAs("那你阴阳怪气那没办法", "你阴阳怪气是吧", true); Squash(-.35);
    }
    void ChaseStep(double t, double dt, Rectangle a)
    {
        double w = guest.W, h = guest.H, half = Half, reach = half + w / 2, gap = reach + baseH * .5, speed = 900 * dpi, l = a.Left + half, r = Math.Max(a.Left + half, a.Right - half); string how = Temper;
        double ground = god.Way == "飞" || god.Way == "飘" || god.Way == "游" ? a.Bottom - baseH * .12 : a.Bottom; face = gv == 0 ? (fx > gx ? 1 : -1) : Math.Sign(gv);
        if (t < visitAt + .4) { gy = Mix(gy, ground, Math.Min(1, dt * 8)); return; }   // 先愣一下，古神跳起来发火

        if (!down && !Flying)
        {
            if (leapAt < 0)
            {
                if (fy < a.Bottom) fy = Math.Min(a.Bottom, fy + 1500 * dpi * dt);
                bool wall = runDir > 0 ? fx > r - baseH * .25 : fx < l + baseH * .25, front = (gx - fx) * runDir > 0 && Math.Abs(gx - fx) < reach + baseH * .45;
                if ((wall || front) && t > chaseEnd - .45) chaseEnd = t - 1;   // 快到点了就不再跳一个来回
                else if (wall || front)
                {
                    if (wall) runDir = -runDir;
                    if ((gx - fx) * runDir > 0) { leapAt = t; leapBase = fy; leapTop = Math.Min(h * 1.1 + baseH * .3, a.Height - baseH * 1.05); Leaps++; Squash(-.4); }   // 前头挡着它，从头上过去
                }
            }
            runV += (runDir * speed * (leapAt < 0 ? 1 : 1.25) - runV) * Math.Min(1, dt * (leapAt < 0 ? 9 : 25)); fx = Clamp(fx + runV * dt, l, r);
            if (leapAt >= 0)
            {
                double q = (t - leapAt) / .72; fy = Mix(leapBase, a.Bottom, Clamp(q, 0, 1)) - leapTop * Math.Pow(Math.Sin(Math.PI * Clamp(q, 0, 1)), .55); hop = 0;
                if (q >= 1) { leapAt = -1; fy = a.Bottom; Squash(.3); }
            }
            else hop = Math.Abs(Math.Sin(t * 15)) * baseH * .09;
            if (!voice.Out.Playing && t > screamAt) { screamAt = t + .5; Topic("求饶"); }
        }

        if (t > blinkAt)   // 神经的会一下闪到前头堵它
        {
            double x = fx + runDir * baseH * 2.6; blinkAt = 1e18; if (leapAt < 0 && x > a.Left + w / 2 && x < a.Right - w / 2) { gx = x; gv = 0; hopAt = t; }
        }
        double back = (fx - gx) * runDir > 0 ? runDir : Math.Sign(fx - gx), off = Math.Abs(fx - gx), top = (how == "胆小" ? 780 : how == "暴躁" ? 1080 : 960) * dpi;
        if (t > bumpAt && bumpAt > 0 && (leapAt >= 0 || off > gap * 1.5) && t - bumpAt < .1) bumpAt = t;   // 够不着就等一等再扑
        bool lunge = t > bumpAt && t < bumpAt + .3 && leapAt < 0 && !down && !Flying;   // 暴躁的扑一下，扑到了把道理顶出去
        double want = lunge ? back * 1700 * dpi : Clamp((off - gap) * 5, -top * .5, top) * back + (off < gap * 1.4 && leapAt < 0 && !down ? runV * .9 : 0); want = Clamp(want, -(lunge ? 1700 : 1080) * dpi, (lunge ? 1700 : 1080) * dpi);
        gv += (want - gv) * Math.Min(1, dt * (lunge ? 14 : 6)); gx = Clamp(gx + gv * dt, a.Left + w / 2, Math.Max(a.Left + w / 2, a.Right - w / 2)); gy = Mix(gy, ground, Math.Min(1, dt * 8));
        if (lunge && off < reach * .95) { bumpAt = 1e18; Bumps++; if (rnd.Next(5) < 2) Act("护盾", true); Squash(.45); hopAt = t; voice.Say("撞", 0); screamAt = t + .4; runV = runDir * speed * 2.2; gv = -back * 250 * dpi; }
        else if (t > bumpAt + .3) bumpAt = 1e18;
        if (t > chaseEnd && leapAt < 0) { visit = 7; visitAt = t; leftHow = null; hopAt = t; door = gx > fx ? 1 : -1; guest.Red = 0; homeward = true; Mark("逃掉了", false); }   // 不追了，背对着道理走
    }
    bool Rush(double x, double y, double speed, double dt)
    {
        double dx = x - fx, dy = y - fy, d = Math.Sqrt(dx * dx + dy * dy), step = speed * dpi * dt; if (d <= Math.Max(step, 1)) { fx = x; fy = y; return true; }
        fx += dx / d * step; fy += dy / d * step; return false;
    }
    void GoHome(double t, double dt)   // 跑回原来的地方
    {
        if (guest != null && visit == 6) return;
        if (down || Flying) { homeward = false; hop = 0; return; }
        hop = Math.Abs(Math.Sin(t * 10)) * baseH * .06; if (!Rush(scareX, scareY, 520, dt)) return;
        homeward = false; hop = 0; Remember(); if (!voice.Out.Playing) Topic("低落");
    }

    // ---- AI 编的对话：两边一人一句，结局早就定好了（要在 AI 设置里打开「自己开口」）----
    Task<string> skitAsk; Queue<string> skit; double skitNext, skitCool = -999; public int Skits;
    void AskSkit()
    {
        double t = Now; if (fate != null || !ai.Self || !ai.Current.Ready || asleep || t < skitCool) return;
        skitCool = t + 360; fate = Decide(); bool trio = pal != null && palStep < 2; AiPick k = ai.Current; Bond b = Tie; string who = Persona();
        string end = fate == "互相喜欢" ? "道理嘴硬但是喜欢它，它也喜欢道理" : fate == "喜欢" ? "道理说喜欢它，它没接话" : fate == "急眼" ? "道理阴阳怪气，把它惹急了" : "道理阴阳怪气，它没当回事";
        string ask = "现在有一个叫「" + god.Name + "」的古神来串门。它性格" + Temper + "，和道理的好感是 " + b.Love + "（负一百到一百），来过 " + b.Met + " 次，偷过韭菜盒子 " + b.Stole + " 次。" + (b.Last == "" ? "" : "上回它" + b.Last + "。") + (cause == null ? "" : "它这次来是因为：" + cause.Kind + "，进门说的是「" + cause.Words + "」。") + "道理现在心情" + MoodLevel + "。" + (trio ? "它还带来了「" + palGod.Name + "」，性格" + TemperOf(palGod) + "，" + (palLink == "冤家" ? "它俩是冤家，见面就吵" : "是它的" + Call(palLink)) + "。" : "") + "\n写" + (trio ? "六句对话，古神先说，道理和同伴都要开口，同伴按它和古神的关系插嘴" : "四句对话，一人一句，古神先说") + "。每句十五字以内，口语，要好笑，用上它的名字、性格或者以前的过节。走向：" + end + "。\n只写" + (trio ? "六行，格式是「古神：……」「同伴：……」「道理：……」" : "四行，格式是「古神：……」「道理：……」") + "。最后另起一行写「记：……」，十二字以内，说清这回发生了什么，以后它俩见面会拿出来说。别写别的。";
        skitAsk = Task.Run(() => AiClient.Say(k, who, new[] { ask }, null));
    }
    void SkitStep(double t)
    {
        if (skitAsk != null)
        {
            if (!skitAsk.IsCompleted) { if (t - visitAt > 14) EndSkit(t); return; }
            Task<string> done = skitAsk; skitAsk = null; if (done.IsFaulted) { Exception seen = done.Exception; EndSkit(t); return; }   // 连不上就照常演
            string[] lines = done.Result.Split('\n').Select(s => s.Trim(' ', '\r', '「', '」')).Where(s => Regex.IsMatch(s, "^(古神|道理|同伴)[：:].")).Take(8).ToArray();
            skit = new Queue<string>(lines); Match memo1 = Regex.Match(done.Result, @"(?m)^\s*记[：:](.{2,16})"); if (memo1.Success) Past(god.Name, AiReply.Clean(memo1.Groups[1].Value).TrimEnd('。')); skitNext = t; if (lines.Length > 0) Skits++;
        }
        if (skit == null) { EndSkit(t); return; }
        if (t < skitNext) return;
        if (skit.Count == 0 || down) { EndSkit(t); return; }
        string line = skit.Dequeue(), words = AiReply.Clean(line.Substring(3)); double sec = 1.1 + words.Length * .15; skitNext = t + sec + .15;
        if (line[0] == '同') { if (pal == null || palStep != 1) { skitNext = t; return; } palHop = t; Utter(words, null, sec, false, palGod.Name); }   // 同伴走了就跳过它那句
        else if (line[0] == '古') { hopAt = t; Utter(words, null, sec, false); } else { bubble.Say(words, t, sec, false); Act(rnd.Next(2) == 0 ? "扭" : "抖", true); }
    }
    void EndSkit(double t) { skit = null; skitAsk = null; Respond(t); }

    // ---- 偷韭菜盒子：谁都可能来，贪吃的和有过节的更爱来。batPhase：0 过来 1 叼着跑 2 空手走 3 被打飞 ----
    Creature bat; God thief; Food loot; int batPhase, batDir; double batAt, bx, by, batVX, batVY, stealAt = -1, wary; string batWay, batMood;
    public int BatPhase { get { return bat == null ? -1 : batPhase; } }
    public string Thief { get { return bat == null ? null : bat.Text; } }
    public Creature ThiefWindow { get { return bat; } }
    public double Stale = 45; bool CoinRipe(double t) { return foods.Any(f => f.Special && f != goal && !f.Held && f.RestTime(t) > Math.Min(Stale, 25)); }   // 发光的落地 25 秒以后才招贼，让你来得及捡
     public int StolenToday { get { return stolenToday; } } int stolenToday; string lastThief;
    bool OnFeet { get { return batWay == "走" || batWay == "爬"; } }

    public void Steal() { Steal(null); }
    public void Steal(string who)
    {
        Food pick = foods.Where(f => f.Landed && !f.Held && !f.Taken && f != goal && (!f.Special || who != null || f.RestTime(Now) > Math.Min(Stale, 25))).OrderByDescending(f => f.RestTime(Now) + (f.Special ? 1e6 : 0)).FirstOrDefault(); if (pick == null || Crowded || Leaving || Scared) return;
        string host = guest == null ? null : god.Name, mate = pal == null ? null : palGod.Name; if (who != null && (who == host || who == mate)) return;   // 正在串门的不会自己来偷
        loot = pick; thief = who != null ? table.Gods.FirstOrDefault(g => g.Name == who) : null;
        God[] could = table.Gods.Where(g => !Thankful.Contains(g.Name) && g.Name != Resident && g.Name != host && g.Name != mate && (who != null || host == null || Link(host, g.Name) != null)).ToArray(); bool puff = !Thankful.Contains("Puff脯蝠") && host == null; if (who == null && could.Length == 0 && !puff) { loot = null; return; }
        if (who == null && could.Length > 0 && (rnd.Next(6) > 0 || !puff))   // 六分之一是脯蝠
        {
            double[] odds = could.Select(g => ((lately.Contains(g.Name) ? .5 : 1) * (TemperOf(g) == "贪吃" ? 2.5 : 1) + Math.Max(0, -bonds.Get(g.Name).Love) / 40.0) * (host != null && Link(host, g.Name) != null ? 3 : 1)).ToArray(); double r = rnd.NextDouble() * odds.Sum(); int i = 0;   // 有客人在时，客人的熟人和冤家更爱来
            while (i < odds.Length - 1 && (r -= odds[i]) > 0) i++;
            thief = could[i];
        }
        string name = thief == null ? "Puff脯蝠" : thief.Name; batWay = thief == null ? "飞" : thief.Way; batMood = thief == null ? "稳重" : TemperOf(thief); Rectangle a = Screen.FromPoint(loot.Center).WorkingArea;
        bat = new Creature(name, Math.Min(baseH * .85 * (thief == null ? 1 : thief.Size), 480 * dpi), b => BatHit(), 26 * dpi, set.Top) { Owner = this }; Company.Add(name); bonds.Get(name).Saw = true; bonds.Save(); if (thief != null) Lately(name);
        batDir = loot.X < a.Left + a.Width / 2 ? 1 : -1; batPhase = 0; batAt = Now; wary = 0;
        if (OnFeet) { bx = batDir > 0 ? a.Left - bat.W / 2 : a.Right + bat.W / 2; by = a.Bottom - bat.H / 2; }
        else if (batWay == "冒") { bx = loot.X; by = a.Bottom + bat.H / 2; }
        else { bx = Clamp(loot.X - batDir * 700 * dpi, a.Left - bat.W, a.Right + bat.W); by = a.Top; }
        if (thief != null) SpeakAs(name, Creature.Line(name));
    }
    public void BatHit()
    {
        if (bat == null || batPhase > 1) return;
        bool had = batPhase == 1; Free1(); batPhase = 3; batAt = Now; batVX = batDir * 900 * dpi; batVY = -900 * dpi;
        if (thief != null) { Bond b = bonds.Get(thief.Name); b.Love = Math.Max(-100, b.Love - 6); b.Flung++; bonds.Save(); }
        if (had) { Feel(5, "小偷被打跑"); if (!Idle) diary.Add("打跑小偷", Now); else if (!Mark("打跑小偷", true)) { Topic("高兴"); Act("跳", true); } }
        GuestSawHit(bat.Text);   // 串门的古神看着呢
    }
    // 小偷能不能来：蚊子、别的小偷在不行；古神串门时，要等它聊完开始自己找事做
    bool Crowded { get { return bug != null || bat != null || guest != null && visit != 8 || pal != null; } }
    void Free1() { if (loot != null && loot.Taken) { loot.Taken = loot.Held = false; } loot = null; }   // 掉回来

    void BatStep(double t, double dt)
    {
        if (bat == null)
        {
            // 地上有放着不管的才招贼。大约每来两到四只串门的，才来一个贼
            if (!foods.Any(f => f != goal && !f.Held && f.RestTime(t) > Stale)) { if (foods.Count == 0) stealAt = -1; return; }
            if (stealAt < 0) stealAt = t + rnd.Next(20, 80); bool coin = CoinRipe(t); if (coin && stealAt > t + 20) stealAt = t + rnd.Next(8, 20);   // 发光的更招贼（以前每帧都重抽一次，总是 8 秒）
            if (!set.Gods || Locked || t < stealAt || t < calmUntil && !coin || Crowded || !Idle || asleep || Joyful || MenuOpen || Working) return;
            if (!coin && (guests < stealGap || stealPair && guest == null)) return;   // 先让串门的来过几只；发光的谁都等不及
            if (!Seen) { stealAt = t + 10; return; } stealAt = t + rnd.Next(90, 200); Steal(); if (bat == null) stealPair = false; else ThiefCame();   // 和客人都不认识：下回自己来
            return;
        }
        Rectangle a = Scr.WorkingArea; double p = t - batAt, angle = OnFeet ? Math.Sin(t * 15) * 5 : Math.Sin(t * 6) * 8, soot = 0, clip = batWay == "冒" && batPhase < 3 ? a.Bottom : 1e6, quick = batMood == "暴躁" ? 1.35 : batMood == "胆小" ? .85 : 1; int alpha = 255;
        if (batPhase < 2 && (loot == null || loot.IsDisposed || batPhase == 0 && loot.Held || batPhase == 1 && !loot.Taken))   // 被你先拿走了 / 抢回来了
        { bool back = batPhase == 1 && loot != null && !loot.IsDisposed; loot = null; batPhase = 2; batAt = t; if (back && Idle) { Feel(4, "盒子抢回来了"); Topic("高兴"); Act("跳", true); } }
        int dir = batPhase == 0 ? loot.X > bx ? 1 : -1 : batDir;
        if (batPhase == 0)
        {
            Point c = Cursor.Position; bool watched = Math.Abs(c.X - loot.X) + Math.Abs(c.Y - loot.Y) < 240 * dpi;
            double tx = OnFeet ? loot.X - dir * bat.W * .34 : loot.X, ty = OnFeet ? a.Bottom - bat.H / 2 : batWay == "冒" ? a.Bottom - bat.H * .5 : loot.Y - bat.H * .4, dx = tx - bx, dy = ty - by, d = Math.Sqrt(dx * dx + dy * dy), step = (batWay == "冒" ? 520 : 640) * quick * dpi * dt;
            if (covering) step *= 1.3;   // 有人打掩护，下手又快又大胆
            if (watched && batMood != "暴躁" && !covering && d < 330 * dpi && wary < 4) { wary += dt; angle += Math.Sin(t * 20) * 4; }   // 你的鼠标在旁边，它就先装没事，最多等四秒
            else if (d > Math.Max(step, 6 * dpi))
            {
                double zig = batMood == "神经" && !OnFeet && batWay != "冒" ? Math.Sin(t * 9) * 260 * dpi * dt : 0; bx += dx / d * step - dy / d * zig; by += dy / d * step + dx / d * zig;
            }
            else
            {
                bx = tx; by = ty; batPhase = 1; batAt = t; loot.Taken = loot.Held = true; loot.Landed = false; loot.VY = 0; batDir = bx < a.Left + a.Width / 2 ? 1 : -1; if (OnFeet) batDir = -batDir;   // 走路的往近的那边跑
                if (loot.Special) { Heat = Math.Max(Heat, 60); lastPoke = t; } willDo = null; if (!down) { string cry = rnd.Next(10) < 7 ? voice.Pick(voice.For("盒子被抢")) : null; Clip cc = cry == null ? null : Decoder.Load(cry); if (cc != null && cc.Error == null) voice.SayClip(cc, 1); else if (loot.Special) voice.PlayAngry(1); else Topic("求饶"); Act("抖", true); }
                if (loot.Special && !down && !Flying) StartHeist();
            }
        }
        else if (batPhase == 1)
        {
            double k = Math.Min(1, p / .6) * (heist > 0 ? .75 : 1);
            if (OnFeet) { bx += batDir * 340 * quick * dpi * dt * k; loot.Carry(bx, by - bat.H * .5 - loot.Height * .25 - Math.Abs(Math.Sin(t * 12)) * 8 * dpi); }
            else if (batWay == "冒") { if (p > 1.3) by += 170 * quick * dpi * dt; else angle += Math.Sin(t * 18) * 6; loot.Carry(bx, by - bat.H * .5 - loot.Height * .2); if (by > a.Bottom) loot.Fade((int)(255 * Clamp(1 - (by - a.Bottom) / (bat.H * .5), 0, 1))); }
            else { bx += batDir * 390 * quick * dpi * dt * k; by -= 150 * dpi * dt * k + Math.Cos(t * 7) * 60 * dpi * dt; loot.Carry(bx, by + bat.H * .45); }
            if (heist > 0) { bx = Clamp(bx, a.Left + bat.W * .4, a.Right - bat.W * .4); by = Clamp(by, a.Top + bat.H * .5, a.Bottom - bat.H * .4); }   // 这次截得到，别先跑出屏幕
            if (bx < a.Left - bat.W || bx > a.Right + bat.W || by < a.Top - bat.H || by > a.Bottom + bat.H * .5)
            {
                bool coin = loot.Special, cover = covering && guest != null; loot.Close(); loot = null; string who = bat.Text; covering = false;
                if (thief != null) { Bond b = bonds.Get(who); b.Stole++; Past(who, "偷了道理的盒子"); b.Love = Math.Max(-100, b.Love - 5); bonds.Save(); }   // 偷成了，道理也记仇
                if (cover) Fond(-10);   // 客人打的掩护，道理回头就明白了
                CloseBat(); if (coin) CoinGone(who); else Stolen(who, cover ? "古神打掩护" : "被偷"); return;
            }
        }
        else if (batPhase == 2)
        {
            if (batWay == "冒") by += 700 * dpi * dt; else if (OnFeet) bx += batDir * 700 * dpi * dt; else { by -= 700 * dpi * dt; bx += batDir * 200 * dpi * dt; }
            if (by < a.Top - bat.H || by > a.Bottom + bat.H * .5 || bx < a.Left - bat.W || bx > a.Right + bat.W) { CloseBat(); return; }
        }
        else
        {
            batVY += 2600 * dpi * dt; bx += batVX * dt; by += batVY * dt; angle = p * 800 * batDir; soot = Sooty ? 1 : 0; alpha = (int)(255 * Clamp((1.4 - p) / .4, 0, 1));
            if (p > 1.4) { CloseBat(); return; }
        }
        bat.Put(t, bx, by + bat.H / 2, 1, 1, angle, thief != null && thief.Face != 0 && thief.Face != dir, soot, alpha, clip); if (talker == bat.Text) talkTip = new Point((int)bx, (int)(by - bat.H / 2));
    }
    public void DropThief() { if (bat != null) { Free1(); CloseBat(); } }
    public string TalkWords { get { return talk == null ? "" : talk.Words; } }
    void CloseBat() { bat.Close(); bat = null; Rest(rnd.Next(20, 40)); callAt = Math.Min(callAt, calmUntil + rnd.Next(5, 30)); if (talk != null) talk.Hush(Now); }
}
