using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Sill;

sealed partial class Agents
{
    void Crew(Book b, JsonElement j)
    {
        var y = Str(j, "type");
        var p = j.TryGetProperty("data", out var dv) && dv.ValueKind == JsonValueKind.Object ? dv : default;
        double n = j.TryGetProperty("time", out var tv) && tv.TryGetDouble(out var td) ? td : 0;
        var t = n > 0 ? DateTimeOffset.FromUnixTimeMilliseconds((long)(n > 1e11 ? n : n * 1000)).UtcDateTime : DateTime.UtcNow;
        int depth = p.ValueKind == JsonValueKind.Object && p.TryGetProperty("depth", out var dp) && dp.TryGetInt32(out var di) ? di : 0;
        switch (y)
        {
            case "session/opened":
                if (Str(p, "agent") is { Length: > 0 } a) b.State.Name = a;
                if (Str(p, "cwd") is { Length: > 0 } c) b.State.Dir = c;
                break;
            case "turn/started":
                if (depth == 0)
                {
                    b.State.On = false;
                    b.State.Bad = false;
                    Start(b, t);
                }
                break;
            case "turn/completed":
                if (depth == 0)
                {
                    var r = Str(p, "stop_reason");
                    if (r.Length == 0) r = "end_turn";
                    b.State.Bad = r == "error";
                    Stop(b, t, !r.Contains("cancel"));
                }
                break;
            case "tool/called":
                if (b.State.On)
                    b.State.Kind = Str(p, "kind") switch
                    {
                        "read" => "read", "edit" or "delete" or "move" => "write", "search" or "fetch" => "find",
                        _ => Kind(Str(p, "name"), ""),
                    };
                break;
        }
    }

    void Pi(Book b, JsonElement j)
    {
        var t = Time(j);
        var y = Str(j, "type");
        if (y == "session_info" && Str(j, "name") is { Length: > 0 } nm) b.State.Name = nm;
        if (y != "message" || !j.TryGetProperty("message", out var m) || m.ValueKind != JsonValueKind.Object) return;
        switch (Str(m, "role"))
        {
            case "user":
                b.State.On = false;
                b.State.Bad = false;
                Start(b, t);
                break;
            case "assistant":
                Start(b, t);
                var r = Str(m, "stopReason");
                if (r == "toolUse")
                {
                    if (m.TryGetProperty("content", out var c) && c.ValueKind == JsonValueKind.Array)
                    {
                        JsonElement? last = null;
                        foreach (var x in c.EnumerateArray())
                            if (x.ValueKind == JsonValueKind.Object && Str(x, "type") == "toolCall") last = x;
                        if (last is { } u)
                        {
                            var cmd = u.TryGetProperty("arguments", out var a) && a.ValueKind == JsonValueKind.Object ? Str(a, "command") : "";
                            b.State.Kind = Kind(Str(u, "name"), cmd);
                        }
                    }
                }
                else if (r == "error") b.State.Bad = true;
                else if (r.Length > 0)
                {
                    b.State.Bad = false;
                    Stop(b, t, r != "aborted");
                }
                break;
        }
    }

    void Copilot(Book b, JsonElement j)
    {
        if (j.TryGetProperty("agentId", out var ag) && ag.ValueKind == JsonValueKind.String) return;
        var d = j.TryGetProperty("data", out var dv) && dv.ValueKind == JsonValueKind.Object ? dv : default;
        var t = Time(j);
        switch (Str(j, "type"))
        {
            case "session.start":
                if (d.ValueKind == JsonValueKind.Object && d.TryGetProperty("context", out var cx) && Str(cx, "cwd") is { Length: > 0 } c) b.State.Dir = c;
                break;
            case "user.message":
            case "assistant.turn_start":
                Start(b, t);
                break;
            case "abort":
            case "session.shutdown":
                Stop(b, t, false);
                break;
            case "hook.start":
                if (Str(d, "hookType") == "agentStop")
                {
                    b.State.Bad = d.TryGetProperty("input", out var inp) && Str(inp, "stopReason") == "error";
                    Stop(b, t, true);
                }
                break;
            case "tool.execution_start":
                if (b.State.On)
                {
                    var cmd = d.TryGetProperty("arguments", out var a) && a.ValueKind == JsonValueKind.Object ? Str(a, "command") : "";
                    b.State.Kind = Kind(Str(d, "toolName"), cmd);
                }
                break;
        }
    }

    readonly Dictionary<string, One> oc = new();
    DateTime ocAt = DateTime.MinValue;
    bool ocWarm;

    void OpenCode(DateTime now, List<One> L)
    {
        try { OpenCode0(now); }
        catch (Exception x) { if (Pet.Debug) Log.W("agents opencode " + x.GetType().Name); }
        L.AddRange(oc.Values.Where(o => now - o.Seen < Keep).Select(o => o.Clone()));
    }

