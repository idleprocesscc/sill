using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Sill;

sealed partial class Agents
{
    public sealed class One
    {
        public string Id { get; set; } = "";
        public string App { get; set; } = "";
        public string Name { get; set; } = "";
        public string Dir { get; set; } = "";
        public string Kind { get; set; } = "run";
        public bool On { get; set; }
        public bool Bad { get; set; }
        public bool Wait { get; set; }
        public bool Bg { get; set; }
        public DateTime Since { get; set; } = DateTime.MinValue;
        public DateTime Seen { get; set; } = DateTime.MinValue;
        public string Key => App + ":" + Id;

        public One Clone() => new()
        {
            Id = Id, App = App, Name = Name, Dir = Dir, Kind = Kind, On = On, Bad = Bad, Wait = Wait, Bg = Bg, Since = Since, Seen = Seen,
        };
    }

    public readonly record struct Done(One One, double Seconds);

    sealed class Book
    {
        public string Path = "", App = "";
        public One State = new();
        public long At, Length;
        public DateTime Mtime = DateTime.MinValue;
        public bool Warm;
        public readonly List<byte> Rest = new();
        public readonly HashSet<string> Calls = new();
    }

    sealed class Hooked
    {
        public One State = new();
        public bool Warm;
    }

    static readonly TimeSpan Stale = TimeSpan.FromMinutes(10), Keep = TimeSpan.FromHours(6);
    public static readonly TimeSpan Live = TimeSpan.FromMinutes(30);
    static readonly (string Dir, string App, int Depth, string File)[] Homes =
    {
        (".codex/sessions", "Codex", 4, ""),
        (".claude/projects", "Claude Code", 2, ""),
        (".kiro/sessions", "Kiro", 3, "messages.jsonl"),
        (".kiro/crew/crew-log/sessions", "KiroCrew", 2, "log.jsonl"),
        (".pi/agent/sessions", "pi", 2, ""),
        (".copilot/session-state", "Copilot", 2, "events.jsonl"),
        (".workbuddy/projects", "WorkBuddy", 2, ".jsonl"),
    };
    public static readonly string[] AppList = { "Codex", "Claude Code", "Kiro", "KiroCrew", "pi", "Copilot", "opencode", "WorkBuddy" };

    public static readonly string HomeDir = Environment.GetEnvironmentVariable("SILL_AGENT_HOME") is { Length: > 0 } h
        ? h : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    readonly Dictionary<string, Book> books = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, string> names = new();
    readonly Dictionary<string, Hooked> hooked = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, Hooked> deepseek = new(StringComparer.OrdinalIgnoreCase);
    List<One> deepseekLive = new();
    readonly ConcurrentQueue<Done> done = new();
    readonly object gate = new();
    List<One> list = new();
    DateTime sweep = DateTime.MinValue, namesAt = DateTime.MinValue, next = DateTime.MinValue;
    readonly DateTime started = DateTime.UtcNow;
    int running;

    public void Tick()
    {
        var now = DateTime.UtcNow;
        if (now < next || Interlocked.Exchange(ref running, 1) == 1) return;
        next = now.AddMilliseconds(700);
        Task.Run(() =>
        {
            try { Look(DateTime.UtcNow); }
            catch (Exception x) { if (Pet.Debug) Log.W("agents " + x.GetType().Name); }
            finally { Interlocked.Exchange(ref running, 0); }
        });
    }

    public List<One> Snapshot()
    {
        lock (gate) return list.Select(x => x.Clone()).ToList();
    }

    public List<Done> TakeDone()
    {
        var L = new List<Done>();
        while (done.TryDequeue(out var d)) L.Add(d);
        return L;
    }

    internal void RefreshNow() => Look(DateTime.UtcNow);

    public string Dump()
    {
        var L = Snapshot();
        return L.Count == 0 ? "none" : string.Join(" | ", L.Select(x =>
            $"{x.Key} on={x.On} wait={x.Wait} bg={x.Bg} kind={x.Kind} name={Call(x)}"));
    }

