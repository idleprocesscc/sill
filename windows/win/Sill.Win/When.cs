using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Sill;

static partial class When
{
    public record Due(DateTime At, DateTime Ring, string What, bool Clock, bool Soon = false);

    const string HAN = "[\u3400-\u4DBF\u4E00-\u9FFF\uF900-\uFAFF]";

    static string Nfkc(string s) => s.Normalize(NormalizationForm.FormKC);

    static readonly Dictionary<(string, bool), Regex> cache = new();
    static Regex Rx(string p, bool ci = false)
    {
        lock (cache)
        {
            if (!cache.TryGetValue((p, ci), out var r))
                cache[(p, ci)] = r = new Regex(p, (ci ? RegexOptions.IgnoreCase : RegexOptions.None) | RegexOptions.CultureInvariant);
            return r;
        }
    }

    public static string[]? M(string t, string r)
    {
        var g = Rx(r).Match(t);
        if (!g.Success) return null;
        return Enumerable.Range(0, g.Groups.Count).Select(i => g.Groups[i].Success ? g.Groups[i].Value : "").ToArray();
    }

    static bool Has(string s, string r, bool ci = false) => Rx(r, ci).IsMatch(s);
    static string Rep(string s, string r, string with, bool ci = false) => Rx(r, ci).Replace(s, with);

    static string Swap(string s, string r, Func<string[], string> f) =>
        Rx(r, true).Replace(s, g => f(Enumerable.Range(0, g.Groups.Count).Select(i => g.Groups[i].Success ? g.Groups[i].Value : "").ToArray()));

    static string Trim(string s, string chars) => s.Trim(chars.ToCharArray());

    static int Len(string s) => new StringInfo(s).LengthInTextElements;
    static string Prefix(string s, int n) { var si = new StringInfo(s); return si.LengthInTextElements <= n ? s : si.SubstringByTextElements(0, n); }

    static DateTime Lenient(int y, int mo, int d) => new DateTime(y, 1, 1).AddMonths(mo - 1).AddDays(d - 1);
    static DateTime At(DateTime day, int h, int mi) => day.Date.AddHours(h).AddMinutes(mi);
    static int Wk(DateTime d) => ((int)d.DayOfWeek + 6) % 7;
    static bool Weekend(DateTime d) => d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    public static string? Rule(string t0)
    {
        var t = Cn(Nfkc(t0));
        const string N = "([0-9]{1,3}|[一二两三四五六七八九十]{1,3})?";
        if (M(t, "每隔?" + N + "个?(半)?(分钟|小时|钟头)") is { } g && !(g[1].Length == 0 && g[3] == "分钟"))
        {
            int n = Num(g[1]) ?? (g[2].Length == 0 ? 1 : 0);
            int k = g[3] == "分钟" ? n : n * 60 + (g[2].Length == 0 ? 0 : 30);
            if (k < 5) return null;
            int a = 9, b = 23;
            if (M(t, "([0-9]{1,2}|[一二两三四五六七八九十]{1,3})点?(?:到|至|-|~)([0-9]{1,2}|[一二两三四五六七八九十]{1,3})点") is { } r
                && Num(r[1]) is int x && Num(r[2]) is int y0)
            {
                int y = y0;
                if (y <= x && y < 12) y += 12;
                if (x < 24 && y <= 24 && x < y) { a = x; b = y; }
            }
            return $"every:{k}:{a}:{b}";
        }
        const string MM = "([0-9]{1,2}|[一二两三四五六七八九十]{1,3})";
        if (M(t, "每个?月(?:的)?" + MM + "[号日]") is { } g2 && Num(g2[1]) is int d && d > 0 && d < 32) return $"month:{d}";
        if (M(t, "隔(天|日)(?!就|再)") != null && M(t, "每隔") == null) return "days:2";
        if (M(t, "隔周") != null) return "days:14";
        if (M(t, "每(隔)?" + MM + "个?(天|日|周|星期|礼拜)(?![一二三四五六日天])") is { } g3 && Num(g3[2]) is int n3 && n3 > 0)
        {
            int k = (n3 + (g3[1].Length == 0 ? 0 : 1)) * (g3[3] is "天" or "日" ? 1 : 7);
            if (k > 1 && k < 400) return $"days:{k}";
        }
        if (M(t, "工作日|每个?上班") != null) return "work";
        if (M(t, "每个?(周|星期|礼拜)[一二三四五六日天](?!次|回)") != null) return "week";
        if (M(t, "每[天日]|每个?(早上|晚上|中午|早|晚)") != null) return "day";
        return null;
    }

    public static DateTime? Next(string? r, DateTime at, DateTime now)
    {
        if (r == null) return null;
        if (r.StartsWith("every:"))
        {
            var q = r.Split(':').Skip(1).Select(x => int.TryParse(x, out var v) ? v : -1).ToArray();
            if (q.Length != 3) return null;
            var c = (now > at ? now : at).AddMinutes(q[0]);
            int h = c.Hour;
            if (h >= q[1] && h < q[2]) return c;
            var d = h < q[1] ? c : c.AddDays(1);
            return At(d, q[1], 0);
        }
        if (M(r, "^month:([0-9]+)$") is { } g) return Month(int.Parse(g[1]), at, now > at ? now : at);
        int step = M(r, "^days:([0-9]+)$") is { } g2 ? int.Parse(g2[1]) : r == "week" ? 7 : 1;
        var dd = at;
        do { dd = dd.AddDays(step); } while (dd <= now || (r == "work" && Weekend(dd)));
        return dd;
    }

    public static DateTime Month(int k, DateTime at, DateTime now)
    {
        var first = new DateTime(now.Year, now.Month, 1);
        while (true)
        {
            int n = DateTime.DaysInMonth(first.Year, first.Month);
            var d = At(first.AddDays(Math.Min(k, n) - 1), at.Hour, at.Minute);
            if (d > now) return d;
            first = first.AddMonths(1);
        }
    }

    const string DO =
        "买|给.{1,6}(?:剪|洗|喂|修|换)|交(?!通|流|叉)|寄|取(?!决)|拿(?!铁)|领|打(?:电话|扫|印|包|疫苗|针|卡)|给.{1,8}(?:打|发|买|送|回|寄|带|写|转)|回(?:复|邮件|信|电话|老家|家乡|国(?!内|外)|.{1,6}(?:消息|微信|邮件|电话))|联系|预约|约|订|定(?=.{0,4}(?:票|酒店|餐|位))|洗|倒垃圾|扔|喂|浇|还(?=.{0,8}(?:书|钱|款|卡|车|伞|充电))|缴|付|充(?:值|电|话费)|续(?:费|订|签|约)|写|改(?!天|变)|发(?=.{0,8}(?:邮件|快递|消息|文件|稿|票|朋友圈|报告|给))|查(?=.{1,12}$)|带(?!来)|送|修|换(?!句)|整理|收(?:衣服|拾|快递|被子|房租)|晒|遛|剪|理发|健身|跑步|复(?:诊|查|习)|开会|提交|准备|完成|上传|下载|备份|更新|安装|报(?:名|销|税)|体检|吃药|挂号|签(?:字|合同|到)|装|搬|看(?:牙|医生|病|房)|去(?!年|世|掉)|接(?=.{1,8}$)|关(?:窗|灯|门|火|空调)|练|背(?=.{0,3}(?:单词|书))|做(?=.{1,10}$)";
    const string DOEN =
        "buy|get(?! well| lost| real| over| used)|pick up|call|email|e-mail|text|message|pay|send|mail|return|book|reserve|schedule|cancel|renew|submit|finish|write|read|review|reply|clean|wash|water|feed|walk|fix|repair|replace|order|print|sign|update|backup|back up|pack|prepare|make|bring|take|drop off|ask|check|visit|clear|move|install|remember to|don't forget";

