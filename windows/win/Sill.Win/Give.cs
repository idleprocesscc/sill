using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace Sill;

sealed partial class Pet
{
    ClearWindow? ghost;
    List<Slip>? dragging;

    void Carry(int id) => CarryMany(new[] { id });

    void CarryMany(IReadOnlyList<int> ids)
    {
        var L = new List<Slip>();
        foreach (var id in ids)
        {
            var s = slips.FirstOrDefault(x => x.Id == id);
            if (s != null) L.Add(s);
        }
        if (L.Count == 0) return;
        dragging = L;
        Fold();
        Js($"pet.slipOut({L[0].Id})");
        ghost ??= new ClearWindow(Native.WS_EX_TRANSPARENT);
        ghost.Content = Ghost(L);
        ghost.Show();
        ghost.Order(Native.HWND_TOPMOST);
        GhostTick();
    }

    static UIElement Ghost(IReadOnlyList<Slip> L)
    {
        var ink = new SolidColorBrush(Color.FromRgb(0x4a, 0x2a, 0x22));
        var paper = new SolidColorBrush(Color.FromRgb(0xff, 0xfa, 0xf0));
        if (L.Count > 1)
        {
            var s0 = L[0];
            var label = s0.Kind == "key" ? s0.Label : s0.Label.Length > 0 ? s0.Label : s0.Body;
            var text = new TextBlock
            {
                Text = label + $"  ＋{L.Count - 1}", Foreground = ink, FontWeight = FontWeights.Bold,
                FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(7, 3, 7, 3), MaxWidth = 170,
            };
            return new Border
            {
                Background = paper, BorderBrush = ink, BorderThickness = new Thickness(1.6), CornerRadius = new CornerRadius(3),
                Child = text, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Opacity = 0.92,
            };
        }
        var s = L[0];
        UIElement inner = s.Kind == "img" && s.Pic.Length > 0 && Clip.Decode(Convert.FromBase64String(s.Pic)) is { } im
            ? new Image { Source = im, Stretch = Stretch.UniformToFill, Width = 90, Height = Math.Max(24, Math.Min(70, 90 * s.PicH / Math.Max(1, s.PicW))) }
            : new TextBlock
            {
                Text = s.Kind == "key" ? s.Label : s.Label.Length > 0 ? s.Label : s.Body, Foreground = ink, FontWeight = FontWeights.Bold,
                FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(7, 3, 7, 3), MaxWidth = 140,
            };
        return new Border
        {
            Background = paper, BorderBrush = ink, BorderThickness = new Thickness(1.6), CornerRadius = new CornerRadius(3),
            Child = inner, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Opacity = 0.92,
        };
    }

    void GhostTick()
    {
        if (dragging == null || ghost == null) return;
        var m = Native.Cursor();
        double s = ghost.Scale;
        ghost.SetFrame(new Rc(m.X - 20 * s, m.Y - 12 * s, 160 * s, 80 * s));
        if (Native.LeftDown) return;
        var it = dragging;
        dragging = null;
        ghost.Hide();
        Js("pet.slipBack()");
        _ = Deliver(it, m);
    }

