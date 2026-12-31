using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows.Threading;

namespace Sill;

record struct Spot(long Id, Rc R, int Side, Rc Vis)
{
    public IntPtr Hwnd => (IntPtr)Id;
}

sealed partial class Pet
{
    public static readonly string[] LOOKS = { "原样", "黑白漫画", "老赛璐璐", "原画稿", "PC-98", "Game Boy", "孔版", "默片", "N64" };
    public static readonly string[] FRAMES = { "不抽", "一拍一", "一拍二", "一拍三", "一拍四" };
    public static readonly string[] HEADS = { "狐狸", "熊", "奶牛", "三花" };
    public static readonly string[] VOICES = { "清脆", "少年", "慵懒", "低沉" };

    readonly PetWindow win = new();
    readonly HandWindow hand = new();
    readonly Settings ud = Settings.Load();
    readonly DispatcherTimer timer = new(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(1000.0 / 60) };

    bool drag, falling, shown = true, woke, playing, asleep;
    Pt off;
    double vy, fallFrom, duckAt, steadyAt, settle = 0.5, lastSeen, benched, newAt, playCap = 360, soonAt, hotTill;
    double rx = 0.74, ry = 0.62;
    Spot? seat, want, moving;
    int wantN, calm, ticks;
    long? old;
    (long id, int side)? pin;
    long newId = -1, rawLast = -1;
    readonly List<double> flips = new();
    Pt lastM;
    bool? forceNap;
    double alive = Now, gazeAt = Now, gazeT;
    int meet = -1;
    double meetAt;
    bool hitBusy;
    int scaledDpi;

    static double Now => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
    static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
    static string Q(string s) => JsonSerializer.Serialize(s);

    double H { get { var v = ud.Num("size") ?? 0; return v > 0 ? Math.Min(v, 250) : 215; } }
    double S => win.Scale;
    double Hp => H * S;
    double G => Hp * 0.063;
    bool PerchOn => !ud.Has("perch") || ud.Bool("perch");
    Rc Area => Native.Screen(win.Frame).work;
    double GroundTop => Area.B + 11 * S - Hp;

    double Alpha
    {
        get => win.Opacity;
        set { if (win.Opacity != value) win.Opacity = value; }
    }

    static Pet? me;
    public static string T(string t) => me?.Tr(t) ?? t;
    Radio? radio;
    DispatcherTimer? fmSoon;

    public void Start()
    {
        me = this;
        radio = new Radio(this, ud);
        agents = new Agents();
        win.Message += OnMessage;
        win.MenuRequested += () => ShowMenu(false);
        win.Show();
        hand.Show();
        Alpha = 0;
        var (_, s, sc) = Native.Screen(win.Frame);
        double h = H * sc, w = h * 1.24;
        double x = ud.Num("x") is { } sx ? sx : s.R - w - 260 * sc;
        win.SetFrame(new Rc(Math.Min(Math.Max(x, s.L), s.R - w), s.B + 11 * sc - h, w, h));
        hand.SetFrame(win.Frame);
        DucksStart();
        Surface();
        Tray();
        SlipsStart();
        Later(2500, () => { if (SlipsOn) _ = DeckUp(); });
        notes = new Notes(this);
        WorkStart();
        timer.Tick += (_, _) => Tick();
        timer.Start();
        if (ud.Bool("nod")) NodOn();
        Later(4000, () =>
        {
            if (!woke) { woke = true; Alpha = 1; }
        });
        Later(8000, () => { if (radio?.On != true) _ = ClearCacheAsync(); });
    }

    public void Js(string s) => win.Js(s);
    public Task<string> EvalJs(string code) => win.Eval(code);

    public async Task ClearCacheAsync()
    {
        try
        {
            int n = await Web.ClearCacheAsync();
            if (Debug) Log.W("cache clear pages=" + n);
        }
        catch (Exception x) { Log.W("cache clear: " + x.GetType().Name); }
    }

    Pt HeadC
    {
        get
        {
            var f = win.Frame;
            return seat?.Side switch
            {
                1 => new Pt(f.L + Hp * 0.36, f.MidY),
                -1 => new Pt(f.R - Hp * 0.36, f.MidY),
                0 => new Pt(f.MidX, f.B - Hp * 0.3),
                _ => new Pt(f.MidX, f.B - Hp * 0.45),
            };
        }
    }

    void SetF(Rc r)
    {
        if (win.Frame != r.Round())
        {
            win.SetFrame(r);
            hand.SetFrame(r);
        }
    }

    void Upright()
    {
        var f = win.Frame;
        double w = Hp * 1.24;
        if (Math.Abs(f.W - w) > 1 || Math.Abs(f.H - Hp) > 1) SetF(new Rc(f.MidX - w / 2, f.MidY - Hp / 2, w, Hp));
    }

