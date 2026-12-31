// 说的道理桌宠：奖状和过节。认证是一起干过的事攒出来的，不用刻意去凑
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

class Badge
{
    public string Name, How, Event; public int Need; public Func<Pet, int> Count;
    static Badge B(string name, string how, string e, int n) { return new Badge { Name = name, How = how, Event = e, Need = n }; }
    static Badge B(string name, string how, Func<Pet, int> count, int n) { return new Badge { Name = name, How = how, Count = count, Need = n }; }
    const int Dishes1 = 29;   // 菜谱一共几道，自测会对
    public static readonly Badge[] All = {
        B("手欠", "戳道理 100 下", "点它", 100), B("键盘下岗", "戳道理 3000 下", "点它", 3000), B("脸都戳平了", "戳道理 20000 下，它还在笑", "点它", 20000),
        B("营养补给员", "喂道理 10 个盒子", "喂它", 10), B("食堂大妈", "喂道理 200 个盒子", "喂它", 200), B("撑着了", "把道理喂撑 5 回", "撑了", 5), B("咬着硌牙", "让道理吃到 5 个铜钱盒子", "铜钱盒子", 5),
        B("手气王", "中奖 10 次", "中奖", 10), B("纯白给", "没中 30 次，纯白给", "没中", 30),
        B("飞头蛮", "扔道理 50 次", "扔它", 50), B("接得住", "半空接住道理 10 次", "接住", 10), B("抓到你了", "抓到躲鼠标的道理 5 次", "抓到", 5), B("我的原子弹回来辣", "请道理吃 3 颗原子弹", "挨炸", 3),
        B("房管", "打跑 5 个小偷", "打跑小偷", 5), B("超级房管", "打跑 50 个小偷", "打跑小偷", 50), B("缺的营养这一块", "被偷 30 个盒子", "被偷", 30), B("别追啦", "替道理赶走追它的古神 3 次", "帮忙赶走", 3),
        B("嘟乐器入门", "弹 200 个音", "弹音", 200), B("鞍山音阶", "弹 3000 个音", "弹音", 3000), B("原曲不使用", "弹完 10 曲", "弹完一曲", 10),
        B("开工大吉", "陪你干满 60 分钟", "干活分钟", 60), B("指挥圣经", "陪你干满 3000 分钟", "干活分钟", 3000), B("监工", "帮你盯完 5 回", "盯完了", 5), B("打工人", "道理出门打工 10 趟", "打工回来", 10), B("原图不使用", "坐上窗口 20 次", "坐上窗口", 20),
        B("接单的", "办成 1 单", "办成委托", 1), B("吉吉国劳模", "办成 15 单", "办成委托", 15), B("吉吉国宰相", "办成 60 单", "办成委托", 60), B("心想事成", "圆了道理 7 个心愿", "心愿成了", 7), B("追更的", "看完 3 出小剧场", "看完一出", 3), B("含冰量超标", "看完 12 出小剧场", "看完一出", 12),
        B("种米诺的", "收 10 份菜", "收菜", 10), B("韭菜大户", "收 150 份菜", "收菜", 150), B("掌勺的", "做 10 盘菜", "做菜", 10), B("满汉全席", "菜谱全试出来", p => p.Recipes, Dishes1), B("请客专业户", "端 15 盘菜给客人", "请客吃饭", 15),
        B("初投稿", "赢 1 首", "擂台赢了", 1), B("音游曲大户", "赢 60 首", "擂台赢了", 60), B("无所谓的，寄了", "输 20 首", "擂台输了", 20), B("带节奏的", "在动物园群说 50 句", "群里说话", 50), B("手速", "抢到 10 个红包", "抢红包", 10),
        B("动物园散客", "见过 10 种古神", p => p.Met, 10), B("动物园年票", "见过 50 种古神", p => p.Met, 50), B("动物园园长", "见过 100 种古神", p => p.Met, 100), B("好汉", "有 1 个铁哥们", p => p.Bros, 1), B("欧内的手", "有 3 个铁哥们", p => p.Bros, 3), B("人缘", "有 10 个挺熟的", p => p.Friends, 10), B("全网对线", "同时有 5 个仇人", p => p.Foes, 5),
        B("一周", "认识 7 天", p => p.KnownDays, 7), B("百日", "认识 100 天", p => p.KnownDays, 100), B("一整年", "认识 365 天", p => p.KnownDays, 365), B("换皮肤的", "柜子里有 5 件行头", p => p.Closet, 5),
        B("说的道理", "评理 10 回", "评理", 10), B("古神语翻译官", "翻译 10 句古神语", "翻译古神语", 10), B("愉悦送走", "吹唢呐送走尊尼 3 回", "送走尊尼", 3),
        B("ないです", "听掌柜说 30 回没有", "听说没有", 30), B("柜台底下有货", "从掌柜那儿磨出 5 回货", "磨出货", 5), B("老主顾", "在小卖部买 20 样东西", "买东西", 20), B("自家人", "在小卖部买 60 样东西", "买东西", 60), B("掌柜的饭友", "请掌柜吃 7 盘菜", "喂掌柜", 7),
        // 下面这些没有数可数，撞上了才有
        B("营养补上了", "《漏了一个韭菜盒子》讨回公道", "", 0), B("你调的是牛魔", "听完《你调的是牛魔》", "", 0), B("原曲不使用达人", "《原曲不使用》结案", "", 0), B("尊尼认证", "把带节奏的带成了自己人", "", 0), B("嘟乐器大师", "找到半夜嘟嘟嘟的那位", "", 0), B("栗理同源", "《浮夸倒着放》里认了亲", "", 0), B("小炮跳脸", "过完一个跳脸节", "", 0), B("吉吉国将军", "陪三岁的国王视察完", "", 0), B("好汉语八级", "古神语四级考完了", "", 0), B("轮椅认主", "轮椅自己找到了家", "", 0),
        B("补档成功", "补档重打赢回来", "", 0), B("听完鸟加了", "一首打到 97% 以上", "", 0), B("鬼叫突脸", "一口气打出 100 连", "", 0), B("房管发放处", "给带节奏的发了房管", "", 0),
        B("补上了", "种出了缺的那块营养", "", 0), B("答辩大师", "端出来一盘答辩", "", 0), B("抓住它的胃", "端菜端到它心坎上", "", 0), B("大调特调", "连赢 5 首", "", 0), B("一个没漏", "整首一个头都没漏", "", 0), B("球极投影", "赢对面不到 1%", "", 0), B("神中神", "打到「原曲不使用」段", "", 0), B("古神代中的元神", "打到古神段", "", 0), B("散财童子", "发了 10 个红包", "", 0),
        B("曲奇检定", "掌柜的题答对 50 道", "考对", 50), B("开抽屉的", "猜中 30 回抽屉", "猜中抽屉", 30), B("砍到骨头", "跟掌柜谈妥 10 回价", "谈妥", 10), B("第九泡", "把⑨番茶喝到第九泡", "喝到第九泡", 1), B("店里看戏的", "看完 20 出店里小剧场", "看店里戏", 20), B("菓子工房供货商", "卖给掌柜 10 批菜", "供货", 10), B("请你出去", "把掌柜戳到拉卷帘门", "", 0),
        B("护菜先锋", "《韭菜地风波》里人赃俱获", "", 0), B("押运官", "《ottomania开幕前夜》保住了压轴", "", 0), B("点灯人", "《谁把灯关了》里给黑影找了份工", "", 0),
        B("和事佬", "看着两只古神成了好友", "", 0), B("吃瓜", "看着两只古神闹翻", "", 0), B("一块过节", "过节那天跟道理在一起", "", 0) };
}

