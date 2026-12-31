using System.Windows;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using WF = System.Windows.Forms;
using SD = System.Drawing;

namespace Sill;

sealed partial class Pet
{
    Nod? nod;
    readonly List<Nod.Ask> nodQ = new();
    int nodUp;
    bool pageReady;
    bool nodUiStarted;

    async void NodUiTestMaybe()
    {
        if (nodUiStarted || Environment.GetEnvironmentVariable("SILL_NOD_UI_TEST") != "1") return;
        nodUiStarted = true;
        var log = new List<string>();
        var logPath = Path.Combine(Settings.Dir, "nod-ui-test.txt");
        void Save() { try { File.WriteAllLines(logPath, log); } catch { } }
        void Check(string n, bool ok, string d = "")
        {
            log.Add((ok ? "PASS " : "FAIL ") + n + (ok || d.Length == 0 ? "" : ": " + d.Replace('\n', ' ')));
            Save();
        }
        Save();
        try
        {
            await Task.Delay(1600);
            Check("page ready and Nod server on", pageReady && nod?.On == true);
            using var info = JsonDocument.Parse(File.ReadAllText(Nod.InfoPath));
            int port = info.RootElement.GetProperty("port").GetInt32();
            string key = info.RootElement.GetProperty("key").GetString() ?? "";
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

            async Task<(int code, string body)> Send(string app, string payload)
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, $"http://127.0.0.1:{port}/nod?from={app}");
                req.Headers.TryAddWithoutValidation("X-Sill-Key", key);
                req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
                using var res = await http.SendAsync(req);
                return ((int)res.StatusCode, await res.Content.ReadAsStringAsync());
            }

            async Task<string?> Probe()
            {
                var raw = await EvalJs("JSON.stringify(window.pet&&pet.nodProbe?pet.nodProbe():null)");
                if (string.IsNullOrEmpty(raw) || raw == "null") return null;
                try { return JsonSerializer.Deserialize<string>(raw); }
                catch { return null; }
            }

            async Task<JsonElement?> WaitSigns()
            {
                for (int i = 0; i < 80; i++)
                {
                    await Task.Delay(150);
                    var s = await Probe();
                    if (s == null) continue;
                    try
                    {
                        using var d = JsonDocument.Parse(s);
                        if (d.RootElement.TryGetProperty("alarm", out var al) && al.ValueKind == JsonValueKind.Object
                            && al.TryGetProperty("kind", out var k) && k.GetString() == "批准"
                            && d.RootElement.TryGetProperty("oxB", out var ox) && ox.ValueKind == JsonValueKind.Object
                            && ox.TryGetProperty("是", out _) && ox.TryGetProperty("否", out _))
                            return d.RootElement.Clone();
                    }
                    catch { }
                }
                return null;
            }

            async Task<bool> Cleared()
            {
                var s = await Probe();
                if (s == null) return false;
                try
                {
                    using var d = JsonDocument.Parse(s);
                    return d.RootElement.TryGetProperty("alarm", out var al) && al.ValueKind == JsonValueKind.Null;
                }
                catch { return false; }
            }

            async Task<bool> Click(JsonElement p, string sign)
            {
                var b = p.GetProperty("oxB").GetProperty(sign);
                double x = b[0].GetDouble(), y = b[1].GetDouble();
                var hit = await EvalJs($"pet.hit({F(x)},{F(y)})");
                Check("hit test includes the " + sign + " sign", hit == "true", hit);
                await EvalJs($"(()=>{{const c=document.getElementById('c');c.dispatchEvent(new PointerEvent('pointerdown',{{clientX:{F(x)},clientY:{F(y)},button:0,bubbles:true,pointerId:1}}));c.dispatchEvent(new PointerEvent('pointerup',{{clientX:{F(x)},clientY:{F(y)},button:0,bubbles:true,pointerId:1}}));return true;}})()");
                return hit == "true";
            }

            var t1 = Send("claude", """{"tool_name":"Bash","tool_input":{"command":"ui-allow"}}""");
            var p1 = await WaitSigns();
            Check("pet draws approval signs", p1 != null);
            if (p1 is { } one)
            {
                Check("approval skips the typewriter speech", one.TryGetProperty("said", out var sd) && sd.ValueKind == JsonValueKind.False);
                await Task.Delay(400);
                Check("page-drawn permission bubble window shown", ob is { IsVisible: true } && obR != null);
                var shot = await win.CapturePageAsync(Path.Combine(Settings.Dir, "nod-ui-test.png"));
                log.Add((shot ? "PASS " : "WARN ") + "page screenshot captured");
                await Click(one, "是");
                var r = await t1;
                Check("clicking yes returns Claude allow", r.code == 200 && r.body.Contains("\"behavior\":\"allow\""), r.code + " " + r.body);
                await Task.Delay(1700);
                Check("signs clear after a decision", await Cleared());
            }
            else await t1;

