using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Sill;

class ClearWindow : Window
{
    public IntPtr Hwnd { get; private set; }
    readonly int exStyle;

    public ClearWindow(int exStyle)
    {
        this.exStyle = exStyle;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Left = -32000;
        Top = -32000;
        Width = 10;
        Height = 10;
        SourceInitialized += (_, _) =>
        {
            Hwnd = new WindowInteropHelper(this).Handle;
            Native.AddEx(Hwnd, Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | this.exStyle);
            HwndSource.FromHwnd(Hwnd).AddHook(Hook);
            All.Add(this);
        };
        Closed += (_, _) => All.Remove(this);
    }

    static readonly HashSet<ClearWindow> All = new();
    static readonly List<IntPtr> hushed = new();
    public static bool Hushed { get; private set; }

    public static void Hush(bool on)
    {
        if (on == Hushed) return;
        Hushed = on;
        if (on)
        {
            foreach (var w in All)
                if (w.Hwnd != IntPtr.Zero && Native.IsWindowVisible(w.Hwnd)) { hushed.Add(w.Hwnd); Native.ShowWindow(w.Hwnd, 0); }
        }
        else
        {
            foreach (var h in hushed) if (Native.IsWindow(h) && !All.Any(w => w.Hwnd == h && w.Asleep)) Native.ShowWindow(h, 4);
            hushed.Clear();
        }
    }

    protected virtual bool NoActivate => true;

    public virtual bool Asleep => false;

    public void ShowQuiet()
    {
        Show();
        if (Hushed && Hwnd != IntPtr.Zero && Native.IsWindowVisible(Hwnd))
        {
            hushed.Add(Hwnd);
            Native.ShowWindow(Hwnd, 0);
        }
    }

    public event Action<int>? Msg;

    IntPtr Hook(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        if (msg == Native.WM_MOUSEACTIVATE && NoActivate) { handled = true; return (IntPtr)Native.MA_NOACTIVATE; }
        if (msg == Sill.Clip.WM_CLIPBOARDUPDATE || msg == Native.WM_HOTKEY) Msg?.Invoke(msg);
        return IntPtr.Zero;
    }

    public Rc Frame => Native.GetWindowRect(Hwnd, out var r) ? Rc.Of(r) : default;

    public double Scale => Hwnd == IntPtr.Zero ? 1 : Native.GetDpiForWindow(Hwnd) / 96.0;

    public void SetFrame(Rc r)
    {
        r = r.Round();
        if (Frame == r) return;
        Native.SetWindowPos(Hwnd, IntPtr.Zero, (int)r.L, (int)r.T, (int)r.W, (int)r.H,
            Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER);
    }

    public void MoveTo(double x, double y)
    {
        Native.SetWindowPos(Hwnd, IntPtr.Zero, (int)Math.Round(x), (int)Math.Round(y), 0, 0,
            Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | Native.SWP_NOSIZE | Native.SWP_NOOWNERZORDER);
    }

    public bool IsTopmost => (Native.GetEx(Hwnd) & Native.WS_EX_TOPMOST) != 0;

    public void Order(IntPtr after) =>
        Native.SetWindowPos(Hwnd, after, 0, 0, 0, 0,
            Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER);
}

sealed class HandWindow : ClearWindow
{
    readonly Image img = new() { Stretch = Stretch.Fill };
    public HandWindow() : base(Native.WS_EX_TRANSPARENT) { Content = img; IsHitTestVisible = false; }

    public bool HasImage => img.Source != null;

    public void SetImage(string b64)
    {
        if (string.IsNullOrEmpty(b64)) { img.Source = null; return; }
        try
        {
            var b = new BitmapImage();
            b.BeginInit();
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.StreamSource = new MemoryStream(Convert.FromBase64String(b64));
            b.EndInit();
            b.Freeze();
            img.Source = b;
        }
        catch { img.Source = null; }
    }

    public void Clear() => img.Source = null;
}

