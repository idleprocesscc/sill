using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Win32;

namespace Sill;

sealed partial class Pet
{
    readonly List<Slip> slips = new();
    int slipN;
    uint seenSeq;
    List<Rc> slipRects = new();
    readonly List<(string k, string t)> lessons = new();

    CardsWindow? deck;
    Task<CardsWindow>? deckUp;
    int deckFails;
    bool deckOpen;
    double deckT0, deckClosing, foldAt, lastIn;
    Rc deckFrame;
    List<Rc> deckRects = new();
    Rc deckHull;
    Pt deckM;
    int deckDpi;

    bool SlipsOn => !ud.Has("slips") || ud.Bool("slips");
    bool KeepOn => !ud.Has("keep") || ud.Bool("keep");

    void SlipsStart()
    {
        seenSeq = Clip.GetClipboardSequenceNumber();
        Clip.AddClipboardFormatListener(win.Hwnd);
        win.Msg += m => { if (m == Clip.WM_CLIPBOARDUPDATE) Later(80, Watch); };
        win.CloudAt = (x, y) => slipRects.Any(r => r.Contains(new Pt(x, y)));
        win.CloudClicked += Unfold;
        win.CloudDragged += () => { if (slips.Count > 0) Carry(slips[0].Id); };
        win.Wheel = d =>
        {
            if (deckOpen && deckClosing == 0)
            {
                deck?.Js($"cards.wheel({-d})");
                return true;
            }
            if (radio?.On == true)
            {
                radio.SetVolume(radio.VolumeValue + d / 120f * 0.05f, echo: true);
                return true;
            }
            return false;
        };
        Recall();
    }

    void Teach(string k, string t)
    {
        if (ud.Bool("noteach") || ud.Bool("taught-" + k) || lessons.Any(l => l.k == k)) return;
        lessons.Add((k, t));
    }

    void Learned(string k)
    {
        lessons.RemoveAll(l => l.k == k);
        if (!ud.Bool("noteach")) ud.Set("taught-" + k, true);
    }

    void Watch()
    {
        var seq = Clip.GetClipboardSequenceNumber();
        if (seq == seenSeq) return;
        seenSeq = seq;
        if (!SlipsOn) return;
        if (FromNoApp()) return;
        var s = Clip.Read(out _);
        if (s == null) return;
        if (GuestCode(s.Text) is { } g)
        {
            Js($"pet.guest('{g}')");
            return;
        }
        Hold(s);
        if (KnowOn && knowW == null) Later(500, () => KnowUp());
        if (slips.FirstOrDefault()?.Kind == "t" && s.Text is { } tx && (!ud.Has("due") || ud.Bool("due")))
        {
            if (When.DueOf(tx) is { } due)
            {
                if (due.What.Contains('\n') && notes != null)
                {
                    if (notes.AddChecklist(due, HeadC, Hp))
                    {
                        if (Debug) Log.W("due list");
                        Teach("todolist", "整理成待办清单啦，勾掉一条就自动跳到下一条");
                    }
                    else Teach("cloud", "揣好啦，点点我头上这朵云");
                }
                else
                {
                    if (Debug) Log.W("due ghost " + due.At.ToString("MM-dd HH:mm"));
                    notes?.Ask(due, HeadC, Hp);
                    Teach("due", "这个要我记着吗？点一下那张纸");
                }
            }
            else { Teach("cloud", "揣好啦，点点我头上这朵云"); KnowTeach(tx); }
        }
        else { Teach("cloud", "揣好啦，点点我头上这朵云"); if (s.Text is { } t2) KnowTeach(t2); }
    }

    static string? GuestCode(string? t)
    {
        t = t?.Trim();
        if (t == null || !t.StartsWith("qq人:") || t.Length >= 6000) return null;
        var c = t[4..];
        return System.Text.RegularExpressions.Regex.IsMatch(c, "^[A-Za-z0-9_-]{40,}$") ? c : null;
    }

    void Hold(Slip s, bool quiet = false)
    {
        if (!quiet)
        {
            var (name, path) = Icons.FrontApp();
            s.App = name;
            s.AppPath = path;
            s.When = DateTime.Now;
        }
        Clip.Dress(s);
        if (s.Kind == "t" && s.Label.Length == 0) return;
        s.Id = ++slipN;
        if (s.Text != null) slips.RemoveAll(x => x.Text == s.Text);
        slips.Insert(0, s);
        if (slips.Count > 60) slips.RemoveRange(60, slips.Count - 60);
        long all = 0;
        for (int i = 0; i < slips.Count; i++)
        {
            var x = slips[i];
            all += (x.Text?.Length ?? 0) * 2L + (x.Html?.Length ?? 0) * 2L + (x.Rtf?.Length ?? 0) * 2L + (x.Png?.Length ?? 0);
            if (all > 60_000_000 && i > 0) { slips.RemoveRange(i, slips.Count - i); break; }
        }
        if (!quiet) ShowSlips(true);
    }

