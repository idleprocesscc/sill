using System.IO;
using System.Text.Json.Nodes;
using WF = System.Windows.Forms;
using SD = System.Drawing;

namespace Sill;

sealed class Shake
{
    double dir, from, ext;
    readonly List<double> flips = new();

    public void Reset(double x)
    {
        dir = 0;
        from = x;
        ext = x;
        flips.Clear();
    }

    public bool Feed(double x, double t, double far)
    {
        if (dir == 0)
        {
            if (Math.Abs(x - from) > 4)
            {
                dir = x > from ? 1 : -1;
                ext = x;
            }
            return false;
        }
        if ((x - ext) * dir > 0)
        {
            ext = x;
            return false;
        }
        if ((ext - x) * dir <= 6) return false;
        if (Math.Abs(ext - from) >= far) flips.Add(t); else flips.Clear();
        from = ext;
        ext = x;
        dir = -dir;
        flips.RemoveAll(f => t - f > 1.0);
        return flips.Count >= 3;
    }
}

sealed partial class Pet
{
    const int KEEP = 99991, AGAIN = 99992;
    readonly Shake shake = new();
    bool shook;
    double shakeCool;
    Action<int>? choose;
    int chosen;

    void ShakeTick()
    {
        double t = Now;
        if (!shook && t > shakeCool && shake.Feed(win.Frame.L / S, t, Math.Max(60, H * 0.32)))
        {
            shook = true;
            Js("pet.dizzy(true)");
        }
    }

    List<long> Rolled =>
        (ud.Str("rolled") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => long.TryParse(x, out var n) ? n : -1).Where(n => n > 0).ToList();

    void SetRolled(IEnumerable<long> L) => ud.Set("rolled", string.Join(",", L));

    bool IsRolled(string a) => a.StartsWith("摇:", StringComparison.Ordinal) && long.TryParse(a[2..], out var n) && Rolled.Contains(n);

    static string RollPath(long n) => Path.Combine(Settings.Dir, "thumbs", "摇-" + n + ".png");

    static SD.Image? RollPic(long n)
    {
        var k = "摇:" + n;
        if (pics.TryGetValue(k, out var i) && i != null) return i;
        var p = RollPath(n);
        try { i = File.Exists(p) ? SD.Image.FromStream(new MemoryStream(File.ReadAllBytes(p))) : null; } catch { i = null; }
        if (i != null) pics[k] = i;
        return i;
    }

    static void DropRollPic(long n)
    {
        pics.Remove("摇:" + n);
        try { File.Delete(RollPath(n)); } catch { }
    }

    static SD.Image? SmallPic(string n, int px)
    {
        var key = n + "@" + px;
        if (pics.TryGetValue(key, out var c)) return c;
        if (Pic(n) is not { } i) return null;
        var b = new SD.Bitmap(px, px, SD.Imaging.PixelFormat.Format32bppArgb);
        using (var g = SD.Graphics.FromImage(b))
        {
            g.InterpolationMode = SD.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = SD.Drawing2D.PixelOffsetMode.HighQuality;
            g.DrawImage(i, 0, 0, px, px);
        }
        pics[key] = b;
        return b;
    }

    void KeepRoll(long n)
    {
        var L = Rolled.Where(x => x != n).Append(n).ToList();
        if (L.Count > 6)
        {
            foreach (var o in L.Take(L.Count - 6)) DropRollPic(o);
            L.RemoveRange(0, L.Count - 6);
        }
        SetRolled(L);
        ud.Set("head", "摇:" + n);
        Later(350, () => ShootRoll(n));
    }

    void DoUnroll(long n)
    {
        SetRolled(Rolled.Where(x => x != n));
        DropRollPic(n);
        if (ud.Str("head") == "摇:" + n) Run("head " + HEADS[0]);
    }

    async void ShootRoll(long n)
    {
        if (Work || seat != null || moving != null || drag || falling || choose != null || Alpha != 1) return;
        if (ud.Str("head") != "摇:" + n || !Rolled.Contains(n)) return;
        var png = await win.CapturePngAsync();
        if (png == null) return;
        try
        {
            using var src = new SD.Bitmap(new MemoryStream(png));
            double k = src.Width / Math.Max(1, win.Frame.W), side = Hp * 0.664 * k;
            var from = new SD.RectangleF((float)(src.Width / 2.0 - side / 2), (float)(Hp * 0.168 * k), (float)side, (float)side);
            using var b = new SD.Bitmap(80, 80, SD.Imaging.PixelFormat.Format32bppArgb);
            using (var g = SD.Graphics.FromImage(b))
            {
                g.Clear(SD.Color.Transparent);
                g.InterpolationMode = SD.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = SD.Drawing2D.PixelOffsetMode.HighQuality;
                g.DrawImage(src, new SD.RectangleF(0, 0, 80, 80), from, SD.GraphicsUnit.Pixel);
            }
            var p = RollPath(n);
            Directory.CreateDirectory(Path.GetDirectoryName(p)!);
            b.Save(p, SD.Imaging.ImageFormat.Png);
            pics.Remove("摇:" + n);
        }
        catch (Exception x) { Log.W("roll thumb: " + x.GetType().Name); }
    }

