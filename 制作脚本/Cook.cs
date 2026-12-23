// 说的道理桌宠：灶台。地里收的菜两样一锅，配方不告诉你，自己试；做出来的菜道理能吃，也能端给来串门的古神
using System;
using System.Collections.Generic;
using System.Linq;

class Dish
{
    public string Name, A, B, Tip; public string[] Loved = new string[0]; public int Love = 6; public Func<Pet, string> Eat;   // Loved：哪种性格的古神最爱吃　Eat：道理吃了怎样，返回它说的话
    public bool Is(string a, string b) { return A == a && B == b || A == b && B == a; }
    public const string Mess = "黑暗料理";
}

partial class Pet
{
    static Dish D(string name, string a, string b, string tip, string loved, Func<Pet, string> eat) { return new Dish { Name = name, A = a, B = b, Tip = tip, Loved = loved.Split(' '), Eat = eat }; }
    static string Or(string no, string say) { return no == null ? say : "!" + no; }   // 感叹号打头：没吃成，后面是为什么
    public static readonly Dish[] Dishes = {
        D("现煎韭菜盒子", "韭菜", "麦子", "道理吃了直接饱，心情也好", "贪吃 粘人", p => { p.Fill(60, 14); return "这才叫盒子，天上掉的那叫零食"; }),
        D("韭菜炒蛋", "韭菜", "鸡蛋果", "家常菜，顶饿又高兴", "稳重 胆小", p => { p.Fill(40, 20); return "吃出了家的味道，虽然我家就是你桌面"; }),
        D("鸡蛋饼", "麦子", "鸡蛋果", "一张下去，今天都不饿", "贪吃 胆小", p => { p.Fill(100, 8); return "饼比我脸还大，不多见"; }),
        D("白面馒头", "麦子", "麦子", "没味道，但是管饱", "稳重", p => { p.Fill(50, 4); return "馒头这个东西，嚼久了是甜的，日子也是"; }),
        D("辣韭菜", "韭菜", "辣椒", "吃完脸通红，下一场擂台多两格血", "暴躁", p => { p.Spice(2); return "嘶——有劲了，谁要打架"; }),
        D("变态辣", "辣椒", "辣椒", "你确定？", "暴躁 神经", p => { if (!p.CanBlow) return Or("它正忙着，等一下", ""); p.After(1.6, () => p.Nuke(true)); return "这个辣度不太对，我感觉要——"; }),
        D("透心凉", "冰薄荷", "冰薄荷", "再急眼也给你冻住", "稳重 胆小", p => { p.Heat = 0; p.Fill(5, 10); p.Act("冻住", true); return "脑子冻住了，正好，本来也没在用"; }),
        D("薄荷冷面", "冰薄荷", "麦子", "吃完就瘦", "粘人", p => { p.Fat = p.Fullness = 0; p.Fill(20, 8); return "越吃越瘦，这面有问题，再来一碗"; }),
        D("铜钱馅盒子", "铜钱草", "麦子", "掉一个发光的盒子，吃了抽奖包中", "贪吃", p => Or(p.Buy1(true), "咬着硌牙，对了，就是这个味")),
        D("招财韭菜", "铜钱草", "韭菜", "吃完掏兜，掏出一把随机的货币", "贪吃 粘人", p => { int k = p.rnd.Next(4), n = 30 + p.rnd.Next(31); p.Pocket(k, n); return "兜里多了 " + n + " 个" + Purse.Names[k] + "，我没有兜，但是多了"; }),
        D("摇钱汤", "铜钱草", "铜钱草", "四样货币各来 25 个", "神经", p => { for (int k = 0; k < 4; k++) p.Pocket(k, 25); return "喝汤别喝底，底下全是钱"; }),
        D("茶叶蛋", "鸡蛋果", "鸡蛋果", "香味飘出去，马上来一个熟人", "贪吃 稳重", p => Or(p.set.Gods ? p.Shout() : "「古神来访」关着，闻着香也来不了", "谁闻着味来了，我还没剥完呢")),
        D("冰火两重天", "冰薄荷", "辣椒", "吃完它可能就不是它了", "神经 暴躁", p => { if (!p.Idle) return Or("它正忙着，等一下", ""); p.Act("变身", true); return "左边冷右边热，中间是谁"; }),
        D("鸡蛋布丁", "鸡蛋果", "冰薄荷", "端给谁谁高兴", "粘人 胆小 神经", p => { p.Fill(25, 16); return "它在抖，我也在抖，我俩是一种东西"; }),
        D("门神辣酱", "铜钱草", "辣椒", "抹门上，两天没有小偷", "稳重 暴躁", p => Or(p.LockUp(48), "抹门把手上了，谁摸谁知道")),
        D("金蛋", "铜钱草", "鸡蛋果", "不能吃，能换 80 个道理头", "贪吃", p => { p.Pocket(2, 80); return "牙差点没了，换了 80 个道理头，值"; }),
        D("定心丸", "铜钱草", "冰薄荷", "心情一下到顶，谁惹都不急", "胆小 稳重", p => { p.asleep = false; p.Calm(); p.Heat = 0; p.Feel(Math.Max(10, 97 - p.Mood), "定心丸"); return "你现在骂我一句试试，我给你鼓掌"; }),
        D("虎皮蛋", "鸡蛋果", "辣椒", "下一场擂台多两格血", "暴躁 贪吃", p => { p.Spice(2); return "蛋穿了虎皮，它就敢瞪我"; }),
        D("油泼辣子面", "辣椒", "麦子", "刺啦一声，精神了", "暴躁 贪吃", p => { p.Fill(70, 12); p.Act("红温", true); return "刺啦——刚才那声是我，不是油"; }) };
    static readonly Dish mess = D(Dish.Mess, "", "", "说不上来是什么。有人偏偏爱吃", "神经", p => { p.Fill(10, -6); p.Act("冒金星", true); return "你往里放什么了，我看见太奶了"; });
    public static Dish DishOf(string n) { return n == Dish.Mess ? mess : Dishes.FirstOrDefault(d => d.Name == n); }
    public static Dish Mixed(string a, string b) { return Dishes.FirstOrDefault(d => d.Is(a, b)) ?? mess; }