    public static bool Task(string s0)
    {
        var s = s0.Trim(' ');
        bool Hit(string r) => Has(s, r, true);
        if (Len(s) < 2 || Hit("https?://|[?？]|[吗呢吧啊呀哦了]$|[=<>{}]|^[^\\p{L}]*$")) return false;
        if (Has(s, "[ぁ-ヿ]"))
            return Len(s) <= 24 && Hit("(買う|買い物|出す|提出|返信|返却|返す|電話|予約|払う|支払い|送る|洗う|掃除|洗濯|準備|確認|申し込み|更新|取りに行く|片付け|する|行く|やる)$");
        if (Has(s, HAN))
        {
            if (Len(s) > 20 || Hit("[。；;！!]|[，,].*[，,]|^(?:我|你|他|她|它|这|那|如果|因为|虽然|其实)(?!要|得)")
                || Hit("的[^，,]{1,6}$") && !Hit("^(?:记得|别忘|去|买|取|拿)"))
                return false;
            var c = Rep(s,
                "^(?:今天|明天|后天|今晚|明早|明晚|周末|下?(?:周|星期|礼拜)[一二三四五六日天]|[0-9]{1,2}月[0-9]{1,2}[日号]|[0-9]{1,2}[日号])?(?:早上|上午|中午|下午|晚上)?(?:之?前|内)?\\s*(?:我?要|得|需要)?",
                "");
            return Hit("^(?:要记得|记得|别忘了?|不要忘|待办|todo)") || Has(c, "^(?:去|把.{1,8})?(?:" + DO + ")") && Len(c) > 1;
        }
        var words = s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        return words <= 9 && !Hit("[.;!]\\s+\\S") && Hit("^(?:to[- ]?do:? *|" + DOEN + ")\\b") && words > 1;
    }

    public record Row(string S, bool Box, bool Off, int I, int Head = 0);

    public static List<Row> Read(string t)
    {
        var o = new List<Row>();
        var L = t.Split('\n');
        for (int i = 0; i < L.Length; i++)
        {
            var s = L[i].Trim(' ', '\t', '\r');
            if (s.Length == 0) continue;
            var r = Rx("^([-*+•·] ?\\[[ xX]?\\]|\\[[ xX]?\\]|[-*+•·](?= )) *").Match(s);
            if (r.Success)
            {
                var b = s[r.Length..];
                if (b.Length > 0) o.Add(new Row(b, true, r.Value.ToLowerInvariant().Contains('x'), i));
                continue;
            }
            var h = Rx("^#{1,3} +(?=\\S)").Match(s);
            if (h.Success) { o.Add(new Row(s[h.Length..], false, false, i, h.Value.Count(ch => ch == '#'))); continue; }
            o.Add(new Row(s, false, false, i));
        }
        return o;
    }

    public static string Boxed(string t, string old = "")
    {
        var L = t.Split('\n');
        var R = Read(t);
        if (R.Count == 0 || R.Any(x => x.Head > 0 || Len(x.S) > 40)) return t;
        var O = Read(old).Where(x => x.Box).Select(x => x.S).ToHashSet();
        bool one = R.Count == 1;
        if (one && !R[0].Box && (Parse(R[0].S) != null || Rule(R[0].S) != null)) return t;
        bool some = R.Any(x => x.Box || Task(x.S));
        bool all = R.Count > 1 && R.All(x => x.Box || Len(x.S) <= 14 && !x.S.EndsWith("：") && !x.S.EndsWith(":"))
            && R.Count(x => x.Box || Task(x.S)) * 2 >= R.Count;
        if (!some) return t;
        foreach (var x in R)
            if (!x.Box && !O.Contains(x.S) && (all || Task(x.S)) && M(x.S, HEAD) == null) L[x.I] = "- " + x.S;
        return string.Join("\n", L);
    }

    public static DateTime? Begin(string t0, string? r, DateTime now)
    {
        var t = Cn(Nfkc(t0));
        var a = Parse(t0, now);
        if (r != null && M(r, "^month:([0-9]+)$") is { } g) return a is { } aa ? Month(int.Parse(g[1]), aa, now) : First(r, now);
        if (r == null && M(t, "([0-9]{1,3}|[一二两三四五六七八九十]{1,3})个?(天|周|星期|礼拜)(以|之)?后") is { } g2 && Num(g2[1]) is int n && n > 0)
        {
            var h = a ?? At(now, 9, 0);
            var d = now.AddDays(g2[2] == "天" ? n : n * 7);
            return At(d, h.Hour, h.Minute);
        }
        if (a == null && r == null && Read(t0).Any(x => x.Box)
            && M(t, "(明天|后天)|(下?)(?:周|星期|礼拜)([一二三四五六日天])|([0-9]{1,2})月([0-9]{1,2})[日号]|(?<![0-9月])([0-9]{1,2})[日号](?![线楼门机院床桌店])") is { } g3)
            return Parse(g3[0] + " 09:00", now) is { } p && p > now ? p : null;
        return a ?? (r != null ? First(r, now) : null);
    }

    public static DateTime? First(string r, DateTime now)
    {
        var nine = At(now, 9, 0);
        if (M(r, "^month:([0-9]+)$") is { } g) return Month(int.Parse(g[1]), nine, now);
        return r.StartsWith("days:") ? nine.AddDays(1) : null;
    }

    public static string Label(string? r, DateTime at, Func<string, string> T, string lang)
    {
        var h = at.ToString("H:mm", CultureInfo.InvariantCulture);
        if (r == null) return Clock(at, T, lang);
        if (r.StartsWith("every:"))
        {
            var q = r.Split(':').Skip(1).Select(int.Parse).ToArray();
            return (q[0] % 60 == 0
                    ? (q[0] == 60 ? T("每小时") : T("每 N 小时").Replace("N", (q[0] / 60).ToString()))
                    : T("每 N 分").Replace("N", q[0].ToString()))
                + (q[1] == 9 && q[2] == 23 ? "" : $"  {q[1]}–{q[2]}");
        }
        if (M(r, "^(days|month):([0-9]+)$") is { } g)
        {
            int n = int.Parse(g[2]);
            var w = g[1] == "month" ? "每月 N 号" : n % 7 == 0 ? "每 N 周" : "每 N 天";
            return T(w).Replace("N", (w == "每 N 周" ? n / 7 : n).ToString()) + " " + h;
        }
        var ci = CultureInfo.GetCultureInfo(lang == "en" ? "en-US" : lang == "ja" ? "ja-JP" : "zh-CN");
        var narrow = ci.DateTimeFormat.GetShortestDayName(at.DayOfWeek);
        if (lang == "zh") narrow = narrow.Replace("周", "").Replace("星期", "");
        if (lang == "en") narrow = narrow[..1];
        return (r == "day" ? T("每天 ") : r == "work" ? T("工作日 ") : T("每周") + narrow + " ") + h;
    }

    public static string Clock(DateTime d, Func<string, string> T, string lang)
    {
        var h = d.ToString("H:mm", CultureInfo.InvariantCulture);
        var today = DateTime.Today;
        if (d.Date == today) return h;
        if (d.Date == today.AddDays(1)) return T("明天") + " " + h;
        if ((d.Date - today).TotalDays < 7 && d > today)
        {
            var ci = CultureInfo.GetCultureInfo(lang == "en" ? "en-US" : lang == "ja" ? "ja-JP" : "zh-CN");
            return ci.DateTimeFormat.GetAbbreviatedDayName(d.DayOfWeek) + " " + h;
        }
        return $"{d.Month}/{d.Day} {h}";
    }

    public static string Bare(string s)
    {
        var s0 = s;
        const string N = "([0-9]{1,3}|[零一二两三四五六七八九十]{1,3})";
        var t = Cn(s);
        foreach (var r in new[]
        {
            N + "点?(到|至|-|~)" + N + "点", "每隔?" + N + "?个?半?(分钟|小时|钟头)", "每隔?" + N + "个?(天|日|周|星期|礼拜)(?![一二三四五六日天])", "每个?月的?" + N + "[号日]",
            "隔[天日周]", N + "个?(天|周|星期|礼拜)(以|之)?后", N + "?个?半?个?(分钟|小时)(以|之)?后",
            "(每[天日早晚]|每个?|下?(周|星期|礼拜)[一二三四五六日天]|工作日|今天|明天|后天|今早|今晚|明早|明晚|凌晨|早上|上午|中午|下午|傍晚|晚上)+(?=.*(" + N + "(?:点|时(?!间|候|差|区|长|段|期|效))|:[0-9]{2}))",
            "[0-9]{1,2}月[0-9]{1,2}日(?:[(（][月火水木金土日][)）])?[,、]?(?=.*(" + N + "(?:点|时(?!间|候|差|区|长|段|期|效))|[0-9]:[0-9]{2}))", "[0-9]{1,2}[:：][0-9]{2}",
            N + "(?:点|时(?!间|候|差|区|长|段|期|效))(半|一刻|三刻|整|" + N + "分?)?",
        }) t = Rep(t, r, " ");
        t = Trim(t, " ,，。、的");
        var ru = Rule(s0);
        if (ru != null && (ru.StartsWith("days:") || ru.StartsWith("month:"))) t = Rep(t, "一[次回]$|の?$", "");
        if (!Has(s, HAN + "|[ぁ-ヿ]"))
        {
            t = Rep(t, HAN + "+", " ");
            t = Rep(t, "\\s*\\b(on|at|by|every|each)\\s*(?=[.,!?]|$)", "", true);
            t = Rep(t, "\\s{2,}", " ");
            t = Trim(t, " ,.");
        }
        foreach (var p in new[] { "からの", "から", "までに", "まで", "に", "は", "の" })
            if (t.StartsWith(p) && Has(s, "[ぁ-ヿ]")) { t = t[p.Length..].Trim(); break; }
        return t.Length == 0 ? s : t;
    }

