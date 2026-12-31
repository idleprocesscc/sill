using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Windows.Threading;

namespace Sill;

sealed class Radio
{
    public sealed class St
    {
        public string id { get; set; } = "";
        public string kind { get; set; } = "";
        public string name { get; set; } = "";
        public string line { get; set; } = "";
        public string tz { get; set; } = "";
        public double lat { get; set; }
        public double lng { get; set; }
        public string url { get; set; } = "";
        public string? orca { get; set; }
        public double? mean { get; set; }
        public double fm { get; set; }
        public Dictionary<string, string>? from { get; set; }
    }

    readonly Pet pet;
    readonly Settings ud;
    readonly List<St> L;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(7) };

    St? cur;
    bool on, tuning, lost;
    int turn, tuneMore;
    float vol;
    double tuneStart, lastHealth, lastT, prevT;
    int still;

    public bool On => on;
    public bool Tuning => tuning;
    public St? Current => cur;
    public float VolumeValue => vol;

    static double Now => System.Diagnostics.Stopwatch.GetTimestamp() / (double)System.Diagnostics.Stopwatch.Frequency;
    static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

    public Radio(Pet p, Settings s)
    {
        pet = p;
        ud = s;
        vol = (float)Math.Clamp(ud.Num("fmVol") ?? 0.8, 0, 1);
        try
        {
            var file = Path.Combine(AppContext.BaseDirectory, "web", "stations.json");
            L = JsonSerializer.Deserialize<List<St>>(File.ReadAllText(file),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        }
        catch (Exception x) { Log.W("stations load failed: " + x.GetType().Name); L = new(); }
        timer.Tick += (_, _) => Pump();
        timer.Start();
    }

    static Radio()
    {
        http.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Edg/131.0 Safari/537.36");
    }

    float Effective => ud.Bool("mute") ? 0 : vol;

    void Js(string code) => _ = pet.EvalJs(code);

    public void Go(string a)
    {
        if (L.Count == 0) return;
        var p = a.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string k = p.Length > 0 ? p[0] : "spin";
        int at = L.FindIndex(x => x.id == (cur?.id ?? ud.Str("fmLast") ?? ""));
        switch (k)
        {
            case "off": Off(); break;
            case "lost":
                cur ??= Any();
                on = true;
                Hiss();
                Lose();
                break;
            case "on": Tune(at >= 0 ? L[at] : Any(), 3); break;
            case "left":
            case "right":
                Tune(L[((at < 0 ? 0 : at) + (k == "right" ? 1 : L.Count - 1)) % L.Count], 3);
                break;
            case "tune":
                if (p.Length < 2) return;
                string q = p[1];
                int hit = L.FindIndex(x => x.id == q);
                if (hit < 0)
                {
                    double target = double.TryParse(q, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : 98;
                    hit = L.Select((x, i) => (i, d: Math.Abs(x.fm - target))).MinBy(x => x.d).i;
                }
                if (hit >= 0) Tune(L[hit], 0);
                break;
            default: Tune(Any(), 3); break;
        }
    }

    St Any()
    {
        var A = L.Where(x => x.id != cur?.id).ToList();
        if (A.Count == 0) return L[0];
        var kinds = new[] { "mic", "mic", "mic", "mic", "mic", "sea", "sea", "radio", "radio", "radio", "radio", "radio" };
        string k = kinds[Random.Shared.Next(kinds.Length)];
        var K = A.Where(x => x.kind == k).ToList();
        return (K.Count > 0 ? K : A)[Random.Shared.Next(K.Count > 0 ? K.Count : A.Count)];
    }

    async void Tune(St c, int more)
    {
        int me = ++turn;
        tuneMore = more;
        tuneStart = Now;
        lastHealth = tuneStart;
        lastT = prevT = 0;
        still = 0;
        cur = c;
        on = true;
        tuning = true;
        lost = false;
        if (Pet.Debug) Log.W($"radio tune {c.id} more={more}");
        Js($"window.sillRadio&&(sillRadio.stop(),sillRadio.volume({F(Effective)}),sillRadio.hiss(1))");
        SendCard();
        string? url;
        try { url = await Resolve(c); }
        catch { url = c.url; }
        if (turn != me || !tuning) return;
        double target = c.kind == "radio" ? -21.0 : -26.0;
        double want = Math.Clamp(target - (c.mean ?? -24), -14, 30);
        double gain = Math.Pow(10, want / 20);
        Js($"window.sillRadio&&sillRadio.play({me},{JsonSerializer.Serialize(url)},{F(gain)},{F(Effective)})");
    }

    static async Task<string?> Resolve(St c)
    {
        if (string.IsNullOrEmpty(c.orca)) return c.url;
        try
        {
            var t = (await http.GetStringAsync(c.orca + "/latest.txt")).Trim();
            if (Regex.IsMatch(t, "^[0-9]+$")) return $"{c.orca}/hls/{t}/live.m3u8";
        }
        catch { }
        return c.url;
    }

    void Hiss() => Js($"window.sillRadio&&(sillRadio.volume({F(Effective)}),sillRadio.hiss(1))");

    public void OnEvent(JsonElement d)
    {
        if (!d.TryGetProperty("ev", out var ev)) return;
        string e = ev.GetString() ?? "";
        int id = -1;
        if (d.TryGetProperty("id", out var iv) && iv.TryGetInt32(out var v)) id = v;
        if (id != turn) return;
        if (e == "time" && d.TryGetProperty("t", out var tv) && tv.TryGetDouble(out var t))
        {
            lastT = t;
            if (tuning && !lost && t > 0.25 && Now - tuneStart > 1.4) Land();
        }
        else if (e is "error" or "ended")
        {
            if (Pet.Debug) Log.W($"radio {e} {cur?.id}");
            if (tuning && !lost) Miss(turn, tuneMore);
            else if (!tuning && on && cur != null) Tune(cur, 1);
        }
    }

    void Pump()
    {
        if (tuning && !lost && Now - tuneStart > 12) { Miss(turn, tuneMore); return; }
        if (!on || tuning || cur == null) return;
        double now = Now;
        if (now - lastHealth < 4) return;
        if (lastT > prevT + 0.2) still = 0; else still++;
        prevT = lastT;
        lastHealth = now;
        if (still >= 3)
        {
            still = 0;
            Tune(cur, 0);
        }
    }

    void Land()
    {
        if (cur == null) return;
        tuning = false;
        still = 0;
        lastHealth = Now;
        prevT = lastT;
        if (Pet.Debug) Log.W("radio land " + cur.id);
        ud.Set("fmLast", cur.id);
        Js("window.sillRadio&&sillRadio.hush()");
        Js($"window.sillRadio&&sillRadio.volume({F(Effective)})");
        SendCard();
    }

    void Miss(int me, int more)
    {
        if (turn != me) return;
        if (more > 0) Tune(Any(), more - 1);
        else Lose();
    }

    void Lose()
    {
        int me = ++turn;
        on = true;
        tuning = true;
        lost = true;
        if (Pet.Debug) Log.W("radio lose " + (cur?.id ?? "-"));
        Hiss();
        SendCard(lost: true);
        Pet.Later(1800, () => { if (turn == me) Js("window.sillRadio&&sillRadio.hush()"); });
        Pet.Later(15000, () => { if (turn == me) Off(); });
    }

    void Off()
    {
        turn++;
        on = false;
        tuning = false;
        lost = false;
        if (Pet.Debug) Log.W("radio off");
        Js("window.sillRadio&&sillRadio.stop()");
        _ = pet.ClearCacheAsync();
        SendCard();
    }

    void SendCard(bool lost = false)
    {
        if (cur == null)
        {
            pet.Js("pet.fm({on:false})");
            return;
        }
        var c = cur;
        var from = new JsonObject();
        if (c.from != null) foreach (var kv in c.from) from[kv.Key] = kv.Value;
        var l = DateTimeOffset.Now;
        try { l = TimeZoneInfo.ConvertTime(DateTimeOffset.Now, TimeZoneInfo.FindSystemTimeZoneById(c.tz)); } catch { }
        var o = new JsonObject
        {
            ["id"] = c.id, ["kind"] = c.kind, ["fm"] = c.fm, ["name"] = c.name, ["line"] = c.line,
            ["tz"] = c.tz, ["lat"] = c.lat, ["lng"] = c.lng, ["from"] = from,
            ["local"] = l.ToString("HH:mm", CultureInfo.InvariantCulture), ["hour"] = l.Hour,
            ["on"] = on, ["tuning"] = tuning,
        };
        if (lost) o["lost"] = true;
        pet.Js($"pet.fm({o.ToJsonString()})");
    }

    public void SetVolume(float v, bool echo)
    {
        vol = Math.Clamp(v, 0, 1);
        ud.Set("fmVol", (double)vol);
        Js($"window.sillRadio&&sillRadio.volume({F(Effective)})");
        if (echo) pet.Js($"pet.vol({F(vol)})");
    }

    public void ApplyVolume() => SetVolume(vol, echo: false);

    public void OnReady()
    {
        pet.Js($"pet.vol({F(vol)},true)");
        Js($"window.sillRadio&&sillRadio.volume({F(Effective)})");
        if (!on) return;
        if (cur != null) Tune(cur, 0);
        else SendCard();
    }
}