    Spot? Raw(bool any = false)
    {
        if (!(PerchOn || any)) return null;
        var app = WinList.ForegroundPid();
        if (app == 0) return null;
        var all = WinList.Normal();
        var W = all.Where(w => w.Pid == app && w.Rect.W >= 300 * S && w.Rect.H >= 160 * S).ToList();
        if (W.Count == 0) return null;
        var p = W[0];
        if ((long)p.Hwnd != rawLast)
        {
            var o = W.FirstOrDefault(w => (long)w.Hwnd == rawLast);
            if (o.Hwnd != IntPtr.Zero && (p.Rect.W * p.Rect.H < o.Rect.W * o.Rect.H * 0.7 || Wraps(p.Rect, o.Rect) || Temp(p.Hwnd, o.Hwnd))) p = o;
        }
        rawLast = (long)p.Hwnd;
        var r = p.Rect;
        var (mon, vis, _) = Native.Screen(r);
        if (r.W >= mon.W - 2 && r.H >= vis.H - 2) return null;
        return new Spot((long)p.Hwnd, r, 9, vis);
    }

    readonly Dictionary<IntPtr, bool> tmpC = new();

    bool Temp(IntPtr p, IntPtr o)
    {
        if (tmpC.TryGetValue(p, out var k)) return k;
        if (tmpC.Count > 64) tmpC.Clear();
        const int CAPTION = 0x00C00000, MINBOX = 0x00020000, TOOL = 0x80, DLGFRAME = 0x1;
        int sp = Native.GetStyle(p), so = Native.GetStyle(o), xp = Native.GetEx(p);
        k = (so & CAPTION) == CAPTION && (sp & CAPTION) != CAPTION
            || (so & MINBOX) != 0 && (sp & MINBOX) == 0
            || (xp & (TOOL | DLGFRAME)) != 0
            || Native.GetWindow(p, 4) != IntPtr.Zero && Native.GetWindow(o, 4) == IntPtr.Zero;
        tmpC[p] = k;
        return k;
    }

    static bool Wraps(Rc b, Rc a) =>
        b.Contains(a) && Math.Abs((a.L - b.L) - (b.R - a.R)) < 3 && Math.Abs((a.T - b.T) - (b.B - a.B)) < 3;

    static double Room(Spot n, int side) =>
        side == 0 ? n.R.T - n.Vis.T : side == 1 ? n.Vis.R - n.R.R : n.R.L - n.Vis.L;

    Spot? Front()
    {
        if (Raw() is not { } n) return null;
        if (pin is { } p)
        {
            if (p.id == n.Id && Room(n, p.side) >= Hp * (p.side == 0 ? 0.5 : 0.45)) return n with { Side = p.side };
            if (p.id != n.Id) pin = null;
        }
        if (Room(n, 0) >= Hp * 0.52) return n with { Side = 0 };
        int s = Room(n, 1) >= Room(n, -1) ? 1 : -1;
        if (Room(n, s) >= Hp * 0.45) return n with { Side = s };
        return null;
    }

    Rc Place(Spot n)
    {
        double w = Hp * 1.24;
        double k = Hp * 0.62;
        if (n.Side == 0)
        {
            double cx = n.R.L + w / 2 + (n.R.W - w) * rx;
            cx = n.R.W >= 2 * k ? Math.Min(Math.Max(cx, n.R.L + k), n.R.R - k) : n.R.L + n.R.W / 2;
            return new Rc(cx - w / 2, n.R.T + G - 2 * S - Hp, w, Hp);
        }
        double lo = Math.Max(n.R.T + k, n.Vis.T + w / 2), hi = Math.Min(n.R.B - k, n.Vis.B - w / 2);
        double c0 = n.R.B - n.R.H * ry;
        double cy = lo <= hi ? Math.Min(Math.Max(c0, lo), hi) : Math.Min(Math.Max(n.R.T + n.R.H / 2, n.Vis.T + w / 2), n.Vis.B - w / 2);
        double y = cy - w / 2;
        return new Rc(n.Side == 1 ? n.R.R - G + 2 * S : n.R.L - Hp + G - 2 * S, y, Hp, w);
    }

    void Tuck(long id)
    {
        var t = (IntPtr)id;
        if (win.IsTopmost) win.Order(Native.HWND_NOTOPMOST);
        if (Native.GetWindow(t, Native.GW_HWNDNEXT) != win.Hwnd) win.Order(t);
        var prev = Native.GetWindow(t, Native.GW_HWNDPREV);
        if (prev != hand.Hwnd)
        {
            if (hand.IsTopmost) hand.Order(Native.HWND_NOTOPMOST);
            bool top = prev == IntPtr.Zero || (Native.GetEx(prev) & Native.WS_EX_TOPMOST) != 0;
            hand.Order(top ? Native.HWND_TOP : prev);
        }
        if (!hand.IsVisible) hand.Show();
    }

    void Surface()
    {
        hand.Hide();
        win.Order(Native.HWND_TOPMOST);
    }

