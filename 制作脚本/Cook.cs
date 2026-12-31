// 说的道理桌宠：灶台。地里收的菜两样一锅，配方不告诉你，自己试；做出来的菜道理能吃，也能端给来串门的古神
using System;
using System.Collections.Generic;
using System.Linq;

class Dish
{
    public string Name, A, B, Tip; public string[] Loved = new string[0]; public int Love = 6; public Func<Pet, string> Eat;   // Loved：哪种性格的古神最爱吃　Eat：道理吃了怎样，返回它说的话
    public bool Is(string a, string b) { return A == a && B == b || A == b && B == a; }
    public const string Mess = "答辩";
}

partial class Pet
{
    static Dish D(string name, string a, string b, string tip, string loved, Func<Pet, string> eat) { return new Dish { Name = name, A = a, B = b, Tip = tip, Loved = loved.Split(' '), Eat = eat }; }
    static string Or(string no, string say) { return no == null ? say : "!" + no; }   // 感叹号打头：没吃成，后面是为什么
    public static readonly Dish[] Dishes = {
        D("现煎韭菜盒子", "韭菜", "米诺", "道理吃了直接饱，心情也好", "贪吃 粘人", p => { p.Fill(60, 14); return "贼好吃，老好吃了，这回没漏"; }),
        D("大炒花袄", "韭菜", "栗子头", "家常菜，锅里一直在喊哇袄", "稳重 胆小", p => { p.Fill(40, 20); return "哇袄——不是我叫的，是锅"; }),
        D("欧内的手抓饼", "米诺", "栗子头", "一张下去，今天都不饿", "贪吃 胆小", p => { p.Fill(100, 8); return "欧内的手，好饼"; }),
        D("一把米诺", "米诺", "米诺", "没味道，但是管饱", "稳重", p => { p.Fill(50, 4); return "一把米诺，all in 了"; }),
        D("急眼韭菜", "韭菜", "红温椒", "吃完手烫，下一首能多漏两个", "暴躁", p => { p.Spice(2); return "嘶——谁，谁问的什么之魂"; }),
        D("原子弹火锅", "红温椒", "红温椒", "我的原子弹回来辣", "暴躁 神经", p => { if (!p.CanBlow) return Or("它正忙着，等一下", ""); p.After(1.6, () => p.Nuke(true)); return "我的原子弹，回来辣——"; }),
        D("吨吨大冰", "牛魔冰", "牛魔冰", "再红温也给你冻住", "稳重 胆小", p => { p.Heat = 0; p.Fill(5, 10); p.Act("冻住", true); return "吨吨吨，像素都冻住了"; }),
        D("哈比凉面", "牛魔冰", "米诺", "吃完就瘦", "粘人", p => { p.Fat = p.Fullness = 0; p.Fill(20, 8); return "越吃越瘦，哈比下去了"; }),
        D("补漏盒子", "营养", "米诺", "掉一个发光的盒子，吃了抽奖包中", "贪吃", p => Or(p.Buy1(true), "漏的那个，可算补上了")),
        D("缺的营养这一块", "营养", "韭菜", "吃完掏兜，掏出一把随机的货币", "贪吃 粘人", p => { int k = p.rnd.Next(4), n = 30 + p.rnd.Next(31); p.Pocket(k, n); return "兜里多了 " + n + " 个" + Purse.Names[k] + "，营养这一块补上了"; }),
        D("大补道理汤", "营养", "营养", "四样货币各来 25 个", "神经", p => { for (int k = 0; k < 4; k++) p.Pocket(k, 25); return "道理都在汤里，你品"; }),
        D("栗理同源", "栗子头", "栗子头", "香味飘出去，马上来一个熟人", "贪吃 稳重", p => Or(p.set.Gods ? p.Shout() : "「古神来访」关着，闻着香也来不了", "闻着味来的，都是一张脸")),
        D("冰火哇袄", "牛魔冰", "红温椒", "吃完它可能就不是它了", "神经 暴躁", p => { if (!p.Idle) return Or("它正忙着，等一下", ""); p.Act("变身", true); return "左边哇，右边袄，中间是谁"; }),
        D("道莉布丁", "栗子头", "牛魔冰", "端给谁谁高兴", "粘人 胆小 神经", p => { p.Fill(25, 16); return "它在抖，我也在抖，我俩球极投影"; }),
        D("尊尼获加辣酱", "营养", "红温椒", "抹门上，两天没有小偷", "稳重 暴躁", p => Or(p.LockUp(48), "抹门把手上了，谁摸谁红温")),
        D("国王金栗子", "营养", "栗子头", "不能吃，能换 80 个道理头", "贪吃", p => { p.Pocket(2, 80); return "国王的栗子，硌牙，换了 80 个道理头"; }),
        D("米浴定心丸", "营养", "牛魔冰", "心情一下到顶，谁带节奏都不急", "胆小 稳重", p => { p.asleep = false; p.Calm(); p.Heat = 0; p.Feel(Math.Max(10, 97 - p.Mood), "米浴定心丸"); return "你现在带我节奏试试，我给你房管"; }),
        D("爆炒杠精", "栗子头", "红温椒", "下一首能多漏两个", "暴躁 贪吃", p => { p.Spice(2); return "你说得对，但是真香"; }),
        D("奥利安费油泼面", "红温椒", "米诺", "刺啦一声，精神了", "暴躁 贪吃", p => { p.Fill(70, 12); p.Act("红温", true); return "刺啦——别追啦，面都追出来了"; }),
        // 下面这些要用小卖部买的材料
        D("曲奇☆", "小麦粉", "鸡蛋", "一切的起点。烤一炉，园里熟人都来夸", "粘人 贪吃", p => { p.Fill(30, 18); foreach (string n in p.Loved().Take(5)) p.Love(n, 3); return "曲奇☆，我这回一块都没漏"; }),
        D("手作巧克力", "板巧克力", "牛奶", "本来是想送人的。端给谁谁都收", "贪吃 暴躁 胆小 粘人 神经 稳重", p => { p.Fill(20, 30); return "本来想送人，没送出去，那我吃了"; }),
        D("蛋奶布丁", "鸡蛋", "牛奶", "软的，跟道理的脸一个手感", "胆小 粘人", p => { p.Fill(45, 16); return "它在抖，它比我脸还抖"; }),
        D("韭菜炒蛋", "韭菜", "鸡蛋", "盒子拆开了就是这个", "贪吃 稳重", p => { p.Fill(80, 10); return "这不就是没包皮的盒子吗，欧西给"; }),
        D("红温蛋", "红温椒", "鸡蛋", "吃完手烫，下一首能多漏三个", "暴躁", p => { p.Spice(3); return "蛋都红温了，谁惹它了"; }),
        D("冰镇奶", "牛魔冰", "牛奶", "红温一下就退", "胆小 粘人", p => { p.Heat = 0; p.Fill(15, 14); return "吨吨吨，奶味的，不调牛魔了"; }),
        D("巧克力大雪糕", "板巧克力", "牛魔冰", "掌柜馋的就是这个。端给她试试", "贪吃 粘人", p => { p.Heat = 0; p.Fill(30, 22); return "大号的，冻脸，我脸也是大号的"; }),
        D("米诺奶茶", "米诺", "牛奶", "一把米诺，这回加了奶", "稳重 粘人", p => { p.Fill(35, 12); return "一把奶茶，all in 了"; }),
        D("手擀盒子皮", "小麦粉", "韭菜", "当场包成盒子掉下来一个", "贪吃 稳重", p => Or(p.Buy1(false), "皮是自己擀的，馅没漏")),
        D("营养早餐奶", "营养", "牛奶", "缺的营养补两份，今天都不饿", "稳重 胆小", p => { p.Fill(100, 20); return "营养这一块，奶这一块，都补上了"; }) };
    static readonly Dish mess = D(Dish.Mess, "", "", "说不上来是什么。有人偏偏爱吃", "神经", p => { p.Fill(10, -6); p.Act("冒金星", true); return "你调的是牛魔？我给两个字，答辩"; });
    public static Dish DishOf(string n) { return n == Dish.Mess ? mess : Dishes.FirstOrDefault(d => d.Name == n); }
    public static Dish Mixed(string a, string b) { return Dishes.FirstOrDefault(d => d.Is(a, b)) ?? mess; }

