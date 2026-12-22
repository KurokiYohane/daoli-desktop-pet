// 说的道理桌宠：古神为什么来。没有来由就不来，来了先把来由说清楚；两次之间隔够久；有过节才会追人
using System;
using System.Collections.Generic;
using System.Linq;

class Cause { public string Who, Kind, Words, Clip; public double W; public bool Hunt; }

partial class Pet
{
    Cause cause; string lastKind; bool causeSaid; double calmUntil = 90, chaseRest; public string ForceCause; public string WhyCome { get { return cause == null ? null : cause.Kind + "：" + cause.Words; } }
    public double CalmUntil { set { calmUntil = value; } }
    void Rest(double sec) { calmUntil = Math.Max(calmUntil, Now + sec); }   // 刚走一只，过一阵再来下一只
    // ---- 什么时候来：串门有自己的钟，不靠「自己闹」抽签，也不会被小偷顶掉。两个小偷之间至少来过 stealGap 只串门的 ----
    public bool Calls = true;   // 测试用：别的项目不要自己来客人
    double callAt = 45; int guests = 2, stealGap = 2; bool stealPair;   // guests：上个小偷走了以后来过几只　stealPair：下个小偷专挑有客人在的时候来
    double CallWait() { return (70 + set.Every * 35) * (.75 + .5 * rnd.NextDouble()); }   // 闹间隔 1 分钟：约一分三刻一只；5 分钟：约四分钟一只
    void ThiefCame() { guests = 0; stealGap = rnd.Next(2, 5); stealPair = rnd.Next(2) == 0; }
    void CallStep(double t)
    {
        if (!Calls || !set.Gods || t < callAt || t < calmUntil) return;
        if (Busy || !Idle || asleep || Joyful || MenuOpen || Working || Posing || voice.Out.Playing) { callAt = Math.Max(callAt, t + 1); return; }   // 正忙着：等它忙完马上来
        if (!Seen) { callAt = t + 10; return; }   // 你看不到的时候不来，回来了再来
        callAt = t + (Invite() ? CallWait() : 20);
    }
    static string Any(Random r, params string[] s) { return s[r.Next(s.Length)]; }

