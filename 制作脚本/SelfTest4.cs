// 自测：自己加歌、活字印刷。在桌宠文件夹的副本里跑，会往「表演才艺midi/我加的」写文件
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

static partial class SelfTest
{
    static bool Later4(string part, string dir, Pet p, Settings set, Func<string> lines, string png)
    {
        string home = Path.Combine(Program.Dir, "表演才艺midi", "我加的"), src = Path.Combine(Program.Dir, "表演才艺midi", "其他midi", "maxi.mid"), mid = Path.Combine(dir, "我做的 maxi.mid");
        if (part == "song")
        {
            File.Copy(src, mid, true); string bad = Path.Combine(dir, "假的.mid"), txt = Path.Combine(dir, "a.txt"), zip = Path.Combine(dir, "一包.zip"), empty = Path.Combine(dir, "没歌.zip"); File.WriteAllText(bad, "MThd 这不是曲子"); File.WriteAllText(txt, "字"); File.Delete(zip); File.Delete(empty);
            using (System.IO.Compression.ZipArchive z = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create)) foreach (string f in Directory.GetFiles(Path.Combine(Program.Dir, "表演才艺midi", "其他midi"), "*.mid", SearchOption.AllDirectories).Where(x => !Path.GetFileName(x).StartsWith("._")).Take(3)) using (Stream o = z.CreateEntry("里面/" + Path.GetFileName(f)).Open()) using (Stream i = File.OpenRead(f)) i.CopyTo(o);
            using (System.IO.Compression.ZipFile.Open(empty, System.IO.Compression.ZipArchiveMode.Create)) { }
            Func<string[], string[]> hit = a => Midi.Among(new DataObject(DataFormats.FileDrop, a)).Select(Path.GetFileName).ToArray(); Log("认得出：" + string.Join(" ", hit(new[] { mid, bad, txt, zip, empty, dir + "\\没有.mid" })) + "；拖字不算 " + (Midi.Among(new DataObject("字")).Length == 0));
            int before = Midi.Songs().Count; DragEventArgs drag = new DragEventArgs(new DataObject(DataFormats.FileDrop, new[] { mid }), 0, 0, 0, DragDropEffects.Copy, DragDropEffects.None); p.TryDrag(drag, false); Log("拖着经过时让放 " + drag.Effect); p.TryDrag(drag, true);
            Pump(9000, () => p.Learnt != null); Log("收下：" + (p.Learnt == null ? "没有" : p.Learnt.Title + "，从第 " + p.Learnt.From.ToString("0.0") + " 秒弹，满音量 " + p.Learnt.Full + " 秒，" + p.Learnt.Notes.Count + " 个音") + "；气泡「" + p.bubble.Words + "」；没去锐评 " + !p.Thinking); Pump(5000, () => p.Song != null && p.band.Tuning); Log("真的在弹 " + p.band.Tuning + "，弹的就是它 " + (p.Song == p.Learnt)); Pump(1500, () => false); Wide(p, png);
            Log("歌单 " + before + " → " + Midi.Songs().Count + "，文件 " + string.Join(" ", Directory.GetFiles(home).Select(Path.GetFileName).ToArray()));
            Piece was = p.Learnt; p.LearnSong(new[] { mid }); Pump(8000, () => p.Learnt != was && p.bubble.Words.StartsWith("收下")); Log("同一首再拖一次，文件还是 " + Directory.GetFiles(home).Length + " 个"); File.AppendAllText(mid, "x"); was = p.Learnt; p.LearnSong(new[] { mid }); Pump(8000, () => p.Learnt != was); Log("同名不同内容，另存一份 " + Directory.GetFiles(home).Length);
            was = p.Learnt; p.LearnSong(new[] { bad }); Pump(4000, () => p.Learnt == null); Pump(200, () => false); Log("坏文件：「" + p.bubble.Words + "」，没抄进来 " + !File.Exists(Path.Combine(home, "假的.mid"))); p.LearnSong(new[] { zip }); Pump(9000, () => p.Learnt != null); Pump(100, () => false); Log("压缩包：「" + p.bubble.Words + "」，歌单 " + Midi.Songs().Count);
            string inside = Path.Combine(home, Path.GetFileName(zip)); was = p.Learnt; p.LearnSong(new[] { inside }); Pump(9000, () => p.Learnt != was); Log("从歌单文件夹里拖出来的，不再抄 " + Directory.GetFiles(home).Length);
            Piece at = Midi.Of(new[] { src, null }, 9.2, new Random(1), 280 / 3.0, true); Log("指定从第 280 拍起：" + (at == null ? "没有" : at.From.ToString("0.000") + " 秒，" + at.Notes.Count + " 个音，头几个 " + string.Join(" ", at.Notes.Take(8).Select(n => n[0].ToString("0.00") + ":" + n[1]).ToArray())));
        }
        else if (part == "print")
        {
            string s = "直到一分十四秒，伴随着一声凄厉的哇袄和一声中气十足的冲刺，那个熟悉的、富有弹性的、介于电吉他和发情期公驴之间的声音重新回到了主旋律上，我才意识到刚才那个说话的逼就是电棍。"; Stopwatch w = Stopwatch.StartNew(); List<double[]> m = new List<double[]>(); short[] a = Print.Make(s, m); long cold = w.ElapsedMilliseconds; w.Restart(); Print.Make(s); Log("拼 " + s.Length + " 个字：" + (a.Length / 44100.0).ToString("0.0") + " 秒，" + m.Count + " 截，第一次 " + cold + " ms，再来 " + w.ElapsedMilliseconds + " ms，最响 " + a.Max(v => Math.Abs((int)v)));
            string miss = new string(s.Where((c, i) => char.IsLetter(c) && !m.Any(k => i >= k[1] && i < k[1] + k[2])).ToArray()); Log("漏念的字「" + miss + "」"); foreach (string t in new[] { "AI 写的 PPT v2", "重新来一行 123", "……", "大家好啊，我是说的道理", "🙂abc鳜" }) { List<double[]> k = new List<double[]>(); short[] b = Print.Make(t, k); Log("「" + t + "」" + (b == null ? "不出声" : (b.Length / 44100.0).ToString("0.00") + " 秒 " + k.Count + " 截")); }
            using (BinaryWriter o = new BinaryWriter(File.Create(Path.Combine(dir, "活字.raw")))) foreach (short v in a) o.Write(v);
            AiReply r = new AiReply("【动作:跳】你这标题起得跟没起似的。【停】【动作:变大】重来。"); p.Voice2(r); Log("有声的 " + (r.Pcm != null) + "，后一拍也有 " + (r.Rest.Count == 1 && r.Rest[0].Pcm != null)); set.Print = true; p.Recite2(r); Pump(300, () => false); Log("在念 " + p.voice.Out.Playing + "「" + p.bubble.Words + "」" + (p.voice.Playing == null ? "" : p.voice.Playing.File)); Wide(p, png); Pump(9000, () => p.bubble.Words == "重来。"); Log("接着念后一拍「" + p.bubble.Words + "」" + p.voice.Playing.File + " " + p.voice.Out.Playing); Pump(5000, () => !p.voice.Out.Playing);
            r = new AiReply("你这标题起得跟没起似的。【停】重来。"); p.Voice2(r); set.Print = false; p.Recite2(r); Pump(300, () => false); Log("关掉以后不念 " + !p.voice.Out.Playing + "，字还有「" + p.bubble.Words + "」"); set.Print = true;
            string f = Path.Combine(dir, "设.ini"); File.Delete(f); Settings t0 = new Settings(f) { Print = false }; t0.Save(); Log("开关存得住 " + !new Settings(f).Print); p.HandPaper("第一段。\n\n第二段，念给你听。"); Pump(600, () => false); p.ReadPaper("第一段。第二段，念给你听。"); Pump(2500, () => p.voice.Out.Playing); Log("念稿子 " + p.voice.Out.Playing); if (p.Sheet != null) using (System.Drawing.Bitmap b = new System.Drawing.Bitmap(p.Sheet.Width, p.Sheet.Height)) { p.Sheet.DrawToBitmap(b, new System.Drawing.Rectangle(System.Drawing.Point.Empty, p.Sheet.Size)); b.Save(Path.Combine(dir, "print_paper.png")); p.Sheet.Close(); } Pump(500, () => false); Log("关窗口就停 " + !p.voice.Out.Playing);
            foreach (string pg in new[] { "玩法", "台词" }) { p.ShowMenu(); p.Menu.GoTo(pg); Pump(2500, () => p.Menu.Stocked); Pump(300, () => false); p.Menu.Picture.Save(Path.Combine(dir, "menu_" + pg + ".png")); }
        }
        else return false; return true;
    }
}

partial class Pet   // 测试用
{
    public void TryDrag(DragEventArgs e, bool drop) { if (drop) OnDragDrop(e); else OnDragEnter(e); }
    public void Voice2(AiReply r) { Voiced(r); } public void Recite2(AiReply r) { Recite(r); } public void HandPaper(string s) { Hand(new AiReply("写好了") { Paper = s }, "x"); } public void ReadPaper(string s) { ReadOut(s); }
}