    void Go(Spot n)
    {
        double now = Now;
        if ((seat ?? moving)?.Id != n.Id)
        {
            flips.RemoveAll(t => now - t >= 14);
            flips.Add(now);
        }
        settle = seat?.Id == n.Id ? 0.25 : flips.Count >= 4 ? 2.6 : flips.Count == 3 ? 1.4 : 0.55;
        moving = n;
        steadyAt = now;
        if (seat is { } o)
        {
            old = o.Id;
            prevWas = prev;
            if (o.Id != n.Id && WinList.Alive((IntPtr)o.Id)) prev = o;
        }
        seat = null;
    }

    const double MOVE = 0;
    Spot? prev, prevWas;
    bool hang;
    bool Rush => hang || obR != null || deckOpen && deckClosing == 0;

    bool Back()
    {
        if (!PerchOn || prev is not { } p || p.Id == seat?.Id || !WinList.Alive((IntPtr)p.Id)) { prev = null; return false; }
        prev = null;
        var w = WinList.Normal().FirstOrDefault(x => (long)x.Hwnd == p.Id);
        if (w.Hwnd == IntPtr.Zero) return false;
        var (mon, vis, _) = Native.Screen(w.Rect);
        if (w.Rect.W >= mon.W - 2 && w.Rect.H >= vis.H - 2) return false;
        var n0 = new Spot(p.Id, w.Rect, 9, vis);
        Spot n;
        if (Room(n0, 0) >= Hp * 0.52) n = n0 with { Side = 0 };
        else
        {
            int sd = Room(n0, 1) >= Room(n0, -1) ? 1 : -1;
            if (Room(n0, sd) < Hp * 0.45) return false;
            n = n0 with { Side = sd };
        }
        seat = n;
        moving = null;
        old = null;
        duckAt = 0;
        want = null;
        wantN = 0;
        newId = -1;
        rawLast = n.Id;
        Alpha = 0;
        SetF(Place(n));
        Tuck(n.Id);
        Js($"pet.poofIn({n.Side})");
        lastSeen = Now;
        Show();
        return true;
    }

    double poofAt = -9;
    bool Poofing => Now - poofAt < 0.42;
    bool clearAbove;

    bool Covered()
    {
        var me = win.Frame;
        var mine = (uint)Environment.ProcessId;
        for (var h = Native.GetWindow(win.Hwnd, Native.GW_HWNDPREV); h != IntPtr.Zero; h = Native.GetWindow(h, Native.GW_HWNDPREV))
        {
            if (seat is { } s && h == (IntPtr)s.Id) continue;
            if (!Native.IsWindowVisible(h) || Native.IsIconic(h) || Native.Pid(h) == mine || Native.Cloaked(h)) continue;
            if (Native.Frame(h) is { } f && f.Overlap(me) > 0) return true;
        }
        return false;
    }

    void PoofOut()
    {
        if (Alpha != 1 || Poofing) return;
        if (!shown)
        {
            Alpha = 0;
            hand.Clear();
            return;
        }
        if (Covered())
        {
            Alpha = 0;
            hand.Clear();
            Later(450, () => { if (seat is { } s && !WinList.Alive((IntPtr)s.Id)) Back(); });
            return;
        }
        poofAt = Now;
        Js("pet.poof()");
        Later(85, () => hand.Clear());
        Later(400, () =>
        {
            if (Alpha == 1) Alpha = 0;
            Js("pet.unpoof()");
            if (seat is { } s && !WinList.Alive((IntPtr)s.Id)) Back();
        });
    }

    void WaitTick()
    {
        double now = Now;
        if (moving is not { } m || ticks % 6 != 0 || Poofing) return;
        if (old is { } o && Alpha == 1 && !WinList.Alive((IntPtr)o))
        {
            PoofOut();
            return;
        }
        if (Front() is not { } f)
        {
            if (now - steadyAt > settle)
            {
                moving = null;
                old = null;
                duckAt = 0;
                Alpha = 0;
                Surface();
                Upright();
                win.MoveTo(win.Frame.L, GroundTop);
                hand.SetFrame(win.Frame);
                Js("pet.ground()");
                Show();
            }
            return;
        }
        if (old is { } ow && f.Id == ow && Alpha == 1 && duckAt == 0)
        {
            seat = f;
            moving = null;
            old = null;
            prev = prevWas;
            SetF(Place(f));
            Tuck(f.Id);
            return;
        }
        if (f.Id != m.Id) { Go(f); return; }
        if (f.R != m.R || f.Side != m.Side)
        {
            moving = f;
            steadyAt = now;
            return;
        }
        if (now - steadyAt > settle)
        {
            if (Alpha == 0) Arrive();
            else if (duckAt == 0)
            {
                duckAt = now;
                Js("pet.duck()");
            }
            else if (now - duckAt > 0.4) Arrive();
        }
    }