    void OpenCode0(DateTime now)
    {
        var p = Path.Combine(HomeDir, ".local", "share", "opencode", "opencode.db");
        DateTime? m = null;
        foreach (var f in new[] { p, p + "-wal" })
            try { if (File.Exists(f)) { var w = File.GetLastWriteTimeUtc(f); if (m == null || w > m) m = w; } } catch { }
        if (m is not { } mt || now - mt >= Keep) return;
        foreach (var k in oc.Keys.ToList())
            if (oc[k].On && now - mt > Stale) oc[k].On = false;
        if (mt <= ocAt) return;
        ocAt = mt;
        long since = (long)((new DateTimeOffset(now).ToUnixTimeMilliseconds()) - Keep.TotalMilliseconds);
        var q = "select s.id, s.title, s.directory, m.time_created, m.time_updated, json_extract(m.data,'$.role'), json_extract(m.data,'$.finish'), "
            + "json_extract(m.data,'$.time.completed'), json_extract(m.data,'$.error.name'), (select json_extract(p.data,'$.tool') from part p "
            + "where p.session_id = s.id order by p.time_created desc limit 1) from session s join message m on m.id = (select id from message "
            + "where session_id = s.id order by time_created desc limit 1) where s.parent_id is null and s.time_updated > " + since;
        var rows = Sqlite.Rows(p, q, 10);
        if (Pet.Debug) Log.W($"agents opencode rows={rows.Count} withRole={rows.Count(r => r[5].Length > 0)}");
        foreach (var r in rows)
        {
            var id = r[0];
            var made = Ms(r[3]);
            var upd = Ms(r[4]);
            var err = r[8];
            bool on = err.Length == 0 && (r[5] == "user" || r[7].Length == 0 || r[6] == "tool-calls");
            if (!oc.TryGetValue(id, out var o)) o = oc[id] = new One { Id = id, App = "opencode", Since = made };
            bool was = o.On;
            o.Name = r[1];
            o.Dir = r[2];
            o.Seen = upd;
            if (on && !was)
            {
                o.Since = made;
                o.Bad = false;
            }
            o.On = on && now - upd < Stale;
            if (on) o.Kind = Kind(r[9], "");
            if (was && !o.On)
            {
                o.Bad = err.Length > 0;
                if (ocWarm && !err.Contains("Abort")) done.Enqueue(new Done(o.Clone(), Math.Max(0, (upd - o.Since).TotalSeconds)));
            }
        }
        ocWarm = true;
    }

    static DateTime Ms(string s) =>
        double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)
            ? DateTimeOffset.FromUnixTimeMilliseconds((long)v).UtcDateTime : DateTime.MinValue;
}

static class Sqlite
{
    const string DLL = "winsqlite3.dll";
    [DllImport(DLL, CharSet = CharSet.Ansi)] static extern int sqlite3_open_v2(byte[] file, out IntPtr db, int flags, IntPtr vfs);
    [DllImport(DLL)] static extern int sqlite3_close(IntPtr db);
    [DllImport(DLL)] static extern int sqlite3_busy_timeout(IntPtr db, int ms);
    [DllImport(DLL)] static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int n, out IntPtr st, IntPtr tail);
    [DllImport(DLL)] static extern int sqlite3_step(IntPtr st);
    [DllImport(DLL)] static extern int sqlite3_finalize(IntPtr st);
    [DllImport(DLL)] static extern int sqlite3_column_count(IntPtr st);
    [DllImport(DLL)] static extern IntPtr sqlite3_column_text(IntPtr st, int i);

    static byte[] Z(string s) => System.Text.Encoding.UTF8.GetBytes(s + "\0");

    public static List<string[]> Rows(string path, string sql, int cols)
    {
        var L = new List<string[]>();
        if (sqlite3_open_v2(Z(new Uri(path).AbsoluteUri.Replace("file:///", "file:/") + "?mode=ro"), out var db, 0x1 | 0x40, IntPtr.Zero) != 0)
        {
            sqlite3_close(db);
            return L;
        }
        try
        {
            sqlite3_busy_timeout(db, 200);
            if (sqlite3_prepare_v2(db, Z(sql), -1, out var st, IntPtr.Zero) != 0) return L;
            try
            {
                int n = Math.Min(cols, sqlite3_column_count(st));
                while (sqlite3_step(st) == 100)
                {
                    var r = new string[cols];
                    for (int i = 0; i < cols; i++)
                        r[i] = i < n && sqlite3_column_text(st, i) is var p && p != IntPtr.Zero ? Marshal.PtrToStringUTF8(p) ?? "" : "";
                    L.Add(r);
                }
            }
            finally { sqlite3_finalize(st); }
        }
        finally { sqlite3_close(db); }
        return L;
    }
}
