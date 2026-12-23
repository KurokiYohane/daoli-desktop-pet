// 说的道理桌宠：交情。你能怎么拉近（摸、弹琴、拦住道理、送礼、赔礼、请来），熟了有什么（合体、常住）
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Pet
{
    public const int Pally = 30, Bro = 70;   // 挺熟 / 铁哥们
    static readonly Color Pink = Color.FromArgb(236, 40, 120); const string Close1 = "交情";

    // ---- 交情变了多少，在它旁边冒一秒 ----
    MoodTag heartTag; string heartWho; public string HeartWords { get { return heartTag == null ? "" : heartTag.Words; } }
    public void Love(string who, int d)
    {
        Bond b = bonds.Get(who); int was = b.Love; b.Love = Math.Max(-100, Math.Min(100, was + d)); d = b.Love - was; if (d == 0) return;
        if (Spot(who) != null) { if (heartTag == null) heartTag = new MoodTag(Pink) { Owner = this }; if (heartWho != who) { heartWho = who; heartTag.Clear(); } heartTag.TopMost = set.Top; heartTag.Add(Close1, d, Now); }
        if (was < Bro && b.Love >= Bro && Guest == who && visit != 4 && visit != 5 && visit != 6 && visit != 7) After(1.2, () => { if (Guest == who && Tie.Love >= Bro) { if (!voice.Out.Playing) SayFile("我们肯定是好兄弟啊"); if (!plan.Any(x => Street.Contains(x))) plan.Clear(); plan.Enqueue("合体"); } });   // 来办正事的先把事办完
    }
    // 它现在在屏幕哪儿（不在就是 null）
    Point? Spot(string who)
    {
        if (guest != null && god.Name == who) return new Point((int)(gx + (side > 0 ? guest.W * .5 : -guest.W * .5 - 70 * dpi)), (int)(gy - guest.H * .7));
        if (pal != null && palGod.Name == who) return new Point((int)(px + pal.W * .2), (int)(py - pal.H * .8));
        if (mate != null && mateName == who) return new Point((int)(qx + (mateSide > 0 ? mate.W * .5 : -mate.W * .5 - 70 * dpi)), (int)(qy - mate.H * .7));
        return null;
    }
    void HeartStep(double t) { if (heartTag == null) return; Point? p = Spot(heartWho); heartTag.Follow(t, p ?? Point.Empty, Scr.Bounds, p != null && !Leaving); }

    // ---- 喜欢什么：按性格 ----
    public static string Taste(string temper)
    {
        return temper == "粘人" ? "最爱被摸" : temper == "暴躁" ? "不熟别摸，爱收礼" : temper == "胆小" ? "怕生，熟了才给摸" : temper == "贪吃" ? "喂盒子最管用" : temper == "神经" ? "最爱听你弹琴" : "爱听琴，也给摸";
    }
    readonly Dictionary<string, KeyValuePair<double, int>> dose = new Dictionary<string, KeyValuePair<double, int>>();   // 同一样做多了不管用：十分钟内一次比一次少
    int Dose(string key) { KeyValuePair<double, int> v; int n = dose.TryGetValue(key, out v) && Now - v.Key < 600 ? v.Value : 0; dose[key] = new KeyValuePair<double, int>(Now, n + 1); return n; }

    // ---- 摸：鼠标在它身上来回蹭，1.6 秒里换四次方向 ----
    int stroke = int.MinValue, strokeDir; string strokeWho; double strokeOk; readonly List<double> strokes = new List<double>();
    public void Stroke(string who, int x)
    {
        double t = Now; if (strokeWho != who) { strokeWho = who; stroke = int.MinValue; strokes.Clear(); } if (stroke == int.MinValue) { stroke = x; strokeDir = 0; return; }
        if (Math.Abs(x - stroke) < 7 * dpi) return; int dir = Math.Sign(x - stroke); stroke = x; if (dir == strokeDir) return;
        strokeDir = dir; strokes.Add(t); strokes.RemoveAll(q => t - q > 1.6); if (strokes.Count >= 5 && t > strokeOk) { strokes.Clear(); strokeOk = t + 2.5; Caress(who); }
    }
    public void Caress(string who)
    {
        bool isGuest = Guest == who, isPal = pal != null && palGod.Name == who; if (isGuest && (visit == 0 || visit >= 4 && visit <= 7) || isPal && palStep != 1) return;
        God g = table.Gods.FirstOrDefault(q => q.Name == who); if (g == null) return; string k = TemperOf(g); int love = bonds.Get(who).Love, n = Dose("摸 " + who); double sec;
        Action jump = () => { if (isGuest) hopAt = Now; else if (isPal) palHop = Now; else mateHop = Now; };
        if (k == "暴躁" && love < Pally) { Love(who, -4); jump(); sec = SayAs("我搞的你好烦 我一点都不烦我可高兴了", "别摸，咱俩没那么熟", true, who); }
        else
        {
            int d = k == "粘人" ? 10 : k == "稳重" ? 7 : k == "暴躁" ? 4 : 6; d = n == 0 ? d : n == 1 ? d / 2 : n == 2 ? 1 : 0;
            if (d == 0) { sec = Utter("够了够了，秃了", null, 1.6, false, who); }
            else { Love(who, d); jump(); sec = n == 0 ? k == "暴躁" ? SayAs("打人家一套跟挠痒痒一样", "就这力气？挠痒痒呢", false, who) : SayAs("aiyao舒服", Any(rnd, "哎哟，舒服", "往左一点，对对对", "嘿嘿嘿"), false, who) : 0; Past(who, "被主人摸了头"); Counted("摸:" + who, 1); }
        }
        if (isGuest && visit == 2) talkEnd = Math.Max(talkEnd, Now + sec + .2);
    }

    // ---- 弹琴给它听：连着弹八个音 ----
    void Serenade(double t)
    {
        if (guest == null || visit < 1 || visit > 3 && visit < 8) return; if (t - hopAt > .45) hopAt = t; if (pal != null && palStep == 1 && t - palHop > .45) palHop = t;
        if (played != 8) return; string who = god.Name; int d = Temper == "神经" ? 12 : Temper == "稳重" ? 10 : 6, n = Dose("琴 " + who); d = n == 0 ? d : n == 1 ? d / 2 : 0; if (d == 0) return;
        Love(who, d); Past(who, "听主人弹了一段琴"); if (pal != null && palStep == 1) Love(palGod.Name, d / 2); if (visit == 8 && doing != "合体") Do("跳舞", t);
        After(2.6, () => { if (Guest == who && Now - lastNote > 1.5) SayAs("把这曲听完吧这曲挺好听的", "这曲挺好听的，接着弹", false, who); });
    }

    // ---- 道理阴阳它、要急眼的时候，点一下道理：别说了 ----
    bool Shush()
    {
        bool fight = guest != null && visit == 8 && doing == "对骂"; if (!fight && (guest == null || visit != 3 || fate != "阴阳" && fate != "急眼")) return false;
        if (fight) { doing = null; guest.Red = 0; guestOut.Stop(); } else fate = "喜欢"; voice.Stop(); poses.Clear(); bubble.Say("行行行，我不说了", Now, 1.8, false); Squash(.25); Love(god.Name, 10); Past(god.Name, fight ? "跟道理对骂，主人拉的架" : "被道理阴阳，主人帮忙拦住了"); hopAt = Now; lastPoke = Now; fussAt = Now + FussWait(); return true;
    }

    // ---- 图鉴里：送礼、请来、常住。成了返回 null，不成返回为什么 ----
    public const int GiftCost = 20, CallCost = 10;
    public static int Fav(string who) { int[] p = who == "Puff脯蝠" ? new[] { 0, 1, 0, 0 } : Purse.Price(who); return Array.IndexOf(p, p.Max()); }
    public int GiftGain(string who) { int n = Sent(who); return (n == 0 ? 12 : n == 1 ? 6 : n == 2 ? 3 : 0) * (bonds.Peek(who).Love <= -20 ? 2 : 1); }   // 有仇的是赔礼，一份顶两份
    int Sent(string who) { string[] v = (memo["送礼 " + who] ?? "").Split(' '); int n; return v.Length == 2 && v[0] == Memo.Day(Today()) && int.TryParse(v[1], out n) ? n : 0; }
    bool Pay(int kind, int n) { if (Coffer[kind] < n) return false; memo.Count("货币 " + Purse.Names[kind], -n); return true; }
    public string Send(string who)
    {
        int k = Fav(who), gain = GiftGain(who), n = Sent(who); if (gain == 0) return "今天送得够多了，明天再送"; if (bonds.Peek(who).Love >= 100) return "已经好到头了，留着自己花"; if (!Pay(k, GiftCost)) return Purse.Names[k] + "不够，抽奖抽中就有";
        Bond b = bonds.Get(who); bool foe = b.Love <= -20; memo["送礼 " + who] = Memo.Day(Today()) + " " + (n + 1); if (n == 0 && who != "Puff脯蝠") b.Favor++; b.Grudge = 0; Past(who, foe ? "收了主人赔的礼" : "收了主人送的" + Purse.Names[k]); Love(who, gain); Counted("送礼:" + who, 1);
        if (Spot(who) != null) { if (Guest == who) hopAt = Now; else if (mateName == who) mateHop = Now; else palHop = Now; double s = SayAs("好的", foe ? "行，这事翻篇" : "给我的？好的，收下了", false, who); if (Guest == who && visit == 2) talkEnd = Math.Max(talkEnd, Now + s + .2); }
        memo.Save(); bonds.Save(); return null;
    }
    string Tied()   // 现在不方便来客
    {
        if (Busy) return "正有客人，等它走了再叫"; if (Out || Leaving) return "道理不在家"; if (Working) return "正陪你专注，过会儿再叫"; asleep = false;
        return Flying || down || Fleeing || heist != 0 || bomb != null || boom != null || furyUntil >= 0 ? "道理正忙着，等一下" : null;
    }
    // 见过的都能请来。挺熟以上不要钱，没熟的 10–20 个，平均 15，用哪种随机。同一天里不会变，来过一回就换
    public int CallPrice(string who, out int kind) { uint h = 2166136261; foreach (char c in who + Today().ToString("yyyyMMdd") + bonds.Peek(who).Met) h = (h ^ c) * 16777619; h ^= h >> 13; h *= 1540483477; h ^= h >> 15; kind = (int)(h % 4); return bonds.Peek(who).Love >= Pally ? 0 : 10 + (int)(h / 4 % 11); }
    public string CallOver(string who)
    {
        if (who == "Puff脯蝠") return "它只认盒子，请不动"; if (mateName == who) return "它就住在这儿"; if (Guest == who || pal != null && palGod.Name == who) return "它已经在了";
        string no = Tied(); if (no != null) return no; int k, n = CallPrice(who, out k), love = bonds.Peek(who).Love; if (Coffer[k] < n) return Purse.Names[k] + "不够，抽奖抽中就有";
        if (!Come(new Cause { Who = who, Kind = "请来", Clip = love >= Pally ? "兄弟" : "", Words = love >= Pally ? Any(rnd, "你喊我，我能不来吗", "来了来了，什么事") : love <= -20 ? Any(rnd, "看在钱的份上，我来了", "别以为给钱就没事了") : Any(rnd, "听说你找我？", "你请我来的？那我坐会儿") })) return "这会儿叫不来，等一下";
        Pay(k, n); memo.Save(); bonds.Save(); return null;
    }
    public string Resident { get { return memo["常住"]; } }
    public string Stay(string who)
    {
        if (Resident == who) { memo["常住"] = null; memo.Save(); if (mate != null) MateLeave(); return null; }
        if (who == "Puff脯蝠" || bonds.Peek(who).Love < Bro) return "铁哥们才肯来住"; if (Guest == who) { Bye(); leftHow = null; }
        if (mate != null) DropMate(); memo["常住"] = who; memo.Save(); mateBack = Now + (Guest == who ? 4 : .3); return null;
    }

    // ---- 合体：每种性格一套，做完站回原来的地方 ----
    double comboX, comboY, comboTilt, comboRest; int comboBeat; public int Combos; public bool Merged { get { return doing == "合体" && guest != null && visit == 8; } }
    public static string ComboName(string temper) { return temper == "粘人" ? "抱着转圈" : temper == "暴躁" ? "双人冲撞" : temper == "胆小" ? "站头上" : temper == "贪吃" ? "分着吃" : temper == "神经" ? "来回对调" : "骑着巡街"; }
    bool CanMerge { get { return guest != null && Tie.Love >= Bro && !Perched && !Leaving && !Out && !Flying && !down && !Fleeing && slot == null && bomb == null && boom == null && heist == 0 && furyUntil < 0 && !Sulking && !Dizzy; } }
    // 把道理拖到它身上松手
    bool DroppedOn(double t)
    {
        if (guest == null || t < comboRest || visit == 0 || visit >= 4 && visit <= 7 || doing == "合体") return false; Rectangle g = guest.Bounds; g.Inflate(-g.Width / 6, -g.Height / 6); Rectangle me = Bounds; me.Inflate(-me.Width / 5, -me.Height / 5); if (!g.IntersectsWith(me)) return false;
        comboRest = t + 4; fy = Math.Min(Scr.WorkingArea.Bottom, Math.Max(fy, Scr.WorkingArea.Bottom - baseH * .5)); if (Math.Abs(fy - Scr.WorkingArea.Bottom) < baseH * .5) fy = Scr.WorkingArea.Bottom;
        if (Tie.Love < Bro) { hopAt = t; double s = Utter(Tie.Love < 0 ? "离我远点" : "挤什么，还没熟到这份上", null, 2, Tie.Love < 0); if (visit == 2) talkEnd = Math.Max(talkEnd, t + s); return true; }
        if (!CanMerge) return false; skit = null; skitAsk = null; if (visit != 8) { visit = 8; visitAt = t; } DropCarry(); DropSnack(); Do("合体", t); return true;
    }
    public void TestRob(string who) { stolenToday = 1; Robbed(who); }
    public void TestMove(Food f, double off) { fx = f.X + (f.X > Scr.WorkingArea.Left + Scr.WorkingArea.Width / 2 ? -1 : 1) * off * Half; Render(); }
    public bool TestDrop() { fx = gx - side * guest.W * .2; Render(); return DroppedOn(Now); }   // 测试用
    void EndMerge(bool whole)
    {
        comboTilt = 0; hop = 0; merging = false; DropSnack(); comboRest = Now + 8; if (!whole) { if (!down && !Flying && !Leaving && !Out && !Perched && fy < Scr.WorkingArea.Bottom - 4 * dpi) Launch(0, 0); return; } fx = comboX; fy = comboY; Combos++; string n = god.Name;
        memo.Count("合体 " + n, 1); Love(n, 3); Feel(10, "和" + n + "合体"); Past(n, "和道理合了体"); Company.Add("合体"); Remember();
    }
    bool ComboStep(double t, double p, double dt, double tx, double ty, ref double angle, ref double lift, ref double sx, ref double sy, ref int alpha)
    {
        if (!didIt)
        {
            if (!CanMerge) { doing = null; return true; }
            didIt = merging = true; comboX = fx; comboY = fy; comboBeat = 0; willDo = null; poses.Clear(); StopSolo(); voice.Stop(); homeX = double.NaN; goal = null; string[] l = Temper == "粘人" ? new[] { "我们肯定是好兄弟啊", "好兄弟，抱一个！" } : Temper == "暴躁" ? new[] { "冲刺，冲刺，冲冲冲", "冲冲冲！" } : Temper == "胆小" ? new[] { "我在这里就是天", "站高点就不怕了" } : Temper == "贪吃" ? new[] { "你饿不饿，你要饿就你吃", "来，一人一口" } : Temper == "神经" ? new[] { "玩了 我们两飞走了", "你猜哪个是我" } : new[] { "好的", "上来，带你巡一圈" };
            SayAs(l[0], l[1], false);
        }
        if (down || Flying || Leaving || Out || Fleeing || bomb != null || boom != null) { EndMerge(false); return true; }
        Rectangle a = Scr.WorkingArea; double w = guest.W, h = guest.H, half = Half, home = comboX + side * (half + w / 2 + 16 * dpi), len, q; hop = 0; going = true;
        switch (Temper)
        {
            case "粘人":   // 贴在一起，绕着中间转三圈，转到一半离地最高
                len = 4.4; q = Clamp((p - .5) / 3.2, 0, 1); double e = q * q * (3 - 2 * q), turn = e * Math.PI * 6 * side, near = Clamp(p / .5, 0, 1) * Clamp((len - p) / .5, 0, 1), r1 = Mix(0, half * .42, near), r2 = Mix(half + w / 2 + 16 * dpi, w * .42, near), up = Math.Sin(Math.PI * q) * baseH * .45, cy = comboY - baseH * .5;
                double mid = comboX + side * r1 * near; fx = mid - side * r1 * Math.Cos(turn); fy = cy + baseH * .5 - side * r1 * Math.Sin(turn) - up; gx = mid + side * r2 * Math.Cos(turn); gy = Mix(ty, cy + h * .5, near) + side * r2 * Math.Sin(turn) * near - up; comboTilt = turn * 57.3; angle = turn * 57.3; face = -side; break;
            case "暴躁":   // 它在后面顶，冲到墙边撞一下，再冲回来
                len = 3.6; int d = -side; double wall = d > 0 ? a.Right - half : a.Left + half; q = p < .4 ? 0 : p < 1.5 ? Math.Pow((p - .4) / 1.1, 1.6) : p < 1.9 ? 1 : p < 3.1 ? 1 - Smooth((p - 1.9) / 1.2) : 0;
                fx = Mix(comboX, wall, q); if (p >= 1.5 && comboBeat == 0) { comboBeat = 1; Squash(.55); voice.Say("撞", 0); hopAt = t; } gx = Mix(home, fx - d * (half * .75 + w * .35), Clamp(p / .35, 0, 1) * Clamp((len - p) / .5, 0, 1)); gy += (ty - gy) * Math.Min(1, dt * 8);
                bool run = p > .4 && p < 1.5 || p > 1.9 && p < 3.1; comboTilt = run ? d * (p < 1.5 ? 13 : -9) : 0; angle += comboTilt; hop = run ? Math.Abs(Math.Sin(t * 16)) * baseH * .07 : 0; face = p < 1.7 ? d : -d; break;
            case "胆小":   // 跳到道理头顶，一起颠三下
                len = 4.4; q = Smooth(Clamp(p / .7, 0, 1) * Clamp((len - p) / .6, 0, 1)); hop = p > 1 && p < 3.6 ? Math.Abs(Math.Sin((p - 1) * Math.PI / .86)) * baseH * .22 : 0; gx = Mix(home, comboX, q); gy = Mix(ty, comboY - hop - baseH * bodyK * .88, q) - Math.Sin(Math.PI * q) * baseH * .2; angle += Math.Sin(t * 5) * 5; comboTilt = Math.Sin(t * 5 + 1) * 3 * q;
                if (p > 1 && (int)((p - 1) / .86) > comboBeat && p < 3.7) { comboBeat++; Squash(.2); } break;
            case "贪吃":   // 中间一个盒子，你一口我一口，最后一口归道理
                len = 4.2; gx += (home - side * 10 * dpi - gx) * Math.Min(1, dt * 6); gy += (ty - gy) * Math.Min(1, dt * 6); if (comboBeat == 0 && p > .5) { comboBeat = 1; snack = MakeFood(false, (comboX + home) / 2, comboY - baseH * .5); snack.Taken = snack.Held = true; }
                double bite = Math.Sin((p - .5) * Math.PI / .55); if (snack != null) { if (snack.IsDisposed || !snack.Taken) snack = null; else snack.Carry(comboX + side * (half + 8 * dpi) + (bite > 0 ? -side : side) * Math.Abs(bite) * 16 * dpi, comboY - baseH * .42 - Math.Abs(bite) * 10 * dpi); }
                if (p > .5 && p < 3.3) { if (bite > 0) { comboTilt = side * bite * 12; sy = 1; } else { angle += side * bite * 14; sy = 1 + bite * .06; comboTilt = 0; } } else comboTilt = 0; if (p > 3.3 && snack != null) { Food f = snack; snack = null; f.Taken = f.Held = false; Treat(f, god.Name); } face = -side; break;
            case "神经":   // 一闪一闪换位置，越换越快
                len = 4.2; double[] at = { .5, 1.2, 1.8, 2.3, 2.7, 3, 3.3, 3.6 }; int n = at.Count(x => p > x); if (n > comboBeat) { comboBeat = n; Squash(.25); hopAt = t; } bool swap = n % 2 == 1; double hx = comboX + side * (w / 2 - half) , far = Clamp(comboX + side * (half + 16 * dpi + w / 2), a.Left + half, a.Right - half);
                fx = swap ? far : comboX; gx = swap ? hx : home; gy = ty; double since = n == 0 ? 9 : p - at[n - 1]; if (since < .12) { sx = sy = .35 + since / .12 * .65; } face = -side; break;
            default:   // 道理骑在它头上，走到那头再走回来
                len = 6.2; q = Smooth(Clamp(p / .7, 0, 1) * Clamp((len - p) / .7, 0, 1)); double end = comboX > a.Left + a.Width / 2 ? Math.Max(a.Left + w / 2, home - a.Width * .45) : Math.Min(a.Right - w / 2, home + a.Width * .45), go = p < .7 ? 0 : p < 3 ? Smooth((p - .7) / 2.3) : p < 3.2 ? 1 : p < 5.5 ? 1 - Smooth((p - 3.2) / 2.3) : 0;
                gx = Mix(home, end, go); gy = Mix(gy, a.Bottom, Math.Min(1, dt * 8)); double bob = p > .7 && p < 5.5 ? Math.Abs(Math.Sin(t * 9)) * h * .05 : 0; lift += bob; fx = Mix(comboX, gx, q); fy = Mix(comboY, gy - h * .86 - bob, q) - Math.Sin(Math.PI * q) * baseH * .15; comboTilt = q * Math.Sin(t * 9) * 4; face = p < 3.1 ? Math.Sign(end - home) : -Math.Sign(end - home); break;
        }
        fx = Clamp(fx, a.Left + half * .5, a.Right - half * .5); gx = Clamp(gx, a.Left + w * .3, a.Right - w * .3);
        if (p < len) return false; EndMerge(true); return true;
    }
    static double Smooth(double q) { q = Clamp(q, 0, 1); return q * q * (3 - 2 * q); }

    // ---- 常住的：站在道理另一边，不吵，帮你看着地上的盒子 ----
    Creature mate; string mateName; double qx, qy, mateHop = -9, mateBack, mateAt, mateNext; int mateSide = -1, mateFace = 1, matePhase; Creature mateSaw; bool mateGo;   // matePhase：0 在 1 抓贼 2 走
    public Creature MateWindow { get { return mate; } } public int MatePhase { get { return mate == null ? -1 : matePhase; } } public int MateCaught; public double MateNerve = .7;
    void DropMate() { if (mate != null) mate.Close(); mate = null; mateName = null; mateSaw = null; }
    void MateLeave() { matePhase = 2; mateAt = Now; mateHop = Now; }
    void MateClick(MouseButtons b)
    {
        if (mate == null || matePhase == 2) return; if (b == MouseButtons.Right) { Stay(mateName); return; } mateHop = Now; if (!voice.Out.Playing) SpeakAs(mateName, Creature.Line(mateName));
    }
    bool FeedMate(Food f)
    {
        if (mate == null || matePhase == 2 || !mate.Bounds.Contains(f.Center)) return false; bool coin = f.Special; Bond b = bonds.Get(mateName); b.Fed++; Past(mateName, "吃了主人给的盒子"); f.Close(); Love(mateName, coin ? 35 : 15); mateHop = Now; string[] w = Thanks[rnd.Next(Thanks.Length)]; SayAs(w[0], w[1], false, mateName);
        if (coin) { Feel(-8, "铜钱给了" + mateName); bubble.Say("铜钱的给它，我呢？", Now, 3, true); } diary.Add("喂古神", Now); Counted("喂:" + mateName, 1); bonds.Save(); return true;
    }
    void MateStep(double t, double dt)
    {
        string who = Resident; if (mate == null)
        {
            if (who == null || !set.Gods || Leaving || Out || t < mateBack || Guest == who || pal != null && palGod.Name == who || bat != null && bat.Text == who) return;
            God g = table.Gods.FirstOrDefault(q => q.Name == who); if (g == null) { memo["常住"] = null; return; } mate = new Creature(who, Math.Min(baseH * .66 * g.Size, 380 * dpi), MateClick, 0, set.Top) { Owner = this }; mateName = who; mate.MouseMove += delegate { Stroke(mateName, Cursor.Position.X); };
            matePhase = 0; mateAt = t; mateNext = t + 60; Rectangle s = Scr.WorkingArea; mateSide = guest != null ? -side : fx - s.Left > s.Right - fx ? -1 : 1; qx = mateSide > 0 ? s.Right + mate.W : s.Left - mate.W; qy = fy;
        }
        else if (!set.Gods) { DropMate(); return; }
        Rectangle a = Scr.WorkingArea; double w = mate.W, h = mate.H, angle = 0, lift = 0; bool moving = false, loose = Flying || Fleeing || down || Scared || heist != 0 || Merged;
        if (guest != null && visit != 4 && visit != 5 && !Scared && !Merged) mateSide = -side;   // 有客人，站另一边去
        double off = Half + w / 2 + 12 * dpi, x = fx + mateSide * off; if (pal != null && Math.Sign(px - fx) == mateSide) x += mateSide * (pal.W + 8 * dpi);
        if (guest == null && (x - w / 2 < a.Left || x + w / 2 > a.Right)) { mateSide = -mateSide; x = fx + mateSide * off; } x = Clamp(x, a.Left + w / 2, Math.Max(a.Left + w / 2, a.Right - w / 2)); double y = loose ? a.Bottom : fy;
        if (matePhase == 2) { moving = true; qx += mateSide * 620 * dpi * dt * Clamp((t - mateAt) * 3, 0, 1); if (qx < a.Left - w || qx > a.Right + w) { DropMate(); return; } }
        else if (matePhase == 1)
        {
            if (bat == null || batPhase >= 2) { matePhase = 0; mateAt = t; }
            else
            {
                double dx = bx - qx, dy = Math.Min(a.Bottom, by + bat.H * .4) - qy, d = Math.Sqrt(dx * dx + dy * dy), step = 1150 * dpi * dt; moving = true; mateFace = dx > 0 ? 1 : -1; angle = mateFace * 10; if (d > step) { qx += dx / d * step; qy += dy / d * step; }
                if (Math.Abs(bx - qx) < (w + bat.W) * .34 && Math.Abs(dy) < h * .8) MateCatch(t);
            }
        }
        else
        {
            if (bat != null && batPhase < 2 && mateSaw != bat) { mateSaw = bat; string l = Link(mateName, bat.Text); mateGo = !Friendly(l) && rnd.NextDouble() < MateNerve; mateNext = t + .7; if (mateGo) { mateHop = t; SayAs("抓你吗我抓", "又来？放下！", true, mateName); } }
            if (mateGo && bat != null && t > mateNext) { mateGo = false; matePhase = 1; mateNext = t + 60; }
            double k = Math.Min(1, dt * 5), sp = 1100 * dpi * dt; qx += Clamp((x - qx) * k, -sp, sp); qy += (y - qy) * Math.Min(1, dt * 7); moving = Math.Abs(x - qx) > 6 * dpi; mateFace = moving ? x > qx ? 1 : -1 : mateSide > 0 ? -1 : 1;
            if (!moving && bat == null && t > mateNext) { mateNext = t + rnd.Next(50, 140); mateHop = t; }   // 偶尔蹦一下，不出声
        }
        if (moving) { lift = Math.Abs(Math.Sin(t * 9)) * h * .06; angle += Math.Sin(t * 9) * 4; } else angle += Math.Round(Math.Sin(t * 1.3) * 3);
        double jump = t - mateHop; if (jump < .45) lift += Math.Sin(Math.PI * jump / .45) * h * .3; God me = table.Gods.FirstOrDefault(q => q.Name == mateName);
        mate.Put(t, qx, qy - lift, 1, 1, angle, me != null && me.Face != 0 && me.Face != mateFace, 0, 255, 1e6); if (talker == mateName && Guest != mateName) talkTip = new Point((int)qx, (int)(qy - lift - h - 2 * dpi));
    }
    void MateCatch(double t)
    {
        lastThief = bat.Text; Free1(); batPhase = 3; batAt = t; batDir = bx > qx ? 1 : -1; batVX = batDir * 900 * dpi; batVY = -900 * dpi; if (thief != null) bonds.Get(thief.Name).Flung++;
        matePhase = 0; mateAt = mateHop = t; MateCaught++; Feel(4, mateName + "抓住小偷"); Past(mateName, "帮道理抓了贼"); if (thief != null) Between(mateName, thief.Name, -4, null); bonds.Save(); SayAs("行了拿下", "拿下！", false, mateName);
    }
}
