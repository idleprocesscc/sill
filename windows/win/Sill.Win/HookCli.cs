using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Sill;

static class HookCli
{
    public static int Run(string[] args)
    {
        try
        {
            var e = Read(args);
            if (e != null)
            {
                var dir = Path.Combine(Settings.Dir, "agent-hooks");
                Directory.CreateDirectory(dir);
                var name = DateTime.UtcNow.Ticks.ToString("D19") + "-" + Guid.NewGuid().ToString("N");
                var tmp = Path.Combine(dir, name + ".tmp");
                File.WriteAllText(tmp, e.ToJsonString(), new UTF8Encoding(false));
                File.Move(tmp, Path.Combine(dir, name + ".json"));
            }
        }
        catch (Exception x) { if (Pet.Debug) Log.W("hook " + x.GetType().Name); }
        return 0;
    }

    static string Str(JsonElement j, string n) =>
        j.ValueKind == JsonValueKind.Object && j.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() ?? "" : "";

    static string First(JsonElement j, params string[] names)
    {
        foreach (var n in names)
        {
            var s = Str(j, n);
            if (s.Length > 0) return s;
        }
        return "";
    }

    static JsonElement Obj(JsonElement j, string name) =>
        j.ValueKind == JsonValueKind.Object && j.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Object ? v : default;

    static string MapApp(string s)
    {
        var k = (s ?? "").Trim().ToLowerInvariant();
        return k switch
        {
            "claude" or "claude-code" or "claude_code" or "anthropic" or "claudecode" => "Claude Code",
            "deepseek" or "deepseek-harness" or "deepseek_harness" or "dsh" => "DeepSeek",
            "codex" or "openai-codex" or "codex-cli" => "Codex",
            "gemini" or "gemini-cli" or "gemini_cli" or "google-gemini" => "Gemini CLI",
            "copilot" or "github-copilot" or "github_copilot" or "copilot-cli" => "Copilot",
            "cursor" or "cursor-agent" or "cursor-cli" => "Cursor",
            "pi" or "pi-agent" or "pi_agent" => "pi",
            "opencode" or "opencode-ai" => "opencode",
            "kiro" or "kiro-cli" or "kiro_cli" => "Kiro",
            "kirocrew" or "kiro-crew" or "kiro_crew" => "KiroCrew",
            "antigravity" or "google-antigravity" => "Antigravity",
            "amp" or "ampcode" or "sourcegraph-amp" => "Amp",
            "windsurf" or "codeium" => "Windsurf",
            "qwen" or "qwen-code" or "qwen_code" => "Qwen Code",
            "droid" or "factory" or "factory-droid" => "Factory Droid",
            "aider" => "Aider",
            _ => string.IsNullOrWhiteSpace(s) ? "Agent" : s.Trim(),
        };
    }

