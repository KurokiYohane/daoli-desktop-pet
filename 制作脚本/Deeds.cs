// 说的道理桌宠：三档交情各自的互动。好的来撑腰、击掌、报信；一般的猜拳、比跳高、搭话；差的对骂、抢地方、藏盒子、假送礼
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

partial class Pet
{
    public static readonly string[] Deeds3 = { "击掌", "讨公道", "通风报信", "猜拳", "比跳高", "搭话", "对骂", "抢地方", "藏盒子", "假送礼" };
    static readonly string[] NeedBox = { "安慰", "还赃", "讨吃的", "分一半", "显摆", "讨公道", "藏盒子" }, NeedFloor = { "击掌", "比跳高", "抢地方", "讨公道" };
    static readonly string[][] Chat = {
        new[] { "你天天在这儿站着，不累吗", "站着就把班上了，不累", "有道理", "没道理" }, new[] { "你这脑门，下雨不用打伞吧", "往两边流，正好洗脸", "高，实在是高", "那你慢慢洗吧" },
        new[] { "你说的话，都有道理吗", "我说的，那就是道理", "行，你说得对", "我并不觉得" }, new[] { "这桌面谁收拾的，这么乱", "别看我，我没有手", "那确实怪不了你", "没手还有理了" } };
    string robber, robDay; double deedAt, deedX, deedG; bool merging, hopping; Food moved, cold; Bitmap iceBit; string[] chat;
    void Robbed(string who) { lastThief = robber = who; robDay = Memo.Day(Today()); }   // 真偷走了才算
    public string Robber { get { return robber; } }
    bool robbedToday { get { return robber != null && robDay == Memo.Day(Today()) && robber != god.Name && Link(god.Name, robber) == null; } }
    // 有人记你的仇，它来告诉你送什么能哄好
    string Foe() { God[] l = table.Gods.Where(g => g.Name != god.Name && bonds.Peek(g.Name).Love <= -20).ToArray(); return l.Length == 0 ? null : l[rnd.Next(l.Length)].Name; }
    void PickDeeds(List<string> h, int love)
    {
        if (love >= 20) { h.AddRange(new[] { "击掌", "击掌", "比跳高" }); if (Foe() != null) h.AddRange(new[] { "通风报信", "通风报信" }); if (robbedToday) h.AddRange(new[] { "讨公道", "讨公道", "讨公道", "讨公道" }); }
        else if (love > -20) h.AddRange(new[] { "猜拳", "比跳高", "搭话" });
        else { h.AddRange(new[] { "对骂", "对骂", "抢地方", "抢地方" }); if (Loose() != null) h.AddRange(new[] { "藏盒子", "藏盒子" }); if (love <= -40) h.AddRange(new[] { "假送礼", "假送礼" }); }
        if (!set.Drop) h.RemoveAll(NeedBox.Contains); if (Perched) h.RemoveAll(NeedFloor.Contains);
    }
    // 半路被打断（弹飞、被请走、被你抓起来）：该落地的落地，手里的放下
    void TidyStep()
    {
        bool here = guest != null && visit == 8; if (merging && !Merged) EndMerge(false); if (hopping && !(here && Deeds3.Contains(doing))) { hopping = false; hop = 0; }
        if (moved != null && !(here && doing == "藏盒子")) { if (!moved.IsDisposed && moved.Taken) moved.Taken = moved.Held = false; moved = null; } if (cold != null && !(here && doing == "假送礼")) { cold.Close(); cold = null; }
    }
    bool Free3 { get { return !down && !Flying && !Leaving && !Fleeing && !Out; } }
    bool DeedStep(string what, double t, double p, double dt, double tx, double ty, ref double lift, ref double angle, ref double sy)
    {
        Rectangle a = Scr.WorkingArea; double w = guest.W, h = guest.H, k = Math.Min(1, dt * 6), q; string n = god.Name; if (!didIt) { didIt = true; hum = 0; humAt = t + .4; deedAt = -1; chat = null; }
        if (!Free3 && what != "通风报信" && what != "搭话") { if (what == "抢地方" || what == "击掌" || what == "比跳高" || what == "对骂") return true; }
        bool wait = t < humAt || voice.Out.Playing && t < humAt + 4 || script.Count > 0 && t < humAt + 6; if (p > 26) return true;
        switch (what)
        {
            case "击掌":
                if (hum == 0 && !wait) { hum = 1; humAt = t + GodSay("兄弟", Any(rnd, "来，击个掌", "手给我，忘了你没有", "碰一个"), false); }
                else if (hum == 1 && !wait) { hum = 2; deedAt = t; hopping = true; }
                if (hum == 2 || hum == 3)
                {
                    q = Math.Min(1, (t - deedAt) / .7); double up = Math.Sin(Math.PI * q); hop = up * baseH * .38; lift += up * baseH * .38; gx = tx - side * up * 22 * dpi; gy += (ty - gy) * k; angle -= side * up * 12;
                    if (q > .5 && hum == 2) { hum = 3; Squash(.35); } if (q >= 1) { hum = 4; hop = 0; Fond(5); Feel(3, "和" + n + "击掌"); Past(n, "和道理击了个掌"); humAt = t + Answer("牛逼呀他这手接得漂亮", "牛逼呀，这手接得漂亮", null); } return false;
                }
                gx += (tx - gx) * k; gy += (ty - gy) * k; return hum == 4 && !wait;

            case "讨公道":   // 今天有谁偷过盒子：它跑出去，把盒子要回来
                if (hum == 0) { gx += (tx - gx) * k; gy += (ty - gy) * k; if (!wait) { hum = 1; humAt = t + GodSay("干他", robber + "偷你盒子了？\n等着，我去要", false); } return false; }
                double edge = side > 0 ? a.Right + w : a.Left - w;
                if (hum == 1) { if (!wait) { going = true; if (Go(edge, a.Bottom, 900, dt)) { hum = 2; humAt = t + 2.2; } } return false; }
                if (hum == 2) { if (t > humAt) { hum = 3; snack = MakeFood(false, gx, gy - h * .75); snack.Taken = snack.Held = true; } return false; }
                if (hum == 3)
                {
                    going = true; if (snack != null) { if (snack.IsDisposed || !snack.Taken) snack = null; else snack.Carry(gx - side * w * .3, gy - h * .75 - Math.Abs(Math.Sin(t * 9)) * 8 * dpi); }
                    if (Go(tx, a.Bottom, 900, dt)) { going = false; hum = 4; bool box = snack != null; DropSnack(); if (robber != null) Love(robber, -3); robber = null; Fond(8); Past(n, "帮道理要回了盒子"); humAt = t + GodSay("行了拿下", "要回来了，拿着", false); if (box) Give(gx, gy - h * .75, false, n, () => Mark("古神送礼", false)); } return false;
                }
                return !wait;

            case "通风报信":
                gx += (tx - gx) * k; gy += (ty - gy) * k; if (wait) return false;
                if (hum == 0) { string who = Foe(); if (who == null) return true; hum = 1; Bond b = bonds.Peek(who); string gift = Purse.Names[Fav(who)]; humAt = t + 1 + GodSay("他好像找到了什么机会", who + (b.Grudge > 0 || b.Flung > 0 ? "还记着被弹飞的事呢" : b.Chased > 0 ? "还在气头上，追过你吧" : "最近看你不顺眼") + "\n送点" + gift + "就好了", false); return false; }
                if (hum == 1) { hum = 2; Past(n, "给道理报过信"); Fond(3); if (Free3) humAt = t + Answer("好的", "行，我让他备点", null); return false; } return true;

            case "猜拳":
                gx += (tx - gx) * k; gy += (ty - gy) * k; q = deedAt < 0 ? 1 : Math.Min(1, (t - deedAt) / .5); if (q < 1) { double up = Math.Sin(Math.PI * q); hopping = true; hop = up * baseH * .14; lift += up * baseH * .14; } else if (hopping) { hopping = false; hop = 0; } if (wait) return false;
                if (hum == 0) { hum = 1; humAt = t + GodSay("怕了吗兄弟们 怕了吗 给我干", set.Drop ? "来，猜个拳\n输的给个盒子" : "来，猜个拳", false); return false; }
                if (hum == 1)
                {
                    string[] f = { "石头", "剪刀", "布" }; int x = rnd.Next(3), y = rnd.Next(3); deedAt = t; Utter(f[x] + "！", null, 1.5, false); if (Free3) bubble.Say(f[y] + "！", t, 1.5, false); humAt = t + 1.7; if (x == y) return false;   // 一样的再来
                    humKind = (y + 1) % 3 == x; hum = 2; return false;
                }
                if (hum == 2)
                {
                    hum = 3; Past(n, humKind ? "猜拳输给了道理" : "猜拳赢了道理"); if (humKind) { Fond(3); humAt = t + 2 + GodSay("好的", set.Drop ? "愿赌服输，拿着" : "行，你赢了", false); if (set.Drop) Give(gx, gy - h, false, n, () => Mark("古神送礼", false)); else Feel(3, "猜拳赢了"); }
                    else { Fond(6); Feel(-2, "猜拳输了"); humAt = t + GodSay("行了拿下", "赢了！这次先欠着", false); if (Free3) Act("抖", true); } return false;
                } return true;

            case "比跳高":
                gx += (tx - gx) * k; gy += (ty - gy) * k;
                if (hum == 0) { if (!wait) { hum = 1; humAt = t + GodSay("你比我段位高", Any(rnd, "比谁跳得高，敢不敢", "你那个头，跳得起来吗"), false); deedX = .3 + rnd.NextDouble() * .7; deedG = .3 + rnd.NextDouble() * .7; } return false; }
                if (hum == 1) { if (!wait) { hum = 2; deedAt = t; hopping = true; } return false; }
                if (hum == 2)   // 轮着跳三回，一回比一回高
                {
                    double u = (t - deedAt) / .62; int turn = (int)u; double part = Math.Sin(Math.PI * (u - turn)), high = (.45 + .55 * (turn / 2) / 2.0) * baseH * .85; if (turn < 6) { if (turn % 2 == 0) { lift += part * high * deedG; hop = 0; } else hop = part * high * deedX; return false; }
                    hum = 3; hop = 0; hopping = false; bool won = deedX > deedG; Past(n, won ? "跳高输给了道理" : "跳高赢了道理"); Fond(4); Feel(won ? 4 : -1, won ? "跳得比" + n + "高" : "跳高输了"); if (won) humAt = t + Answer("我真的好开心", "谁说没腿不能跳", "扭"); else humAt = t + GodSay("你在搞笑", "就这？", false); return false;
                }
                return !wait;

            case "搭话":
                gx += (tx - gx) * k; gy += (ty - gy) * k; if (wait) return false; if (chat == null) chat = Chat[rnd.Next(Chat.Length)];
                if (hum == 0) { hum = 1; humAt = t + .3 + GodTalk(chat[0]); return false; }
                if (hum == 1) { hum = 2; if (Free3) { double s = 1.2 + chat[1].Length * .16; bubble.Say(chat[1], t, s, false); Act("扭", true); humAt = t + s + .2; } return false; }
                if (hum == 2) { hum = 3; bool good = rnd.Next(2) == 0; Fond(good ? 5 : -3); Past(n, good ? "和道理聊得挺好" : "和道理没聊到一块儿"); humAt = t + GodTalk(chat[good ? 2 : 3]); return false; } return true;

            case "对骂":   // 你点一下道理就是劝架
                gx += (tx - gx) * k; gy += (ty - gy) * k; if (hum > 0 && hum < 4) { angle += Math.Sin(t * 16) * 3; guest.Red = .35; } if (wait) return false;
                if (hum == 0 || hum == 2) { hum++; humAt = t + .2 + GodSay(hum == 1 ? "怕了吗兄弟们 怕了吗 给我干" : "不行！", hum == 1 ? Any(rnd, "看什么看，说你呢", "就你也配站这儿？") : Any(rnd, "你再说一遍？", "就这嗓门？"), true); return false; }
                if (hum == 1 || hum == 3) { hum++; voice.PlayAngry(1); Act(hum == 2 ? "抖" : "变大", true); humAt = t + .8; return false; }
                if (hum == 4)
                {
                    hum = 5; guest.Red = 0; if (rnd.Next(100) < 30 + Mood * .4) { Fond(6); Feel(4, "骂赢了" + n); Past(n, "跟道理对骂，没骂过"); humAt = t + GodSay("哥 我错了", "行行行，你嗓门大，你有理", false); }
                    else { Fond(-3); Feel(-4, "没骂过" + n); Past(n, "跟道理对骂，骂赢了"); humAt = t + GodSay("我搞的你好烦 我一点都不烦我可高兴了", "气死你，我可高兴了", false); } return false;
                } return true;

            case "抢地方":
                if (hum == 0) { gx += (tx - gx) * k; gy += (ty - gy) * k; if (!wait) { hum = 1; humAt = t + GodSay("波纹 走 干他", Any(rnd, "这地方我看上了，让让", "往那边挪挪，挡着我了"), true); deedX = fx; humKind = rnd.Next(100) < 20 + Mood * .7; } return false; }
                if (hum == 1) { if (!wait) { hum = 2; deedAt = t; deedG = Clamp(deedX - side * 170 * dpi, a.Left + Half, a.Right - Half); homeX = double.NaN; goal = null; } return false; }
                double touch = Half + w * .42;
                if (hum == 2) { q = Smooth((t - deedAt) / 1.1); fx = Mix(deedX, deedG, q); gx += (fx + side * touch - gx) * Math.Min(1, dt * 14); angle -= side * 11; if (q >= 1) { hum = 3; Squash(.3); humAt = t + .5; if (humKind) voice.PlayAngry(1); else { Fond(-3); Feel(-4, "被" + n + "挤了"); Past(n, "抢了道理站的地方"); humAt = t + GodSay("你在搞笑", "这不就让开了", false); Remember(); } } return false; }
                if (hum == 3 && humKind) { if (t < humAt) return false; hum = 4; deedAt = t; return false; }
                if (hum == 4) { q = Smooth((t - deedAt) / .6); fx = Mix(deedG, deedX, q); gx = Math.Max(a.Left + w * .3, Math.Min(a.Right - w * .3, fx + side * (touch + q * 60 * dpi))); angle += side * 16; if (q >= 1) { hum = 5; Fond(2); Feel(3, "把" + n + "顶回去了"); Past(n, "想抢地方，被道理顶回去了"); hopAt = t; humAt = t + GodSay("哥 我错了", "行，你的你的", false); Remember(); } return false; }
                return !wait;

            case "藏盒子":   // 不吃，就是搬到远的那头。半路你可以抢下来
                if (hum == 0) { if (wait) return false; Food f = Loose(); if (f == null) return true; moved = f; hum = 1; }
                if (moved == null || moved.IsDisposed || hum == 1 && (moved.Held || moved.Taken)) return true;
                if (hum == 1) { going = true; if (Go(moved.X, a.Bottom, 520, dt)) { hum = 2; moved.Taken = moved.Held = true; moved.Landed = false; moved.VY = 0; hopAt = t; Utter("嘘", null, 1.2, false); deedX = gx < a.Left + a.Width / 2 ? a.Right - w : a.Left + w; } return false; }
                if (hum == 2)
                {
                    if (!moved.Taken) { moved = null; hum = 4; Feel(2, "盒子抢回来了"); humAt = t + GodSay("完了我傻了", "手这么快？", false); return false; }
                    going = true; moved.Carry(gx + face * w * .3, gy - h * .75 - Math.Abs(Math.Sin(t * 9)) * 8 * dpi); if (Go(deedX, a.Bottom, 620, dt)) { going = false; hum = 4; moved.Taken = moved.Held = false; moved = null; Fond(-1); Feel(-2, "盒子被" + n + "藏了"); Past(n, "藏过道理的盒子"); humAt = t + GodSay("你在搞笑", "藏好了，慢慢找", false); } return false;
                }
                return !wait;

            case "假送礼":   // 说是送东西，扔过来一块冰
                gx += (tx - gx) * k; gy += (ty - gy) * k;
                if (hum == 0) { if (!wait) { hum = 1; humAt = t + GodSay("好的", Any(rnd, "以前是我不对，这个给你", "给你带的，别客气"), false); } return false; }
                if (hum == 1) { if (!wait) { if (!Free3) return true; hum = 2; deedAt = t; hopAt = t; cold = new Food(iceBit ?? (iceBit = Fit(iceImg, 58)), gx, gy - h, f => false); cold.Taken = cold.Held = true; cold.Show(); } return false; }
                if (hum == 2)
                {
                    if (cold == null) return true; q = Math.Min(1, (t - deedAt) / .65); Point m = Mouth; cold.Carry(gx + (m.X - gx) * q, gy - h + (m.Y - gy + h) * q - Math.Sin(Math.PI * q) * 130 * dpi); if (q < 1) return false;
                    cold.Close(); cold = null; hum = 3; Act("冻住", true); SayFile("完了我傻了"); Fond(-3); Feel(-4, "被" + n + "冰了"); Past(n, "拿冰块骗过道理"); humAt = t + 1; return false;
                }
                if (hum == 3) { if (t < humAt) return false; hum = 4; humAt = t + 1 + GodSay("我搞的你好烦 我一点都不烦我可高兴了", "凉快吧", false); return false; } return !wait;
        }
        return true;
    }
    double GodTalk(string words) { hopAt = Now; double s = 1.2 + words.Length * .16; Utter(words, null, s, false); return s; }   // 没有原声的话，只出字
}
