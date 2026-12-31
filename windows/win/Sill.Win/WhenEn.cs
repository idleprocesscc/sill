using Microsoft.Recognizers.Text;
using Microsoft.Recognizers.Text.DateTime;

namespace Sill;

static partial class When
{
    const string ACT =
        "\\b(due|deadline|by|before|until|expires?|expiring|ends?|ending|renews?|renewal|will be charged|rsvp|submit|reply|respond|register|appointment|meeting|call|interview|flight|departs?|check[- ]?in|pick ?up|deliver(y|ed)?|remind(er)?|don't forget|cancel(l?ed)?|terminated|suspended|closed)\\b";

    static readonly Lazy<DateTimeModel> dtModel = new(() => new DateTimeRecognizer(Culture.English).GetDateTimeModel());

    public static void WarmEn() => System.Threading.Tasks.Task.Run(() => { try { dtModel.Value.Parse("tomorrow at 3pm", DateTime.Now); } catch { } });

    record Hit(int Start, int Len, DateTime At, TimeSpan Dur);

    static string? G(IDictionary<string, string> v, string k) => v.TryGetValue(k, out var x) ? x : null;

    static DateTime? Dt(IDictionary<string, string> v, string k) =>
        v.TryGetValue(k, out var s) && DateTime.TryParse(s, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var d) ? d : null;

    static List<Hit> Dates(string s, DateTime now)
    {
        var o = new List<(Hit h, string kind)>();
        List<ModelResult> R;
        try { R = dtModel.Value.Parse(s, now); } catch { return new(); }
        foreach (var x in R)
        {
            if (x.TypeName.EndsWith(".duration") || x.TypeName.EndsWith(".set")) continue;
            if (!x.Resolution.TryGetValue("values", out var vo) || vo is not IEnumerable<object> vs) continue;
            var V = vs.OfType<IDictionary<string, string>>().ToList();
            if (V.Count == 0) continue;
            var tx0 = G(V[0], "timex") ?? "";
            if (Has(tx0, "^\\d{4}$|P3M|-Q\\d")) continue;
            var TX = V.Select(v => G(v, "timex") ?? "").Distinct().ToList();
            if (TX.Count == 2 && M(TX[0], "T(\\d\\d)") is { } h0 && M(TX[1], "T(\\d\\d)") is { } h1
                && Math.Abs(int.Parse(h0[1]) - int.Parse(h1[1])) == 12)
            {
                int lo = Math.Min(int.Parse(h0[1]), int.Parse(h1[1]));
                var keep = lo is >= 1 and <= 7 ? (int.Parse(h0[1]) > lo ? TX[0] : TX[1]) : (int.Parse(h0[1]) == lo ? TX[0] : TX[1]);
                V = V.Where(v => G(v, "timex") == keep).ToList();
            }
            bool week = tx0.Contains('W');
            DateTime? Pick(Func<IDictionary<string, string>, DateTime?> f)
            {
                var all = V.Select(f).Where(d => d != null).Select(d => d!.Value).ToList();
                if (all.Count == 0) return null;
                return week ? all.FirstOrDefault(d => d >= now.Date, all[^1]) : all[0];
            }
            DateTime? at; TimeSpan dur = TimeSpan.Zero;
            string kind = x.TypeName.EndsWith(".time") ? "time" : x.TypeName.EndsWith(".date") ? "date" : "";
            if (x.TypeName.EndsWith("range"))
            {
                var a = Pick(v => Dt(v, "start"));
                var b = Pick(v => Dt(v, "end"));
                if (a == null && b == null) continue;
                if (a == null && b != null && G(V[0], "sourceEntity") == "datetimerange" && b.Value.TimeOfDay == TimeSpan.Zero)
                    b = b.Value.AddDays(-1);
                if (a != null && b != null) { at = a; dur = b.Value - a.Value; }
                else at = a ?? b;
                if (x.TypeName.EndsWith(".timerange") && at != null) { at = now.Date + at.Value.TimeOfDay; kind = "time"; }
            }
            else if (kind == "time")
            {
                var t = Pick(v => Dt(v, "value"));
                if (t == null) continue;
                at = now.Date + t.Value.TimeOfDay;
            }
            else at = Pick(v => Dt(v, "value"));
            if (at == null) continue;
            int st = Math.Clamp(x.Start, 0, s.Length), ln = Math.Clamp(x.End - x.Start + 1, 0, s.Length - st);
            o.Add((new Hit(st, ln, at.Value, dur), kind));
        }
        for (int i = 0; i < o.Count; i++)
            for (int j = 0; j < o.Count; j++)
            {
                if (i == j || o[i].kind != "time" || o[j].kind != "date") continue;
                var (a, b) = o[i].h.Start < o[j].h.Start ? (o[i].h, o[j].h) : (o[j].h, o[i].h);
                int g0 = a.Start + a.Len, g1 = b.Start;
                if (g1 < g0 || g1 - g0 > 14 || !Has(s.Substring(g0, g1 - g0), "^[\\s,]*(?:[A-Z]{2,4}|UTC|GMT)?[\\s,]*(?:on\\s+)?$", true)) continue;
                var t = o[i].h.At.TimeOfDay;
                var m = new Hit(a.Start, b.Start + b.Len - a.Start, o[j].h.At.Date + t, TimeSpan.Zero);
                o[Math.Min(i, j)] = (m, "datetime");
                o.RemoveAt(Math.Max(i, j));
                i = -1;
                break;
            }
        return o.Select(x => x.h).ToList();
    }
    static IEnumerable<string> Sentences(string t) =>
        Rx("(?<=[.!?])(?<!\\b(?:[A-Za-z]{1,4}|[ap]\\.m|[AP]\\.M|e\\.g|i\\.e)\\.)\\s+(?=[\"'(\\[A-Z0-9])").Split(t)
            .SelectMany(x => x.Split('\n'))
            .Select(x => Trim(x, " •-*\t\r"))
            .Where(x => x.Length > 3);

