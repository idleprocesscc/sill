using System.Runtime.InteropServices;
using System.Text;

namespace Sill;

static class NodPress
{
    static readonly object gate = new();

    static (ushort vk, ushort scan, char ch, uint flags)[]? Keys(string app, bool yes) => app switch
    {
        "kiro" => yes ? new[] { K.Enter } : new[] { K.Down, K.Enter },
        "codex" => yes ? new[] { K.Y } : new[] { K.Esc },
        _ => null,
    };

    static class K
    {
        public static readonly (ushort, ushort, char, uint) Enter = (0x0D, 0x1C, '\r', 0);
        public static readonly (ushort, ushort, char, uint) Down = (0x28, 0x50, '\0', 0x100);
        public static readonly (ushort, ushort, char, uint) Y = (0x59, 0x15, 'y', 0);
        public static readonly (ushort, ushort, char, uint) Esc = (0x1B, 0x01, '\x1b', 0);
    }

    public static string Squash(string s)
    {
        var b = new StringBuilder(s.Length);
        foreach (var c in s) if (!char.IsWhiteSpace(c)) b.Append(c);
        return b.ToString();
    }

    public static bool Box(string app, string screen, string thing)
    {
        var z = Squash(screen);
        var t = Squash(thing);
        if (t.Length == 0) return false;
        var mark = app == "kiro"
            ? new[] { "requiresapproval", "❯Allowonce", "Denyonce", "esctoclose" }
            : new[] { "Wouldyouliketo", "Yes,proceed(y)", "Pressentertoconfirmoresctocancel" };
        return mark.All(m => z.Contains(m, StringComparison.Ordinal)) && z.Contains(t[..Math.Min(28, t.Length)], StringComparison.Ordinal);
    }

    public static bool Sure(Nod.Ask a)
    {
        if (Keys(a.App, true) == null || a.Pid <= 0) return false;
        lock (gate) return WithConsole(a.Pid, () =>
        {
            var s = Screen();
            bool ok = s != null && Box(a.App, s, a.Thing);
            if (Pet.Debug && !ok) Log.W("nod sure: " + Why(a, s));
            return ok;
        });
    }

    static string Why(Nod.Ask a, string? s)
    {
        string who;
        try { using var p = System.Diagnostics.Process.GetProcessById(attachedTo); who = p.ProcessName + "#" + attachedTo; } catch { who = "?" + attachedTo; }
        if (s == null) return $"attached {who}, screen unreadable";
        var z = Squash(s);
        var t = Squash(a.Thing);
        var mark = a.App == "kiro"
            ? new[] { "requiresapproval", "❯Allowonce", "Denyonce", "esctoclose" }
            : new[] { "Wouldyouliketo", "Yes,proceed(y)", "Pressentertoconfirmoresctocancel" };
        return $"attached {who}, {s.Length} chars, " + string.Join(" ", mark.Select((m, i) => $"m{i}={z.Contains(m, StringComparison.Ordinal)}"))
            + $" thing={t.Length > 0 && z.Contains(t[..Math.Min(28, t.Length)], StringComparison.Ordinal)} thingLen={t.Length}";
    }

    static int attachedTo;
    public static string? Press(Nod.Ask a, bool yes)
    {
        if (Keys(a.App, yes) is not { } keys) return "这家不按键";
        if (a.Pid <= 0) return "找不着终端";
        lock (gate)
        {
            string? why = "连不上终端";
            WithConsole(a.Pid, () =>
            {
                if (Screen() is not { } s) { why = "读不了屏"; return false; }
                if (!Box(a.App, s, a.Thing)) { why = "框对不上"; return false; }
                if (!Write(keys)) { why = "按不下去"; return false; }
                why = null;
                return true;
            });
            return why;
        }
    }

    public static IntPtr Window(int pid)
    {
        if (pid <= 0) return IntPtr.Zero;
        IntPtr w = IntPtr.Zero;
        lock (gate) WithConsole(pid, () => { w = GetConsoleWindow(); return w != IntPtr.Zero && (Native.IsWindowVisible(w) || GetAncestor(w, 3) is var o && o != w && Native.IsWindowVisible(o)); });
        if (w == IntPtr.Zero) return IntPtr.Zero;
        var root = GetAncestor(w, 3);
        if (root != IntPtr.Zero && root != w && Native.IsWindowVisible(root)) return root;
        return Native.IsWindowVisible(w) ? w : IntPtr.Zero;
    }

