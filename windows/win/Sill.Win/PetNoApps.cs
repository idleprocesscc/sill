using System.Text.Json;
using WF = System.Windows.Forms;

namespace Sill;

sealed partial class Pet
{
    Dictionary<string, string> NoApps
    {
        get
        {
            try { return JsonSerializer.Deserialize<Dictionary<string, string>>(ud.Str("noApps") ?? "{}") ?? new(); }
            catch { return new(); }
        }
        set => ud.Set("noApps", JsonSerializer.Serialize(value));
    }

    static string AppKey(string path) => path.Trim().ToLowerInvariant();

    bool FromNoApp()
    {
        var L = NoApps;
        if (L.Count == 0) return false;
        var (_, path) = Icons.FrontApp();
        return path.Length > 0 && L.ContainsKey(AppKey(path));
    }

    bool cardMenu;

    void CardMenu(int id)
    {
        var s = slips.FirstOrDefault(x => x.Id == id);
        if (s == null || s.AppPath.Length == 0) return;
        var name = s.App.Length > 0 ? s.App : System.IO.Path.GetFileNameWithoutExtension(s.AppPath);
        var m = NewMenu(18);
        var k = new WF.ToolStripMenuItem(Tr("不收「{}」复制的东西").Replace("{}", name));
        k.Click += (_, _) =>
        {
            var L = NoApps;
            L[AppKey(s.AppPath)] = name;
            NoApps = L;
            if (Debug) Log.W("no app added (" + L.Count + ")");
        };
        m.Items.Add(k);
        cardMenu = true;
        m.Closed += (_, _) => { cardMenu = false; lastIn = Now; };
        var c = Native.Cursor();
        m.Show(new System.Drawing.Point((int)c.X, (int)c.Y));
        WatchMenu(m);
    }

    void NoAppsMenu(WF.ToolStripItemCollection more)
    {
        var L = NoApps;
        if (!SlipsOn || L.Count == 0) return;
        var box = Box(more, "不收的 App", "不收");
        foreach (var (key, name) in L.OrderBy(x => x.Value))
        {
            var k = new WF.ToolStripMenuItem(name) { ToolTipText = Tr("点一下放回来") };
            try
            {
                if (System.IO.File.Exists(key) && System.Drawing.Icon.ExtractAssociatedIcon(key) is { } ic)
                    k.Image = new System.Drawing.Bitmap(ic.ToBitmap(), (int)(16 * S), (int)(16 * S));
            }
            catch { }
            k.Click += (_, _) =>
            {
                var M = NoApps;
                M.Remove(key);
                NoApps = M;
            };
            box.DropDownItems.Add(k);
        }
    }
}
