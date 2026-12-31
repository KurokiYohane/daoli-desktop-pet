// 说的道理桌宠：委托。来串门的古神托你办件小事，办成了它下回来的时候谢你；道理自己每天也有一个心愿。货币从此不全靠抽奖
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

// 一种委托：数哪件事、要几次、开口怎么说
class Job
{
    public string Kind, Event, Say, Brief, Thanks; public int Low, High, Each = 1; public bool Foe, Mine;   // Each：凑整　Foe：和道理不对付的才会提　Mine：道理自己的心愿
    // Event 里的 * 换成目标。Say 是古神的原话，Brief 写在动物园里
    public static readonly Job[] All = {
        new Job { Kind = "听琴", Event = "弹音", Low = 40, High = 90, Each = 10, Say = "你给我弹点，嘟嘟嘟的也行，原曲不使用", Brief = "弹 {n} 个音给它听", Thanks = "好听，我倒着又听了一遍" },
        new Job { Kind = "护盒", Event = "打跑小偷", Low = 1, High = 3, Say = "最近偷盒子的一个比一个嘴快，你去打跑几个", Brief = "打跑 {n} 个小偷", Thanks = "漂亮，跑的那声哇袄我采样了" },
        new Job { Kind = "请客", Event = "喂古神", Low = 2, High = 4, Say = "园里都说缺营养，这一块你给补补", Brief = "拿盒子喂古神 {n} 次", Thanks = "营养补上了，国民都说你这人能处" },
        new Job { Kind = "找人", Event = "见:*", Low = 1, High = 1, Say = "{他}好几天没投稿了，来你这儿的话替我看看它脸还圆不圆", Brief = "等{他}来一趟，或者请它来", Thanks = "圆就行，扁了还得重新投影" },
        new Job { Kind = "捎礼", Event = "送礼:*", Low = 1, High = 1, Say = "我跟{他}说「你调的是牛魔」，它当真了，你替我送份礼", Brief = "在图鉴里给{他}送一份礼", Thanks = "收了？行，那我继续说它是牛魔" },
        new Job { Kind = "劝和", Event = "喂:*", Low = 1, High = 1, Say = "我说{他}调的是牛魔，它当真了，你喂它个盒子，就说我说的「你喜欢我」", Brief = "拿盒子喂一次{他}", Thanks = "它接了句「我喜欢你」？成了，演三十秒去" },
        new Job { Kind = "陪干活", Event = "干活分钟", Low = 25, High = 60, Each = 5, Say = "我跟弹幕吹牛，说我认识个人干活不带停的，你别让我白给", Brief = "开工，干满 {n} 分钟", Thanks = "牛没吹破，各位学到了没有" },
        new Job { Kind = "手气", Event = "中奖", Low = 1, High = 2, Say = "我 all in 你能中奖，你可别寄了", Brief = "喂道理抽奖，中 {n} 次", Thanks = "中了中了！欧西给！" },
        new Job { Kind = "摸头", Event = "摸:*", Low = 1, High = 2, Say = "{他}红温一整天了，你替我摸摸，降降温", Brief = "鼠标来回蹭{他} {n} 次", Thanks = "退了退了，就是手感有点油" },
        new Job { Kind = "登高", Event = "坐上窗口", Low = 1, High = 2, Say = "我缺个 PV 背景，你把道理摆高点，我绕着拍", Brief = "把道理放到窗口上坐 {n} 次", Thanks = "拍到了，原图不使用，就用这张" },
        new Job { Kind = "戳它", Event = "点它", Low = 40, High = 100, Each = 10, Foe = true, Say = "道理上回惹我了，你替我多戳它几下", Brief = "戳道理 {n} 下", Thanks = "听说它让你戳得不行，解气" },
        new Job { Kind = "扔它", Event = "扔它", Low = 3, High = 6, Foe = true, Say = "我看道理那张脸来气，你给它来个飞头蛮", Brief = "扔道理 {n} 次", Thanks = "飞得好，倒着看更好" },
        new Job { Kind = "看菜", Event = "收菜", Low = 3, High = 6, Say = "你那地里到底种的什么，熟了能哇袄吗，收点我看看", Brief = "从花盆里收 {n} 份菜", Thanks = "看见了，它也看见我了" },
        new Job { Kind = "尝菜", Event = "请客吃饭", Low = 1, High = 2, Say = "都说你做的饭是答辩，端一盘出去，我听个响", Brief = "给来串门的端 {n} 盘菜", Thanks = "没人说是答辩，说的是「有想法」" },
        new Job { Kind = "研究", Event = "新菜", Low = 1, High = 1, Say = "你就不能炼点没人炼过的吗，整点抽象的", Brief = "试出 {n} 道新菜", Thanks = "这菜名我得倒着念才念得顺" },
        new Job { Kind = "押擂", Event = "擂台赢了", Low = 1, High = 3, Say = "我参加 ottomania，缺个手快的，你替我打几首", Brief = "打歌赢 {n} 首", Thanks = "过审了！简介里写你名字，字很小" },
        new Job { Kind = "代购", Event = "买东西", Low = 1, High = 3, Say = "我去小卖部问了八样，掌柜回了我八句「ないです」。你脸熟，你去", Brief = "在小卖部买 {n} 样东西", Thanks = "你买得到我买不到，这店看脸的吧" },
        new Job { Kind = "磨货", Event = "磨出货", Low = 1, High = 1, Say = "掌柜说没有，我不信。你去磨她，磨到她弯腰", Brief = "把小卖部说没有的货磨出来 {n} 样", Thanks = "我就说柜台底下有！" },
        new Job { Kind = "想吃铜钱", Event = "铜钱盒子", Low = 1, High = 1, Mine = true, Say = "我缺的营养这一块，得铜钱的才补得上", Brief = "让道理吃到 1 个铜钱盒子", Thanks = "补上了，就是硌牙" },
        new Job { Kind = "想听琴", Event = "弹音", Low = 30, High = 60, Each = 10, Mine = true, Say = "今天想听你弹琴，弹错了我就说是新调的", Brief = "弹 {n} 个音给道理听", Thanks = "弹错七个，我给调成鼓点了" },
        new Job { Kind = "想见人", Event = "见:*", Low = 1, High = 1, Mine = true, Say = "我想{他}了，就一句话的事，你别让我演三十秒", Brief = "等{他}来，或者请它来", Thanks = "来了就行，我喜欢你，你喜欢我，散会" },
        new Job { Kind = "想吃饱", Event = "喂它", Low = 3, High = 5, Mine = true, Say = "今天能不能别漏，我要吃顿全的", Brief = "喂道理 {n} 个盒子", Thanks = "没漏，我数了，倒着数也没漏" },
        new Job { Kind = "想清静", Event = "请走古神", Low = 1, High = 2, Mine = true, Say = "今天谁来带节奏都不见，你帮我请走几个", Brief = "右键请走 {n} 只古神", Thanks = "清净了。怎么没人骂我，有点不习惯" },
        new Job { Kind = "想赢", Event = "中奖", Low = 1, High = 2, Mine = true, Say = "今天手感热，这把 all in", Brief = "喂道理抽奖，中 {n} 次", Thanks = "看见没，All in，倒着念是没有" },
        new Job { Kind = "想干活", Event = "干活分钟", Low = 25, High = 50, Each = 5, Mine = true, Say = "你今天开个工，我给你当指挥，运筹帷幄那种", Brief = "开工，干满 {n} 分钟", Thanks = "指挥完了，主要是我指挥得好" },
        new Job { Kind = "想吃热的", Event = "吃你做的", Low = 1, High = 1, Mine = true, Say = "盒子吃腻了，你炼点东西给我尝尝，答辩也行", Brief = "做一盘菜给道理吃", Thanks = "热的，烫脸，我脸大，烫了一片" },
        new Job { Kind = "想吃甜的", Event = "买东西", Low = 1, High = 2, Mine = true, Say = "掌柜那儿有巧克力，我闻见了，隔着三个页面闻见的", Brief = "在小卖部买 {n} 样东西", Thanks = "甜的，倒着吃也是甜的" },
        new Job { Kind = "想看打架", Event = "擂台赢了", Low = 1, High = 2, Mine = true, Say = "今天想听你打歌，我给你和声，嘟嘟嘟那种", Brief = "打歌赢 {n} 首", Thanks = "好听，我听着像我" },
        new Job { Kind = "想热闹", Event = "群里说话", Low = 2, High = 4, Mine = true, Say = "群里没人带节奏，太冷清了，你去说两句", Brief = "在动物园群里说 {n} 句话", Thanks = "热闹了，就是带的是我的节奏" } };
    public static Job Of(string kind) { return All.FirstOrDefault(j => j.Kind == kind); }
}

