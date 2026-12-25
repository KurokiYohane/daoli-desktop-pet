// 说的道理桌宠：1.4 改了一批名字（菜、菜谱、认证）。老存档第一次打开时换成新名字，地里种的、篮子里的、得过的一样不丢；古神语小词典也在这儿
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

static class Rename
{
    static Dictionary<string, string> Map(string s) { return s.Split(' ').Select(x => x.Split('=')).ToDictionary(x => x[0], x => x[1]); }
    public static readonly Dictionary<string, string> Crops = Map("麦子=米诺 鸡蛋果=栗子头 辣椒=红温椒 冰薄荷=牛魔冰 铜钱草=营养");
    public static readonly Dictionary<string, string> Dishes = Map("韭菜炒蛋=大炒花袄 鸡蛋饼=欧内的手抓饼 白面馒头=一把米诺 辣韭菜=急眼韭菜 变态辣=原子弹火锅 透心凉=吨吨大冰 薄荷冷面=哈比凉面 铜钱馅盒子=补漏盒子 招财韭菜=缺的营养这一块 摇钱汤=大补道理汤 茶叶蛋=栗理同源 冰火两重天=冰火哇袄 鸡蛋布丁=道莉布丁 门神辣酱=尊尼获加辣酱 金蛋=国王金栗子 定心丸=米浴定心丸 虎皮蛋=爆炒杠精 油泼辣子面=奥利安费油泼面 黑暗料理=答辩");
    public static readonly Dictionary<string, string> Medals = Map("手下留情=脸都戳平了 饲养员=营养补给员 白给=纯白给 飞行员=飞头蛮 手快=抓到你了 核平=我的原子弹回来辣 保安=房管 反盗大队长=超级房管 破财消灾=缺的营养这一块 见义勇为=别追啦 琴童=嘟乐器入门 钢琴家=鞍山音阶 把这曲听完=原曲不使用 劳模=指挥圣经 登高望远=原图不使用 跑腿的=接单的 街坊热心肠=吉吉国劳模 居委会主任=吉吉国宰相 戏迷=追更的 老戏骨=含冰量超标 种地的=种米诺的 上过台=初投稿 街头霸王=音游曲大户 越挫越勇=无所谓的，寄了 群里话多=带节奏的 初来乍到=动物园散客 半条街都熟=动物园年票 全街通=动物园园长 有个兄弟=好汉 桃园结义=欧内的手 四面楚歌=全网对线 穿得起=换皮肤的 街坊神探=营养补上了 幕后教练=原曲不使用达人 楼长=嘟乐器大师 月下老人=栗理同源 金牌运营=尊尼认证 招安=吉吉国将军 武林大会=小炮跳脸 天使投资人=好汉语八级 十年的盒子=你调的是牛魔 真铜钱=补上了 黑暗厨神=答辩大师 五连胜=大调特调 一下没挨=一个没漏 打出省=原曲不使用 看热闹=吃瓜 反黑先锋=押运官");
    static readonly Dictionary<string, string> sagas = Map("擂台黑幕=ottomania开幕前夜");
    static void Swap(Memo m, string head, Dictionary<string, string> map, bool add) { foreach (KeyValuePair<string, string> k in m.With(head)) { string to; if (!map.TryGetValue(k.Key, out to)) continue; string old = m[head + to]; int a, b; m[head + to] = old == null ? k.Value : add && int.TryParse(old, out a) && int.TryParse(k.Value, out b) ? (a + b).ToString() : old; m[head + k.Key] = null; } }
    // 只做一次。老名字全换掉
    public static void Run(Memo m)
    {
        if (m["改名 14"] != null) return; Swap(m, "菜 ", Crops, true); Swap(m, "菜谱 ", Dishes, false); Swap(m, "盘子 ", Dishes, true); Swap(m, "奖状 ", Medals, false); Swap(m, "看完 ", sagas, true);
        for (int i = 0; i < Pet.PlotCount; i++) { string v = m["地 " + i], to; if (v != null && Crops.TryGetValue(v.Split('|')[0], out to)) m["地 " + i] = to + v.Substring(v.IndexOf('|')); }
        foreach (KeyValuePair<string, string> k in m.With("爱吃 ")) { int i = k.Key.IndexOf(' '); string to; if (i > 0 && Dishes.TryGetValue(k.Key.Substring(i + 1), out to)) { m["爱吃 " + k.Key.Substring(0, i + 1) + to] = k.Value; m["爱吃 " + k.Key] = null; } }
        string[] old = new[] { "韭菜" }.Concat(Crops.Keys).ToArray(); foreach (KeyValuePair<string, string> k in m.With("试过 ")) { string a = old.FirstOrDefault(x => k.Key.StartsWith(x) && old.Contains(k.Key.Substring(x.Length))); if (a == null) continue; string b = k.Key.Substring(a.Length); m["试过 " + k.Key] = null; m["试过 " + Pair(New(a), New(b))] = k.Value; }
        m["改名 14"] = "1"; m.Save();
    }
    static string New(string s) { string v; return Crops.TryGetValue(s, out v) ? v : s; }
    public static string Pair(string a, string b) { return string.CompareOrdinal(a, b) < 0 ? a + b : b + a; }
}

// 古神语小词典：「古神语.txt」
class Elder
{
    public string Word, Mean, Clip; static List<Elder> all = new List<Elder>(); static DateTime stamp;
    static string Bare(string s) { return Regex.Replace(s, @"[\s，,。！!？?~～、：:「」]", ""); }
    public static List<Elder> All
    {
        get
        {
            try { string f = Path.Combine(Program.Dir, "古神语.txt"); if (File.Exists(f)) { DateTime t = File.GetLastWriteTimeUtc(f); if (t != stamp) { stamp = t; all = File.ReadAllLines(f).Select(Read).Where(x => x != null).OrderByDescending(x => Bare(x.Word).Length).ToList(); } } }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { } return all;
        }
    }
    static Elder Read(string raw) { string s = raw.Trim('\uFEFF', ' ', '\t'); if (s == "" || s[0] == '#') return null; int i = s.IndexOf(" = "); if (i < 1) return null; string[] p = s.Substring(i + 3).Split('|'); return new Elder { Word = s.Substring(0, i).Trim(), Mean = p[0].Trim(), Clip = p.Length > 1 ? p[1].Trim() : null }; }
    public static Elder In(string text) { string s = Bare(text); return All.FirstOrDefault(e => s.Contains(Bare(e.Word))); }
}