    bool CanBlow { get { return Idle && bomb == null; } }
    void Fill(int food, int mood) { asleep = false; Hunger = Math.Max(0, Hunger - food); Feel(mood, "你做的饭"); }
    void Spice(int n) { memo["辣劲"] = n.ToString(); memo.Save(); Fill(15, 6); Act("红温", true); }
    public bool Knows(Dish d) { return memo["菜谱 " + d.Name] != null; } public int Recipes { get { return Dishes.Count(Knows); } }
    public int Plates(string dish) { int v; return int.TryParse(memo["盘子 " + dish] ?? "0", out v) ? Math.Max(0, v) : 0; }
    void PutPlate(string dish, int n) { int v = Math.Max(0, Plates(dish) + n); memo["盘子 " + dish] = v == 0 ? null : v.ToString(); }

    public static bool Edible(string n) { return Crop.Of(n) != null || Pantry.Contains(n); } public static string[] Larder { get { return Crop.All.Select(c => c.Name).Concat(Pantry).ToArray(); } } static string FoodFace(string n) { Crop c = Crop.Of(n); return c == null ? n : c.Head ?? "韭菜盒子"; }   // 地里种的加上店里买的
    // 两样下锅。菜不够返回为什么
    public string Cook(string a, string b, out Dish made)
    {
        made = null; if (!Edible(a) || !Edible(b)) return "没有这种菜"; if (a == b ? Bag(a) < 2 : Bag(a) < 1 || Bag(b) < 1) return "菜不够"; made = Mixed(a, b); PutBag(a, -1); PutBag(b, -1); PutPlate(made.Name, 1); bool fresh = made != mess && !Knows(made); if (fresh) memo.Mark("菜谱 " + made.Name, Today());
        if (made == mess) memo["试过 " + Rename.Pair(a, b)] = "1"; memo.Save(); diary.Add("做菜", Now); if (made == mess) Medal("答辩大师"); if (fresh) { diary.Add("新菜", Now); Post("做出新菜", null, made.Name); } return null;
    }
    public string EatDish(string name)
    {
        Dish d = DishOf(name); if (d == null || Plates(name) == 0) return "没有这道菜"; if (Leaving || Out) return "道理不在家"; if (!Idle || Sulking) return "它现在没空吃"; string say = d.Eat(this); if (say[0] == '!') return say.Substring(1); PutPlate(name, -1); memo.Save(); diary.Add("吃你做的", Now); chewUntil = Now + 1; Hush1(); bubble.Say(say, Now, 2 + say.Length * .14, false); return null;
    }
    void Hush1() { if (!voice.Out.Playing) voice.Stop(); }
    // 端给客人
    public string Serve(string name)
    {
        Dish d = DishOf(name); if (d == null || Plates(name) == 0) return "没有这道菜"; if (guest == null || down || visit == 0 || visit >= 4 && visit <= 7) return "现在没有坐得住的客人"; string n = god.Name, temper = Temper; bool loved = d.Loved.Contains(temper), bad = d == mess && !loved; PutPlate(name, -1); memo["爱吃 " + temper + " " + d.Name] = loved ? "爱" : bad ? "不爱" : "还行"; memo.Save(); diary.Add("请客吃饭", Now);
        Love(n, loved ? 18 : bad ? -5 : 7); Past(n, "吃了主人做的" + d.Name + (loved ? "，念叨了好几天" : bad ? "，回去躺了一天" : "")); bonds.Save(); hopAt = Now; if (loved && d != mess) Medal("抓住它的胃");
        string say = bad ? Any(rnd, "你调的是牛魔", "你要是去写瑞平，这道零分", "我奶奶在桥那头冲我哇袄") : loved ? Any(rnd, "果子好，筋道足，口味正，满分", "贼好吃，老好吃了，再来三盘", "封你当吉吉国将军，天天给我做") : Any(rnd, "还行，仅次于我做的", "能吃，没漏馅", "谢了，九十六，扣四分怕你骄傲"); double s = Utter(say, null, 1.8 + say.Length * .12, bad, n); if (visit == 2) talkEnd = Math.Max(talkEnd, Now + s + .3); holdOn = Math.Max(holdOn, Now + s); return null;
    }