static class Web
{
    static Task<CoreWebView2Environment>? env;
    static readonly string? Own = Environment.GetEnvironmentVariable("SILL_WEBVIEW2") is { Length: > 0 } d ? d : null;
    public static string Root => Own ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Sill");
    static readonly List<WeakReference<CoreWebView2>> pages = new();

    public static async Task<CoreWebView2> Init(WebView2CompositionControl web)
    {
        env ??= CoreWebView2Environment.CreateAsync(null, Own ?? Path.Combine(Root, "WebView2"),
            new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required"));
        await web.EnsureCoreWebView2Async(await env);
        var c = web.CoreWebView2;
        c.Settings.AreDefaultContextMenusEnabled = false;
        c.Settings.AreDevToolsEnabled = Environment.GetEnvironmentVariable("SILL_DEBUG") == "1";
        c.Settings.IsZoomControlEnabled = false;
        c.Settings.IsStatusBarEnabled = false;
        c.Settings.AreBrowserAcceleratorKeysEnabled = false;
        c.SetVirtualHostNameToFolderMapping("sill.local", Path.Combine(AppContext.BaseDirectory, "web"), CoreWebView2HostResourceAccessKind.Allow);
        lock (pages)
        {
            pages.RemoveAll(x => !x.TryGetTarget(out _));
            if (!pages.Any(x => x.TryGetTarget(out var old) && ReferenceEquals(old, c)))
                pages.Add(new WeakReference<CoreWebView2>(c));
        }
        return c;
    }

    public static async Task<int> ClearCacheAsync()
    {
        var live = new List<CoreWebView2>();
        lock (pages)
        {
            foreach (var w in pages)
                if (w.TryGetTarget(out var c)) live.Add(c);
            pages.RemoveAll(x => !x.TryGetTarget(out _));
        }
        int cleared = 0;
        foreach (var c in live)
        {
            try
            {
                var t = c.CallDevToolsProtocolMethodAsync("Network.clearBrowserCache", "{}");
                if (await Task.WhenAny(t, Task.Delay(4000)) != t)
                {
                    Log.W("cache clear timed out");
                    continue;
                }
                await t;
                cleared++;
            }
            catch (Exception x) { Log.W("cache clear failed: " + x.GetType().Name); }
        }
        return cleared;
    }
}

sealed class PetWindow : ClearWindow
{
    readonly WebView2CompositionControl web = new();
    bool clickThrough;
    public event Action<JsonElement>? Message;
    public event Action? MenuRequested;
    public event Action? Ready;
    public Func<double, double, bool>? CloudAt;
    public event Action? CloudClicked, CloudDragged;
    public Func<int, bool>? Wheel;
    System.Windows.Point? cloudDown;
    public bool WebReady => web.CoreWebView2 != null;
    public string DpiProbe => $"wpf={System.Windows.Media.VisualTreeHelper.GetDpi(web).DpiScaleX:F3} page={PageScale:F3} actual={web.ActualWidth:F1}x{web.ActualHeight:F1} frame={Frame.W}x{Frame.H}";

    double pageScale = 1;
    public double PageScale => pageScale > 0 ? pageScale : 1;

    public async Task RefreshScaleAsync()
    {
        if (web.CoreWebView2 == null) return;
        try
        {
            var s = await web.CoreWebView2.ExecuteScriptAsync("window.devicePixelRatio || 1");
            if (double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) && v > 0)
                pageScale = v;
        }
        catch (Exception x) { Log.W("scale read failed: " + x.GetType().Name); }
    }

