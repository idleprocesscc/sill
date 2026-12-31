namespace Sill;

static partial class When
{
    public record Item(string What, DateTime? At, bool Clock, bool Lim);

    const string SL = """(?<![0-9./:])(1[0-2]|0?[1-9])/(3[01]|[12][0-9]|0?[1-9])(?![0-9/.%:])""";
    const string NO = "(?![线楼院床桌店窗位厅馆室座栋层柜道站厂库码箱厢铺摊格屋闸仓字]|门(?!诊)|口(?!试)|房间|机(?!场)|车(?![检险])|台(?!风)|球(?!赛)|(?<=日)游)";
    const string DAY =
        SL + "|下个?月[0-9一二三四五六七八九十]{1,3}[日号]|[0-9]{1,2}月[0-9]{1,2}[日号]|(?<![0-9月])[0-9]{1,2}[日号]" + NO
        + "|(本|这|下)?(周|星期|礼拜)[一二三四五六日天]|今[天晚早]|明[天晚早]|后天|周末|月底|下班前";
    const string NUM =
        "[①-⑳]|[（(][0-9一二三四五六七八九十]{1,2}[)）]|(?:(?<=^|\\s|[。；;，,：:])(?:[0-9]{1,2}[.、)）](?![0-9])|[一二三四五六七八九十][、.]|(?:另外|此外|还有|同时|以及)[,，、]?))";
    const string HUI =
        "(?<=[一-龥])(?<![不学机社体理领误只都也就还才应该将能可肯准总怎哪谁我你他她它们咱您定然必许待等省教工协商公金后午上概计统师时候说讲想又再便的一二三四五六七八九十日天])(?<![天日一二三四五六今明昨后]晚)会(?![员计所长场址馆话意心儿客徽费标])(?=$|[^一-龥]|[先改要别记推延定时前后上请取照即还都也就需必和与及完结散开见呢吧啊哈])";
    const string EVENT =
        "开.{0,6}会|会议|例会|聚餐|集合|出发|演出|彩排|考试|面试|上课|复诊|体检|党课|培训|讲座|评审|答辩|值班|团建|直播|航班|起飞|检查|查.{0,4}表|报到|大寿|寿宴|生日|婚礼|结婚|喜酒|满月酒|订婚|葬礼|追悼|" + HUI;
    const string WHO = """(?:[^，,。]{1,6}?(?:说|讲|交代|嘱咐|叮嘱)[了过]?[:：]?)?(?:(?:让|叫|帮|喊)(?:我们|咱们|我|咱))?""";
    const string PAST = "上(个)?(周|星期|礼拜|月)|昨[天日晚]|前天|已经|已于|已(提交|交|缴|报|办|完成|处理|发送|寄出)|开过|交过|过了|结束了|完成了";
    const string MONTH =
        """(jan(?:uary)?|feb(?:ruary)?|mar(?:ch)?|apr(?:il)?|may|june?|july?|aug(?:ust)?|sep(?:t(?:ember)?)?|oct(?:ober)?|nov(?:ember)?|dec(?:ember)?)\.?""";
    const string HEAD =
        "^(?:(?:" + DAY
        + "|下个?(?:周|星期|礼拜)|下个?月|(?:本|这个?)(?:周|星期|礼拜|月))\\s*的?)?\\s*(?:要[做干办交带买弄]的(?:事情?)?|(?:的)?(?:工作|会议|学习|值班)?安排|待办(?:事项)?|计划|清单|任务|[Tt]o ?[Dd]o(?:s| list)?)(?:如下)?\\s*[:：]?$";
    const string CB = """^(?:[-*+•·]\s*(?:\[[ xX]?\]\s*)?|\[[ xX]?\]\s*)""";

    static readonly string[] MONTHS = { "jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct", "nov", "dec" };

    static string MdEn(string t)
    {
        string F(string mo, string d, string all)
        {
            if (!int.TryParse(d, out var n) || n < 1 || n > 31) return all;
            var dm = mo.ToLowerInvariant();
            int k = Array.FindIndex(MONTHS, x => dm.StartsWith(x, StringComparison.Ordinal));
            return k >= 0 ? $"{k + 1}月{n}日" : all;
        }
        t = Swap(t, "(?<![A-Za-z])" + MONTH + """\s?([0-3]?[0-9])(?:st|nd|rd|th)?(?![0-9:A-Za-z])""",
            g => F(g[1], g[2], g[0]));
        t = Swap(t, """(?<![0-9:./A-Za-z])([0-3]?[0-9])(?:st|nd|rd|th)?\s?(?:of\s)?""" + MONTH + "(?![A-Za-z])",
            g => F(g[2], g[1], g[0]));
        return t;
    }

    public static bool Lim(string s) =>
        M(s, "到期|过期|失效|续费|扣款|还款|截止|截至|内完成|[天日周]之?内|为止|(?<=[一-龥0-9)\\s])(?<![提目当空])前(?![往台面期三两几段后列年任]|提(?!交|出|供|报))") != null
        || M(s, "[0-9][日号]" + NO + ".*(报送|提交|上报|上交|填报|反馈|报名|交)") != null;

