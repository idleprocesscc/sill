using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using Microsoft.Win32;
using WF = System.Windows.Forms;
using SD = System.Drawing;

namespace Sill;

sealed partial class Pet
{
    WF.NotifyIcon? tray;
    WF.ContextMenuStrip? open;
    static readonly Dictionary<string, SD.Image?> pics = new();

    public static void Later(double ms, Action a)
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
        t.Tick += (_, _) => { t.Stop(); a(); };
        t.Start();
    }

    static SD.Image? Pic(string n)
    {
        if (pics.TryGetValue(n, out var i)) return i;
        var p = Path.Combine(AppContext.BaseDirectory, "web", "thumbs", n + ".png");
        try { i = File.Exists(p) ? SD.Image.FromStream(new MemoryStream(File.ReadAllBytes(p))) : null; } catch { i = null; }
        pics[n] = i;
        return i;
    }

    static WF.Form? anchor;

    static WF.Form MenuAnchor()
    {
        if (anchor == null || anchor.IsDisposed)
        {
            anchor = new AnchorForm();
            anchor.Show();
        }
        return anchor;
    }

    sealed class AnchorForm : WF.Form
    {
        public AnchorForm()
        {
            FormBorderStyle = WF.FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = WF.FormStartPosition.Manual;
            Location = new SD.Point(-32000, -32000);
            Size = new SD.Size(1, 1);
            Opacity = 0;
        }

        protected override bool ShowWithoutActivation => true;

        protected override WF.CreateParams CreateParams
        {
            get
            {
                var p = base.CreateParams;
                p.ExStyle |= 0x80 | 0x08000000;
                return p;
            }
        }
    }

    void ShowMenu(bool _)
    {
        open?.Close();
        var m = NewMenu(18);
        Build(m.Items);
        open = m;
        var c = Native.Cursor();
        var a = MenuAnchor();
        m.Show(a, a.PointToClient(new SD.Point((int)c.X, (int)c.Y)));
        WatchMenu(m);
    }

    public static void WatchMenu(WF.ContextMenuStrip m)
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        t.Tick += (_, _) =>
        {
            if (m.IsDisposed || !m.Visible) { t.Stop(); return; }
            var p = Native.Cursor();
            var under = Native.WindowFromPoint(new Native.POINT { X = (int)p.X, Y = (int)p.Y });
            bool inMenu = under != IntPtr.Zero && Native.Pid(under) == Environment.ProcessId
                && Native.ClassOf(under).StartsWith("WindowsForms10.Window", StringComparison.Ordinal);
            if (Native.EscDown || ((Native.LeftDown || Native.RightDown) && !inMenu))
            {
                m.Close();
                t.Stop();
            }
        };
        IntPtr hook = IntPtr.Zero;
        Native.HookProc? proc = null;
        proc = (code, w, l) =>
        {
            int msg = (int)w;
            if (code >= 0 && msg is 0x201 or 0x204 or 0x207 or 0x20B)
            {
                var pt = System.Runtime.InteropServices.Marshal.PtrToStructure<Native.POINT>(l);
                var under = Native.WindowFromPoint(pt);
                bool inMenu = under != IntPtr.Zero && Native.Pid(under) == Environment.ProcessId
                    && Native.ClassOf(under).StartsWith("WindowsForms10.Window", StringComparison.Ordinal);
                if (!inMenu) m.BeginInvoke(() => { if (!m.IsDisposed && m.Visible) m.Close(); });
            }
            return Native.CallNextHookEx(IntPtr.Zero, code, w, l);
        };
        hook = Native.SetWindowsHookEx(14, proc, Native.GetModuleHandle(null), 0);
        void Unhook()
        {
            if (hook != IntPtr.Zero) { Native.UnhookWindowsHookEx(hook); hook = IntPtr.Zero; }
            GC.KeepAlive(proc);
        }
        m.Closed += (_, _) => { t.Stop(); Unhook(); };
        m.Disposed += (_, _) => Unhook();
        t.Start();
    }

    WF.ContextMenuStrip NewMenu(int icon)
    {
        var m = new WF.ContextMenuStrip { ShowCheckMargin = false, ShowImageMargin = true };
        m.ImageScalingSize = new SD.Size((int)(icon * S), (int)(icon * S));
        m.Closed += (_, _) => { if (open == m) open = null; };
        return m;
    }

    WF.ToolStripMenuItem One(WF.ToolStripItemCollection m, string t, string icon, Action? a, bool on = false)
    {
        var k = new WF.ToolStripMenuItem(Tr(t)) { Image = Pic("图标-" + icon), Checked = on };
        if (a != null) k.Click += (_, _) => a();
        m.Add(k);
        return k;
    }

    WF.ToolStripMenuItem Box(WF.ToolStripItemCollection m, string t, string icon)
    {
        var k = new WF.ToolStripMenuItem(Tr(t)) { Image = Pic("图标-" + icon) };
        m.Add(k);
        return k;
    }

    void List(WF.ToolStripItemCollection m, string t, string icon, IEnumerable<string> L, Action<string> a, string on, bool withPics = false)
    {
        var b = Box(m, t, icon);
        if (withPics && b.DropDown is WF.ToolStripDropDownMenu dd) dd.ImageScalingSize = new SD.Size((int)(38 * S), (int)(38 * S));
        foreach (var x in L)
        {
            var k = new WF.ToolStripMenuItem(Tr(x)) { Checked = x == on };
            if (withPics) k.Image = Pic(t + "-" + x);
            var key = x;
            k.Click += (_, _) => a(key);
            b.DropDownItems.Add(k);
        }
    }

    void Build(WF.ToolStripItemCollection menu)
    {
        One(menu, "新便利贴", "新便利贴", DoNote);
        menu.Add(new WF.ToolStripSeparator());
        List(menu, "脑袋", "脑袋", HEADS, k => Run("head " + k), ud.Str("head") ?? "狐狸", withPics: true);
        if (menu[^1] is WF.ToolStripMenuItem h)
        {
            RollMenu(h);
            h.DropDownItems.Add(new WF.ToolStripSeparator());
            var k = new WF.ToolStripMenuItem(Tr("改名…"));
            k.Click += (_, _) => DoName();
            h.DropDownItems.Add(k);
        }
        var acc = ud.Str("carry") is { } ac && ACC.Contains(ac) ? ac : null;
        One(menu, acc == null ? "配饰" : Tr("配饰") + (Lang == "en" ? ": " : "：") + Tr(acc), "换衣服", DoAcc);
        if (acc != null) One(menu, "摘掉", "", DoAccOff);
        List(menu, "画风", "画风", LOOKS, k => Run("style " + k), ud.Str("look") ?? "原样");
        menu.Add(new WF.ToolStripSeparator());
        One(menu, "帮我抱着复制过的", "帮我抱着复制过的", DoSlips, SlipsOn);
        if (SlipsOn) One(menu, "帮我填表", "点牌", DoKnow, KnowOn);
        One(menu, "扒在我窗口上", "扒在我窗口上", DoPerch, PerchOn && benched < Now);
        bool mute = ud.Bool("mute");
        One(menu, mute ? "让他出声" : "让他小声点（静音）", mute ? "出声" : "静音", DoMute);
        var more = Box(menu, "更多", "更多").DropDownItems;
        if (SlipsOn) One(more, "关了也记得", "保留", DoKeep, KeepOn);
        NoAppsMenu(more);
        var sizes = new Dictionary<int, string> { [180] = "小", [215] = "中", [250] = "大" };
        List(more, "大小", "大小", new[] { "小", "中", "大" }, DoSize, sizes.GetValueOrDefault((int)H, ""));
        List(more, "声音", "出声", VOICES, k => Run("voice " + k), ud.Str("voice") ?? "清脆");
        List(more, "语言", "语言", LANGS.Keys, DoLang, LANGS.FirstOrDefault(x => x.Value == Lang).Key ?? "中文");
        more.Add(new WF.ToolStripSeparator());
        One(more, "给项目点星星", "星星", DoStar);
        One(menu, "世界角落 FM", "世界角落 FM", DoFm, radio?.On == true);
        One(menu, Tr("上班模式  ⌃⌥K").Replace("⌃⌥", "Ctrl+Alt+"), "上班模式", DoWork, Work);
        MateMenu(Box(menu, "陪谁干活", "动一动"));
        menu.Add(new WF.ToolStripSeparator());
        One(menu, "退出", "让他先回去", Bye);
        One(menu, "卸载 Sill…", "卸载", DoGone);
    }

    void DoNote()
    {
        var c = HeadC;
        notes?.Add("", new Pt(c.X + (c.X > Area.MidX ? -170 : 170) * S, c.Y - 30 * S), write: true);
    }

    void DoSlips()
    {
        ud.Set("slips", !SlipsOn);
        if (!SlipsOn) BurnAll();
    }

    void DoKeep()
    {
        ud.Set("keep", !KeepOn);
        Keep();
    }

    static readonly string[] ACC = { "橘子", "煎蛋", "鸭子", "菱形", "感叹号", "葱", "山葵", "马桶塞" };

    void DoAcc()
    {
        var o = ud.Str("carry0");
        var L = ACC.Where(x => x != o).ToArray();
        var n = L[Random.Shared.Next(L.Length)];
        ud.Set("carry", n);
        ud.Set("carry0", n);
        Js($"pet.carry('{n}')");
    }

    void DoAccOff()
    {
        ud.Remove("carry");
        Js("pet.carry(null)");
    }

    void DoMute()
    {
        bool b = !ud.Bool("mute");
        ud.Set("mute", b);
        Js($"pet.mute({(b ? "true" : "false")})");
        radio?.ApplyVolume();
    }

    void DoFm() => FmGo(radio?.On == true ? "off" : "on");

    static void DoStar() => Process.Start(new ProcessStartInfo("https://github.com/idleprocesscc/sill") { UseShellExecute = true });

    void DoLang(string k)
    {
        ud.Set("lang", LANGS.GetValueOrDefault(k, "zh"));
        Js($"pet.lang('{Lang}')");
        Js("pet.say('你好呀')");
        if (tray != null) tray.Text = PetName;
    }

    void DoSize(string k)
    {
        double h = k switch { "小" => 180, "大" => 250, _ => 215 };
        ud.Set("size", h);
        if (seat is { } n) SetF(Place(n));
        else
        {
            var f = win.Frame;
            double hp = h * S, w = hp * 1.24;
            SetF(new Rc(f.MidX - w / 2, Area.B + 11 * S - hp, w, hp));
        }
    }

    void DoPerch()
    {
        if (PerchOn && benched > Now)
        {
            benched = 0;
            return;
        }
        ud.Set("perch", !PerchOn);
        calm = 0;
        benched = 0;
        if (!PerchOn && seat != null) Leave();
    }

    void DoName()
    {
        using var f = new WF.Form
        {
            Text = PetName, FormBorderStyle = WF.FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
            StartPosition = WF.FormStartPosition.CenterScreen, AutoSize = true, AutoSizeMode = WF.AutoSizeMode.GrowAndShrink,
            Padding = new WF.Padding(12), TopMost = true, ShowInTaskbar = false,
        };
        var t = new WF.FlowLayoutPanel { FlowDirection = WF.FlowDirection.TopDown, AutoSize = true };
        t.Controls.Add(new WF.Label { Text = Tr("他叫什么？"), AutoSize = true });
        var box = new WF.TextBox { Text = ud.Str("name") ?? "", PlaceholderText = "Sill", Width = 220, MaxLength = 12 };
        t.Controls.Add(box);
        var row = new WF.FlowLayoutPanel { AutoSize = true };
        var ok = new WF.Button { Text = Tr("好"), DialogResult = WF.DialogResult.OK, AutoSize = true };
        var no = new WF.Button { Text = Tr("取消"), DialogResult = WF.DialogResult.Cancel, AutoSize = true };
        row.Controls.Add(ok);
        row.Controls.Add(no);
        t.Controls.Add(row);
        f.Controls.Add(t);
        f.AcceptButton = ok;
        f.CancelButton = no;
        f.Shown += (_, _) => { f.Activate(); box.Focus(); };
        if (f.ShowDialog() != WF.DialogResult.OK) return;
        var was = PetName;
        ud.Set("name", box.Text.Trim());
        if (PetName != was) Js($"pet.say({Q(PetName + (Lang == "zh" ? "！" : "!"))})");
        if (tray != null) tray.Text = PetName;
    }

    void Tray()
    {
        tray = new WF.NotifyIcon { Icon = Ears(), Text = PetName, Visible = true };
        var m = new WF.ContextMenuStrip();
        m.ImageScalingSize = new SD.Size((int)(18 * S), (int)(18 * S));
        m.Opening += (_, _) =>
        {
            m.Items.Clear();
            One(m.Items, "叫他出来", "叫小人回来", Rescue);
            One(m.Items, "上班模式", "上班模式", DoWork, Work);
            One(m.Items, "世界角落 FM", "世界角落 FM", DoFm, radio?.On == true);
            MateMenu(Box(m.Items, "陪谁干活", "动一动"));
            m.Items.Add(new WF.ToolStripSeparator());
            One(m.Items, "重新启动", "重新启动", Again);
            One(m.Items, "退出", "让他先回去", Bye);
        };
        m.Items.Add("-");
        tray.ContextMenuStrip = m;
        tray.MouseClick += (_, e) => { if (e.Button == WF.MouseButtons.Left) Rescue(); };
    }

    static SD.Icon Ears()
    {
        bool light = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "SystemUsesLightTheme", 0) is int v && v == 1;
        int n = 32;
        using var b = new SD.Bitmap(n, n);
        using (var g = SD.Graphics.FromImage(b))
        {
            g.SmoothingMode = SD.Drawing2D.SmoothingMode.AntiAlias;
            float k = n / 18f;
            SD.PointF P(float x, float y) => new(x * k, (18 - y) * k);
            using var path = new SD.Drawing2D.GraphicsPath(SD.Drawing2D.FillMode.Alternate);
            path.AddPolygon(new[] { P(3.4f, 5), P(3, 15.6f), P(7.4f, 11.4f), P(10.6f, 11.4f), P(15, 15.6f), P(14.6f, 5) });
            foreach (var x in new[] { 6.1f, 10.3f }) path.AddPolygon(new[] { P(x, 7), P(x, 9.2f), P(x + 1.6f, 9.2f), P(x + 1.6f, 7) });
            path.AddPolygon(new[] { P(1, 2.6f), P(1, 3.9f), P(17, 3.9f), P(17, 2.6f) });
            using var br = new SD.SolidBrush(light ? SD.Color.Black : SD.Color.White);
            g.FillPath(br, path);
        }
        return SD.Icon.FromHandle(b.GetHicon());
    }

    void Rescue()
    {
        if (Work) { SetWork(false); return; }
        seat = null;
        moving = null;
        old = null;
        want = null;
        drag = false;
        falling = false;
        asleep = false;
        forceNap = null;
        calm = 60;
        var (_, A, sc) = Native.Screen(win.Frame);
        double h = H * sc, w = h * 1.24;
        Surface();
        SetF(new Rc(A.MidX - w / 2, A.MidY - h / 2, w, h));
        Alpha = 1;
        shown = true;
        alive = Now;
        Js("pet.awake(true)");
        Js("pet.sleep(false)");
        Js("pet.ground()");
        Later(400, () => Js("pet.act('挥手')"));
    }

    void Again()
    {
        Program.ReleaseSingleInstance();
        Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false });
        Bye();
    }

    void Bye()
    {
        timer.Stop();
        nod?.Stop();
        ob?.Hide();
        if (tray != null) { tray.Visible = false; tray.Dispose(); }
        System.Windows.Application.Current.Shutdown();
    }
}