            var t2 = Send("claude", """{"tool_name":"Bash","tool_input":{"command":"ui-deny"}}""");
            var p2 = await WaitSigns();
            Check("second prompt draws signs again", p2 != null);
            if (p2 is { } two)
            {
                await Click(two, "否");
                var r = await t2;
                Check("clicking no returns Claude deny", r.code == 200 && r.body.Contains("\"behavior\":\"deny\""), r.code + " " + r.body);
                await Task.Delay(1700);
                Check("deny also clears the signs", await Cleared());
            }
            else await t2;

            var tw = Send("workbuddy", """{"tool_name":"Bash","tool_input":{"command":"ui-wb-allow"}}""");
            var pw = await WaitSigns();
            Check("WorkBuddy prompt draws signs", pw != null);
            if (pw is { } wb)
            {
                await Click(wb, "是");
                var r = await tw;
                Check("clicking yes returns WorkBuddy allow", r.code == 200 && r.body.Contains("\"behavior\":\"allow\""), r.code + " " + r.body);
                await Task.Delay(1700);
            }
            else await tw;
            var t3 = Send("dsh", """{"tool_name":"write_file","display_reason":{"en":"Write outside the workspace","zh":"写工作区外的文件"}}""");
            var p3 = await WaitSigns();
            Check("DSH prompt draws signs", p3 != null);
            if (p3 is { } three)
            {
                await Click(three, "是");
                var r = await t3;
                Check("clicking yes returns DSH allow", r.code == 200 && r.body.Contains("\"allow\""), r.code + " " + r.body);
                await Task.Delay(1400);
            }
            else await t3;