// 过节：「节日.txt」
class Fete
{
    public string Name, Guest; public string[] Says; public int Gift; string solar; int lm, ld;
    static List<Fete> all; static readonly ChineseLunisolarCalendar moon = new ChineseLunisolarCalendar();
    public static List<Fete> All { get { if (all == null) { all = new List<Fete>(); try { string f = Path.Combine(Program.Dir, "节日.txt"); if (File.Exists(f)) all = File.ReadAllLines(f).Select(Parse).Where(x => x != null).ToList(); } catch (IOException) { } } return all; } }
    public static Fete Parse(string raw)
    {
        Match m = Regex.Match(raw.Trim('\uFEFF', ' '), @"^(农)?(\d{1,2})-(\d{1,2}|末)\s+(\S+)\s*=\s*([^|]+)\|([^|]+)\|\s*(\d{1,3})\s*$"); if (!m.Success) return null; int mo = int.Parse(m.Groups[2].Value), da = m.Groups[3].Value == "末" ? 0 : int.Parse(m.Groups[3].Value);
        Fete f = new Fete { Name = m.Groups[4].Value, Says = Regex.Split(m.Groups[5].Value.Trim(), @"\s+>\s+"), Guest = m.Groups[6].Value.Trim(), Gift = int.Parse(m.Groups[7].Value) }; if (m.Groups[1].Success) { f.lm = mo; f.ld = da; } else f.solar = mo.ToString("00") + "-" + da.ToString("00"); return f;
    }
    // 农历几月几号。闰月不算；除夕看第二天是不是初一
    public static int[] Lunar(DateTime d) { if (d < moon.MinSupportedDateTime || d > moon.MaxSupportedDateTime) return new[] { 0, 0 }; int y = moon.GetYear(d), m = moon.GetMonth(d), leap = moon.GetLeapMonth(y); if (leap > 0 && m == leap) return new[] { 0, 0 }; return new[] { leap > 0 && m > leap ? m - 1 : m, moon.GetDayOfMonth(d) }; }
    public bool Fits(DateTime d) { if (solar != null) return d.ToString("MM-dd", CultureInfo.InvariantCulture) == solar; if (ld == 0) { int[] n = Lunar(d.Date.AddDays(1)); return n[0] == lm % 12 + 1 && n[1] == 1; } int[] k = Lunar(d.Date); return k[0] == lm && k[1] == ld; }
    public static Fete On(DateTime d) { return All.FirstOrDefault(f => f.Fits(d)); }
}