    static string? IconB64(string n)
    {
        var p = Path.Combine(AppContext.BaseDirectory, "web", "thumbs", "图标-" + n + ".png");
        try { return File.Exists(p) ? Convert.ToBase64String(File.ReadAllBytes(p)) : null; } catch { return null; }
    }

    async void Offer(long n)
    {
        if (deckOpen && deckClosing == 0)
        {
            choose = null;
            Fold();
        }
        var deck = await DeckUp();
        var p = win.Frame;
        var hd = HeadC;
        int sd = seat?.Side ?? 0;
        var foot = new Pt(hd.X, p.B - (G + Hp * 0.10));
        var body = sd == 0
            ? new Rc(hd.X - Hp * 0.58, p.B - Hp * 0.72, Hp * 1.16, Hp * 0.72)
            : new Rc(hd.X - Hp * 0.40, hd.Y - Hp * 0.36, Hp * 0.80, Hp * 0.72);
        var a = Area;
        var u0 = new Rc(hd.X - 640 * S, hd.Y - 560 * S, 1280 * S, 1120 * S);
        double ul = Math.Max(u0.L, a.L), ut = Math.Max(u0.T, a.T);
        var u = new Rc(ul, ut, Math.Min(u0.R, a.R) - ul, Math.Min(u0.B, a.B) - ut);
        bool right = hd.X + Hp * 0.36 + 150 * S < u.R;
        double dir = sd == 1 ? 0 : sd == -1 ? 180 : right ? 0 : 180;
        var from = sd == 0 ? foot : hd;

        deckFrame = u.Round();
        deck.ClickThrough = true;
        await deck.Unpark(deckFrame);
        if (deck.Parked) await deck.Unpark(deckFrame);
        if (deck != this.deck) return;

        double ds = deck.PageScale;
        JsonArray R(Rc r) => new(Math.Round((r.L - u.L) / ds, 1), Math.Round((r.T - u.T) / ds, 1), Math.Round(r.W / ds, 1), Math.Round(r.H / ds, 1));
        JsonArray Pnt(Pt q) => new(Math.Round((q.X - u.L) / ds, 1), Math.Round((q.Y - u.T) / ds, 1));
        JsonNode Card(int id, string t, string icon) => new JsonObject
        {
            ["id"] = id, ["kind"] = "t", ["label"] = "", ["body"] = T(t), ["icon"] = IconB64(icon), ["age"] = 0,
        };
        var look = ud.Str("look");
        var o = new JsonObject
        {
            ["slips"] = new JsonArray(Card(KEEP, "留下", "留下"), Card(AGAIN, "再摇", "摇一个")),
            ["from"] = Pnt(from),
            ["keep"] = new JsonArray(R(body)),
            ["dir"] = dir,
            ["vis"] = R(u),
            ["spot"] = Pnt(from),
            ["theme"] = LightTheme() ? "light" : "dark",
            ["words"] = new JsonObject(),
            ["quiet"] = ud.Bool("mute") || look == "默片" || DateTime.Now.Hour < 8,
            ["choose"] = true,
        };
        chosen = 0;
        choose = k =>
        {
            if (k == AGAIN) Later(220, () => Js("pet.roll()"));
            else KeepRoll(n);
        };
        deck.Order(Native.HWND_TOPMOST);
        deckRects = new();
        deckHull = new Rc(hd.X, hd.Y, 0, 0);
        deckOpen = true;
        deckClosing = 0;
        deckT0 = lastIn = Now;
        deck.OpenPlain(o.ToJsonString());
        Js("pet.dealt(true)");
    }

    void RollMenu(WF.ToolStripMenuItem h)
    {
        var cur = ud.Str("head") ?? "狐狸";
        var L = Rolled;
        static string Tag(long n) => "№" + (n % 10000).ToString("D4");
        foreach (var n in L)
        {
            var key = "摇:" + n;
            var k = new WF.ToolStripMenuItem(Tag(n)) { Checked = cur == key, Image = RollPic(n) };
            if (k.Image == null && cur == key) ShootRoll(n);
            k.Click += (_, _) => Run("head " + key);
            h.DropDownItems.Add(k);
        }
        var roll = new WF.ToolStripMenuItem(Tr("摇一个")) { Image = SmallPic("图标-摇一个", (int)(18 * S)), ImageScaling = WF.ToolStripItemImageScaling.None };
        roll.Click += (_, _) => Run("roll");
        h.DropDownItems.Add(roll);
        if (L.Count == 0) return;
        var del = new WF.ToolStripMenuItem(Tr("删掉"));
        if (del.DropDown is WF.ToolStripDropDownMenu dd) dd.ImageScalingSize = new SD.Size((int)(38 * S), (int)(38 * S));
        foreach (var n in L)
        {
            var k = new WF.ToolStripMenuItem(Tag(n)) { Image = RollPic(n) };
            k.Click += (_, _) => DoUnroll(n);
            del.DropDownItems.Add(k);
        }
        h.DropDownItems.Add(del);
    }
}
