using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Sill;

sealed partial class Nod
{
    public const double WAIT = 90.0;
    public const int LIMIT = 120;
    public const double KEEP = 14400.0;
    public sealed record Ask(int Id, string App, string Text, int Pid)
    {
        public string Thing { get; init; } = "";
    }
    public sealed record Edit(string Path, string? Old, string? New, string Who);

    static readonly JsonSerializerOptions JsonOpts = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public Action<Ask>? OnAsk;
    public Action<int>? OnGone;

    readonly object gate = new();
    readonly Dictionary<int, string> told = new();
    readonly HashSet<int> live = new();
    readonly HashSet<int> freed = new();

    public bool LetGo(int id)
    {
        lock (gate) return freed.Contains(id);
    }
    TcpListener? listener;
    CancellationTokenSource? stop;
    string key = "";
    int n;
    public bool On => listener != null;
    public static string InfoPath => Path.Combine(Settings.Dir, "nod.json");

    public bool Start()
    {
        if (listener != null) return true;
        try
        {
            Directory.CreateDirectory(Settings.Dir);
            var k = RandomNumberGenerator.GetBytes(32);
            key = Convert.ToHexString(k).ToLowerInvariant();
            var L = new TcpListener(IPAddress.Loopback, 0);
            L.Start();
            listener = L;
            stop = new CancellationTokenSource();
            int port = ((IPEndPoint)L.LocalEndpoint).Port;
            var info = JsonSerializer.Serialize(new { port, key }, JsonOpts);
            var tmp = InfoPath + ".tmp";
            File.WriteAllText(tmp, info, new UTF8Encoding(false));
            File.Move(tmp, InfoPath, true);
            _ = AcceptLoopAsync(L, stop.Token);
            return true;
        }
        catch (Exception e)
        {
            Log.W("nod start: " + e.Message);
            try { listener?.Stop(); } catch { }
            listener = null;
            stop?.Dispose();
            stop = null;
            return false;
        }
    }

    public void Stop()
    {
        TcpListener? L;
        CancellationTokenSource? c;
        lock (gate)
        {
            L = listener;
            c = stop;
            listener = null;
            stop = null;
            foreach (var id in live) told[id] = "drop";
        }
        try { c?.Cancel(); } catch { }
        try { L?.Stop(); } catch { }
        try { if (File.Exists(InfoPath)) File.Delete(InfoPath); } catch { }
        c?.Dispose();
    }

    public void Answer(int id, string a)
    {
        lock (gate)
            if (live.Contains(id)) told[id] = a;
    }