partial class Pet
{
    public int Met { get { return bonds.All.Count(k => k.Value.Met > 0 || k.Value.Saw); } } public int Bros { get { return bonds.All.Count(k => k.Value.Love >= Bro); } } public int Friends { get { return bonds.All.Count(k => k.Value.Love >= Pally); } } public int Foes { get { return bonds.All.Count(k => k.Value.Love <= -20); } } public int Closet { get { return memo.With("行头 ").Length; } }
    int Tallied(string e) { int v; return int.TryParse(memo["共 " + e] ?? "0", out v) ? v : 0; }
    public int Lifetime9(string e) { return Lifetime(e); } int Lifetime(string e) { return Math.Max(diary.Total(e), Tallied(e)); }
    public int Has(Badge b) { return b.Need == 0 ? HasMedal(b.Name) ? 1 : 0 : b.Count != null ? b.Count(this) : Lifetime(b.Event); }
    public bool HasMedal(string name) { return memo["奖状 " + name] != null; }
    public int Medals { get { return memo.With("奖状 ").Length; } }
    void Tally(string e, int n)
    {
        if (e == "弹音") memo.Count("共 弹音", n); foreach (Badge b in Badge.All) if (b.Need > 0 && b.Event == e && !HasMedal(b.Name) && Lifetime(e) >= b.Need) Medal(b.Name);
    }
    readonly Queue<string> medals = new Queue<string>(); double medalAt = 30; bool medalFirst = true;
    void Medal(string name)
    {
        if (name.StartsWith("街坊：")) name = name.EndsWith("闹翻") ? "吃瓜" : "和事佬"; if (HasMedal(name) || !Badge.All.Any(b => b.Name == name)) return; memo.Mark("奖状 " + name, Today()); medals.Enqueue(name); Pocket(rnd.Next(4), 10);
    }
    // 闲下来再念，一次念一张。老用户头一回开新版，一下子补一堆，就合起来说一句
    void MedalStep(double t)
    {
        if (t < medalAt) return; medalAt = t + 7; foreach (Badge b in Badge.All) if (b.Count != null && b.Need > 0 && !HasMedal(b.Name) && b.Count(this) >= b.Need) Medal(b.Name);
        if (medalFirst) { medalFirst = false; foreach (Badge b in Badge.All) if (b.Event != "" && b.Need > 0 && b.Event != null && !HasMedal(b.Name) && Lifetime(b.Event) >= b.Need) Medal(b.Name); }
        if (medals.Count == 0 || !Idle || asleep || Sulking || Working || Posing || voice.Out.Playing || bubble.Active(t) || guest != null || Asking || !Free()) return;
        if (medals.Count > 3) { int n = medals.Count; medals.Clear(); Tell(new Script { When = "发奖状", Raw = "发奖状", Says = new List<Seg> { new Seg { Text = "翻了翻旧账，一口气给你补了 " + n + " 个认证", Acts = new[] { "封神" } }, new Seg { Text = "都盖动物园里了，自己去看" } } }, true); return; }
        string name = medals.Dequeue(); Badge k = Badge.All.First(b => b.Name == name); Tell(new Script { When = "发奖状", Raw = "发奖状 " + name, Says = new List<Seg> { new Seg { Text = "认证来了，「" + name + "」", Acts = new[] { "封神" } }, new Seg { Text = k.How + "，奖 10 个，别嫌少" } } }, true);
    }

    // ---- 过节 ----
    bool feteCame; 
    bool FeteHello()
    {
        Fete f = Fete.On(Today()); string day = Memo.Day(Today()); if (f == null || memo["过节"] == day + " " + f.Name) return false; memo["过节"] = day + " " + f.Name; int k = rnd.Next(4); Pocket(k, f.Gift); Medal("一块过节"); diary.Add("过节", Now); feteCame = false;
        List<Seg> s = f.Says.Take(3).Select((w, i) => new Seg { Text = w, Acts = new[] { i == 0 ? "跳" : "扭" } }).ToList(); s.Add(new Seg { Text = f.Gift + " 个" + Purse.Names[k] + "，" + f.Name + "的，拿着" }); return Tell(new Script { When = "过节", Raw = "过节 " + f.Name, Says = s }, true);
    }
}
