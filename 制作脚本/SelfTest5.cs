// 自测：快进几个小时，数来的是小偷还是来串门的，串门时和道理做了什么。visits　环境变量 PET_EVERY 闹间隔　PET_POKE 每隔多少秒点它一下（0 不点）　PET_SOAK 分钟
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

static partial class SelfTest
{
    static int Env(string k, int d) { int v; return int.TryParse(Environment.GetEnvironmentVariable(k), out v) ? v : d; }
    static bool Later5(string part, Pet p, Settings set)
    {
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
    public void Skip(double sec)
    {
        warp += sec; Step(); if (IsDisposed) return; double t = Now;
        if (!voice.Out.Playing) voiceWas = null; else if (voice.Playing != voiceWas) { voiceWas = voice.Playing; voiceAt = t; } else if (voiceWas == null || t - voiceAt > voiceWas.Seconds) voice.Out.Stop();
        if (!guestOut.Playing) talkWas = null; else if (guestClip != talkWas) { talkWas = guestClip; talkSince = t; } else if (talkWas == null || t - talkSince > talkWas.Seconds) guestOut.Stop();
    }
}