    // 把每只古神和道理的旧账、眼下的情形过一遍，挑一只最有理由来的
    public List<Cause> Causes()
    {
        List<Cause> all = new List<Cause>(); int hm = Today().Hour * 100 + Today().Minute; bool meal = hm >= 1130 && hm < 1300 || hm >= 1730 && hm < 1900, late = hm >= 2230 || hm < 400, food = Loose() != null; HashSet<string> just = new HashSet<string>(lately.Skip(Math.Max(0, lately.Count - 4)));
        Action<double, God, string, string, string> add = (w, g, kind, clip, words) => all.Add(new Cause { W = w, Who = g.Name, Kind = kind, Clip = clip, Words = words, Hunt = kind == "算账" });
        Fete fete = Fete.On(Today()); string today = Memo.Day(Today()); int paid = fete == null ? 0 : memo.With("拜年 ").Count(k => k.Value == today); HashSet<string> owed = new HashSet<string>(quests.Owed.Select(q => q.Who));
        foreach (God g in table.Gods)
        {
            if (owed.Contains(g.Name) && g.Name != Resident) add(16, g, "道谢", "", Any(rnd, "我托你那事，我都听说了", "办得漂亮，我专程来的"));   // 刚来过也照样再来
            if (just.Contains(g.Name) || g.Name == Resident) continue; Bond b = bonds.Peek(g.Name); string temper = TemperOf(g); double seen = lately.Contains(g.Name) ? .3 : 1;
            if (fete != null && b.Met > 0 && b.Love > -20 && paid < 5 && memo["拜年 " + g.Name] != today) add(7, g, "拜年", "", fete.Name + "好啊");
            if (b.Favor > 0 && set.Drop) add(9, g, "还情", "我们肯定是好兄弟啊", Any(rnd, "上回吃了你的，这个给你带的", "欠你一个盒子，今天还上"));
            if (b.Love >= Bro && set.Drop && CoinDue(g.Name)) add(1, g, "送铜钱", "我们肯定是好兄弟啊", Any(rnd, "铜钱的，专门给你留的", "好东西，别人我都没告诉"));
            if (b.Grudge > 0 && Now > chaseRest && b.Love < 40) add(6, g, "算账", "咱今天就把这事说清楚", Any(rnd, "上回你把我弹飞，这事没完", "可算逮着你了，上回那笔账算算"));
            if (b.Stole > 0 && b.Love > -20 && set.Drop) add(4, g, "还赃", "", Any(rnd, "我来……认个错", "上回那事，我睡不着"));
            if (Mood < 40 && b.Met > 0 && Plain(b)) { if (rnd.Next(2) == 0) add(3, g, "安慰", "兄弟", Any(rnd, "听说你今天不顺，来看看你", "你那边动静不对，我过来看看")); else add(3, g, "看笑话", "", "听说你盒子没了？特地来看看"); }   // 不好不坏的：来安慰还是来看笑话，一半一半
            else if (Mood < 40 && b.Love >= 10 && temper != "暴躁") add(8, g, "安慰", "兄弟", Any(rnd, "听说你今天不顺，来看看你", "你那边动静不对，我过来看看"));
            if (Mood < 40 && b.Love <= -20) add(3, g, "看笑话", "", "听说你盒子没了？特地来看看");
            if (food && temper == "贪吃") add(seen, g, "馋了", "我们吃什么", Any(rnd, "隔着两条街就闻见韭菜味了", "地上那个，有主吗"));
            if (meal && b.Met > 0 && b.Love >= 0) add(2 * seen, g, "蹭饭", "你饿不饿，你要饿就你吃", Any(rnd, "到饭点了，你这儿开饭没", "正好饭点，路过"));
            if (late && b.Met > 0 && b.Love >= 0) add(1.5 * seen, g, "睡不着", "", Any(rnd, "睡不着，看你这儿灯还亮着", "这个点还不睡，我也不睡"));
            if (b.Met >= 2 && b.Love >= 15) add(2 * seen, g, "串门", "兄弟", b.Last == "" ? Any(rnd, "没事，就来坐会儿", "路过，看看你在干嘛") : "上回" + b.Last.Replace("主人", "你家主人").Replace("道理", "你") + "，今天再来坐会儿");
            else if (b.Met > 0 && b.Love > -20) add(.8 * seen, g, "路过", "", Any(rnd, "路过，歇个脚", "借过，马上走"));
            if (b.Met == 0) add(1.2, g, "头回", "", Any(rnd, "头一回来，认认门", "听别的古神说，这儿有个道理"));
        }
        return all;
    }
    // 自己来的古神都走这里：先有来由，再有来客
    public bool Invite(bool wild = false)
    {
        if (!wild && Now < calmUntil) return false; if (!wild && ForceCause == null && SagaDue() && ComeSaga()) return true; List<Cause> all = Causes(); if (ForceCause != null) all.RemoveAll(c => c.Kind != ForceCause); if (all.Count == 0) return false;
        // 先挑来由再挑谁，不然古神越多，「头回」越占便宜
        foreach (Cause c in all) if (c.Kind == lastKind) c.W *= .2;   // 同一种来由别连着来
        IGrouping<string, Cause>[] kinds = all.GroupBy(c => c.Kind).ToArray(); double r = rnd.NextDouble() * kinds.Sum(k => k.Max(c => c.W)); int i = 0; while (i < kinds.Length - 1 && (r -= kinds[i].Max(c => c.W)) > 0) i++;
        Cause[] some = kinds[i].ToArray(); r = rnd.NextDouble() * some.Sum(c => c.W); int j = 0; while (j < some.Length - 1 && (r -= some[j].W) > 0) j++;
        return Come(some[j]);
    }
    bool Come(Cause c) { if (!Summon(c.Who, c.Hunt)) return false; if (c.Kind == "拜年") memo.Mark("拜年 " + c.Who, Today()); cause = c; lastKind = c.Kind; causeSaid = false; return true; }
    // 道理说到它，它就过来问一句
    void Called(string who, bool hunt)
    {
        if (who == null) { Invite(true); return; }
        if (hunt && Now < chaseRest) hunt = false;   // 一刻钟内追过了，就只来问问
        Come(new Cause { Who = who, Kind = hunt ? "听见了" : "喊它", Clip = hunt ? "我并不管你说的有没有道理" : "", Words = hunt ? "你刚才念叨我什么呢？再说一遍" : Any(rnd, "谁喊我？", "你刚喊我了？"), Hunt = hunt });
    }
    // 报完名字，说自己为什么来
    bool SayCause(double t)
    {
        if (cause == null || causeSaid) return false; causeSaid = true;
        talkEnd = t + (cause.Clip == "" || voice.FileOf(cause.Clip) == null ? Utter(cause.Words, null, 1.2 + cause.Words.Length * .16, cause.Hunt, god.Name) : SayAs(cause.Clip, cause.Words, cause.Hunt)) + .3; hopAt = t; return true;
    }
    static bool Plain(Bond b) { return Math.Abs(b.Love) < 20 && b.Grudge == 0; }
    // 铜钱的不能天天收：同一只三天一回，一天一共最多两个
    bool CoinDue(string who) { string day = Memo.Day(Today()), last = memo["送铜钱 " + who]; if (memo.With("送铜钱 ").Count(k => k.Value == day) >= 2) return false; DateTime? d = memo.Date("送铜钱 " + who); return last == null || d == null || (Today().Date - d.Value).TotalDays >= 3; }
    // 聊完先办它来办的那件事
    string Errand()
    {
        if (cause == null) return null; string k = cause.Kind;
        if (k == "拜年") return k; if (k == "送铜钱") return set.Drop ? k : null; if (k == "还情") { Tie.Favor = 0; return "送礼"; } if (k == "还赃" || k == "安慰") return set.Drop ? k : null;
        return k == "看笑话" ? "嘲笑" : k == "馋了" ? "讨吃的" :   // 先开口跟道理讨，不然看着跟来偷的一样
             k == "蹭饭" && set.Drop ? "讨吃的" : null;   // 睡不着的来找它做伴，照样和它玩一样
    }
    // 道理怎么回，先看它来干嘛、交情怎么样；没过节的不会吵到追人
    string Decide()
    {
        string k = cause == null ? "" : cause.Kind;
        if (k == "道谢" || k == "拜年") return "喜欢"; if (k == "还情" || k == "安慰" || k == "还赃") return rnd.Next(4) == 0 ? "阴阳" : "喜欢"; if (k == "看笑话") return "阴阳";
        if (Plain(Tie)) { string even = Roll(rnd.NextDouble, 0, ""); return even == "急眼" && !Hostile ? "阴阳" : even; }   // 交情在零上下：不看心情也不看性格，喜欢和嫌弃一半一半
        if (Tie.Love >= Bro) return rnd.Next(2) == 0 ? "互相喜欢" : "喜欢"; string f = Roll(rnd.NextDouble, (int)Clamp(Tie.Love + Mood - 55, -100, 100), Temper);
        return f == "急眼" && !Hostile ? "阴阳" : f;
    }
    public void TestSky(double t, double dt) { MoodStep(t, dt, false); } public void ResetSky() { Mood = 55; sky = 0; skyAt = -1; for (int i = 0; i < 3; i++) been[i] = 0; }
    public string TestHuman(string who) { god = table.Gods.First(g => g.Name == who); return PickHuman(); }
    public string TestDecide(string who) { god = table.Gods.First(g => g.Name == who); return Decide(); } public void SetMood(double v) { Mood = v; } public void TestFeel(double d, string why) { Feel(d, why); }   // 测试用
    bool Hostile { get { return Now > chaseRest && (Tie.Grudge > 0 || Tie.Love <= -20 || Temper == "暴躁" && Tie.Love < 20); } }
    void Past(string who, string what) { Bond b = bonds.Get(who); b.Last = what; b.Day = Today().ToString("MM-dd"); }   // 上回出了什么事：下次来会提，也讲给 AI 听
}
