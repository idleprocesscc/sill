using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Wpf;

namespace Sill;

sealed class TipPic
{
    public readonly BitmapSource Img;
    public readonly double W, Ht, Top, Cx, Wide, Eye, Full;
    public readonly bool Flat;
    static string File0 => Path.Combine(Settings.Dir, "tip.png");

    TipPic(BitmapSource img, double w, double ht, double top, double cx, double wide, double eye, double full, bool flat)
    {
        Img = img; W = w; Ht = ht; Top = top; Cx = cx; Wide = wide; Eye = eye; Full = full; Flat = flat;
    }

    public static TipPic? Make(byte[] png, double w, double eye, bool flat)
    {
        try
        {
            var dec = new PngBitmapDecoder(new MemoryStream(png), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            BitmapSource f = dec.Frames[0];
            if (f.Format != PixelFormats.Bgra32) f = new FormatConvertedBitmap(f, PixelFormats.Bgra32, null, 0);
            int W = f.PixelWidth, H = f.PixelHeight;
            if (W <= 20 || w <= 20) return null;
            double k = W / w;
            var px = new byte[W * H * 4];
            f.CopyPixels(px, W * 4, 0);
            int t = -1, l = W, g = 0;
            for (int y = 0; y < H; y++)
            {
                int hit = 0;
                for (int i = 0; i < W; i++)
                {
                    if (px[(y * W + i) * 4 + 3] <= 120) continue;
                    hit++;
                    if (t >= 0 && y < t + (int)(H * 0.22)) { l = Math.Min(l, i); g = Math.Max(g, i); }
                }
                if (t < 0 && hit > 2) t = y;
            }
            if (t < 0 || g <= l) return null;
            f.Freeze();
            double ht = H / k, top = t / k;
            double e = Math.Max(20, Math.Min(ht * 0.5, eye - top));
            double full = flat ? ht * 0.937 + 2 - top : e + ht * 0.097 + 2;
            return new TipPic(f, W / k, ht, top, (l + g) / 2.0 / k, (g - l) / k, e, full, flat);
        }
        catch (Exception x) { Log.W("tip: " + x.GetType().Name); return null; }
    }

    public void Save(byte[] png, Settings ud)
    {
        try
        {
            Directory.CreateDirectory(Settings.Dir);
            File.WriteAllBytes(File0, png);
            ud.Set("tip", string.Join(",", new[] { W, Eye + Top, Flat ? 1 : 0 }.Select(v => v.ToString(CultureInfo.InvariantCulture))));
        }
        catch (Exception x) { Log.W("tip save: " + x.GetType().Name); }
    }

    public static TipPic? Load(Settings ud)
    {
        try
        {
            if (!File.Exists(File0) || ud.Str("tip") is not { } s) return null;
            var a = s.Split(',').Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray();
            return a.Length == 3 ? Make(File.ReadAllBytes(File0), a[0], a[1], a[2] == 1) : null;
        }
        catch { return null; }
    }
}

sealed class NubWindow : ClearWindow
{
    public const double IN = 16;
    readonly Canvas root = new() { Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)) };
    readonly Canvas turn = new();
    readonly Image img = new() { Stretch = Stretch.Fill };
    public int Side;
    public bool Lone, Over;
    public double Lift, Goal, Turn;
    public readonly List<double> Wob = new();
    public Action? Tap, Menu;
    public Action<double>? Slide;
    public Action<IDataObject>? Dropped;
    Point? down;
    bool moved;

    public NubWindow() : base(0)
    {
        turn.Children.Add(img);
        root.Children.Add(turn);
        Content = root;
        AllowDrop = true;
        root.MouseEnter += (_, _) => Over = true;
        root.MouseLeave += (_, _) => Over = false;
        root.MouseLeftButtonDown += (_, e) =>
        {
            down = Native.Cursor() is var c ? new Point(c.X, c.Y) : null;
            moved = false;
            root.CaptureMouse();
            e.Handled = true;
        };
        root.MouseMove += (_, _) =>
        {
            if (down is not { } d || !root.IsMouseCaptured) return;
            var m = Native.Cursor();
            double k = Side == 0 ? m.X - d.X : m.Y - d.Y;
            if (Math.Abs(k) > 4) moved = true;
            if (moved) Slide?.Invoke(k);
        };
        root.MouseLeftButtonUp += (_, e) =>
        {
            root.ReleaseMouseCapture();
            if (down != null && !moved) Tap?.Invoke();
            down = null;
            e.Handled = true;
        };
        root.MouseRightButtonUp += (_, e) => { Menu?.Invoke(); e.Handled = true; };
        DragEnter += (_, e) => { Over = true; e.Effects = DragDropEffects.Copy; e.Handled = true; };
        DragOver += (_, e) => { e.Effects = DragDropEffects.Copy; e.Handled = true; };
        DragLeave += (_, _) => Over = false;
        Drop += (_, e) => { Over = false; Dropped?.Invoke(e.Data); e.Handled = true; };
    }

    public bool Dragging => down != null && moved;

    public void Paint(TipPic p, double kc, double wd, double hd)
    {
        if (!ReferenceEquals(img.Source, p.Img)) img.Source = p.Img;
        img.Width = p.W * kc;
        img.Height = p.Ht * kc;
        double left = wd / 2 - p.Cx * kc, top = 8 - p.Top * kc;
        Canvas.SetLeft(img, left);
        Canvas.SetTop(img, top);
        turn.RenderTransform = new RotateTransform(Turn * 180 / Math.PI, wd / 2, 8 + p.Wide * kc * 0.7);
        root.Width = wd;
        root.Height = hd;
        root.Clip = Lone ? null : new RectangleGeometry(new Rect(0, 0, wd, Math.Max(0, hd - (IN - 2))));
        root.LayoutTransform = Side > 0 ? new RotateTransform(90) : Side < 0 ? new RotateTransform(-90) : Transform.Identity;
    }
}