class Quest
{
    public string Kind, Who, Him = "", Day, DoneDay = ""; public int Need, Have, Pay, PayKind; public bool Done { get { return Have >= Need; } } public bool Mine { get { return Who == Quests.Me; } }
    public Job Job { get { return Job.Of(Kind); } }
    public string Event { get { return Job.Event.Replace("*", Him); } }
    string Fill(string s) { return s.Replace("{他}", Him).Replace("{n}", Need.ToString()); }
    public string Say { get { return Fill(Job.Say); } }
    public string Brief { get { return Fill(Job.Brief); } }
    public string Thanks { get { return Fill(Job.Thanks); } }
}

class Quests
{
    public const string Me = "道理"; public const int Most = 3, Life = 3; readonly string path; bool dirty; public readonly List<Quest> All = new List<Quest>();   // 最多同时接三件，三天没办成就算了，不扣什么
    public Quests(string path)
    {
        this.path = path; Disk.Flush(); Disk.Mend(path); if (path == null || !File.Exists(path)) return;
        try
        {
            foreach (string s in File.ReadAllLines(path))
            {
                string[] p = s.TrimStart('\uFEFF').Split('|'); int need, have, pay, kind; if (p.Length != 9 || Job.Of(p[0]) == null || !int.TryParse(p[4], out need) || !int.TryParse(p[5], out have) || !int.TryParse(p[6], out pay) || !int.TryParse(p[7], out kind) || kind < 0 || kind > 3) continue;
                All.Add(new Quest { Kind = p[0], Who = p[1], Him = p[2], Day = p[3], Need = Math.Max(1, need), Have = have, Pay = Math.Max(0, Math.Min(200, pay)), PayKind = kind, DoneDay = p[8] });
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    public Quest[] Open { get { return All.Where(q => !q.Done).ToArray(); } }
    public Quest[] Owed { get { return All.Where(q => q.Done).ToArray(); } }   // 办成了，还没来谢的
    public void Add(Quest q) { All.Add(q); dirty = true; }
    public void Drop(Quest q) { All.Remove(q); dirty = true; }
    // 出了一件事，看看哪几件委托往前走。返回刚办成的
    public Quest[] On(string e, int n, DateTime day)
    {
        List<Quest> done = new List<Quest>(); foreach (Quest q in All) { if (q.Done || q.Event != e) continue; q.Have = Math.Min(q.Need, q.Have + n); dirty = true; if (q.Done) { q.DoneDay = Memo.Day(day); done.Add(q); } } return done.ToArray();
    }
    public Quest[] Expire(DateTime day)
    {
        Quest[] old = All.Where(q => !q.Done && (q.Mine ? q.Day != Memo.Day(day) : string.CompareOrdinal(q.Day, Memo.Day(day.AddDays(-Life))) <= 0)).ToArray(); foreach (Quest q in old) Drop(q); return old;
    }
    public void Save()
    {
        if (path == null || !dirty) return;
        try { Disk.Later(path, All.Select(q => string.Join("|", new[] { q.Kind, q.Who, q.Him, q.Day, q.Need.ToString(), q.Have.ToString(), q.Pay.ToString(), q.PayKind.ToString(), q.DoneDay })).ToArray(), Encoding.UTF8); dirty = false; }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

partial class Pet
{
    public Quests quests; Quest offered; double questAt = 40; public string ForceJob;   // ForceJob：测试用
    static readonly string[] Street = { "托事", "谢礼", "捎信", "剧情", "拜年", "帮浇", "拔菜" };

    // 每件事都从这儿过一遍：委托、奖状。日记记一笔就会到这里
    void Counted(string e, int n)
    {
        if (quests == null) return; Tally(e, n); GroupHears(e);
        foreach (Quest q in quests.On(e, n, Today())) QuestDone(q); quests.Save();
    }
    public void Counts(string e, int n) { Counted(e, n); }   // 测试用
    void QuestDone(Quest q)
    {
        diary.Add(q.Mine ? "心愿成了" : "办成委托", Now); if (q.Mine) { After(2.5, () => PayMine(q)); return; }
        if (q.Job.Kind == "捎礼") Between(q.Who, q.Him, 18, q.Who + "托你给" + q.Him + "送了礼，俩人和好了"); else if (q.Job.Kind == "劝和") Between(q.Who, q.Him, 35, q.Who + "跟" + q.Him + "让你给劝和了");
        if (guest != null && god.Name == q.Who && visit == 8) plan.Enqueue("谢礼"); else if (callAt > Now + 60) callAt = Now + 30 + rnd.Next(30);   // 听见信儿就往这儿赶
        After(1.5, () => { if (!Idle || Sulking || bubble.Active(Now)) return; bubble.Say(q.Who + "托的事办成了", Now, 2.6, false); });
    }
    void Pocket(int kind, int n) { memo.Count("货币 " + Purse.Names[kind], n); memo.Save(); }
    // 道理自己的心愿：当场就高兴，从床底下翻点东西给你
    void PayMine(Quest q)
    {
        if (!quests.All.Contains(q)) return; quests.Drop(q); quests.Save(); Pocket(q.PayKind, q.Pay); Feel(14, "心愿成了"); if (Leaving || !Idle || Sulking) return;
        Tell(new Script { When = "心愿成了", Raw = "心愿 " + q.Kind, Says = new List<Seg> { new Seg { Text = q.Thanks, Acts = new[] { "跳" } }, new Seg { Text = "轮椅底下翻出来 " + q.Pay + " 个" + Purse.Names[q.PayKind] + "，归你了" } } }, true);
    }
    // 真的付钱。crowd：人来不了，托别人捎的
    void PayQuest(Quest q, bool byPost)
    {
        if (!quests.All.Contains(q)) return; quests.Drop(q); quests.Save(); Pocket(q.PayKind, q.Pay); Bond b = bonds.Get(q.Who); if (!byPost) b.Grudge = 0; Love(q.Who, q.Job.Foe ? 8 : 12); Past(q.Who, "托主人办的事办成了，来道过谢"); bonds.Save();
        if (byPost && Idle && !Sulking) Tell(new Script { When = "捎来谢礼", Raw = "捎来谢礼", Says = new List<Seg> { new Seg { Text = q.Who + "来不了，托人捎来 " + q.Pay + " 个" + Purse.Names[q.PayKind], Acts = new[] { "跳" } }, new Seg { Text = "我一个没留，真的，你数数" } } }, true);
    }

    void QuestStep(double t)
    {
        if (t < questAt) return; questAt = t + 20; DateTime now = Today(); string day = Memo.Day(now);
        foreach (Quest q in quests.Expire(now)) if (!q.Mine) Past(q.Who, "托主人办事，没等着信儿");
        Quest late = quests.Owed.FirstOrDefault(q => !q.Mine && q.DoneDay != "" && q.DoneDay != day && (guest == null || god.Name != q.Who)); if (late != null && Idle && !voice.Out.Playing && Free() && !Working) PayQuest(late, true);   // 隔天了还没来：托人捎到
        foreach (Quest q in quests.Owed.Where(q => q.Mine).ToArray()) PayMine(q);   // 上回关得太快没领着的
        if (Memo.Minute(now) >= 0 && memo["心愿"] != day && set.Fuss && Idle && !asleep && !Working && !Sulking && !Posing && !senses.Away && !voice.Out.Playing && guest == null && Free() && t > 90) Wish(day);
        quests.Save();
    }
    public bool Wish(string day)
    {
        Job[] can = Job.All.Where(j => j.Mine && (ForceJob == null || j.Kind == ForceJob) && (j.Kind == "想见人" ? Loved().Length > 0 && set.Gods : j.Kind == "想清静" ? set.Gods && Mood < 45 : j.Kind == "想吃铜钱" || j.Kind == "想吃饱" || j.Kind == "想赢" ? set.Drop : true)).ToArray(); if (can.Length == 0) return false;
        Quest q = Make(can[rnd.Next(can.Length)], Quests.Me, day); if (q == null) return false; memo["心愿"] = day; memo.Save(); quests.Add(q); quests.Save();
        return Tell(new Script { When = "心愿", Raw = "心愿 " + q.Kind, Says = new List<Seg> { new Seg { Text = q.Say, Acts = new[] { "扭" } }, new Seg { Text = Any(rnd, "办成了有赏，记在动物园里了", "不勉强啊，就是说说，记本子上了", "动物园里写着呢，别装没看见") } } }, true);
    }
    string[] Loved() { return bonds.All.Where(k => k.Value.Love >= 15 && k.Key != Resident && table.Gods.Any(g => g.Name == k.Key)).Select(k => k.Key).ToArray(); }
    Quest Make(Job j, string who, string day)
    {
        string him = ""; if ((j.Event + j.Say).Contains("*") || j.Say.Contains("{他}"))
        {
            string[] can = j.Mine ? Loved() : table.Gods.Select(g => g.Name).Where(n => n != who && n != Resident && (j.Kind == "劝和" ? Link(who, n) == "冤家" : j.Kind == "捎礼" ? bonds.Peek(n).Met > 0 && TieOf(who, n) > 0 : j.Kind == "摸头" ? bonds.Peek(n).Love >= 0 && bonds.Peek(n).Met > 0 : Link(who, n) != null && Link(who, n) != "冤家")).ToArray();
            if (can.Length == 0) return null; him = can[rnd.Next(can.Length)];
        }
        int need = j.Low + rnd.Next((j.High - j.Low) / j.Each + 1) * j.Each; double hard = (double)(need - j.Low + 1) / (j.High - j.Low + 1); int pay = j.Mine ? 15 + rnd.Next(11) : 25 + (int)(hard * 15) + rnd.Next(11) + (j.Kind == "捎礼" || j.Kind == "劝和" ? 20 : 0);
        return new Quest { Kind = j.Kind, Who = who, Him = him, Day = day, Need = need, Pay = pay, PayKind = rnd.Next(4) };
    }
    // 串门的有没有事要托：一天最多开口四次，手上满三件就不再提
    string StreetErrand()
    {
        if (quests == null || cause != null && (cause.Kind == "剧情" || cause.Kind == "拜年")) return null; string n = god.Name, day = Memo.Day(Today());
        if (quests.Owed.Any(q => q.Who == n)) return "谢礼"; string farm = FarmErrand(); if (farm != null) return farm;
        string[] v = (memo["托事"] ?? "").Split(' '); int did; if (v.Length != 2 || v[0] != day || !int.TryParse(v[1], out did)) did = 0;
        if ((ForceJob != null || did < 4 && rnd.Next(100) < 45) && quests.Open.Count(q => !q.Mine) < Quests.Most && !quests.Open.Any(q => q.Who == n))
        {
            int love = Tie.Love; Job[] can = Job.All.Where(j => !j.Mine && (ForceJob != null ? j.Kind == ForceJob : (j.Foe ? love <= -10 : love > -20) && !quests.Open.Any(q => q.Kind == j.Kind)) && (set.Drop || j.Kind != "护盒" && j.Kind != "请客" && j.Kind != "手气" && j.Kind != "劝和") && (set.Sit || j.Kind != "登高")).ToArray();
            for (int i = 0; i < 6 && can.Length > 0; i++) { offered = Make(can[rnd.Next(can.Length)], n, day); if (offered != null) { memo["托事"] = day + " " + (did + 1); return "托事"; } }
        }
        return Hearsay(n) != null && rnd.Next(100) < 60 ? "捎信" : null;
    }

    News rumor; int streetN; double streetAt;
    // 街坊那几样都站着说，说完再走
    bool StreetStep(string what, double t, double p, double dt, double tx, double ty)
    {
        double k = Math.Min(1, dt * 5); gx += (tx - gx) * k; gy += (ty - gy) * k; string n = god.Name; if (!didIt) { didIt = true; streetN = 0; streetAt = t + .4; if (what == "剧情") SagaBegin(); }
        if (what == "剧情") return SagaStep(t, p); if (what == "帮浇" || what == "拔菜") return p > 40 || FarmAct(what, t, dt, ty); if (t < streetAt || Asking || voice.Out.Playing && t < streetAt + 5 || script.Count > 0 && t < streetAt + 8) return p > 60; int s = streetN++; bool free = !down && !Flying && !Leaving;
        if (what == "托事")
        {
            if (offered == null || offered.Who != n) return true;
            if (s == 0) { hopAt = t; streetAt = t + Utter(offered.Say, null, 1.6 + offered.Say.Length * .13, false, n); return false; }
            if (s == 1) { Quest q = offered; AskYou(n + "：" + q.Brief + "，谢你 " + q.Pay + " 个" + Purse.Names[q.PayKind], new[] { "行，包我身上", "没空" }, 0, i => { offered = null; if (i == 0) { quests.Add(q); quests.Save(); diary.Add("接了委托", Now); hopAt = Now; Utter(Any(rnd, "好汉！等你信儿", "行，封你个临时将军", "够意思，我先冲刺回去等"), null, 2, false, n); } else Utter(Any(rnd, "无所谓的，寄了", "行吧，你的想法是对的"), null, 1.8, false, n); }); streetAt = t + .5; return false; }
            if (s == 2) { streetAt = t + 1.6; if (free && quests.Open.Any(q => q.Who == n) && rnd.Next(2) == 0) streetAt = t + Answer("有点实力", Any(rnd, "托你不托我，看不起谁呢", "这活我也能干，就是缺手，欧内的那种", "接了就别鸽，合作单品最怕鸽"), "扭"); return false; }
            return true;
        }
        if (what == "谢礼")
        {
            Quest q = quests.Owed.FirstOrDefault(x => x.Who == n); if (s == 0 && q == null) return true;
            if (s == 0) { hopAt = t; Quest due = q; streetAt = t + Utter(q.Thanks, null, 1.6 + q.Thanks.Length * .13, false, n); After(streetAt - t, () => { PayQuest(due, false); if (guest != null && god.Name == n) Utter("这 " + due.Pay + " 个" + Purse.Names[due.PayKind] + "你拿着", null, 2.2, false, n); if (set.Drop && rnd.Next(3) == 0 && guest != null && !down && !Leaving) Give(gx, gy - guest.H, due.Pay >= 50, n, () => Act("跳", true)); }); streetAt += 3; return false; }
            if (s == 1 && free) { streetAt = t + Answer("好的", Any(rnd, "我也出力了，我嘟了两声", "见者有份，倒着见的也算", "下回漏我一份，我也补营养"), "扭"); return false; } return true;
        }
        if (what == "捎信")
        {
            if (s == 0) { rumor = Hearsay(n); if (rumor == null) return true; town.Tell(rumor); town.Save(); hopAt = t; string w = Any(rnd, "今天来给大家说点想听的，", "弹幕都刷疯了，", "园里都传遍了，") + rumor.Text; streetAt = t + Utter(w, null, 2 + w.Length * .13, false, n); return false; }
            if (s == 1 && free) { bool mate1 = bonds.Peek(rumor.A).Love >= 30 || bonds.Peek(rumor.B).Love >= 30; streetAt = t + Answer(rumor.Change < 0 ? "闹呢" : "绝了", rumor.Change < 0 ? mate1 ? Any(rnd, "那是我哥们，它说的都是道理", "回头你去评评理，我负责和声") : Any(rnd, "细说，倒着说也行", "吵起来没？我录个采样", "这素材好，别浪费") : Any(rnd, "就一句话的事，它们演这么久", "绝了，我怎么没赶上", "行，都挺好，就我缺营养"), "扭"); return false; } return true;
        }
        if (what == "拜年") { if (s == 0) { Fete f = Fete.On(Today()); if (f == null) return true; hopAt = t; int kind = rnd.Next(4), pay = 8 + rnd.Next(13); streetAt = t + Utter(f.Guest, null, 2.2, false, n); After(streetAt - t, () => { Pocket(kind, pay); if (guest != null && god.Name == n) Utter("一点心意，" + pay + " 个" + Purse.Names[kind], null, 2, false, n); }); streetAt += 2.4; Fond(6); Past(n, f.Name + "来拜访过"); return false; } return true; }
        return true;
    }
    string QuestBrief()
    {
        Quest[] o = quests.Open, d = quests.Owed; if (o.Length + d.Length == 0) return ""; return "\n主人手上的委托（记在动物园里，可以催，可以邀功）：" + string.Join("；", o.Select(q => (q.Mine ? "你自己的心愿：" : q.Who + "托的：") + q.Brief + "，现在 " + q.Have + "/" + q.Need).Concat(d.Select(q => q.Who + "托的办成了，还没来谢")).ToArray()) + "。";
    }
}