    bool CanBlow { get { return Idle && bomb == null; } }
    void Fill(int food, int mood) { asleep = false; Hunger = Math.Max(0, Hunger - food); Feel(mood, "你做的饭"); }
    void Spice(int n) { memo["辣劲"] = n.ToString(); memo.Save(); Fill(15, 6); Act("红温", true); }
    public bool Knows(Dish d) { return memo["菜谱 " + d.Name] != null; } public int Recipes { get { return Dishes.Count(Knows); } }
    public int Plates(string dish) { int v; return int.TryParse(memo["盘子 " + dish] ?? "0", out v) ? Math.Max(0, v) : 0; }
    void PutPlate(string dish, int n) { int v = Math.Max(0, Plates(dish) + n); memo["盘子 " + dish] = v == 0 ? null : v.ToString(); }

    // 两样下锅。菜不够返回为什么
    public string Cook(string a, string b, out Dish made)
    {
        made = null; if (Crop.Of(a) == null || Crop.Of(b) == null) return "没有这种菜"; if (a == b ? Bag(a) < 2 : Bag(a) < 1 || Bag(b) < 1) return "菜不够"; made = Mixed(a, b); PutBag(a, -1); PutBag(b, -1); PutPlate(made.Name, 1); bool fresh = made != mess && !Knows(made); if (fresh) memo.Mark("菜谱 " + made.Name, Today());
        if (made == mess) memo["试过 " + (string.CompareOrdinal(a, b) < 0 ? a + b : b + a)] = "1"; memo.Save(); diary.Add("做菜", Now); if (made == mess) Medal("黑暗厨神"); if (fresh) { diary.Add("新菜", Now); Post("做出新菜", null, made.Name); } return null;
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
        string say = bad ? Any(rnd, "你是不是想害我", "我奶奶在桥那头跟我招手", "这个，挺，有想法的") : loved ? Any(rnd, "就好这一口，你怎么知道的", "再来一盘，不，三盘", "以后我天天来，说好了啊") : Any(rnd, "还行，能吃", "比我家的强，我家没有锅", "谢了，回头我也请你，画一个给你"); double s = Utter(say, null, 1.8 + say.Length * .12, bad, n); if (visit == 2) talkEnd = Math.Max(talkEnd, Now + s + .3); holdOn = Math.Max(holdOn, Now + s); return null;
    }