    static JsonObject? Read(string[] args)
    {
        string? app = null, id = null, ev = null, kind = null, name = null, cwd = null, tool = null, raw = null;
        for (int i = 0; i < args.Length; i++)
        {
            var a = args[i];
            string Next() => i + 1 < args.Length ? args[++i] : "";
            switch (a)
            {
                case "--app": app = Next(); break;
                case "--id": id = Next(); break;
                case "--event": ev = Next(); break;
                case "--kind": kind = Next(); break;
                case "--name": name = Next(); break;
                case "--cwd": cwd = Next(); break;
                case "--tool": tool = Next(); break;
                case "--json": raw = Next(); break;
                default:
                    if (a.StartsWith("--", StringComparison.Ordinal)) break;
                    if (a.TrimStart().StartsWith("{", StringComparison.Ordinal)) raw = a;
                    else if (app == null) app = a;
                    break;
            }
        }
        if (raw == null && ev == null && Console.IsInputRedirected)
            raw = Console.In.ReadToEnd();

        var envApp = Environment.GetEnvironmentVariable("AGENT_HOOKS_HARNESS") ?? "";
        var envId = Environment.GetEnvironmentVariable("AGENT_HOOKS_SESSION") ?? "";
        string appName, sid, title = "", dir = "";
        string eventName, toolKind = "";
        DateTime when;

        if (raw != null && raw.Trim().TrimStart('\uFEFF').StartsWith("{", StringComparison.Ordinal))
        {
            using var doc = JsonDocument.Parse(raw.Trim().TrimStart('\uFEFF'));
            var j = doc.RootElement;
            if (j.ValueKind != JsonValueKind.Object) return null;
            var life = Obj(j, "lifecycle");
            bool normalized = life.ValueKind == JsonValueKind.Object && life.TryGetProperty("type", out _);
            var context = Obj(j, "context");
            var data = life.ValueKind == JsonValueKind.Object ? Obj(life, "data") : default;

            if (normalized)
            {
                appName = MapApp(First(j, "harness").Length > 0 ? Str(j, "harness") : app ?? envApp);
                sid = First(j, "session_id", "sessionId") is { Length: > 0 } s1 ? s1 : envId;
                title = First(j, "session_title", "sessionTitle");
                dir = Str(context, "cwd");
                var type = Str(life, "type");
                var status = Str(j, "status").ToLowerInvariant();
                var toolName = First(data, "tool_name", "toolName");
                tool = toolName.Length > 0 ? toolName : tool;
                var detail = ToolDetail(data);
                if (kind == null && tool != null && tool.Length > 0) kind = Agents.Kind(tool, detail);
                (eventName, toolKind) = Normalized(type, status, toolName, data);
                when = MsTime(j) ?? DateTime.UtcNow;
            }
            else
            {
                var hinted = First(j, "harness", "harness_hint");
                if (hinted.Length == 0 && First(j, "type") == "agent-turn-complete") hinted = "codex";
                appName = MapApp(app ?? (envApp.Length > 0 ? envApp : hinted));
                sid = First(j, "session_id", "sessionId", "thread_id", "threadId", "thread-id", "conversation_id", "conversationId");
                title = First(j, "session_title", "sessionTitle", "title", "name");
                dir = First(j, "cwd", "workspaceRoot", "workspace_root");
                if (dir.Length == 0 && context.ValueKind == JsonValueKind.Object) dir = Str(context, "cwd");
                if (dir.Length == 0 && j.TryGetProperty("workspace_roots", out var wr) && wr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var x in wr.EnumerateArray()) if (x.ValueKind == JsonValueKind.String) { dir = x.GetString() ?? ""; break; }
                }
                var d = Obj(j, "data");
                var toolName = First(j, "tool_name", "toolName", "tool", "name");
                if (toolName.Length == 0 && d.ValueKind == JsonValueKind.Object) toolName = First(d, "toolName", "tool_name", "name");
                tool = toolName.Length > 0 ? toolName : tool;
                var detail = ToolDetail(j) + " " + ToolDetail(d);
                if (kind == null && tool != null && tool.Length > 0) kind = Agents.Kind(tool, detail);
                var target = d.ValueKind == JsonValueKind.Object ? d : j;
                var evName = ev ?? First(j, "hook_event_name", "hookEventName", "event_name", "event", "type");
                var notification = First(j, "notification_type", "notificationType");
                if (notification.Length == 0 && d.ValueKind == JsonValueKind.Object) notification = First(d, "notification_type", "notificationType");
                var message = First(j, "message", "summary", "reason");
                (eventName, toolKind) = Native(evName, target, toolName, notification, message);
                when = RawTime(j) ?? DateTime.UtcNow;
            }
        }
        else if (ev != null)
        {
            appName = MapApp(app ?? envApp);
            sid = id ?? envId;
            title = name ?? "";
            dir = cwd ?? "";
            if (tool != null && kind == null) kind = Agents.Kind(tool, "");
            (eventName, toolKind) = Native(ev, default, tool ?? "", "", "");
            when = DateTime.UtcNow;
        }
        else return null;

        if (string.IsNullOrWhiteSpace(sid)) sid = envId.Length > 0 ? envId : "default";
        sid = sid.Trim();
        if (id != null) sid = id;
        if (string.IsNullOrWhiteSpace(title) && name != null) title = name;
        if (string.IsNullOrWhiteSpace(dir) && cwd != null) dir = cwd;
        if (kind == null || kind.Length == 0) kind = toolKind;
        if (string.IsNullOrEmpty(kind)) kind = "run";
        appName = MapApp(appName);

