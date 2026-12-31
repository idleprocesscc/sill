using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Sill;

sealed class CardsWindow : ClearWindow
{
    readonly WebView2CompositionControl web = new();
    readonly TaskCompletionSource ready = new();
    readonly HashSet<int> pics = new();
    bool clickThrough;
    public event Action<JsonElement>? Message;
    public event Action? Died;
    double pageScale = 1;
    public double PageScale => pageScale > 0 ? pageScale : 1;
    public bool Parked { get; private set; }
    bool gone;
    public override bool Asleep => Parked;

    public CardsWindow() : base(Native.WS_EX_TRANSPARENT)
    {
        clickThrough = true;
        web.DefaultBackgroundColor = System.Drawing.Color.Transparent;
        Content = web;
        Closed += (_, _) => gone = true;
        Loaded += async (_, _) =>
        {
            var c = await Web.Init(web);
            c.WebMessageReceived += (_, e) =>
            {
                try
                {
                    using var d = JsonDocument.Parse(e.WebMessageAsJson);
                    if (d.RootElement.ValueKind == JsonValueKind.Object) Message?.Invoke(d.RootElement);
                }
                catch (Exception x) { Log.W("cards message: " + x.GetType().Name); }
            };
            c.NavigationCompleted += async (_, e) =>
            {
                if (e.IsSuccess) await Task.WhenAny(RefreshScaleAsync(), Task.Delay(500));
                ready.TrySetResult();
            };
            c.ProcessFailed += (_, e) =>
            {
                Log.W("cards web process failed: " + e.ProcessFailedKind);
                if (e.ProcessFailedKind is CoreWebView2ProcessFailedKind.RenderProcessExited
                    or CoreWebView2ProcessFailedKind.RenderProcessUnresponsive
                    or CoreWebView2ProcessFailedKind.BrowserProcessExited)
                    Dispatcher.BeginInvoke(() => Died?.Invoke());
            };
            c.Navigate("https://sill.local/cards.html");
        };
    }

    public Task Ready => ready.Task;

    public async Task<string> Eval(string code) =>
        web.CoreWebView2 == null ? "null" : await web.CoreWebView2.ExecuteScriptAsync(code);

    public async Task RefreshScaleAsync()
    {
        if (web.CoreWebView2 == null) return;
        try
        {
            var s = await web.CoreWebView2.ExecuteScriptAsync("window.devicePixelRatio || 1");
            if (double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) && v > 0)
                pageScale = v;
        }
        catch (Exception x) { Log.W("cards scale read failed: " + x.GetType().Name); }
    }

    public void Js(string code) => web.CoreWebView2?.ExecuteScriptAsync("window.cards&&(" + code + ")");

    public void Park()
    {
        if (Parked || gone) return;
        Parked = true;
        ClickThrough = true;
        web.CoreWebView2?.ExecuteScriptAsync("document.documentElement.style.opacity='0'");
        Hide();
    }

    public async Task Unpark(Rc r)
    {
        if (gone) return;
        r = r.Round();
        SetFrame(r);
        if (Parked)
        {
            Parked = false;
            ShowQuiet();
        }
        if (web.CoreWebView2 == null) return;
        for (int i = 0; i < 20; i++)
        {
            if (Frame != r) SetFrame(r);
            string s;
            try { s = await web.CoreWebView2.ExecuteScriptAsync("document.visibilityState+'|'+Math.round(innerWidth*devicePixelRatio)"); }
            catch { break; }
            var p = s.Trim('"').Split('|');
            if (p.Length == 2 && p[0] == "visible" && double.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var w) && Math.Abs(w - r.W) <= 3) break;
            if (Hushed) break;
            await Task.Delay(15);
        }
        await RefreshScaleAsync();
    }

    public bool HasPic(int id) => pics.Contains(id);

    public void Open(string json, IEnumerable<int> withPics, IEnumerable<int> live)
    {
        pics.UnionWith(withPics);
        pics.IntersectWith(live);
        web.CoreWebView2?.ExecuteScriptAsync("document.documentElement.style.opacity='';window.cards&&cards.open((o=>{const P=window.sillPics||(window.sillPics={}),k={};for(const s of o.slips){if(s.pic===\"@\")s.pic=P[s.id]||\"\";else if(s.pic)P[s.id]=s.pic;k[s.id]=1}for(const i in P)if(!k[i])delete P[i];return o})(" + json + "))");
    }

    public void OpenPlain(string json) =>
        web.CoreWebView2?.ExecuteScriptAsync("document.documentElement.style.opacity='';window.cards&&cards.open(" + json + ")");

    public bool ClickThrough
    {
        get => clickThrough;
        set
        {
            if (value == clickThrough || Hwnd == IntPtr.Zero) return;
            clickThrough = value;
            if (value) Native.AddEx(Hwnd, Native.WS_EX_TRANSPARENT); else Native.DelEx(Hwnd, Native.WS_EX_TRANSPARENT);
        }
    }
}
