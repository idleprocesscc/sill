using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Automation;
using Microsoft.Web.WebView2.Wpf;

namespace Sill;

sealed class KnowWindow : ClearWindow
{
    readonly WebView2CompositionControl web = new();
    public bool Ready;
    public Size Css;
    public Action? Sized;
    public Action<JsonElement>? Message;
    string last = "";

    public KnowWindow() : base(0)
    {
        web.DefaultBackgroundColor = System.Drawing.Color.Transparent;
        Content = web;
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
                    else if (r.TryGetProperty("size", out JsonElement z)) { Css = new Size(z[0].GetDouble(), z[1].GetDouble()); Sized?.Invoke(); }
                    else Message?.Invoke(r.Clone());
                }
                catch { }
            };
            c.Navigate("https://sill.local/know.html");
        };
    }

    public bool Show(string json)
    {
        if (!Ready) return false;
        if (json == last) return true;
        last = json;
        web.CoreWebView2?.ExecuteScriptAsync($"window.know&&know.show({json})");
        return true;
    }

    public void Forget() => last = "";

    public async Task<string> Eval(string code) => web.CoreWebView2 == null ? "null" : await web.CoreWebView2.ExecuteScriptAsync(code);
}

sealed partial class Pet
{
    sealed class Slot
    {
        public AutomationElement El = null!;
        public int[] Id = Array.Empty<int>();
        public Rc R;
        public string Kind = "";
        public bool Empty;
        public bool West;
    }

    sealed record Cand(Slip S, Dictionary<string, string> P)
    {
        public string Who => P.GetValueOrDefault("地址", "");
    }

    static readonly HashSet<string> WHO = new() { "地址", "详细地址", "省", "市", "区", "省市区", "姓名", "姓", "名", "假名", "公司", "邮编", "手机号", "邮箱" };
    static readonly string[] WEB = { "Chrome", "Gecko" };
    const string SECRET = "验证码|驗證碼|校验码|校驗碼|动态码|動態碼|动态密码|口令|密码|密碼|captcha|verif|one[- ]?time|\\botp\\b|passcode|security code|\\bcvv|\\bcvc|sms ?code|認証コード|確認コード|暗証|パスワード|인증|비밀번호";

    KnowWindow? knowW;
    bool knowBusy, knowOn, rushing;
    double knowTick, scanAt;
    int[]? knowAt, hushed, scanId;
    List<Slot> knowSlots = new();
    List<Cand> knowOpts = new(), knowC = new();
    string knowKey = "", knowLog = "";
    string? knowPending;
    readonly Dictionary<int, List<Dictionary<string, string>>> knowEach = new();
    (Slot me, List<Slot> all)? knowPlace;
    IntPtr holdWin;
    uint pbAt;

    bool KnowOn => !ud.Has("know") || ud.Bool("know");

    void DoKnow()
    {
        ud.Set("know", !KnowOn);
        if (!KnowOn) KnowHide();
        Learned("form");
    }

    static bool Same(int[]? a, int[]? b) => a != null && b != null && a.SequenceEqual(b);

    static int[]? Rid(AutomationElement? e)
    {
        try { return e?.GetRuntimeId(); } catch { return null; }
    }

