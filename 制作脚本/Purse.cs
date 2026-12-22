// 说的道理桌宠：抽奖抽中的东西当货币，花在图鉴里没见过的古神身上
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

static class Purse
{
    public static readonly string[] Names = { "轮椅", "韭菜盒子", "道理头", "冰块" };
    public static int Of(int prize) { return prize == 4 ? 3 : prize; }   // 转盘上第 3 格是「寄」，抽不中
    static Dictionary<string, int[]> prices; static DateTime stamp; static int looked;
    // 古神价钱.txt：名字 = 货币 数量 + 货币 数量。返回四种各要多少；写错的那行按没写算
    public static int[] Price(string god)
    {
        if (prices == null || Math.Abs(Environment.TickCount - looked) > 5000)
        {
            string f = Path.Combine(Program.Dir, "古神价钱.txt"); looked = Environment.TickCount; DateTime now = File.GetLastWriteTimeUtc(f); if (prices != null && now == stamp) goto known; stamp = now; prices = new Dictionary<string, int[]>();
            try { if (File.Exists(f)) foreach (string s in File.ReadAllLines(f)) { int i = s.IndexOf('='); int[] p = i < 1 || s[0] == '#' ? null : Parse(s.Substring(i + 1)); if (p != null) prices[s.Substring(0, i).Trim()] = p; } }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        known: int[] v; return prices.TryGetValue(god, out v) ? v : new[] { 0, 0, 70, 0 };
    }
    public static int[] Parse(string s)
    {
        int[] p = new int[4]; foreach (string one in s.Split('+')) { Match m = Regex.Match(one.Trim(), @"^(\S+?)\s*(\d{1,4})$"); int k = m.Success ? Array.IndexOf(Names, m.Groups[1].Value) : -1; if (k < 0) return null; p[k] += int.Parse(m.Groups[2].Value); }
        return p.Sum() > 0 ? p : null;
    }
}

partial class Pet
{
    public int[] Coffer { get { return Purse.Names.Select(n => { int v; return int.TryParse(memo["货币 " + n] ?? "0", out v) ? Math.Max(0, v) : 0; }).ToArray(); } }
    // 抽中一次给 10 到 50 个，和屏幕上掉多少个没关系
    int Earn(int prize) { int n = rnd.Next(10, 51); memo.Count("货币 " + Purse.Names[Purse.Of(prize)], n); memo.Save(); return n; }
    public string Visitor { get { return guest == null ? "" : god.Name; } }
    public void TestEarn(int prize) { Earn(prize); }
    // 叫一只没见过的古神来。成了返回 null，不成返回为什么，一个子儿也不扣
    public string Hire(string name)
    {
        int[] p = Purse.Price(name), have = Coffer; if (p.Where((v, i) => v > have[i]).Any()) return "还不够";
        string no = Tied(); if (no != null) return no;
        if (!Come(new Cause { Who = name, Kind = "召唤", Clip = "", Words = Any(rnd, "听说你攒了半天，就为了叫我来？", "谁花钱请的我？排面", "钱我收到了，人我也到了") })) return "这会儿叫不来，等一下";
        for (int i = 0; i < 4; i++) if (p[i] > 0) memo.Count("货币 " + Purse.Names[i], -p[i]); memo.Save(); bonds.Save(); return null;
    }
}