    public static Due? En(string t, DateTime now)
    {
        if (!Has(t, ACT, true)) return null;
        foreach (var s0 in Sentences(t))
        {
            if (!Has(s0, ACT, true)) continue;
            var s = Rep(s0, "\\b([0-3]?[0-9])(?:st|nd|rd|th)?(?: of)? (Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*\\.?,? (20[0-9]{2})\\b",
                "$2 $1, $3", true);
            foreach (var g in Dates(s, now))
            {
                var d = g.At;
                var w = s.Substring(g.Start, g.Len);
                if (g.Dur > TimeSpan.Zero && Has(w, "\\b(ends?|until|till|through|thru)\\b", true)) d += g.Dur;
                bool clock = Has(w, "[0-9]:[0-9]{2}|\\b[0-9]{1,2} ?[ap]\\.?m|noon|midnight|\\bin [0-9]+ ?(hours?|hrs?|minutes?|mins?)\\b", true);
                if (!Has(w, "[0-9]|today|tonight|tomorrow|mon|tue|wed|thu|fri|sat|sun", true)
                    || Has(s, "^(published|posted|updated|sent|created)\\b", true)) continue;
                if (!Has(w, "20[0-9]{2}") && d < now.Date && (now - d).TotalDays > 90) d = d.AddYears(1);
                if (!clock) d = At(d, 18, 0);
                if (!(d > now && (d - now).TotalDays < 370)) continue;
                bool sub = Has(s, "\\b(expires?|expiring|ends?|ending|renews?|renewal|charged|trial|cancel(l?ed)?|terminated|suspended)\\b", true);
                var day = d.Date;
                var ring = sub ? At(day.AddDays(-1), 10, 0)
                    : clock ? d - TimeSpan.FromSeconds((d - now).TotalHours > 6 ? 2 * 3600 : 1800)
                    : At(d, 9, 0);
                if (ring <= now) ring = Min(now.AddSeconds(1800), d.AddSeconds(-60));
                var keep = Rx("^(ends?|expires?|renews?)\\b", true).Match(w);
                var q = s.Substring(0, g.Start) + (keep.Success ? keep.Value : "") + s.Substring(g.Start + g.Len);
                q = Rep(q, "\\s*\\b(on|at|by|before|until|in|from)\\b\\s*(?=[.,!?]|$)", "", true);
                q = Rep(q, "^(please|your|dear \\w+,|hi \\w+,|reminder:|just a reminder that)\\s+", "", true);
                q = Rep(q, "\\b(to|on|at|by) (?=(in|at|on)\\b)", "");
                q = Rep(q, "\\s{2,}", " ");
                q = Trim(q, " .,!?:-");
                if (q.Length > 0) q = char.ToUpperInvariant(q[0]) + q[1..];
                return new Due(d, Max(ring, now.AddSeconds(60)), Len(q) > 80 ? Prefix(q, 78) + "…" : q, clock);
            }
        }
        return null;
    }
}