sealed class ChipWindow : ClearWindow
{
    readonly WebView2CompositionControl web = new();
    public bool Ready;
    public Size Css;
    public Action? Sized;
    string last = "";

    public ChipWindow() : base(Native.WS_EX_TRANSPARENT)
    {
        web.DefaultBackgroundColor = System.Drawing.Color.Transparent;
        Content = web;
        IsHitTestVisible = false;
        Loaded += async (_, _) =>
        {
            var c = await Web.Init(web);
            c.WebMessageReceived += (_, e) =>
            {
                try
                {
                    using var d = JsonDocument.Parse(e.WebMessageAsJson);
                    var r = d.RootElement;
                    if (r.TryGetProperty("ready", out JsonElement _)) { Ready = true; last = ""; Sized?.Invoke(); }
                    if (r.TryGetProperty("size", out JsonElement z)) { Css = new Size(z[0].GetDouble(), z[1].GetDouble()); Sized?.Invoke(); }
                }
                catch { }
            };
            c.Navigate("https://sill.local/chip.html");
        };
    }

    public void Set(string text, double red, int side)
    {
        if (!Ready) return;
        var k = $"{text}|{red}|{side}";
        if (k == last) return;
        last = k;
        web.CoreWebView2?.ExecuteScriptAsync($"window.chip&&chip.set({{text:{JsonSerializer.Serialize(text)},red:{(red > 0 ? 1 : 0)},side:{side}}})");
    }
}

sealed partial class Pet
{
    bool Work => ud.Bool("work");
    double ChipX { get => ud.Num("chipX") ?? 0.8; set => ud.Set("chipX", value); }
    double ChipY { get => ud.Num("chipYt") ?? 0.38; set => ud.Set("chipYt", value); }
    TipPic? tipPic;
    bool tipLoaded, rising, sinking, chipLone;
    NubWindow? nub;
    ChipWindow? tag;
    int? sinkSide;
    Rc? chipOn;
    string chipShout = "";
    double chipShoutTill, nubNew, chipWas;
    Action? tipWait;
    int tipWaitN;
    Spot? nubOn;
    DispatcherTimer? nubClock;
    const int HOTKEY = 0x5111;

    TipPic? Tip
    {
        get
        {
            if (!tipLoaded) { tipLoaded = true; tipPic = TipPic.Load(ud); }
            return tipPic;
        }
    }

    double Kc => win.PageScale / S;
    double Small => Math.Max(11, H * 0.07);

    void DoWork() => SetWork(!Work);