    // ---- 街坊本里，跟在花盆后面 ----
    string wok; IEnumerable<PadRow> CookRows()
    {
        List<PadRow> l = new List<PadRow>(); Crop[] have = Crop.All.Where(c => Bag(c.Name) > 0).ToArray(); if (wok != null && Bag(wok) == 0) wok = null; if (have.Length == 0 && Recipes == 0 && Plates(Dish.Mess) == 0) return l;
        l.Add(Head1(wok == null ? "菜篮子：挑两样下锅" : "锅里有" + wok + "，再放一样")); foreach (Crop c0 in have) { Crop c = c0; string seen = wok == null ? "" : Mixed(wok, c.Name) == mess ? memo["试过 " + (string.CompareOrdinal(wok, c.Name) < 0 ? wok + c.Name : c.Name + wok)] != null ? "这么配试过，没法吃" : "没试过" : Knows(Mixed(wok, c.Name)) ? "能做出「" + Mixed(wok, c.Name).Name + "」" : "没试过"; bool can = wok == null || wok != c.Name || Bag(c.Name) > 1;
            l.Add(new PadRow { Title = c.Name, Note = seen, Right = "有 " + Bag(c.Name) + " 份", Button = "下锅", Can = can, Do = () => { if (wok == null) { wok = c.Name; return "锅里有" + c.Name + "了，再挑一样"; } string a = wok; wok = null; Dish d; string no = Cook(a, c.Name, out d); return no ?? (d == mess ? "做出来了，但是不好说是什么" : "做出「" + d.Name + "」！"); } }); }
        if (wok != null) l.Add(new PadRow { Title = "算了，不做了", Dim = true, Button = "拿出来", Do = () => { wok = null; return "菜放回去了"; } });
        string temper = guest != null && visit != 0 && visit != 4 && visit != 5 && visit != 7 ? Temper : null; string[] plates = Dishes.Select(d => d.Name).Concat(new[] { Dish.Mess }).Where(n => Plates(n) > 0).ToArray(); if (plates.Length > 0) l.Add(Head1("做好的"));
        foreach (string n0 in plates) { string n = n0; Dish d = DishOf(n); l.Add(new PadRow { Title = n, Note = d.Tip, Right = "有 " + Plates(n) + " 盘", Button = "给道理", Do = () => EatDish(n) ?? "吃了" }); if (temper != null) { string took = memo["爱吃 " + temper + " " + n]; l.Add(new PadRow { Title = "把" + n + "端给" + god.Name, Note = took == null ? temper + "的，不知道爱不爱吃" : took == "爱" ? temper + "的最爱这口" : took == "不爱" ? temper + "的吃不惯" : temper + "的觉得还行", Dim = true, Button = "端过去", Do = () => Serve(n) ?? "端过去了" }); } }
        l.Add(Head1("菜谱 " + Recipes + " / " + Dishes.Length)); foreach (Dish d0 in Dishes.Where(Knows)) { Dish d = d0; bool can = d.A == d.B ? Bag(d.A) > 1 : Bag(d.A) > 0 && Bag(d.B) > 0; l.Add(new PadRow { Title = d.Name, Note = d.A + " + " + d.B + "。" + d.Tip, Dim = !can, Button = can ? "再做一盘" : null, Do = can ? () => { Dish m; return Cook(d.A, d.B, out m) ?? "做好了"; } : (Func<string>)null }); }
        if (Recipes < Dishes.Length) l.Add(new PadRow { Title = "还有 " + (Dishes.Length - Recipes) + " 道没试出来", Note = "六样菜两两配，自己跟自己也能配", Dim = true }); return l;
    }
}