    void KnowTick()
    {
        if (!KnowOn || !SlipsOn || rushing || knowBusy || deckOpen || dragging != null) return;
        if (slips.Count == 0) { KnowHide(); return; }
        double now = Now;
        if (now - knowTick <= 0.35 || Native.IdleSeconds() >= 120) return;
        knowTick = now;
        knowBusy = true;
        bool showing = knowOn;
        double s = S;
        var fg = Native.GetForegroundWindow();
        if (fg == IntPtr.Zero || Native.Pid(fg) == Environment.ProcessId)
        {
            knowBusy = false;
            if (knowW == null || fg != knowW.Hwnd) KnowHide();
            return;
        }
        var prev = scanId;
        if (Native.ClassOf(fg) is not ("Chrome_WidgetWin_1" or "MozillaWindowClass"))
        {
            knowBusy = false;
            KnowHide();
            return;
        }
        double prevAt = scanAt;
        Task.Run(() =>
        {
            List<Slot> S = new();
            int[]? at = null;
            bool same = false;
            try
            {
                var e = AutomationElement.FocusedElement;
                var c = e?.Current;
                if (c != null && WEB.Contains(c.Value.FrameworkId) && !c.Value.IsPassword
                    && (c.Value.ControlType == ControlType.Edit || c.Value.ControlType == ControlType.ComboBox))
                {
                    at = Rid(e);
                    if (!showing && Same(prev, at) && now - prevAt < 2) same = true;
                    else S = Scan(e!, s);
                }
            }
            catch (Exception x) { if (Debug) Log.W("know scan: " + x.GetType().Name); }
            if (Debug) { var k = $"know look at={(at != null)} same={same} boxes={S.Count} kinds={string.Join(",", S.Select(x => x.Kind.Length == 0 ? "?" : x.Kind))}"; if (k != knowLog) { knowLog = k; Log.W(k); } }
            Ui(() =>
            {
                knowBusy = false;
                if (same) return;
                if (at != null) { scanId = at; scanAt = now; }
                if (rushing) return;
                KnowSee(at, S);
            });
        });
    }

