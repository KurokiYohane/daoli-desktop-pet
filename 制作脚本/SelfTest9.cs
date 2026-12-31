// 自测：1.5 的小卖部掌柜。nyn 不开窗口对规矩，nynpics 开窗口拍照，nynai 接假 AI 说话
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

static partial class SelfTest
{
    static bool Later9(string part, string into, Pet p, Settings set)
    {
        if (part == "nyn")
        {
            bad6 = 0; set.Fuss = set.Gods = set.Drop = false; DateTime day = new DateTime(2027, 1, 5, 15, 0, 0); p.Today = () => day; Dictionary<string, List<NynLine>> l = Nyn.Lines; NynLine[] every = l.Values.SelectMany(x => x).ToArray();
            string[] need = "进门 进门：熟客 没货一 没货二 没货三 翻出来 买了 买了：行头 买了：重复 买了：贵的 推荐 钱不够 戳 戳烦了 赶人 重新开门 闲 闲：夜里 闲：饭点 闲：冷天 情人节 纪念日 跳舞 不跳 吃了 吃到爱吃的 升级 答不上".Split(' '); Must(need.All(l.ContainsKey), "台词本 " + l.Count + " 段 " + every.Length + " 句，缺：" + string.Join("、", need.Where(k => !l.ContainsKey(k)).ToArray()));
            string[] mute = every.Where(x => x.Voice != "" && !File.Exists(Nyn.At(x.Voice + ".mp3"))).Select(x => x.Voice).Distinct().ToArray(), still = every.Where(x => x.Act != "" && !File.Exists(Nyn.At(x.Act + ".pet"))).Select(x => x.Act).Distinct().ToArray(), spare = Directory.GetFiles(Nyn.At(""), "*.mp3").Select(f => Path.GetFileNameWithoutExtension(f)).Where(f => every.All(x => x.Voice != f)).ToArray();
            Must(mute.Length == 0 && still.Length == 0, "原声和动作都有文件 " + string.Join("、", mute.Concat(still).ToArray())); Log("   没用上的原声：" + string.Join("、", spare)); Must(every.All(x => x.Cn != ""), "每句都有中文"); foreach (string f in Directory.GetFiles(Nyn.At(""), "*.mp3")) { Clip c = Decoder.Load(f); if (c.Error != null || c.Seconds < .4 || c.Seconds > 4.5) Must(false, Path.GetFileName(f) + " " + c.Seconds.ToString("0.0") + " 秒 " + c.Error); }
            // 一整年的货
            int one = 0, two = 0, wrong = 0; for (int i = 0; i < 365; i++) { DateTime d = new DateTime(2027, 1, 1, 12, 0, 0).AddDays(i); day = d; string[] no = p.NoStock; bool love = d.Month == 2 && d.Day == 14, born = d.Month == 8 && d.Day == 15; if (love ? no.Length != 3 : born ? no.Length != 0 : no.Length < 1 || no.Length > 2) wrong++; if (no.Contains(p.Special) || !Pet.Goods.Any(g => g.Name == p.Special)) wrong++; if (no.Length == 1) one++; if (no.Length == 2) two++; } Must(wrong == 0, "一年里一样没货 " + one + " 天，两样 " + two + " 天，情人节三样，纪念日样样有");
            // 磨货
            day = new DateTime(2027, 3, 8, 15, 0, 0); foreach (string n in Purse.Names) p.memo["货币 " + n] = "9999"; Good gone = Pet.Goods.First(g => g.Name == p.NoStock[0]); int full = p.PriceOf(gone), had = p.Bag(gone.Name), asks = 0; int[] purse = p.Coffer; while (p.SoldOut(gone) && asks < 9) { p.Shop(gone.Name); asks++; } Must(asks >= 4 && asks <= 5 && p.Coffer.SequenceEqual(purse), gone.Name + " 问了 " + asks + " 遍翻出来，没扣钱"); Must(p.PriceOf(gone) < full && p.Shop(gone.Name) == null && p.Bag(gone.Name) == had + 1, "便宜了 " + full + "→" + p.PriceOf(gone) + "，买到手");
            Must(p.Keeper.Said.Contains("没货一") && p.Keeper.Said.Contains("没货二") && p.Keeper.Said.Contains("没货三") && p.Keeper.Said.Contains("翻出来") && p.Keeper.Said.Last() == "买了", "话一句句递上去：" + string.Join(" ", p.Keeper.Said.ToArray()));
            // 混熟
            Good box = Pet.Goods.First(g => g.Name == "博士帽"); int[] cost = new int[4], at = { 0, 5, 20, 60 }; for (int i = 0; i < 4; i++) { p.memo["共 买东西"] = at[i].ToString(); cost[i] = p.PriceOf(box); if (i > 0) Must(p.Term == i, Pet.Terms[p.Term] + "，博士帽 " + cost[i]); } Must(cost[3] < cost[2] && cost[2] < cost[1], "越熟越便宜"); p.memo["共 买东西"] = null;
            // 情人节两块板巧克力
            day = new DateTime(2027, 2, 14, 15, 0, 0); Good bar = Pet.Goods.First(g => g.Name == "板巧克力"); string a = p.Shop(bar.Name), b = p.Shop(bar.Name), c1 = p.Shop(bar.Name); for (int i = 0; i < 8; i++) p.Shop(bar.Name); Must(a == null && b == null && c1 != null && p.Bag(bar.Name) == 2, "情人节只卖两块，第三块：" + c1); day = day.AddDays(1); Must(!p.SoldOut(bar), "第二天又有了");
            // 端菜
            day = new DateTime(2027, 4, 2, 15, 0, 0); p.memo["盘子 曲奇☆"] = "2"; Good dry = Pet.Goods.First(g => g.Name == p.NoStock[0]); bool was = p.SoldOut(dry); string ate = p.FeedKeeper("曲奇☆"), again = p.FeedKeeper("曲奇☆"); Must(was && !p.SoldOut(dry) && p.Plates("曲奇☆") == 1, "吃了曲奇☆：" + ate + "；再端：" + again);
            // 戳
            Run6(p, 40, () => false); int shutAt = 0; for (int i = 1; i <= 12 && !p.Keeper.Shut; i++) { p.Keeper.Poke(); shutAt = i; Run6(p, .3, () => false); } string no9 = p.Shop("韭菜盒子"); Must(shutAt == 9 && p.Keeper.Shut && no9 != null && p.HasMedal("请你出去"), "戳到第 " + shutAt + " 下拉门，" + no9); Run6(p, 31, () => { p.Keeper.Step(); return false; }); Must(!p.Keeper.Shut && p.Keeper.Said.Last() != "拉门", "半分钟后开门：" + p.Keeper.Said.Last());
            for (int i = 0; i < 6; i++) { p.Keeper.Poke(); Run6(p, 9, () => false); } Must(!p.Keeper.Shut, "慢慢戳不赶人");
            // 搭话
            foreach (string[] q in new[] { new[] { "有鸡蛋吗", "没有" }, new[] { "能便宜点吗", "不行 搞不懂" }, new[] { "你好呀", "是欢迎" }, new[] { "今天好累", "呜呜 笨也会" }, new[] { "谢谢你", "好谢谢" }, new[] { "asdf", "这样啊 搞不懂 都这么说" } }) { p.KeeperRang = null; p.TalkToKeeper(q[0]); Must(q[1].Split(' ').Contains(p.KeeperRang) || q[0] == "有鸡蛋吗" && p.KeeperRang == "那小麦粉", q[0] + " → " + p.Keeper.Line.Jp + "（" + p.Keeper.Line.Cn + "）"); }
            NynLine k1 = Pet.KeeperLine("ないです～ | 没有哦"), k2 = Pet.KeeperLine("「卵は売り切れ」｜鸡蛋卖完了【动作：跳】"), k3 = Pet.KeeperLine("  \n"); Must(k1.Voice != "" && k1.Cn == "没有哦" && k2.Jp == "卵は売り切れ" && k2.Cn == "鸡蛋卖完了" && k2.Voice == "" && k3 == null, "AI 回的话拆得开，说到录过的就放原声 " + k1.Voice);
            // 晾她十分钟
            day = new DateTime(2027, 5, 6, 15, 0, 0); p.Keeper.Said.Clear(); HashSet<string> acts = new HashSet<string>(); int moved = 0, steps = 0; Run6(p, 600, () => { steps++; if (p.Keeper.Step()) moved++; acts.Add(p.Keeper.Act); return false; }); Must(p.Keeper.Said.Count >= 5 && p.Keeper.Said.Count <= 22, "晾了十分钟，自己说了 " + p.Keeper.Said.Count + " 句"); Must(acts.Count >= 7, "动作 " + string.Join(" ", acts.ToArray())); p.Keeper.Close();
            Must(p.Keeper.Act == "", "关了页面就停"); Log(bad6 == 0 ? "全对" : "有 " + bad6 + " 处不对"); return true;
        }
        if (part == "nynpics")
        {
            set.Volume = 0; set.Fuss = set.Gods = set.Drop = false; DateTime day = new DateTime(2027, 5, 6, 15, 0, 0); p.Today = () => day; foreach (string n in Purse.Names) p.memo["货币 " + n] = "88"; p.memo["菜 鸡蛋"] = "2"; p.memo["盘子 巧克力大雪糕"] = "1"; p.OpenPad(Pad.Shop); Form w = p.PadWindow; int shot = 0;
            Action<string> snap = name => { using (Bitmap b = new Bitmap(w.Width, w.Height)) { w.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(into, "nyn_" + shot++ + "_" + name + ".png")); } };
            Pump(1800, () => false); snap("进门"); for (int i = 1; i < 4; i++) { ((Pad)w).Roll(i * 700); Pump(500, () => false); snap("货架" + i); } ((Pad)w).Roll(0); { string dry = p.NoStock[0]; int before = p.Lifetime9("听说没有"); Must(((Pad)w).Tap(dry) && p.Lifetime9("听说没有") == before + 1, "灰按钮按得动：" + dry); Must(((Pad)w).Tap("柜台") && p.Keeper.Said.Count > 1, "点柜台就是戳她"); } foreach (string k in new[] { "没货一", "没货三", "跳舞", "买了", "闲：饭点", "闲：夜里", "升级" }) { p.Keeper.Said.Clear(); p.Keeper.Say(k); Pump(k == "闲：饭点" ? 2600 : 900, () => false); snap(k.Replace("：", "")); }
            Size old = w.ClientSize; foreach (int wide in new[] { 520, 1000 }) { w.ClientSize = new Size((int)(wide * Layered.dpi), old.Height); p.Keeper.Speak(new NynLine { Jp = "やだはしたないよね、食べながら喋んなよ", Cn = "讨厌，多不雅啊，边吃边说话，这句故意写长一点看看换不换行", Act = "坐着" }); Pump(700, () => false); snap("宽" + wide); Must(((Pad)w).Overflow() == null, "宽 " + wide + " 不出格"); } w.ClientSize = old;
            Func<double> load = () => { System.Diagnostics.Process me = System.Diagnostics.Process.GetCurrentProcess(); System.Diagnostics.Stopwatch t = System.Diagnostics.Stopwatch.StartNew(); double cpu = me.TotalProcessorTime.TotalMilliseconds; Pump(5000, () => false); me.Refresh(); return (me.TotalProcessorTime.TotalMilliseconds - cpu) / t.Elapsed.TotalMilliseconds * 100; }; Pump(1500, () => false); double on = load(); ((Pad)w).Go(2); Pump(500, () => false); double off = load(); ((Pad)w).Go(Pad.Shop); Log("占一个核：小卖部 " + on.ToString("0.0") + "%，同一个窗口翻到小剧场 " + off.ToString("0.0") + "%");
            Stall own = new Stall(p); own.Do("跳舞", 60); using (Bitmap b = new Bitmap(700, 240, System.Drawing.Imaging.PixelFormat.Format32bppRgb)) using (Graphics g = Graphics.FromImage(b)) { double sum = 0, first = Took(() => own.Paint(g, new RectangleF(0, 0, 700, 240), Layered.dpi)); for (int i = 0; i < 30; i++) { System.Threading.Thread.Sleep(85); sum += Took(() => own.Paint(g, new RectangleF(0, 0, 700, 240), Layered.dpi)); } Log("柜台头一次画 " + first.ToString("0") + " ms，之后每次 " + (sum / 30).ToString("0.0") + " ms，换动作 " + Took(() => own.Do("怪舞", 3)).ToString("0.0") + " ms"); own.Close(); }
            for (int i = 0; i < 9; i++) p.Keeper.Poke(); Pump(500, () => false); snap("拉门"); ((Pad)w).Go(1); Pump(300, () => false); Must(p.Keeper.Act == "", "翻走就停"); w.Close(); return true;
        }
        if (part == "lag")   // 资源底数：每种场面占一个核多少，主线程哪回停超过 0.12 秒、停在哪
        {
            set.Volume = 0; set.Fuss = set.Drop = false; set.Gods = true; System.Threading.Thread main = System.Threading.Thread.CurrentThread; System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); long beat = 0; string scene = ""; Dictionary<string, int> stuck = new Dictionary<string, int>(); bool over = false; long said1 = -1;
            Action<int> run = ms => { long end = w.ElapsedMilliseconds + ms; while (w.ElapsedMilliseconds < end) { System.Threading.Interlocked.Exchange(ref beat, w.ElapsedMilliseconds); Application.DoEvents(); System.Threading.Thread.Sleep(1); } };
#pragma warning disable 618
            System.Threading.Thread dog = new System.Threading.Thread(() => { while (!over) { System.Threading.Thread.Sleep(25); long b = System.Threading.Interlocked.Read(ref beat), gap = w.ElapsedMilliseconds - b; if (gap < 120 || b == 0) continue; string at; main.Suspend(); try { at = string.Join(" < ", new System.Diagnostics.StackTrace(main, false).GetFrames().Take(16).Select(f => f.GetMethod()).Where(m => m.DeclaringType != null).Select(m => m.DeclaringType.Name + "." + m.Name).ToArray()); } catch (Exception) { at = "?"; } finally { main.Resume(); } string k = scene + "｜" + at; int n; stuck.TryGetValue(k, out n); stuck[k] = n + 1; if (said1 != b) said1 = b; } }) { IsBackground = true, Priority = System.Threading.ThreadPriority.AboveNormal }; dog.Start();
#pragma warning restore 618
            Dictionary<string, int> hot = new Dictionary<string, int>(); int hits = 0; bool prof = Env("PET_PROF", 0) == 1;
#pragma warning disable 618
            if (prof) new System.Threading.Thread(() => { while (!over) { System.Threading.Thread.Sleep(9); System.Diagnostics.StackTrace st = null; main.Suspend(); try { st = new System.Diagnostics.StackTrace(main, false); } catch (Exception) { } finally { main.Resume(); } if (st == null) continue; hits++; HashSet<string> had = new HashSet<string>(); for (int i = 0; i < st.FrameCount; i++) { System.Reflection.MethodBase m = st.GetFrame(i).GetMethod(); if (m == null || m.DeclaringType == null) continue; if (i == 0 && m.DeclaringType.Name == "Thread") break; string k = scene + "｜" + m.DeclaringType.Name + "." + m.Name; if (!had.Add(k)) continue; int n; hot.TryGetValue(k, out n); hot[k] = n + 1; } } }) { IsBackground = true, Priority = System.Threading.ThreadPriority.AboveNormal }.Start();
#pragma warning restore 618
            System.Diagnostics.Process me = System.Diagnostics.Process.GetCurrentProcess(); Action<string, int> watch = (n, ms) => { scene = n; run(700); me.Refresh(); double c0 = me.TotalProcessorTime.TotalMilliseconds; long a = w.ElapsedMilliseconds; run(ms); me.Refresh(); Log(n + "：占一个核 " + ((me.TotalProcessorTime.TotalMilliseconds - c0) * 100 / (w.ElapsedMilliseconds - a)).ToString("0.0") + "%，内存 " + me.PrivateMemorySize64 / 1048576 + " MB"); };
            foreach (string n in Purse.Names) p.memo["货币 " + n] = "99"; scene = "热身"; run(7000);
            if (Env("PET_LOAD", 0) > 0)
            {
                // 占 CPU 的那几个进程由外面的脚本开，程序自己不开
                run(4000);
                p.Summon("奶龙"); List<double> gaps = new List<double>(), pokes = new List<double>(); System.Diagnostics.Stopwatch g = System.Diagnostics.Stopwatch.StartNew(); long until = w.ElapsedMilliseconds + 14000, nextPoke = w.ElapsedMilliseconds + 1500; double was = p.Now; double at = 0;
                while (w.ElapsedMilliseconds < until) { Application.DoEvents(); System.Threading.Thread.Sleep(1); if (p.Now != was && Math.Abs(p.Now - was) > .001) { } double now = g.Elapsed.TotalMilliseconds; gaps.Add(now - at); at = now; if (w.ElapsedMilliseconds > nextPoke) { nextPoke += 1500; double q = g.Elapsed.TotalMilliseconds; p.Poke(); pokes.Add(g.Elapsed.TotalMilliseconds - q); at = g.Elapsed.TotalMilliseconds; } }
                gaps.Sort(); Log("电脑占满时：主线程两次喘气隔多久，中位 " + gaps[gaps.Count / 2].ToString("0") + " ms，99% 在 " + gaps[gaps.Count * 99 / 100].ToString("0") + " ms 内，最长 " + gaps.Last().ToString("0") + " ms；超过 0.2 秒的 " + gaps.Count(x => x > 200) + " 次"); Log("点一下要等 " + string.Join(" ", pokes.Select(x => x.ToString("0")).ToArray()) + " ms");
                over = true; return true;
            }
            watch("待机", 6000); scene = "叫古神"; p.Summon("奶龙"); run(5000); watch("有古神", 6000); scene = "开小卖部"; p.OpenPad(Pad.Shop); run(1500); watch("小卖部", 6000); scene = "买东西"; Pad pd = (Pad)p.PadWindow; foreach (string g in new[] { "韭菜盒子", "小麦粉", "鸡蛋", "博士帽" }) { p.Shop(g); run(900); } p.Keeper.Poke(); run(800); scene = "翻页"; foreach (int i in new[] { 0, 1, 2, 4, 5, 6, 3 }) { pd.Go(i); run(500); } pd.Close(); scene = "开群"; p.OpenGroup(); run(1500); p.GroupWindow.Close(); watch("收拾完", 5000);
            over = true; System.Threading.Thread.Sleep(60); if (prof) foreach (string sc in new[] { "待机", "有古神", "小卖部" }) Log(sc + " 忙在：" + string.Join("，", hot.Where(k => k.Key.StartsWith(sc + "｜") && !k.Key.Contains("ThreadContext") && !k.Key.Contains("NativeWindow") && !k.Key.Contains("SelfTest") && !k.Key.Contains("DisplayClass") && !k.Key.Contains("ComponentManager") && !k.Key.Contains("Program")).OrderByDescending(k => k.Value).Take(34).Select(k => k.Key.Substring(sc.Length + 1) + " " + k.Value).ToArray())); foreach (KeyValuePair<string, int> k in stuck.OrderByDescending(x => x.Value).Take(22)) Log("停了约 " + k.Value * 25 + " ms　" + k.Key); return true;
        }
        if (part == "nynlag")
        {
            set.Volume = 0; set.Fuss = set.Gods = set.Drop = false; 
            p.OpenPad(0); Pump(1500, () => false); Pad w = (Pad)p.PadWindow; for (int i = 0; i < 3; i++) { Log("翻到小卖部 " + Took(() => w.Go(Pad.Shop)).ToString("0.0") + "，头一次画完 " + Took(() => w.Refresh()).ToString("0.0")); Pump(700, () => false); w.Go(0); Pump(300, () => false); } w.Close(); return true;
        }
        if (part == "nynai")
        {
            set.Fuss = set.Gods = set.Drop = false; bad6 = 0; string f9 = Path.Combine(into, "nynai.ini"); File.Delete(f9); p.ai = new AiConfig(f9); p.ai.Save(new AiPick { Site = "DeepSeek", Url = "http://127.0.0.1:" + Environment.GetEnvironmentVariable("PET_AI_PORT") + "/v1", Model = "a-model", Key = "k" }); p.TalkToKeeper("今天有什么好吃的"); DateTime t0 = DateTime.Now; string first = p.Keeper.Line.Cn; Pump(9000, () => { p.KeeperHeard(); return p.Keeper.Line != null && p.Keeper.Line.Cn != first; }); Log("她回：" + p.Keeper.Line.Jp + " / " + p.Keeper.Line.Cn + "，用时 " + (DateTime.Now - t0).TotalSeconds.ToString("0.0") + " 秒"); Must(p.Keeper.Line.Cn != first, "接上了 AI"); string sys = p.LastKeeper ?? ""; Must(sys.Contains("ないです") && sys.Contains("真人") && sys.Contains("今日") | sys.Contains("今天"), "提示词里有人设、禁区和今天的货"); File.WriteAllText(Path.Combine(into, "nyn_prompt.txt"), sys); return true;
        }
        return false;
    }
}