            await EvalJs("pet.perch(true,1,false,false)");
            var t4 = Send("claude", """{"tool_name":"Bash","tool_input":{"command":"ui-perched-allow"}}""");
            var p4 = await WaitSigns();
            Check("perched approval draws OX signs instead of the triangle", p4 != null && p4.Value.TryGetProperty("side", out var ps) && ps.GetInt32() == 1);
            if (p4 is { } four)
            {
                await Click(four, "是");
                var r = await t4;
                Check("perched yes returns allow through mapped hit regions", r.code == 200 && r.body.Contains("\"behavior\":\"allow\""), r.code + " " + r.body);
                await Task.Delay(1700);
            }
            else await t4;
            await EvalJs("pet.perch(false,0,false,false)");
        }
        catch (Exception e) { Check("ui test harness", false, e.GetType().Name + ": " + e.Message); }
        Save();
        Ui(Bye);
    }

    void Ui(Action a)
    {
        var d = Application.Current?.Dispatcher;
        if (d != null && !d.CheckAccess())
        {
            try { d.BeginInvoke(a); } catch { }
            return;
        }
        a();
    }

    bool NodOn()
    {
        nod ??= new Nod();
        nod.OnAsk = a => Ui(() => NodIn(a));
        nod.OnGone = id => Ui(() => NodOut(id));
        bool ok = nod.Start();
        if (!ok) Log.W("nod server did not start");
        return ok;
    }

    const double NODGIVE = 120, NODHERE = 30;
    readonly Dictionary<int, Nod.Ask> nodMk = new();
    readonly HashSet<int> nodHand = new();
    int nodSeen;
    string? dueUp;
    readonly List<string> dueQ = new();

    void NodIn(Nod.Ask a)
    {
        if (!shown || !pageReady)
        {
            nod?.Answer(a.Id, Nod.Held(a.App) ? "pass" : "drop");
            return;
        }
        if (nodQ.Count == 0 && dueUp is { } d)
        {
            dueQ.Insert(0, d);
            dueUp = null;
        }
        nodQ.Add(a);
        if (nodQ.Count == 1) NodShow();
    }

    async void NodShow()
    {
        if (!pageReady) return;
        if (nodQ.Count == 0)
        {
            if (dueUp == null && dueQ.Count > 0)
            {
                var l = dueQ[0];
                dueQ.RemoveAt(0);
                DueRaise(l);
            }
            return;
        }
        var a = nodQ[0];
        if (nodUp == a.Id) return;
        nodUp = a.Id;
        nodSeen = 0;
        nodGoneN = 0;
        bool ox = true;
        if (a.App is "kiro" or "codex")
        {
            ox = false;
            for (int i = 0; i < 12 && !ox; i++)
            {
                ox = await Task.Run(() => NodPress.Sure(a));
                if (!ox) await Task.Delay(250);
                if (nodUp != a.Id) return;
            }
        }
        if (ox)
        {
            nodHand.Remove(a.Id);
            Js($"pet.knock({Q(a.Text)},1,false,'批准',{a.Id})");
        }
        else
        {
            nodHand.Add(a.Id);
            Js($"pet.knock({Q(Nod.Name(a.App) + Tr("，等你点头"))},1,false,'点头',{a.Id})");
        }
        if (Debug) Log.W($"nod up {a.Id} {a.App} {(ox ? "ox" : "hand")}");
        NodWait(a);
    }

    int nodGoneN;

    void NodWait(Nod.Ask a) => Later(1000, async () =>
    {
        if (nodUp != a.Id) return;
        if (Native.IdleSeconds() < NODHERE) nodSeen++;
        if (nodSeen >= NODGIVE) { NodGive(a); return; }
        if (a.App is "kiro" or "codex" && !nodHand.Contains(a.Id) && nodSeen % 2 == 0)
        {
            bool there = await Task.Run(() => NodPress.Sure(a));
            if (nodUp != a.Id) return;
            nodGoneN = there ? 0 : nodGoneN + 1;
            if (nodGoneN >= 2) { nodGoneN = 0; NodOut(a.Id); return; }
        }
        NodWait(a);
    });

    void NodLower(int id)
    {
        if (nodHand.Remove(id)) Js("pet.knock(null)");
        else Js($"pet.nodOff({id})");
    }

    void NodGive(Nod.Ask a)
    {
        if (Debug) Log.W($"nod missed {a.Id}");
        nodUp = 0;
        NodLower(a.Id);
        if (Nod.Held(a.App)) nod?.Answer(a.Id, "pass");
        nodQ.RemoveAll(x => x.Id == a.Id);
        nodMk[a.Id] = a;
        Js($"pet.nodMark({a.Id},true)");
        NodNext();
    }

    void NodNext() => Later(1400, NodShow);

    void NodReady()
    {
        pageReady = true;
        foreach (var i in nodMk.Keys) Js($"pet.nodMark({i},true)");
        if (nodQ.Count == 0) return;
        nodUp = 0;
        NodShow();
    }

    void NodOut(int id)
    {
        if (Debug) Log.W($"nod out {id}");
        if (nodMk.Remove(id)) Js($"pet.nodMark({id},false)");
        bool was = nodQ.Count > 0 && nodQ[0].Id == id;
        nodQ.RemoveAll(x => x.Id == id);
        if (!was) { nodHand.Remove(id); return; }
        if (nodUp == id)
        {
            nodUp = 0;
            NodLower(id);
        }
        NodNext();
    }

    void NodTap(string k, int id)
    {
        var a = nodQ.FirstOrDefault(x => x.Id == id);
        if (a == null) return;
        if (a.App is "claude" or "workbuddy" && k != "窗" && nod?.LetGo(id) == true) Nod.Bring(a.Pid, a.App);
        else if (Nod.Held(a.App) || k == "窗")
        {
            nod?.Answer(id, k == "是" ? "allow" : k == "否" ? "deny" : "pass");
            if (k == "窗") Nod.Bring(a.Pid, a.App);
        }
        else
        {
            bool yes = k == "是";
            Task.Run(() =>
            {
                var r = NodPress.Press(a, yes);
                if (r != null)
                {
                    Log.W("nod press: " + r);
                    Ui(() => Nod.Bring(a.Pid, a.App));
                }
            });
        }
        nodQ.RemoveAll(x => x.Id == id);
        nodHand.Remove(id);
        if (nodUp == id) nodUp = 0;
        NodNext();
    }

    void NodAck()
    {
        if (nodUp != 0 && nodHand.Contains(nodUp) && nodQ.FirstOrDefault(x => x.Id == nodUp) is { } a)
        {
            nodHand.Remove(a.Id);
            nodQ.RemoveAll(x => x.Id == a.Id);
            nodUp = 0;
            Nod.Bring(a.Pid, a.App);
            NodNext();
            return;
        }
        if (dueUp != null)
        {
            dueUp = null;
            if (nodQ.Count == 0) NodNext();
        }
    }

    void NodMarkTap(int id)
    {
        if (nodMk.TryGetValue(id, out var a)) Nod.Bring(a.Pid, a.App);
    }

    void DueKnock(string line)
    {
        if (nodQ.Count > 0 || dueUp != null) { dueQ.Add(line); return; }
        DueRaise(line);
    }

    void DueRaise(string line)
    {
        dueUp = line;
        Js($"pet.knock({Q(line)},1,true,'到点')");
    }

    HandWindow? ob;
    Rc? obR;
    Rc obScr;
    int obScrAt;

    void ObSet(JsonElement o)
    {
        if (o.ValueKind != JsonValueKind.Object || !o.TryGetProperty("x", out var xv) || !o.TryGetProperty("y", out var yv)
            || !o.TryGetProperty("w", out var wv) || !o.TryGetProperty("h", out var hv) || wv.GetDouble() <= 0 || hv.GetDouble() <= 0)
        {
            obR = null;
            ob?.Hide();
            return;
        }
        if (ob == null)
        {
            ob = new HandWindow();
            ob.Show();
        }
        if (o.TryGetProperty("png", out var pv) && pv.ValueKind == JsonValueKind.String) ob.SetImage(pv.GetString()!);
        bool fresh = obR == null;
        obR = new Rc(xv.GetDouble(), yv.GetDouble(), wv.GetDouble(), hv.GetDouble());
        if (fresh) obScr = default;
        ObTick();
    }

    void ObTick()
    {
        if (obR is not { } r || ob == null) return;
        if (!shown || Alpha < 0.5 || ClearWindow.Hushed)
        {
            if (ob.IsVisible) ob.Hide();
            return;
        }
        var f = win.Frame;
        var v = Area;
        double k = win.PageScale;
        var sc = new Rc((v.L - f.L) / k, (v.T - f.T) / k, v.W / k, v.H / k);
        if (sc != obScr && (ticks - obScrAt >= 6 || obScr == default))
        {
            obScr = sc;
            obScrAt = ticks;
            Js($"pet.scr({F(sc.L)},{F(sc.T)},{F(sc.R)},{F(sc.B)})");
        }
        double w = r.W * k, h = r.H * k;
        double x = Math.Clamp(f.L + r.L * k, v.L, Math.Max(v.L, v.R - w));
        double y = Math.Clamp(f.T + r.T * k, v.T, Math.Max(v.T, v.B - h));
        ob.SetFrame(new Rc(x, y, w, h));
        bool fresh = !ob.IsVisible;
        if (fresh) ob.Show();
        if (fresh || ticks % 15 == 0) ob.Order(Native.HWND_TOPMOST);
    }
    void DoNod()
    {
        bool on = !ud.Bool("nod");
        var E = Nod.Plan(on);
        if (on)
        {
            using var f = new WF.Form
            {
                Text = Tr("喊我审批"), FormBorderStyle = WF.FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
                StartPosition = WF.FormStartPosition.CenterScreen, AutoSize = true, AutoSizeMode = WF.AutoSizeMode.GrowAndShrink,
                Padding = new WF.Padding(12), TopMost = true, ShowInTaskbar = false,
            };
            var t = new WF.FlowLayoutPanel { FlowDirection = WF.FlowDirection.TopDown, AutoSize = true };
            t.Controls.Add(new WF.Label { Text = Tr(E.Count == 0 ? "钩子已经装好了" : "开了以后，这几个文件要改："), AutoSize = true });
            if (E.Count > 0)
            {
                var diff = Nod.Diff(E);
                var box = new WF.TextBox
                {
                    Multiline = true, ReadOnly = true, WordWrap = false, ScrollBars = WF.ScrollBars.Both,
                    Font = new SD.Font("Consolas", 10.5f), Width = 600, Height = 300, Text = diff, TabStop = false,
                };
                t.Controls.Add(box);
            }
            var row = new WF.FlowLayoutPanel { AutoSize = true };
            var ok = new WF.Button { Text = Tr("好"), DialogResult = WF.DialogResult.OK, AutoSize = true };
            var no = new WF.Button { Text = Tr("取消"), DialogResult = WF.DialogResult.Cancel, AutoSize = true };
            row.Controls.Add(ok);
            row.Controls.Add(no);
            t.Controls.Add(row);
            f.Controls.Add(t);
            f.AcceptButton = ok;
            f.CancelButton = no;
            f.Shown += (_, _) => { f.Activate(); ok.Focus(); };
            if (f.ShowDialog() != WF.DialogResult.OK) return;
        }
        if (Nod.Apply(E) is { } err)
        {
            WF.MessageBox.Show(err, Tr("没改成"), WF.MessageBoxButtons.OK, WF.MessageBoxIcon.Warning);
            return;
        }
        ud.Set("nod", on);
        if (on)
        {
            if (!NodOn())
            {
                ud.Set("nod", false);
                WF.MessageBox.Show(Tr("没改成"), Tr("没改成"), WF.MessageBoxButtons.OK, WF.MessageBoxIcon.Warning);
            }
        }
        else
        {
            nod?.Stop();
            foreach (var a in nodQ.ToList()) nod?.Answer(a.Id, "pass");
            foreach (var i in nodMk.Keys) Js($"pet.nodMark({i},false)");
            nodMk.Clear();
        }
    }
}