    static string Ends(string s, DateTime now)
    {
        int mo = now.Month, y = now.Year;
        static string Last(int k, int y) => $"{k}月{DateTime.DaysInMonth(y, k)}日前";
        var t = Swap(s, "(?:(本|这个?)|(下个?)|(?<![0-9])([0-9]{1,2}|[一二三四五六七八九十]{1,3}))?月底(?:之|以)?前?", g =>
        {
            if (g[2].Length > 0) return mo == 12 ? Last(1, y + 1) : Last(mo + 1, y);
            if (g[3].Length > 0 && Num(g[3]) is int k && k >= 1 && k <= 12) return Last(k, k < mo ? y + 1 : y);
            return g[3].Length == 0 ? Last(mo, y) : g[0];
        });
        return Swap(t, "(?<![明去前])年底(?:之|以)?前?", _ => "12月31日前");
    }

    static string Hours(string s)
    {
        const string T = "(?:早上|上午|中午|下午|晚上)?(?:[0-9]{1,2}:[0-9]{2}|[0-9零一二两三四五六七八九十]{1,3}点(?:半|[0-9]{1,2}分?)?)";
        const string R = T + "\\s*(?:-|~|～|—|–|至|到)\\s*" + T;
        return Rep(s,
            "(?:营业|客服|服务|办公|开放|门诊|接待|咨询|热线|开馆|售票|配送|运营|在线|工作)(?:时间|时段)[:：为是]?\\s*(?:(?:每天|每日|工作日|周末|节假日|全年|(?:周|星期)[一二三四五六日天](?:至|到|-|~)(?:周|星期)?[一二三四五六日天])[:：]?\\s*)?"
            + R + "|(?:每天|每日)?" + R + "\\s*(?:营业|开放|接待|服务|在线|开门)", " ");
    }

    const string CHAT = "太(?:好看|好吃|好玩|好听|棒|赞|美|爽|精彩)了|推荐给你|^现在是|大概.{0,3}点(?:左右)?到|了[0-9一二三四五六七八九十]{1,2}点多|好困|好累|好烦|好饿|困死|累死|烦死|饿死|不想(起|上班|去|动)|呜{2,}|唉|啊{2,}|哈{2,}|😭|🥱|😴|😩";

    static bool Idle(string s)
    {
        bool ask = M(s, "记得|别忘|提醒|请|务必|帮我|叫我|喊我") != null;
        if (M(s, CHAT) != null && !ask) return true;
        var e = Trim(s, " ,，。.!！~～");
        return M(e, "^(我|俺|本人)(?!们)") != null && (M(e, "[了啦]$") != null || M(e, "了[,，]?(?:你呢|呢|哈+|哦|噢)$") != null) && !ask && M(e, "要|得|该|准备|打算|会|改|推|延") == null;
    }

    static IEnumerable<string> Clauses(string s)
    {
        var c = s.Split(',', '，');
        if (c.Count(x => M(x, DAY) != null) <= 1) return new[] { s };
        var o = new List<string>();
        foreach (var x in c)
            if (M(x, DAY) != null || o.Count == 0) o.Add(x);
            else o[^1] += "，" + x;
        return o;
    }

    static string Name(List<string> S, string s)
    {
        var a = Title(new List<string>(), s);
        return Len(a) >= 2 && M(s, "^(会议|活动|开会|报到)?时间") == null ? a : Title(S, s);
    }