    void Show() => Later(140, () => Alpha = 1);

    void Arrive()
    {
        if (moving is not { } n) return;
        moving = null;
        duckAt = 0;
        if (Front() is { } f) n = f;
        seat = n;
        old = null;
        Alpha = 0;
        SetF(Place(n));
        Tuck(n.Id);
        double now = Now;
        Js($"pet.perch(true,{n.Side},{(now - lastSeen > 1200 ? "true" : "false")})");
        lastSeen = now;
        Show();
    }

    void Leave()
    {
        seat = null;
        moving = null;
        old = null;
        Surface();
        Alpha = 1;
        Upright();
        falling = true;
        vy = 3;
        fallFrom = win.Frame.T;
        Js("pet.hop()");
    }

    Spot? Stay(Spot s, Spot? f)
    {
        var c = HeadC;
        var face = new Rc(c.X - Hp * 0.26, c.Y - Hp * 0.26, Hp * 0.52, Hp * 0.52);
        foreach (var w in WinList.Normal())
        {
            if ((long)w.Hwnd == s.Id)
            {
                var n = s with { R = w.Rect };
                if (Room(n, n.Side) < Hp * 0.45) return null;
                if (f is { } ff && ff.Id != s.Id)
                {
                    double dx = Math.Max(Math.Max(ff.R.L - c.X, 0), c.X - ff.R.R);
                    double dy = Math.Max(Math.Max(ff.R.T - c.Y, 0), c.Y - ff.R.B);
                    if (Math.Sqrt(dx * dx + dy * dy) > 460 * S) return null;
                }
                return n;
            }
            if (w.Rect.Overlap(face) > face.W * face.H * 0.12) return null;
        }
        return null;
    }

    void PerchTick(bool held = false)
    {
        var f = Front();
        double now = Now;
        if (seat == null || f == null || f?.Id == seat?.Id || f?.Id != newId)
        {
            newId = f?.Id ?? -1;
            newAt = now;
        }
        double wait = Rush ? 0 : MOVE;
        if (seat is { } s0 && f is { } f0 && f0.Id != s0.Id && !held && now - newAt > wait)
        {
            newId = -1;
            Go(f0);
            return;
        }
        if (seat is { } s1 && f?.Id != s1.Id && Stay(s1, Raw()) is { } n1)
        {
            seat = n1;
            SetF(Place(n1));
            if (!held) Tuck(n1.Id);
            want = null;
            wantN = 0;
            return;
        }
        if (seat is { } s2)
        {
            if (f is { } n2 && n2.Id == s2.Id && n2.Side == s2.Side)
            {
                seat = n2;
                SetF(Place(n2));
                if (!held) Tuck(n2.Id);
                want = null;
                wantN = 0;
                return;
            }
            if (f is { } nf && nf.Id != s2.Id && WinList.Alive((IntPtr)s2.Id) && now - newAt <= wait) return;
            wantN++;
            if (wantN > (held ? 12 : 2))
            {
                wantN = 0;
                if (f is { } n3) Go(n3); else Leave();
            }
            return;
        }
        if (Now < benched) return;
        if (calm > 0) { calm--; return; }
        if (f is { } n)
        {
            if (want?.Id == n.Id && want?.R == n.R) wantN++;
            else { want = n; wantN = 0; }
            if (wantN > 4)
            {
                wantN = 0;
                Go(n);
            }
        }
    }

    void Tick()
    {
        if (win.Hwnd == IntPtr.Zero) return;
        ticks++;
        DucksTick();
        if (obR != null) ObTick();
        if (dragging != null) { GhostTick(); return; }
        DeckTick();
        KnowTick();
        if (Work || rising)
        {
            if (ticks % 30 == 15) Cmds();
            if (Native.LeftDown || ticks % (Now < hotTill ? 3 : 12) == 0)
            {
                var o = chipOn;
                ChipTick();
                if (chipOn != o) hotTill = Now + 1.2;
            }
            return;
        }
        if (ticks % 30 == 15) Cmds();
        var m = Native.Cursor();
        var f = win.Frame;
        if (drag)
        {
            win.MoveTo(m.X - off.X, m.Y - off.Y);
            hand.SetFrame(win.Frame);
            ShakeTick();
            if (!Native.LeftDown) Drop();
            return;
        }
        if (falling)
        {
            vy -= 0.9;
            double y = f.T - vy * S;
            if (y >= GroundTop)
            {
                y = GroundTop;
                falling = false;
                Js($"pet.landed({F((y - fallFrom) / win.PageScale)})");
                ud.Set("x", f.L);
            }
            win.MoveTo(f.L, y);
            hand.SetFrame(win.Frame);
            return;
        }
        if (moving != null)
        {
            WaitTick();
            return;
        }
        if (seat != null && ticks % 60 == 0) lastSeen = Now;
        if (seat is { } st && ticks % 2 == 0 && Alpha == 1 && !Poofing && !WinList.Alive((IntPtr)st.Id)) PoofOut();
        else if (seat != null && ticks % 15 == 0 && !Poofing) clearAbove = Alpha == 1 && !Covered();
        if (Poofing) return;
        bool held = seat != null && Native.LeftDown;
        bool fast = held || Now < hotTill;
        if (held || ticks % (fast ? 3 : 12) == 0)
        {
            var was = win.Frame;
            var ws = seat?.Id;
            PerchTick(held);
            if (win.Frame != was || seat?.Id != ws || wantN > 0) hotTill = Now + 1.2;
        }
        if (ticks % 3 == 0) HitTick(m);
        if (ticks % 8 == 0 && m != lastM)
        {
            lastM = m;
            var c = HeadC;
            Js($"pet.look({F((m.X - c.X) / win.PageScale / 520)},{F((c.Y - m.Y) / win.PageScale / 420)})");
        }
    }