    void Expire()
    {
        int n = slips.Count;
        slips.RemoveAll(s => s.Kind == "key" && s.Age > 600 || s.Age > 14400);
        if (slips.Count != n) ShowSlips(false);
    }

    void ShowSlips(bool fresh)
    {
        Keep();
        var a = new JsonArray(slips.Take(7).Select(s => (JsonNode)new JsonObject { ["id"] = s.Id, ["k"] = s.Kind }).ToArray());
        Js($"pet.slips({a.ToJsonString()},{(fresh ? "true" : "false")})");
    }

    void Keep() => Clip.Save(slips, KeepOn);

    void Recall()
    {
        if (!SlipsOn || !KeepOn) return;
        var L = Clip.Load();
        for (int i = L.Count - 1; i >= 0; i--)
            if (L[i].Age < 14400) Hold(L[i], quiet: true);
        Keep();
    }

    void Give(int id)
    {
        var s = slips.FirstOrDefault(x => x.Id == id);
        if (s == null) return;
        Clip.Set(Clip.Out(s));
        seenSeq = Clip.GetClipboardSequenceNumber();
        Js($"pet.slipGive({id})");
    }

    string Send(int id)
    {
        if (!slips.Any(x => x.Id == id)) return "flame.fill";
        Give(id);
        return "square.on.square";
    }

    void GiveMany(IReadOnlyList<Slip> L)
    {
        if (L.Count == 0) return;
        Clip.Set(Clip.OutMany(L));
        seenSeq = Clip.GetClipboardSequenceNumber();
        Js($"pet.slipGive({L[0].Id})");
    }

    string SendMany(IReadOnlyList<int> ids)
    {
        var L = ids.Select(id => slips.FirstOrDefault(x => x.Id == id)).Where(x => x != null)
            .Select(x => x!).ToList();
        if (L.Count == 0) return "flame.fill";
        GiveMany(L);
        return "square.on.square";
    }

    void ClearIfKey(Slip s)
    {
        if (s.Kind != "key" || Clip.GetClipboardSequenceNumber() != seenSeq) return;
        if (Clip.CurrentText() == s.Text)
        {
            Clip.Clear();
            seenSeq = Clip.GetClipboardSequenceNumber();
        }
    }

    void Burn(int id)
    {
        var s = slips.FirstOrDefault(x => x.Id == id);
        if (s == null) return;
        slips.Remove(s);
        KnowDrop();
        ClearIfKey(s);
        ShowSlips(false);
    }

    void BurnAll()
    {
        foreach (var s in slips.Where(x => x.Kind == "key").ToList()) ClearIfKey(s);
        KnowDrop();
        slips.Clear();
        ShowSlips(false);
    }

    static bool LightTheme() =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is int v && v == 1;

