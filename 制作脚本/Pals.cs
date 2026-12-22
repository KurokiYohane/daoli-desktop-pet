// 说的道理桌宠：古神之间的关系。结伴来串门的同伴；串门的古神碰上来偷韭菜盒子的，按关系打掩护、抓贼或者躲。关系写在反应表的 [古神关系]
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Pet
{
    // ---- 关系：同一对写了好几次，以后面的为准 ----
    // a 眼里的 b：一家 好友 冤家 头（b 是 a 跟着的）跟班（b 跟着 a）；没关系是 null
    public string Link(string a, string b) { return town.Link(a, b, FixedLink(a, b)); }   // 出过事的以后来的交情为准
    string FixedLink(string a, string b)
    {
        if (a == null || b == null || a == b || table.Links == null) return null;
        string r = null;
        foreach (string[] k in table.Links)
        {
            int i = Array.IndexOf(k, a, 1), j = Array.IndexOf(k, b, 1); if (i < 0 || j < 0) continue;
            r = k[0] != "跟班" ? k[0] : i == 1 ? "跟班" : j == 1 ? "头" : "一家";   // 跟着同一个头的算一家
        }
        return r;
    }
    static bool Friendly(string link) { return link != null && link != "冤家"; }
    static string Call(string link) { return link == "一家" ? "家里人" : link == "好友" ? "兄弟" : link == "头" ? "老大" : link == "跟班" ? "小弟" : "朋友"; }

    // 说话的是谁：对话框跟着它走（客人、同伴、小偷可能同时在）
    string talker; public string Talker { get { return talker; } }

    // 出了一件事：道理闲着就按台词本说，不闲着也记进日记
    void Note(string e) { if (Idle && !voice.Out.Playing) Mark(e, true); else diary.Add(e, Now); }

    // ---- 结伴串门：同伴跟着客人来，站在客人外侧。palStep：0 进来 1 在 2 走 3 被弹飞 ----
    Creature pal; God palGod; string palLink, lastPal = "它"; Task<Clip> palGreet; int palStep, palPokes, palFace = 1, palDoor; bool palSaid, palSawFling;
    double palAt, px, py, palHop = -9, palVX, palVY, palTurn, palLunge = -1;
    public string Pal { get { return pal == null ? null : palGod.Name; } }
    public int PalState { get { return pal == null ? -1 : palStep; } }
    public Creature PalWindow { get { return pal; } }
    public string PalLink { get { return palLink; } }
    public double PalChance = .3; public string ForcePal;   // 测试用
    public int Caught, Stacks, Quarrels;
    public void PokePal(bool right) { PalClick(right ? MouseButtons.Right : MouseButtons.Left); }   // 测试用

    void BringPal()
    {
        if (pal != null || hunter || guest == null) return;
        God[] can = table.Gods.Where(g => g.Name != god.Name && g.Name != Resident && (ForcePal == null ? Link(god.Name, g.Name) != null : g.Name == ForcePal)).ToArray();
        if (can.Length == 0 || ForcePal == null && rnd.NextDouble() >= PalChance) return;
        double[] w = can.Select(g => (Link(god.Name, g.Name) == "冤家" ? .6 : 1) * (lately.Contains(g.Name) ? .5 : 1)).ToArray(); double r = rnd.NextDouble() * w.Sum(); int i = 0;
        while (i < w.Length - 1 && (r -= w[i]) > 0) i++;
        God g2 = can[i]; Creature c = new Creature(g2.Name, Math.Min(baseH * 1.05 * g2.Size, 620 * dpi), PalClick, 0, set.Top);
        if (!PalFits(c.W, Scr.WorkingArea)) { c.Close(); return; }   // 贴着屏幕边，站不下两只
        c.MouseMove += delegate { Stroke(g2.Name, Cursor.Position.X); }; pal = c; palGod = g2; palLink = Link(god.Name, g2.Name) ?? "好友"; lastPal = g2.Name; palGreet = Creature.Line(g2.Name);
        palStep = 0; palAt = Now + .7; palSaid = palSawFling = false; palPokes = 0; palDoor = door; palLunge = -1; px = -99999; py = 0;
        Lately(g2.Name); Company.Add(g2.Name); bonds.Get(g2.Name).Met++; Counted("见:" + g2.Name, 1); if (palLink != "冤家") town.Change(god.Name, g2.Name, 1, FixedLink(god.Name, g2.Name));
    }
    bool PalFits(double w, Rectangle a)
    {
        double gw = guest.W, x = fx + side * (Half + gw + w / 2 + 22 * dpi), y = fx - side * (Half + w / 2 + 16 * dpi);
        return x - w / 2 >= a.Left && x + w / 2 <= a.Right || y - w / 2 >= a.Left && y + w / 2 <= a.Right;
    }
    // 同伴平时站哪：客人外侧，外侧站不下就去道理另一边
    double PalHomeX(Rectangle a)
    {
        double w = pal.W, gw = guest != null ? guest.W : 0, x = fx + side * (Half + gw + w / 2 + 22 * dpi);
        if (x - w / 2 < a.Left || x + w / 2 > a.Right) x = fx - side * (Half + w / 2 + 16 * dpi);
        return Clamp(x, a.Left + w / 2, Math.Max(a.Left + w / 2, a.Right - w / 2));
    }
    bool PalGround { get { return palGod.Way == "走" || palGod.Way == "爬" || palGod.Way == "冒"; } }
    double PalHomeY(Rectangle a) { return PalGround ? a.Bottom : Clamp(fy - baseH * (palGod.Way == "飞" ? .5 : .16), a.Top + pal.H, a.Bottom); }

    // 客人报完名字，同伴也报一个
    bool PalHello(double t)
    {
        if (pal == null || palSaid || hunter) return false;
        if (palStep == 0 && t - visitAt < 3) return true;   // 等它进来
        palSaid = true; if (palStep != 1) return false;
        palHop = t; talkEnd = t + SpeakAs(palGod.Name, palGreet) + .25; return true;
    }

    void PalClick(MouseButtons b)
    {
        if (pal == null || palStep >= 2) return;
        if (b == MouseButtons.Right) { PalLeave(Now); return; }
        palHop = Now;
        if (++palPokes >= 4)
        {
            Love(palGod.Name, -8); bonds.Get(palGod.Name).Flung++; FlingPal();
            if (guest != null && (visit < 4 || visit == 8)) { hopAt = Now; if (palLink == "冤家") { Fond(3); SayAs("绝了", "飞得好！", false); } else { Fond(-4); Utter("你弹我" + Call(palLink) + "干什么", null, 2, true); } }
            return;
        }
        if (palStep == 1) SpeakAs(palGod.Name, palGreet);
    }
    void PalLeave(double t)
    {
        if (pal == null || palStep >= 2) return;
        Rectangle a = Scr.WorkingArea; palStep = 2; palAt = t; palDoor = guest != null && visit == 4 ? door : px > a.Left + a.Width / 2 ? 1 : -1;
    }
    void FlingPal()
    {
        palStep = 3; palAt = Now; int d = px > fx ? 1 : -1; palVX = d * 1500 * dpi; palVY = -1250 * dpi; palTurn = d * 900;
        if (talker == palGod.Name) { guestOut.Stop(); if (talk != null) talk.Hush(Now); }
    }
    void DropPal() { if (pal != null) pal.Close(); pal = null; palLunge = -1; bonds.Save(); }

    void PalStep(double t, double dt)
    {
        if (pal == null) return;
        Rectangle a = Scr.WorkingArea; double w = pal.W, h = pal.H, homeX = PalHomeX(a), homeY = PalHomeY(a), angle = 0, lift = 0, sx = 1, sy = 1, clip = 1e6, edge = palDoor > 0 ? a.Right + w * .6 : a.Left - w * .6; int alpha = 255; bool moving = false;
        if (palStep < 2 && (guest == null || visit == 4)) PalLeave(t + (guest == null ? 0 : .25));
        if (palStep == 1 && guest != null && visit == 5 && !palSawFling)   // 客人被弹飞了：自己人跟着溜，冤家先乐一下
        {
            palSawFling = true; palHop = t;
            if (palLink == "冤家") { SayAs("呵呵狗子太猛了（笑声）狗子太有意思了", "活该", false, palGod.Name); After(1.2, () => PalLeave(Now)); } else PalLeave(t);
        }
        if (palStep == 0)
        {
            double p = t - palAt; if (p < 0) { if (pal.Visible) pal.Hide(); return; }
            double q = Clamp(p / 1.2, 0, 1), soft = 1 - (1 - q) * (1 - q);
            if (palGod.Way == "冒") { px = homeX; py = a.Bottom + h * 1.05 * (1 - Back(q)); clip = a.Bottom; }
            else if (palGod.Way == "飘") { px = homeX; py = Mix(a.Top - 4, homeY, soft); }
            else { px = Mix(edge, homeX, soft); py = homeY - (PalGround ? Math.Abs(Math.Sin(q * Math.PI * 3)) * h * .12 * (1 - q) : (1 - soft) * h * .5); }
            moving = true; palFace = palDoor > 0 ? -1 : 1;
            if (q >= 1) { palStep = 1; palHop = t; }
        }
        else if (palStep == 1)
        {
            string d = guest != null && visit == 8 ? doing : null; double tx = homeX, ty = homeY, k = Math.Min(1, dt * 6), p = t - doAt;
            if (d == "叠罗汉" && p > .35 && p < 3.4)   // 站到客人头上
            {
                tx = gx; ty = gy - guest.H * .9; k = Math.Min(1, dt * 14); angle += Math.Sin(t * 3) * 6;
            }
            else if (d == "吵架")   // 对着客人，吵完冲上去撞一下
            {
                int toward = gx > px ? 1 : -1; palFace = toward; tx = Clamp(gx - toward * (guest.W / 2 + w / 2 + 30 * dpi), a.Left + w / 2, a.Right - w / 2); ty = PalGround ? homeY : gy;
                if (palLunge > 0 && t >= palLunge)
                {
                    tx = gx - toward * (guest.W + w) * .22; k = Math.Min(1, dt * 16); angle += toward * 16; moving = true;
                    if (Math.Abs(px - gx) < (guest.W + w) * .32 || t - palLunge > .5) { palLunge = -1; hopAt = t; gx = Clamp(gx + toward * 140 * dpi, a.Left + guest.W / 2, a.Right - guest.W / 2); Squash(.15); if (Idle && !voice.Out.Playing) { Act("冒汗", true); Topic("疑惑"); } }
                }
            }
            else if (d == "跳舞" && Friendly(palLink)) { lift += Math.Abs(Math.Sin(t * 7 + 1)) * h * .16; angle += Math.Sin(t * 7 + 1) * 13; palFace = (int)(t / .9) % 2 == 0 ? 1 : -1; }
            else if (guest != null && visit == 8 && (going || palLink == "跟班") && d != "绕" && d != "瞬移" && d != "躲猫猫")   // 跟着客人走，跟班的一直贴着
            {
                tx = Clamp(gx - face * (guest.W / 2 + w / 2 + 4 * dpi), a.Left + w / 2, a.Right - w / 2); ty = PalGround ? homeY : gy; moving = Math.Abs(tx - px) > 4 * dpi;
            }
            else if (guest != null && visit == 6 && (int)(t / .6) % 2 == 0 && t - palHop > .6) palHop = t;   // 客人追道理：在边上蹦着看
            px += (tx - px) * k; py += (ty - py) * k;
            if (Math.Abs(tx - px) > 3 * dpi && d != "吵架") palFace = tx > px ? 1 : -1; else if (d != "跳舞" && d != "吵架") palFace = (guest != null ? gx : fx) > px ? 1 : -1;
        }
        else if (palStep == 2)
        {
            double sp = (PalGround ? 620 : 760) * dpi * Clamp((t - palAt) * 3, 0, 1); moving = true;
            if (palGod.Way == "冒") { py += sp * .8 * dt; clip = a.Bottom; if (py > a.Bottom + h * 1.1) { DropPal(); return; } }
            else { px += palDoor * sp * dt; palFace = palDoor; if (!PalGround) py -= 120 * dpi * dt; if (px < a.Left - w || px > a.Right + w) { DropPal(); return; } }
        }
        else
        {
            double p = t - palAt; palVY += 2600 * dpi * dt; px += palVX * dt; py += palVY * dt; angle = palTurn * p; alpha = (int)(255 * Clamp((1.6 - p) / .5, 0, 1));
            if (p > 1.6) { DropPal(); return; }
        }
        if (palStep < 3)   // 走路的颠、飞的飘，跟客人一个样
        {
            string way = palGod.Way; double s = moving ? 1 : .35;
            if (way == "走") { angle += Math.Sin(t * 9) * 4 * s; lift += Math.Abs(Math.Sin(t * 9)) * h * .06 * s; }
            else if (way == "爬") angle += Math.Sin(t * 17) * 3 * s;
            else if (way == "飞") { angle += Math.Sin(t * 5) * 5; lift += Math.Sin(t * 3.4) * h * .07; }
            else if (way == "游") { angle += Math.Sin(t * 4) * 6; lift += Math.Sin(t * 2.6) * h * .08; }
            else if (way == "飘") { angle += Math.Sin(t * 1.9) * 7; lift += Math.Sin(t * 1.4) * h * .06; }
            else if (moving) angle += Math.Sin(t * 14) * 7;
        }
        double jump = t - palHop; if (jump < .45) lift += Math.Sin(Math.PI * jump / .45) * h * .3;
        pal.Put(t, px, py - lift, sx, sy, angle, palGod.Face != 0 && palGod.Face != palFace, 0, alpha, clip);
        if (talker == palGod.Name) talkTip = new Point((int)px, (int)(py - lift - h - 2 * dpi));
    }

    // 客人那边的两样：叠罗汉（自己人）和吵架（冤家）
    bool StackStep(double t, double p, ref double sy)
    {
        if (pal == null || palStep != 1) return true;
        if (p > .35 && p < 3.4) sy = .93;
        if (p > .6 && !didIt) { didIt = true; Stacks++; Between(god.Name, palGod.Name, 4, null); palHop = t; SayAs("我在这里就是天", "叠起来了！", false, palGod.Name); if (Idle) After(.8, () => { if (Idle && !voice.Out.Playing) { Topic("高兴"); Act("跳", true); } }); }
        return p > 3.9;
    }
    static readonly string[][] Quarrel = { new[] { "我一点都不烦 他好烦", "我一点都不烦，你好烦" }, new[] { "这什么玩意", "你这什么玩意" }, new[] { "肯定猛啊闹呢", "闹呢？" }, new[] { "行不行", "行不行啊你" },
        new[] { "根本聊不聊", "跟你根本聊不来" }, new[] { "我就不明白啊就围着我打呢", "就围着我打是吧" }, new[] { "这人稳死了，随便跑了我都不想理他", "懒得理你" } };
    double quarrelNext; int quarrelN;
    bool QuarrelStep(double t, double p)
    {
        if (pal == null || palStep != 1) return true;
        face = px > gx ? 1 : -1;
        if (!didIt) { didIt = true; Between(god.Name, palGod.Name, -2, null); quarrelN = 0; quarrelNext = t + .2; Quarrels++; }
        if (quarrelN < 3 && t >= quarrelNext)
        {
            string[] l = Quarrel[rnd.Next(Quarrel.Length)]; bool mine = quarrelN % 2 == 0;
            double s = SayAs(l[0], l[1], true, mine ? god.Name : palGod.Name); if (mine) hopAt = t; else palHop = t;
            quarrelN++; quarrelNext = t + Math.Min(s, 3) + .2; if (quarrelN == 3) palLunge = quarrelNext - .1;
        }
        if (palLunge > 0 && t < palLunge) return false;
        return quarrelN >= 3 && palLunge < 0 && t > quarrelNext + .6 || p > 14;
    }

    // ---- 喂同伴：和喂客人一样；客人是它冤家会吃醋 ----
    bool FeedPal(Food f)
    {
        if (pal == null || palStep >= 2 || !pal.Bounds.Contains(f.Center)) return false;
        bool coin = f.Special; string name = palGod.Name; Bond b = bonds.Get(name); b.Fed++; b.Favor++; b.Grudge = 0; Past(name, "吃了主人给的盒子"); Love(name, coin ? 35 : 15); f.Close();
        int thank = ForceThanks ?? Thank(rnd.NextDouble); double t = Now, sec; Point from = new Point((int)px, (int)(py - pal.H));
        if (thank > 0) { string[] w = Thanks[rnd.Next(Thanks.Length)]; sec = SayAs(w[0], w[1], false, name); } else sec = SpeakAs(name, palGreet);
        palHop = t; diary.Add("喂古神", t); Counted("喂:" + name, 1);
        if (guest != null && (visit < 4 || visit == 8 || visit == 9))
        {
            if (palLink == "冤家") After(sec + .2, () => { if (guest == null) return; hopAt = Now; Fond(-4); Utter("凭什么先喂它？", null, 2, true); });
            else After(sec + .2, () => { if (guest != null) { hopAt = Now; Fond(2); } });
        }
        if (coin) After(sec + .1, () => { Feel(-8, "铜钱给了" + name); if (down || Flying || Sulking) return; voice.Stop(); Topic("阴阳怪气"); bubble.Say("铜钱的给" + name + "，我呢？", Now, 3.5, true); Act("抖", true); });
        if (thank == 2) After(sec + (coin ? 3.2 : .3), () => Repay(from, name));
        bonds.Save(); return true;
    }

    // ---- 串门的古神碰上小偷 ----
    Creature guarded; bool covering; public string Stance;
    // 小偷来了：自己人打掩护，冤家去抓，没关系的看和道理的交情；胆小的躲起来
    void Guard(double t)
    {
        if (bat == null || batPhase >= 2 || guarded == bat || visit != 8 || doing == "合体") return;
        guarded = bat; string l = Link(god.Name, bat.Text);
        string k = (Friendly(l) ? "掩护" : l == "冤家" ? "抓贼" : Temper == "胆小" ? "躲猫猫"
            : Tie.Love >= 20 || Temper == "暴躁" && Tie.Love > -20 || Temper == "粘人" && Tie.Love >= 0 ? (rnd.Next(10) < 7 ? "抓贼" : null) : null);
        Stance = k ?? "看热闹"; if (k == null) return;
        DropCarry(); Do(k, t); doX = gx; going = false;
        if (k == "掩护") { covering = true; SayAs("扫一下支持一下吧", "看这边看这边！", false); }
        else if (k == "抓贼") SayAs("抓你吗我抓", l == "冤家" ? "又是你！" : "放下！", true);
    }
    bool CatchStep(double t, double p, double dt, ref double angle)
    {
        if (bat == null || batPhase >= 2) return true;
        Rectangle a = Scr.WorkingArea; double ty = Clamp(by + bat.H * .5, a.Top + guest.H, a.Bottom);
        going = true; Go(Clamp(bx, a.Left + guest.W / 2, a.Right - guest.W / 2), ty, 1150, dt); angle += face * 10;
        if (Math.Abs(gx - bx) < (guest.W + bat.W) * .32 && Math.Abs(gy - ty) < guest.H * .7) { GuestCatch(t); return true; }
        return p > 6;
    }
    void GuestCatch(double t)
    {
        lastThief = bat.Text; Free1(); batPhase = 3; batAt = t; batDir = bx > gx ? 1 : -1; batVX = batDir * 900 * dpi; batVY = -900 * dpi;
        if (thief != null) { bonds.Get(thief.Name).Flung++; }
        Fond(6); hopAt = t; Feel(4, god.Name + "帮忙抓贼"); Caught++; bonds.Save();
        SayAs("行了拿下", "拿下！", false);
        if (thief != null) Between(god.Name, thief.Name, -12, god.Name + "当场把偷盒子的" + thief.Name + "按住了");
        After(1, () => Note("古神抓贼"));
    }
    bool CoverStep(double t, double p, double dt, ref double angle, ref double lift)
    {
        if (bat == null || batPhase >= 2) { covering = false; return true; }
        Rectangle a = Scr.WorkingArea; bool ground = god.Way == "走" || god.Way == "爬" || god.Way == "冒";
        double x = Clamp(fx + (bx > fx ? 1 : -1) * Half * .55, a.Left + guest.W / 2, a.Right - guest.W / 2), y = ground ? a.Bottom : Clamp(fy - baseH * .2, a.Top + guest.H, a.Bottom);
        going = !Go(x, y, 700, dt);
        if (!going) { lift += Math.Abs(Math.Sin(t * 8)) * guest.H * .15; angle += Math.Sin(t * 8) * 14; face = fx > gx ? 1 : -1; }   // 冲着道理又扭又跳，挡住它的视线
        return p > 14;
    }
    // 你把小偷打跑了，串门的古神怎么看
    void GuestSawHit(string who)
    {
        if (guest == null || visit != 8) return;
        string l = Link(god.Name, who); covering = false;
        if (Friendly(l))
        {
            Fond(-6); hopAt = Now;
            if (Temper == "暴躁" || rnd.Next(10) < 3) { StartChase(false); SayAs("那你阴阳怪气那没办法", "敢打我" + Call(l) + "？", true); }
            else { Utter("你打我" + Call(l) + "干什么", null, 2.4, true); plan.Clear(); doing = null; Bye(); }   // 气走了（话留在对话框里跟着它走）
        }
        else if (l == "冤家") { Fond(4); hopAt = Now; SayAs("绝了", "打得好！", false); }
    }

    // ---- 交情好的捡到韭菜盒子，叼过来递给道理 ----
    Food carry;
    void DropCarry() { if (carry != null && !carry.IsDisposed) { carry.Taken = carry.Held = false; carry.Landed = false; carry.VY = 0; } carry = null; }
    bool HandStep(double t, double p, double dt, double ty)
    {
        Rectangle a = Scr.WorkingArea; bool ground = god.Way == "走" || god.Way == "爬" || god.Way == "冒";
        if (carry == null)
        {
            Food f = Loose(); if (f == null || p > 9) return true;
            going = !Go(f.X, ground ? ty : f.Y + f.Height / 2.0, 380, dt); if (going) return false;
            carry = f; f.Taken = f.Held = true; f.Landed = false; f.VY = 0; doAt = t; hopAt = t; return false;
        }
        if (carry.IsDisposed || !carry.Taken) { carry = null; return true; }   // 被你半路拿走了
        double x = Clamp(fx + side * (Half * .5 + guest.W * .3), a.Left + guest.W / 2, a.Right - guest.W / 2);
        going = !Go(x, ty, 330, dt); carry.Carry(gx, gy - guest.H * 1.05 - Math.Abs(Math.Sin(t * 12)) * 6 * dpi);
        if (going && t - doAt < 8) return false;
        Food g = carry; carry = null; g.Taken = g.Held = false; hopAt = t;
        if (Leaving || down || Flying || g.IsDisposed) return true;   // 递不了就掉地上
        Fond(4); Treat(g, god.Name); Mark("古神递吃的", false);   // 嚼完再说
        return true;
    }
}
