// 自测：1.4 的卡顿 snag（每样新功能堵住画面多少毫秒）
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

static partial class SelfTest
{
    static double Took(Action go) { Stopwatch w = Stopwatch.StartNew(); go(); return w.Elapsed.TotalMilliseconds; }
    static bool Later8(string part, string into, Pet p, Settings set)
    {
        if (part == "snag")
        {
            string now8 = Path.Combine(into, "snag_now.txt"); File.WriteAllText(now8, ""); Action<string> Log = x => { SelfTest.Log(x); File.AppendAllText(now8, x + "\r\n"); };
            set.Fuss = set.Gods = set.Drop = false; foreach (string n in Purse.Names) p.memo["货币 " + n] = "999"; string[] who = p.table.Gods.Select(g => g.Name).Take(24).ToArray(); foreach (string n in who) { p.bonds.Get(n).Met = 5; p.bonds.Get(n).Love = 60; }
            Log("开街坊本 " + Took(() => p.OpenPad(0)).ToString("0") + " ms");
            for (int i = 0; i < Pad.Tabs.Length; i++) { int k = i; double go = Took(() => p.PadWindow.GetType().GetMethod("Go").Invoke(p.PadWindow, new object[] { k })); Application.DoEvents(); using (Bitmap b = new Bitmap(p.PadWindow.Width, p.PadWindow.Height)) { double draw = Took(() => p.PadWindow.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size))); Log(Pad.Tabs[i] + "：翻页 " + go.ToString("0.0") + " ms，画一次 " + draw.ToString("0.0") + " ms"); } } p.PadWindow.Close();
            DateTime now = p.Today(); for (int i = 0; i < 150; i++) p.crowd.Add(who[i % who.Length], "这句话是用来测卡不卡的，写得稍微长一点，好让它换个行看看 " + i, now);
            Log("开群 " + Took(() => { p.OpenGroup(); Application.DoEvents(); using (Bitmap b = new Bitmap(p.GroupWindow.Width, p.GroupWindow.Height)) p.GroupWindow.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); }).ToString("0") + " ms"); p.crowd.Add(who[0], "新来一句", now); Log("群里来一句 " + Took(() => { System.Reflection.MethodInfo m = p.GroupWindow.GetType().GetMethod("Look1", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); m.Invoke(p.GroupWindow, null); Application.DoEvents(); }).ToString("0.0") + " ms"); p.GroupWindow.Close();
            Log("上擂台 " + Took(() => { p.Fight(who[1]); Application.DoEvents(); }).ToString("0") + " ms"); p.RingWindow.Close();
            Log("戳一下的账 " + Took(() => { for (int i = 0; i < 200; i++) p.Counts("点它", 1); }).ToString("0") + " ms / 200 下"); return true;
        }
        if (part == "zoo")   // 1.4 的玩法：老存档改名、开庭、带节奏、翻译、甩锅、认证对得上
        {
            bad6 = 0; set.Fuss = set.Gods = set.Drop = false; Memo m = new Memo(null); m["菜 麦子"] = "3"; m["菜 米诺"] = "2"; m["菜谱 茶叶蛋"] = "1"; m["盘子 黑暗料理"] = "4"; m["奖状 国家队"] = "1"; m["奖状 打出省"] = "26-01-01"; m["奖状 楼长"] = "x"; m["爱吃 贪吃 辣韭菜"] = "爱"; m["试过 " + Rename.Pair("麦子", "辣椒")] = "1"; m["地 1"] = new Plot { Kind = "麦子", At = p.Today() }.ToString().Replace("米诺", "麦子"); m["看完 擂台黑幕"] = "2"; Rename.Run(m); string keep = string.Join(" ", m.With("").Select(k => k.Key + "=" + k.Value).ToArray()); Rename.Run(m);
            Must(m["菜 米诺"] == "5" && m["菜 麦子"] == null, "菜合一块了 " + m["菜 米诺"]); Must(m["菜谱 栗理同源"] == "1" && m["盘子 答辩"] == "4", "菜谱和盘子换了名"); Must(m["奖状 冲出钻一"] == "26-01-01" && m["奖状 嘟乐器大师"] == "x" && m["奖状 国家队"] == "1", "认证换了名，不认识的没动"); Must(m["爱吃 贪吃 急眼韭菜"] == "爱" && m["试过 " + Rename.Pair("米诺", "红温椒")] == "1", "口味和试过的配法没丢"); Must(Plot.Read(m["地 1"]).Kind == "米诺", "地里的苗还在 " + m["地 1"]); Must(m["看完 上分黑幕"] == "2" && keep == string.Join(" ", m.With("").Select(k => k.Key + "=" + k.Value).ToArray()), "再开一次不会改第二遍");
            foreach (string v in Rename.Medals.Values) Must(Badge.All.Any(b => b.Name == v), "认证「" + v + "」在表里"); foreach (string v in Rename.Dishes.Values) Must(Pet.DishOf(v) != null, "菜「" + v + "」在表里"); foreach (string v in Rename.Crops.Values) Must(Crop.Of(v) != null, "种子「" + v + "」在表里"); Must(Badge.All.Select(b => b.Name).Distinct().Count() == Badge.All.Length, "认证不重名，" + Badge.All.Length + " 个"); foreach (string medal in p.Sagas.SelectMany(s => System.Text.RegularExpressions.Regex.Matches(s.Raw ?? "", "奖状:([^\\s，,；;|）)]+)").Cast<System.Text.RegularExpressions.Match>()).Select(x => x.Groups[1].Value).Distinct()) Must(Badge.All.Any(b => b.Name == medal), "剧里给的「" + medal + "」在表里");
            foreach (Good g in Pet.Goods) Must(g.Wear || p.table.Gods.Any(x => x.Name == g.Face) || Pet.Face(g.Face, 30) != null, g.Name + " 的门面有图"); foreach (Crop c in Crop.All) Must(c.Head == null || Pet.Face(c.Head, 30) != null, c.Name + " 熟了有脸");
            string[] who = { "炫狗", "说的老理", "奶龙", "哈比虾", "冰块" }; foreach (string n in who) { p.bonds.Get(n).Met = 5; p.bonds.Get(n).Love = 40; } int fair = 0; for (int i = 0; i < 60; i++) { News n = new News { Day = Memo.Day(p.Today()), A = "炫狗", B = "奶龙", Text = "吵起来了", Change = -8 }; p.town.Log.Add(n); int was = p.TieOf("炫狗", "奶龙"); p.Judge(n, i % 2 == 0); if (p.TieOf("炫狗", "奶龙") > was || was >= 95) fair++; if (i == 0) { Must(!p.CanJudge(n) && p.Judge(n, true).Contains("结"), "一件事只判一回：" + n.Text); } } Must(fair > 20 && fair < 58, "六十个案子服气 " + fair + " 个"); Must(!p.CanJudge(new News { Day = Memo.Day(p.Today().AddDays(-3)), A = "炫狗", B = "奶龙", Text = "旧账", Change = -8 }) && !p.CanJudge(new News { Day = Memo.Day(p.Today()), A = "炫狗", B = "奶龙", Text = "好事", Change = 8 }), "旧账和好事不开庭");
            for (int k = 0; k < 3; k++) { p.memo["带过节奏"] = null; p.memo["锁到"] = null; p.crowd.Log.Clear(); int box = p.Coffer[1]; Must(p.Provoke(), "尊尼进群了"); Run6(p, 8, () => p.crowd.Log.Any(x => x.Gift == Crowd.Troll)); Msg t8 = p.crowd.Log.FirstOrDefault(x => x.Gift == Crowd.Troll); Must(t8 != null && t8.Who == Pet.Zunni, "带节奏：" + (t8 == null ? "没来" : t8.Text)); if (t8 == null) continue; string said = p.Settle(t8, k); Run6(p, 40, () => p.Waiting == 0); Must(said != null && p.Settle(t8, k) == null && p.crowd.Log.Count > 2, said + "｜" + string.Join("｜", p.crowd.Log.Skip(1).Select(x => x.Who + "：" + x.Text).ToArray())); Must(k == 0 ? p.Locked : k == 1 ? p.Coffer[1] == box + 10 : p.diary.Total("送走尊尼") == 1, "   后果对得上"); }
            Must(Elder.All.Count > 15 && Elder.In("欧内的手，好汉！").Word.StartsWith("欧内的手") && Elder.In("今天吃什么") == null, "词典 " + Elder.All.Count + " 条"); foreach (Elder x in Elder.All) Must(x.Clip == null || p.voice.FileOf(x.Clip) != null, x.Word + " = " + x.Mean + (x.Clip == null ? "" : "（" + x.Clip + "）")); p.crowd.Add("炫狗", "哈比下", p.Today()); Msg old = p.crowd.Log.Last(); p.Decode(old); Must(old.Open && p.Rang == "哈比下", "点一下翻译：" + old.Old.Mean);
            int[] back = new int[3]; for (int i = 0; i < 300; i++) { p.memo["擂台分"] = "438"; p.LostFor(12); string r8 = p.Blame(i % 3); back[i % 3] += int.Parse(p.memo["擂台分"]) - 438; if (i < 6) Log("   " + r8); if (i == 0) Must(!p.CanBlame && p.Blame(0).Contains("没有"), "一把只能甩一回"); } Must(back[0] > 200 && back[1] > 50 && back[2] == 400, "甩一百回锅平均拿回：打野 " + back[0] / 100.0 + "，装备 " + back[1] / 100.0 + "，自己认 " + back[2] / 100.0); Must(p.HasMedal("背锅侠"), "认过锅有章");
            for (int i = 0; i < Pad.Tabs.Length; i++) { p.OpenPad(i); foreach (int w in new[] { 520, 620, 900 }) { p.Book1.ClientSize = new Size((int)(w * Layered.dpi), p.Book1.ClientSize.Height); string o = p.Book1.Overflow(); Must(o == null, Pad.Tabs[i] + " 宽 " + w + (o == null ? " 没出格" : " " + o)); } } p.Book1.Close(); p.Menu8(); Must(p.BoardWindow.Overflow() == null, "右键菜单每页都摆得下 " + p.BoardWindow.Overflow()); foreach (string s in new[] { "哇袄", "开大啊！", "冲刺", "行了拿下", "哈比下", "我喜欢你 你喜欢我", "看我的，走位走位走位", "你白银觉得是我的锅，那就是我的锅", "还有这打野的走位…", "嘟嘟嘟", "给他屏蔽了吧", "我就白给了纯白给" }) Must(p.voice.FileOf(s) != null, "原声「" + s + "」在"); Log("错了 " + bad6 + " 处"); return true;
        }
        return false;
    }
}