    async void Unfold()
    {
        Learned("cloud");
        if (deckOpen && deckClosing == 0) { Fold(); return; }
        if (slips.Count == 0 || Now - foldAt <= 0.3) return;
        var deck = await DeckUp();
        if (deckOpen && deckClosing == 0) return;

        var p = win.Frame;
        var hd = HeadC;
        int sd = seat?.Side ?? 0;
        var body = sd == 0
            ? new Rc(hd.X - Hp * 0.34, p.B - Hp * 0.70, Hp * 0.68, Hp * 0.70)
            : new Rc(hd.X - Hp * 0.40, hd.Y - Hp * 0.36, Hp * 0.80, Hp * 0.72);
        var keep = new List<Rc> { body };
        double ps = win.PageScale;
        keep.AddRange(slipRects.Select(r => new Rc(p.L + r.L * ps, p.T + r.T * ps, r.W * ps, r.H * ps)));
        var a = Area;
        var u0 = new Rc(hd.X - 640 * S, hd.Y - 560 * S, 1280 * S, 1120 * S);
        double ul = Math.Max(u0.L, a.L), ut = Math.Max(u0.T, a.T);
        var u = new Rc(ul, ut, Math.Min(u0.R, a.R) - ul, Math.Min(u0.B, a.B) - ut);
        double dir = sd == 1 ? 0 : sd == -1 ? 180 : 90;
        bool right = hd.X + Hp * 0.36 + 60 * S < u.R;
        var sp0 = sd == 0
            ? new Pt(hd.X + (right ? 1 : -1) * (Hp * 0.36 + 26 * S), p.B - (G + 14 * S))
            : new Pt(hd.X - sd * Hp * 0.02, Math.Min(u.B - 12 * S, hd.Y + Hp * 0.50));
        var sp = new Pt(Math.Min(Math.Max(sp0.X, u.L + 36 * S), u.R - 36 * S), sp0.Y);
        double kh = (slips.Count > 7 ? 46 : 26) * S;
        keep.Add(new Rc(sp.X - 32 * S, sp.Y + 12 * S - kh, 64 * S, kh));

        deckFrame = u.Round();
        deck.ClickThrough = true;
        await deck.Unpark(deckFrame);
        if (deck.Parked) await deck.Unpark(deckFrame);
        if (deck != this.deck) return;

        double ds = deck.PageScale;
        JsonArray R(Rc r) => new(Math.Round((r.L - u.L) / ds, 1), Math.Round((r.T - u.T) / ds, 1), Math.Round(r.W / ds, 1), Math.Round(r.H / ds, 1));
        JsonArray Pnt(Pt q) => new(Math.Round((q.X - u.L) / ds, 1), Math.Round((q.Y - u.T) / ds, 1));
        var look = ud.Str("look");
        var o = new JsonObject
        {
            ["slips"] = new JsonArray(slips.Select(s => (JsonNode)new JsonObject
            {
                ["id"] = s.Id, ["kind"] = s.Kind, ["label"] = s.Label, ["body"] = s.Body, ["icon"] = s.Icon,
                ["pic"] = s.Pic.Length > 0 && deck.HasPic(s.Id) ? "@" : s.Pic, ["picW"] = s.PicW, ["picH"] = s.PicH, ["age"] = Math.Round(s.Age),
            }).ToArray()),
            ["from"] = Pnt(hd),
            ["keep"] = new JsonArray(keep.Select(k => (JsonNode)R(k)).ToArray()),
            ["dir"] = dir,
            ["vis"] = R(u),
            ["spot"] = Pnt(sp),
            ["theme"] = LightTheme() ? "light" : "dark",
            ["words"] = new JsonObject { ["全扔掉"] = T("全扔掉") },
            ["quiet"] = ud.Bool("mute") || look == "默片" || DateTime.Now.Hour < 8,
        };
        deck.Order(Native.HWND_TOPMOST);
        deckRects = new();
        deckHull = new Rc(hd.X, hd.Y, 0, 0);
        deckOpen = true;
        deckClosing = 0;
        deckT0 = lastIn = Now;
        deck.Open(o.ToJsonString(), slips.Where(s => s.Pic.Length > 0).Select(s => s.Id), slips.Select(s => s.Id));
        Js("pet.dealt(true)");
    }

    Task<CardsWindow> DeckUp() => deckUp ??= DeckWarm();

    async Task<CardsWindow> DeckWarm()
    {
        var d = new CardsWindow();
        deck = d;
        d.Message += OnDeck;
        d.Died += () => DeckDied(d);
        d.Show();
        d.Order(Native.HWND_TOPMOST);
        if (await Task.WhenAny(d.Ready, Task.Delay(10000)) != d.Ready)
        {
            if (deck == d && deckFails >= 3) await d.Ready;
            else
            {
                Log.W("cards page not ready after 10s, rebuilding");
                DeckDied(d, again: false);
                return await DeckUp();
            }
        }
        if (deck == d && !deckOpen) d.Park();
        return d;
    }

    void DeckDied(CardsWindow d, bool again = true)
    {
        if (deck != d) return;
        deck = null;
        deckUp = null;
        deckFails++;
        d.Message -= OnDeck;
        if (deckOpen)
        {
            deckOpen = false;
            deckClosing = 0;
            foldAt = Now;
            Js("pet.dealt(false)");
            if (choose is { } c)
            {
                choose = null;
                c(chosen);
            }
        }
        try { d.Close(); } catch (Exception x) { Log.W("cards close: " + x.GetType().Name); }
        if (again && deckFails < 5) Later(1500, () => { if (deck == null && SlipsOn) _ = DeckUp(); });
    }