    static readonly Dictionary<string, string> EN = new() { ["mon"] = "一", ["tue"] = "二", ["wed"] = "三", ["thu"] = "四", ["fri"] = "五", ["sat"] = "六", ["sun"] = "日" };
    static readonly string[] MO = { "jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct", "nov", "dec" };
    const string WD = "(mon|tue|wed|thu|fri|sat|sun)(?:days?|s|nes(?:days?)?|rs(?:days?)?|r|ur(?:days?)?)?";
    const string MN = "(jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec)(?:[a-z]*)\\.?";

    public static string Cn(string t0)
    {
        var t = t0;
        if (Has(t, "[ぁ-ヿ]|[0-9]時|[0-9](分|日|週間)後|[0-9]分毎|[0-9]分ごと|明日|本日|毎|午[前後]|曜|隔[日週]|[日週間](ごと|おき)"))
        {
            var W = new Dictionary<string, string> { ["月"] = "一", ["火"] = "二", ["水"] = "三", ["木"] = "四", ["金"] = "五", ["土"] = "六", ["日"] = "日" };
            t = Swap(t, "(毎週の?|来週の?|今週の?)?([月火水木金土日])曜日?", g => (g[1].StartsWith("毎") ? "每周" : g[1].StartsWith("来") ? "下周" : "周") + W[g[2]]);
            foreach (var (a, b) in new[]
            {
                ("明後日", "后天"), ("明日の?朝", "明早"), ("明日の?(夜|晩)", "明晚"), ("今日の?(夜|晩)|今夜", "今晚"), ("明日", "明天"), ("今日|本日", "今天"), ("毎日", "每天"),
                ("毎朝", "每天早上"), ("毎晩", "每天晚上"), ("平日", "工作日"), ("正午", "中午12点"), ("午前", "上午"), ("午後", "下午"), ("(?<=[天日 ]|^)朝(?=の?[0-9])", "早上"),
                ("(?<=[天日 ]|^)(夜|晩)(?=の?[0-9])", "晚上"),
            }) t = Swap(t, a, _ => b);
            t = Swap(t, "([0-9]{1,3})分(おき|ごと|毎)", g => $"每{g[1]}分钟");
            t = Swap(t, "([0-9]{1,2})?時間(おき|ごと|毎)", g => $"每{g[1]}小时");
            t = Swap(t, "毎月の?([0-9]{1,2})日", g => $"每月{g[1]}号");
            t = Swap(t, "隔日", _ => "每2天");
            t = Swap(t, "隔週", _ => "每2周");
            t = Swap(t, "([0-9]{1,2})(日|週間?)(ごと|おき)", g => $"每{(g[3] == "おき" ? "隔" : "")}{g[1]}{(g[2] == "日" ? "天" : "周")}");
            t = Swap(t, "([0-9]{1,3})(日|週間)後", g => $"{g[1]}{(g[2] == "日" ? "天" : "周")}后");
            t = Swap(t, "([0-9]{1,3})分後", g => $"{g[1]}分钟后");
            t = Swap(t, "([0-9]{1,2})時間(半)?後", g => $"{g[1]}个{g[2]}小时后");
            t = Swap(t, "(天|周[一二三四五六日]|[早晚]|上午|下午|早上|晚上)の(?=[0-9上下早晚])", g => g[1]);
            t = Swap(t, "([0-9]{1,2})時(?!間)(半|[0-9]{1,2}分)?", g => $"{g[1]}点{g[2]}");
            return t;
        }
        if (Has(t, HAN)) return t;
        string L(string x) => x.ToLowerInvariant();
        t = Swap(t, "\\b(?:in )?(?:half an hour|30 ?min(?:ute)?s?)(?: from now| later)\\b|\\bin half an hour\\b", _ => "30分钟后");
        t = Swap(t, "\\bin (an?|[0-9]{1,3}) ?(h(?:ou)?rs?|h|min(?:ute)?s?|m)\\b",
            g => $"{(L(g[1]).StartsWith("a") ? "1" : g[1])}{(L(g[2]).StartsWith("h") ? "小时" : "分钟")}后");
        t = Swap(t, "\\bin (an?|[0-9]{1,3}) (day|week)s?\\b", g => $"{(L(g[1]).StartsWith("a") ? "1" : g[1])}{(L(g[2]) == "day" ? "天" : "周")}后");
        t = Swap(t, "\\bevery (?:([0-9]{1,3}) ?)?(hours?|hrs?|min(?:ute)?s?)\\b|\\b(hourly)\\b",
            g => g[3].Length == 0 ? $"每{g[1]}{(L(g[2]).StartsWith("h") ? "小时" : "分钟")}" : "每小时");
        t = Swap(t, "\\b(?:every|each) (?:week ?day|work ?day)s?\\b|\\b(?:on )?week ?days\\b", _ => "工作日");
        t = Swap(t, "\\b(?:every|each) " + WD + "\\b", g => "每周" + EN[L(g[1])]);
        t = Swap(t, "\\bevery other (day|week)\\b", g => L(g[1]) == "day" ? "每2天" : "每2周");
        t = Swap(t, "\\bevery ([0-9]{1,2}|two|three|four|five|six) (day|week)s\\b", g =>
        {
            var W = new Dictionary<string, string> { ["two"] = "2", ["three"] = "3", ["four"] = "4", ["five"] = "5", ["six"] = "6" };
            return $"每{W.GetValueOrDefault(L(g[1]), g[1])}{(L(g[2]) == "day" ? "天" : "周")}";
        });
        t = Swap(t, "\\b(?:monthly|(?:every|each) month) on (?:the )?([0-3]?[0-9])(?:st|nd|rd|th)?\\b|\\bon the ([0-3]?[0-9])(?:st|nd|rd|th)? of (?:every|each) month\\b",
            g => $"每月{g[1]}{g[2]}号");
        t = Swap(t, "\\b(?:every ?day|each day|daily)\\b", _ => "每天");
        t = Swap(t, "\\bevery (morning|evening|night)\\b", g => "每天" + (L(g[1]) == "morning" ? "早上" : "晚上"));
        t = Swap(t, "\\b(?:the )?day after tomorrow\\b", _ => "后天");
        t = Swap(t, "\\btomorrow (morning|evening|night)\\b", g => L(g[1]) == "morning" ? "明早" : "明晚");
        t = Swap(t, "\\b(?:tomorrow|tmrw|tmr)\\b", _ => "明天");
        t = Swap(t, "\\btonight\\b|\\bthis evening\\b", _ => "今晚");
        t = Swap(t, "\\btoday\\b|\\bthis (?:morning|afternoon)\\b", _ => "今天");
        t = Swap(t, "\\b(?:on )?" + MN + " ([0-3]?[0-9])(?:st|nd|rd|th)?\\b(?!:)", g => $"{Array.IndexOf(MO, L(g[1])) + 1}月{g[2]}日");
        t = Swap(t, "\\b(?:on )?([0-3]?[0-9])(?:st|nd|rd|th)?(?: of)? " + MN + "(?![a-z])", g => $"{Array.IndexOf(MO, L(g[2])) + 1}月{g[1]}日");
        var hasDigit = Has(t, "[0-9]");
        t = Swap(t, "\\b(?:(?:on|this) )?(next )?" + WD + "\\b(?=[ ,.]|$)", w =>
        {
            var w0 = L(w[0]);
            bool full = w0.EndsWith("day") || w0.EndsWith("days");
            return full || !new[] { "sun", "sat", "mon", "wed" }.Contains(w0.Trim()) || hasDigit ? (w[1].Length == 0 ? "周" : "下周") + EN[L(w[2])] : w[0];
        });
        t = Swap(t, "\\b(?:at )?noon\\b", _ => "中午12点");
        t = Swap(t, "\\b(?:at )?midnight\\b", _ => "晚上12点");
        t = Swap(t, "\\b(?:at |by |@ ?)?([0-9]{1,2})(?::([0-9]{2}))? ?([ap])\\.?m\\b\\.?", g =>
        {
            int h = int.Parse(g[1]);
            bool a = L(g[3]) == "a";
            return h > 12 || h < 1 ? g[0] : (a ? (h == 12 ? "凌晨0" : $"早上{h}") : (h == 12 ? "中午12" : $"下午{h}")) + "点" + (g[2].Length == 0 ? "" : g[2] + "分");
        });
        t = Swap(t, "\\bat ([0-9]{1,2})(?::([0-9]{2}))?(?: o'?clock)?\\b(?!:)(?!%|st|nd|rd|th)"
                    + (M(t, "每|周[一二三四五六日]|今[天晚]|明[天早晚]|后天|月[0-9]{1,2}日|工作日") == null ? "(?! ?[a-z])" : ""),
            g => $"{g[1]}点" + (g[2].Length == 0 ? "" : g[2] + "分"));
        t = Swap(t, "\\b([0-9]{1,2}) o'?clock\\b", g => $"{g[1]}点");
        return t;
    }

