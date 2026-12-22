// 说的道理桌宠：看看有没有新版。只在你点菜单、或者打字问它的时候联网，问的是 GitHub 的公开接口，不带任何你的东西
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

static class Release
{
    const string Api = "https://api.github.com/repos/KurokiYohane/daoli-desktop-pet/releases/latest"; public const string Page = "https://github.com/KurokiYohane/daoli-desktop-pet/releases/latest";
    public static string Latest()
    {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; HttpWebRequest q = (HttpWebRequest)WebRequest.Create(Api); q.UserAgent = "desktop-pet"; q.Accept = "application/vnd.github+json"; q.Timeout = q.ReadWriteTimeout = 15000;
        using (WebResponse r = q.GetResponse()) using (StreamReader s = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) { Dictionary<string, object> d = new JavaScriptSerializer().DeserializeObject(s.ReadToEnd()) as Dictionary<string, object>; object tag; return d != null && d.TryGetValue("tag_name", out tag) ? tag as string : null; }
    }
    // 版本号按数字一段段比，1.10 比 1.9 新
    public static bool Newer(string a, string b)
    {
        MatchCollection x = Regex.Matches(a ?? "", @"\d+"), y = Regex.Matches(b ?? "", @"\d+"); for (int i = 0; i < Math.Max(x.Count, y.Count); i++) { long m = i < x.Count ? long.Parse(x[i].Value) : 0, n = i < y.Count ? long.Parse(y[i].Value) : 0; if (m != n) return m > n; } return false;
    }
}

partial class Pet
{
    Task<string> asking1;
    void LookNew()
    {
        if (asking1 != null) return; bubble.Say("我去看看…", Now, 16, false);
        asking1 = Task.Run(() => { try { return Release.Latest() ?? ""; } catch (WebException e) { HttpWebResponse r = e.Response as HttpWebResponse; return r != null && r.StatusCode == HttpStatusCode.NotFound ? "" : null; } catch (IOException) { return null; } catch (ArgumentException) { return null; } catch (InvalidOperationException) { return null; } });
        asking1.ContinueWith(k =>
        {
            asking1 = null; if (Leaving || IsDisposed) return; string v = k.Result; bubble.Hush(Now);
            if (v == null) { Reply1("连不上 GitHub", "网的问题，不是我的问题"); return; } if (!Release.Newer(v, Fault.Version)) { Reply1("你这就是最新的，" + Fault.Version, "我已经是最好的我了", "跳"); return; }
            AskYou("出新版了，" + v + "，你现在是 " + Fault.Version, new[] { "去看看", "先不了" }, 1, i => { if (i == 0) Process.Start(Release.Page); });
        }, TaskScheduler.FromCurrentSynchronizationContext());
    }
}
