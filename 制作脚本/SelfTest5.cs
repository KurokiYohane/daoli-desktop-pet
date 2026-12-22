// 自测：快进几个小时，数来的是小偷还是来串门的，串门时和道理做了什么。visits　环境变量 PET_EVERY 闹间隔　PET_POKE 每隔多少秒点它一下（0 不点）　PET_SOAK 分钟
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

static partial class SelfTest
{
    static string Pick(string s, string from) { int i = s.IndexOf(from); return i < 0 ? "（没有「" + from + "」）" : s.Substring(i, Math.Min(160, s.Length - i)).Replace("\n", " / "); }
    static int Env(string k, int d) { int v; return int.TryParse(Environment.GetEnvironmentVariable(k), out v) ? v : d; }
    static string Tally(IEnumerable<string> w) { return string.Join(" ", w.GroupBy(k => k).OrderByDescending(k => k.Count()).Select(k => k.Key + k.Count()).ToArray()); }
    // day：快进几小时，数每一样自己会发生的事。PET_FEED 每隔多少秒喂它一口（0 不喂）　PET_HOUR 从几点开始
    static void Day(Pet p, Settings set)
    {
        set.Drop = set.Fuss = set.Gods = true; set.Every = Env("PET_EVERY", 5); p.PalChance = .3; p.ForceStrain = false; int mins = Env("PET_SOAK", 180), poke = Env("PET_POKE", 0), feed = Env("PET_FEED", 0); DateTime from = new DateTime(2026, 1, 1, Env("PET_HOUR", 15), 0, 0); double t0 = p.Now, end = t0 + mins * 60, np = t0 + poke, nf = t0 + feed, last = t0, quiet = 0, quietAt = t0, lay = 0, live = 0, idle = 0;
        p.Today = () => from.AddSeconds(p.Now - t0); int said = 0, fury = 0; double sulk = 0, coinLay = 0; bool mad = false; HashSet<Food> coins = new HashSet<Food>(); double[] m = new double[3]; bool was = false;
        for (int i = 0; p.Now < end; i++)
        {
            p.Skip(.05); if (i % 40 == 0) Application.DoEvents(); double t = p.Now, dt = t - last; last = t; if (poke > 0 && t > np) { np = t + poke; p.Poke(); } if (feed > 0 && t > nf) { nf = t + (p.TestFeed() ? feed : 5); }
            lay += p.foods.Count(f => f.Landed && !f.Taken) * dt; if (p.Guest != null || p.Thief != null) live += dt; m[p.Mood > 65 ? 2 : p.Mood < 40 ? 0 : 1] += dt; foreach (Food f in p.foods) if (f.Special) { coins.Add(f); if (f.Landed && !f.Taken) coinLay += dt; } if (p.Furious && !mad) fury++; mad = p.Furious; if (p.Sulking) sulk += dt; bool talk = p.Speaking; if (talk && !was) said++; if (talk) { quiet = Math.Max(quiet, t - quietAt); quietAt = t; } was = talk;
        }
        double all = end - t0; Log("闹间隔 " + set.Every + "，点 " + poke + "，喂 " + feed + "，" + mins + " 分钟：出声 " + said + " 次，最久 " + (Math.Max(quiet, end - quietAt) / 60).ToString("0.0") + " 分钟没声；地上平均 " + (lay / all).ToString("0.0") + " 个盒子；有客或贼 " + (live / all).ToString("0%") + "；心情差/平/好 " + string.Join(" ", m.Select(v => (v / all).ToString("0%")).ToArray()) + "；饿 " + p.Hunger.ToString("0") + " 胖 " + p.Fat);
        Log("  铜钱盒子掉了 " + coins.Count + " 个，每个在地上 " + (coins.Count == 0 ? 0 : coinLay / coins.Count).ToString("0") + " 秒；彻底急眼 " + fury + " 次，怄气 " + (sulk / 60).ToString("0") + " 分钟"); Log("  记的事 " + string.Join(" ", p.diary.On(p.Today()).Where(k => !k.Key.StartsWith("小偷:")).OrderByDescending(k => k.Value).Select(k => k.Key + k.Value).ToArray())); Log("  自己闹 " + Tally(p.Whims.Select(w => new[] { "念叨", "随便说", "安静", "转盘", "念叨", "说心情", "欧内的手", "变身", "蚊子" }.ElementAtOrDefault(w) ?? "串门")) + "　安静 " + Tally(p.Solos)); Log("  反应 " + Tally(p.Reacted));
        Log("  台词 " + Tally(p.Told.Select(k => k.Split(new[] { " = " }, StringSplitOptions.None)[0].Split(' ')[0]))); int[] l = p.Loves; Log("  好感 " + l.Length + " 只，平均 " + (l.Length == 0 ? 0 : l.Average()).ToString("0.0") + "，负 " + l.Count(v => v < 0) + "，≤-20 " + l.Count(v => v <= -20) + "，≥30 " + l.Count(v => v >= 30));
    }
    static bool Later5(string part, Pet p, Settings set)
    {
        if (part == "mend")   // 断电把存档变成一串空字节：上一次的顶上；坏的不会盖掉旧的
        {
            string f = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "道理存档自检.txt"); System.Text.Encoding u = System.Text.Encoding.UTF8; Action wipe = () => System.IO.File.WriteAllBytes(f, new byte[64]); System.IO.File.Delete(f); System.IO.File.Delete(f + ".旧");
            Disk.Write(f, new[] { "货币 冰块 = 10" }, u); Disk.Write(f, new[] { "货币 冰块 = 20" }, u); Log("平时读到 " + new Memo(f)["货币 冰块"] + "（该是 20）"); wipe(); Log("坏了以后 " + new Memo(f)["货币 冰块"] + "（该是 10）");
            wipe(); Disk.Write(f, new[] { "货币 冰块 = 30" }, u); wipe(); Log("坏着又存过 " + new Memo(f)["货币 冰块"] + "（该是 10）"); System.IO.File.Delete(f); Log("文件没了 " + new Memo(f)["货币 冰块"] + "（该是 10）"); System.IO.File.Delete(f); System.IO.File.Delete(f + ".旧"); Log("两份都没有 " + (new Memo(f)["货币 冰块"] ?? "空") + "（该是 空）"); return true;
        }
        if (part == "day") { Day(p, set); return true; }
        if (part == "look")   // 把 PET_WHO 里的古神（逗号隔开）一只只叫来拍照，加了新古神用它看一眼
        {
            string dir = System.IO.Path.GetDirectoryName(report); p.PalChance = 0;
            foreach (string name in (Environment.GetEnvironmentVariable("PET_WHO") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                p.DropAll(); bool came = p.Summon(name); Pump(9000, () => p.Visit == 2); Pump(500, () => false);
                Wide(p, System.IO.Path.Combine(dir, "look_" + name + ".png")); Log(name + " 来了 " + came + "，站住了 " + (p.Visit > 0) + "，说「" + p.TalkWords.Replace("\n", "") + "」");
            }
            p.DropAll(); return true;
        }
        if (part == "trio")   // 带着同伴来的时候三方拌嘴；不带就两个人（假接口，端口在 PET_AI_PORT）
        {
            string f = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(report), "trio.ini"); System.IO.File.Delete(f); p.ai = new AiConfig(f); p.ai.Self = true; p.ai.Save(new AiPick { Site = "DeepSeek", Url = "http://127.0.0.1:" + Environment.GetEnvironmentVariable("PET_AI_PORT") + "/v1", Model = "a-model", Key = "k" });
            p.ForcePal = "奶龙"; Log("来了 " + p.Summon("炫狗") + "，带着 " + p.Pal); p.ForcePal = null; List<string> spoke = new List<string>(); string w0 = "", w1 = "";
            Pump(15000, () => p.Visit == 9); Pump(25000, () => { if (p.TalkWords != w0) { w0 = p.TalkWords; spoke.Add(p.Talker + "：" + w0.Replace("\n", "")); } if (p.bubble.Words != w1) { w1 = p.bubble.Words; spoke.Add("道理：" + w1); } return p.Visit != 9; });
            Log("拌嘴 " + p.Skits + " 段：" + string.Join("｜", spoke.ToArray())); Log("聊完接着 " + p.Visit);
            Pump(8000, () => !p.voice.Out.Playing); Log("弹飞古神，AI 接了 " + p.Mark("弹飞古神", true) + "，问的是：" + p.LastAsk); Pump(8000, () => !p.Thinking); string asked1 = p.LastAsk; p.Mark("古神抓贼", true); Log("十分钟内第二件事不再问 " + (p.LastAsk == asked1 && !p.Thinking)); return true;
        }
        if (part == "brief")   // 给 AI 的处境里有没有古神的交情、旧账、同伴和小偷（不联网）
        {
            p.bonds.Get("炫狗").Love = 70; p.bonds.Get("说的道莉").Love = 55; p.bonds.Get("鱼大嘴").Love = -40; p.bonds.Get("鱼大嘴").Stole = 3; p.bonds.Get("奶龙").Stole = 2;
            string s0 = p.TestBrief(); Log("没客人：" + Pick(s0, "古神里")); Log("关系没到的不提 " + !s0.Contains("跟你处得好的有哈比虾"));
            p.ForcePal = "奶龙"; p.Summon("炫狗"); p.ForcePal = null; p.bonds.Get("炫狗").Fed = 4; p.bonds.Get("炫狗").Met = 9; string s1 = p.TestBrief(); Log("有客人：" + Pick(s1, "旁边站着"));
            Log("召唤名单前几个：" + Pick(s1, "【召唤:X】"));
            return true;
        }
        if (!part.StartsWith("visits")) return false;
        set.Drop = set.Fuss = set.Gods = true; set.Every = Env("PET_EVERY", 5); p.PalChance = .3; p.ForceStrain = false; int mins = Env("PET_SOAK", 60), poke = Env("PET_POKE", 0), visits = 0, thieves = 0, both = 0, empty = 0; double end = p.Now + mins * 60, next = p.Now + poke, from = 0, stay = 0, last = p.Now, gap = 0;
        string g0 = null, b0 = null, d0 = null; bool act = false, met = false; Dictionary<string, int> deeds = new Dictionary<string, int>(), why = new Dictionary<string, int>(); List<string> order = new List<string>(); HashSet<string> who = new HashSet<string>(); string[] with = Pet.Human.Concat(Pet.Deeds3).Concat(new[] { "合体", "送礼", "送铜钱", "撞一下", "跳舞", "躲猫猫", "递吃的", "绕" }).ToArray();
        for (int i = 0; p.Now < end; i++)
        {
            p.Skip(.05); if (i % 40 == 0) Application.DoEvents(); double t = p.Now; if (poke > 0 && t > next) { next = t + poke; p.Poke(); }
            string g = p.Guest, b = p.Thief, d = p.Doing;
            if (g != null && g0 == null) { visits++; who.Add(g); order.Add("客"); from = t; gap = Math.Max(gap, t - last); act = false; string w = p.WhyCome == null ? "叫来的" : p.WhyCome.Split('：')[0]; int n; why.TryGetValue(w, out n); why[w] = n + 1; }
            if (g == null && g0 != null) { stay += t - from; last = t; if (!act) empty++; }
            if (b != null && b0 == null) { thieves++; order.Add("偷"); met = false; }
            if (b != null && g != null && !met) { met = true; both++; }
            if (d != null && d != d0) { int n; deeds.TryGetValue(d, out n); deeds[d] = n + 1; if (with.Contains(d)) act = true; }
            g0 = g; b0 = b; d0 = d;
        }
        Log("闹间隔 " + set.Every + " 分钟，" + (poke > 0 ? "每 " + poke + " 秒点它一下" : "没人碰") + "，过了 " + mins + " 分钟：串门 " + visits + "（" + who.Count + " 种），小偷 " + thieves + "，两边碰上 " + both + "；最久 " + (gap / 60).ToString("0.0") + " 分钟没人串门，每次待 " + (visits == 0 ? 0 : stay / visits).ToString("0") + " 秒，光来不互动的 " + empty);
        Log("  次序 " + string.Join("", order.ToArray())); Log("  来由 " + string.Join(" ", why.OrderByDescending(k => k.Value).Select(k => k.Key + k.Value).ToArray())); Log("  做了 " + string.Join(" ", deeds.OrderByDescending(k => k.Value).Select(k => k.Key + k.Value).ToArray()));
        return true;
    }
}

partial class Pet   // 测试用：把钟往前拨，正在放的声音也按拨过的钟放完
{
    double voiceAt, talkSince; Clip voiceWas, talkWas;
    public bool Speaking { get { return voice.Out.Playing || guestOut.Playing; } } public int[] Loves { get { return bonds.All.Select(k => k.Value.Love).ToArray(); } }
    public bool TestFeed() { Food f = foods.FirstOrDefault(x => x.Landed && !x.Taken && !x.Held); if (f == null || !Idle || Fullness >= 6) return false; f.Held = true; Eat(f); return true; }
    public void Skip(double sec)
    {
        warp += sec; Step(); if (IsDisposed) return; double t = Now;
        if (!voice.Out.Playing) voiceWas = null; else if (voice.Playing != voiceWas) { voiceWas = voice.Playing; voiceAt = t; } else if (voiceWas == null || t - voiceAt > voiceWas.Seconds) voice.Out.Stop();
        if (!guestOut.Playing) talkWas = null; else if (guestClip != talkWas) { talkWas = guestClip; talkSince = t; } else if (talkWas == null || t - talkSince > talkWas.Seconds) guestOut.Stop();
    }
}