    async void HitTick(Pt m)
    {
        var f = win.Frame;
        if (!f.Contains(m)) { win.ClickThrough = true; return; }
        if (Native.LeftDown) { if (!win.ClickThrough) return; }
        if (hitBusy) return;
        hitBusy = true;
        try
        {
            var q = new Pt((m.X - f.L) / win.PageScale, (m.Y - f.T) / win.PageScale);
            var hit = await win.Hit(q.X, q.Y);
            if (hit is bool h && !drag) win.ClickThrough = !h && !slipRects.Any(r => r.Contains(q));
        }
        finally { hitBusy = false; }
    }

    void Drop()
    {
        drag = false;
        moving = null;
        seat = null;
        old = null;
        bool dz = shook;
        shook = false;
        if (dz) shakeCool = Now + 3;
        if (!dz && Raw() is { } n)
        {
            var f = win.Frame;
            var c = new Pt(f.MidX, f.B - Hp * 0.4);
            double w = Hp * 1.24;
            var L = new (int side, double d)[]
            {
                (0, c.X > n.R.L - 70 * S && c.X < n.R.R + 70 * S ? Math.Abs(n.R.T - c.Y - 25 * S) : 9999 * S),
                (1, c.Y > n.R.T && c.Y < n.R.B ? Math.Abs(c.X - n.R.R) : 9999 * S),
                (-1, c.Y > n.R.T && c.Y < n.R.B ? Math.Abs(c.X - n.R.L) : 9999 * S),
            };
            var b = L.MinBy(x => x.d);
            if (b.d < 200 * S && Room(n, b.side) >= Hp * 0.45)
            {
                benched = 0;
                pin = (n.Id, b.side);
                if (b.side == 0) rx = Math.Min(1, Math.Max(0, (f.L - n.R.L) / Math.Max(1, n.R.W - w)));
                else ry = Math.Min(0.95, Math.Max(0.05, (n.R.B - c.Y) / n.R.H));
                Go(n with { Side = b.side });
                return;
            }
        }
        benched = Now + 7200;
        falling = true;
        vy = 0;
        fallFrom = win.Frame.T;
    }

    internal static readonly bool Debug = Environment.GetEnvironmentVariable("SILL_DEBUG") == "1";
    static readonly string CmdPath = Environment.GetEnvironmentVariable("SILL_CMD") is { Length: > 0 } p
        ? p : Path.Combine(Path.GetTempPath(), "sill.cmd");

    async void DebugCmds()
    {
        if (!Debug || !File.Exists(CmdPath)) return;
        string[] L;
        try { L = File.ReadAllLines(CmdPath); File.Delete(CmdPath); } catch { return; }
        foreach (var l in L.Where(x => x.Trim().Length > 0))
        {
            if (l == "dpi") Log.W("dpi " + win.DpiProbe + " hwnd=" + Native.GetDpiForWindow(win.Hwnd));
            else if (l.StartsWith("js ")) Log.W("eval " + await win.Eval(l[3..]));
            else if (l.StartsWith("deck ")) Log.W("deck-eval " + (deck == null ? "null" : await deck.Eval(l[5..])));
            else if (l == "probeslip" && slipRects.Count > 0)
            {
                var r = slipRects[0];
                var q = new Pt(r.L + r.W * 0.86, r.T + r.H * 0.78);
                var hit = await win.Hit(q.X, q.Y);
                var old = new Pt(q.X * win.PageScale / S, q.Y * win.PageScale / S);
                Log.W($"probeslip q={q.X:F1},{q.Y:F1} scale={win.PageScale:F3} hit={hit} inSlip=true oldQ={old.X:F1},{old.Y:F1} oldInSlip={slipRects.Any(x => x.Contains(old))}");
            }
            else if (l == "unfold") Unfold();
            else if (l == "fold") Fold();
            else Run(l);
        }
    }

