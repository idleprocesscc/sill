using System.Runtime.InteropServices;
using System.Text;

namespace Sill;

static class Native
{
    public const int GWL_STYLE = -16, GWL_EXSTYLE = -20;
    public const int WS_EX_TOPMOST = 0x8, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_APPWINDOW = 0x40000,
        WS_EX_LAYERED = 0x80000, WS_EX_NOACTIVATE = 0x08000000;
    public const int WM_MOUSEACTIVATE = 0x21, MA_NOACTIVATE = 3;
    public const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOZORDER = 0x4, SWP_NOACTIVATE = 0x10, SWP_SHOWWINDOW = 0x40,
        SWP_NOOWNERZORDER = 0x200;
    public static readonly IntPtr HWND_TOP = IntPtr.Zero, HWND_TOPMOST = new(-1), HWND_NOTOPMOST = new(-2);
    public const uint GW_HWNDNEXT = 2, GW_HWNDPREV = 3;
    public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9, DWMWA_CLOAKED = 14;

    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    public struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; }
    [StructLayout(LayoutKind.Sequential)] public struct LASTINPUTINFO { public uint cbSize, dwTime; }

    public delegate bool EnumProc(IntPtr h, IntPtr l);

    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll", EntryPoint = "SetCursorPos")] public static extern bool SetCursor(int x, int y);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWL(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWL(IntPtr h, int i, IntPtr v);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc f, IntPtr l);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromRect(ref RECT r, uint flags);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT p, uint flags);
    [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO i);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr m, int type, out uint x, out uint y);
    [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LASTINPUTINFO i);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
    public const int WM_HOTKEY = 0x0312;
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);

    public static bool FullScreenBusy() => SHQueryUserNotificationState(out var s) == 0 && s is 2 or 3 or 4;
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT v, int size);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int size);

    public static int GetEx(IntPtr h) => (int)GetWL(h, GWL_EXSTYLE);
    public static int GetStyle(IntPtr h) => (int)GetWL(h, -16);
    public static void SetEx(IntPtr h, int v) => SetWL(h, GWL_EXSTYLE, (IntPtr)v);
    public static void AddEx(IntPtr h, int f) => SetEx(h, GetEx(h) | f);
    public static void DelEx(IntPtr h, int f) => SetEx(h, GetEx(h) & ~f);

    public static bool LeftDown => (GetAsyncKeyState(0x01) & 0x8000) != 0;
    public static bool RightDown => (GetAsyncKeyState(0x02) & 0x8000) != 0;
    public static bool EscDown => (GetAsyncKeyState(0x1B) & 0x8000) != 0;
    public delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr mod, uint thread);
    [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string? name);

    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p);

    public static Pt Cursor() { GetCursorPos(out var p); return new Pt(p.X, p.Y); }

    public static Rc? Frame(IntPtr h)
    {
        if (DwmGetWindowAttribute(h, DWMWA_EXTENDED_FRAME_BOUNDS, out RECT r, Marshal.SizeOf<RECT>()) != 0 && !GetWindowRect(h, out r))
            return null;
        return Rc.Of(r);
    }

    public static bool Cloaked(IntPtr h) => DwmGetWindowAttribute(h, DWMWA_CLOAKED, out int v, 4) == 0 && v != 0;

    public static string ClassOf(IntPtr h) { var s = new StringBuilder(64); GetClassName(h, s, 64); return s.ToString(); }

    public static uint Pid(IntPtr h) { GetWindowThreadProcessId(h, out var p); return p; }

    public static double IdleSeconds()
    {
        var i = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>() };
        if (!GetLastInputInfo(ref i)) return 0;
        return unchecked((uint)Environment.TickCount - i.dwTime) / 1000.0;
    }

    public static (Rc mon, Rc work, double scale) Screen(Rc r)
    {
        var rr = new RECT { Left = (int)r.L, Top = (int)r.T, Right = (int)r.R, Bottom = (int)r.B };
        var m = MonitorFromRect(ref rr, 2);
        var i = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        GetMonitorInfo(m, ref i);
        double s = GetDpiForMonitor(m, 0, out var dx, out _) == 0 ? dx / 96.0 : 1;
        return (Rc.Of(i.rcMonitor), Rc.Of(i.rcWork), s);
    }
}

readonly record struct Pt(double X, double Y);

readonly record struct Rc(double L, double T, double W, double H)
{
    public double R => L + W;
    public double B => T + H;
    public double MidX => L + W / 2;
    public double MidY => T + H / 2;
    public static Rc Of(Native.RECT r) => new(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
    public bool Contains(Pt p) => p.X >= L && p.X < R && p.Y >= T && p.Y < B;
    public bool Contains(Rc o) => o.L >= L && o.R <= R && o.T >= T && o.B <= B;
    public double Overlap(Rc o) => Math.Max(0, Math.Min(R, o.R) - Math.Max(L, o.L)) * Math.Max(0, Math.Min(B, o.B) - Math.Max(T, o.T));
    public Rc Round() => new(Math.Round(L), Math.Round(T), Math.Round(W), Math.Round(H));
}