    static readonly HashSet<string> Desk = new() { "Progman", "WorkerW", "CabinetWClass", "ExploreWClass" };

    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Native.POINT p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, int d, IntPtr e);
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint f, IntPtr e);
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint mapType);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("advapi32.dll")] static extern bool OpenProcessToken(IntPtr p, uint access, out IntPtr t);
    [DllImport("advapi32.dll")] static extern bool GetTokenInformation(IntPtr t, int cls, out int v, int len, out int ret);

    static bool Elevated(uint pid)
    {
        var p = pid == 0 ? IntPtr.Zero : OpenProcess(0x1000, false, pid);
        if (p == IntPtr.Zero) return pid != 0;
        try
        {
            if (!OpenProcessToken(p, 0x8, out var t)) return true;
            try { return GetTokenInformation(t, 20, out int e, 4, out _) && e != 0; }
            finally { CloseHandle(t); }
        }
        finally { CloseHandle(p); }
    }

    static readonly bool MeElevated = Elevated((uint)Environment.ProcessId);

    void Say(string t) => Js($"pet.say({Q(Tr(t).Replace("⌘", "Ctrl+"))})");

    static void Tap(Pt c)
    {
        var was = Native.Cursor();
        Native.SetCursor((int)c.X, (int)c.Y);
        mouse_event(0x2, 0, 0, 0, IntPtr.Zero);
        Thread.Sleep(30);
        mouse_event(0x4, 0, 0, 0, IntPtr.Zero);
        Thread.Sleep(30);
        if (Math.Abs(was.X - c.X) + Math.Abs(was.Y - c.Y) > 2) Native.SetCursor((int)was.X, (int)was.Y);
    }

    static void PressV()
    {
        keybd_event(0x11, 0, 0, IntPtr.Zero);
        keybd_event(0x56, 0, 0, IntPtr.Zero);
        keybd_event(0x56, 0, 2, IntPtr.Zero);
        keybd_event(0x11, 0, 2, IntPtr.Zero);
    }

    static void TapKey(byte vk)
    {
        byte sc = (byte)MapVirtualKey(vk, 0);
        keybd_event(vk, sc, 0, IntPtr.Zero);
        keybd_event(vk, sc, 2, IntPtr.Zero);
    }

    static IntPtr Under(Pt p)
    {
        foreach (var w in WinList.Normal()) if (w.Rect.Contains(p)) return w.Hwnd;
        var h = GetAncestor(WindowFromPoint(new Native.POINT { X = (int)p.X, Y = (int)p.Y }), 2);
        return h != IntPtr.Zero && Native.Pid(h) != Environment.ProcessId ? h : IntPtr.Zero;
    }

    async Task Deliver(Slip s, Pt p)
    {
        if (win.Frame.Contains(p)) return;
        var h = Under(p);
        if (h == IntPtr.Zero) return;
        var pid = Native.Pid(h);
        bool pic = s.Kind is "img" or "file";
        var cls = Native.ClassOf(h);
        bool desk = Desk.Contains(cls);
        if (desk && !pic) { Give(s.Id); Say("它不接字，按 ⌘V"); return; }
        if (!MeElevated && Elevated(pid))
        {
            Give(s.Id);
            Say("没找着能写字的地方，按 ⌘V");
            return;
        }
        bool spread = cls == "XLMAIN";
        bool direct = desk || spread || cls.StartsWith("Qt", StringComparison.Ordinal);
        Pt? aim = direct ? p : await Task.Run(() => Aim(h, p, S));
        aim ??= p;
        Clip.Set(Clip.Out(s, forFiles: desk, plain: spread));
        seenSeq = Clip.GetClipboardSequenceNumber();
        Js($"pet.slipGive({s.Id})");
        Tap(aim.Value);
        await Task.Delay(160);
        if (Native.Pid(Native.GetForegroundWindow()) != pid)
        {
            Say("没找着能写字的地方，按 ⌘V");
            return;
        }
        bool multiline = s.Text != null && (s.Text.Contains('\n') || s.Text.Contains('\r'));
        if (Debug) Log.W($"deliver cls={cls} spread={spread} multiline={multiline} direct={direct}");
        if (spread && multiline)
        {
            TapKey(0x2E);
            await Task.Delay(60);
            TapKey(0x71);
            await Task.Delay(140);
            PressV();
            await Task.Delay(140);
            TapKey(0x0D);
        }
        else PressV();
        await Task.Delay(pic ? 550 : 300);
        Js("pet.smile()");
    }

    public static List<List<Slip>> Runs(IReadOnlyList<Slip> P)
    {
        var o = new List<List<Slip>>();
        foreach (var s in P)
        {
            bool text = s.Kind != "img" && s.Kind != "file";
            if (text && o.Count > 0 && o[^1][0].Kind != "img" && o[^1][0].Kind != "file") o[^1].Add(s);
            else o.Add(new List<Slip> { s });
        }
        return o;
    }

    async Task Deliver(IReadOnlyList<Slip> L, Pt p)
    {
        if (L.Count == 1) { await Deliver(L[0], p); return; }
        if (win.Frame.Contains(p)) return;
        var h = Under(p);
        if (h == IntPtr.Zero) return;
        var pid = Native.Pid(h);
        var cls = Native.ClassOf(h);
        bool desk = Desk.Contains(cls);
        bool anyFiles = L.Any(s => s.Files is { Length: > 0 } || s.Png != null);
        if (desk && !anyFiles) { GiveMany(L); Say("它不接字，按 ⌘V"); return; }
        if (!MeElevated && Elevated(pid))
        {
            GiveMany(L);
            Say("没找着能写字的地方，按 ⌘V");
            return;
        }
        if (desk)
        {
            Clip.Set(Clip.OutMany(L));
            seenSeq = Clip.GetClipboardSequenceNumber();
            Js($"pet.slipGive({L[0].Id})");
            Tap(p);
            await Task.Delay(160);
            if (Native.Pid(Native.GetForegroundWindow()) != pid)
            {
                Say("没找着能写字的地方，按 ⌘V");
                return;
            }
            PressV();
            await Task.Delay(anyFiles ? 550 : 300);
            Js("pet.smile()");
            return;
        }
        bool spread = cls == "XLMAIN";
        bool direct = spread || cls.StartsWith("Qt", StringComparison.Ordinal);
        Pt? aim = direct ? p : await Task.Run(() => Aim(h, p, S));
        aim ??= p;
        var runs = Runs(L);
        for (int n = 0; n < runs.Count; n++)
        {
            if (n > 0 && Native.Pid(Native.GetForegroundWindow()) != pid) return;
            var g = runs[n];
            Clip.Set(g.Count > 1 ? Clip.OutMany(g) : Clip.Out(g[0], plain: spread));
            seenSeq = Clip.GetClipboardSequenceNumber();
            if (n == 0)
            {
                Js($"pet.slipGive({L[0].Id})");
                Tap(aim.Value);
                await Task.Delay(160);
                if (Native.Pid(Native.GetForegroundWindow()) != pid)
                {
                    Say("没找着能写字的地方，按 ⌘V");
                    return;
                }
            }
            else await Task.Delay(60);
            PressV();
            await Task.Delay(g[0].Kind is "img" or "file" ? 550 : 300);
        }
        Js("pet.smile()");
    }

    static readonly ControlType[] Boxes = { ControlType.Edit, ControlType.Document, ControlType.ComboBox };

    static Pt? Aim(IntPtr hwnd, Pt p, double scale)
    {
        try
        {
            var root = AutomationElement.FromHandle(hwnd);
            (Rect r, double q, ControlType t)? best = null;
            for (int round = 0; round < 8 && best == null; round++)
            {
                if (round > 0) Thread.Sleep(220);
                int n = 0;
                var t0 = DateTime.Now;
                var walker = TreeWalker.ControlViewWalker;
                void Walk(AutomationElement e, int d)
                {
                    if (++n > 5000 || d > 70 || (DateTime.Now - t0).TotalSeconds > 0.8) return;
                    ControlType ct;
                    try { ct = e.Current.ControlType; } catch { return; }
                    if (ct == ControlType.ToolBar || ct == ControlType.MenuBar || ct == ControlType.TitleBar) return;
                    if (Boxes.Contains(ct))
                    {
                        try
                        {
                            var c = e.Current;
                            var r = c.BoundingRectangle;
                            bool ok = !c.IsPassword && c.IsEnabled && !c.IsOffscreen && r.Width > 90 * scale && r.Height > 12 * scale
                                && (e.TryGetCurrentPattern(ValuePattern.Pattern, out var vp) ? !((ValuePattern)vp).Current.IsReadOnly : ct == ControlType.Document);
                            if (ok)
                            {
                                double dx = Math.Max(Math.Max(r.Left - p.X, 0), p.X - r.Right), dy = Math.Max(Math.Max(r.Top - p.Y, 0), p.Y - r.Bottom);
                                double dist = Math.Sqrt(dx * dx + dy * dy);
                                double q = dist + (ct == ControlType.Document || dist == 0 ? 0 : 60 * scale);
                                if (best == null || q <= best.Value.q) best = (r, q, ct);
                            }
                        }
                        catch { }
                    }
                    AutomationElement? k;
                    try { k = walker.GetFirstChild(e); } catch { return; }
                    while (k != null)
                    {
                        Walk(k, d + 1);
                        try { k = walker.GetNextSibling(k); } catch { break; }
                    }
                }
                Walk(root, 0);
            }
            if (best is not { } b) return null;
            var R = b.r;
            if (R.Contains(new Point(p.X, p.Y))) return p;
            return new Pt(R.Left + R.Width / 2, Math.Min(R.Top + R.Height / 2, R.Top + 24 * scale));
        }
        catch (Exception x)
        {
            Log.W("aim failed: " + x.GetType().Name);
            return null;
        }
    }
}
