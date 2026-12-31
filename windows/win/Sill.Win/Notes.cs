using System.IO;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Wpf;
using WF = System.Windows.Forms;

namespace Sill;

sealed class Note
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Text { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    public DateTime? At { get; set; }
    public bool Rang { get; set; }
    public int Tint { get; set; }
    public int Side { get; set; }
    public bool? Pin { get; set; } = false;
    public string? Rep { get; set; }
    public bool? Ok { get; set; } = false;
    public double? W { get; set; }
    public double? H { get; set; }
    public DateTime? Due { get; set; }
    public bool? DayOnly { get; set; }
    public DateTime? Born { get; set; }
    public bool Long => Text.Length > 90;
    public bool Stuck => Pin == true;
}

sealed class NoteWindow : ClearWindow
{
    public readonly Note N;
    readonly WebView2CompositionControl web = new();
    public bool Maybe, Inside, Editing, Dragging, Pulling, Ready;
    public Pt DragOff, DownOff;
    public Pt PullC;
    public double PullW, PullH;
    public int Calm;
    public event Action<NoteWindow, JsonElement>? Message;
    double pageScale = 1;
    public double PageScale => pageScale > 0 ? pageScale : 1;
    public void SetPageScale(double v) { if (v > 0) pageScale = v; }

    public async Task RefreshScaleAsync()
    {
        if (web.CoreWebView2 == null) return;
        try
        {
            var s = await web.CoreWebView2.ExecuteScriptAsync("window.devicePixelRatio || 1");
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v > 0) pageScale = v;
        }
        catch (Exception x) { Log.W("note scale read failed: " + x.GetType().Name); }
    }

    public NoteWindow(Note n) : base(0)
    {
        N = n;
        web.DefaultBackgroundColor = System.Drawing.Color.Transparent;
        Content = web;
        DpiChanged += async (_, _) => await RefreshScaleAsync();
        Loaded += async (_, _) =>
        {
            for (int k = 1; k <= 2; k++)
            {
                int kk = k;
                Pet.Later(4000 * k, () =>
                {
                    if (Ready || !IsLoaded) return;
                    Log.W($"note page not ready after {4 * kk}s (webview {(web.CoreWebView2 == null ? "not created" : "created")}), reloading");
                    web.CoreWebView2?.Navigate("https://sill.local/notes.html");
                });
            }
            var c = await Web.Init(web);
            c.WebMessageReceived += (_, e) =>
            {
                try
                {
                    using var d = JsonDocument.Parse(e.WebMessageAsJson);
                    if (d.RootElement.ValueKind == JsonValueKind.Object) Message?.Invoke(this, d.RootElement);
                }
                catch (Exception x) { Log.W("note message: " + x.GetType().Name); }
            };
            c.NavigationCompleted += async (_, e) => { if (e.IsSuccess) await RefreshScaleAsync(); else Log.W("note page failed to load: " + e.WebErrorStatus); };
            c.Navigate("https://sill.local/notes.html");
        };
    }

    public void Js(string code) => web.CoreWebView2?.ExecuteScriptAsync("window.note&&(" + code + ")");

    public void Activatable(bool on)
    {
        if (on)
        {
            Native.DelEx(Hwnd, Native.WS_EX_NOACTIVATE);
            Native.SetForegroundWindow(Hwnd);
            web.Focus();
        }
        else Native.AddEx(Hwnd, Native.WS_EX_NOACTIVATE);
    }

    protected override bool NoActivate => !Editing;
}

