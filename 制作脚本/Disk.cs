// 说的道理桌宠：存东西。先写到旁边的临时文件再换过去，写到一半死机、断电，原来那份还在
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

static class Disk
{
    public static void Write(string path, string[] lines, Encoding e)
    {
        string t = path + ".新"; using (FileStream f = new FileStream(t, FileMode.Create, FileAccess.Write)) using (StreamWriter w = new StreamWriter(f, e)) { foreach (string s in lines) w.WriteLine(s); w.Flush(); f.Flush(true); }
        if (File.Exists(path)) File.Replace(t, path, null, true); else File.Move(t, path);
    }

    // 日记、交情、记得的事存得勤，放到后面慢慢写，不让画面等硬盘。同一个文件攒着的只写最新那份
    static readonly Dictionary<string, KeyValuePair<string[], Encoding>> todo = new Dictionary<string, KeyValuePair<string[], Encoding>>(); static Task job = Task.FromResult(0);
    public static void Later(string path, string[] lines, Encoding e) { lock (todo) { bool first = todo.Count == 0; todo[path] = new KeyValuePair<string[], Encoding>(lines, e); if (first) job = job.ContinueWith(x => Drain()); } }
    static void Drain()
    {
        while (true)
        {
            string path = null; KeyValuePair<string[], Encoding> v = default(KeyValuePair<string[], Encoding>); lock (todo) { foreach (string k in todo.Keys) { path = k; break; } if (path == null) return; v = todo[path]; }
            try { Write(path, v.Key, v.Value); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            lock (todo) if (todo[path].Key == v.Key) todo.Remove(path);   // 写的时候又有新的，就再写一遍
        }
    }
    public static void Flush() { Task t; lock (todo) t = job; t.Wait(5000); }
    public static string[] Read(string path) { Flush(); return File.ReadAllLines(path); }
}