    async Task AcceptLoopAsync(TcpListener L, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            TcpClient c;
            try { c = await L.AcceptTcpClientAsync(ct).ConfigureAwait(false); }
            catch { break; }
            _ = Task.Run(() => Serve(c), CancellationToken.None);
        }
    }

    void Serve(TcpClient c)
    {
        int id = 0;
        try
        {
            using (c)
            {
                c.ReceiveTimeout = 5000;
                c.SendTimeout = 5000;
                var s = c.GetStream();
                var all = new List<byte>();
                var buf = new byte[65536];
                int headEnd = -1, want = -1;
                while (true)
                {
                    int r = s.Read(buf, 0, buf.Length);
                    if (r <= 0) return;
                    for (int i = 0; i < r; i++) all.Add(buf[i]);
                    if (all.Count > 1_100_000) { Reply(s, 413); return; }
                    if (headEnd < 0)
                    {
                        for (int i = 0; i + 3 < all.Count; i++)
                        {
                            if (all[i] != 13 || all[i + 1] != 10 || all[i + 2] != 13 || all[i + 3] != 10) continue;
                            headEnd = i;
                            break;
                        }
                        if (headEnd >= 0)
                        {
                            var head0 = Encoding.ASCII.GetString(all.ToArray(), 0, headEnd);
                            var line0 = head0.Split("\r\n")[0].Split(' ');
                            if (line0.Length < 2) { Reply(s, 400); return; }
                            var lens = head0.Split("\r\n").Skip(1)
                                .Select(x => x.Split(':', 2))
                                .Where(x => x.Length == 2 && x[0].Trim().Equals("content-length", StringComparison.OrdinalIgnoreCase));
                            if (!int.TryParse(lens.Select(x => x[1].Trim()).FirstOrDefault(), out want) || want < 0 || want > 1_000_000)
                            {
                                Reply(s, 411);
                                return;
                            }
                        }
                    }
                    if (headEnd >= 0 && all.Count >= headEnd + 4 + want) break;
                }

                var head = Encoding.ASCII.GetString(all.ToArray(), 0, headEnd);
                var lines = head.Split("\r\n");
                var first = lines[0].Split(' ');
                if (first.Length < 2) { Reply(s, 400); return; }
                var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 1; i < lines.Length; i++)
                {
                    var p = lines[i].Split(':', 2);
                    if (p.Length == 2) headers[p[0].Trim()] = p[1].Trim();
                }
                var gotKey = headers.GetValueOrDefault("x-sill-key") ?? "";
                if (key.Length == 0 || !Same(gotKey, key))
                {
                    Reply(s, 403);
                    return;
                }

                var target = first[1];
                var qs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                int qm = target.IndexOf('?');
                if (qm >= 0)
                    foreach (var kv in target[(qm + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries))
                    {
                        var p = kv.Split('=', 2);
                        qs[Uri.UnescapeDataString(p[0])] = p.Length > 1 ? Uri.UnescapeDataString(p[1].Replace('+', ' ')) : "";
                    }
                var app = qs.GetValueOrDefault("from") ?? "";
                int.TryParse(qs.GetValueOrDefault("pid"), out var pid);
                if (app is not ("claude" or "codex" or "kiro" or "dsh" or "workbuddy")) { Reply(s, 400); return; }

                var body = all.GetRange(headEnd + 4, want).ToArray();
                using var doc = JsonDocument.Parse(body);
                var j = doc.RootElement;
                if (j.ValueKind != JsonValueKind.Object) { Reply(s, 400); return; }
                var tool = S(j, "tool_name") ?? "";
                if (tool is "AskUserQuestion" or "ExitPlanMode") { Reply(s, 204); return; }

                lock (gate)
                {
                    id = ++n;
                    live.Add(id);
                }
                int agent = AgentPid(pid);
                var a = new Ask(id, app, What(app, j), agent) { Thing = Thing(j) };
                bool hold = Held(app);
                if (!hold)
                {
                    Reply(s, 204);
                    try { c.Client.Shutdown(SocketShutdown.Both); } catch { }
                }
                OnAsk?.Invoke(a);

                var seen = Probe(app, j);
                var sw = Stopwatch.StartNew();
                while (sw.Elapsed.TotalSeconds < KEEP)
                {
                    string? t;
                    lock (gate) told.TryGetValue(id, out t);
                    if (hold)
                    {
                        if (t is "allow" or "deny")
                        {
                            Reply(s, 200, Out(app, t));
                            break;
                        }
                        if (t is "pass" or "drop" || sw.Elapsed.TotalSeconds > WAIT)
                        {
                            Reply(s, 204);
                            try { c.Client.Shutdown(SocketShutdown.Both); } catch { }
                            hold = false;
                            lock (gate)
                            {
                                freed.Add(id);
                                if (t != "drop") told.Remove(id);
                            }
                            if (app == "dsh") break;
                        }
                        else
                        {
                            try
                            {
                                if (c.Client.Poll(0, SelectMode.SelectRead) && c.Client.Available == 0) break;
                            }
                            catch { break; }
                        }
                    }
                    else if (t == "drop") break;
                    if (seen()) break;
                    if (agent > 0 && !Alive(agent)) break;
                    Thread.Sleep(hold ? 100 : 250);
                }

                lock (gate)
                {
                    told.Remove(id);
                    live.Remove(id);
                    freed.Remove(id);
                }
                OnGone?.Invoke(id);
            }
        }
        catch (Exception e)
        {
            if (id > 0)
            {
                lock (gate)
                {
                    told.Remove(id);
                    live.Remove(id);
                }
                try { OnGone?.Invoke(id); } catch { }
            }
            try { Log.W("nod request: " + e.Message); } catch { }
        }
    }

    static bool Same(string a, string b)
    {
        var x = Encoding.UTF8.GetBytes(a);
        var y = Encoding.UTF8.GetBytes(b);
        return x.Length == y.Length && x.Length > 0 && CryptographicOperations.FixedTimeEquals(x, y);
    }

    static void Reply(NetworkStream s, int code, string body = "")
    {
        try
        {
            var b = Encoding.UTF8.GetBytes(body);
            var reason = code switch { 200 => "OK", 204 => "No Content", 400 => "Bad Request", 403 => "Forbidden", 411 => "Length Required", 413 => "Payload Too Large", _ => "No" };
            var head = $"HTTP/1.1 {code} {reason}\r\nContent-Type: application/json\r\nContent-Length: {b.Length}\r\nConnection: close\r\n\r\n";
            var h = Encoding.ASCII.GetBytes(head);
            s.Write(h, 0, h.Length);
            if (code == 200 && b.Length > 0) s.Write(b, 0, b.Length);
            s.Flush();
        }
        catch { }
    }

    public static string Out(string app, string decision)
    {
        bool allow = decision == "allow";
        if (app == "dsh")
            return new JsonObject { ["decision"] = allow ? "allow" : "deny" }.ToJsonString(JsonOpts);
        var d = new JsonObject { ["behavior"] = allow ? "allow" : "deny" };
        if (!allow) d["message"] = "The user declined this on the desktop (Sill).";
        var h = new JsonObject { ["decision"] = d };
        if (app != "kiro") h["hookEventName"] = "PermissionRequest";
        return new JsonObject { ["hookSpecificOutput"] = h }.ToJsonString(JsonOpts);
    }

    static string? S(JsonElement? o, string k)
    {
        if (o is null || o.Value.ValueKind != JsonValueKind.Object || !o.Value.TryGetProperty(k, out var v) || v.ValueKind != JsonValueKind.String) return null;
        var s = v.GetString();
        return string.IsNullOrWhiteSpace(s) ? null : s;
    }

    static string? First(JsonElement? o, string k)
    {
        if (o is null || o.Value.ValueKind != JsonValueKind.Object || !o.Value.TryGetProperty(k, out var v) || v.ValueKind != JsonValueKind.Array) return null;
        foreach (var x in v.EnumerateArray())
            if (x.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(x.GetString())) return x.GetString();
        return null;
    }

    static JsonElement? O(JsonElement o, string k) =>
        o.ValueKind == JsonValueKind.Object && o.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Object ? v : null;

    public static string What(string app, JsonElement j)
    {
        var t = S(j, "tool_name") ?? "";
        var i = O(j, "tool_input");
        var pm = O(j, "permission");
        var lt = t.ToLowerInvariant();
        bool shell = new[] { "bash", "shell", "exec", "command", "terminal", "powershell" }.Any(lt.Contains);
        var cmd = S(i, "command") ?? S(i, "cmd") ?? S(pm, "command");
        var path = S(i, "file_path") ?? S(i, "notebook_path") ?? S(i, "path") ?? First(i, "paths") ?? First(pm, "paths");
        var url = S(i, "url") ?? S(pm, "resource");
        string v, x;
        if (app == "dsh")
        {
            var dr = O(j, "display_reason");
            var m = dr != null ? (S(dr, Pet.CurrentLang) ?? S(dr, "zh") ?? S(dr, "en")) : S(j, "display_reason");
            m ??= S(j, "reason");
            v = "想用";
            x = m ?? t;
        }
        else if (cmd != null && (shell || path == null))
        {
            v = "想运行";
            x = cmd;
        }
        else if (path != null)
        {
            bool read = new[] { "read", "glob", "grep", "ls", "list", "search", "view" }.Any(lt.Contains)
                || (S(pm, "capability") ?? "").Contains("read", StringComparison.OrdinalIgnoreCase);
            v = read ? "想读文件" : "想改文件";
            x = Tilde(path);
        }
        else if (url != null)
        {
            v = "想上网";
            x = url;
        }
        else
        {
            v = "想用";
            x = t;
            var m = S(i, "query") ?? S(i, "pattern") ?? S(i, "description") ?? S(i, "prompt");
            if (m != null) x += " " + m;
        }
        x = Regex.Replace(x, @"\s+", " ").Trim();
        var si = new StringInfo(x);
        if (si.LengthInTextElements > 1200) x = si.SubstringByTextElements(0, 800) + "…" + si.SubstringByTextElements(si.LengthInTextElements - 300);
        return Name(app) + Pet.T(v) + "\n" + x;
    }

    public static bool Held(string app) => app is "claude" or "dsh" or "workbuddy";

    public static string Name(string app) => app switch { "claude" => "Claude Code", "codex" => "Codex", "kiro" => "Kiro", "dsh" => "DeepSeek", "workbuddy" => "WorkBuddy", _ => app };

    public static string Thing(JsonElement j)
    {
        var i = O(j, "tool_input");
        var pm = O(j, "permission");
        return S(i, "command") ?? S(i, "cmd") ?? S(pm, "command") ?? S(i, "file_path") ?? S(i, "path") ?? First(i, "paths")
            ?? S(i, "url") ?? S(pm, "resource") ?? "";
    }

    static Func<bool> Probe(string app, JsonElement j)
    {
        static long? Size(string p) { try { return File.Exists(p) ? new FileInfo(p).Length : null; } catch { return null; } }
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (app == "kiro")
        {
            var sid = S(j, "session_id");
            if (sid == null || !sid.StartsWith("sess_", StringComparison.Ordinal) || sid.IndexOfAny(new[] { '/', '\\', '.' }) >= 0) return () => false;
            string? f = null;
            try
            {
                var root = Path.Combine(home, ".kiro", "sessions");
                if (Directory.Exists(root))
                    f = Directory.EnumerateDirectories(root).Select(d => Path.Combine(d, sid, "messages.jsonl")).FirstOrDefault(File.Exists);
            }
            catch { }
            if (f == null || Size(f) is not { } at0) return () => false;
            long at = at0;
            var rest = new List<byte>();
            return () =>
            {
                try
                {
                    using var h = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    if (h.Length <= at) return false;
                    h.Seek(at, SeekOrigin.Begin);
                    var buf = new byte[h.Length - at];
                    int r = h.Read(buf, 0, buf.Length);
                    at += r;
                    rest.AddRange(buf.AsSpan(0, r).ToArray());
                    int nl;
                    while ((nl = rest.IndexOf(10)) >= 0)
                    {
                        var line = rest.GetRange(0, nl).ToArray();
                        rest.RemoveRange(0, nl + 1);
                        try
                        {
                            using var d = JsonDocument.Parse(line);
                            if (d.RootElement.TryGetProperty("payload", out var p) && p.ValueKind == JsonValueKind.Object
                                && p.TryGetProperty("type", out var ty) && ty.GetString() is "interaction_resolved" or "turn_end")
                                return true;
                        }
                        catch { }
                    }
                }
                catch { }
                return false;
            };
        }
        var tp = S(j, "transcript_path");
        if (tp == null) return () => false;
        var t0 = Stopwatch.StartNew();
        long? b = app == "codex" ? Size(tp) : null;
        return () =>
        {
            if (b == null)
            {
                if (t0.Elapsed.TotalSeconds > 1) b = Size(tp);
                return false;
            }
            return Size(tp) is { } z && z > b;
        };
    }

    static bool Alive(int pid)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            return !p.HasExited;
        }
        catch { return false; }
    }

    static readonly HashSet<string> Shells = new(StringComparer.OrdinalIgnoreCase)
        { "cmd", "powershell", "pwsh", "bash", "sh", "conhost", "OpenConsole" };

    static int AgentPid(int pid)
    {
        int cur = pid;
        var seen = new HashSet<int>();
        for (int i = 0; i < 6 && cur > 0 && seen.Add(cur); i++)
        {
            string name;
            try { using var p = Process.GetProcessById(cur); name = p.ProcessName; }
            catch { return pid; }
            if (!Shells.Contains(name)) return cur;
            cur = ParentOf(cur);
        }
        return pid;
    }

    static string Tilde(string p)
    {
        var h = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (p.Length > h.Length && p.StartsWith(h, StringComparison.OrdinalIgnoreCase) && (p[h.Length] == '\\' || p[h.Length] == '/'))
            return "~" + p[h.Length..];
        return p;
    }

    static string ExePath()
    {
        var p = Environment.ProcessPath ?? "";
        if (Path.GetFileNameWithoutExtension(p).Equals("Sill", StringComparison.OrdinalIgnoreCase)) return p;
        var alt = Path.Combine(AppContext.BaseDirectory, "Sill.exe");
        return File.Exists(alt) ? alt : p;
    }

    static string Entry(string app)
    {
        var exe = ExePath();
        if (app == "claude")
            return "{\"matcher\": \"\", \"hooks\": [{\"type\": \"command\", \"command\": " + JsonSerializer.Serialize(exe, JsonOpts)
                + ", \"args\": [\"--nod\", \"claude\"], \"timeout\": " + LIMIT + "}]}";
        if (app == "workbuddy")
        {
            var sh = "'" + exe.Replace("'", "'\\''") + "'";
            var wc = JsonSerializer.Serialize(sh + " --nod workbuddy", JsonOpts);
            return "{\"hooks\": [{\"type\": \"command\", \"command\": " + wc + ", \"timeout\": " + LIMIT + "}]}";
        }
        var c = JsonSerializer.Serialize("\"" + exe + "\" --nod " + app, JsonOpts);
        return "{\"matcher\": \"\", \"hooks\": [{\"type\": \"command\", \"command\": " + c + ", \"timeout\": " + LIMIT + "}]}";
    }

    static string KiroFile()
    {
        var c = JsonSerializer.Serialize("\"" + ExePath() + "\" --nod kiro", JsonOpts);
        return "{\n  \"version\": \"v1\",\n  \"hooks\": [\n    {\n      \"name\": \"Sill nod\",\n"
            + "      \"description\": \"Ask on the desktop pet before Kiro's own prompt (added by Sill; turn it off from Sill's menu)\",\n"
            + "      \"trigger\": \"PermissionRequest\",\n"
            + "      \"action\": { \"type\": \"command\", \"command\": " + c + " },\n"
            + "      \"timeout\": " + LIMIT + "\n    }\n  ]\n}\n";
    }

    static bool IsMineEntry(JsonElement entry)
    {
        if (entry.ValueKind != JsonValueKind.Object || !entry.TryGetProperty("hooks", out var hooks) || hooks.ValueKind != JsonValueKind.Array) return false;
        foreach (var h in hooks.EnumerateArray())
        {
            if (h.ValueKind != JsonValueKind.Object || !h.TryGetProperty("type", out var ty) || ty.ValueKind != JsonValueKind.String || ty.GetString() != "command") continue;
            if (h.TryGetProperty("args", out var args) && args.ValueKind == JsonValueKind.Array)
                foreach (var a in args.EnumerateArray())
                    if (a.ValueKind == JsonValueKind.String && a.GetString() == "--nod") return true;
            if (h.TryGetProperty("command", out var c) && c.ValueKind == JsonValueKind.String)
                if (Regex.IsMatch(c.GetString() ?? "", @"(^|\s|[""'])--nod(\s|[""']|$)")) return true;
        }
        return false;
    }

    static bool HasMine(string t)
    {
        try
        {
            using var d = JsonDocument.Parse(t);
            var r = d.RootElement;
            if (r.ValueKind != JsonValueKind.Object || !r.TryGetProperty("hooks", out var hooks) || hooks.ValueKind != JsonValueKind.Object) return false;
            if (!hooks.TryGetProperty("PermissionRequest", out var pr) || pr.ValueKind != JsonValueKind.Array) return false;
            foreach (var e in pr.EnumerateArray()) if (IsMineEntry(e)) return true;
        }
        catch { }
        return false;
    }

    static bool HasPermissionArray(string t)
    {
        try
        {
            using var d = JsonDocument.Parse(t);
            var r = d.RootElement;
            return r.ValueKind == JsonValueKind.Object && r.TryGetProperty("hooks", out var hooks) && hooks.ValueKind == JsonValueKind.Object
                && hooks.TryGetProperty("PermissionRequest", out var pr) && pr.ValueKind == JsonValueKind.Array && pr.GetArrayLength() > 0;
        }
        catch { return false; }
    }

    static void Ws(string u, ref int i)
    {
        while (i < u.Length && u[i] is ' ' or '\t' or '\r' or '\n') i++;
    }

    static bool Skip(string u, ref int i)
    {
        Ws(u, ref i);
        if (i >= u.Length) return false;
        if (u[i] == '"')
        {
            i++;
            while (i < u.Length)
            {
                if (u[i] == '\\') { i += 2; continue; }
                if (u[i] == '"') { i++; return true; }
                i++;
            }
            return false;
        }
        if (u[i] is '{' or '[')
        {
            int d = 0;
            while (i < u.Length)
            {
                char c = u[i];
                if (c == '"') { if (!Skip(u, ref i)) return false; continue; }
                if (c is '{' or '[') d++;
                else if (c is '}' or ']') { d--; if (d == 0) { i++; return true; } }
                i++;
            }
            return false;
        }
        while (i < u.Length && u[i] is not (',' or '}' or ']' or '\t' or '\n' or '\r' or ' ')) i++;
        return true;
    }

    static (int vs, int ve, int ks)? Member(string u, int o, string key)
    {
        int i = o + 1;
        while (true)
        {
            Ws(u, ref i);
            if (i >= u.Length || u[i] != '"') return null;
            int ks = i;
            if (!Skip(u, ref i)) return null;
            var name = u[(ks + 1)..(i - 1)];
            Ws(u, ref i);
            if (i >= u.Length || u[i] != ':') return null;
            i++;
            Ws(u, ref i);
            int vs = i;
            if (!Skip(u, ref i)) return null;
            if (name == key) return (vs, i, ks);
            Ws(u, ref i);
            if (i >= u.Length || u[i] != ',') return null;
            i++;
        }
    }

    static List<(int s, int e)> Items(string u, int a)
    {
        int i = a + 1;
        var L = new List<(int, int)>();
        Ws(u, ref i);
        if (i < u.Length && u[i] == ']') return L;
        while (true)
        {
            Ws(u, ref i);
            int s = i;
            if (!Skip(u, ref i)) return L;
            L.Add((s, i));
            Ws(u, ref i);
            if (i >= u.Length || u[i] != ',') return L;
            i++;
        }
    }

    static string Indent(string u, int at)
    {
        int s = at;
        while (s > 0 && u[s - 1] != '\n') s--;
        int e = s;
        while (e < u.Length && (u[e] == ' ' || u[e] == '\t')) e++;
        return u[s..e];
    }

    static bool Empty(string u, int at)
    {
        int i = at + 1;
        Ws(u, ref i);
        return i < u.Length && (u[i] == '}' || u[i] == ']');
    }

    static string? Add(string t, string e)
    {
        string u = t;
        var nl = t.Contains("\r\n") ? "\r\n" : "\n";
        int r = 0;
        Ws(u, ref r);
        if (r >= u.Length || u[r] != '{') return null;
        void Put(int o, Func<string?, string> item)
        {
            int i = o + 1;
            Ws(u, ref i);
            var gap = u[(o + 1)..i];
            if (i < u.Length && (u[i] == '}' || u[i] == ']'))
            {
                var p = Indent(u, o);
                u = u[..(o + 1)] + nl + p + "  " + item(p + "  ") + nl + p + u[i..];
            }
            else
            {
                string? ind = null;
                int ln = gap.LastIndexOf('\n');
                if (ln >= 0) ind = gap[(ln + 1)..];
                u = u[..i] + item(ind) + "," + gap + u[i..];
            }
        }
        string Pr(string? d) => d == null ? "\"PermissionRequest\": [" + e + "]" : "\"PermissionRequest\": [" + nl + d + "  " + e + nl + d + "]";
        var H = Member(u, r, "hooks");
        if (H is { } h)
        {
            int hs = h.vs;
            if (u[hs] != '{') return null;
            var P = Member(u, hs, "PermissionRequest");
            if (P is { } p)
            {
                if (u[p.vs] != '[') return null;
                Put(p.vs, _ => e);
            }
            else Put(hs, d => Pr(d));
        }
        else Put(r, d => d == null ? "\"hooks\": {" + Pr(null) + "}" : "\"hooks\": {" + nl + d + "  " + Pr(d + "  ") + nl + d + "}");
        return HasPermissionArray(u) ? u : null;
    }

    static void Cut(ref string u, int o, int ks, int ve)
    {
        int i = ve;
        Ws(u, ref i);
        if (i < u.Length && u[i] == ',')
        {
            int b = i + 1;
            Ws(u, ref b);
            u = u.Remove(ks, b - ks);
            return;
        }
        int k = ks;
        while (k > o + 1 && u[k - 1] is '\t' or '\n' or '\r' or ' ') k--;
        if (u[k - 1] == ',') { u = u.Remove(k - 1, ve - (k - 1)); return; }
        u = u.Remove(o + 1, i - (o + 1));
    }

    static string? Drop(string t)
    {
        string u = t;
        int r = 0;
        Ws(u, ref r);
        if (r >= u.Length || u[r] != '{') return t;
        var H = Member(u, r, "hooks");
        if (H is not { } h || u[h.vs] != '{') return t;
        var P = Member(u, h.vs, "PermissionRequest");
        if (P is not { } p || u[p.vs] != '[') return t;
        var L = Items(u, p.vs);
        var mine = new List<(int s, int e)>();
        foreach (var x in L)
        {
            try
            {
                using var d = JsonDocument.Parse(u[x.s..x.e]);
                if (IsMineEntry(d.RootElement)) mine.Add(x);
            }
            catch { }
        }
        if (mine.Count == 0) return t;
        if (mine.Count == L.Count)
        {
            Cut(ref u, h.vs, p.ks, p.ve);
            if (Empty(u, h.vs))
            {
                var H2 = Member(u, r, "hooks");
                if (H2 is { } h2) Cut(ref u, r, h2.ks, h2.ve);
            }
        }
        else
            for (int i = mine.Count - 1; i >= 0; i--) Cut(ref u, p.vs, mine[i].s, mine[i].e);
        try { using var d = JsonDocument.Parse(u); } catch { return null; }
        return HasMine(u) ? null : u;
    }

    static string? Read(string path, out bool existed)
    {
        existed = File.Exists(path);
        if (!existed) return null;
        try { return File.ReadAllText(path); }
        catch { return null; }
    }

    public static List<Edit> Plan(bool on, string? home = null)
    {
        home ??= Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var E = new List<Edit>();
        foreach (var (app, dir, file, who) in new[]
        {
            ("claude", ".claude", "settings.json", "Claude Code"),
            ("codex", ".codex", "hooks.json", "Codex"),
            ("workbuddy", ".workbuddy", "settings.json", "WorkBuddy"),
        })
        {
            var d = Path.Combine(home, dir);
            if (!Directory.Exists(d)) continue;
            var u = Path.Combine(d, file);
            var o = Read(u, out bool existed);
            if (existed && o == null) continue;
            if (on)
            {
                if (o != null && HasMine(o)) continue;
                var t = Add(o ?? "{}\n", Entry(app));
                if (t != null) E.Add(new Edit(u, o, t, who));
            }
            else if (o != null && HasMine(o))
            {
                var t = Drop(o);
                if (t != null && t != o) E.Add(new Edit(u, o, t, who));
            }
        }
        var kd = Path.Combine(home, ".kiro");
        if (Directory.Exists(kd))
        {
            var u = Path.Combine(kd, "hooks", "sill-nod.json");
            var o = Read(u, out bool existed);
            if (on)
            {
                var t = KiroFile();
                if (!existed || o != t) E.Add(new Edit(u, o, t, "Kiro"));
            }
            else if (existed && o != null && o.Contains("--nod", StringComparison.Ordinal) && o.Contains("\"Sill nod\"", StringComparison.Ordinal))
                E.Add(new Edit(u, o, null, "Kiro"));
        }
        return E;
    }

    static string ShowPath(string p, string home)
    {
        if (p.Length > home.Length && p.StartsWith(home, StringComparison.OrdinalIgnoreCase) && (p[home.Length] == '\\' || p[home.Length] == '/'))
            return "~" + p[home.Length..];
        return p;
    }

    public static string Diff(IEnumerable<Edit> E, string? home = null)
    {
        home ??= Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var sb = new StringBuilder();
        var nl = Environment.NewLine;
        var firstEdit = true;
        foreach (var e in E)
        {
            if (!firstEdit) sb.Append(nl);
            firstEdit = false;
            var a = (e.Old ?? "").Split('\n').Select(x => x.TrimEnd('\r')).ToArray();
            var b = (e.New ?? "").Split('\n').Select(x => x.TrimEnd('\r')).ToArray();
            int i = 0, j = 0;
            while (i < a.Length && i < b.Length && a[i] == b[i]) i++;
            while (j < a.Length - i && j < b.Length - i && a[a.Length - 1 - j] == b[b.Length - 1 - j]) j++;
            var head = e.Old == null ? Pet.T("（新文件）") : e.New == null ? Pet.T("（删掉）") : "@@ " + (i + 1);
            sb.Append("── ").Append(e.Who).Append("  ").Append(ShowPath(e.Path, home)).Append("  ").Append(head).Append(nl);
            for (int x = Math.Max(0, i - 2); x < i; x++) sb.Append("  ").Append(a[x]).Append(nl);
            if (e.Old != null)
                for (int x = i; x < a.Length - j; x++) sb.Append("- ").Append(a[x]).Append(nl);
            if (e.New != null)
                for (int x = i; x < b.Length - j; x++) sb.Append("+ ").Append(b[x]).Append(nl);
            for (int x = a.Length - j; x < Math.Min(a.Length, a.Length - j + 2); x++) sb.Append("  ").Append(a[x]).Append(nl);
        }
        return sb.ToString();
    }

    public static string? Apply(IEnumerable<Edit> E, bool keep = true)
    {
        var tag = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        foreach (var e in E)
        {
            string? tmp = null;
            try
            {
                if (keep && e.Old != null && e.Who != "Sill")
                {
                    var b = e.Path + ".sill-bak-" + tag;
                    int n = 2;
                    while (File.Exists(b)) b = e.Path + ".sill-bak-" + tag + "-" + n++;
                    File.Copy(e.Path, b);
                }
                if (e.New != null)
                {
                    var d = Path.GetDirectoryName(e.Path)!;
                    Directory.CreateDirectory(d);
                    tmp = e.Path + ".sill-tmp-" + Guid.NewGuid().ToString("N");
                    File.WriteAllText(tmp, e.New, new UTF8Encoding(false));
                    File.Move(tmp, e.Path, true);
                    tmp = null;
                }
                else if (File.Exists(e.Path)) File.Delete(e.Path);
            }
            catch (Exception x)
            {
                if (tmp != null) { try { File.Delete(tmp); } catch { } }
                return e.Path + "：" + x.Message;
            }
        }
        return null;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct PROCESSENTRY32
    {
        public uint dwSize, cntUsage, th32ProcessID;
        public IntPtr th32DefaultHeapID;
        public uint th32ModuleID, cntThreads, th32ParentProcessID;
        public int pcPriClassBase;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szExeFile;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool Process32First(IntPtr h, ref PROCESSENTRY32 e);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool Process32Next(IntPtr h, ref PROCESSENTRY32 e);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool CloseHandle(IntPtr h);

    public static int ParentOf(int pid)
    {
        var h = CreateToolhelp32Snapshot(2, 0);
        if (h == new IntPtr(-1)) return 0;
        try
        {
            var e = new PROCESSENTRY32 { dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32>() };
            if (!Process32First(h, ref e)) return 0;
            do
            {
                if (e.th32ProcessID == pid) return (int)e.th32ParentProcessID;
            } while (Process32Next(h, ref e));
        }
        finally { CloseHandle(h); }
        return 0;
    }

    static bool TryFocus(int pid)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            p.Refresh();
            var h = p.MainWindowHandle;
            if (h == IntPtr.Zero) return false;
            if (Native.IsIconic(h)) Native.ShowWindow(h, 9);
            return Native.SetForegroundWindow(h);
        }
        catch { return false; }
    }

    public static void Bring(int pid, string app)
    {
        if (app is "kiro" or "codex" or "claude" && NodPress.Window(pid) is var cw && cw != IntPtr.Zero)
        {
            if (Native.IsIconic(cw)) Native.ShowWindow(cw, 9);
            if (Native.SetForegroundWindow(cw)) return;
        }
        int cur = pid;
        var seen = new HashSet<int>();
        for (int i = 0; i < 10 && cur > 0 && seen.Add(cur); i++)
        {
            if (TryFocus(cur)) return;
            cur = ParentOf(cur);
        }
        var names = app switch
        {
            "dsh" => new[] { "DeepSeek Harness" },
            "claude" => new[] { "claude", "WindowsTerminal", "Code", "Cursor" },
            "codex" => new[] { "codex", "WindowsTerminal", "Code", "Cursor" },
            "kiro" => new[] { "kiro", "Kiro", "WindowsTerminal", "Code", "Cursor" },
            "workbuddy" => new[] { "WorkBuddy-app", "WorkBuddy", "WorkBuddy AI" },
            _ => Array.Empty<string>(),
        };
        foreach (var name in names)
        {
            foreach (var p in Process.GetProcessesByName(name))
            {
                using (p) if (TryFocus(p.Id)) return;
            }
        }
    }
}