    void Cmds()
    {
        DebugCmds();
        int dpi = (int)Native.GetDpiForWindow(win.Hwnd);
        if (dpi != scaledDpi)
        {
            scaledDpi = dpi;
            _ = win.RefreshScaleAsync();
        }
        if (ticks % 120 == 15)
        {
            _ = win.RefreshScaleAsync();
            _ = deck?.RefreshScaleAsync();
        }
        ClearWindow.Hush(Native.FullScreenBusy());
        Revive();
        Expire();
        MeetTick();
        double idle = Native.IdleSeconds();
        {
            double n = Now, dt = Math.Min(5, n - gazeAt);
            gazeAt = n;
            if (idle > 300 || radio?.On == true) gazeT = 0; else gazeT += dt;
            if (gazeT > 3000 && !asleep && !drag)
            {
                gazeT = 0;
                Js("pet.poke()");
            }
        }
        double nap = ud.Num("nap") ?? 600;
        if (radio?.On == true && idle > 10800) FmGo("off");
        Soon();
        MatesTick();
        if (!asleep) Js($"pet.idle({F(Math.Floor(idle * 10) / 10)})");
        bool z = forceNap ?? (idle > (playing ? Math.Max(nap, playCap) : nap) && meet < 0 && !drag && !falling && moving == null && radio?.On != true);
        if (z != asleep)
        {
            asleep = z;
            Js($"pet.sleep({(z ? "true" : "false")})");
        }
    }

    void Soon()
    {
        double n = Now;
        if (n - soonAt <= 20) return;
        soonAt = n;
        Js($"pet.soon({F(Math.Floor((notes?.Soonest() ?? 9999) * 10) / 10)},{(mateOn ? "true" : "false")})");
    }

    void Revive()
    {
        double now = Now;
        if (!shown || Alpha < 0.5 || ClearWindow.Hushed) { alive = now; return; }
        if (now - alive > 12)
        {
            Log.W("page went quiet, reloading");
            alive = now;
            asleep = false;
            win.Reload();
        }
    }

    Notes? notes;

    public void Tell(string t)
    {
        var line = Tr("到点啦") + (Lang == "en" ? ", " : Lang == "ja" ? "、" : "，") + t;
        if (asleep)
        {
            asleep = false;
            Js("pet.sleep(false)");
        }
        DueKnock(line);
    }

    void Hello(string t)
    {
        if (asleep)
        {
            asleep = false;
            Js("pet.sleep(false)");
        }
        Js($"pet.say({Q(t)})");
        meetAt = Now;
    }

    void MeetTick()
    {
        if (drag || falling || moving != null) return;
        double t = Now - meetAt;
        switch (meet)
        {
            case 0:
                if (t > 2) { meet = 1; Hello("嗨，我是 Sill。"); }
                break;
            case 1:
                if (t > 4) { meet = 2; Hello("你复制的，我替你记着。"); }
                break;
            case 2:
                if (t > 3.5) { Hello("都只待在这台电脑里。"); ud.Set("met", true); meet = -1; }
                break;
            default:
                if (lessons.Count > 0 && t > 5 && !deckOpen)
                {
                    var l = lessons[0];
                    Learned(l.k);
                    Hello(l.t);
                }
                break;
        }
    }