sealed class Notes
{
    readonly Pet boss;
    public readonly List<NoteWindow> P = new();
    static readonly string FilePath = Path.Combine(Settings.Dir, "notes.json");
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(5) };
    readonly DispatcherTimer fast = new() { Interval = TimeSpan.FromMilliseconds(16) };
    readonly Dictionary<NoteWindow, (double x0, double x1, double y, double t0, double dur)> anims = new();

    public Notes(Pet b)
    {
        boss = b;
        try
        {
            if (File.Exists(FilePath) && JsonSerializer.Deserialize<List<Note>>(File.ReadAllText(FilePath)) is { } L)
                foreach (var n in L) Put(n);
        }
        catch (Exception x) { Log.W("notes load failed: " + x.GetType().Name); }
        timer.Tick += (_, _) => Tick();
        timer.Start();
        fast.Tick += (_, _) => Fast();
        fast.Start();
    }

    static double Now => System.Diagnostics.Stopwatch.GetTimestamp() / (double)System.Diagnostics.Stopwatch.Frequency;

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Settings.Dir);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(P.Where(p => !p.Maybe).Select(p => p.N).ToList()));
            File.Move(tmp, FilePath, true);
        }
        catch (Exception x) { Log.W("notes save failed: " + x.GetType().Name); }
    }

    static DateTime? End(Note n)
    {
        var a = n.Due ?? n.At;
        if (a == null) return null;
        return n.DayOnly == true ? a.Value.Date.AddHours(18) : a;
    }

    static double Span(Note n)
    {
        var e = End(n);
        return n.Born is { } b && e is { } ee && ee > b ? (ee - b).TotalSeconds : 4 * 3600;
    }

    public static double Hot(Note n)
    {
        if (n.Ok == false || n.Rep != null || End(n) is not { } e) return 0;
        double l = (e - DateTime.Now).TotalSeconds;
        return l <= 0 ? 2 : Math.Max(0, 1 - l / Math.Min(86400, Math.Max(120, Span(n) / 4)));
    }

    static double Near(Note n)
    {
        if (End(n) is not { } e) return 0;
        double l = (e - DateTime.Now).TotalSeconds;
        return 1 - Math.Min(1, Math.Max(0, l / Math.Min(Span(n), 2 * 86400)));
    }

    string Clock(DateTime d)
    {
        var h = d.ToString("H:mm");
        if (d.Date == DateTime.Today) return h;
        if (d.Date == DateTime.Today.AddDays(1)) return boss.Tr("明天") + " " + h;
        return $"{d.Month}.{d.Day} {h}";
    }

    (string big, string? small)? Mark(Note n)
    {
        if (n.At is not { } a || (n.Rang && n.Rep != null)) return null;
        string big, side;
        if (n.Rep is { } r && r.StartsWith("every:"))
        {
            var q = r.Split(':').Skip(1).Select(int.Parse).ToArray();
            bool h = q[0] % 60 == 0;
            big = (h ? q[0] / 60 : q[0]).ToString();
            side = boss.Tr(h ? "小时一次" : "分钟一次") + (q[1] == 9 && q[2] == 23 ? "" : $"\n{q[1]}–{q[2]}" + boss.Tr(" 点"));
        }
        else
        {
            var s = n.Due is { } d ? (n.DayOnly == true ? $"{d.Month}.{d.Day}" : Clock(d)) : n.Rep == null ? Clock(a) : When.Label(n.Rep, a, boss.Tr, boss.LangCode);
            var L = s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            big = L.LastOrDefault() ?? "";
            side = string.Join(" ", L.SkipLast(1));
            if (side.Length > 0 && n.Text.Contains(side)) side = "";
        }
        return (big, side.Length == 0 ? null : side);
    }

    JsonObject View(NoteWindow p)
    {
        var n = p.N;
        var m = Mark(n);
        return new JsonObject
        {
            ["id"] = n.Id, ["text"] = n.Text, ["tint"] = n.Tint, ["hot"] = Hot(n), ["near"] = Near(n), ["stuck"] = n.Stuck, ["long"] = n.Long,
            ["inside"] = p.Inside,
            ["ghost"] = m != null && n.Ok == false, ["w"] = n.W, ["h"] = n.H,
            ["mark"] = m is { } mk ? new JsonObject { ["big"] = mk.big, ["small"] = mk.small } : null,
        };
    }

    void Show(NoteWindow p)
    {
        if (p.Ready) p.Js($"note.set({View(p).ToJsonString()})");
    }

    static void Hear(Note n)
    {
        if (n.Due != null) return;
        if (n.Long) { n.At = null; n.Rep = null; return; }
        var r = When.Rule(n.Text);
        var now = DateTime.Now;
        var was = (n.Rep, n.At);
        n.Rang = false;
        if (When.Begin(n.Text, r, now) != was.At || n.Born == null) n.Born = now;
        n.Rep = r;
        if (r != null && r.StartsWith("every:")) n.At = When.Next(r, now, now);
        else
        {
            n.At = When.Begin(n.Text, r, now);
            if (n.At == null) n.Rep = null;
            else if (r == "work" && n.At.Value.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) n.At = When.Next("work", n.At.Value, now);
        }
        if (n.Rep != was.Rep || n.At != was.At && r?.StartsWith("every:") != true) n.Ok = false;
    }

    NoteWindow Put(Note n)
    {
        var p = new NoteWindow(n);
        p.Message += OnNote;
        P.Add(p);
        p.Show();
        p.SetFrame(new Rc(n.X, n.Y, 10, 10));
        p.Order(Native.HWND_TOPMOST);
        return p;
    }

    Rc Scr(NoteWindow p) => Native.Screen(p.Frame).work;

    public void Add(string t, Pt c, int? tint = null, bool write = false, bool ok = false)
    {
        var n = new Note { Text = When.Boxed(t.Trim()), Tint = tint ?? P.Count % 5, X = c.X, Y = c.Y };
        Hear(n);
        if (ok) n.Ok = true;
        var p = Put(n);
        p.Tag = new Action(() =>
        {
            var f = p.Frame;
            p.SetFrame(new Rc(c.X - f.W / 2, c.Y - f.H / 2, f.W, f.H));
            KeepIn(p);
            PinIn(p);
            Save();
            if (write) Edit(p); else Later(p);
        });
    }

    public bool AddChecklist(When.Due d, Pt c, double Hp)
    {
        if (P.Any(p => !p.Maybe && p.N.Text == d.What)) return false;
        foreach (var q in P.Where(x => x.Maybe).ToList()) DropMaybe(q);
        var area = Native.Screen(new Rc(c.X, c.Y, 1, 1)).work;
        double x = Math.Min(Math.Max(area.L + Hp * 0.75, c.X - Hp * 0.62), area.R - Hp * 0.75);
        double y = Math.Min(Math.Max(area.T + Hp * 0.5, c.Y - Hp * 0.10), area.B - Hp * 0.5);
        var n = new Note
        {
            Text = d.What, Tint = P.Count % 5, X = x, Y = y, At = d.Ring, Due = d.At,
            DayOnly = d.Clock ? false : true, Born = DateTime.Now, Ok = true,
        };
        Hear(n);
        var p = Put(n);
        p.Tag = new Action(() =>
        {
            var f = p.Frame;
            p.SetFrame(new Rc(x - f.W / 2, y - f.H / 2, f.W, f.H));
            KeepIn(p);
            PinIn(p);
            Save();
            Later(p);
        });
        return true;
    }

    void Advance(NoteWindow p)
    {
        var n = p.N;
        var rows = When.Read(n.Text);
        if (n.Due == null || n.Rep != null || rows.Count(x => x.Box) <= 1) return;
        var now = DateTime.Now;
        if (When.NextIn(n.Text, now) is { } x)
        {
            n.Due = x.At;
            n.DayOnly = !x.Clock;
            n.At = When.RingOf(x, now);
            n.Rang = false;
        }
        else if (!rows.Any(x => x.Box && !x.Off))
        {
            n.At = null;
            n.Due = null;
        }
    }

    public void Ask(When.Due d, Pt c, double Hp)
    {
        foreach (var q in P.Where(x => x.Maybe).ToList()) DropMaybe(q);
        var n = new Note { Text = d.What, Tint = 0, At = d.Ring, Born = DateTime.Now, Ok = false };
        if (!d.Soon) { n.Due = d.At; n.DayOnly = !d.Clock; }
        var p = Put(n);
        p.Maybe = true;
        p.Tag = new Action(() =>
        {
            var a = Scr(p);
            var z = p.Frame;
            bool right = c.X + Hp * 0.36 + z.W + 8 < a.R;
            double x = right ? c.X + Hp * 0.36 : c.X - Hp * 0.36 - z.W;
            double y = Math.Min(Math.Max(a.T + 8, c.Y - z.H * 0.7), a.B - z.H - 8);
            p.SetFrame(new Rc(x, y, z.W, z.H));
            PinIn(p);
            Wait(p, 10);
        });
    }

    void Wait(NoteWindow p, double s) => Pet.Later(s * 1000, () =>
    {
        if (!p.Maybe) return;
        if (p.Inside || p.Editing) Wait(p, 3); else DropMaybe(p);
    });

    void DropMaybe(NoteWindow p)
    {
        p.Maybe = false;
        P.Remove(p);
        Fade(p, 0.25, () => p.Close());
    }

    void Fade(NoteWindow p, double s, Action done)
    {
        double t0 = Now;
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        t.Tick += (_, _) =>
        {
            double k = Math.Min(1, (Now - t0) / s);
            p.Opacity = 1 - k;
            if (k >= 1) { t.Stop(); done(); }
        };
        t.Start();
    }

    void PinIn(NoteWindow p)
    {
        var f = p.Frame;
        double s = p.PageScale, t0 = Now;
        p.Opacity = 0;
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        t.Tick += (_, _) =>
        {
            double k = Math.Min(1, (Now - t0) / 0.18);
            double e = 1 - Math.Pow(1 - k, 3);
            p.Opacity = e;
            p.MoveTo(f.L, f.T - 14 * s * (1 - e));
            if (k >= 1) t.Stop();
        };
        t.Start();
    }

    void KeepIn(NoteWindow p)
    {
        if (p.N.Side != 0) { Slide(p, false); return; }
        var a = Scr(p);
        var f = p.Frame;
        double x = Math.Min(Math.Max(a.L, f.L), a.R - f.W), y = Math.Min(Math.Max(a.T, f.T), a.B - f.H);
        p.MoveTo(x, y);
        p.N.X = x;
        p.N.Y = y;
    }

    void OnNote(NoteWindow p, JsonElement d)
    {
        if (Pet.Debug && (d.TryGetProperty("resize", out _) || d.TryGetProperty("pull", out _) || d.TryGetProperty("resized", out _) || d.TryGetProperty("down", out _) || d.TryGetProperty("drag", out _))) Log.W("note msg " + string.Join(",", d.EnumerateObject().Select(o => o.Name)) + " pulling=" + p.Pulling + " left=" + Native.LeftDown);
        var n = p.N;
        if (d.TryGetProperty("ready", out _))
        {
            if (d.TryGetProperty("dpr", out var dp) && dp.TryGetDouble(out var dv) && dv > 0) p.SetPageScale(dv);
            p.Ready = true;
            Show(p);
        }
        if (d.TryGetProperty("size", out var sz))
        {
            double s = p.PageScale, w = sz[0].GetDouble() * s, h = sz[1].GetDouble() * s;
            var f = p.Frame;
            bool first = f.W <= 10;
            p.SetFrame(new Rc(f.L, f.T, w, h));
            if (p.N.Side != 0) Slide(p, p.Inside, instant: true);
            else if (!p.Editing && !first) KeepIn(p);
            if (first && p.Tag is Action a) { p.Tag = null; a(); }
        }
        if (d.TryGetProperty("down", out _))
        {
            var m = Native.Cursor();
            var f = p.Frame;
            p.DownOff = new Pt(m.X - f.L, m.Y - f.T);
        }
        if (d.TryGetProperty("drag", out _) && !n.Stuck)
        {
            p.DragOff = p.DownOff;
            p.Dragging = true;
            p.Calm++;
            n.Side = 0;
            anims.Remove(p);
        }
        if (d.TryGetProperty("pop", out _)) Pop(p);
        if (d.TryGetProperty("pin", out var pin)) Stick(p, pin.GetBoolean());
        if (d.TryGetProperty("tick", out _)) TickMark(p);
        if (d.TryGetProperty("keep", out _)) { n.Ok = true; Show(p); }
        if (d.TryGetProperty("check", out var ck)) Check(p, ck.GetInt32());
        if (d.TryGetProperty("edit", out _)) Edit(p);
        if (d.TryGetProperty("text", out var tx))
        {
            n.Text = tx.GetString() ?? "";
            Hear(n);
            Show(p);
        }
        if (d.TryGetProperty("done", out var dn)) Finish(p, dn.GetString() ?? "");
        if (d.TryGetProperty("menu", out _)) Menu(p);
        if (d.TryGetProperty("pull", out var pl) && pl.ValueKind == JsonValueKind.Array && Native.LeftDown)
        {
            p.Pulling = true;
            p.Calm++;
            p.PullC = Native.Cursor();
            p.PullW = pl[0].GetDouble();
            p.PullH = pl[1].GetDouble();
        }
        if (d.TryGetProperty("resize", out var rz))
        {
            if (!Native.LeftDown) { p.Js("note.endPull()"); return; }
            if (!p.Pulling)
            {
                p.Pulling = true;
                p.Calm++;
                p.PullC = Native.Cursor();
                p.PullW = rz[0].GetDouble();
                p.PullH = rz[1].GetDouble();
                n.W = p.PullW;
                n.H = p.PullH;
                Show(p);
            }
        }
        if (d.TryGetProperty("resized", out _) && !(p.Pulling && Native.LeftDown))
        {
            p.Pulling = false;
            Save();
        }
    }

    void Edit(NoteWindow p)
    {
        p.N.Side = 0;
        anims.Remove(p);
        KeepIn(p);
        p.Editing = true;
        p.Activatable(true);
        p.Js("note.edit()");
    }

    void Finish(NoteWindow p, string t)
    {
        var n = p.N;
        p.Editing = false;
        p.Activatable(false);
        var old = n.Text;
        var r0 = n.Rep;
        n.Text = t.Trim();
        if (n.Text.Length == 0) { Pop(p); return; }
        n.Text = When.Boxed(n.Text, old);
        var v = n.At;
        Hear(n);
        if (r0 == n.Rep && v != null && n.Rep?.StartsWith("every:") == true) n.At = v;
        if (p.Maybe) { p.Maybe = false; n.Ok = true; }
        Show(p);
        Save();
        if (!p.Inside) Later(p);
    }

    void Stick(NoteWindow p, bool on)
    {
        var n = p.N;
        n.Pin = on;
        n.Side = 0;
        if (on && p.Maybe) { p.Maybe = false; n.Ok = true; }
        KeepIn(p);
        Save();
        Show(p);
    }

    void Check(NoteWindow p, int line)
    {
        var n = p.N;
        var L = n.Text.Split('\n');
        var r = When.Read(n.Text).FirstOrDefault(x => x.I == line);
        if (r == null || !r.Box) return;
        L[line] = "- [" + (r.Off ? " " : "x") + "] " + r.S;
        n.Text = string.Join("\n", L);
        Advance(p);
        Show(p);
        Save();
        var R = When.Read(n.Text);
        if (R.Where(x => x.Box).All(x => x.Off) && n.Rep == null && (!R.Any(x => !x.Box) || n.At == null || n.Rang))
            Pet.Later(900, () =>
            {
                var R2 = When.Read(p.N.Text);
                if (P.Contains(p) && R2.Any(x => x.Box) && R2.Where(x => x.Box).All(x => x.Off)) Pop(p);
            });
    }

    void TickMark(NoteWindow p)
    {
        var n = p.N;
        if (n.Ok == false)
        {
            n.Ok = true;
            if (p.Maybe) { p.Maybe = false; Save(); Later(p); }
            Show(p);
            return;
        }
        if (n.Due != null) { n.Due = null; n.At = null; Show(p); Save(); return; }
        n.Rep = n.Rep switch { null => "day", "day" => "work", "work" => "week", _ => null };
        if (n.Rep == null) n.At = null;
        if (n.Rep == "work" && n.At is { } a && a.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) n.At = When.Next("work", a, DateTime.Now);
        Show(p);
        Save();
    }

    void Menu(NoteWindow p)
    {
        var m = new WF.ContextMenuStrip();
        void Item(string t, Action a) { var k = new WF.ToolStripMenuItem(boss.Tr(t)); k.Click += (_, _) => a(); m.Items.Add(k); }
        Item("复制", () => Clip.Set(new System.Windows.DataObject(System.Windows.DataFormats.UnicodeText, p.N.Text)));
        Item("大小合适就好", () => { p.N.W = null; p.N.H = null; Show(p); Save(); });
        Item("换个颜色", () => { p.N.Tint = (p.N.Tint + 1) % 5; Show(p); Save(); });
        Item("改字", () => Edit(p));
        var c = Native.Cursor();
        m.Show(new System.Drawing.Point((int)c.X, (int)c.Y));
        Pet.WatchMenu(m);
    }

    public void Pop(NoteWindow p)
    {
        P.Remove(p);
        anims.Remove(p);
        Save();
        Fade(p, 0.1, () => p.Close());
    }

    public static Rc VisiblePart(Rc frame, Rc work)
    {
        double l = Math.Max(frame.L, work.L), t = Math.Max(frame.T, work.T);
        return new Rc(l, t, Math.Max(0, Math.Min(frame.R, work.R) - l), Math.Max(0, Math.Min(frame.B, work.B) - t));
    }

    bool IsInside(NoteWindow p) => p.Pulling || p.Dragging ||
        VisiblePart(p.Frame, Scr(p)) is var r && r.W > 0 && r.H > 0 && r.Contains(Native.Cursor());

    void SetInside(NoteWindow p, bool on)
    {
        if (p.Inside == on) return;
        p.Inside = on;
        p.Js($"note.hover({(on ? "true" : "false")})");
        if (on)
        {
            p.Calm++;
            Slide(p, true);
            return;
        }
        Pet.Later(350, () =>
        {
            if (p.Inside || p.Dragging || p.Pulling || p.Editing || !P.Contains(p)) return;
            if (p.N.Side != 0) Slide(p, false); else Later(p);
        });
    }

    void DropAt(NoteWindow p)
    {
        var a = Scr(p);
        var f = p.Frame;
        double s = p.Scale;
        if (f.R >= a.R - 14 * s || f.L <= a.L + 14 * s) Tuck(p);
        else { p.N.Side = 0; KeepIn(p); }
        Save();
    }

    void Later(NoteWindow p)
    {
        if (p.N.Stuck || p.Maybe) return;
        int calm = p.Calm;
        Pet.Later(3500, () =>
        {
            if (!P.Contains(p) || p.Calm != calm || p.N.Stuck || p.Inside || p.Dragging || p.Pulling || p.Editing || p.N.Side != 0) return;
            Tuck(p);
            Save();
        });
    }

    void Tuck(NoteWindow p)
    {
        var a = Scr(p);
        var f = p.Frame;
        double s = p.Scale;
        p.N.Side = f.MidX > a.MidX ? 1 : -1;
        var O = P.Where(q => q != p && q.N.Side == p.N.Side).Select(q => (q.N.Y, q.N.Y + q.Frame.H)).ToList();
        bool Free(double y) => y >= a.T && y + f.H <= a.B && !O.Any(o => y < o.Item2 - 6 * s && y + f.H > o.Item1 + 6 * s);
        double y0 = Math.Min(Math.Max(a.T, f.T), a.B - f.H), y = y0;
        for (double d = 0; d < a.H; d += 8 * s)
        {
            if (Free(y0 + d)) { y = y0 + d; break; }
            if (Free(y0 - d)) { y = y0 - d; break; }
        }
        p.N.Y = y;
        Slide(p, false);
    }

    public Func<bool>? Lone;

    public void PeekAll()
    {
        foreach (var p in P.Where(x => x.N.Side != 0).ToList())
        {
            Slide(p, true);
            Pet.Later(4000, () => { if (P.Contains(p) && !p.Inside && p.N.Side != 0) Slide(p, false); });
        }
    }

    public void Resettle()
    {
        foreach (var p in P.Where(x => x.N.Side != 0 && !x.Inside).ToList()) Slide(p, false);
    }

    public DateTime? HotWhen()
    {
        var n = P.Select(p => p.N).Where(x => Hot(x) > 0.02).OrderByDescending(Hot).FirstOrDefault();
        return n == null ? null : n.Due ?? n.At;
    }

    double Peek(NoteWindow p)
    {
        if (Lone?.Invoke() == true) return -4 * p.PageScale;
        double s = p.PageScale, w = p.Frame.W / s, hot = Hot(p.N);
        return s * (hot >= 2 ? Math.Min(w, Math.Max(70, w * 0.62)) : 22 + Math.Max(0, Math.Min(w * 0.5, 90) - 22) * hot);
    }

    void Slide(NoteWindow p, bool show, bool instant = false)
    {
        if (p.N.Side == 0) return;
        var a = Scr(p);
        var f = p.Frame;
        double x = p.N.Side > 0 ? (show ? a.R - f.W : a.R - Peek(p)) : (show ? a.L : a.L - f.W + Peek(p));
        if (instant) { p.MoveTo(x, p.N.Y); anims.Remove(p); return; }
        anims[p] = (f.L, x, p.N.Y, Now, 0.22);
    }

    void Fast()
    {
        foreach (var p in P.ToList())
        {
            if (p.Pulling && !Native.LeftDown) { p.Pulling = false; p.Js("note.endPull()"); Save(); }
            else if (p.Pulling)
            {
                var c = Native.Cursor();
                double s = p.PageScale;
                double w = Math.Round(Math.Min(900, Math.Max(96, p.PullW + (c.X - p.PullC.X) / s)));
                double h = Math.Round(Math.Max(46, p.PullH + (c.Y - p.PullC.Y) / s));
                if (w != p.N.W || h != p.N.H) { p.N.W = w; p.N.H = h; Show(p); }
            }
            bool on = IsInside(p);
            if (on != p.Inside) SetInside(p, on);
        }
        foreach (var p in P.Where(x => x.Dragging).ToList())
        {
            bool up = !Native.LeftDown;
            var m = Native.Cursor();
            if (!up) p.MoveTo(m.X - p.DragOff.X, m.Y - p.DragOff.Y);
            if (up)
            {
                p.Dragging = false;
                var f = p.Frame;
                p.N.X = f.L;
                p.N.Y = f.T;
                DropAt(p);
            }
        }
        foreach (var (p, a) in anims.ToList())
        {
            double k = Math.Min(1, (Now - a.t0) / a.dur), e = 1 - Math.Pow(1 - k, 3) * (1 - 0.1 * Math.Sin(k * Math.PI));
            p.MoveTo(a.x0 + (a.x1 - a.x0) * e, a.y);
            if (k >= 1) anims.Remove(p);
        }
    }

    void Shake(NoteWindow p)
    {
        if (p.N.Side != 0) return;
        var o = p.Frame;
        for (int k = 0; k < 10; k++)
        {
            int kk = k;
            Pet.Later(kk * 50, () => p.MoveTo(o.L + (kk == 9 ? 0 : kk % 2 == 0 ? 4 : -4) * p.Scale, o.T));
        }
    }

    void Tick()
    {
        foreach (var p in P) _ = p.RefreshScaleAsync();
        var now = DateTime.Now;
        foreach (var p in P.ToList())
        {
            if (Mark(p.N) != null && !p.Editing) Show(p);
            if (p.N.Side != 0 && !p.Inside && !p.Dragging && !p.Pulling && !anims.ContainsKey(p))
            {
                var a = Scr(p);
                var f = p.Frame;
                double x = p.N.Side > 0 ? a.R - Peek(p) : a.L - f.W + Peek(p);
                if (Math.Abs(f.L - x) > 3) Slide(p, false);
            }
        }
        foreach (var p in P.ToList())
        {
            var n = p.N;
            if (n.At is not { } a || n.Ok == false || n.Rang || a > now || p.Editing) continue;
            if (Pet.Debug) Log.W($"ring {n.Id[..8]} at={a:HH:mm:ss}");
            bool every = n.Rep?.StartsWith("every:") == true;
            bool away = Native.IdleSeconds() > 300;
            if (When.Next(n.Rep, a, now) is { } b)
            {
                n.At = b;
                if (!every && When.Read(n.Text).Any(x => x.Box)) n.Text = n.Text.Replace("- [x] ", "- [ ] ");
            }
            else
            {
                n.Rang = true;
                Advance(p);
            }
            var R = When.Read(n.Text);
            var first = R.FirstOrDefault(x => When.Parse(x.S) != null || When.Rule(x.S) != null)?.S ?? R.FirstOrDefault(x => !x.Off)?.S ?? "";
            var say = When.Bare(Plain(first));
            if (say.Length > 18) say = say[..18];
            if ((now - a).TotalSeconds < (every ? 600 : 7200) && !(every && away))
            {
                if (n.Side != 0)
                {
                    Slide(p, true);
                    Pet.Later(8000, () => { if (!p.Inside && P.Contains(p)) Slide(p, false); });
                }
                boss.Tell(say);
                Shake(p);
            }
            Show(p);
            Save();
        }
    }

    static string Plain(string s) => Regex.Replace(Regex.Replace(s, "\\*{1,3}(?=\\S)(.+?)(?<=\\S)\\*{1,3}", "$1"), "^#{1,3} +", "");

    public double Soonest()
    {
        var now = DateTime.Now;
        var L = P.Where(p => p.N.Ok != false && !p.N.Rang && p.N.At > now).Select(p => (p.N.At!.Value - now).TotalMinutes).ToList();
        return L.Count == 0 ? 9999 : L.Min();
    }
}
