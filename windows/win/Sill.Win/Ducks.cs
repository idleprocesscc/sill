using System.IO;
using System.Text.Json;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Sill;

sealed class DuckWindow : ClearWindow
{
    readonly Image img = new() { Stretch = Stretch.Fill };
    byte[]? pix;
    int pw, ph, n;
    double cw, ch;
    Pt? at;
    Rc goal;
    bool up, clickThrough = true;
    public Action<double, double>? Tap;

    public DuckWindow() : base(Native.WS_EX_TRANSPARENT)
    {
        Content = img;
        img.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            if (img.ActualWidth <= 0 || img.ActualHeight <= 0) return;
            var p = e.GetPosition(img);
            Tap?.Invoke(p.X / img.ActualWidth * cw, p.Y / img.ActualHeight * ch);
        };
    }

    public override bool Asleep => !up;

    public void Off()
    {
        at = null;
        pix = null;
        img.Source = null;
        up = false;
        ClickThrough = true;
        if (IsVisible) Hide();
    }

    public void Set(JsonElement d, Rc pet, double k)
    {
        if (d.ValueKind != JsonValueKind.Object || !Num(d, "x", out var x) || !Num(d, "w", out var w) || !Num(d, "h", out var h) || w <= 0 || h <= 0)
        {
            Off();
            return;
        }
        if (d.TryGetProperty("png", out var pv) && pv.ValueKind == JsonValueKind.String) Load(pv.GetString() ?? "");
        cw = w;
        ch = h;
        double W = Math.Round(w * k), H = Math.Round(h * k);
        if (at == null || d.TryGetProperty("fresh", out _))
        {
            var a = Native.Screen(pet).work;
            double foot = Num(d, "foot", out var ft) ? ft : 0;
            at = new Pt(Math.Min(Math.Max(pet.L + x * k, a.L), a.R - W), a.B + foot * k - H);
        }
        goal = new Rc(at.Value.X, at.Value.Y, W, H);
        up = true;
    }

    public void Tick(IntPtr pet, bool petTop, bool off)
    {
        if (Hwnd == IntPtr.Zero) return;
        if (off || !up || at == null || Hushed)
        {
            ClickThrough = true;
            if (IsVisible) Hide();
            return;
        }
        if (!IsVisible) ShowQuiet();
        n++;
        if (n % 3 != 0) return;
        if (Frame != goal.Round()) SetFrame(goal);
        if (IsTopmost != petTop) Order(petTop ? Native.HWND_TOPMOST : Native.HWND_NOTOPMOST);
        if (Native.GetWindow(pet, Native.GW_HWNDNEXT) != Hwnd) Order(pet);
        if (!Native.LeftDown) ClickThrough = !Solid(Native.Cursor(), Frame);
    }

    bool ClickThrough
    {
        get => clickThrough;
        set
        {
            if (value == clickThrough || Hwnd == IntPtr.Zero) return;
            clickThrough = value;
            if (value) Native.AddEx(Hwnd, Native.WS_EX_TRANSPARENT); else Native.DelEx(Hwnd, Native.WS_EX_TRANSPARENT);
        }
    }

    bool Solid(Pt m, Rc f)
    {
        if (pix == null || f.W <= 0 || f.H <= 0) return false;
        double e = 3 * Scale;
        if (m.X < f.L - e || m.X >= f.R + e || m.Y < f.T - e || m.Y >= f.B + e) return false;
        double sx = pw / f.W, sy = ph / f.H;
        foreach (var (dx, dy) in new[] { (0.0, 0.0), (e, 0.0), (-e, 0.0), (0.0, e), (0.0, -e) })
        {
            int px = (int)((m.X + dx - f.L) * sx), py = (int)((m.Y + dy - f.T) * sy);
            if (px >= 0 && py >= 0 && px < pw && py < ph && pix[(py * pw + px) * 4 + 3] > 0.35 * 255) return true;
        }
        return false;
    }

    void Load(string b64)
    {
        try
        {
            var b = new BitmapImage();
            b.BeginInit();
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.StreamSource = new MemoryStream(Convert.FromBase64String(b64));
            b.EndInit();
            b.Freeze();
            var c = new FormatConvertedBitmap(b, PixelFormats.Pbgra32, null, 0);
            int w = c.PixelWidth, h = c.PixelHeight;
            var a = new byte[w * h * 4];
            c.CopyPixels(a, w * 4, 0);
            img.Source = b;
            pix = a;
            pw = w;
            ph = h;
        }
        catch (Exception x) { Log.W("ducks image: " + x.GetType().Name); }
    }

    static bool Num(JsonElement d, string k, out double v)
    {
        v = 0;
        return d.TryGetProperty(k, out var e) && e.ValueKind == JsonValueKind.Number && e.TryGetDouble(out v);
    }
}

sealed partial class Pet
{
    readonly DuckWindow ducks = new();
    int? duckN;

    void DucksStart()
    {
        ducks.Tap = (x, y) => Js($"pet.duckTap({F(x)},{F(y)})");
        ducks.Show();
        ducks.Hide();
    }

    void DucksTick() => ducks.Tick(win.Hwnd, win.IsTopmost, Work || !shown);

    void DucksOff()
    {
        ducks.Off();
        duckN = null;
    }

    void DucksCount(Agents.One? c, List<Agents.One> L)
    {
        int n = c == null ? 0 : L.Count(x => x.Bg && x.On && x.Key != c.Key && Flock(c, x));
        if (n == duckN) return;
        duckN = n;
        if (Debug) Log.W("ducks " + n);
        Js($"pet.ducks({n})");
    }

    static bool Flock(Agents.One c, Agents.One x)
    {
        string a = DirKey(c.Dir), b = DirKey(x.Dir);
        if (a.Length == 0 || b.Length == 0) return x.App == c.App;
        return b == a || b.StartsWith(a + "\\", StringComparison.Ordinal);
    }

    static string DirKey(string s) => s.Trim().Replace('/', '\\').TrimEnd('\\').ToLowerInvariant();
}