    void OnMessage(JsonElement d)
    {
        foreach (var p in d.EnumerateObject())
            if (p.Name is not ("alive" or "slipRects" or "png" or "tip" or "hands" or "w" or "eye" or "p" or "move" or "radio" or "obub" or "ducks"))
                Log.W("msg " + p.Name + (p.Name == "log" ? " " + p.Value.ToString().Split(' ')[0] : ""));

        if (d.TryGetProperty("play", out var pl) && pl.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            playing = pl.GetBoolean();
            playCap = d.TryGetProperty("cap", out var cp) && cp.TryGetDouble(out var cv) && cv > 0 ? cv : 360;
        }
        if (d.TryGetProperty("move", out var mv) && mv.TryGetDouble(out var dx))
        {
            var f = win.Frame;
            double x = f.L + dx * win.PageScale;
            var a = Area;
            if (x < a.L - 40 * S || x > a.R - f.W + 40 * S) Js("pet.wall()");
            else
            {
                win.MoveTo(x, f.T);
                hand.SetFrame(win.Frame);
                ud.Set("x", x);
            }
        }
        if (d.TryGetProperty("hands", out var hs) && hs.ValueKind == JsonValueKind.String) hand.SetImage(hs.GetString()!);
        if (d.TryGetProperty("ducks", out var dk0)) ducks.Set(dk0, win.Frame, win.PageScale);
        if (d.TryGetProperty("slipRects", out var sr) && sr.ValueKind == JsonValueKind.Array)
            slipRects = sr.EnumerateArray().Where(x => x.GetArrayLength() == 5)
                .Select(x => new Rc(x[1].GetDouble(), x[2].GetDouble(), x[3].GetDouble(), x[4].GetDouble())).ToList();
        if (Debug && d.TryGetProperty("slipRects", out var sr2)) Log.W("slipRects " + sr2.GetRawText());
        if (d.TryGetProperty("ready", out _)) { hang = false; DucksOff(); OnReady(); }
        if (d.TryGetProperty("hang", out var hg) && hg.ValueKind is JsonValueKind.True or JsonValueKind.False) hang = hg.GetBoolean();
        if (d.TryGetProperty("rolled", out var rl) && rl.TryGetInt64(out var rn)) Offer(rn);
        if (d.TryGetProperty("deal", out var dl) && dl.TryGetInt32(out var dk))
        {
            if (dk == 0) { if (deckOpen && deckClosing == 0) Fold(); }
            else Unfold();
        }
        if (d.TryGetProperty("ready", out _)) ShowSlips(false);
        if (d.TryGetProperty("vol", out var vl) && vl.TryGetDouble(out var vv)) radio?.SetVolume((float)vv, echo: false);
        if (d.TryGetProperty("fm", out var fm) && fm.ValueKind == JsonValueKind.String) FmGo(fm.GetString() ?? "spin");
        if (d.TryGetProperty("radio", out var rj)) radio?.OnEvent(rj);
        if (d.TryGetProperty("nod", out var nk) && nk.ValueKind == JsonValueKind.String &&
            d.TryGetProperty("id", out var ni) && ni.TryGetInt32(out var nid))
            NodTap(nk.GetString() ?? "", nid);
        if (d.TryGetProperty("nodMark", out var nm) && nm.TryGetInt32(out var nmi)) NodMarkTap(nmi);
        if (d.TryGetProperty("tip", out var tp) && tp.ValueKind == JsonValueKind.String) OnTip(d);
        if (d.TryGetProperty("on", out _)) SwapIn();
        if (d.TryGetProperty("obub", out var obv)) ObSet(obv);
        if (d.TryGetProperty("log", out var lg) && lg.ValueKind == JsonValueKind.String && (lg.GetString() ?? "").StartsWith("ack", StringComparison.Ordinal)) NodAck();
        if (d.TryGetProperty("alive", out _)) alive = Now;
        if (d.TryGetProperty("ducked", out _) && duckAt > 0) Arrive();
        if (d.TryGetProperty("drag", out _))
        {
            duckAt = 0;
            seat = null;
            moving = null;
            old = null;
            Surface();
            Upright();
            var m = Native.Cursor();
            var f = win.Frame;
            off = new Pt(m.X - f.L, m.Y - f.T);
            drag = true;
            shake.Reset(f.L / S);
            shook = false;
        }
        if (d.TryGetProperty("drop", out _) && drag) Drop();
    }

    void OnReady()
    {
        if (!ud.Bool("met") && meet < 0)
        {
            meet = 0;
            meetAt = Now;
        }
        radio?.OnReady();
        Js($"pet.lang('{Lang}')");
        if (ud.Str("voice") is { } v && VOICES.Contains(v)) Js($"pet.voice('{v}')");
        Js($"pet.mute({(ud.Bool("mute") ? "true" : "false")})");
        foreach (var k in new[] { "look", "frames", "head" })
            if (ud.Str(k) is { } s) Run((k == "look" ? "style " : k + " ") + s);
        if (seat is { } st) Js($"pet.perch(true,{st.Side},false)");
        if (!woke)
        {
            woke = true;
            if (PerchOn && seat == null && Front() is { } n)
            {
                moving = n;
                Arrive();
            }
            else Show();
        }
        if (ud.Str("carry") is { } acc && ACC.Contains(acc)) Js($"pet.carry('{acc}',true)");
        Js($"pet.awake({(shown ? "true" : "false")})");
        mateOn = false;
        mateKind = "";
        MatesTick();
        NodReady();
        NodUiTestMaybe();
        if (Work && nub == null)
        {
            ud.Set("work", false);
            Later(1500, () => SetWork(true));
        }
    }