    public async Task<byte[]?> CapturePngAsync()
    {
        if (web.CoreWebView2 == null) return null;
        try
        {
            using var ms = new MemoryStream();
            await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, ms);
            return ms.ToArray();
        }
        catch (Exception x) { Log.W("page capture: " + x.GetType().Name); return null; }
    }

    public async Task<bool> CapturePageAsync(string path)
    {
        if (web.CoreWebView2 == null) return false;
        try
        {
            using var ms = new MemoryStream();
            await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, ms);
            File.WriteAllBytes(path, ms.ToArray());
            return true;
        }
        catch (Exception x) { Log.W("page capture: " + x.GetType().Name); return false; }
    }

    public PetWindow() : base(0)
    {
        web.DefaultBackgroundColor = System.Drawing.Color.Transparent;
        Content = web;
        Loaded += async (_, _) => await InitWeb();
        web.PreviewMouseRightButtonUp += (_, e) =>
        {
            e.Handled = true;
            MenuRequested?.Invoke();
        };
        web.PreviewMouseRightButtonDown += (_, e) => e.Handled = true;
        web.PreviewMouseLeftButtonDown += (_, e) =>
        {
            var raw = e.GetPosition(web);
            var k = Scale / PageScale;
            var p = new System.Windows.Point(raw.X * k, raw.Y * k);
            if (CloudAt?.Invoke(p.X, p.Y) != true) return;
            e.Handled = true;
            cloudDown = p;
            web.CaptureMouse();
        };
        web.PreviewMouseMove += (_, e) =>
        {
            if (cloudDown is not { } d) return;
            var raw = e.GetPosition(web);
            var k = Scale / PageScale;
            var p = new System.Windows.Point(raw.X * k, raw.Y * k);
            if (Math.Abs(p.X - d.X) + Math.Abs(p.Y - d.Y) > 5) { cloudDown = null; web.ReleaseMouseCapture(); CloudDragged?.Invoke(); }
        };
        web.PreviewMouseLeftButtonUp += (_, e) =>
        {
            if (cloudDown == null) return;
            e.Handled = true;
            cloudDown = null;
            web.ReleaseMouseCapture();
            CloudClicked?.Invoke();
        };
        web.PreviewMouseWheel += (_, e) => { if (Wheel?.Invoke(e.Delta) == true) e.Handled = true; };
    }

    async Task InitWeb()
    {
        var c = await Web.Init(web);
        await c.AddScriptToExecuteOnDocumentCreatedAsync(
            "window.sillWin=true;window.webkit={messageHandlers:{pet:{postMessage:m=>chrome.webview.postMessage(m)}}}");
        try
        {
            var fm = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "web", "fm-radio.js"));
            await c.AddScriptToExecuteOnDocumentCreatedAsync(fm);
        }
        catch (Exception x) { Log.W("fm-radio script: " + x.GetType().Name); }
        c.WebMessageReceived += (_, e) =>
        {
            try
            {
                using var doc = JsonDocument.Parse(e.WebMessageAsJson);
                if (doc.RootElement.ValueKind == JsonValueKind.Object) Message?.Invoke(doc.RootElement);
            }
            catch (Exception x) { Log.W("message handler: " + x.GetType().Name + " " + x.Message); }
        };
        c.ContextMenuRequested += (_, e) => e.Handled = true;
        c.ProcessFailed += (_, e) => { Log.W("web process failed: " + e.ProcessFailedKind); };
        c.NavigationCompleted += async (_, e) => { if (e.IsSuccess) await RefreshScaleAsync(); };
        c.Navigate("http://sill.local/index.html");
        Ready?.Invoke();
    }

    public void Js(string code) => web.CoreWebView2?.ExecuteScriptAsync("window.pet&&(" + code + ")");

    public async Task<bool?> Hit(double x, double y)
    {
        if (web.CoreWebView2 == null) return false;
        try
        {
            var t = web.CoreWebView2.ExecuteScriptAsync(
                $"window.pet?pet.hit({x.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)},{y.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)}):false");
            if (await Task.WhenAny(t, Task.Delay(400)) != t) { Log.W("hit timed out"); return null; }
            return await t == "true";
        }
        catch { return false; }
    }

    public void Reload() => web.CoreWebView2?.Reload();

    public async Task<string> Eval(string code) =>
        web.CoreWebView2 == null ? "null" : await web.CoreWebView2.ExecuteScriptAsync(code);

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

static class Log
{
    public static readonly string PathName = Environment.GetEnvironmentVariable("SILL_LOG") is { Length: > 0 } p
        ? p : System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sill.log");
    public static void W(string s)
    {
        try { File.AppendAllText(PathName, $"{DateTime.Now:HH:mm:ss.fff} {s}\n"); } catch { }
    }
}