    void WorkStart()
    {
        if (!Native.RegisterHotKey(win.Hwnd, HOTKEY, 0x0002 | 0x0001 | 0x4000, 0x4B)) Log.W("hotkey Ctrl+Alt+K taken");
        win.Msg += m => { if (m == Native.WM_HOTKEY) DoWork(); };
        if (notes != null) notes.Lone = () => Work && chipLone;
    }

    void OnTip(JsonElement d)
    {
        try
        {
            var b = Convert.FromBase64String(d.GetProperty("tip").GetString() ?? "");
            double w = d.TryGetProperty("w", out var wv) ? wv.GetDouble() : 0, eye = d.TryGetProperty("eye", out var ev) ? ev.GetDouble() : 0;
            bool flat = d.TryGetProperty("p", out var pv) && pv.TryGetInt32(out var pi) && pi == 1;
            if (TipPic.Make(b, w, eye, flat) is { } t)
            {
                tipPic = t;
                tipLoaded = true;
                t.Save(b, ud);
            }
        }
        catch (Exception x) { Log.W("tip message: " + x.GetType().Name); }
        if (tipWait is { } a) { tipWait = null; a(); }
    }

    void SetWork(bool on)
    {
        if (deckOpen) Fold();
        if (on && radio?.On == true) FmGo("off");
        tipWait = null;
        int n = ++tipWaitN;
        if (on && (rising || sinking)) return;
        if (on && (!Work || nub == null || Tip == null))
        {
            tipWait = () => { if (n == tipWaitN) HideAway(); };
            Js("pet.tip()");
            Later(1200, () => { if (n == tipWaitN && tipWait is { } a) { tipWait = null; a(); } });
            return;
        }
        if (on) { HideAway(); return; }
        if (!Work || rising || sinking) return;
        tag?.Hide();
        rising = true;
        if (nub != null && Tip is { } p)
        {
            nub.Goal = p.Full * Kc;
            NubRun();
        }
        Later(750, ComeBack);
    }

    void EnsureNub()
    {
        if (nub != null) return;
        nub = new NubWindow();
        nub.Tap = ChipTap;
        nub.Menu = () => ShowMenu(false);
        nub.Slide = k =>
        {
            if (chipOn is not { } r) return;
            double v = Math.Min(0.94, Math.Max(0.06, chipWas + k / Math.Max(200 * S, nub.Side == 0 ? r.W : r.H)));
            if (nub.Side == 0) ChipX = v; else ChipY = v;
            ChipTick(true);
        };
        nub.Dropped = d =>
        {
            if (Clip.From(d, out _) is { } s) Hold(s);
        };
        nub.PreviewMouseLeftButtonDown += (_, _) => chipWas = nub.Side == 0 ? ChipX : ChipY;
        tag = new ChipWindow();
        tag.Sized = () => ChipTick(true);
        tag.Show();
        tag.Hide();
    }

