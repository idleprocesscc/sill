using System.Diagnostics;
using System.IO;
using System.Text;

namespace Sill;

static class Gone
{
    public sealed record Where(string Home, string Data, string View, string Temp, string Log, string App, string? Exe, bool Real);
    public sealed record Done(List<string> Bad, List<(string Path, bool Dir)> Later, bool AppOk);

    public static Where Here() => new(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        Settings.Dir, Web.Root, Path.GetTempPath(), Sill.Log.PathName, AppContext.BaseDirectory, Environment.ProcessPath, true);

    static string Full(string p) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(p));
    static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    static bool Under(string child, string parent) =>
        child.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
        || child.StartsWith(parent + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    public static bool Safe(string p)
    {
        var d = Full(p);
        if (Path.GetPathRoot(d) is { Length: > 0 } r && Same(Path.TrimEndingDirectorySeparator(r), d)) return false;
        var L = new List<string> { Path.GetTempPath() };
        foreach (var f in new[]
        {
            Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.Desktop, Environment.SpecialFolder.DesktopDirectory,
            Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.Windows,
            Environment.SpecialFolder.Startup, Environment.SpecialFolder.Programs,
        })
            L.Add(Environment.GetFolderPath(f));
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (home.Length > 0) L.Add(Path.Combine(home, "Downloads"));
        foreach (var x in L)
        {
            if (x.Length == 0) continue;
            var s = Full(x);
            if (Same(s, d) || Under(s, d)) return false;
        }
        return true;
    }

    public static bool AppOk(string dir, string? exe)
    {
        try
        {
            var d = Full(dir);
            if (!Path.GetFileName(d).Contains("sill", StringComparison.OrdinalIgnoreCase)) return false;
            if (!File.Exists(Path.Combine(d, "Sill.exe")) || !File.Exists(Path.Combine(d, "Sill.dll"))) return false;
            if (exe != null && (!Same(Path.GetFileName(exe), "Sill.exe") || !Same(Full(Path.GetDirectoryName(exe) ?? ""), d))) return false;
            return Safe(d);
        }
        catch { return false; }
    }

    static void Rm(string p, bool dir)
    {
        if (dir)
        {
            if (!Directory.Exists(p)) return;
            if (!Safe(p)) throw new IOException(p);
            Directory.Delete(p, true);
        }
        else if (File.Exists(p)) File.Delete(p);
    }

    static bool Backed(string path)
    {
        var d = Path.GetDirectoryName(path);
        if (d == null || !Directory.Exists(d)) return false;
        var n = Path.GetFileName(path) + ".sill-bak-";
        return Directory.EnumerateFiles(d).Any(f => Path.GetFileName(f).StartsWith(n, StringComparison.Ordinal));
    }

    public static Done Run(Where w)
    {
        var bad = new List<string>();
        var later = new List<(string, bool)>();
        void Step(string name, Action f)
        {
            try { f(); }
            catch (Exception x) { bad.Add(Pet.T(name) + "：" + x.Message); }
        }
        Step("钩子", () =>
        {
            var why = new List<string>();
            foreach (var e0 in Nod.Plan(false, w.Home))
            {
                var e = e0;
                if (e.New is { } t && t.Trim() == "{}" && !Backed(e.Path)) e = e with { New = null };
                if (Nod.Apply(new[] { e }, keep: false) is { } x) why.Add(x);
            }
            if (why.Count > 0) throw new IOException(string.Join("；", why));
        });
        Step("数据目录", () => Rm(w.Data, true));
        later.Add((w.Data, true));
        Step("缓存", () => Rm(Path.Combine(w.Temp, "sill-out"), true));
        later.Add((w.View, true));
        later.Add((w.Log, false));
        return new Done(bad, later, AppOk(w.App, w.Exe));
    }

    public static string Script(Done r)
    {
        var b = new StringBuilder();
        void L(string s) => b.Append(s).Append("\r\n");
        L("@echo off");
        L("setlocal DisableDelayedExpansion");
        L("set /a n=0");
        L(":wait");
        L("tasklist /fi \"PID eq %SILL_PID%\" /nh 2>nul | find /i \".exe\" >nul");
        L("if errorlevel 1 goto go");
        L("set /a n+=1");
        L("if %n% geq 10 goto go");
        L("ping -n 2 127.0.0.1 >nul");
        L("goto wait");
        L(":go");
        L("set /a n=0");
        L(":again");
        L("set left=0");
        int i = 0;
        foreach (var (_, dir) in r.Later)
        {
            var v = "%SILL_" + i++ + "%";
            if (dir)
            {
                L("if exist \"" + v + "\\\" rd /s /q \"" + v + "\" 2>nul");
                L("if exist \"" + v + "\\\" set left=1");
            }
            else
            {
                L("if exist \"" + v + "\" del /f /q \"" + v + "\" 2>nul");
                L("if exist \"" + v + "\" set left=1");
            }
        }
        if (r.AppOk)
        {
            L("if exist \"%SILL_APP%\\\" rd /s /q \"%SILL_APP%\" 2>nul");
            L("if exist \"%SILL_APP%\\\" set left=1");
        }
        L("if %left%==0 goto done");
        L("set /a n+=1");
        L("if %n% geq 10 goto done");
        L("ping -n 2 127.0.0.1 >nul");
        L("goto again");
        L(":done");
        L("if defined SILL_UP rd \"%SILL_UP%\" 2>nul");
        L("(goto) 2>nul & del \"%~f0\"");
        return b.ToString();
    }

    public static void Leave(Done r, Where w)
    {
        var cmd = Path.Combine(Path.GetTempPath(), "sill-gone-" + Guid.NewGuid().ToString("N")[..8] + ".cmd");
        File.WriteAllText(cmd, Script(r), Encoding.ASCII);
        var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/d /c \"\"" + cmd + "\"\"")
        {
            UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden, WorkingDirectory = Path.GetTempPath(),
        };
        psi.Environment["SILL_PID"] = Environment.ProcessId.ToString();
        for (int i = 0; i < r.Later.Count; i++) psi.Environment["SILL_" + i] = Full(r.Later[i].Path);
        if (r.AppOk)
        {
            var d = Full(w.App);
            psi.Environment["SILL_APP"] = d;
            if (Path.GetDirectoryName(d) is { } up && Path.GetFileName(up).StartsWith("Sill-", StringComparison.OrdinalIgnoreCase) && Safe(up))
                psi.Environment["SILL_UP"] = up;
        }
        Process.Start(psi);
    }

    public static int Exam(string[] a)
    {
        var tmp = Full(Path.GetTempPath());
        if (a.Length < 1) return 1;
        var root = Full(a[0]);
        if (!Under(root, tmp)) return 1;
        var log = new List<string>();
        var enc = new UTF8Encoding(false);
        void Check(string n, bool ok, string d = "") => log.Add((ok ? "PASS " : "FAIL ") + n + (ok || d.Length == 0 ? "" : ": " + d.Replace('\n', ' ')));
        try
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
            Where Make(string tag)
            {
                var r = Path.Combine(root, tag);
                var w = new Where(Path.Combine(r, "home"), Path.Combine(r, "Roaming", "Sill"), Path.Combine(r, "Local", "Sill"),
                    Path.Combine(r, "Temp"), Path.Combine(r, "Temp", "sill.log"), Path.Combine(r, "Sill-0.1.33-win-x64", "Sill"), null, false);
                foreach (var d in new[] { ".claude", ".codex", ".kiro", ".workbuddy" }) Directory.CreateDirectory(Path.Combine(w.Home, d));
                Directory.CreateDirectory(Path.Combine(w.Data, "agent-hooks"));
                File.WriteAllText(Path.Combine(w.Data, "settings.json"), "{}", enc);
                File.WriteAllText(Path.Combine(w.Data, "deepseek-agents.json"), "[]", enc);
                File.WriteAllBytes(Path.Combine(w.Data, "slips.bin"), new byte[] { 1, 2, 3 });
                Directory.CreateDirectory(Path.Combine(w.View, "WebView2", "EBWebView"));
                File.WriteAllText(Path.Combine(w.View, "WebView2", "EBWebView", "Local State"), "x", enc);
                Directory.CreateDirectory(Path.Combine(w.Temp, "sill-out"));
                File.WriteAllText(Path.Combine(w.Temp, "sill-out", "a.png"), "x", enc);
                File.WriteAllText(w.Log, "x", enc);
                File.WriteAllText(Path.Combine(w.Temp, "other.txt"), "keep", enc);
                Directory.CreateDirectory(w.App);
                File.WriteAllText(Path.Combine(w.App, "Sill.exe"), "x", enc);
                File.WriteAllText(Path.Combine(w.App, "Sill.dll"), "x", enc);
                return w;
            }

            var w = Make("a");
            var cp = Path.Combine(w.Home, ".claude", "settings.json");
            var xp = Path.Combine(w.Home, ".codex", "hooks.json");
            var wp = Path.Combine(w.Home, ".workbuddy", "settings.json");
            var kp = Path.Combine(w.Home, ".kiro", "hooks", "sill-nod.json");
            var c0 = "{\r\n  \"model\": \"test\",\r\n  \"hooks\": {\r\n    \"PermissionRequest\": [\r\n      {\"matcher\": \"\", \"hooks\": [{\"type\": \"command\", \"command\": \"echo other\"}]}\r\n    ]\r\n  }\r\n}\r\n";
            var w0 = "{\n  \"autoLaunchDefaultApplied\": true\n}\n";
            File.WriteAllText(cp, c0, enc);
            File.WriteAllText(wp, w0, enc);
            var on = Nod.Plan(true, w.Home);
            Check("install plans four", on.Count == 4, "edits=" + on.Count);
            Check("install writes", Nod.Apply(on) == null);
            var bak = Directory.GetFiles(w.Home, "*.sill-bak-*", SearchOption.AllDirectories);
            Check("install backs up existing", bak.Length == 2, "backups=" + bak.Length);
            var r = Run(w);
            Check("no failed steps", r.Bad.Count == 0, string.Join("; ", r.Bad));
            Check("claude restored byte for byte", File.Exists(cp) && File.ReadAllText(cp) == c0, File.Exists(cp) ? File.ReadAllText(cp) : "missing");
            Check("workbuddy restored byte for byte", File.Exists(wp) && File.ReadAllText(wp) == w0, File.Exists(wp) ? File.ReadAllText(wp) : "missing");
            Check("codex file Sill created is gone", !File.Exists(xp));
            Check("kiro file is gone", !File.Exists(kp));
            Check("backups kept", bak.All(File.Exists));
            Check("no new backups", Directory.GetFiles(w.Home, "*.sill-bak-*", SearchOption.AllDirectories).Length == bak.Length);
            Check("data dir gone", !Directory.Exists(w.Data));
            Check("sill-out gone", !Directory.Exists(Path.Combine(w.Temp, "sill-out")));
            Check("other temp kept", File.Exists(Path.Combine(w.Temp, "other.txt")));
            Check("app dir accepted", r.AppOk);
            Check("later has webview and log", r.Later.Any(x => Same(x.Path, w.View)) && r.Later.Any(x => Same(x.Path, w.Log)));
            var s = Script(r);
            File.WriteAllText(Path.Combine(root, "gone.cmd"), s, Encoding.ASCII);
            Check("script is ascii", s.All(ch => ch < 128));
            Check("script holds no paths", !s.Contains(root, StringComparison.OrdinalIgnoreCase));
            foreach (var (p, dir) in r.Later) Rm(p, dir);
            Rm(w.App, true);
            Check("webview gone", !Directory.Exists(w.View));
            Check("log gone", !File.Exists(w.Log));
            Check("app gone", !Directory.Exists(w.App));

            var bare = Path.Combine(root, "desk");
            Directory.CreateDirectory(bare);
            File.WriteAllText(Path.Combine(bare, "Sill.exe"), "x", enc);
            File.WriteAllText(Path.Combine(bare, "Sill.dll"), "x", enc);
            Check("folder not named sill is refused", !AppOk(bare, null));
            var only = Path.Combine(root, "Sill-only-exe");
            Directory.CreateDirectory(only);
            File.WriteAllText(Path.Combine(only, "Sill.exe"), "x", enc);
            Check("folder without Sill.dll is refused", !AppOk(only, null));
            var good = Path.Combine(root, "c", "Sill");
            Directory.CreateDirectory(good);
            File.WriteAllText(Path.Combine(good, "Sill.exe"), "x", enc);
            File.WriteAllText(Path.Combine(good, "Sill.dll"), "x", enc);
            Check("running exe in that folder is accepted", AppOk(good, Path.Combine(good, "Sill.exe")));
            Check("running exe elsewhere is refused", !AppOk(good, Path.Combine(root, "x", "Sill.exe")));
            Check("drive root is not safe", !Safe(Path.GetPathRoot(root)!));
            Check("profile is not safe", !Safe(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)));

            var w2 = Make("b");
            var c2 = Path.Combine(w2.Home, ".claude", "settings.json");
            File.WriteAllText(c2, c0, enc);
            Nod.Apply(Nod.Plan(true, w2.Home));
            FileStream? hold = null;
            if (OperatingSystem.IsWindows()) hold = new FileStream(Path.Combine(w2.Data, "slips.bin"), FileMode.Open, FileAccess.Read, FileShare.None);
            else File.SetUnixFileMode(Path.GetDirectoryName(w2.Data)!, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            Done r2;
            try { r2 = Run(w2); }
            finally
            {
                hold?.Dispose();
                if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(Path.GetDirectoryName(w2.Data)!, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
            Check("locked data dir is reported", r2.Bad.Count == 1 && r2.Bad[0].StartsWith(Pet.T("数据目录")), string.Join("; ", r2.Bad));
            Check("hooks still removed", File.ReadAllText(c2) == c0);
            Check("cache still removed", !Directory.Exists(Path.Combine(w2.Temp, "sill-out")));
            Check("data dir still queued for after exit", r2.Later.Any(x => Same(x.Path, w2.Data)));
        }
        catch (Exception x) { Check("exam ran", false, x.ToString()); }
        File.WriteAllLines(Path.Combine(tmp, "sill-uninst-exam.txt"), log);
        foreach (var l in log) Console.WriteLine(l);
        return log.All(x => x.StartsWith("PASS")) ? 0 : 1;
    }
}
