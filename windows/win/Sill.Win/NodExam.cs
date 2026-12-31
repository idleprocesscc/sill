using System.Collections.Concurrent;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace Sill;

sealed partial class Nod
{
    public static string[] Exam()
    {
        var L = new List<string>();
        void Check(string n, bool ok, string d = "") =>
            L.Add((ok ? "PASS " : "FAIL ") + n + (ok || d.Length == 0 ? "" : ": " + d.Replace('\n', ' ')));
        string WhatText(string app, string json)
        {
            using var d = JsonDocument.Parse(json);
            return What(app, d.RootElement);
        }

        var root = Path.Combine(Path.GetTempPath(), "sill-nod-exam-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(root);
        Environment.SetEnvironmentVariable("SILL_DATA", Path.Combine(root, "data"));
        var agentHome = Path.Combine(root, "agent-home");
        Directory.CreateDirectory(agentHome);
        Environment.SetEnvironmentVariable("SILL_AGENT_HOME", agentHome);
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string Tilde(string p) => "~" + p[home.Length..];

        try
        {
            Check("format shell command", WhatText("claude", """{"tool_name":"Bash","tool_input":{"command":"echo hi"}}""") == "Claude Code想运行\necho hi");
            var codexFile = WhatText("codex", "{\"tool_name\":\"view_file\",\"tool_input\":{\"file_path\":" + JsonSerializer.Serialize(Path.Combine(home, "notes.md")) + "}}");
            Check("format read file at home", codexFile == "Codex想读文件\n" + Tilde(Path.Combine(home, "notes.md")), codexFile);
            var kiroFile = WhatText("kiro", """{"tool_name":"edit_file","tool_input":{},"permission":{"capability":"write","paths":["C:\\work\\a.txt"]}}""");
            Check("format permission paths", kiroFile == "Kiro想改文件\nC:\\work\\a.txt", kiroFile);
            Check("format read capability", WhatText("kiro", """{"tool_name":"custom","tool_input":{},"permission":{"capability":"read","paths":["C:\\work\\a.txt"]}}""") == "Kiro想读文件\nC:\\work\\a.txt");
            Check("format URL", WhatText("claude", """{"tool_name":"fetch","tool_input":{"url":"https://example.com/x"}}""") == "Claude Code想上网\nhttps://example.com/x");
            Check("format fallback", WhatText("kiro", """{"tool_name":"Foo","tool_input":{"query":"bar"}}""") == "Kiro想用\nFoo bar");
            Check("collapse whitespace", WhatText("claude", """{"tool_name":"Bash","tool_input":{"command":"echo   a\n b"}}""") == "Claude Code想运行\necho a b");
            var longText = WhatText("claude", "{\"tool_name\":\"Bash\",\"tool_input\":{\"command\":" + JsonSerializer.Serialize(new string('x', 1000) + new string('y', 1000)) + "}}");
            var detail = longText[(longText.IndexOf('\n') + 1)..];
            Check("long text keeps head 800 + … + tail 300", detail.Length == 1101 && detail[800] == '…' && detail.StartsWith("xxxx") && detail.EndsWith("yyyy"), "" + detail.Length);
            var shortText = WhatText("claude", "{\"tool_name\":\"Bash\",\"tool_input\":{\"command\":" + JsonSerializer.Serialize(new string('x', 1200)) + "}}");
            Check("1200 characters are kept whole", shortText.EndsWith(new string('x', 1200)) && !shortText.Contains('…'));
            var dshText = WhatText("dsh", """{"tool_name":"write_file","display_reason":{"en":"Write a file outside the workspace","zh":"写工作区外的文件"},"reason":"audit"}""");
            Check("DSH localized display text", dshText == "DeepSeek想用\n写工作区外的文件", dshText);
            var dshFallback = WhatText("dsh", """{"tool_name":"write_file","reason":"write outside workspace"}""");
            Check("DSH reason fallback", dshFallback == "DeepSeek想用\nwrite outside workspace", dshFallback);
            var wbText = WhatText("workbuddy", """{"hook_event_name":"PermissionRequest","tool_name":"Bash","tool_input":{"command":"echo wb"}}""");
            Check("WorkBuddy display text", wbText == "WorkBuddy想运行\necho wb", wbText);

            try
            {
                var wbId = Guid.NewGuid().ToString();
                var wbProject = Path.Combine(agentHome, ".workbuddy", "projects", "project-wb");
                Directory.CreateDirectory(wbProject);
                var wbLog = Path.Combine(wbProject, wbId + ".jsonl");
                long wbt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                string WbLine(string json) => json.Replace("__T__", wbt.ToString());
                File.WriteAllText(wbLog,
                    WbLine("""{"type":"message","role":"user","timestamp":__T__,"cwd":"C:\\work\\wb","providerData":{"startsNewUserRequest":true}}""") + "\n" +
                    WbLine("""{"type":"ai-title","aiTitle":"WorkBuddy 测试会话","timestamp":__T__,"cwd":"C:\\work\\wb"}""") + "\n");
                var agents = new Agents();
                agents.RefreshNow();
                var wbm = agents.Snapshot().FirstOrDefault(x => x.App == "WorkBuddy" && x.Id == wbId);
                Check("WorkBuddy session log recognized", wbm != null && wbm.On && wbm.Name == "WorkBuddy 测试会话" && wbm.Dir == @"C:\work\wb",
                    (wbm == null ? "missing" : wbm.Name + " on=" + wbm.On + " dir=" + wbm.Dir));
                if (wbm != null)
                {
                    File.AppendAllText(wbLog, WbLine("""{"type":"function_call","name":"Read","arguments":"{}","timestamp":__T__,"cwd":"C:\\work\\wb"}""") + "\n");
                    agents.RefreshNow();
                    wbm = agents.Snapshot().First(x => x.App == "WorkBuddy" && x.Id == wbId);
                    Check("WorkBuddy tool call updates mate kind", wbm.On && wbm.Kind == "read", "kind=" + wbm.Kind + " on=" + wbm.On);
                    File.AppendAllText(wbLog, WbLine("""{"type":"acp-terminal-state","stopReason":"end_turn","timestamp":__T__,"cwd":"C:\\work\\wb"}""") + "\n");
                    agents.RefreshNow();
                    wbm = agents.Snapshot().First(x => x.App == "WorkBuddy" && x.Id == wbId);
                    bool reached = agents.TakeDone().Any(d => d.One.App == "WorkBuddy" && d.One.Id == wbId);
                    Check("WorkBuddy terminal state finishes mate", !wbm.On && !wbm.Bad, "on=" + wbm.On + " bad=" + wbm.Bad);
                    Check("WorkBuddy finished turn reaches pet queue", reached);
                }
            }
            catch (Exception e) { Check("WorkBuddy session log parsing", false, e.GetType().Name + ": " + e.Message); }

            using (var tj = JsonDocument.Parse("""{"tool_name":"shell","tool_input":{"command":"git push origin main"}}"""))
                Check("thing is the command", Thing(tj.RootElement) == "git push origin main");
            const string kiroScr = "  shell requires approval\n  git push origin main\n ❯ Allow once\n   Deny once\n   Allow always\n esc to close\n";
            const string codexScr = "Would you like to run the following command?\n  $ git push origin main\n› 1. Yes, proceed (y)\n  2. No (esc)\nPress enter to confirm or esc to cancel\n";
            Check("Kiro prompt for the same thing matches", NodPress.Box("kiro", kiroScr, "git push origin main"));
            Check("Kiro prompt for another thing does not", !NodPress.Box("kiro", kiroScr, "rm -rf build"));
            Check("Kiro screen without the prompt does not", !NodPress.Box("kiro", "> git push origin main\n", "git push origin main"));
            Check("Codex prompt for the same thing matches", NodPress.Box("codex", codexScr, "git push origin main"));
            Check("Codex marks are not Kiro's", !NodPress.Box("kiro", codexScr, "git push origin main"));
            Check("an empty thing never matches", !NodPress.Box("codex", codexScr, ""));
            Check("a wrapped long command still matches", NodPress.Box("codex", codexScr.Replace("git push origin main", "git push origin \n  main"), "git push origin main"));
            using (var d = JsonDocument.Parse(Out("claude", "allow")))
            {
                var h = d.RootElement.GetProperty("hookSpecificOutput");
                Check("Claude allow shape", h.GetProperty("hookEventName").GetString() == "PermissionRequest" && h.GetProperty("decision").GetProperty("behavior").GetString() == "allow");
            }
            using (var d = JsonDocument.Parse(Out("codex", "deny")))
            {
                var dec = d.RootElement.GetProperty("hookSpecificOutput").GetProperty("decision");
                Check("Codex deny shape", d.RootElement.GetProperty("hookSpecificOutput").GetProperty("hookEventName").GetString() == "PermissionRequest"
                    && dec.GetProperty("behavior").GetString() == "deny" && dec.GetProperty("message").GetString()?.Length > 0);
            }
            using (var d = JsonDocument.Parse(Out("kiro", "allow")))
            {
                var h = d.RootElement.GetProperty("hookSpecificOutput");
                Check("Kiro answer has no hookEventName", h.GetProperty("decision").GetProperty("behavior").GetString() == "allow" && !h.TryGetProperty("hookEventName", out _));
            }
            using (var d = JsonDocument.Parse(Out("dsh", "deny")))
                Check("DSH deny shape", d.RootElement.GetProperty("decision").GetString() == "deny");

            try
            {
                var b = new NodBubble();
                b.SetText("短", 16, 400);
                double w1 = b.WidthDip, h1 = b.HeightDip;
                var many = string.Concat(Enumerable.Repeat("请看一眼这个权限请求", 12));
                b.SetText(many, 16, 400);
                Check("permission bubble grows with all text", b.TextValue == many && b.WidthDip >= w1 && b.HeightDip > h1, $"{b.WidthDip}x{b.HeightDip}");
                Check("permission bubble width stays bounded", b.WidthDip <= 432, "" + b.WidthDip);
                b.SetText(new string('x', 120), 16, 180);
                Check("permission bubble wraps long tokens", b.WidthDip <= 212 && b.HeightDip > 60, $"{b.WidthDip}x{b.HeightDip}");
                b.SetText("短", 16, 400);
                Check("permission bubble has a readable minimum", b.FontDip >= 12.5 && b.WidthDip >= 96 && b.HeightDip >= 25, $"{b.WidthDip}x{b.HeightDip}");
            }
            catch (Exception e) { Check("permission bubble measurement", false, e.GetType().Name + ": " + e.Message); }

            try
            {
                var zeros = new byte[] { 0x10, 0x20, 0x30, 0, 0x40, 0x50, 0x60, 0 };
                var raw = System.Windows.Media.Imaging.BitmapSource.Create(2, 1, 96, 96,
                    System.Windows.Media.PixelFormats.Bgra32, null, zeros, 8);
                var fixedPng = Clip.Encode(Clip.Opaque(raw));
                var dec = new System.Windows.Media.Imaging.FormatConvertedBitmap(Clip.Decode(fixedPng)!,
                    System.Windows.Media.PixelFormats.Bgra32, null, 0);
                var got = new byte[8];
                dec.CopyPixels(got, 8, 0);
                Check("clipboard DIB saved as opaque image", got[3] == 255 && got[7] == 255, BitConverter.ToString(got));

                var legacy = Clip.Encode(raw);
                var repaired = new System.Windows.Media.Imaging.FormatConvertedBitmap(Clip.Decode(Clip.VisiblePng(legacy))!,
                    System.Windows.Media.PixelFormats.Bgra32, null, 0);
                var old = new byte[8];
                repaired.CopyPixels(old, 8, 0);
                Check("old transparent clipboard card is repaired", old[3] == 255 && old[7] == 255, BitConverter.ToString(old));
            }
            catch (Exception e) { Check("clipboard image opacity", false, e.GetType().Name + ": " + e.Message); }

            try
            {
                var runs = Pet.Runs(new Slip[]
                {
                    new() { Kind = "img" }, new() { Kind = "t" }, new() { Kind = "t" },
                    new() { Kind = "file" }, new() { Kind = "t" }, new() { Kind = "key" },
                });
                Check("mixed drag splits into image/text/file runs",
                    runs.Count == 4 && runs[0].Count == 1 && runs[0][0].Kind == "img"
                    && runs[1].Count == 2 && runs[1][0].Kind == "t" && runs[1][1].Kind == "t"
                    && runs[2][0].Kind == "file" && runs[3].Count == 2 && runs[3][0].Kind == "t" && runs[3][1].Kind == "key",
                    string.Join(" | ", runs.Select(x => string.Join(",", x.Select(s => s.Kind)))));
            }
            catch (Exception e) { Check("mixed drag runs", false, e.GetType().Name + ": " + e.Message); }

            try
            {
                var work = new Rc(0, 0, 1920, 1032);
                var exposed = Notes.VisiblePart(new Rc(1895, 465, 109, 98), work);
                var nearby = new Pt(1880, 500);
                Check("tucked note hover only uses its exposed strip",
                    exposed.W == 25 && exposed.H == 98 && exposed.Contains(new Pt(1900, 500)) && !exposed.Contains(nearby),
                    $"{exposed.W}x{exposed.H}");
                var left = Notes.VisiblePart(new Rc(-84, 465, 109, 98), work);
                Check("left tucked note hover stays at its sliver", left.L == 0 && left.W == 25 && !left.Contains(new Pt(30, 500)), $"{left.L} {left.W}");
            }
            catch (Exception e) { Check("note hover strip", false, e.GetType().Name + ": " + e.Message); }

            var th = Path.Combine(root, "home");
            var cd = Path.Combine(th, ".claude");
            var xd = Path.Combine(th, ".codex");
            var kd = Path.Combine(th, ".kiro");
            var wd = Path.Combine(th, ".workbuddy");
            Directory.CreateDirectory(cd);
            Directory.CreateDirectory(xd);
            Directory.CreateDirectory(kd);
            Directory.CreateDirectory(wd);
            var cp = Path.Combine(cd, "settings.json");
            var xp = Path.Combine(xd, "hooks.json");
            var kp = Path.Combine(kd, "hooks", "sill-nod.json");
            var wp = Path.Combine(wd, "settings.json");
            var c0 = "{\n  \"model\": \"test\",\n  \"hooks\": {\n    \"PostToolUse\": [\n      {\"matcher\": \"\", \"hooks\": [{\"type\": \"command\", \"command\": \"echo other-command\"}]}\n    ]\n  }\n}\n";
            var x0 = "{\n  \"hooks\": {\n    \"PermissionRequest\": [\n      {\"matcher\": \"\", \"hooks\": [{\"type\": \"command\", \"command\": \"echo other-hook\"}]}\n    ]\n  }\n}\n";
            var w0 = "{\n  \"autoLaunchDefaultApplied\": true,\n  \"hooks\": {\n    \"PermissionRequest\": [\n      {\"hooks\": [{\"type\": \"command\", \"command\": \"echo wb-other\"}]}\n    ]\n  }\n}\n";
            File.WriteAllText(cp, c0, new UTF8Encoding(false));
            File.WriteAllText(xp, x0, new UTF8Encoding(false));
            File.WriteAllText(wp, w0, new UTF8Encoding(false));
            var on = Plan(true, th);
            var ec = on.FirstOrDefault(e => e.Path == cp);
            var ex = on.FirstOrDefault(e => e.Path == xp);
            var ek = on.FirstOrDefault(e => e.Path == kp);
            var ew = on.FirstOrDefault(e => e.Path == wp);
            Check("plan finds all four harnesses", on.Count == 4 && ec != null && ex != null && ek != null && ew != null, "edits=" + on.Count);
            Check("Claude plan keeps unrelated hooks", ec?.New?.Contains("echo other-command") == true && ec.New.Contains("\"PostToolUse\""));
            Check("Claude plan uses exec form", ec?.New?.Contains("\"args\": [\"--nod\", \"claude\"]") == true, ec?.New ?? "");
            Check("Codex plan keeps unrelated permission hook", ex?.New?.Contains("echo other-hook") == true && ex.New.Contains("\"PermissionRequest\""));
            bool wbPlanOk = false, wbQuoted = false;
            try
            {
                using var bd = JsonDocument.Parse(ew?.New ?? "");
                wbPlanOk = bd.RootElement.GetProperty("autoLaunchDefaultApplied").GetBoolean()
                    && (ew?.New?.Contains("echo wb-other") == true);
                foreach (var ent in bd.RootElement.GetProperty("hooks").GetProperty("PermissionRequest").EnumerateArray())
                    foreach (var hh in ent.GetProperty("hooks").EnumerateArray())
                    {
                        var cmd = hh.TryGetProperty("command", out var cv) ? cv.GetString() ?? "" : "";
                        if (cmd.Contains("--nod workbuddy") && cmd.StartsWith("'") && !hh.TryGetProperty("args", out _)) wbQuoted = true;
                    }
            }
            catch { }
            Check("WorkBuddy plan keeps other settings and hooks", wbPlanOk);
            Check("WorkBuddy plan uses a Git Bash command", wbQuoted, ew?.New ?? "");
            Check("Kiro plan uses the PermissionRequest trigger", ek?.New?.Contains("\"trigger\": \"PermissionRequest\"") == true && ek.New.Contains("--nod kiro"));
            try { using var _ = JsonDocument.Parse(ec?.New ?? ""); Check("Claude planned JSON parses", true); } catch { Check("Claude planned JSON parses", false); }
            try { using var _ = JsonDocument.Parse(ex?.New ?? ""); Check("Codex planned JSON parses", true); } catch { Check("Codex planned JSON parses", false); }
            try { using var _ = JsonDocument.Parse(ew?.New ?? ""); Check("WorkBuddy planned JSON parses", true); } catch { Check("WorkBuddy planned JSON parses", false); }
            try { using var _ = JsonDocument.Parse(ek?.New ?? ""); Check("Kiro planned JSON parses", true); } catch { Check("Kiro planned JSON parses", false); }
            Check("plan does not write before confirmation", File.ReadAllText(cp) == c0 && File.ReadAllText(xp) == x0 && File.ReadAllText(wp) == w0);
            Check("diff preview has added lines", Diff(on, th).Contains("+ ") && Diff(on, th).Contains("~\\.claude\\settings.json"));
            var err = Apply(on);
            Check("apply writes hooks", err == null && File.ReadAllText(cp) == ec?.New && File.ReadAllText(xp) == ex?.New && File.ReadAllText(kp) == ek?.New && File.ReadAllText(wp) == ew?.New, err ?? "");
            var backups = Directory.GetFiles(th, "*sill-bak-*", SearchOption.AllDirectories);
            Check("apply backs up existing files", backups.Length == 3 && backups.Any(f => File.ReadAllText(f) == c0) && backups.Any(f => File.ReadAllText(f) == x0) && backups.Any(f => File.ReadAllText(f) == w0), "backups=" + backups.Length);
            Check("enabling twice is a no-op", Plan(true, th).Count == 0);
            var off = Plan(false, th);
            Check("disable plans four removals", off.Count == 4, "edits=" + off.Count);
            var err2 = Apply(off);
            var c1 = err2 == null ? File.ReadAllText(cp) : "";
            var x1 = err2 == null ? File.ReadAllText(xp) : "";
            var wbOff = err2 == null ? File.ReadAllText(wp) : "";
            Check("disable keeps unrelated Claude hooks", err2 == null && c1.Contains("echo other-command") && c1.Contains("\"PostToolUse\"") && !c1.Contains("--nod"), err2 ?? c1);
            Check("disable keeps unrelated Codex permission hook", err2 == null && x1.Contains("echo other-hook") && !x1.Contains("--nod"), err2 ?? x1);
            Check("disable keeps unrelated WorkBuddy hooks", err2 == null && wbOff.Contains("echo wb-other") && wbOff.Contains("\"PermissionRequest\"") && !wbOff.Contains("--nod") && wbOff.Contains("autoLaunchDefaultApplied"), err2 ?? wbOff);
            Check("disable removes the Kiro hook file", err2 == null && !File.Exists(kp));
            Check("disabling twice is a no-op", Plan(false, th).Count == 0);
            Check("add rejects invalid JSON", Add("not json", Entry("claude")) == null);
            Check("drop rejects invalid JSON", Drop("not json") == "not json");
            Check("parent process lookup works", ParentOf(Environment.ProcessId) > 0);

            var nod = new Nod();
            var asks = new ConcurrentQueue<string>();
            int gone = 0;
            using var goneAt = new ManualResetEventSlim(false);
            nod.OnAsk = a =>
            {
                asks.Enqueue(a.Text);
                if (a.Text.Contains("allow-me") || a.Text.Contains("写工作区外的文件") || a.Text.Contains("kiro-allow") || a.Text.Contains("codex-allow") || a.Text.Contains("cli-allow") || a.Text.Contains("workbuddy-allow") || a.Text.Contains("workbuddy-cli-allow"))
                    nod.Answer(a.Id, "allow");
                else if (a.Text.Contains("deny-me")) nod.Answer(a.Id, "deny");
                else if (a.Text.Contains("pass-me")) nod.Answer(a.Id, "pass");
            };
            nod.OnGone = id => { Interlocked.Increment(ref gone); goneAt.Set(); };
            Check("server starts", nod.Start() && File.Exists(InfoPath));
            using var info = JsonDocument.Parse(File.ReadAllText(InfoPath));
            int port = info.RootElement.GetProperty("port").GetInt32();
            var key = info.RootElement.GetProperty("key").GetString() ?? "";
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            (int code, string body) Send(string app, string json, string? keyOverride = null)
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, $"http://127.0.0.1:{port}/nod?from={app}");
                req.Headers.TryAddWithoutValidation("X-Sill-Key", keyOverride ?? key);
                req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                using var res = client.Send(req);
                return ((int)res.StatusCode, res.Content.ReadAsStringAsync().GetAwaiter().GetResult());
            }
            int n0 = asks.Count;
            Check("bad key is rejected", Send("claude", """{"tool_name":"Bash","tool_input":{"command":"allow-me"}}""", "wrong").code == 403 && asks.Count == n0);
            Check("question and plan tools are skipped", Send("claude", """{"tool_name":"AskUserQuestion","tool_input":{}}""").code == 204 && asks.Count == n0);
            var allow = Send("claude", """{"tool_name":"Bash","tool_input":{"command":"allow-me"}}""");
            using (var d = JsonDocument.Parse(allow.body))
                Check("Claude allow over HTTP", allow.code == 200 && d.RootElement.GetProperty("hookSpecificOutput").GetProperty("decision").GetProperty("behavior").GetString() == "allow", allow.body);
            var deny = Send("claude", """{"tool_name":"Bash","tool_input":{"command":"deny-me"}}""");
            using (var d = JsonDocument.Parse(deny.body))
                Check("Claude deny over HTTP", deny.code == 200 && d.RootElement.GetProperty("hookSpecificOutput").GetProperty("decision").GetProperty("behavior").GetString() == "deny" && d.RootElement.GetProperty("hookSpecificOutput").GetProperty("decision").GetProperty("message").GetString()?.Length > 0, deny.body);
            Check("pass gets no decision", Send("claude", """{"tool_name":"Bash","tool_input":{"command":"pass-me"}}""").code == 204);
            var dsh = Send("dsh", """{"tool_name":"write_file","display_reason":{"en":"Write outside workspace","zh":"写工作区外的文件"}}""");
            Check("DSH allow over HTTP", dsh.code == 200 && dsh.body.Contains("\"allow\""), dsh.body);
            var swk = System.Diagnostics.Stopwatch.StartNew();
            var kiro = Send("kiro", """{"tool_name":"Bash","tool_input":{"command":"kiro-allow"}}""");
            Check("Kiro hook is let go at once", kiro.code == 204 && swk.Elapsed.TotalSeconds < 2, kiro.code + " " + swk.Elapsed.TotalSeconds.ToString("F1"));
            swk.Restart();
            var codex = Send("codex", """{"tool_name":"Bash","tool_input":{"command":"codex-allow"}}""");
            Check("Codex hook is let go at once", codex.code == 204 && swk.Elapsed.TotalSeconds < 2, codex.code + " " + swk.Elapsed.TotalSeconds.ToString("F1"));
            Check("let-go requests still reach the pet", asks.Any(a => a.Contains("kiro-allow")) && asks.Any(a => a.Contains("codex-allow")));
            Check("server formatted DSH text", asks.Any(a => a == "DeepSeek想用\n写工作区外的文件"), string.Join(" | ", asks));
            var wb = Send("workbuddy", """{"hook_event_name":"PermissionRequest","tool_name":"Bash","tool_input":{"command":"workbuddy-allow"}}""");
            using (var d = JsonDocument.Parse(wb.body))
                Check("WorkBuddy allow over HTTP", wb.code == 200 && d.RootElement.GetProperty("hookSpecificOutput").GetProperty("hookEventName").GetString() == "PermissionRequest"
                    && d.RootElement.GetProperty("hookSpecificOutput").GetProperty("decision").GetProperty("behavior").GetString() == "allow", wb.body);
            Check("server formatted WorkBuddy text", asks.Any(a => a == "WorkBuddy想运行\nworkbuddy-allow"), string.Join(" | ", asks));

            var self = Environment.ProcessPath ?? "";
            var entry = System.Reflection.Assembly.GetEntryAssembly()?.Location ?? "";
            var psi = new System.Diagnostics.ProcessStartInfo { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            if (Path.GetFileNameWithoutExtension(self).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            {
                psi.FileName = self;
                psi.Arguments = "\"" + entry + "\" --nod claude";
            }
            else
            {
                psi.FileName = self;
                psi.Arguments = "--nod claude";
            }
            using var proc = System.Diagnostics.Process.Start(psi)!;
            var errTask = proc.StandardError.ReadToEndAsync();
            proc.StandardInput.Write("""{"tool_name":"Bash","tool_input":{"command":"cli-allow"}}""");
            proc.StandardInput.Close();
            var outText = proc.StandardOutput.ReadToEnd();
            bool exited = proc.WaitForExit(15000);
            if (!exited) { try { proc.Kill(); } catch { } }
            errTask.Wait(1000);
            bool cliOk = false;
            try
            {
                using var d = JsonDocument.Parse(outText);
                cliOk = d.RootElement.GetProperty("hookSpecificOutput").GetProperty("decision").GetProperty("behavior").GetString() == "allow";
            }
            catch { }
            Check("--nod CLI returns hook JSON", exited && proc.ExitCode == 0 && cliOk, outText + " | " + errTask.Result);

            var psiW = new System.Diagnostics.ProcessStartInfo { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            if (Path.GetFileNameWithoutExtension(self).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            {
                psiW.FileName = self;
                psiW.Arguments = "\"" + entry + "\" --nod workbuddy";
            }
            else
            {
                psiW.FileName = self;
                psiW.Arguments = "--nod workbuddy";
            }
            using var procW = System.Diagnostics.Process.Start(psiW)!;
            var errTaskW = procW.StandardError.ReadToEndAsync();
            procW.StandardInput.Write("""{"hook_event_name":"PermissionRequest","tool_name":"Bash","tool_input":{"command":"workbuddy-cli-allow"}}""");
            procW.StandardInput.Close();
            var outTextW = procW.StandardOutput.ReadToEnd();
            bool exitedW = procW.WaitForExit(15000);
            if (!exitedW) { try { procW.Kill(); } catch { } }
            errTaskW.Wait(1000);
            bool cliWbOk = false;
            try
            {
                using var d = JsonDocument.Parse(outTextW);
                cliWbOk = d.RootElement.GetProperty("hookSpecificOutput").GetProperty("hookEventName").GetString() == "PermissionRequest"
                    && d.RootElement.GetProperty("hookSpecificOutput").GetProperty("decision").GetProperty("behavior").GetString() == "allow";
            }
            catch { }
            Check("--nod workbuddy CLI returns WorkBuddy hook JSON", exitedW && procW.ExitCode == 0 && cliWbOk, outTextW + " | " + errTaskW.Result);

            var pending = Task.Run(() => Send("claude", """{"tool_name":"Bash","tool_input":{"command":"hang-me"}}"""));
            for (int i = 0; i < 150 && !asks.Any(a => a.Contains("hang-me")); i++) Thread.Sleep(20);
            Check("pending request reached the pet queue", asks.Any(a => a.Contains("hang-me")));
            nod.Stop();
            var pend = pending.GetAwaiter().GetResult();
            Check("stop passes pending requests", pend.code == 204, "" + pend.code);
            Check("stop removes nod.json", !File.Exists(InfoPath));
            Check("stop notifies the pet queue", goneAt.Wait(3000));
            Check("server is off after stop", !nod.On);
        }
        catch (Exception e)
        {
            Check("exam harness", false, e.GetType().Name + ": " + e.Message);
        }
        try { Directory.Delete(root, true); } catch { }
        return L.ToArray();
    }
}