    // ---- 街坊本里，跟在花盆后面 ----
    string wok; IEnumerable<PadRow> CookRows()
    {
        List<PadRow> l = new List<PadRow>(); string[] have = Larder.Where(c => Bag(c) > 0).ToArray(); if (wok != null && Bag(wok) == 0) wok = null; if (have.Length == 0 && Recipes == 0 && Plates(Dish.Mess) == 0) return l;
        l.Add(Head1(wok == null ? "灶台：挑两样下锅" : "锅里有" + wok + "，再放一样")); foreach (string c0 in have) { string c = c0; string seen = wok == null ? "" : Mixed(wok, c) == mess ? memo["试过 " + Rename.Pair(wok, c)] != null ? "这么配试过，是答辩" : "没试过" : Knows(Mixed(wok, c)) ? "能做出「" + Mixed(wok, c).Name + "」" : "没试过"; bool can = wok == null || wok != c || Bag(c) > 1;
            l.Add(new PadRow { Title = c, Face = FoodFace(c), Note = seen, Right = "有 " + Bag(c) + " 份", Button = "下锅", Can = can, Do = () => { if (wok == null) { wok = c; return "锅里有" + c + "了，再挑一样"; } string a = wok; wok = null; Dish d; string no = Cook(a, c, out d); return no ?? (d == mess ? "做出来了，是答辩" : "做出「" + d.Name + "」！"); } }); }
        if (wok != null) l.Add(new PadRow { Title = "算了，不做了", Dim = true, Button = "拿出来", Do = () => { wok = null; return "菜放回去了"; } });
        string temper = guest != null && visit != 0 && visit != 4 && visit != 5 && visit != 7 ? Temper : null; string[] plates = Dishes.Select(d => d.Name).Concat(new[] { Dish.Mess }).Where(n => Plates(n) > 0).ToArray(); if (plates.Length > 0) l.Add(Head1("做好的"));
        foreach (string n0 in plates) { string n = n0; Dish d = DishOf(n); l.Add(new PadRow { Title = n, Note = d.Tip, Right = "有 " + Plates(n) + " 盘", Button = "给道理", Do = () => EatDish(n) ?? "吃了" }); if (temper != null) { string took = memo["爱吃 " + temper + " " + n]; l.Add(new PadRow { Title = "把" + n + "端给" + god.Name, Face = god.Name, Note = took == null ? temper + "的，不知道爱不爱吃" : took == "爱" ? temper + "的最爱这口" : took == "不爱" ? temper + "的吃不惯" : temper + "的觉得还行", Dim = true, Button = "端过去", Do = () => Serve(n) ?? "端过去了" }); } }
        l.Add(Head1("菜谱 " + Recipes + " / " + Dishes.Length)); foreach (Dish d0 in Dishes.Where(Knows)) { Dish d = d0; bool can = d.A == d.B ? Bag(d.A) > 1 : Bag(d.A) > 0 && Bag(d.B) > 0; l.Add(new PadRow { Title = d.Name, Note = d.A + " + " + d.B + "。" + d.Tip, Dim = !can, Button = can ? "再做一盘" : null, Do = can ? () => { Dish m; return Cook(d.A, d.B, out m) ?? "做好了"; } : (Func<string>)null }); }
        if (Recipes < Dishes.Length) l.Add(new PadRow { Title = "还有 " + (Dishes.Length - Recipes) + " 道没试出来", Note = "地里六样，小卖部四样，两两配，自己跟自己也能配", Dim = true }); return l;
    }
}
