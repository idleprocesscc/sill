namespace Sill;

readonly record struct Win(IntPtr Hwnd, uint Pid, Rc Rect);

static class WinList
{
    static readonly HashSet<string> Shell = new()
    {
        "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "NotifyIconOverflowWindow",
        "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow", "TopLevelWindowForOverflowXamlIsland",
    };
    static readonly uint Me = (uint)Environment.ProcessId;

    public static List<Win> Normal()
    {
        var L = new List<Win>();
        Native.EnumWindows((h, _) =>
        {
            if (Usable(h, out var w)) L.Add(w);
            return true;
        }, IntPtr.Zero);
        return L;
    }

    static bool Usable(IntPtr h, out Win w)
    {
        w = default;
        if (!Native.IsWindowVisible(h) || Native.IsIconic(h)) return false;
        int ex = Native.GetEx(h);
        if ((ex & Native.WS_EX_TOPMOST) != 0) return false;
        if ((ex & Native.WS_EX_TOOLWINDOW) != 0 && (ex & Native.WS_EX_APPWINDOW) == 0) return false;
        if ((ex & Native.WS_EX_TRANSPARENT) != 0 && (ex & Native.WS_EX_LAYERED) != 0) return false;
        var pid = Native.Pid(h);
        if (pid == Me || pid == 0) return false;
        if (Native.Cloaked(h)) return false;
        if (Shell.Contains(Native.ClassOf(h))) return false;
        var r = Native.Frame(h);
        if (r is not { } f || f.W < 2 || f.H < 2) return false;
        w = new Win(h, pid, f);
        return true;
    }

    public static bool Alive(IntPtr h) =>
        Native.IsWindow(h) && Native.IsWindowVisible(h) && !Native.IsIconic(h) && !Native.Cloaked(h);

    public static uint ForegroundPid()
    {
        var f = Native.GetForegroundWindow();
        return f == IntPtr.Zero ? 0 : Native.Pid(f);
    }
}