    void Fold([System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
    {
        if (!deckOpen || deckClosing > 0) return;
        if (Debug) Log.W($"fold from line {line}");
        deckClosing = foldAt = Now;
        deck?.Js("cards.close()");
        Js("pet.dealt(false)");
        if (choose is { } c)
        {
            choose = null;
            c(chosen);
        }
    }

    void OnDeck(JsonElement d)
    {
        static Rc Of(JsonElement a) => new(a[0].GetDouble(), a[1].GetDouble(), a[2].GetDouble(), a[3].GetDouble());
        if (d.TryGetProperty("rects", out var rs)) deckRects = rs.EnumerateArray().Select(Of).ToList();
        if (Debug) Log.W("deck " + d.GetRawText()[..Math.Min(400, d.GetRawText().Length)]);
        if (d.TryGetProperty("hull", out var h) && h.GetArrayLength() == 4) deckHull = Of(h);
        if (d.TryGetProperty("give", out var g) && g.ValueKind == JsonValueKind.Array)
        {
            var ids = g.EnumerateArray().Where(x => x.TryGetInt32(out _)).Select(x => x.GetInt32()).ToList();
            if (ids.Count > 0)
            {
                var sym = SendMany(ids);
                deck?.Js($"cards.gave({ids[0]},'{sym}')");
            }
        }
        else if (d.TryGetProperty("give", out var g1) && g1.TryGetInt32(out var gi))
        {
            var sym = Send(gi);
            deck?.Js($"cards.gave({gi},'{sym}')");
        }
        if (d.TryGetProperty("drag", out var dg) && dg.ValueKind == JsonValueKind.Array)
        {
            var ids = dg.EnumerateArray().Where(x => x.TryGetInt32(out _)).Select(x => x.GetInt32()).ToList();
            if (ids.Count > 0) CarryMany(ids);
        }
        else if (d.TryGetProperty("drag", out var dg1) && dg1.TryGetInt32(out var di)) Carry(di);
        if (d.TryGetProperty("burn", out var b) && b.TryGetInt32(out var bi)) Burn(bi);
        if (d.TryGetProperty("burnAll", out _)) BurnAll();
        if (d.TryGetProperty("menu", out var mn) && mn.TryGetInt32(out var mi)) CardMenu(mi);
        if (d.TryGetProperty("chose", out var ch) && ch.TryGetInt32(out var ci) && choose != null)
        {
            chosen = ci;
            Fold();
        }
        if (d.TryGetProperty("fold", out _)) Fold();
    }

    void DeckTick()
    {
        if (!deckOpen || deck == null) return;
        double now = Now;
        var m = Native.Cursor();
        var f = deckFrame;
        int dpi = (int)Native.GetDpiForWindow(deck.Hwnd);
        if (dpi != deckDpi)
        {
            deckDpi = dpi;
            _ = deck.RefreshScaleAsync();
        }
        double s = deck.PageScale;
        var q = new Pt((m.X - f.L) / s, (m.Y - f.T) / s);
        bool onCard = deckRects.Any(r => r.Contains(q));
        if (!Native.LeftDown) deck.ClickThrough = !onCard;
        if (deckClosing > 0)
        {
            if (now - deckClosing > 0.2)
            {
                deckOpen = false;
                deck.Park();
            }
            return;
        }
        var hull = new Rc(f.L + deckHull.L * s, f.T + deckHull.T * s, deckHull.W * s, deckHull.H * s);
        var near = new Rc(hull.L - 60 * s, hull.T - 60 * s, hull.W + 120 * s, hull.H + 120 * s);
        var pet = win.Frame;
        if (choose != null)
        {
            if (now - deckT0 > 10 || Native.LeftDown && now - deckT0 > 0.4 && !onCard && !hull.Contains(m) && !pet.Contains(m)) Fold();
            return;
        }
        if (near.Contains(m) || pet.Contains(m) || cardMenu) lastIn = now;
        if (cardMenu) return;
        if (now - lastIn > 3 || now - deckT0 > 180
            || Native.LeftDown && now - deckT0 > 0.4 && !onCard && !hull.Contains(m) && !pet.Contains(m))
        {
            if (Debug) Log.W($"deck tick fold: idle={now - lastIn:F1} down={Native.LeftDown} onCard={onCard} m={m} hull={hull}");
            Fold();
            return;
        }
        if (q != deckM)
        {
            deckM = q;
            deck.Js($"cards.mouse({F(q.X)},{F(q.Y)})");
        }
    }
}