    [DllImport("kernel32.dll")] static extern IntPtr GetConsoleWindow();
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint flags);

    [DllImport("kernel32.dll", SetLastError = true)] static extern bool AttachConsole(uint pid);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool FreeConsole();
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetConsoleCtrlHandler(IntPtr h, bool add);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateFileW(string name, uint access, uint share, IntPtr sa, uint disp, uint flags, IntPtr tmpl);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool GetConsoleScreenBufferInfo(IntPtr h, out CSBI i);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool ReadConsoleOutputCharacterW(IntPtr h, [Out] char[] buf, uint len, COORD at, out uint read);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool WriteConsoleInputW(IntPtr h, INPUT_RECORD[] recs, uint n, out uint written);

    [StructLayout(LayoutKind.Sequential)] struct COORD { public short X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct SMALL_RECT { public short Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    struct CSBI { public COORD Size, Cursor; public ushort Attr; public SMALL_RECT Window; public COORD Max; }

    [StructLayout(LayoutKind.Explicit, CharSet = CharSet.Unicode)]
    struct INPUT_RECORD
    {
        [FieldOffset(0)] public ushort EventType;
        [FieldOffset(4)] public int KeyDown;
        [FieldOffset(8)] public ushort Repeat;
        [FieldOffset(10)] public ushort Vk;
        [FieldOffset(12)] public ushort Scan;
        [FieldOffset(14)] public char Ch;
        [FieldOffset(16)] public uint Ctrl;
    }

    static IntPtr conOut = IntPtr.Zero, conIn = IntPtr.Zero;

    static bool WithConsole(int pid, Func<bool> f)
    {
        int cur = pid;
        var seen = new HashSet<int>();
        for (int i = 0; i < 6 && cur > 0 && seen.Add(cur); i++)
        {
            FreeConsole();
            SetConsoleCtrlHandler(IntPtr.Zero, true);
            if (AttachConsole((uint)cur))
            {
                attachedTo = cur;
                try
                {
                    conOut = CreateFileW("CONOUT$", 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                    conIn = CreateFileW("CONIN$", 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                    if (conOut != new IntPtr(-1) && conIn != new IntPtr(-1) && f()) return true;
                }
                catch (Exception e) { Log.W("nod console: " + e.GetType().Name); }
                finally
                {
                    if (conOut != new IntPtr(-1) && conOut != IntPtr.Zero) CloseHandle(conOut);
                    if (conIn != new IntPtr(-1) && conIn != IntPtr.Zero) CloseHandle(conIn);
                    conOut = conIn = IntPtr.Zero;
                    FreeConsole();
                    SetConsoleCtrlHandler(IntPtr.Zero, false);
                }
                cur = Nod.ParentOf(cur);
                continue;
            }
            SetConsoleCtrlHandler(IntPtr.Zero, false);
            if (Pet.Debug)
            {
                string nm;
                try { using var p = System.Diagnostics.Process.GetProcessById(cur); nm = p.ProcessName; } catch { nm = "?"; }
                Log.W($"nod console: no attach to {nm}#{cur} err={Marshal.GetLastWin32Error()}");
            }
            cur = Nod.ParentOf(cur);
        }
        return false;
    }

    static string? Screen()
    {
        if (!GetConsoleScreenBufferInfo(conOut, out var i)) return null;
        int w = i.Window.Right - i.Window.Left + 1, top = i.Window.Top, bottom = i.Window.Bottom;
        if (w <= 0 || bottom < top || w > 2000 || bottom - top > 500) return null;
        var sb = new StringBuilder();
        var buf = new char[w];
        for (int y = top; y <= bottom; y++)
        {
            if (!ReadConsoleOutputCharacterW(conOut, buf, (uint)w, new COORD { X = i.Window.Left, Y = (short)y }, out var n)) return null;
            sb.Append(buf, 0, (int)n).Append('\n');
        }
        return sb.ToString();
    }

    static bool Write((ushort vk, ushort scan, char ch, uint flags)[] keys)
    {
        if (Pet.Debug) Log.W($"nod keys written to {attachedTo}");
        foreach (var k in keys)
        {
            var r = new INPUT_RECORD[2];
            for (int d = 0; d < 2; d++)
                r[d] = new INPUT_RECORD { EventType = 1, KeyDown = d == 0 ? 1 : 0, Repeat = 1, Vk = k.vk, Scan = k.scan, Ch = k.ch, Ctrl = k.flags };
            if (!WriteConsoleInputW(conIn, r, 2, out var n) || n != 2) return false;
            Thread.Sleep(50);
        }
        return true;
    }
}