    public static string Call(One o)
    {
        var n = string.IsNullOrEmpty(o.Name) ? Path.GetFileName(o.Dir.TrimEnd('\\', '/'))
            : Clean(o.Name) ?? (o.App == "Kiro" && o.Name.StartsWith("[SESSION CONTEXT", StringComparison.Ordinal) ? "KiroCrew" : o.App);
        if (string.IsNullOrEmpty(n)) n = o.Id;
        n = n.Replace('\n', ' ');
        return n.Length > 18 ? n[..17] + "…" : n;
    }

    public static string? Clean(string s)
    {
        int i = 0;
        while (true)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
            if (i >= s.Length) return null;
            char c = s[i];
            if (c == '[')
            {
                int d = 0, e = -1;
                for (int k = i; k < s.Length; k++)
                {
                    if (s[k] == '[') d++;
                    else if (s[k] == ']' && --d == 0) { e = k; break; }
                }
                if (e < 0) return null;
                i = e + 1;
                continue;
            }
            if (c == '<')
            {
                int k = i + 1;
                while (k < s.Length && !char.IsWhiteSpace(s[k]) && s[k] != '>' && s[k] != '/') k++;
                var tag = s[(i + 1)..k];
                int r = tag.Length > 0 ? s.IndexOf("</" + tag + ">", i, StringComparison.Ordinal) : -1;
                if (r >= 0) { i = r + tag.Length + 3; continue; }
                int g = s.IndexOf('>', i);
                if (g < 0) return null;
                i = g + 1;
                continue;
            }
            int nl = s.IndexOf('\n', i);
            var l = nl < 0 ? s[i..] : s[i..nl];
            if (new System.Globalization.StringInfo(l).LengthInTextElements <= 60) return l.Trim(' ', '\t', '\r');
            i += l.Length;
        }
    }

    void Look(DateTime now)
    {
        if (now - sweep > TimeSpan.FromSeconds(5))
        {
            sweep = now;
            Scan(now);
            LoadNames(now);
        }
        PollHooks(now);
        PollDeepSeek(now);

        var L = new List<One>();
        foreach (var b in books.Values.ToList())
        {
            DateTime m;
            long len;
            try
            {
                var f = new FileInfo(b.Path);
                if (!f.Exists) { books.Remove(b.Path); continue; }
                m = f.LastWriteTimeUtc;
                len = f.Length;
            }
            catch { books.Remove(b.Path); continue; }
            if (now - m > Keep) { books.Remove(b.Path); continue; }

            if (m > b.Mtime || len != b.Length)
            {
                bool warm = b.Warm;
                Read(b);
                b.Mtime = m;
                b.Length = len;
                b.Warm = warm;
                b.State.Seen = m;
                if (b.App == "Kiro") KiroMeta(b);
            }
            if (b.State.On && !b.State.Wait && b.Calls.Count == 0 && now - m > Stale)
            {
                b.State.On = false;
                b.State.Wait = false;
            }
            if (b.App == "pi" && b.State.On && b.State.Bad && now - m > TimeSpan.FromSeconds(90)) Stop(b, m, true);
            b.Warm = true;
            if (names.TryGetValue(b.State.Id, out var n)) b.State.Name = n;
            if (!string.IsNullOrEmpty(b.State.Dir) || !string.IsNullOrEmpty(b.State.Name))
                L.Add(b.State.Clone());
        }

        Cards(L);
        OpenCode(now, L);
        MergeHooks(L);
        MergeDeepSeek(L);
        L = L.OrderByDescending(x => x.On).ThenByDescending(x => x.Since).ToList();
        lock (gate) list = L;
    }

    void PollDeepSeek(DateTime now)
    {
        var file = Path.Combine(Settings.Dir, "deepseek-agents.json");
        var live = new List<One>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (File.Exists(file))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(file));
                var j = doc.RootElement;
                bool fresh = false;
                if (j.TryGetProperty("updated", out var up) && up.TryGetInt64(out var upMs) && upMs > 0)
                    try { fresh = now - DateTimeOffset.FromUnixTimeMilliseconds(upMs).UtcDateTime <= TimeSpan.FromSeconds(15); } catch { }
                if (fresh && j.TryGetProperty("agents", out var arr) && arr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var a in arr.EnumerateArray())
                    {
                        var id = Str(a, "id");
                        if (id.Length == 0) continue;
                        var state = Str(a, "state");
                        var kind = Str(a, "kind");
                        if (kind.Length == 0) kind = "run";
                        if (!deepseek.TryGetValue(id, out var h))
                        {
                            h = new Hooked { State = new One { App = "DeepSeek", Id = id } };
                            deepseek[id] = h;
                        }
                        var o = h.State;
                        var name = Str(a, "name");
                        var cwd = Str(a, "cwd");
                        if (name.Length > 0) o.Name = name;
                        if (cwd.Length > 0) o.Dir = cwd;
                        bool on = state is "running" or "waiting";
                        bool wait = state == "waiting";
                        bool error = state == "error";
                        bool was = o.On;
                        if (on && !was)
                        {
                            o.Since = now;
                            if (a.TryGetProperty("since", out var sv) && sv.TryGetInt64(out var sMs) && sMs > 0)
                                try { o.Since = DateTimeOffset.FromUnixTimeMilliseconds(sMs).UtcDateTime; } catch { }
                        }
                        if (was && !on && (state is "idle" or "error"))
                        {
                            var doneOne = o.Clone();
                            doneOne.Bad = error;
                            done.Enqueue(new Done(doneOne, Math.Max(0, (now - o.Since).TotalSeconds)));
                        }
                        o.On = on;
                        o.Wait = wait;
                        o.Bad = error;
                        o.Kind = kind;
                        o.Seen = now;
                        ids.Add(id);
                        live.Add(o.Clone());
                    }
                }
            }
        }
        catch (Exception x) { if (Pet.Debug) Log.W("deepseek snapshot " + x.GetType().Name); live.Clear(); }
        foreach (var id in deepseek.Keys.ToList()) if (!ids.Contains(id)) deepseek.Remove(id);
        foreach (var h in deepseek.Values) if (!ids.Contains(h.State.Id)) { h.State.On = false; h.State.Wait = false; }
        deepseekLive = live;
    }

    void MergeDeepSeek(List<One> L)
    {
        foreach (var o in deepseekLive)
        {
            int at = L.FindIndex(x => x.Key.Equals(o.Key, StringComparison.OrdinalIgnoreCase));
            if (at < 0) L.Add(o.Clone());
            else if (o.Seen >= L[at].Seen) L[at] = o.Clone();
        }
    }

    void PollHooks(DateTime now)
    {
        var dir = Path.Combine(Settings.Dir, "agent-hooks");
        if (Directory.Exists(dir))
        {
            string[] files;
            try { files = Directory.GetFiles(dir, "*.json"); } catch { files = Array.Empty<string>(); }
            Array.Sort(files, StringComparer.Ordinal);
            foreach (var f in files)
            {
                try
                {
                    using (var doc = JsonDocument.Parse(File.ReadAllText(f))) ApplyHook(doc.RootElement, now);
                    File.Delete(f);
                }
                catch (Exception x)
                {
                    if (Pet.Debug) Log.W("hook inbox " + x.GetType().Name);
                    try { File.Delete(f); } catch { }
                }
            }
        }
        foreach (var h in hooked.Values.ToList())
        {
            if (h.State.On && !h.State.Wait && now - h.State.Seen > Stale)
            {
                h.State.On = false;
                h.State.Wait = false;
            }
            if (!h.State.On && now - h.State.Seen > Keep) hooked.Remove(h.State.Key);
        }
    }

    void ApplyHook(JsonElement j, DateTime now)
    {
        if (j.ValueKind != JsonValueKind.Object) return;
        var app = Str(j, "app");
        var id = Str(j, "id");
        if (app.Length == 0 || id.Length == 0) return;
        var key = app + ":" + id;
        if (!hooked.TryGetValue(key, out var h))
        {
            h = new Hooked { State = new One { App = app, Id = id } };
            hooked[key] = h;
        }
        var o = h.State;
        var name = Str(j, "name");
        if (name.Length > 0) o.Name = name;
        var cwd = Str(j, "cwd");
        if (cwd.Length > 0) o.Dir = cwd;
        var t = now;
        if (j.TryGetProperty("time", out var tv) && tv.TryGetInt64(out var ms) && ms > 0)
        {
            try { t = DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime; } catch { }
        }
        if (t > o.Seen) o.Seen = t;
        var kind = Str(j, "kind");
        if (kind.Length == 0) kind = "run";
        var ev = Str(j, "event");
        switch (ev)
        {
            case "start":
                o.Wait = false;
                o.Bad = false;
                if (!o.On) { o.On = true; o.Since = t; }
                o.Kind = kind;
                break;
            case "tool":
                o.Wait = false;
                o.Bad = false;
                if (!o.On) { o.On = true; o.Since = t; }
                o.Kind = kind;
                break;
            case "wait":
                if (!o.On) { o.On = true; o.Since = t; }
                o.Wait = true;
                break;
            case "stop":
                {
                    bool was = o.On;
                    o.On = false;
                    o.Wait = false;
                    o.Bad = false;
                    if (was && h.Warm && t >= started)
                        done.Enqueue(new Done(o.Clone(), Math.Max(0, (t - o.Since).TotalSeconds)));
                    break;
                }
            case "error":
                {
                    bool was = o.On;
                    o.On = false;
                    o.Wait = false;
                    o.Bad = true;
                    if (was && h.Warm && t >= started)
                        done.Enqueue(new Done(o.Clone(), Math.Max(0, (t - o.Since).TotalSeconds)));
                    break;
                }
            case "idle":
            case "end":
                o.On = false;
                o.Wait = false;
                break;
        }
        h.Warm = true;
    }

    void MergeHooks(List<One> L)
    {
        foreach (var h in hooked.Values)
        {
            var o = h.State;
            int at = L.FindIndex(x => x.Key.Equals(o.Key, StringComparison.OrdinalIgnoreCase));
            if (at < 0) L.Add(o.Clone());
            else if (o.Seen >= L[at].Seen) L[at] = o.Clone();
        }
    }

    void Scan(DateTime now)
    {
        foreach (var h in Homes)
        {
            var root = Path.Combine(HomeDir, h.Dir);
            if (!Directory.Exists(root)) continue;
            foreach (var f in Files(root, 0, h.Depth))
            {
                if (h.File.Length > 0 && !f.EndsWith(h.File, StringComparison.OrdinalIgnoreCase)) continue;
                if (books.ContainsKey(f)) continue;
                DateTime m;
                try { m = File.GetLastWriteTimeUtc(f); } catch { continue; }
                if (now - m >= Keep) continue;
                var n = h.App is "Kiro" or "KiroCrew" or "Copilot" ? Path.GetFileName(Path.GetDirectoryName(f) ?? "") : Path.GetFileNameWithoutExtension(f);
                var id = h.App == "Codex" && n.Length > 36 ? n[^36..] : n;
                books[f] = new Book { Path = f, App = h.App, State = new One { Id = id, App = h.App } };
            }
        }
    }

    static IEnumerable<string> Files(string dir, int depth, int max)
    {
        string[] files;
        try { files = Directory.GetFiles(dir, "*.jsonl"); } catch { files = Array.Empty<string>(); }
        foreach (var f in files) yield return f;
        if (depth >= max) yield break;
        string[] dirs;
        try { dirs = Directory.GetDirectories(dir); } catch { dirs = Array.Empty<string>(); }
        foreach (var d in dirs)
            foreach (var f in Files(d, depth + 1, max)) yield return f;
    }

    void LoadNames(DateTime now)
    {
        var f = Path.Combine(HomeDir, ".codex", "session_index.jsonl");
        try
        {
            if (!File.Exists(f)) return;
            DateTime m = File.GetLastWriteTimeUtc(f);
            if (m <= namesAt) return;
            namesAt = m;
            foreach (var line in File.ReadLines(f))
            {
                try
                {
                    using var doc = JsonDocument.Parse(line);
                    if (doc.RootElement.ValueKind != JsonValueKind.Object) continue;
                    var id = Str(doc.RootElement, "id");
                    var name = Str(doc.RootElement, "thread_name");
                    if (id.Length > 0 && name.Length > 0) names[id] = name;
                }
                catch { }
            }
        }
        catch (Exception x) { if (Pet.Debug) Log.W("agents names " + x.GetType().Name); }
    }

    void Read(Book b)
    {
        try
        {
            using var fs = new FileStream(b.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            long len = fs.Length;
            if (!b.Warm && b.At == 0 && b.Rest.Count == 0)
            {
                byte[] head = new byte[(int)Math.Min(65536, len)];
                int got = fs.Read(head, 0, head.Length), lines = 0, start = 0;
                for (int i = 0; i < got && lines < 6; i++)
                {
                    if (head[i] != 10) continue;
                    if (i > start) Head(b, Encoding.UTF8.GetString(head, start, i - start));
                    start = i + 1;
                    lines++;
                }
                if (lines == 0 && got > 0) Head(b, Encoding.UTF8.GetString(head, 0, got));
                b.At = len > 524288 ? len - 524288 : 0;
                b.Rest.Clear();
            }
            if (len < b.At) { b.At = 0; b.Rest.Clear(); }
            if (len == b.At) return;
            fs.Seek(b.At, SeekOrigin.Begin);
            var buf = new byte[65536];
            while (true)
            {
                int n = fs.Read(buf, 0, buf.Length);
                if (n <= 0) break;
                b.At += n;
                for (int k = 0; k < n; k++) b.Rest.Add(buf[k]);
                int start = 0;
                for (int i = 0; i < b.Rest.Count; i++)
                {
                    if (b.Rest[i] != 10) continue;
                    if (i > start && i - start < 4_000_000)
                    {
                        var line = Encoding.UTF8.GetString(b.Rest.GetRange(start, i - start).ToArray());
                        Line(b, line);
                    }
                    start = i + 1;
                }
                if (start > 0) b.Rest.RemoveRange(0, start);
                if (b.Rest.Count > 8_000_000) b.Rest.Clear();
            }
        }
        catch (Exception x) { if (Pet.Debug) Log.W("agents read " + x.GetType().Name); }
    }

    static void Head(Book b, string line)
    {
        try
        {
            line = line.TrimStart('\uFEFF');
            using var doc = JsonDocument.Parse(line);
            var j = doc.RootElement;
            if (j.ValueKind != JsonValueKind.Object) return;
            if (b.App == "Claude Code")
            {
                if (Str(j, "type") == "custom-title") b.State.Name = Str(j, "customTitle");
                var cwd0 = Str(j, "cwd");
                if (cwd0.Length > 0) b.State.Dir = cwd0;
            }
            else if (b.App == "WorkBuddy")
            {
                var cwd0 = Str(j, "cwd");
                if (cwd0.Length > 0) b.State.Dir = cwd0;
                if (Str(j, "type") == "ai-title") b.State.Name = Str(j, "aiTitle");
            }
            else
            {
                if (j.TryGetProperty("payload", out var p) && p.ValueKind == JsonValueKind.Object)
                {
                    var cwd = Str(p, "cwd");
                    if (cwd.Length > 0) b.State.Dir = cwd;
                }
                var cwd2 = Str(j, "cwd");
                if (cwd2.Length > 0) b.State.Dir = cwd2;
                if (b.App == "Codex" && Str(j, "type") == "session_meta" && p.ValueKind == JsonValueKind.Object && p.TryGetProperty("source", out var src))
                    b.State.Bg = src.ValueKind == JsonValueKind.String ? src.GetString() == "exec" : src.ValueKind == JsonValueKind.Object && src.TryGetProperty("subagent", out _);
            }
        }
        catch { }
    }

    void Line(Book b, string line)
    {
        line = line.TrimStart('\uFEFF');
        if (line.Length == 0 || line.Length > 4_000_000) return;
        try
        {
            using var doc = JsonDocument.Parse(line);
            var j = doc.RootElement;
            if (j.ValueKind != JsonValueKind.Object) return;
            if (b.App == "Codex") Codex(b, j);
            else if (b.App == "Kiro") Kiro(b, j);
            else if (b.App == "KiroCrew") Crew(b, j);
            else if (b.App == "pi") Pi(b, j);
            else if (b.App == "Copilot") Copilot(b, j);
            else if (b.App == "WorkBuddy") WorkBuddyLog(b, j);
            else Claude(b, j);
        }
        catch { }
    }

    static string Str(JsonElement j, string name) =>
        j.ValueKind == JsonValueKind.Object && j.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() ?? "" : "";

    static bool Flag(JsonElement j, string name) =>
        j.ValueKind == JsonValueKind.Object && j.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    static DateTime Time(JsonElement j)
    {
        var s = Str(j, "timestamp");
        if (s.Length > 0 && DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var d)) return d.UtcDateTime;
        if (j.ValueKind == JsonValueKind.Object && j.TryGetProperty("timestamp", out var v) &&
            v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var ms) && ms > 0)
        {
            try { return DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime; } catch { }
        }
        return DateTime.UtcNow;
    }

    void Start(Book b, DateTime t)
    {
        b.State.Wait = false;
        if (b.State.On) return;
        b.State.On = true;
        b.State.Since = t;
        b.State.Kind = "run";
    }

    void Stop(Book b, DateTime t, bool good)
    {
        b.State.Wait = false;
        if (!b.State.On) return;
        b.State.On = false;
        if (good && b.Warm)
            done.Enqueue(new Done(b.State.Clone(), Math.Max(0, (t - b.State.Since).TotalSeconds)));
    }

    void Codex(Book b, JsonElement j)
    {
        if (!j.TryGetProperty("payload", out var p) || p.ValueKind != JsonValueKind.Object) return;
        var y = Str(p, "type");
        if (y.Length == 0) return;
        var t = Time(j);
        switch (y)
        {
            case "task_started":
                b.State.On = false;
                b.Calls.Clear();
                Start(b, t);
                break;
            case "task_complete":
                b.Calls.Clear();
                b.State.Bad = p.TryGetProperty("last_agent_message", out var m) && m.ValueKind == JsonValueKind.Null;
                Stop(b, t, true);
                break;
            case "turn_aborted":
                b.Calls.Clear();
                Stop(b, t, false);
                break;
            case "custom_tool_call_output":
            case "function_call_output":
            case "local_shell_call_output":
                {
                    var ci = Str(p, "call_id");
                    if (ci.Length > 0) b.Calls.Remove(ci);
                }
                break;
            case "custom_tool_call":
            case "function_call":
            case "local_shell_call":
                {
                    var ci = Str(p, "call_id");
                    if (ci.Length > 0) b.Calls.Add(ci);
                }
                if (b.State.On)
                    b.State.Kind = Kind(Str(p, "name"), Str(p, "input").Length > 0 ? Str(p, "input") : Str(p, "arguments"));
                break;
        }
    }

    static void KiroMeta(Book b)
    {
        try
        {
            var f = Path.Combine(Path.GetDirectoryName(b.Path) ?? "", "session.json");
            if (!File.Exists(f)) return;
            using var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var doc = JsonDocument.Parse(fs);
            var j = doc.RootElement;
            if (j.ValueKind != JsonValueKind.Object) return;
            b.State.Name = Str(j, "title");
            if (j.TryGetProperty("workspacePaths", out var w) && w.ValueKind == JsonValueKind.Array)
                foreach (var x in w.EnumerateArray())
                    if (x.ValueKind == JsonValueKind.String && (x.GetString() ?? "").Length > 0) { b.State.Dir = x.GetString()!; break; }
            b.State.Bg = j.TryGetProperty("_meta", out var mt) && mt.ValueKind == JsonValueKind.Object
                && mt.TryGetProperty("kiro", out var kr) && kr.ValueKind == JsonValueKind.Object && Flag(kr, "nonInteractive");
        }
        catch { }
    }

    void Kiro(Book b, JsonElement j)
    {
        if (!j.TryGetProperty("payload", out var p) || p.ValueKind != JsonValueKind.Object) return;
        var y = Str(p, "type");
        var t = Time(j);
        switch (y)
        {
            case "turn_start":
                b.State.On = false;
                b.State.Bad = false;
                Start(b, t);
                break;
            case "turn_end":
                var r = Str(p, "stopReason");
                if (r.Length == 0) r = "end_turn";
                b.State.Bad = r == "error";
                Stop(b, t, !r.Contains("cancel") && !r.Contains("abort"));
                break;
            case "tool_call":
                if (b.State.On)
                {
                    var cmd = p.TryGetProperty("args", out var a) && a.ValueKind == JsonValueKind.Object ? Str(a, "command") : "";
                    b.State.Kind = Kind(Str(p, "toolName"), cmd);
                }
                break;
            case "pending_interaction":
                if (b.State.On) b.State.Wait = true;
                break;
            case "interaction_resolved":
                b.State.Wait = false;
                break;
        }
    }

    void Claude(Book b, JsonElement j)
    {
        if (j.TryGetProperty("isSidechain", out var sc) && sc.ValueKind == JsonValueKind.True) return;
        var y = Str(j, "type");
        var t = Time(j);
        if (j.TryGetProperty("entrypoint", out var ep) && ep.ValueKind == JsonValueKind.String) b.State.Bg = (ep.GetString() ?? "").StartsWith("sdk", StringComparison.Ordinal);
        if (y == "custom-title")
        {
            b.State.Name = Str(j, "customTitle");
            return;
        }
        var cwd = Str(j, "cwd");
        if (cwd.Length > 0) b.State.Dir = cwd;
        if (!j.TryGetProperty("message", out var m) || m.ValueKind != JsonValueKind.Object) return;
        if (!m.TryGetProperty("content", out var content)) return;
        JsonElement C = default;
        bool isArray = content.ValueKind == JsonValueKind.Array;
        if (isArray) C = content;

        if (y == "user" && !Flag(j, "isMeta"))
        {
            string s;
            if (content.ValueKind == JsonValueKind.String) s = content.GetString() ?? "";
            else if (isArray)
            {
                var sb = new StringBuilder();
                foreach (var c in C.EnumerateArray())
                    if (c.ValueKind == JsonValueKind.Object) sb.Append(Str(c, "text"));
                s = sb.ToString();
            }
            else s = "";
            if (s.StartsWith("[Request interrupted", StringComparison.Ordinal)) Stop(b, t, false);
            else if (!s.StartsWith("<local-command", StringComparison.Ordinal) && !s.StartsWith("<command-", StringComparison.Ordinal))
                Start(b, t);
        }
        if (y == "assistant")
        {
            Start(b, t);
            if (isArray)
            {
                string last = "", cmd = "";
                foreach (var c in C.EnumerateArray())
                {
                    if (c.ValueKind != JsonValueKind.Object || Str(c, "type") != "tool_use") continue;
                    last = Str(c, "name");
                    if (c.TryGetProperty("input", out var inp) && inp.ValueKind == JsonValueKind.Object)
                        cmd = Str(inp, "command");
                }
                if (last.Length > 0) b.State.Kind = Kind(last, cmd);
            }
            var r = Str(m, "stop_reason");
            if (r.Length > 0 && r != "tool_use" && r != "pause_turn") Stop(b, t, true);
        }
    }

    void WorkBuddyLog(Book b, JsonElement j)
    {
        var y = Str(j, "type");
        var t = Time(j);
        var cwd = Str(j, "cwd");
        if (cwd.Length > 0) b.State.Dir = cwd;
        if (y == "ai-title")
        {
            var title = Str(j, "aiTitle");
            if (title.Length > 0) b.State.Name = title;
            return;
        }
        if (y == "custom-title")
        {
            var title = Str(j, "customTitle");
            if (title.Length > 0) b.State.Name = title;
            return;
        }
        if (y == "message")
        {
            var role = Str(j, "role");
            if (role == "user")
            {
                bool meta = false, starts = true;
                if (j.TryGetProperty("providerData", out var pd) && pd.ValueKind == JsonValueKind.Object)
                {
                    meta = Flag(pd, "isMeta");
                    if (pd.TryGetProperty("startsNewUserRequest", out var sv) && sv.ValueKind == JsonValueKind.False)
                        starts = false;
                }
                if (!meta && starts) Start(b, t);
                return;
            }
            if (role == "assistant")
            {
                Start(b, t);
                return;
            }
            return;
        }
        if (y == "reasoning")
        {
            Start(b, t);
            return;
        }
        if (y == "function_call")
        {
            Start(b, t);
            var name = Str(j, "name");
            var args = Str(j, "arguments");
            if (args.Length == 0 && j.TryGetProperty("arguments", out var av) && av.ValueKind == JsonValueKind.Object)
                args = av.GetRawText();
            if (name.Length > 0) b.State.Kind = Kind(name, args);
            return;
        }
        if (y == "function_call_result")
        {
            Start(b, t);
            return;
        }
        if (y == "acp-terminal-state")
        {
            var reason = Str(j, "stopReason");
            if (reason is "cancelled" or "canceled" or "aborted")
            {
                b.State.Bad = false;
                Stop(b, t, false);
            }
            else if (reason == "error")
            {
                b.State.Bad = true;
                Stop(b, t, true);
            }
            else
            {
                b.State.Bad = false;
                Stop(b, t, true);
            }
            return;
        }
    }

    public static string Kind(string n, string c)
    {
        n = n.ToLowerInvariant();
        if (n.Contains("write") || n.Contains("edit") || n.Contains("patch") || c.Contains("*** Begin Patch") || c.Contains("apply_patch"))
            return "write";
        if (n.Contains("task") || n.Contains("agent") || n.Contains("spawn") || c.Contains("spawn_agent")) return "agent";
        if (n.Contains("grep") || n.Contains("glob") || n.Contains("search") || n.Contains("fetch") ||
            n.Contains("list_dir") || n.Contains("list_files")) return "find";
        if (n.StartsWith("read", StringComparison.Ordinal) || n.Contains("view_image")) return "read";
        var s = c;
        int at = s.IndexOf("cmd:", StringComparison.Ordinal);
        if (at >= 0) s = s[(at + 4)..];
        var m = Regex.Match(s.ToLowerInvariant(), "[a-z0-9_]+");
        var w = m.Success ? m.Value : "";
        return w is "rg" or "grep" or "find" or "fd" or "ls" or "curl"
            ? "find" : w is "cat" or "sed" or "head" or "tail" or "less" or "nl" or "bat" ? "read" : "run";
    }

    void Cards(List<One> L)
    {
        var dir = Path.Combine(HomeDir, ".claude", "sessions");
        if (!Directory.Exists(dir)) return;
        string[] files;
        try { files = Directory.GetFiles(dir, "*.json"); } catch { return; }
        foreach (var f in files)
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(f));
                var j = doc.RootElement;
                if (j.ValueKind != JsonValueKind.Object) continue;
                var id = Str(j, "sessionId");
                if (id.Length == 0 || !j.TryGetProperty("pid", out var pv) || !pv.TryGetInt32(out var pid)) continue;
                var status = Str(j, "status");
                if (status.Length == 0 || !Alive(pid)) continue;
                var o = L.FirstOrDefault(x => x.Id == id);
                if (o == null) continue;
                o.Wait = status == "waiting";
                if (status == "idle") o.On = false;
                else if (!o.On)
                {
                    o.On = true;
                    if (j.TryGetProperty("statusUpdatedAt", out var su) && su.TryGetDouble(out var ms) && ms > 0)
                        o.Since = DateTimeOffset.FromUnixTimeMilliseconds((long)ms).UtcDateTime;
                }
            }
            catch { }
        }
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
}