    void Run(string l)
    {
        var p = l.Split(' ', 2);
        var k = p[0];
        var a = p.Length > 1 ? p[1] : "";
        switch (k)
        {
            case "say": Js($"pet.say({Q(a)})"); break;
            case "act": Js($"pet.act({Q(a)})"); break;
            case "wear": Js($"pet.wear({Q(a)})"); break;
            case "mute":
                ud.Set("mute", a != "0");
                Js($"pet.mute({(a != "0" ? "true" : "false")})");
                radio?.ApplyVolume();
                break;
            case "fm":
                if (a == "hello0") ud.Remove("fmHello");
                else if (a == "poke") Js("pet.poke()");
                else FmGo(a.Length == 0 ? "spin" : a);
                break;
            case "style":
                if (LOOKS.Contains(a)) { ud.Set("look", a); Js($"pet.style({Q(a)})"); }
                break;
            case "frames":
                if (FRAMES.Contains(a)) { ud.Set("frames", a); Js($"pet.frames({Q(a)})"); }
                break;
            case "head":
                if (HEADS.Contains(a) || IsRolled(a))
                {
                    if (choose != null)
                    {
                        choose = null;
                        Fold();
                    }
                    ud.Set("head", a);
                    Js($"pet.head({Q(a)})");
                }
                break;
            case "roll": Js("pet.roll()"); break;
            case "ducks": Js($"pet.ducks({(int.TryParse(a, out var dn) ? dn : -1)})"); break;
            case "quack": Js($"pet.duckQuack({(a != "0" ? "true" : "false")})"); break;
            case "voice":
                if (VOICES.Contains(a)) { ud.Set("voice", a); Js($"pet.voice('{a}',true)"); }
                break;
            case "knock" when Work:
                {
                    var v = a.Split(' ', 2);
                    ChipShout(int.TryParse(v[0], out _) ? (v.Length > 1 ? v[1] : "") : a);
                }
                break;
            case "knock":
                {
                    var v = a.Split(' ', 2);
                    bool lv = int.TryParse(v[0], out var lvn);
                    var tx = !lv ? a : v.Length > 1 ? v[1] : "有情况！";
                    Js(a == "off" ? "pet.knock(null)" : $"pet.knock({Q(tx.Length == 0 ? "有情况！" : tx)},{Math.Max(1, Math.Min(3, lv ? lvn : 1))})");
                }
                break;
            case "work": SetWork(a != "0"); break;
            case "chip": ChipTap(); break;
            case "know": KnowDump(); break;
            case "lang":
                if (a is "zh" or "en" or "ja") { ud.Set("lang", a); Js($"pet.lang('{Lang}')"); }
                break;
            case "cache": _ = ClearCacheAsync(); break;
            case "mate": DoMate(a.Length == 0 ? "auto" : a); break;
            case "agents": Log.W("agents " + (agents?.Dump() ?? "none")); break;
            case "ocdb": Log.W("ocdb " + string.Join(",", Sqlite.Rows(System.IO.Path.Combine(Agents.HomeDir, ".local", "share", "opencode", "opencode.db"), "select count(*), max(time_updated) from session", 2).Select(r => r[0] + "/" + r[1]))); break;
            case "note":
                {
                    var A = Area;
                    notes?.Add(a.Replace("⏎", "\n"), new Pt(A.R - 160 * S, A.T + (130 + (notes.P.Count % 6) * 90) * S), tint: 2, ok: true);
                }
                break;
            case "due":
                if (When.DueOf(a.Replace("⏎", "\n")) is { } dd) notes?.Ask(dd, HeadC, Hp);
                break;
        }
    }

    void FmGo(string a)
    {
        if (radio == null) return;
        if (string.IsNullOrEmpty(a)) a = "spin";
        if (fmSoon != null)
        {
            fmSoon.Stop();
            fmSoon = null;
            if (a is "off" or "on") return;
        }
        if (a != "off" && !radio.On && !ud.Bool("fmHello"))
        {
            ud.Set("fmHello", true);
            if (asleep) forceNap = null;
            Js($"pet.hello({Q("你听，这是世界某个角落，此刻的声音。")},8600)");
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(7800) };
            t.Tick += (_, _) =>
            {
                t.Stop();
                if (fmSoon == t) fmSoon = null;
                radio?.Go(a);
            };
            fmSoon = t;
            t.Start();
            return;
        }
        radio.Go(a);
    }

    static readonly Dictionary<string, Dictionary<string, string>> Words = LoadWords();

    static Dictionary<string, Dictionary<string, string>> LoadWords()
    {
        try
        {
            var p = Path.Combine(AppContext.BaseDirectory, "web", "words.json");
            return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(File.ReadAllText(p)) ?? new();
        }
        catch { return new(); }
    }

    public static readonly Dictionary<string, string> LANGS = new() { ["中文"] = "zh", ["English"] = "en", ["日本語"] = "ja" };

    string Lang
    {
        get
        {
            var l = ud.Str("lang");
            if (l is "zh" or "en" or "ja") return l;
            var c = CultureInfo.CurrentUICulture.Name;
            return c.StartsWith("ja") ? "ja" : c.StartsWith("zh") ? "zh" : "en";
        }
    }

    string PetName
    {
        get { var n = (ud.Str("name") ?? "").Trim(); return n.Length == 0 ? "Sill" : n; }
    }

    public string LangCode => Lang;
    public static string CurrentLang => me?.LangCode ?? "zh";

    public string Tr(string t)
    {
        if (t == "脑袋") return "Your " + PetName;
        var p = t.Split("  ", 2);
        var w = Words.TryGetValue(Lang, out var L) && L.TryGetValue(p[0], out var x) ? x : p[0];
        return w + (p.Length > 1 ? "  " + p[1] : "");
    }
}