    public static List<Item> Items(string t0, DateTime now)
    {
        var raw = new List<string>();
        var t = MdEn(t0);
        bool num = M(t, "[①-⑳]|[（(][0-9一二三四五六七八九十]{1,2}[)）]|(?:^|\\s|[。；;，,：:])(?:[0-9]{1,2}[.、)）](?![0-9])|[一二三四五六七八九十][、.])") != null;
        string? carry = null;
        bool under = false, nw = false, nmo = false;
        foreach (var line in t.Split('\n'))
        {
            var h = Rep(Rep(line.Trim(' ', '\t', '\r'), CB, ""),
                "^[【\\[][^】\\]]{0,12}[】\\]]\\s*(?=.*(?:安排|待办|计划|清单|任务|[:：]$))", "");
            var dh = M(h, DAY)?[0];
            bool hw = M(h, "下个?(周|星期|礼拜)") != null;
            bool hm = M(h, "下个?月(?![0-9一二三四五六七八九十])") != null;
            if (M(h, HEAD) != null || ((dh != null || hw || hm) && Len(h) < 30 && M(h, "[:：]$") != null))
            {
                carry = dh;
                under = true;
                num = true;
                nw = hw;
                nmo = hm;
                var rest = Rep(h, DAY + "|下个?(周|星期|礼拜)|下个?月|凌晨|早上|上午|中午|下午|傍晚|晚上|[0-9:：]+|[零一二两三四五六七八九十]+点[半整]?|如下|的|[,，\\s]", "");
                if (M(h, HEAD) != null || Len(rest) < 2) continue;
            }
            foreach (var l in line.Split(new[] { '。', '！', '!', ';', '；' }, StringSplitOptions.None))
            {
                foreach (var p in Rep(l, NUM, "\u0001").Split('\u0001'))
                {
                    if (!under) { raw.Add(p); continue; }
                    var q = Rep(p, CB, "");
                    if (nw) q = Rep(q, "(?<![上下本这个])(周|星期|礼拜)(?=[一二三四五六日天])", "下$1");
                    if (nmo) q = Rep(q, "(?<![0-9月])([0-9]{1,2})[日号]" + NO + "(?![之以]?内)", "下个月$1号");
                    raw.Add(carry != null && M(q, DAY) == null && q.Trim().Length > 0 ? carry + " " + q : q);
                }
            }
        }
        var S = raw
            .Select(s => Trim(Rep(Rep(s, "(本|这)周(之)?内", "周日前"), "(本|这)月(之)?内", $"{now.Month}月{DateTime.DaysInMonth(now.Year, now.Month)}日前"), " \t,，、:："))
            .Where(s => Len(s) >= 2)
            .SelectMany(Split).SelectMany(Clauses).Select(s => Trim(s, " ,，、")).ToList();

        var o = new List<Item>();
        foreach (var s in S)
        {
            if (Rule(s) is { } q && (q == "week" || q.StartsWith("days:") || q.StartsWith("month:"))) continue;
            if (M(s, PAST) != null || Idle(s)) continue;
            if (Day(s, now, true) is { } dc)
            {
                bool accept =
                    dc.d > now && (dc.d - now).TotalDays < 200
                    && (M(s, "今[天晚早]") == null || dc.d.Date == now.Date)
                    && M(s, "(将|会)(在|于)|预计|自动") == null;
                if (accept)
                {
                    var stripped = Rep(s, DAY + "|凌晨|早上|上午|中午|下午|傍晚|晚上|[0-9:：]+|[零一二两三四五六七八九十]+点[半整]?|记得|别忘了?|请|务必|需要|要|得|\\s", "");
                    bool action = M(stripped, "^" + WHO + "(?:去|把.{1,8})?(?:" + DO + ")") != null;
                    accept = num || (dc.clock && M(s, "[0-9:点]") != null) || Lim(s) || action || M(s, EVENT) != null;
                }
                if (accept) o.Add(new Item(Name(S, s), dc.d, dc.clock, Lim(s)));
                continue;
            }
            if (M(s, "^(各位|大家|亲爱的|通知|关于|@)|[:：]$|收到请|谢谢|辛苦|知悉|准时|配合|理解|支持|注意安全|如有疑问") == null
                && (Task(Title(new List<string>(), s)) || M(s, "^(请|需|务必|记得|别忘)") != null))
                o.Add(new Item(Title(new List<string>(), s), null, false, false));
        }
        return o;
    }

    public static DateTime RingOf(Item x, DateTime now, bool raw = false)
    {
        var d = x.At!.Value;
        DateTime r;
        if (x.Lim)
            r = x.Clock ? d.AddHours((d - now).TotalHours > 6 ? -2 : -0.5) : H(d, 9);
        else
            r = x.Clock ? d.AddMinutes(-15) : H(d, 9);
        if (M(x.What, "到期|过期|失效|续费|扣款|还款") != null) r = H(d.AddDays(-1), 10);
        if (raw) return r;
        if (r <= now) r = Min(now.AddMinutes(30), d.AddMinutes(-1));
        return Max(r, now.AddSeconds(60));
    }

    static string Stamp(Item x)
    {
        if (x.At is not { } d) return "";
        var wd = "一二三四五六日"[(int)d.DayOfWeek == 0 ? 6 : (int)d.DayOfWeek - 1];
        return "　" + $"{d.Month}月{d.Day}日({wd})" + (x.Clock ? $" {d.Hour}:{d.Minute:00}" : "") + (x.Lim ? "前" : "");
    }

    public static Due MakeList(IReadOnlyList<Item> I, DateTime now)
    {
        var f = I.Where(x => x.At != null).OrderBy(x => RingOf(x, now)).First();
        return new Due(f.At!.Value, RingOf(f, now), string.Join("\n", I.Select(x => "- [ ] " + x.What + Stamp(x))), f.Clock);
    }

    public static Item? NextIn(string t, DateTime now)
    {
        Item? best = null;
        DateTime bestAt = default;
        foreach (var r in Read(t).Where(x => x.Box && !x.Off))
        {
            if (Day(r.S, now, true) is not { } d || d.d <= now) continue;
            var x = new Item(r.S, d.d, d.clock, Lim(r.S));
            var ring = RingOf(x, now, true);
            if (ring <= now) continue;
            if (best == null || ring < bestAt) { best = x; bestAt = ring; }
        }
        return best;
    }
}