    void HideAway()
    {
        if (Tip is not { } p)
        {
            ud.Set("work", false);
            return;
        }
        ud.Set("work", true);
        EnsureNub();
        var s = seat;
        var f = win.Frame;
        var g = Raw(true);
        seat = null;
        moving = null;
        old = null;
        want = null;
        falling = false;
        drag = false;
        sinking = true;
        void Out()
        {
            Alpha = 0;
            win.ClickThrough = true;
            hand.Clear();
            hand.Hide();
            Js("pet.awake(false)");
            shown = false;
        }
        double ps = win.PageScale;
        if (s is { } st && g is { } gg && gg.Id == st.Id)
        {
            if (st.Side == 0) ChipX = Math.Min(0.97, Math.Max(0.03, (f.MidX - p.W * ps / 2 + p.Cx * ps - gg.R.L) / gg.R.W));
            else ChipY = Math.Min(0.97, Math.Max(0.03, (f.MidY - st.Side * (p.W * ps / 2 - p.Cx * ps) - gg.R.T) / gg.R.H));
            nub!.Side = st.Side;
            nub.Lift = p.Full * Kc;
            sinkSide = st.Side;
            ChipTick(true);
            Later(60, Out);
            Sunk(750);
        }
        else
        {
            nub!.Lift = 0;
            int n = 0;
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000.0 / 24) };
            t.Tick += (_, _) =>
            {
                if (!Work) { t.Stop(); return; }
                n++;
                win.MoveTo(f.L, f.T - (n < 3 ? n * 4 * S : 8 * S - (n - 2) * Hp * 0.13));
                hand.SetFrame(win.Frame);
                if (n > 10)
                {
                    t.Stop();
                    Out();
                    Sunk(150);
                }
            };
            t.Start();
        }
    }

    void Sunk(double ms) => Later(ms, () =>
    {
        if (!sinking) return;
        sinking = false;
        sinkSide = null;
        ChipTick(true);
    });

    void ComeBack()
    {
        var c = nub?.Frame ?? default;
        int sd = nub?.Side ?? 0;
        double w = Hp * 1.24;
        ud.Set("work", false);
        chipLone = false;
        notes?.Resettle();
        win.ClickThrough = false;
        Alpha = 1;
        calm = 0;
        shown = true;
        alive = Now;
        Js("pet.awake(true)");
        double dx = Tip is { } p ? (p.W / 2 - p.Cx) * win.PageScale : 0;
        if (Front() is { } n && n.Side == sd)
        {
            Alpha = 0;
            if (sd == 0) rx = Math.Min(1, Math.Max(0, (c.MidX + dx - w / 2 - n.R.L) / Math.Max(1, n.R.W - w)));
            else ry = Math.Min(1, Math.Max(0, (n.R.B - c.MidY - sd * dx) / Math.Max(1, n.R.H)));
            seat = n;
            SetF(Place(n));
            Tuck(n.Id);
            lastSeen = Now;
            Js($"pet.perch(true,{sd},false,true)");
            Later(600, SwapIn);
        }
        else
        {
            Upright();
            Surface();
            var a = Area;
            SetF(new Rc(Math.Min(Math.Max(c.MidX - w / 2, a.L), a.R - w), Math.Max(a.T, Math.Min(c.MidY - Hp * 0.4, a.B - Hp)), w, Hp));
            nub?.Hide();
            rising = false;
            Leave();
        }
    }

    void SwapIn()
    {
        if (!rising || Work) return;
        rising = false;
        Alpha = 1;
        Later(35, () =>
        {
            if (!Work)
            {
                nub?.Hide();
                tag?.Hide();
            }
        });
    }

    void ChipTap()
    {
        if (Debug) Log.W($"chip tap slips={slips.Count} lone={chipLone}");
        if (slips.Count == 0 || chipLone) notes?.PeekAll();
        if (slips.Count == 0 || nub == null) return;
        var c = nub.Frame;
        double w = Hp * 1.24;
        SetF(new Rc(c.MidX - w / 2, c.MidY - Hp * 0.55, w, Hp));
        Unfold();
    }

    (string, double) ChipSay()
    {
        if (Now < chipShoutTill) return (chipShout, 1);
        if (notes?.HotWhen() is { } d) return (d.ToString(d.Date == DateTime.Today ? "H:mm" : "M.d", CultureInfo.InvariantCulture), 1);
        return (slips.Count == 0 ? "·" : slips.Count.ToString(CultureInfo.InvariantCulture), 0);
    }

    void ChipShout(string t)
    {
        chipShout = t.Length > 12 ? t[..12] : t;
        chipShoutTill = Now + 20;
        ChipTick(true);
        if (nub != null)
        {
            nub.Wob.Clear();
            nub.Wob.AddRange(new[] { 0.10, -0.09, 0.07, -0.05, 0.02, 0 });
            NubRun();
        }
    }

    double TipGoal(double r) => Tip is not { } p || nub == null ? 0 : rising ? p.Full * Kc : r > 0 ? Small * 1.5 : Small;

    Spot? Settle(Spot? f)
    {
        if (f?.Id == nubOn?.Id)
        {
            nubOn = f;
            nubNew = 0;
            return f;
        }
        if (nubNew == 0) nubNew = Now;
        if (Now - nubNew < 0.7 && !sinking && nubOn is { } o && WinList.Alive((IntPtr)o.Id) && Native.Frame((IntPtr)o.Id) is { } b)
            return o with { R = b };
        nubOn = f;
        nubNew = 0;
        return f;
    }

    void ChipTick(bool now = false)
    {
        if (!Work || rising || nub == null || tag == null || Tip == null) return;
        var (t, r0) = ChipSay();
        double r = sinking ? 0 : r0;
        double s = (Small + 3) * S;
        long? under = null;
        int side = -1;
        Rc home;
        if (Settle(Raw(true)) is { } n && (Room(n, 0) >= s || Room(n, 1) >= s || Room(n, -1) >= s))
        {
            side = sinkSide ?? (Room(n, 0) >= s ? 0 : Room(n, 1) >= Room(n, -1) ? 1 : -1);
            home = n.R;
            under = n.Id;
            nub.Goal = sinking ? 0 : Math.Min(Math.Max(Small, Room(n, side) / S - 2), TipGoal(r));
        }
        else
        {
            home = Area;
            nub.Goal = sinking ? 0 : TipGoal(r);
        }
        bool lone = under == null;
        if (lone != chipLone)
        {
            chipLone = lone;
            notes?.Resettle();
        }
        chipOn = home;
        nub.Side = side;
        nub.Lone = lone;
        if (nub.Goal != nub.Lift) NubRun();
        TipPlace();
        var L = new List<ClearWindow> { nub };
        if (r > 0)
        {
            int k = side == 0 ? (Native.Screen(home).work is var a && a.R - home.R >= home.L - a.L ? 1 : -1) : side;
            tag.Set(t, r, k);
            if (tag.Css.Width > 0)
            {
                double ts = tag.Css.Width * win.PageScale, th = tag.Css.Height * win.PageScale, IN = 14 * S;
                double bottom = side == 0 ? home.T + 44 * S : nub.Frame.B + 20 * S;
                double x = lone ? home.R - ts + IN : k > 0 ? home.R - IN : home.L - ts + IN;
                tag.SetFrame(new Rc(x, bottom - th, ts, th));
                if (!tag.IsVisible) tag.Show();
                L.Add(tag);
            }
        }
        else if (tag.IsVisible) tag.Hide();
        if (under is { } id)
        {
            var host = (IntPtr)id;
            foreach (var x in L)
            {
                if (x.IsTopmost) x.Order(Native.HWND_NOTOPMOST);
                var h = Native.GetWindow(host, Native.GW_HWNDNEXT);
                bool there = h == x.Hwnd || Native.GetWindow(h, Native.GW_HWNDNEXT) == x.Hwnd;
                if (!there) x.Order(host);
            }
        }
        else
            foreach (var x in L)
                if (!x.IsTopmost) x.Order(Native.HWND_TOPMOST);
    }

    void TipPlace()
    {
        if (nub == null || Tip is not { } p || chipOn is not { } r) return;
        double kc = Kc, wd = p.Wide * kc + 24, hd = (nub.Lone ? 0 : NubWindow.IN) + nub.Lift + 8;
        double zw = wd * S, zh = hd * S, q = nub.Lone ? 0 : NubWindow.IN * S, m = 8 * S;
        Rc fr;
        if (nub.Side == 0 && !nub.Lone)
        {
            double x = Math.Min(Math.Max(r.L + m, r.L + r.W * ChipX - zw / 2), Math.Max(r.L + m, r.R - zw - m));
            fr = new Rc(x, r.T + q - zh, zw, zh);
        }
        else
        {
            double x = nub.Lone ? r.R - zh : nub.Side > 0 ? r.R - q : r.L - zh + q;
            fr = new Rc(x, r.T + r.H * ChipY - zw / 2, zh, zw);
        }
        nub.Paint(p, kc, wd, hd);
        if (nub.Frame != fr.Round()) nub.SetFrame(fr);
        if (!nub.IsVisible) nub.Show();
    }

    void NubRun()
    {
        if (nubClock != null || nub == null) return;
        nubClock = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000.0 / 12) };
        nubClock.Tick += (_, _) =>
        {
            if (nub == null || !(Work || rising))
            {
                nubClock?.Stop();
                nubClock = null;
                return;
            }
            nub.Lift += (nub.Goal - nub.Lift) * (sinking || rising ? 0.42 : 0.55);
            if (sinking) nub.Lift -= 2;
            nub.Lift = Math.Max(0, nub.Lift);
            if (Math.Abs(nub.Goal - nub.Lift) < 0.7) nub.Lift = nub.Goal;
            if (nub.Wob.Count > 0) { nub.Turn = nub.Wob[0]; nub.Wob.RemoveAt(0); }
            TipPlace();
            if (nub.Lift == nub.Goal && nub.Wob.Count == 0)
            {
                nubClock?.Stop();
                nubClock = null;
            }
        };
        nubClock.Start();
    }
}