    static readonly Dictionary<char, int> CN = new() { ['零'] = 0, ['一'] = 1, ['二'] = 2, ['两'] = 2, ['三'] = 3, ['四'] = 4, ['五'] = 5, ['六'] = 6, ['七'] = 7, ['八'] = 8, ['九'] = 9 };

    public static int? Num(string s)
    {
        if (int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out var n)) return n;
        if (s.Length == 0) return null;
        int i = s.IndexOf('十');
        if (i >= 0)
        {
            var a = s[..i];
            var b = s[(i + 1)..];
            if (a.Length >= 2 || b.Length >= 2) return null;
            int? x = a.Length == 0 ? 1 : CN.TryGetValue(a[0], out var xa) ? xa : null;
            int? y = b.Length == 0 ? 0 : CN.TryGetValue(b[0], out var yb) ? yb : null;
            if (x == null || y == null) return null;
            return x * 10 + y;
        }
        return s.Length == 1 && CN.TryGetValue(s[0], out var v) ? v : null;
    }

    public static DateTime? Parse(string t0) => Parse(t0, DateTime.Now);

    public static DateTime? Parse(string t0, DateTime now)
    {
        var t = Cn(Nfkc(t0));
        const string N = "([0-9]{1,2}|[零一二两三四五六七八九十]{1,3})";
        if (M(t, "([0-9]{1,3}|[一二两三四五六七八九十]{1,3})个?(半)?(分钟|小时)(以|之)?后") is { } g0 && Num(g0[1]) is int n0)
            return now.AddSeconds(n0 * (g0[3] == "分钟" ? 60 : 3600) + (g0[2].Length == 0 ? 0 : 1800));
        if (M(t, "半个?小时(以|之)?后") != null) return now.AddSeconds(1800);
        var day = M(t, "(今天|今早|今晚|明天|明早|明晚|后天)")?[1] ?? "";
        string per;
        {
            const string R = "(凌晨|早上|上午|中午|下午|傍晚|晚上|今早|明早|今晚|明晚|每晚|每早)";
            var k = Rx("(?<![0-9]|[0-9]:)[0-9]{1,2}:[0-9]{2}|" + N + "(?:点|时(?!间|候|差|区|长|段|期|效))").Match(t);
            per = !k.Success ? M(t, R)?[1] ?? "" : M(t[..k.Index], ".*" + R)?[1] ?? "";
        }
        var wk = M(t, "(下?)(?:周|星期|礼拜)([一二三四五六日天])");
        var md = M(t, "([0-9]{1,2})月([0-9]{1,2})[日号]") ?? M(t, "(?<![0-9])(?:20[0-9]{2}/)?(1[0-2]|0?[1-9])/(3[01]|[12][0-9]|0?[1-9])(?![0-9/])");
        if (wk != null) t = t.Replace(wk[0], " ");
        var yr = M(t, "(20[0-9]{2})[/年.-](1[0-2]|0?[1-9])[/月.-](3[01]|[12][0-9]|0?[1-9])(?![0-9])");
        var nm = M(t, "下个?月([0-9]{1,2}|[一二三四五六七八九十]{1,3})[日号]");
        var dd = md == null && wk == null && day.Length == 0 ? M(t, "(?<![0-9月/])(3[01]|[12]?[0-9])[日号]" + NO) : null;
        int h, mi = 0, over = 0;
        bool same = false;
        if (M(t, "(?<![0-9]|[0-9]:)([0-9]{1,2}):([0-9]{2})(?![0-9:])") is { } g1 && int.Parse(g1[1]) is int a1 && int.Parse(g1[2]) is int b1 && a1 < 24 && b1 < 60)
        {
            h = a1;
            mi = b1;
        }
        else if (M(t, "(?<![0-9.零一二两三四五六七八九十])" + N + "(?:点|时(?!间|候|差|区|长|段|期|效))(半|一刻|三刻|整|" + N + "分?)?(?![点儿也都没建])") is { } g2 && Num(g2[1]) is int a2 && a2 < 25)
        {
            if (g2[1] == "一" && per.Length == 0 && day.Length == 0 && wk == null && g2[2].Length == 0) return null;
            h = a2 % 24;
            mi = g2[2] == "半" ? 30 : g2[2] == "一刻" ? 15 : g2[2] == "三刻" ? 45 : Num(g2[3]) ?? 0;
        }
        else return null;
        if (mi >= 60) return null;
        bool pm = per is "下午" or "傍晚" or "晚上" or "今晚" or "明晚" or "每晚" || per == "中午" && h < 11;
        bool am = per is "凌晨" or "早上" or "上午" or "今早" or "明早" or "每早";
        if (pm && h < 12) h += 12;
        else if (per is "晚上" or "今晚" or "明晚" or "每晚" && h == 12) { h = 0; over = 1; }
        var bas = now.Date;
        bool fix = false;
        if (day.StartsWith("明")) { bas = bas.AddDays(1); fix = true; }
        else if (day == "后天") { bas = bas.AddDays(2); fix = true; }
        else if (wk != null)
        {
            int q = new Dictionary<string, int> { ["一"] = 0, ["二"] = 1, ["三"] = 2, ["四"] = 3, ["五"] = 4, ["六"] = 5, ["日"] = 6, ["天"] = 6 }[wk[2]];
            int gg = Wk(now);
            int d = wk[1].Length == 0 ? (q - gg + 7) % 7 : q - gg + 7;
            bas = bas.AddDays(d);
            fix = d != 0 || wk[1].Length != 0;
            if (d == 0 && wk[1].Length == 0 && Rule(t0) == null)
            {
                fix = true;
                same = true;
            }
        }
        else if (yr != null)
        {
            var e = Lenient(int.Parse(yr[1]), int.Parse(yr[2]), int.Parse(yr[3]));
            if (e < bas) return null;
            bas = e;
            fix = true;
        }
        else if (nm != null && Num(nm[1]) is int nv && nv > 0)
        {
            var s0 = new DateTime(now.Year, now.Month, 1).AddMonths(1);
            if (nv > DateTime.DaysInMonth(s0.Year, s0.Month)) return null;
            bas = s0.AddDays(nv - 1);
            fix = true;
        }
        else if (dd != null && int.Parse(dd[1]) is int v && v > 0)
        {
            int n = now.Day;
            bas = Lenient(now.Year, now.Month + (v < n ? 1 : 0), v);
            fix = true;
        }
        else if (md != null)
        {
            var e = Lenient(now.Year, int.Parse(md[1]), int.Parse(md[2]));
            bas = e < bas ? e.AddYears(1) : e;
            fix = true;
        }
        DateTime AtH(int hh, int add = 0) => At(bas.AddDays(add), hh, mi);
        if (over == 1)
        {
            bas = bas.AddDays(1);
            return AtH(0);
        }
        bool loose = !pm && !am && per.Length == 0 && h > 0 && h < 12 && M(t, "[0-9]{2}:[0-9]{2}") == null;
        if (loose && !fix && Rule(t0) is { } rq && (rq is "day" or "work" || rq.StartsWith("days:") || rq.StartsWith("month:")))
        {
            int g = h < 6 ? h + 12 : h;
            return AtH(g) > now ? AtH(g) : AtH(g, 1);
        }
        if (fix)
        {
            var r = loose && h < 8 ? AtH(h + 12) : AtH(h);
            return same && r <= now ? r.AddDays(7) : r;
        }
        foreach (var c in loose ? new[] { AtH(h), AtH(h + 12) } : new[] { AtH(h) })
            if (c > now) return c;
        return AtH(loose && h < 8 ? h + 12 : h, 1);
    }

    public static string Soon(string s0)
    {
        var s = s0;
        var r = Rx("(请|烦请|麻烦)?(您|你|大家|各位)?(务必)?(尽快|尽早|抓紧(时间)?|及时|近期|有空)(地)?").Match(s);
        if (r.Success)
        {
            var b = s[(r.Index + r.Length)..];
            if (Len(b) > 3) s = b;
        }
        s = Rep(s, "[,，](可|请)?(点击|戳|复制|登录|详询|如有).*$", "");
        s = Rep(s, "https?://\\S+|[a-z0-9.-]+\\.(cn|com)/\\S*", "");
        s = Rep(s, "^(将|把)", "");
        s = Rep(s, "[:：]\\s*", " ");
        s = Trim(s, " ,，。、");
        return Len(s) > 46 ? Prefix(s, 44) + "…" : s.Length == 0 ? s0 : s;
    }

    static DateTime H(DateTime d, int h) => At(d, h, 0);

    static Due? Ja(string t, DateTime now)
    {
        const string act = "会議|ミーティング|打ち合わせ|打合せ|締め?切|期限|まで|提出|予約|面接|集合|参加|開催|日時|リマインド|忘れ|お願い|更新|期間終了|受け取り|通院|歯医者";
        if (M(t, act) == null || M(t, "セール|クーポン|%OFF|配信停止|キャンペーン") != null) return null;
        var S = t.Split(new[] { '\n', '。', '！', '!' }).Select(x => x.Trim(' ', '\t', '\r')).Where(x => x.Length > 0).ToList();
        foreach (var s in S)
        {
            var c = Cn(s);
            bool clock = M(c, "[0-9]{1,2}:[0-9]{2}|[0-9]{1,2}点|(分钟|小时)后") != null;
            bool lim = M(s, "まで|締め?切|期限") != null;
            if (!(clock || lim)) continue;
            var d0 = clock ? Parse(s, now) : Parse(c + " 18:00", now);
            if (d0 is not { } d) continue;
            if (!(clock || M(c, "[0-9]{1,2}月[0-9]{1,2}日|周[一二三四五六日]|今天|明天|后天") != null) || d <= now || (d - now).TotalDays >= 200) continue;
            var r = lim ? clock ? d.AddHours(-2) : H(d, 9) : d.AddMinutes(-15);
            if (r <= now) r = Min(now.AddMinutes(30), d.AddMinutes(-1));
            const string D = "(?:(?:20[0-9]{2}年)?[0-9]{1,2}月[0-9]{1,2}日|[0-9]{1,2}/[0-9]{1,2}|(?:来週の?|今週の?)?[月火水木金土日]曜日?|明後日|明日|今日|本日)";
            const string HH = "(?:午前|午後|朝|夜)?の?[0-9]{1,2}(?:時(?:半|[0-9]{1,2}分)?|:[0-9]{2})";
            const string Z = "(?:\\s*[~〜-]\\s*[0-9]{1,2}(?:時|:[0-9]{2})?)?(?:までに|まで|から|に|より)?";
            var w = s;
            foreach (var q in new[] { D + "\\s*(?:[(（][月火水木金土日][)）])?\\s*の?\\s*(?:" + HH + ")?" + Z, HH + Z, "^\\s*(?:日時|時間)\\s*[:：]?",
                         "(?:を?お願い(?:いた)?します|してください|ください|です|があります)\\s*$" })
                w = Rep(w, q, " ");
            w = Trim(Rep(w, "\\s+", " "), " 、，,:：はがをに");
            if (Len(w) < 2) w = S.FirstOrDefault(x => x != s && Len(x) > 3 && M(x, "^(各位|皆様|お疲れ|場所)") == null) ?? s;
            return new Due(d, Max(r, now.AddMinutes(1)), Len(w) > 46 ? Prefix(w, 44) + "…" : w, clock);
        }
        return null;
    }

    static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
    static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;

    const string AD =
        "退订|回[TtNn]\\b|拒收请回复|限时(优惠|抢|特|折)|优惠券|满[0-9]+[减送]|[0-9.]+折|抢购|秒杀|大促|狂欢|立减|领取.{0,4}(红包|福利|礼)|红包|unsubscribe|[0-9]+% ?off|shop now|offers? (ends?|expires?|valid)|sale ends|final hours|last chance|limited[- ]time|promo ?code|for \\$0";

    static string Pre(string s, DateTime now)
    {
        var t = s;
        if (t.Contains("大后天"))
        {
            var d = now.AddDays(3);
            t = t.Replace("大后天", $"{d.Month}月{d.Day}日");
        }
        t = Rep(t, "(?<=[本这每上下])(周|星期)日(?=报(?![名到]))", "${1}\u200B日");
        t = Swap(t, "(?:(20[0-9]{2})年)?(?<![0-9])([0-9]{1,2})月([0-9]{1,2})[日号]", g =>
        {
            if (!int.TryParse(g[2], out var mo) || !int.TryParse(g[3], out var d) || mo < 1 || mo > 12) return g[0];
            int y = int.TryParse(g[1], out var yy) ? yy : now.Year;
            if (y < 1 || y > 9999) return g[0];
            return d >= 1 && d <= DateTime.DaysInMonth(y, mo) ? g[0] : " ";
        });
        t = Rep(t, "(?:工作日|周一至周五|每天)?(?:[0-9]{1,2}|[一二三四五六七八九十]{1,3})点(?:以|之)?后(?=联系|致电|来电|拨打|咨询)", " ");
        return Rep(t, "(?m)^(\\s*(?:[【\\[][^】\\]\\n]{0,12}[】\\]])?\\s*(?:下个?(?:周|星期|礼拜)|下个?月)[^\\n:：，,。0-9]{0,8}[:：])[ \\t]*(?=\\S)", "${1}\n");
    }

    public static Due? DueOf(string t0) => DueOf(t0, DateTime.Now);

    public static Due? DueOf(string t0, DateTime now)
    {
        var t = Hours(Ends(Pre(Nfkc(t0), now), now)).Trim();
        if (Has(t, AD, true)) return null;
        int n = Len(t);
        if (n < 2000 && n > 8 && !Has(t, HAN + "|[ぁ-ヿ가-힣]")) return En(t, now);
        if (n < 700 && Has(t, "[ぁ-ヿ]")) return Ja(t, now);
        if (n < 6 || n >= 700 || (M(t, "https?://\\S+$") != null && n <= 60)) return null;
        var I = Items(t, now);
        var D = I.Where(x => x.At != null).ToList();
        if (I.Count >= 2 && D.Count > 0) return MakeList(I, now);
        if (I.Count == 1 && D.Count > 0)
        {
            var x = D[0];
            return new Due(x.At!.Value, RingOf(x, now), x.What, x.Clock);
        }
        return One(t, now);
    }

    public static Due? One(string t0, DateTime now)
    {
        var t = Nfkc(t0).Trim();
        if (Has(t, AD, true)) return null;
        int n = Len(t);
        if (n < 2000 && n > 8 && !Has(t, HAN + "|[ぁ-ヿ가-힣]")) return En(t, now);
        if (n < 700 && Has(t, "[ぁ-ヿ]")) return Ja(t, now);
        if (n < 6 || n >= 700 || (M(t, "https?://\\S+$") != null && n <= 60)) return null;
        if (M(t, "请|务必|截止|之前|下班|前把|前将|前交|麻烦|辛苦|内完成|提交|报送|上报|反馈|报名|参加|召开|开会|会议|集合|记得|别忘|提醒|通知|交|填报|值班|预约|取件|到期|过期|失效|续费|扣款|还款") == null)
            return null;
        var S = t.Split(new[] { '\n', '。', '！', '!', ';', '；' }).Select(x => x.Trim(' ', '\t', '\r')).Where(x => x.Length > 0).SelectMany(Split).ToList();
        (string s, DateTime d, bool lim, bool clock)? hit = null;
        foreach (var s in S)
        {
            if (Rule(s) is { } q && (q == "week" || q.StartsWith("days:") || q.StartsWith("month:"))) continue;
            if (M(s, PAST) != null || Idle(s)) continue;
            bool lim = Lim(s);
            if (Day(s, now, lim) is not { } dc) continue;
            if (dc.d <= now) continue;
            if (hit == null || lim && !hit.Value.lim) hit = (s, dc.d, lim, dc.clock);
        }
        if (hit == null)
        {
            var s = S.FirstOrDefault(x => M(x, "尽快|尽早|抓紧|及时|速速|近期|有空(记得|帮)") != null
                && M(x, "上传|提交|办理|完成|更新|缴|交|补|填|回复|反馈|确认|处理|领取|取件|续|报|寄|买|送|带|联系|核实") != null);
            if (s != null)
            {
                var e = H(now, 20);
                var d = now < e.AddMinutes(-30) ? e : H(now.AddDays(1), 9);
                return new Due(d, d, Soon(s), true, true);
            }
        }
        if (hit is not { } hh || (hh.d - now).TotalDays >= 200) return null;
        var r = hh.d;
        if (hh.lim) r = hh.clock ? hh.d.AddHours((hh.d - now).TotalHours > 6 ? -2 : -0.5) : H(hh.d, 9);
        else r = hh.d.AddMinutes(-15);
        if (M(hh.s, "到期|过期|失效|续费|扣款|还款") != null) r = H(hh.d.AddDays(-1), 10);
        if (r <= now) r = Min(now.AddMinutes(30), hh.d.AddMinutes(-1));
        var what = Rep(Title(S, hh.s), "(?<=" + HAN + ") ?, ?(?=" + HAN + ")", "，");
        return new Due(hh.d, Max(r, now.AddMinutes(1)), what, hh.clock);
    }

    static IEnumerable<string> Split(string s)
    {
        var c = s.Split(',', '，');
        const string K = "[0-9]{1,2}:[0-9]{2}|[0-9零一二两三四五六七八九十](?:点|时(?!间|候|差|区|长|段|期|效))";
        const string D = "[0-9]{1,2}月[0-9]{1,2}[日号]|(?<![0-9月])[0-9]{1,2}[日号]" + NO + "|下?(周|星期|礼拜)[一二三四五六日天]|今天|明天|后天|今晚|明早|明晚|今早";
        if (c.Count(x => M(x, K) != null) <= 1) return new[] { s };
        var last = "";
        return c.Select(x =>
        {
            if (M(x, D) is { } g)
            {
                last = Rep(g[0], "[早晚]$", "天");
                return x;
            }
            return M(x, K) != null ? last + x : x;
        }).ToList();
    }

    static (DateTime d, bool clock)? Day(string s, DateTime now, bool lim)
    {
        var t = Rep(Ends(s, now), "[(（](周|星期)[一二三四五六日天][)）]", "");
        bool off = M(t, "下班(之|以)?前") != null;
        if (M(t, "[0-9]{1,2}:[0-9]{2}|[0-9零一二两三四五六七八九十](?:点|时(?!间|候|差|区|长|段|期|效))|(分钟|小时)(以|之)?后") != null
            && (M(t, "[天周]后") == null ? Parse(t, now) : Begin(t, null, now)) is { } d0)
            return (d0, true);
        DateTime? b = null;
        var z = now.Date;
        if (M(t, "(?<![0-9月])([0-9]{1,2}|[一二两三四五六七八九十]{1,3})个?(工作)?([日天周])(之|以)?内") is { } g && Num(g[1]) is int n && n > 0)
        {
            var d = z;
            int k = 0;
            bool work = g[2].Length > 0;
            while (k < n * (g[3] == "周" ? 7 : 1))
            {
                d = d.AddDays(1);
                if (!work || !Weekend(d)) k++;
            }
            b = d;
        }
        else if (M(t, "(20[0-9]{2})[年./-]([0-9]{1,2})[月./-]([0-9]{1,2})") is { } g2)
        {
            var d = Lenient(int.Parse(g2[1]), int.Parse(g2[2]), int.Parse(g2[3]));
            if (d < z) return null;
            b = d;
        }
        else if (M(t, "下个?月([0-9]{1,2}|[一二三四五六七八九十]{1,3})[日号]") is { } gm && Num(gm[1]) is int nm && nm > 0)
        {
            var m0 = new DateTime(now.Year, now.Month, 1).AddMonths(1);
            if (nm > DateTime.DaysInMonth(m0.Year, m0.Month)) return null;
            b = new DateTime(m0.Year, m0.Month, nm);
        }
        else if ((M(t, "([0-9]{1,2})月([0-9]{1,2})[日号]") ?? M(t, "(?<![0-9.])([0-9]{1,2})[./]([0-9]{1,2})(?=\\s*(之|以)?前)") ?? M(t, SL)) is { } g3)
        {
            var d = Lenient(now.Year, int.Parse(g3[1]), int.Parse(g3[2]));
            b = d < z ? d.AddYears(1) : d;
        }
        else if (M(t, "(?<![0-9月])([0-9]{1,2})[日号]" + NO) is { } g4 && int.Parse(g4[1]) is int n4 && n4 > 0 && n4 < 32)
        {
            var d = Lenient(now.Year, now.Month, n4);
            b = d < z ? d.AddMonths(1) : d;
        }
        else if (M(t, "(?<!上|上个)(本|这|下)?(?:周|星期|礼拜)([一二三四五六日天])") is { } g5)
        {
            int q = new Dictionary<string, int> { ["一"] = 0, ["二"] = 1, ["三"] = 2, ["四"] = 3, ["五"] = 4, ["六"] = 5, ["日"] = 6, ["天"] = 6 }[g5[2]];
            int w = Wk(now);
            b = z.AddDays(q - w + (g5[1] == "下" ? 7 : q < w ? 7 : 0));
        }
        else if (M(t, "后天") != null) b = z.AddDays(2);
        else if (M(t, "明[天日早晚]") != null) b = z.AddDays(1);
        else if (M(t, "今[天日晚]|当[天日]") != null || off) b = z;
        if (b is not { } dd || !(lim || off)) return null;
        int hh = off ? 18 : M(t, "上午|中午|午前") != null ? 12 : M(t, "下午|今晚|晚上") != null ? 18 : -1;
        if (hh > 0) return (H(dd, hh), true);
        return (H(dd, 18), dd.Date == now.Date);
    }

    static string Title(List<string> S, string s0)
    {
        var s = s0;
        const string D = SL + "|(20[0-9]{2}年)?[0-9]{1,2}月[0-9]{1,2}[日号]|(下个?月)?[0-9]{1,2}[日号]" + NO + "|(本|这|下)?(周|星期)[一二三四五六日天]|今天|明天|后天|今晚|明早|明晚|当天|今日|明日";
        foreach (var r in new[]
        {
            "@\\S+\\s*", "(大家|麻烦|辛苦|烦请|帮忙|记得|别忘了?|亲(?=[,，]))", "(?<![0-9.])[0-9]{1,2}[./][0-9]{1,2}\\s*(之|以)?前", "[【\\[][^】\\]]{0,16}[】\\]]",
            "^(各位|大家|亲爱的)[^,，:：]{0,10}[,，:：]\\s*", "[(（](周|星期)[一二三四五六日天][)）]",
            "(请|务必|需|烦请)?(各[^,，。请于在]{1,10})?(于|在|截止到?|截至)?\\s*(" + D
                + ")\\s*(凌晨|早上|上午|中午|下午|傍晚|晚上)?\\s*([0-9]{1,2}:[0-9]{2}|[0-9零一二两三四五六七八九十]{1,3}(?:点|时(?!间|候|差|区|长|段|期|效))(半|一刻|三刻|整|[0-9一二三四五十]{1,3}分?)?)?\\s*(下班)?(之|以)?(前|内)?",
            "(于|在)?(上午|下午|晚上)?([0-9]{1,2}:[0-9]{2}|[0-9零一二两三四五六七八九十]{1,3}(?:点|时(?!间|候|差|区|长|段|期|效))(半|整)?)(之|以)?前?", "下班(之|以)?前",
            "[,，]?\\s*(谢谢|感谢|收到请回复|逾期不予受理|请准时参加|请知悉|辛苦了?)$",
        }) s = Rep(s, r, " ");
        s = Trim(Rep(s, "\\s+", " "), " ,，、:：.。请将把-");
        if (M(s, "^(会议|活动|开会|报到)?时间$|^时间") != null || Has(s0, "^(会议|活动|开会|报到)?时间[:：]"))
        {
            var spot = S.Select(x => M(x, "地点[:：]\\s*(.{2,20})")?[1]).FirstOrDefault(x => x != null);
            var head = S.FirstOrDefault(x => x != s0 && !Has(x, "[:：]") && Len(x) < 40 && !x.StartsWith("请") && M(x, "会|活动|培训|通知") != null);
            var h1 = Rep(Rep(head ?? "开会", "@\\S+\\s*", ""), "^关于(召开|举办|开展|组织)?|的?(通知|函)$", "");
            s = (h1.Length == 0 ? "开会" : h1) + (spot != null ? "　" + spot : "");
        }
        if (Len(s) < 4 && S.FirstOrDefault(x => x != s0 && Len(x) > 4 && M(x, "^@\\S+$") == null) is { } o) s = Title(new(), o);
        if (s.Length == 0) s = s0;
        return Len(s) > 46 ? Prefix(s, 44) + "…" : s;
    }

    public static List<string> Exam()
    {
        var now = new DateTime(2026, 12, 27, 17, 30, 0);
        var o = new List<string>();
        void Check(string text, string want)
        {
            var r = Rule(text);
            var at = Begin(text, r, now);
            string got = at == null ? (r == null ? "nothing" : $"rule {r}") : $"{at:yyyy-MM-dd HH:mm}" + (r != null ? $" rule {r}" : "");
            o.Add($"{(got == want ? "PASS" : "FAIL")}  「{text}」 -> {got}" + (got == want ? "" : $"   (want {want})"));
        }
        Check("五点去看房", "2026-12-28 17:00");
        Check("20分钟后喝水", "2026-12-27 17:50");
        Check("每三天健身一次", "2026-12-28 09:00 rule days:3");
        Check("每月31号九点对账", "2026-12-31 09:00 rule month:31");
        Check("tonight at 11 stars", "2026-12-27 23:00");
        Check("来週の月曜 10時半 会議", "2026-12-28 10:30");
        Check("look at 5 houses", "nothing");
        Check("我爱你", "nothing");
        var feb = Next("month:31", new DateTime(2027, 1, 31, 9, 0, 0), new DateTime(2027, 1, 31, 9, 1, 0));
        o.Add($"{(feb == new DateTime(2027, 2, 28, 9, 0, 0) ? "PASS" : "FAIL")}  month:31 after 2027-01-31 09:00 -> {feb:yyyy-MM-dd HH:mm}");
        var d3 = Next("days:3", new DateTime(2026, 12, 28, 9, 0, 0), new DateTime(2026, 12, 28, 9, 1, 0));
        o.Add($"{(d3 == new DateTime(2026, 12, 31, 9, 0, 0) ? "PASS" : "FAIL")}  days:3 after 2026-12-28 09:00 -> {d3:yyyy-MM-dd HH:mm}");
        var d1 = DueOf("@所有人下周一9时10分在503会议室开项目沟通会。", now);
        o.Add((d1?.At == new DateTime(2026, 12, 28, 9, 10, 0) ? "PASS" : "FAIL") + $"  下周一9时10分开会 -> {d1?.At:yyyy-MM-dd HH:mm}");
        var text2 = "通知：\n1、拟于周三下午召开项目讨论会，请有议题的尽快提交。\n2、拟于周五上午召开年度计划讨论会，请各小组围绕2027年重点工作进行思考、交流。资料请于周四下午4点发到共享文档汇总。\n@所有人";
        var d2 = DueOf(text2, now);
        var l2 = d2?.What.Split('\n') ?? Array.Empty<string>();
        bool d2Ok = d2 != null && d2.At == new DateTime(2026, 12, 30, 18, 0, 0)
            && l2.Length >= 2 && l2.All(x => x.StartsWith("- [ ] ") && x.Contains("月") && x.Contains("日("))
            && l2.Any(x => x.Contains("12月31日(四) 16:00"));
        o.Add((d2Ok ? "PASS" : "FAIL") + "  通知拆成每行带日期的清单 -> "
            + $"{d2?.At:yyyy-MM-dd HH:mm} lines={l2.Length} :: " + string.Join(" | ", l2));

        var text3 = "各位同事：\n明天上午10点前提交周报；明天下午3点开会；后天交报销单。";
        var it3 = Items(text3, now);
        bool it3Ok = it3.Count == 3
            && it3[0].At == new DateTime(2026, 12, 28, 10, 0, 0) && it3[0].Clock && it3[0].Lim
            && it3[1].At == new DateTime(2026, 12, 28, 15, 0, 0) && it3[1].Clock && !it3[1].Lim
            && it3[2].At == new DateTime(2026, 12, 29, 18, 0, 0) && !it3[2].Clock && !it3[2].Lim;
        o.Add((it3Ok ? "PASS" : "FAIL") + "  工作通知每件各认日期 -> "
            + string.Join(" ； ", it3.Select(x => $"{x.What} @{x.At:MM-dd HH:mm} clock={x.Clock} lim={x.Lim}")));
        var list3 = MakeList(it3, now);
        var l3 = list3.What.Split('\n');
        bool l3Ok = list3.At == new DateTime(2026, 12, 28, 10, 0, 0) && list3.Ring == new DateTime(2026, 12, 28, 8, 0, 0)
            && l3.Length == 3
            && l3[0].Contains("提交周报") && l3[0].Contains("12月28日(一) 10:00前")
            && l3[1].Contains("开会") && l3[1].Contains("12月28日(一) 15:00") && !l3[1].Contains("15:00前")
            && l3[2].Contains("交报销单") && l3[2].Contains("12月29日(二)") && !l3[2].Contains("18:00");
        o.Add((l3Ok ? "PASS" : "FAIL") + "  清单每行写死日期，闹钟挂最早一件 -> "
            + string.Join(" | ", l3));
        var done1 = l3[0].Replace("- [ ] ", "- [x] ");
        var nx1 = NextIn(string.Join("\n", new[] { done1, l3[1], l3[2] }), now);
        bool nx1Ok = nx1?.At == new DateTime(2026, 12, 28, 15, 0, 0) && nx1.Clock
            && RingOf(nx1, now, true) == new DateTime(2026, 12, 28, 14, 45, 0);
        o.Add((nx1Ok ? "PASS" : "FAIL") + $"  勾掉第一件后挪到第二件 -> {nx1?.What} @{nx1?.At:MM-dd HH:mm}");
        var done2 = l3[1].Replace("- [ ] ", "- [x] ");
        var nx2 = NextIn(string.Join("\n", new[] { done1, done2, l3[2] }), now);
        bool nx2Ok = nx2?.At == new DateTime(2026, 12, 29, 18, 0, 0) && !nx2.Clock
            && RingOf(nx2, now, true) == new DateTime(2026, 12, 29, 9, 0, 0);
        o.Add((nx2Ok ? "PASS" : "FAIL") + $"  再勾一件后挪到第三件 -> {nx2?.What} @{nx2?.At:MM-dd HH:mm} ring {(nx2 == null ? default : RingOf(nx2, now, true)):HH:mm}");
        var done3 = l3[2].Replace("- [ ] ", "- [x] ");
        var nx3 = NextIn(string.Join("\n", new[] { done1, done2, done3 }), now);
        o.Add((nx3 == null ? "PASS" : "FAIL") + "  全部勾完没有下一件 -> " + (nx3?.What ?? "none"));

        var limItems = Items("明天上午10点前交周报", now);
        var limList = MakeList(limItems, now);
        bool limOk = limItems.Count == 1 && limItems[0].Lim && limList.Ring == new DateTime(2026, 12, 28, 8, 0, 0)
            && limList.What.Contains("12月28日(一) 10:00前");
        o.Add((limOk ? "PASS" : "FAIL") + $"  截止时间提前响并在行尾标前 -> ring {limList.Ring:MM-dd HH:mm} :: {limList.What}");

        var carry = "明天要做的：\n上午9点提交报告\n晚上8点开会";
        var itc = Items(carry, now);
        bool carryOk = itc.Count == 2 && itc[0].At == new DateTime(2026, 12, 28, 9, 0, 0)
            && itc[1].At == new DateTime(2026, 12, 28, 20, 0, 0) && itc.All(x => x.Clock);
        o.Add((carryOk ? "PASS" : "FAIL") + "  标题行的日子传给下面几行 -> "
            + string.Join(" ； ", itc.Select(x => $"{x.What} @{x.At:MM-dd HH:mm}")));

        var commas = "明天上午10点提交周报，后天下午3点开会";
        var itm = Items(commas, now);
        bool commasOk = itm.Count == 2 && itm[0].At == new DateTime(2026, 12, 28, 10, 0, 0)
            && itm[1].At == new DateTime(2026, 12, 29, 15, 0, 0);
        o.Add((commasOk ? "PASS" : "FAIL") + "  逗号隔开各带日子 -> "
            + string.Join(" ； ", itm.Select(x => $"{x.What} @{x.At:MM-dd HH:mm}")));

        var nxm = DueOf("下个月5号交表", now);
        o.Add((nxm?.At == new DateTime(2027, 1, 5, 18, 0, 0) && nxm.Clock == false ? "PASS" : "FAIL")
            + $"  下个月5号 -> {nxm?.At:yyyy-MM-dd HH:mm} clock={nxm?.Clock}");

        var janA = DueOf("Jan 5 下午3点交表", now);
        var janB = DueOf("1/5 下午3点交表", now);
        bool janOk = janA?.At == new DateTime(2027, 1, 5, 15, 0, 0) && janB?.At == new DateTime(2027, 1, 5, 15, 0, 0);
        o.Add((janOk ? "PASS" : "FAIL") + $"  英文日期夹在中文里 -> Jan5 {janA?.At:yyyy-MM-dd HH:mm} / 1/5 {janB?.At:yyyy-MM-dd HH:mm}");

        var relay = DueOf("妈妈让我明天下午3点去交表", now);
        o.Add((relay?.At == new DateTime(2026, 12, 28, 15, 0, 0) ? "PASS" : "FAIL")
            + $"  转述明天下午3点 -> {relay?.At:yyyy-MM-dd HH:mm}");

        var sunNow = DueOf("周日晚上8点交表", now);
        var sunNext = DueOf("周日早上8点交表", now);
        bool sunOk = sunNow?.At == new DateTime(2026, 12, 27, 20, 0, 0)
            && sunNext?.At == new DateTime(2027, 1, 3, 8, 0, 0);
        o.Add((sunOk ? "PASS" : "FAIL") + $"  今天周日说周日 -> 晚上8点 {sunNow?.At:MM-dd HH:mm} / 早上8点 {sunNext?.At:MM-dd HH:mm}");

        var one = DueOf("记得明天下午5点交表", now);
        o.Add((one?.At == new DateTime(2026, 12, 28, 17, 0, 0) ? "PASS" : "FAIL")
            + $"  单条提醒仍走一条 -> {one?.At:yyyy-MM-dd HH:mm}");

        var ads = DueOf("限时优惠！明天下午3点前下单抢购", now);
        var other = Items("对方将在明天下午3点提交报告", now);
        var holiday = DueOf("元旦放假，注意安全。", now);
        bool negOk = ads == null && other.Count == 0 && holiday == null;
        o.Add((negOk ? "PASS" : "FAIL") + $"  广告/别人将要做/放假通知不认 -> ads={(ads == null ? "none" : ads.At.ToString())} other={other.Count} holiday={(holiday == null ? "none" : holiday.At.ToString())}");

        void EnCheck(string text, string want)
        {
            var d = DueOf(text, now);
            string got = d == null ? "nothing" : $"{d.At:yyyy-MM-dd HH:mm} ring {d.Ring:MM-dd HH:mm} {d.What}";
            o.Add($"{(got == want ? "PASS" : "FAIL")}  en「{text}」 -> {got}" + (got == want ? "" : $"   (want {want})"));
        }
        void ZhCheck(string text, string want, DateTime? at = null)
        {
            var d = DueOf(text, at ?? now);
            string got = d == null ? "nothing" : d.What.Contains('\n') ? $"list {d.At:yyyy-MM-dd HH:mm}" : $"{d.At:yyyy-MM-dd HH:mm}";
            o.Add($"{(got == want ? "PASS" : "FAIL")}  0.1.30「{text.Replace("\n", "⏎")}」 -> {got}" + (got == want ? "" : $"   (want {want})"));
        }
        var wed = new DateTime(2026, 12, 30, 9, 10, 0);
        ZhCheck("请于3月底前提交报告", "2027-03-31 18:00");
        ZhCheck("请下月底前提交报告", "2027-01-31 18:00");
        ZhCheck("请本周五前提交", "2027-01-01 18:00", wed);
        ZhCheck("请下个月5号上午10点到公司开会", "2027-01-05 10:00");
        ZhCheck("下周安排：\n周一上午9点开会\n周四下午2点交报告", "list 2027-01-04 09:00", wed);
        ZhCheck("营业时间10:00-22:00，欢迎光临", "nothing");
        ZhCheck("我下午3点到家了", "nothing", wed);
        ZhCheck("明天6点就要起床，好困啊", "nothing");
        ZhCheck("请把快递送到3号楼", "nothing");
        ZhCheck("他上周五提交了报告", "nothing");
        ZhCheck("大后天上午10点开会", "2026-12-30 10:00");
        ZhCheck("请2月30日上午10点到公司", "2026-12-28 10:00");
        ZhCheck("请2月28日上午10点到公司", "2027-02-28 10:00");
        ZhCheck("每天9点以后联系我们，电话12345", "nothing");
        ZhCheck("请下周日报名参加活动", "2027-01-10 18:00", wed);
        ZhCheck("请把本周日报明天上午10点前交我", "2026-12-28 10:00");
        ZhCheck("请把文件放到3号字母柜", "nothing");
        ZhCheck("工作时间9:00-18:00", "nothing");
        ZhCheck("这部电影太好看了，推荐给你，明天看", "nothing");
        ZhCheck("现在是下午3点", "nothing");
        ZhCheck("我下午3点到家了，你呢", "nothing", wed);
        ZhCheck("下周工作安排：周一上午9点开会\n周四下午2点交报告", "list 2027-01-04 09:00", wed);
        ZhCheck("【团队】下周安排\n周一上午9点开会\n周四下午2点交报告", "list 2027-01-04 09:00", wed);
        EnCheck("Hi Claude, your free trial ends on Jan 5. You will be charged $9.99 after that.", "2027-01-05 18:00 ring 01-04 10:00 Your free trial ends");
        EnCheck("Reminder: the team meeting is tomorrow at 3pm in room 4.", "2026-12-28 15:00 ring 12-28 13:00 The team meeting is in room 4");
        EnCheck("Please submit the form by Friday.", "2027-01-01 18:00 ring 01-01 09:00 Submit the form");
        EnCheck("Your flight departs Monday 7:45 a.m. from Gate 12.", "2026-12-28 07:45 ring 12-28 05:45 Flight departs from Gate 12");
        EnCheck("Your subscription renews on 5th March 2027.", "2027-03-05 18:00 ring 03-04 10:00 Subscription renews");
        EnCheck("Call me tonight at 9:30 pm", "2026-12-27 21:30 ring 12-27 21:00 Call me");
        EnCheck("Your appointment on Dec 20 went well, thanks!", "nothing");
        EnCheck("Look at this photo from Jan 5, so pretty", "nothing");
        EnCheck("Last chance! 50% off ends Jan 10", "nothing");
        EnCheck("Posted on Jan 3 by admin: meeting notes", "nothing");
        EnCheck("Team meeting at 3:30 on Thursday", "2026-12-31 15:30 ring 12-31 13:30 Team meeting");
        EnCheck("Zoom meeting: 3pm PT tomorrow", "2026-12-28 15:00 ring 12-28 13:00 Zoom meeting");
        EnCheck("Submit expense report by end of month", "2026-12-31 18:00 ring 12-30 10:00 Submit expense report");
        EnCheck("New post: we ship before 2027", "nothing");
        EnCheck("Call back in 2 hours", "2026-12-27 19:30 ring 12-27 19:00 Call back");
        EnCheck("Deadline is Jan. 5. Please submit the form by then.", "2027-01-05 18:00 ring 01-05 09:00 Deadline is");
        return o;
    }
}