        return new JsonObject
        {
            ["app"] = appName, ["id"] = sid, ["name"] = title, ["cwd"] = dir, ["event"] = eventName,
            ["kind"] = kind, ["time"] = new DateTimeOffset(DateTime.SpecifyKind(when, DateTimeKind.Utc)).ToUnixTimeMilliseconds(),
        };
    }

    static string ToolDetail(JsonElement j)
    {
        if (j.ValueKind != JsonValueKind.Object) return "";
        foreach (var n in new[] { "input", "tool_input", "toolInput", "args", "arguments" })
        {
            if (!j.TryGetProperty(n, out var v)) continue;
            if (v.ValueKind == JsonValueKind.String) return v.GetString() ?? "";
            if (v.ValueKind == JsonValueKind.Object)
                return First(v, "command", "cmd", "file_path", "path", "pattern", "query", "url");
        }
        return "";
    }

    static string Low(string s) => (s ?? "").Trim().ToLowerInvariant();

    static bool BlockingTool(string tool)
    {
        var k = new string((tool ?? "").ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        return k is "askuserquestion" or "askquestion" or "requestuserinput" or "requestuserinputasync" or "permissionrequest" or "permission";
    }

    static (string ev, string kind) Normalized(string type, string status, string tool, JsonElement data)
    {
        var k = tool.Length > 0 ? Agents.Kind(tool, ToolDetail(data)) : "run";
        var lowType = Low(type);
        if (lowType == "sessionstart") return ("idle", k);
        if (lowType == "sessionend") return status == "failed" ? ("error", k) : ("end", k);
        if (lowType == "interrupt") return ("idle", k);
        if (lowType == "notification")
            return status switch
            {
                "waiting_for_input" => ("wait", k),
                "idle" => ("idle", k),
                "failed" => ("error", k),
                "closed" => ("end", k),
                _ => ("start", k),
            };
        if (status == "running") return (lowType is "pretooluse" or "posttooluse" or "toolusestart" ? "tool" : "start", k);
        if (status == "waiting_for_input") return ("wait", k);
        if (status == "failed") return ("error", k);
        if (status == "closed") return ("end", k);
        if (status == "idle") return ("stop", k);
        if (status == "completed") return ("stop", k);
        if (lowType == "stop")
        {
            bool fail = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("success", out var sv) && sv.ValueKind == JsonValueKind.False;
            return fail ? ("error", k) : ("stop", k);
        }
        if (lowType == "permissionrequest") return ("wait", k);
        if (lowType == "pretooluse" && BlockingTool(tool)) return ("wait", k);
        if (lowType is "stopfailure" or "posttoolusefailure") return ("error", k);
        if (lowType is "pretooluse" or "posttooluse" or "toolusestart") return ("tool", k);
        return ("start", k);
    }

    static (string ev, string kind) Native(string name, JsonElement ctx, string tool, string notification, string message)
    {
        var k = tool.Length > 0 ? Agents.Kind(tool, ToolDetail(ctx)) : "run";
        var low = Low(name);
        string key = new(low.Where(char.IsLetterOrDigit).ToArray());
        switch (key)
        {
            case "start": case "tool": case "wait": case "stop": case "error": case "end": case "idle": case "cancel":
                return (key, k);
        }
        if (key.Contains("subagent")) return ("start", k);
        if (key.Contains("sessionend") || key.Contains("shutdown")) return ("end", k);
        if (key.Contains("sessionstart")) return ("idle", k);
        if (key.Contains("error") || key.Contains("failure")) return ("error", k);
        if (key.Contains("permission") || key == "notification")
        {
            var n = Low(notification) + " " + Low(message);
            if (key.Contains("permission")) return ("wait", k);
            if (n.Contains("permission") || n.Contains("approve") || n.Contains("allow") || n.Contains("confirm") ||
                n.Contains("授权") || n.Contains("确认") || n.Contains("等待")) return ("wait", k);
            if (n.Contains("idle") || n.Contains("waiting for your input") || n.Contains("waiting for input") || n.Contains("空闲"))
                return ("idle", k);
            return ("start", k);
        }
        if (key.Contains("pretool") || key.Contains("beforetool") || key.Contains("toolstart") ||
            key.Contains("toolexecutionstart") || key.Contains("toolusestart") || key == "beforetoolselection")
            return BlockingTool(tool) ? ("wait", k) : ("tool", k);
        if (key.Contains("posttool") || key.Contains("aftertool")) return ("tool", k);
        if (key.Contains("toolcalled") || key.Contains("toolcall") || key.Contains("tooluse")) return ("tool", k);
        if (key.Contains("beforeagent") || key.Contains("afteragent")) return key.Contains("after") ? ("stop", k) : ("start", k);
        if (key.Contains("promptsubmit") || key.Contains("userprompt") || key.Contains("userpromptsubmitted")) return ("start", k);
        if (key.Contains("turnstart") || key.Contains("assistantturnstart") || key.Contains("usermessage") || key == "prompt") return ("start", k);
        if (key.Contains("turnend")) return ("idle", k);
        if (key.Contains("stop") || key.Contains("turncomplete") || key.Contains("turnfinished") || key.Contains("taskcomplete") ||
            key.Contains("runfinished") || key.Contains("turnscompleted")) return ("stop", k);
        if (key.Contains("abort") || key.Contains("interrupt") || key.Contains("cancel")) return ("idle", k);
        if (key.Contains("tool")) return ("tool", k);
        if (key.Contains("model")) return ("start", k);
        if (key == "hookstart" && ctx.ValueKind == JsonValueKind.Object)
        {
            var ht = Low(First(ctx, "hookType", "hook_type"));
            if (ht == "agentstop") return ("stop", k);
            if (ht == "erroroccurred") return ("error", k);
        }
        return ("start", k);
    }

    static DateTime? MsTime(JsonElement j)
    {
        if (j.TryGetProperty("timestamp_ms", out var v) && v.TryGetInt64(out var ms) && ms > 0)
        {
            try { return DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime; } catch { }
        }
        return null;
    }

    static DateTime? RawTime(JsonElement j)
    {
        var s = First(j, "timestamp", "time", "created_at");
        if (s.Length > 0 && DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal | DateTimeStyles.AdjustToUniversal, out var d)) return d.UtcDateTime;
        return null;
    }
}