    static List<Slot> Scan(AutomationElement f, double s)
    {
        var out_ = new List<Slot>();
        AutomationElement? root = null;
        var walker = TreeWalker.ControlViewWalker;
        var u = f;
        for (int i = 0; i < 60 && u != null; i++)
        {
            try
            {
                if (u.Current.ControlType == ControlType.Document) root = u;
                u = walker.GetParent(u);
            }
            catch { break; }
        }
        if (root == null) return out_;
        var cr = new CacheRequest { TreeScope = TreeScope.Element };
        foreach (var p in new AutomationProperty[] {
            AutomationElement.ControlTypeProperty, AutomationElement.NameProperty, AutomationElement.HelpTextProperty,
            AutomationElement.AutomationIdProperty, AutomationElement.BoundingRectangleProperty, AutomationElement.IsPasswordProperty,
            AutomationElement.RuntimeIdProperty, AutomationElement.IsOffscreenProperty, AutomationElement.LocalizedControlTypeProperty,
            ValuePattern.ValueProperty, ValuePattern.IsReadOnlyProperty })
            cr.Add(p);
        AutomationElementCollection all;
        Rect W;
        using (cr.Activate())
        {
            all = root.FindAll(TreeScope.Descendants, new OrCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text),
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit),
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ComboBox)));
            W = root.Current.BoundingRectangle;
        }
        var lg = new Know.Legend();
        bool cjk = false;
        Rect lastBox = Rect.Empty;
        T? Get<T>(AutomationElement e, AutomationProperty p)
        {
            try { return e.GetCachedPropertyValue(p, true) is T v ? v : default; } catch { return default; }
        }
        int n = 0;
        foreach (AutomationElement e in all)
        {
            if (++n > 2000) break;
            var ct = Get<ControlType>(e, AutomationElement.ControlTypeProperty);
            var r = Get<Rect>(e, AutomationElement.BoundingRectangleProperty);
            if (ct == ControlType.Text)
            {
                if (!r.IsEmpty && !lastBox.IsEmpty && lastBox.Contains(new Point(r.X + r.Width / 2, r.Y + r.Height / 2))) continue;
                var v = (Get<string>(e, AutomationElement.NameProperty) ?? "").Trim();
                if (v.Length > 0)
                {
                    if ((Get<string>(e, AutomationElement.LocalizedControlTypeProperty) ?? "") == "heading") lg.Head(v);
                    else lg.Text(v);
                }
                continue;
            }
            bool ro = Get<bool>(e, ValuePattern.IsReadOnlyProperty) || e.GetCachedPropertyValue(ValuePattern.ValueProperty, true) == AutomationElement.NotSupported;
            if (ct == ControlType.ComboBox && ro) { lg.Before = ""; continue; }
            var own = string.Join(" ", new[] {
                Get<string>(e, AutomationElement.NameProperty), Get<string>(e, AutomationElement.HelpTextProperty),
                Get<string>(e, AutomationElement.AutomationIdProperty) }.Where(x => !string.IsNullOrEmpty(x))).Trim();
            var val = (Get<string>(e, ValuePattern.ValueProperty) ?? "").Trim();
            bool pw = Get<bool>(e, AutomationElement.IsPasswordProperty);
            var before0 = lg.Before;
            if (Know.Hit(own + lg.Before, Know.CJK)) cjk = true;
            var k0 = lg.Box(own);
            var kind = pw || ro ? "" : k0;
            if (kind == "验证码" || Know.Hit(own + " " + before0, SECRET)) kind = "";
            out_.Add(new Slot
            {
                El = e, Id = Get<int[]>(e, AutomationElement.RuntimeIdProperty) ?? Array.Empty<int>(),
                R = r.IsEmpty ? default : new Rc(r.X, r.Y, r.Width, r.Height), Kind = kind, Empty = val.Length == 0,
            });
            lastBox = r;
        }
        foreach (var q in out_)
        {
            q.West = !cjk;
            if (q.R.W < 20 * s || q.R.H < 8 * s || W.Width > 0 && (q.R.MidX < W.Left || q.R.MidX > W.Right)) q.Kind = "";
        }
        if (out_.Any(x => x.Kind is "省市区" or "区" or "市"))
            foreach (var q in out_.Where(x => x.Kind == "地址")) q.Kind = "详细地址";
        return out_;
    }

    List<Cand> Cands()
    {
        var L = slips.Where(s => s.Kind is "t" or "key" or "url" && s.Text != null).ToList();
        foreach (var k in knowEach.Keys.Where(k => !L.Any(s => s.Id == k)).ToList()) knowEach.Remove(k);
        return L.SelectMany(s =>
        {
            if (!knowEach.TryGetValue(s.Id, out var E)) knowEach[s.Id] = E = Know.Each(s.Text!, s.Kind == "key");
            return E.Select(p => new Cand(s, p));
        }).ToList();
    }

    static List<Cand> Opts(Slot s0, List<Cand> C)
    {
        var k = s0.Kind;
        if (k.Length == 0) return new();
        var seen = new HashSet<string>();
        var L = C.Where(c => c.P.TryGetValue(k, out var v) && seen.Add(v + "|" + c.Who)).ToList();
        if (!WHO.Contains(k)) return L;
        bool SameSide(Cand c) => Know.Hit(c.P.GetValueOrDefault("地址") ?? c.P.GetValueOrDefault("姓名") ?? c.P[k], Know.CJK) != s0.West;
        return L.Where(SameSide).Concat(L.Where(c => !SameSide(c))).ToList();
    }

    static List<Slot> Near(List<Slot> S, Slot me)
    {
        var G = new List<List<Slot>> { new() };
        var seen = new HashSet<string>();
        var last = "";
        foreach (var s in S)
        {
            if (WHO.Contains(s.Kind))
            {
                if (s.Kind != last && seen.Contains(s.Kind)) { G.Add(new()); seen.Clear(); }
                seen.Add(s.Kind);
                last = s.Kind;
            }
            G[^1].Add(s);
        }
        return G.FirstOrDefault(g => g.Any(x => Same(x.Id, me.Id))) ?? S;
    }

    static (Slip s, string v)? Value(Slot s0, Cand b, List<Cand>? C = null)
    {
        var k = s0.Kind;
        if (k == "验证码") return null;
        if (b.P.TryGetValue(k, out var v))
        {
            if (b.P.TryGetValue("验证码", out var otp) && otp == v) return null;
            return (b.S, v);
        }
        if (k.Length == 0 || WHO.Contains(k) || k is "身份证" or "银行卡" or "验证码") return null;
        var L = (C ?? new()).Where(c => c.P.ContainsKey(k)).ToList();
        return L.Count > 0 && L.Select(c => c.P[k]).Distinct().Count() == 1 ? (L[0].S, L[0].P[k]) : null;
    }

    void KnowSee(int[]? at, List<Slot> S)
    {
        var me = at == null ? null : S.FirstOrDefault(x => Same(x.Id, at));
        var C = me is { Empty: true } && me.Kind.Length > 0 ? Cands() : new();
        var O = me is { Empty: true } ? Opts(me, C) : new();
        if (me == null || !me.Empty || O.Count == 0)
        {
            if (hushed != null && (at == null || !Same(hushed, at))) hushed = null;
            KnowHide();
            return;
        }
        if (hushed != null)
        {
            if (Same(hushed, at)) return;
            hushed = null;
        }
        knowSlots = Near(S, me).Where(x => x.Empty).ToList();
        knowOpts = O;
        knowC = C;
        var rows = new JsonArray();
        var key = new List<string>();
        foreach (var c in O)
        {
            var v = c.P[me.Kind];
            if (O.Count > 1 && me.Kind is not ("地址" or "详细地址") && (c.P.GetValueOrDefault("详细地址") ?? c.P.GetValueOrDefault("地址")) is { } a) v += " · " + a;
            int n = Math.Max(1, knowSlots.Count(x => Value(x, c, C) != null));
            rows.Add(new JsonObject { ["id"] = c.S.Id, ["kind"] = c.S.Kind == "key" ? "key" : "t", ["body"] = v, ["icon"] = c.S.Icon, ["n"] = n });
            key.Add($"{c.S.Id}|{v}|{n}");
        }
        bool same = knowOn && Same(knowAt, at);
        knowAt = at;
        var k = string.Join("‖", key);
        knowPlace = (me, S);
        var kw = KnowUp();
        if (!same || k != knowKey)
        {
            var json = new JsonObject { ["rows"] = rows, ["theme"] = LightTheme() ? "light" : "dark" }.ToJsonString();
            knowPending = kw.Show(json) ? null : json;
            knowKey = k;
            if (!knowOn && Debug) Log.W($"know card for {me.Kind}: {O.Count} picks, {knowSlots.Count} boxes");
            knowOn = true;
        }
        KnowPlace();
    }

    KnowWindow KnowUp()
    {
        if (knowW != null) return knowW;
        var w = knowW = new KnowWindow();
        w.Sized = () =>
        {
            if (knowPending is { } j && w.Show(j)) knowPending = null;
            KnowPlace();
        };
        w.Message = OnKnow;
        w.Show();
        return w;
    }

    void KnowPlace()
    {
        if (!knowOn || knowW == null || knowPlace is not { } p || knowW.Css.Width <= 0) return;
        var me = p.me;
        var (_, a, sc) = Native.Screen(me.R);
        double w = knowW.Css.Width * sc, h = knowW.Css.Height * sc, up = Math.Min(h, 48 * sc);
        double x = me.R.R + 8 * sc, y = me.R.T + me.R.H / 2 - up / 2 - 4 * sc;
        var box = new Rc(x, y, w, h);
        bool bump = p.all.Any(q => !Same(q.Id, me.Id) && q.R.L < box.R && box.L < q.R.R && q.R.T < box.B && box.T < q.R.B);
        if (bump && me.R.W > w + 60 * sc) x = me.R.R - w - 4 * sc;
        else if (x + w > a.R) { x = me.R.R - w; y = me.R.T - 4 * sc - h; }
        x = Math.Min(Math.Max(a.L + 4 * sc, x), a.R - w - 4 * sc);
        y = Math.Min(Math.Max(a.T + 4 * sc, y), a.B - h - 4 * sc);
        knowW.SetFrame(new Rc(x, y, w, h));
        knowW.Order(Native.HWND_TOPMOST);
    }

    void KnowHide()
    {
        if (!knowOn) return;
        knowOn = false;
        knowAt = null;
        knowKey = "";
        knowW?.SetFrame(new Rc(-32000, -32000, 10, 10));
    }

    void KnowHush()
    {
        hushed = knowAt;
        KnowHide();
    }

    void KnowDrop()
    {
        KnowHide();
        knowOpts = new();
        knowC = new();
        knowSlots = new();
        rushing = false;
    }

    void OnKnow(JsonElement d)
    {
        if (d.TryGetProperty("hush", out _)) { KnowHush(); return; }
        if (d.TryGetProperty("fill", out var f) && f.TryGetInt32(out var row))
            _ = KnowFill(d.TryGetProperty("all", out var a) && a.TryGetInt32(out var ai) && ai == 1, row);
    }

    void Hold0()
    {
        holdWin = Native.GetForegroundWindow();
        pbAt = Clip.GetClipboardSequenceNumber();
    }

    bool Steady() => holdWin != IntPtr.Zero && Native.GetForegroundWindow() == holdWin && Clip.GetClipboardSequenceNumber() == pbAt;

    async Task KnowFill(bool every, int row)
    {
        if (!SlipsOn || knowAt is not { } e || row < 0 || row >= knowOpts.Count || !slips.Any(s => s.Id == knowOpts[row].S.Id)) { KnowDrop(); return; }
        Hold0();
        var b = knowOpts[row];
        var C = knowC.Where(c => slips.Any(s => s.Id == c.S.Id)).ToList();
        var J = (every ? knowSlots : knowSlots.Where(x => Same(x.Id, e)).ToList())
            .Select(x => (x, Value(x, b, every ? C : null))).Where(t => t.Item2 != null).Select(t => (t.x, t.Item2!.Value.v)).ToList();
        KnowHide();
        rushing = true;
        if (Debug) Log.W("know fill: " + string.Join(",", J.Select(j => j.x.Kind)));
        int done = 0;
        bool secret = false;
        try
        {
            foreach (var (s, v) in J)
            {
                if (!rushing || !Steady()) break;
                var el = s.El;
                var got = await Task.Run(() =>
                {
                    try { el.SetFocus(); } catch { return 0; }
                    Thread.Sleep(120);
                    try
                    {
                        var f = AutomationElement.FocusedElement;
                        if (!Same(Rid(f), s.Id)) return 0;
                        var c = f.Current;
                        if (c.IsPassword || c.ControlType != ControlType.Edit && c.ControlType != ControlType.ComboBox) return 0;
                        if (!f.TryGetCurrentPattern(ValuePattern.Pattern, out var vp)) return 0;
                        var q = (ValuePattern)vp;
                        return !q.Current.IsReadOnly && q.Current.Value.Trim().Length == 0 ? 1 : 0;
                    }
                    catch { return 0; }
                });
                if (!Steady()) break;
                if (got != 1) continue;
                var d = new DataObject();
                d.SetData(DataFormats.UnicodeText, v);
                d.SetData("ExcludeClipboardContentFromMonitorProcessing", new System.IO.MemoryStream(BitConverter.GetBytes(0)));
                d.SetData("CanIncludeInClipboardHistory", new System.IO.MemoryStream(BitConverter.GetBytes(0)));
                d.SetData("CanUploadToCloudClipboard", new System.IO.MemoryStream(BitConverter.GetBytes(0)));
                if (!Clip.Set(d)) break;
                seenSeq = pbAt = Clip.GetClipboardSequenceNumber();
                bool still = await Task.Run(() => { try { return Same(Rid(AutomationElement.FocusedElement), s.Id); } catch { return false; } });
                if (!still || !Steady()) break;
                PressV();
                if (s.Kind is "身份证" or "银行卡") secret = true;
                done++;
                await Task.Delay(200);
            }
        }
        finally { rushing = false; }
        if (secret)
        {
            await Task.Delay(300);
            if (Clip.GetClipboardSequenceNumber() == pbAt) { Clip.Clear(); seenSeq = Clip.GetClipboardSequenceNumber(); }
        }
        if (Debug) Log.W($"know filled {done}/{J.Count}");
        if (done > 0) Js("pet.smile()");
    }

    async void KnowDump()
    {
        var st = knowW == null ? "none" : await knowW.Eval("JSON.stringify(know.state())");
        Log.W($"know on={knowOn} card={st} slots={string.Join(",", knowSlots.Select(x => x.Kind.Length == 0 ? "?" : x.Kind))} opts={knowOpts.Count}");
    }

    void KnowTeach(string t)
    {
        if (KnowOn || !SlipsOn) return;
        try
        {
            if (Know.Each(t, false).Any(p => p.ContainsKey("地址") && (p.ContainsKey("姓名") || p.ContainsKey("手机号"))))
                Teach("form", "填表我也会，右键里打开「帮我填表」");
        }
        catch { }
    }
}
