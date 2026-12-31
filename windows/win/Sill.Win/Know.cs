using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Sill;

public static partial class Know
{
  private const string HC = @"\u2E80-\u2E99\u2E9B-\u2EF3\u2F00-\u2FD5\u3005\u3007\u3021-\u3029\u3038-\u303B\u3400-\u4DBF\u4E00-\u9FFF\uF900-\uFA6D\uFA70-\uFAD9";
  private const string H = "[" + HC + "]";
  private const string HIRA = @"\u3041-\u3096\u309D-\u309F";
  private const string KATA = @"\u30A1-\u30FA\u30FD-\u30FF\u31F0-\u31FF\u32D0-\u32FE\u3300-\u3357\uFF66-\uFF6F\uFF71-\uFF9D";
  private const string KC = HIRA + KATA + "ー";
  private const string GC = "가-힣";

  public static bool Hit(string s, string r) => Rx.Re(r, true, false).IsMatch(s);
  public const string CJK = "[" + HC + HIRA + KATA + GC + "]";
  public static readonly (string, string)[] FIELD =
  {
    ("", @"密码|密碼|口令|password|passwd|passcode|\bpwd\b|\bpass\b|\bpin\b(?! ?code)|パスワード|비밀번호|搜索|搜尋|search|検索|검색|用户名|使用者名稱|username|user name|ユーザー名|아이디|备注|備註|remark"),
    ("邮箱", @"邮箱|電子郵件|电子邮件|電郵|信箱|e-?mail|メール|이메일|correo|@"),
    ("key", @"api[ _-]?(key|キー|키)|token|トークン|토큰|secret|密钥|密鑰|金鑰|令牌|^\s*key\s*$"),
    ("仓库", @"仓库|repo(sitory)?\b|リポジトリ|저장소"),
    ("网址", @"url|网址|網址|链接|連結|リンク|링크|endpoint|エンドポイント|website|ウェブサイト|웹사이트|接口地址|homepage"),
    ("IP", @"\bip\b|ip ?地址|主机|主機|\bhost(name)?\b|ホスト|호스트|服务器地址|伺服器"),
    ("端口", @"端口|連接埠|\bport\b|ポート|포트"),
    ("手机号", @"手机|手機|电话|電話|联系方式|聯絡|携帯|phone|mobile|\btel\b|휴대폰|휴대전화|전화|연락처|tel[eé]fono|t[eé]l[eé]phone|telefon"),
    ("身份证", @"身份证|身分證|证件号|id card|id number"),
    ("银行卡", @"银行卡|信用卡|卡号|卡號|card number|cc-number|银行账[号户]|カード番号|카드 ?번호"),
    ("邮编", @"邮编|邮政编码|郵遞區號|郵便番号|우편번호|zip|postal|postcode|plz|c[oó]digo postal"),
    ("验证码", @"验证码|驗證碼|校验码|認証コード|確認コード|인증 ?번호|\botp\b|verification code"),
    ("单号", @"单号|單號|订单号|訂單編號|注文番号|追跡番号|주문 ?번호|운송장|tracking|order (no|number|id)"),
    ("车牌", @"车牌|車牌|license plate|plate number"),
    ("班次", @"航班|车次|車次|班次|flight|便名|항공편|train (no|number)"),
    ("日期", @"日期|出生|生日|日付|生年月日|날짜|생년월일|\bdate\b|birthday"),
    ("金额", @"金额|金額|价格|價格|单价|总价|금액|가격|amount|price"),
    ("模型", @"模型|model|モデル|모델"),
    ("公司", @"公司|单位|單位|学校|學校|机构|抬头|抬頭|会社|勤務先|회사|기관|company|organi[sz]ation|school"),
    ("省市区", @"省.{0,3}市.{0,3}区|所在地区|所在地$"),
    ("省", @"省份|^\s*省\s*$|縣市|都道府県|시/?도|province|\bstate\b"),
    ("市", @"市区町村|城市|^\s*市\s*$|\bcity\b|시/?군/?구|ciudad|ville"),
    ("区", @"区县|鄉鎮市區|^\s*[区县]\s*$|district"),
    ("详细地址", @"番地|丁目|상세 ?주소"),
    ("假名", @"フリガナ|ふりがな|カナ"),
    ("姓", @"last ?name|family ?name|surname|^\s*(姓|성|セイ)\s*$|apellido"),
    ("名", @"first ?name|given ?name|^\s*(名|メイ)\s*$"),
    ("姓名", @"姓名|氏名|お名前|名前|이름|성명|받는 ?(사람|분)|收件人|收貨人|收货人|联系人|聯絡人|受取人|お届け先|宛名|full ?name|your name|^\s*(name|nombre|nom)\s*[*:：]?\s*$"),
    ("地址", @"地址|住所|주소|address|street|direcci[oó]n|adresse"),
  };
  private const string OTHER = "紧急联系|緊急聯絡|推荐人|推薦人|介绍人|介紹人|担保人|緊急連絡|紹介者|emergency|referr(er|al|ed)|reference (name|phone)";
  private const string WHERE = @"地址|住址|住所|postal address|(mailing|shipping|billing|street|home|work|company|delivery|recipient) address|address ?(line)? ?[12]\b";
  private const string LINE2 = @"(address|addr)[ _-]?(line)?[ _-]?2|地址(行)? ?2|第二行|住所 ?[(（]?[2２][)）]?";
  private const string OTP =
    @"验证码|驗證碼|校验码|校驗碼|动态码|動態碼|动态密码|動態密碼|认证码|認證碼|口令|captcha|verif|\botp\b|\bcvv2?\b|\bcvc2?\b|passcode|security code|one-?time (?:code|password|pin)|認証コード|認証番号|確認コード|ワンタイム|인증";
  private const string SENDER = @"寄件人|寄件方|发件人|發件人|寄方|发货人|發貨人|寄送人|ご依頼主|差出人|\bsender\b|\bfrom (?:name|address|phone)";

  private const string EMG = @"紧急|緊急|emergency|\bICE\b";
  private const string REL = @"关系|關係|続柄|관계|relationship|\brelation\b";
  private static string? EmgField(string s)
  {
    if (Hit(s, EMG))
    {
      if (Hit(s, REL)) return "紧急关系";
      if (Hit(s, @"电话|電話|手机|手機|方式|号码|號碼|番号|phone|\btel|mobile|number|連絡先\s*$")) return "紧急电话";
      if (Hit(s, @"姓名|名字|氏名|名前|name|联系人|聯絡人|聯繫人|连络人|連絡者|contact\s*$|紧急联系人?\s*$|緊急聯絡人\s*$")) return "紧急联系人";
      return "";
    }
    if (Hit(s, REL) && !Hit(s, OTHER)) return "紧急关系";
    return null;
  }
  private static string? SeiMei(string s)
  {
    if (Hit(s, @"カナ|フリガナ|ふりがな|よみ|\bkana\b")) return null;
    const string cls = "[" + HC + HIRA + KATA + "]";
    string lone(string c) => "(?<!" + cls + ")" + c + "(?!" + cls + ")";
    if (Hit(s, lone("姓"))) return "姓";
    if (Hit(s, lone("名"))) return "名";
    return null;
  }

  public static string Field(string own, string before, string group = "")
  {
    own ??= "";
    before ??= "";
    group ??= "";
    if (group.Length > 0 && Hit(group, EMG) && !Hit(own + " " + before, EMG))
    {
      switch (Field(own, before))
      {
        case "姓名": return "紧急联系人";
        case "手机号": return "紧急电话";
        case "紧急关系": return "紧急关系";
        default: return "";
      }
    }
    foreach (var s in new[] { own, before })
    {
      if (s.Length == 0) continue;
      var k = EmgField(s);
      if (k != null) return k;
    }
    if (Hit(own, OTP) || Hit(Suffix(before, 16), OTP)) return "";
    if (Hit(own + " " + Suffix(before, 16), SENDER) || Hit(own + " " + Suffix(before, 16), NOTBANK)) return "";
    if (Hit(own, @"^\s*web ?address\s*[*:：]?\s*$")) return "网址";
    var sm = SeiMei(own);
    if (sm != null) return sm;
    var sb = SeiMei(before);
    if (sb != null && (own.Trim(' ', '\t').Length == 0 || Hit(own, @"^\s*(?:お?名前|ご?氏名|姓名|name|full ?name)\s*$"))) return sb;
    if (Hit(own + " " + Suffix(before, 16), "礼品卡|禮品卡|会员卡|會員卡|gift ?card|coupon|voucher|优惠券")
      || Hit(own, @"max.{0,8}token|token.{0,8}(limit|count|数|數|上限|budget)|\btokens\b"))
      return "";
    if (Hit(own, @"验证码|驗證碼|校验码|認証コード|確認コード|인증 ?번호|\botp\b|(verification|security|confirmation|one-?time).{0,6}code")) return "验证码";
    if (before.Cnt() <= 16 && Hit(before, "密码|密碼|password|passwd|パスワード|비밀번호") && !Hit(before, "忘|forgot|忘れ")) return "";
    foreach (var s in new[] { own, before })
    {
      if (s.Length == 0) continue;
      if (Hit(s, OTHER)) return "";
      if (Hit(s, WHERE) && !Hit(s, @"\bip\b|网址|網址|邮箱|郵箱|e-?mail|接口|服务器|伺服器|主机|web")) return Hit(s, LINE2) ? "" : "地址";
      foreach (var (k, r) in FIELD) if (Hit(s, r)) return k;
    }
    return "";
  }

  public sealed class Legend
  {
    public string Group = "", Before = "", Last = "";
    private HashSet<string> seen = new();
    private static string Pre(string v) => v.Length > 40 ? v[..40] : v;
    public void Text(string v)
    {
      if (!Hit(v, @"[\p{L}\p{N}]")) return;
      if (Before.Length > 0 && Hit(Group, SENDER) && Hit(Before, "收件|收货|收貨|收方|お届け先|recipient|ship to"))
      {
        Group = "";
        seen = new();
      }
      if (Before.Length > 0 && Before.Cnt() <= 24 && !Hit(Before, @"^[（(【\[*※]|^\s*(?:请|請|please)")
        && (Hit(Before, EMG) || Field("", Before).Length == 0))
      {
        Group = Before;
        seen = new();
      }
      Before = Pre(v);
    }
    public void Head(string v)
    {
      Group = Pre(v);
      Before = "";
      seen = new();
    }
    public string Box(string own)
    {
      var k = Box0(own);
      Last = k;
      return k;
    }
    private string Box0(string own)
    {
      var b = Before;
      Before = "";
      var k0 = Field(own, b);
      if (Group.Length > 0 && Hit(Group, SENDER)) return "";
      if (Last == "紧急联系人" && k0 == "手机号" && !Hit(own + " " + b, "本人|自己|你的|您的|your")) return "紧急电话";
      if (Group.Length == 0 || !Hit(Group, EMG)) return k0;
      var k = Field(own, b, Group);
      if (k.Length == 0 && k0.Length > 0 || k.Length > 0 && seen.Contains(k))
      {
        Group = "";
        seen = new();
        return k0;
      }
      if (k.Length > 0) seen.Add(k);
      return k;
    }
  }

  public static bool IdCard(string s)
  {
    if (!Hit(s, "^[1-9][0-9]{5}(19|20)[0-9]{9}[0-9X]$")) return false;
    int[] w = { 7, 9, 10, 5, 8, 4, 2, 1, 6, 3, 7, 9, 10, 5, 8, 4, 2 };
    var d = s.ToUpperInvariant();
    int k = 0;
    for (int i = 0; i < 17; i++) k += w[i] * (d[i] - '0');
    k %= 11;
    return "10X98765432"[k] == d[17];
  }

  public static bool Bank(string s)
  {
    var d = new string(s.Where(c => c != ' ' && c != '-').ToArray());
    if (!Hit(d, "^[3-6][0-9]{14,18}$")) return false;
    int n = 0;
    for (int i = 0; i < d.Length; i++)
    {
      char c = d[d.Length - 1 - i];
      if (c < '0' || c > '9') return false;
      int v = c - '0';
      if (i % 2 == 1)
      {
        v *= 2;
        if (v > 9) v -= 9;
      }
      n += v;
    }
    return n % 10 == 0;
  }

  private const string NOTBANK =
    @"(?:就[诊診]|[诊診][疗療]|医[保疗]|醫[保療]|社保|校园|校園|学生|學生|会员|會員|积分|積分|饭|飯|一卡通|借[书書]|门禁|門禁|健身|加油|公交)卡[号號]?|病[历歷案][号號]|(?:住院|门诊|門診|患者|学|學|学籍|學籍)[号號]|診察券(?:番号)?|学生証(?:番号)?|会員(?:番号|カード)|(?:patient|member(?:ship)?|student|library|loyalty) ?(?:card|id|no\.?|number)|\bMRN\b";

  public static bool Secret(string t)
  {
    var s = t.Trim();
    if (IdCard(s) || Bank(s)) return true;
    var sb = new StringBuilder();
    var pieces = new List<string>();
    foreach (char c in s)
    {
      if ("0123456789Xx".IndexOf(c) >= 0) sb.Append(c);
      else { pieces.Add(sb.ToString()); sb.Clear(); }
    }
    pieces.Add(sb.ToString());
    if (pieces.Any(p => IdCard(p) || p.Cnt() > 14 && Bank(p)) || Spaced(s) || Password(s)) return true;
    return s.Cnt() < 2400 && Each(s, false).Any(d => d.ContainsKey("银行卡") || d.ContainsKey("身份证") || d.ContainsKey("key"));
  }

  private const string PW =
    @"(?:(?<![A-Za-z])(?:pass(?:word|wd|code)?|pwd|pw|pin(?! ?code))(?![A-Za-z])|密码|密碼|口令|暗証番号|パスワード|비밀번호|비번|mot de passe|passwort|kennwort|contraseña)";

  public static bool Password(string s)
  {
    if (Hit(s, "(?<!boarding |bus |day |season |hall |ski |free |e-|学)" + PW + @"\s*(?:[:：=]|是|为|為|は|:)\s*[^\s?？]{4,}")) return true;
    if (Hit(s, @"(?:密码|密碼|口令|パスワード|비밀번호|\bpassw(?:or)?d|\bpwd)\s+(?=[^\s]*[0-9])[!-~]{6,}")) return true;
    return !s.Contains("://") && Hit(s, @"^(?=\S*[A-Z])(?=\S*[a-z])(?=\S*[0-9])(?=\S*[!#$%^&*?~+=])[!-~]{8,40}$");
  }

  private static readonly Regex SpacedRx = new Regex(
    @"(?<![0-9])(?:[0-9]{4}([ -])[0-9]{4}\1[0-9]{4}\1[0-9]{3,7}|3[47][0-9]{2}[ -][0-9]{6}[ -][0-9]{5})(?![0-9])");

  public static bool Spaced(string s)
  {
    foreach (Match m in SpacedRx.Matches(s)) if (Bank(m.Value)) return true;
    return false;
  }

  private static string Suffix(string s, int n)
  {
    if (s.Length <= n) return s;
    var idx = StringInfo.ParseCombiningCharacters(s);
    return idx.Length <= n ? s : s.Substring(idx[idx.Length - n]);
  }

  private sealed class M
  {
    public int Loc, Len;
    public string?[] G = Array.Empty<string?>();
    public int[] GL = Array.Empty<int>(), GN = Array.Empty<int>();
    public int End => Loc + Len;
    public string All => G[0]!;
  }

  private static class Rx
  {
    private static readonly Dictionary<string, Regex> cache = new();
    private static readonly object lk = new();

    public static Regex Re(string p, bool ci, bool multi = true)
    {
      var k = (ci ? "i" : "c") + (multi ? "m" : "s") + p;
      lock (lk)
      {
        if (cache.TryGetValue(k, out var r)) return r;
        var o = RegexOptions.CultureInvariant;
        if (ci) o |= RegexOptions.IgnoreCase;
        if (multi) o |= RegexOptions.Multiline;
        r = new Regex(p, o);
        cache[k] = r;
        return r;
      }
    }

    public static M Pack(Match m)
    {
      int n = m.Groups.Count;
      var r = new M { Loc = m.Index, Len = m.Length, G = new string?[n], GL = new int[n], GN = new int[n] };
      for (int i = 0; i < n; i++)
      {
        var g = m.Groups[i];
        if (g.Success) { r.G[i] = g.Value; r.GL[i] = g.Index; r.GN[i] = g.Length; }
        else { r.G[i] = null; r.GL[i] = -1; r.GN[i] = 0; }
      }
      return r;
    }

    public static M? Find(string s, string p, bool ci = false, int from = 0, int? to = null)
    {
      if (from < 0 || from > s.Length) return null;
      var re = Re(p, ci);
      Match m;
      if (to == null) m = re.Match(s, from);
      else
      {
        int len = to.Value - from;
        if (len < 0 || from + len > s.Length) return null;
        m = re.Match(s, from, len);
      }
      return m.Success ? Pack(m) : null;
    }

    public static List<M> Finds(string s, string p, bool ci = false)
    {
      var l = new List<M>();
      foreach (Match m in Re(p, ci).Matches(s)) l.Add(Pack(m));
      return l;
    }
  }
}

internal static class KnowExt
{
  public static int Cnt(this string s)
  {
    bool simple = true;
    foreach (char c in s) if (c >= 0x300 || c == '\r') { simple = false; break; }
    return simple ? s.Length : new StringInfo(s).LengthInTextElements;
  }
  private static bool Edge(char c) => " \n\t\u0001\u0002\u0003,，、。.;；:：|/-–—·~～".IndexOf(c) >= 0 || char.IsWhiteSpace(c);
  public static string KTrim(this string s)
  {
    int a = 0, b = s.Length;
    while (a < b && Edge(s[a])) a++;
    while (b > a && Edge(s[b - 1])) b--;
    return s.Substring(a, b - a);
  }
  public static bool Has(this string s, string p, bool ci = false) => Know.RxFind(s, p, ci) != null;
  public static string? Grab(this string s, string p, int i = 0) => Know.RxGrab(s, p, false, i);
  public static string? Grab(this string s, string p, bool ci, int i = 0) => Know.RxGrab(s, p, ci, i);
  public static string Swap(this string s, string p, string w, bool ci = false) => Know.RxSwap(s, p, w, ci);
  public static string Ord(this string s, int n) => s;
}

public static partial class Know
{
  internal static object? RxFind(string s, string p, bool ci) => Rx.Find(s, p, ci);
  internal static string? RxGrab(string s, string p, bool ci, int i)
  {
    var m = Rx.Find(s, p, ci);
    return m != null && i < m.G.Length ? m.G[i] : null;
  }
  internal static string RxSwap(string s, string p, string w, bool ci) => Rx.Re(p, ci).Replace(s, w);
}

public static partial class Know
{
  private static class Words
  {
    public static readonly string cnCity = """
    石家庄 唐山 秦皇岛 邯郸 邢台 保定 张家口 承德 沧州 廊坊 衡水 太原 大同 阳泉 长治 晋城 朔州 晋中 运城 忻州 临汾 吕梁
    呼和浩特 包头 乌海 赤峰 通辽 鄂尔多斯 呼伦贝尔 巴彦淖尔 乌兰察布 兴安 锡林郭勒 阿拉善 沈阳 大连 鞍山 抚顺 本溪 丹东 锦州 营口 阜新 辽阳 盘锦 铁岭 朝阳 葫芦岛
    长春 吉林 四平 辽源 通化 白山 松原 白城 延边 哈尔滨 齐齐哈尔 鸡西 鹤岗 双鸭山 大庆 伊春 佳木斯 七台河 牡丹江 黑河 绥化 大兴安岭
    南京 无锡 徐州 常州 苏州 南通 连云港 淮安 盐城 扬州 镇江 泰州 宿迁 杭州 宁波 温州 嘉兴 湖州 绍兴 金华 衢州 舟山 台州 丽水
    合肥 芜湖 蚌埠 淮南 马鞍山 淮北 铜陵 安庆 黄山 滁州 阜阳 宿州 六安 亳州 池州 宣城 福州 厦门 莆田 三明 泉州 漳州 南平 龙岩 宁德
    南昌 景德镇 萍乡 九江 新余 鹰潭 赣州 吉安 宜春 抚州 上饶 济南 青岛 淄博 枣庄 东营 烟台 潍坊 济宁 泰安 威海 日照 临沂 德州 聊城 滨州 菏泽
    郑州 开封 洛阳 平顶山 安阳 鹤壁 新乡 焦作 濮阳 许昌 漯河 三门峡 南阳 商丘 信阳 周口 驻马店 武汉 黄石 十堰 宜昌 襄阳 鄂州 荆门 孝感 荆州 黄冈 咸宁 随州 恩施
    长沙 株洲 湘潭 衡阳 邵阳 岳阳 常德 张家界 益阳 郴州 永州 怀化 娄底 湘西 广州 韶关 深圳 珠海 汕头 佛山 江门 湛江 茂名 肇庆 惠州 梅州 汕尾 河源 阳江 清远 东莞 中山 潮州 揭阳 云浮
    南宁 柳州 桂林 梧州 北海 防城港 钦州 贵港 玉林 百色 贺州 河池 来宾 崇左 海口 三亚 三沙 儋州
    成都 自贡 攀枝花 泸州 德阳 绵阳 广元 遂宁 内江 乐山 南充 眉山 宜宾 广安 达州 雅安 巴中 资阳 阿坝 甘孜 凉山 贵阳 六盘水 遵义 安顺 毕节 铜仁 黔西南 黔东南 黔南
    昆明 曲靖 玉溪 保山 昭通 丽江 普洱 临沧 楚雄 红河 文山 西双版纳 大理 德宏 怒江 迪庆 拉萨 日喀则 昌都 林芝 山南 那曲 阿里
    西安 铜川 宝鸡 咸阳 渭南 延安 汉中 榆林 安康 商洛 兰州 嘉峪关 金昌 白银 天水 武威 张掖 平凉 酒泉 庆阳 定西 陇南 临夏 甘南
    西宁 海东 海北 黄南 果洛 玉树 海西 银川 石嘴山 吴忠 固原 中卫 乌鲁木齐 克拉玛依 吐鲁番 哈密 昌吉 博尔塔拉 巴音郭楞 阿克苏 克孜勒苏 喀什 和田 伊犁 塔城 阿勒泰
    """;
    public static readonly string cnCounty = """
    昆山 常熟 张家港 太仓 江阴 宜兴 溧阳 丹阳 扬中 句容 仪征 高邮 靖江 泰兴 兴化 如皋 海安 启东 东台 邳州 新沂 义乌 东阳 永康 兰溪 慈溪 余姚 诸暨 嵊州 海宁 桐乡 平湖 温岭 临海 玉环 瑞安 乐清 龙港 江山 建德 龙泉
    晋江 石狮 南安 福清 福安 福鼎 邵武 武夷山 建瓯 永安 漳平 胶州 平度 莱西 寿光 诸城 青州 高密 昌邑 安丘 龙口 莱阳 莱州 招远 栖霞 海阳 荣成 乳山 曲阜 邹城 新泰 肥城 滕州 乐陵 禹城 临清 邹平
    荥阳 新密 新郑 登封 巩义 汝州 舞钢 林州 卫辉 辉县 长垣 沁阳 孟州 禹州 长葛 义马 灵宝 永城 项城 邓州 济源 仙桃 潜江 天门 大冶 丹江口 宜都 当阳 枝江 老河口 枣阳 宜城 钟祥 京山 应城 安陆 汉川 石首 洪湖 松滋 监利 麻城 武穴 赤壁 广水 利川
    浏阳 宁乡 醴陵 湘乡 韶山 耒阳 常宁 武冈 邵东 汨罗 临湘 津市 沅江 资兴 洪江 冷水江 涟源 吉首 四会 台山 开平 鹤山 恩平 廉江 雷州 吴川 高州 化州 信宜 兴宁 陆丰 阳春 英德 连州 普宁 罗定 乐昌 南雄
    都江堰 彭州 邛崃 崇州 简阳 广汉 什邡 绵竹 江油 阆中 峨眉山 华蓥 万源 射洪 隆昌 会理 西昌 康定 马尔康 清镇 仁怀 赤水 盘州 凯里 都匀 福泉 兴义 兴仁 安宁 宣威 腾冲 香格里拉 个旧 开远 蒙自 弥勒 景洪 芒市 瑞丽
    兴平 彬州 韩城 华阴 神木 子长 敦煌 玉门 华亭 合作 格尔木 德令哈 灵武 青铜峡 石河子 库尔勒 伊宁 奎屯 阜康 库车 辛集 晋州 新乐 遵化 迁安 滦州 武安 南宫 沙河 涿州 定州 安国 高碑店 泊头 任丘 黄骅 河间 霸州 三河 深州 平泉
    古交 高平 介休 永济 河津 原平 侯马 霍州 孝义 汾阳 怀仁 新民 瓦房店 庄河 海城 东港 凤城 凌海 北镇 盖州 大石桥 灯塔 调兵山 开原 北票 凌源 兴城 榆树 德惠 公主岭 蛟河 桦甸 舒兰 磐石 双辽 梅河口 集安 临江 扶余 洮南 大安 延吉 图们 敦化 珲春 龙井 和龙
    尚志 五常 讷河 虎林 密山 铁力 同江 富锦 绥芬河 海林 宁安 穆棱 北安 五大连池 安达 肇东 海伦 巢湖 无为 桐城 天长 明光 界首 潜山 宁国 广德 乐平 瑞昌 共青城 庐山 贵溪 瑞金 龙南 井冈山 丰城 樟树 高安 德兴
    满洲里 扎兰屯 牙克石 根河 额尔古纳 霍林郭勒 丰镇 乌兰浩特 二连浩特 锡林浩特 琼海 文昌 万宁 东方 五指山 北流 桂平 岑溪 东兴 凭祥 靖西 平果 荔浦 合山 横州
    """;
    public static readonly string hkPlace = """
    中環 上環 西環 金鐘 灣仔 銅鑼灣 天后 炮台山 北角 鰂魚涌 太古 西灣河 筲箕灣 柴灣 小西灣 杏花邨 跑馬地 大坑 半山 薄扶林 香港仔 鴨脷洲 黃竹坑 赤柱 堅尼地城 西營盤 石塘咀 數碼港 田灣 華富
    尖沙咀 佐敦 油麻地 旺角 太子 大角咀 深水埗 長沙灣 荔枝角 美孚 石硤尾 九龍塘 九龍城 九龍灣 土瓜灣 紅磡 何文田 黃大仙 鑽石山 慈雲山 樂富 新蒲崗 牛池灣 彩虹 觀塘 牛頭角 藍田 油塘 秀茂坪 啟德
    荃灣 葵涌 葵芳 青衣 屯門 元朗 天水圍 沙田 大圍 火炭 馬鞍山 大埔 粉嶺 上水 將軍澳 西貢 坑口 調景嶺 東涌 大嶼山 長洲 洪水橋 錦上路 深井 流浮山 石門
    中环 上环 金钟 湾仔 铜锣湾 鲗鱼涌 柴湾 观塘 荃湾 屯门 将军澳 红磡 黄大仙 长沙湾 九龙湾 九龙塘 东涌 粉岭 天水围
    """;
    public static readonly string jpBig = """
    札幌 仙台 さいたま 千葉 横浜 川崎 相模原 新潟 静岡 浜松 名古屋 京都 大阪 堺 神戸 岡山 広島 北九州 福岡 熊本
    """;
    public static readonly string jpWard = """
    千代田 中央 港 新宿 文京 台東 墨田 江東 品川 目黒 大田 世田谷 渋谷 中野 杉並 豊島 北 荒川 板橋 練馬 足立 葛飾 江戸川
    """;
    public static readonly string jpSurname = """
    佐藤 鈴木 高橋 田中 伊藤 渡辺 渡邊 渡邉 山本 中村 小林 加藤 吉田 山田 佐々木 山口 松本 井上 木村 斎藤 斉藤 齋藤 齊藤 清水 山崎 山﨑 森 池田 橋本 阿部 石川 山下
    中島 石井 小川 前田 岡田 長谷川 藤田 後藤 近藤 村上 遠藤 青木 坂本 福田 太田 西村 藤井 岡本 藤原 金子 三浦 中野 中川 原田 松田 竹内 小野 田村 中山 和田 石田 森田
    上田 原 内田 柴田 酒井 宮崎 横山 高木 安藤 宮本 大野 小島 谷口 工藤 今井 高田 増田 丸山 杉山 村田 大塚 新井 藤本 小山 平野 河野 上野 野口 武田 松井 千葉 菅原 岩崎
    久保 木下 佐野 野村 松尾 市川 菊地 菊池 杉本 古川 大西 島田 水野 桜井 高野 渡部 吉川 山内 西田 飯田 西川 小松 北村 安田 五十嵐 川口 平田 関 中田 久保田 服部 東
    岩田 土屋 川崎 福島 本田 辻 樋口 秋山 田口 永井 山中 中西 吉村 川上 石原 大橋 松岡 馬場 浜田 森本 星野 矢野 浅野 松下 大久保 吉岡 小池 野田 荒木 大谷 松浦 熊谷
    黒田 尾崎 永田 川村 望月 荒井 堀 西山 広瀬 栗原 早川 松村 菅野 福井 岡崎 内藤 広田 白石 西野 桑原 小泉 片山 堀内 相沢 結城 藤沢 沢田 三宅 成田 柳田 白井 河合 小西
    青山 児玉 須藤 北川 黒川 荻野 栗田 高山 宮田 奥村 川島 水谷 笠原 遠山 橘 桐生 一ノ瀬 天野 大島 植田 神田 本間 森下 萩原 関口 坂口 篠原 川端 上原 比嘉 金城 島袋
    大城 宮城
    """;
    public static readonly string westGiven = """
    James John Robert Michael William David Richard Joseph Thomas Charles Christopher Daniel Matthew
    Anthony Mark Donald Steven Paul Andrew Joshua Kenneth Kevin Brian George Edward Ronald Timothy
    Jason Jeffrey Ryan Jacob Gary Nicholas Eric Jonathan Stephen Larry Justin Scott Brandon Benjamin
    Samuel Frank Gregory Alexander Patrick Jack Dennis Jerry Tyler Aaron Henry Adam Peter Nathan
    Oliver Harry Noah Liam Ethan Lucas Leo Max Sam Tom Ben Alex Chris Dan Mike Matt Nick Steve Tony
    Mary Patricia Jennifer Linda Elizabeth Barbara Susan Jessica Sarah Karen Lisa Nancy Betty
    Margaret Sandra Ashley Kimberly Emily Donna Michelle Carol Amanda Melissa Deborah Stephanie
    Rebecca Laura Sharon Cynthia Kathleen Amy Angela Anna Emma Olivia Sophia Isabella Mia Charlotte
    Amelia Grace Chloe Zoe Lily Hannah Julia Kate Alice Jane Helen Rachel Maria Ana Laura Sophie
    Marie Pierre Jean Camille Claire Lukas Felix Jonas Katharina Hans Klaus Peter Giulia Marco Luca
    Carlos Juan José Miguel Javier Carmen Lucía
    """;
    public static readonly string jpKen = """
    青森 岩手 宮城 秋田 山形 福島 茨城 栃木 群馬 埼玉 千葉 神奈川 新潟 富山 石川 福井 山梨 長野 岐阜 静岡 愛知 三重 滋賀 兵庫 奈良 和歌山 鳥取 島根 岡山 広島 山口 徳島
    香川 愛媛 高知 福岡 佐賀 長崎 熊本 大分 宮崎 鹿児島 沖縄
    """;
    public static readonly Dictionary<string, string> cnDistrict = new()
    {
      ["北京"] = "东城 西城 朝阳 海淀 丰台 石景山 通州 顺义 昌平 大兴 房山 门头沟 怀柔 平谷 密云 延庆 亦庄", ["上海"] = "浦东 黄浦 徐汇 长宁 静安 普陀 虹口 杨浦 闵行 宝山 嘉定 金山 松江 青浦 奉贤 崇明",
      ["天津"] = "和平 河东 河西 南开 河北 红桥 东丽 西青 津南 北辰 武清 宝坻 滨海 宁河 静海 蓟州", ["重庆"] = "渝中 江北 南岸 九龙坡 沙坪坝 大渡口 渝北 巴南 北碚 万州 涪陵 永川 江津 合川 长寿 璧山 铜梁 大足 荣昌 綦江",
      ["广州"] = "天河 越秀 海珠 荔湾 白云 黄埔 番禺 花都 南沙 增城 从化", ["深圳"] = "南山 福田 罗湖 宝安 龙岗 龙华 盐田 坪山 光明", ["杭州"] = "西湖 上城 拱墅 滨江 萧山 余杭 临平 钱塘 富阳 临安 下城 江干",
      ["南京"] = "玄武 秦淮 建邺 鼓楼 浦口 栖霞 雨花台 江宁 六合 溧水 高淳", ["苏州"] = "姑苏 吴中 相城 虎丘 吴江 昆山 常熟 张家港 太仓", ["成都"] = "锦江 青羊 金牛 武侯 成华 龙泉驿 青白江 新都 温江 双流 郫都 新津",
      ["武汉"] = "江岸 江汉 硚口 汉阳 武昌 青山 洪山 东西湖 汉南 蔡甸 江夏 黄陂 新洲", ["西安"] = "新城 碑林 莲湖 灞桥 未央 雁塔 阎良 临潼 长安 高陵 鄠邑", ["长沙"] = "芙蓉 天心 岳麓 开福 雨花 望城",
      ["郑州"] = "中原 二七 管城 金水 惠济 郑东新区",
      ["青岛"] = "市南 市北 黄岛 崂山 李沧 城阳 即墨", ["济南"] = "历下 市中 槐荫 天桥 历城 长清 章丘", ["沈阳"] = "和平 沈河 大东 皇姑 铁西 苏家屯 浑南 沈北", ["大连"] = "中山 西岗 沙河口 甘井子 旅顺口 金州",
      ["厦门"] = "思明 海沧 湖里 集美 同安 翔安",
      ["福州"] = "鼓楼 台江 仓山 马尾 晋安 长乐", ["宁波"] = "海曙 江北 北仑 镇海 鄞州 奉化", ["佛山"] = "禅城 南海 顺德 三水 高明", ["无锡"] = "梁溪 锡山 惠山 滨湖 新吴 江阴 宜兴", ["合肥"] = "瑶海 庐阳 蜀山 包河",
      ["昆明"] = "五华 盘龙 官渡 西山 呈贡",
      ["南宁"] = "兴宁 青秀 江南 西乡塘 良庆 邕宁", ["哈尔滨"] = "道里 南岗 道外 平房 松北 香坊 呼兰 阿城", ["长春"] = "南关 宽城 朝阳 二道 绿园 双阳", ["石家庄"] = "长安 桥西 新华 裕华",
      ["贵阳"] = "南明 云岩 花溪 乌当 白云 观山湖",
      ["南昌"] = "东湖 西湖 青云谱 青山湖 新建 红谷滩", ["太原"] = "小店 迎泽 杏花岭 尖草坪 万柏林 晋源", ["珠海"] = "香洲 斗门 金湾", ["海口"] = "秀英 龙华 琼山 美兰", ["兰州"] = "城关 七里河 西固 安宁 红古",
      ["宜宾"] = "翠屏 南溪 叙州",
      ["乌鲁木齐"] = "天山 沙依巴克 新市 水磨沟 头屯河 米东", ["金华"] = "义乌 东阳 永康 婺城 金东", ["泉州"] = "晋江 石狮 鲤城 丰泽 洛江", ["温州"] = "鹿城 龙湾 瓯海 瑞安 乐清", ["嘉兴"] = "南湖 秀洲 海宁 桐乡 平湖",
      ["绍兴"] = "越城 柯桥 上虞 诸暨 嵊州", ["常州"] = "天宁 钟楼 新北 武进 金坛 溧阳", ["惠州"] = "惠城 惠阳", ["徐州"] = "云龙 鼓楼 泉山 铜山 贾汪", ["烟台"] = "芝罘 福山 牟平 莱山 蓬莱",
    };
    public static readonly string zhSurname =
    "赵趙钱錢孙孫李周吴吳郑鄭王冯馮陈陳褚卫衛蒋蔣沈韩韓杨楊朱秦尤许許何吕呂施张張孔曹严嚴华華金魏陶姜戚谢謝邹鄒喻柏窦竇章云雲苏蘇潘葛奚范彭郎鲁魯韦韋昌马馬苗凤鳳花方俞任袁柳鲍鮑史唐费費廉岑薛雷贺賀倪汤湯滕殷罗羅毕畢郝邬鄔安常乐樂于时時傅皮卞齐齊康伍余元卜顾顧孟平黄黃和穆萧蕭肖尹姚邵湛汪祁毛禹狄米贝貝明臧计計伏成戴谈談宋茅庞龐熊纪紀舒屈项項祝董梁杜阮蓝藍闵閔席季麻强強贾賈路娄婁危江童颜顏郭梅盛林刁钟鍾鐘徐邱骆駱高夏蔡田樊胡凌霍虞万萬支柯管卢盧莫经經房裘缪繆干解应應宗丁宣邓鄧郁单單杭洪包诸諸左石崔吉钮鈕龚龔程嵇邢裴陆陸荣榮翁荀羊惠甄曲封芮储儲靳段焦巴牧隗山谷车車侯宓蓬全班仰秋仲伊宫宮宁甯寧仇栾欒甘厉厲祖武符刘劉景詹束龙龍叶葉幸司韶黎蓟薄印宿白怀懷蒲邰从從鄂索咸籍赖賴卓蔺藺屠蒙池乔喬阴鬱胥苍蒼双雙闻聞党黨翟谭譚贡貢劳勞姬申扶堵冉宰郦桑桂濮牛寿壽通边邊扈燕冀郏浦尚农農温溫别庄莊晏柴瞿阎閻充慕连連茹习習宦艾鱼魚容向古易慎戈廖庾终終暨居衡步都耿满滿弘匡国國文寇广廣禄东東欧歐沃利蔚越隆师師巩鞏聂聶晁勾敖融冷辛阚闞那简簡饶饒曾沙养養须須丰豐巢关關相查后荆荊红紅游竺权權盖蓋益桓公帅帥缑亢况況佘商牟佟仝苟晋晉楚闫法汝涂塗钦欽归歸海岳佴苑尧代覃祖豆谌隋冼麦麥练練禤植官区佀楼樓揭郜原邝鄺原占初由库肇信展战戰逯";
    public static readonly string notName = """
    公司 本人 谢谢 多谢 感谢 谢啦 謝謝 备注 方便 安排 包裹 包邮 金额 平时 白天 常用 常温 高级 高铁 高新 高兴 单号 时间 时候 温馨 温度 严禁 严重 于是 应该 应付 明天
    明早 明晚 晚上 周一 周二 周三 周四 周五 周六 周日 周末 周边 麻烦 麻烦您 麻烦你 路上 路口 路边 路过 钟点 元旦 车库 车位 车牌 车上 门口 门卫 门店 门市 国庆 水果 水电
    房间 房东 花园 任何 万一 万分 万科 万达 万象 华为 华润 成功 成人 强烈 易碎 宫殿 文件 文档 文具 文化 余额 计划 计算 项目 祝您 祝好 石头 雷电 龙湖 毛巾 全天 全国
    全部 全新 司机 相关 后面 后门 管理 管家 管理员 查收 查询 盛世 家里 家人 寿司 牛肉 牛奶 冷藏 冷冻 干净 空调 康复 简单 东门 南门 西门 北门 向北 向南 向东 向西 向前
    左右 左转 左边 右边 通知 通过 通常 连接 曾经 安全 安静 安装 平安 幸福 满意 喜欢 常见 和平 和气 白色 黄色 黑色 蓝色 红色 金色 双击 双方 双层 解释 解决 关于 关闭
    关系 关注 习惯 国内 国际 国产 向导 公寓 公园 公里 别忘 别墅 商品 商场 商务 商店 家具 家电 都行 都可以 都可 那里 那边 权限 利用 应用 步行 居民 满减 满了 丰巢 终于
    终点 农村 尚未 充电 充值 充值卡 慕名 连锁 能量 容易 容量 古代 沙发 须知 相信 相当 游戏 海外 海运 岳父 代收 代签 由于 初步 信息 信封 信用 战略 部长 主任 经理 总监
    店长 老师 师傅 秘书 会计 助理 主管 顾客 顾问 金牌 金卡 解放 乐意 于此 时尚 于您 查看 查一下 高峰 高度 高速 高层 池塘 米饭 米线 米粉 温水 冰糖 江边 江南 江北 河边
    单元 单位 路人 路线 万能 万用 从前 东西 国家 那天 那年 连续 简介 简历 易拉 全程 全家 全款 双人 双号 单人 单价 单身 水费 电费 房租 房费 时长 时段 方向 方案 方式
    方法 方形 应聘 应急 应届 陶瓷 金属 白酒 红酒 黄酒 红包 毛衣 花费 花瓶 花店 鱼缸 鱼片 牛排 羊肉 马上 马路 马桶 管道 云南 安徽 江苏 江西 河南 海南 贵州 广东 广西
    成都 常州 宁波 温州 金华 安庆 吉安 吉林 宁夏 连云港 高雄 宜蘭 花蓮 金門 連江 雲林 高鐵 週末 單號 時間 門市 門口 管理室 國際 東門 東西 蘇州 온라인 고객님 안녕 배송지
    연락처 부재시 정문앞 이거는 주소는 오늘은 우리집 문앞에 경비실 전화는 나머지 여기로 여기야 조심히 주세요 감사합 고맙습 이름은 배송중 하세요 주문자 구매자 현관문 공동현
    기사님 오후에 오전에 주말에 서울시 부산시 제주시 원하는 어디서 이번주 다음주 지난주 하나요 문의사 한국어 전체를 도착시 강아지 고양이 연락주 유의사 정말로 지금은
    """;
  }
}

public static partial class Know
{
  private static class Gaz
  {
    public static string alt(string s) =>
      string.Join("|", s.Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries).OrderByDescending(x => x.Cnt()));
    public static readonly string cnProv =
      "(?:内蒙古自治区|广西壮族自治区|宁夏回族自治区|新疆维吾尔自治区|西藏自治区|(?:河北|山西|辽宁|吉林|黑龙江|江苏|浙江|安徽|福建|江西|山东|河南|湖北|湖南|广东|海南|四川|贵州|云南|陕西|甘肃|青海)省?|内蒙古|广西|宁夏|新疆|西藏)";
    public static readonly string cnMuni = "(?:北京|上海|天津|重庆)市?";
    public static readonly string cnCity = alt(Words.cnCity);
    public static readonly string cnCounty = alt(Words.cnCounty);
    public static readonly Dictionary<string, string> cnDistAll = Words.cnDistrict.ToDictionary(kv => kv.Key, kv => alt(kv.Value));
    public static readonly string cnDistName = alt(string.Join(" ", Words.cnDistrict.Values));
    public static readonly string twCounty =
      "(?:(?:[台臺][北中南]|新北|桃[園园]|高雄|基隆)市|(?:新竹|嘉[義义])[市縣县]|(?:苗栗|彰化|南投|[雲云][林]|屏[東东]|宜[蘭兰]|花[蓮莲]|[台臺][東东]|澎湖|金[門门]|[連连]江)[縣县])";
    public static readonly string twBare = "(?:[台臺][北中南]|新北|桃[園园]|高雄|基隆|新竹|嘉[義义]|苗栗|彰化|南投|雲林|屏[東东]|宜[蘭兰]|花[蓮莲]|[台臺][東东]|澎湖)";
    public static readonly string hkArea = "(?:香港(?:島|岛)?|九[龍龙]|新界|港[島岛]|澳[門门])";
    public static readonly string hkPlace = alt(Words.hkPlace);
    public static readonly string jpPref = "(?:東京都|北海道|京都府|大阪府|(?:" + alt(Words.jpKen) + ")県)";
    public static readonly string jpBig = alt(Words.jpBig);
    public static readonly string jpWard = alt(Words.jpWard);
    public static readonly string jpSur = alt(Words.jpSurname);
    public static readonly string krProv =
      "(?:서울(?:특별시|시)?|(?:부산|대구|인천|광주|대전|울산)(?:광역시|시)?|세종(?:특별자치시|시)?|제주(?:특별자치도|도)?|(?:경기|강원|충청북|충청남|전라북|전라남|경상북|경상남)도|강원특별자치도|전북특별자치도|경기|강원|충북|충남|전북|전남|경북|경남)";
    public static readonly string krSur = "(?:남궁|황보|제갈|선우|독고|사공|서문|[김이박최정강조윤장임한오서신권황안송류유전홍고문양손배백허남심노하곽성차주우구민진나지엄채원천방공현함변염여추도소석선설마길연위표명기반왕금옥육인맹제모탁국은편용])";
    public static readonly string zhDouble = "欧阳|歐陽|司马|司馬|上官|诸葛|諸葛|东方|東方|皇甫|尉迟|尉遲|令狐|慕容|司徒|夏侯|公孙|公孫|轩辕|軒轅|宇文|长孙|長孫|端木|百里|呼延|南宫|南宮|司空|澹台|东郭|独孤|獨孤|范姜|張簡";
    public static readonly string zhSingle = Words.zhSurname;
    public static readonly string given = alt(Words.westGiven);
    public const string usAbbr = "(?:A[LKZR]|C[AOT]|D[EC]|FL|GA|HI|I[DLNA]|K[SY]|LA|M[EDAINSOT]|N[EVHJMYCD]|O[HKR]|PA|PR|RI|S[CD]|T[NX]|UT|V[TA]|W[AVIY])";
    public const string usFull =
      "(?:Alabama|Alaska|Arizona|Arkansas|California|Colorado|Connecticut|Delaware|Florida|Georgia|Hawaii|Idaho|Illinois|Indiana|Iowa|Kansas|Kentucky|Louisiana|Maine|Maryland|Massachusetts|Michigan|Minnesota|Mississippi|Missouri|Montana|Nebraska|Nevada|New Hampshire|New Jersey|New Mexico|New York|North Carolina|North Dakota|Ohio|Oklahoma|Oregon|Pennsylvania|Rhode Island|South Carolina|South Dakota|Tennessee|Texas|Utah|Vermont|Virginia|Washington|West Virginia|Wisconsin|Wyoming)";
    public const string caProv =
      "(?:AB|BC|MB|NB|NL|NS|NT|NU|ON|PE|QC|SK|YT|Alberta|British Columbia|Manitoba|New Brunswick|Nova Scotia|Ontario|Qu[ée]bec|Saskatchewan|Newfoundland)";
    public const string gbCity =
      "(?:London|Manchester|Birmingham|Leeds|Liverpool|Sheffield|Bristol|Glasgow|Edinburgh|Cardiff|Belfast|Newcastle(?: upon Tyne)?|Nottingham|Leicester|Coventry|Bradford|Hull|Plymouth|Southampton|Portsmouth|Brighton|Hove|Reading|Derby|Oxford|Cambridge|York|Bath|Norwich|Exeter|Aberdeen|Dundee|Swansea|Milton Keynes|Wolverhampton|Sunderland|Cheltenham|Gloucester|Lincoln|Chester|Durham|Lancaster|Preston|Bolton|Stockport|Croydon|Luton|Ipswich|Winchester|Canterbury|Inverness|Stirling|Perth)";
    public const string gbCounty =
      "(?:(?:Greater|West|East|North|South|County) [A-Z][a-z]+|[A-Z][a-z]+shire|Kent|Surrey|Essex|Devon|Cornwall|Norfolk|Suffolk|Dorset|Somerset|Cumbria|Merseyside|Middlesex|Rutland|Bucks|Herts|Berks|Oxon|Wilts|Hants|Northants|Notts|Lancs|Leics|Cambs|Beds|Glos|Staffs|Lincs|Worcs|Yorks|Middx)";
    public const string street =
      "(?:street|st|avenue|ave|av|road|rd|boulevard|blvd|drive|dr|lane|ln|way|court|ct|place|pl|highway|hwy|parkway|pkwy|square|sq|terrace|ter|broadway|crescent|cres|close|circle|cir|trail|trl|esplanade|parade|pde|gardens|grove|mews|row|walk|hill|quay|alley|plaza|loop|pike|rue|chemin|route)";
    public const string unit =
      "(?:flat|unit|apartment|apt|app|suite|ste|room|rm|level|lvl|shop|office|floor|fl|building|bldg|blk|block|tower|phase|wing|penthouse|studio|lot|bureau|appt|appartement|porte)";
  }

}

public static partial class Know
{
  private sealed partial class Reader
  {
    public const string HIT = "\u0001", CUT = "\u0002", SEP = "\u0003";
    public const string B = @"[\s\x01-\x03,，、。;；:：|/()（）【】\[\]!！?？~～]";
    public const string G = GC;
    public const string west = @"(?:\p{Lu}[\p{Ll}'’]+(?:[\p{Lu}][\p{Ll}]+)?(?:-\p{L}[\p{Ll}]+)?|\p{Lu}['’]\p{Lu}[\p{Ll}]+)";
    public const string westName =
      @"(?:(?:" + west + @"|\p{Lu}\.(?: ?\p{Lu}\.)*)(?: \p{Lu}\.?)?(?: (?:van|der|de|von|da|del|la|bin|al|den|di|dos|le|ten|zu))*(?: " + west + @"){1,3}(?:,? (?:Jr|Sr)\.?| I{2,3}\b)?)";
    public const string badTail = @"(?:[组組屯寨部处科室店路街巷弄号號楼樓层層栋区區县縣市省镇鎮乡鄉村厦廈柜櫃司]|小区|小區|花园|公寓|广场|工程师|工程師|经理|經理)$";
    public const string TITLE =
      @"^(?:(?:Mr|Mrs|Ms|Miss|Dr|Prof|Professor|M|Mme|Mlle|Monsieur|Madame|Mademoiselle|Herrn?|Frau|Fam|Sra?|Señora?|Sig|Capt|Rev|Sir|Lady)\.? )+";
    public const string westBad =
      @"\b(?:dept|receiving|accounts|customer|service|returns|warehouse|reception|street|st|avenue|ave|road|rd|lane|drive|house|cottage|floor|suite|unit|building|court|bakery|city|the|best|kind|warm|regards|thanks|thank|cheers|sincerely|dear|senior|junior|head|chief|lead|manager|director|engineer|designer|product|sales|marketing|office|officer|assistant|president|editor|editorial|team|support|ship|deliver|delivery|order|invoice|amount|date|card|united|kingdom|states|canada|australia|germany|deutschland|france|japan|korea|china|singapore|hong kong|kowloon|new|north|south|east|station|airport|monday|tuesday|wednesday|thursday|friday|saturday|sunday|january|february|march|july|september|october|november|december|inc|llc|ltd|gmbh|group|university|college|school|hospital|department|please|leave|front|desk|ring|buzzer|tel|phone|mobile|email|address|to|from|mit|freundlichen|grüßen|cordialement|studios?|labs?|shop|store|google|apple|claude|github|main|check|your|our|my|hello|hey|order|parcel|customs|authority)\b";
    public const string DOING = "(?:开会|開會|见面|見面|集合|碰头|碰面|吃饭|吃飯|聚餐|面试|面試|报到|報到|签到|培训|等你|等我|见$)";
    public const string NOTPLACE = "(?![东西南北中]?[一二三四五六七八九十]?(?:路|街|大道|道(?![里外])|巷|弄|桥|站|城(?!区)|机场|大厦|大学|银行|分行|公园|广场|宾馆|饭店|酒店))";
    public const string dist =
      @"(?:(?:工业园区|[市新][中南北辖]?区|[路道镇乡]?[" + HC + @"-[路街道巷弄号村镇乡区县市的了在到是和与，、]]{1,14}?(?:经济技术开发区|高新技术产业开发区|开发区|自治县|自治旗|林区|新区|特区|矿区|工业园区))|市[中南北]区|新市区|[" + HC + @"-[的了在到是]][" + HC + @"-[路街道巷弄号村镇乡区县市的了在到是和与，、]]{0,5}(?:(?<![小社园校厂库景])区|县|市(?![场区政民])|(?<=[左右中前后特克喇沁翁牛敖汉鲁科尔])旗|左旗|右旗))";
    public const string zhMark =
      @"[0-9]|^[A-Za-z]$|(?:路|街|道|巷|弄|里|胡同|村|镇|鎮|乡|鄉|鄰|庄|莊|屯|组|組|号|號|楼|樓|栋|棟|幢|座|室|层|層|单元|單元|门|門|户|院|园|園|苑|邨|城|厦|廈|场|場|店|仓库|库|柜|櫃|站|区|區|期|中心|公寓|花园|驿站|段|国际|家园|嘉园|名都|府|湾|山庄|别墅|宿舍|学校|大学|大學|学院|學院|中学|中學|小学|小學|医院|醫院|研究所|研究院|酒店|宾馆|饭店|超市|商城|市场|市場|食堂|图书馆|实验室|档|铺|舖|大道|广场|前台|对面|旁|口|内|交叉口|街道|办事处|丰巢|地下|[门梯户手][左右]|[路街口院侧][东西南北]|[东西南北](?:侧|面|边|头))$";
    public const string jpMark =
      @"[0-9]|(?:ビル|ビルディング|マンション|ハイツ|コーポ|荘|館|会館|タワー|レジデンス|アパート|メゾン|ハウス|パレス|寮|旅館|ホテル|民宿|階|号室|号|番|番地|棟|プラザ|センター|ヒルズ|コート|ガーデン|部屋|大学|病院|学校|工場|本社|支店|役所|町|丁目|上ル|下ル|入ル)|^(?:ペンション|メゾン|ハイツ|コーポ|パーク|ホテル|グラン|ロイヤル)";
    public const string krMark =
      @"[0-9]+(?:층|동|호|번지|호실|번길|F|관|차|단지|[-,0-9])*$|^[A-Za-z지하]{1,2}[0-9]*(?:동|호|층)?$|(?:빌딩|타워|아파트|빌라|오피스텔|상가|센터|프라자|플라자|맨션|하우스|로|길|동|리|읍|면|층|호|관|단지|마을|캐슬|파크|시티|스퀘어|병원|학교|대학교|대학|시청|구청|역|상가|몰|자이|래미안|푸르지오|힐스테이트|아이파크|더샵)$";
    public const string isHouse =
      @"^(?:The|Old|Résidence|Residence|Résid\.|Bâtiment|Bât\.|Immeuble|Domaine|Villa) [\p{L} '’-]+$|\b(?:House|Cottage|Court|Lodge|Farm|Barn|Mill|Building|Towers?|Hall|Villa|Mansions?|Centre|Center|Plaza|Estate|Works|Rectory|Vicarage|Apartments|Chambers|Wharf|College|University|Hospital|School|Abbey|Priory|Manor|Grange)$";
    public const string door =
      @"(?<=^|\s)(?:(?:" + Gaz.unit + @")\b\.? ?#?[0-9a-z]{1,5}\b|p\.? ?o\.? ?box|(?:lg|ug|[gblmu])/f\b|(?:rr|hc) ?[0-9]+,? box|(?:highway|hwy|county road|route|rte) ?[0-9]+\b|[nsew][0-9]{3,}[nsew]?[0-9]*\b|[0-9]+(?:st|nd|rd|th) (?:floor|fl)\b|ground floor|[0-9]+[a-z]?(?:[-/][0-9a-z]+)*\b|[0-9]+-[0-9]+)";

    public static readonly string zhName = "(?:(?:" + Gaz.zhDouble + ")" + H + "{1,2}|[" + Gaz.zhSingle + "]" + H + "{1,2})";
    public static readonly string jaName = "(?:(?:" + Gaz.jpSur + ")" + " ?[" + HC + KC + "]{1,4})";
    public static readonly string koName = "(?:" + Gaz.krSur + "[가-힣]{2}|(?:남궁|황보|제갈|선우|독고)[가-힣]{1,2})";
    public static readonly HashSet<string> NOTNAME = new(Words.notName.Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static readonly (string, string)[] LABELS =
    {
      ("", @"寄件人|发件人|寄件|開戶行|开户行(?:及账号)?|開戶銀行|备注|備註|備考|メモ|비고|메모|배송 ?메모|note|notes|remarks?|职位|職稱|部门|部門|部署|国家|國家|国|country|land|pays|统一编号|統編|税号|传真|傳真|fax|應付金額|金额|金額|日期|入住日期|email|e-?mail|邮箱|電郵|信箱|メール(?:アドレス)?|이메일|网址|網址|微信|QQ|line|身份证号?|卡号|账号|帳號"),
      ("姓", @"(?:お名前|ご?氏名|名前)\s*[(（]\s*姓\s*[)）]|姓\s*[(（](?:漢字|全角)[)）]"),
      ("名", @"(?:お名前|ご?氏名|名前)\s*[(（]\s*名\s*[)）]|名\s*[(（](?:漢字|全角)[)）]"),
      ("姓名", @"收件人姓名|收貨人姓名|收货人姓名|收件人?|收[货貨]人?|收款户名|户名|戶名|客户姓名|姓名|联系人|聯絡人|聯繫人|联络人|取件人|买家|買家|お名前|ご?氏名|名前|お届け先名|ご?担当者?|宛名|受取人|받는 ?분|받는 ?사람|받는이|수령인|수취인|이름|성명|성함|담당자|full name|recipient|name|z\.? ?hd\.?(?: von)?|attn|attention|contact(?: name| person)?|customer|empfänger(?:in)?|destinataire|nombre|destinatario|nom"),
      ("手机号", @"(?:收件人|收货人)?(?:联系)?(?:电话|手机)(?:号码?)?|联系方式|聯絡電話|(?:連絡)?電話(?:番号|號碼)?|手機(?:號碼)?|お電話(?:番号)?|携帯(?:電話)?(?:番号)?|总机|總機|座机|연락처|전화(?: ?번호)?|휴대폰(?: ?번호)?|핸드폰|번호|telephone|telefon|telefono|teléfono|téléphone|tel|tél|phone(?: number)?|mobile|cell|handy|hp|ph|[TMPOCE]"),
      ("详细地址", @"address line ?1|address ?1|street address"),
      ("补", @"address line ?2|address ?2"),
      ("门牌", @"house (?:name|number|no\.?)(?: ?(?:/|or|&) ?(?:name|number|no\.?))?|hausnummer|building name"),
      ("姓,名", @"last(?: ?name)?, ?first(?: ?name)?|surname, ?(?:first|given) ?names?"),
      ("地址", @"(?:收[货貨件]|寄[送件]?|联系|公司|家庭|邮寄|配送|宅配)?地址(?:[、/]?电话)?|宅配|寄[送到]|送到|ご?住所|お届け先(?:住所)?|送付先|주소|배송지|받는 ?곳|address|add|addr|anschrift|adresse|dirección|direccion|ship(?:ping)?(?: to| address)?|deliver(?: to)?|delivery address|send to|to"),
      ("省市区", @"所在地区|所在地區|省市区|地区|地區|所在地"),
      ("详细地址", @"(?:详细|詳細|街道)地址|详址|門牌|番地|建物名|상세 ?주소|street|stra(?:ß|ss)e(?:(?: und|,| &| ?/)? ?(?:haus)?(?:nummer|nr\.?))?|rue"),
      ("补", @"apt|suite|建物名・部屋番号|マンション名"),
      ("省", @"省份?|省/直辖市|縣市|都道府県|시/?도|state|province|bundesland"),
      ("市", @"城市|市|市区町村|시/?군/?구|city|town|suburb|ort|stadt|ville|ciudad"),
      ("区", @"区/?县?|区县|鄉鎮市區|district"),
      ("郡", @"county|comté"),
      ("邮编市", @"PLZ ?[/,] ?(?:Ort|Stadt|Wohnort)|code postal et ville"),
      ("邮编", @"邮编|邮政编码|郵遞區號|郵便番号|우편 ?번호|zip(?: ?code)?|post ?code|postal(?: code)?|plz|code postal"),
      ("公司", @"公司(?:名称?|名稱)?|单位(?:名称)?|單位|抬头|抬頭|发票抬头|名称|名稱|学校|会社名|勤務先|貴社名|회사(?:명)?|상호|company(?: name)?|organi[sz]ation|firma|société|entreprise|empresa"),
      ("假名", @"(?:お名前|ご?氏名) ?[(（]?(?:カナ|フリガナ|ふりがな)[)）]?|フリガナ|ふりがな|カナ|よみ"),
      ("セイ", "セイ|せい"),
      ("メイ", "メイ|めい"),
      ("姓", @"姓|성|last ?name|family ?name|surname|nachname|apellidos?"),
      ("名", @"名|first ?name|given ?names?|forenames?|vornamen?|prénoms?"),
    };
    private static readonly string LABEL = string.Join("|", LABELS.Select(l => "(" + l.Item2 + ")"));

    public Dictionary<string, string> o = new();
    private string s;
    public bool full;
    private readonly List<(string T, int S)> names = new();
    private Dictionary<string, string> named = new();
    private bool asian, jp;

    public Reader(string t) { s = Wash(t); }

    private static string Wash(string t)
    {
      var u = new StringBuilder(t.Length);
      for (int i = 0; i < t.Length; i++)
      {
        int c = t[i];
        string raw = t[i].ToString();
        if (char.IsHighSurrogate(t[i]) && i + 1 < t.Length && char.IsLowSurrogate(t[i + 1]))
        {
          c = char.ConvertToUtf32(t[i], t[i + 1]);
          raw = t.Substring(i, 2);
          i++;
        }
        if ((c >= 0xFF10 && c <= 0xFF19) || (c >= 0xFF21 && c <= 0xFF3A) || (c >= 0xFF41 && c <= 0xFF5A) || c == 0xFF03 || c == 0xFF04 || c == 0xFF0B
            || c == 0xFF0D || c == 0xFF0E || c == 0xFF0F || c == 0xFF20) u.Append((char)(c - 0xFEE0));
        else if (c == 0x3000 || c == 0xA0 || (c >= 0x2002 && c <= 0x200A)) u.Append(' ');
        else if (c == 0x2010 || c == 0x2011 || c == 0x2012 || c == 0x2212) u.Append('-');
        else if (c <= 0x08 || (c >= 0x0B && c <= 0x0C) || (c >= 0x0E && c <= 0x1F) || c == 0x7F) continue;
        else if ((c >= 0x200B && c <= 0x200F) || (c >= 0xFE00 && c <= 0xFE0F) || c == 0x2060 || c == 0xFEFF || c == 0x0D) continue;
        else if (c == 0xFFE5) u.Append('¥');
        else if (c == 0x3231) u.Append("(株)");
        else if (c == 0x321C) u.Append("(주)");
        else if ((c >= 0x2500 && c <= 0x25FF) || (c >= 0x2600 && c <= 0x27BF) || (c >= 0x1F000 && c <= 0x1FAFF) || (c >= 0x2B00 && c <= 0x2BFF) || c == 0x20E3 || c == 0x2022)
          u.Append('\u0003');
        else u.Append(raw);
      }
      var x = u.ToString();
      if (x.Has("[\uFF61-\uFF9F]"))
      {
        try { x = x.Normalize(NormalizationForm.FormKC); } catch (ArgumentException) { }
      }
      x = x.Swap(@"^[ \t]*(" + H + ") (" + H + ") (" + H + @")[ \t]*$", "$1$2$3").Swap(" · ", ", ");
      if (!x.Contains(',') && !x.Contains('，') && Rx.Finds(x, " - ").Count > 2) x = x.Replace(" - ", ", ");
      x = x.Swap(@"(?<![0-9])([0-9]{1,4}(?: ?(?:bis|ter))?), ?(?=(?:rue|avenue|boulevard|place|chemin|all[ée]e|impasse|quai|cours|route|square)\b)", "$1 ", true);
      return Unwrap(x);
    }

    private static string Unwrap(string x)
    {
      if (Rx.Finds(x, @"\n").Count <= 1) return x;
      var place = "(?:" + Gaz.cnProv + "|" + Gaz.cnMuni + "|(?:" + Gaz.cnCity + ")市|" + Gaz.twCounty + "|" + Gaz.jpPref + ")";
      bool spread = Rx.Finds(x, "(?<=" + H + @")\n(?=" + H + ")").Any(m =>
      {
        int a = Math.Max(0, m.Loc - 4);
        var left = x.Substring(a, m.Loc - a).Split('\n').Last();
        var right = x.Substring(m.End, Math.Min(4, x.Length - m.End)).Split('\n')[0];
        int ll = left.Length;
        return Rx.Finds(left + right, place).Any(q => q.Loc < ll && q.End > ll && !left.Has(place + "$"));
      });
      return spread ? x.Replace("\n", "") : x;
    }

    private void Fill(int loc, int len, string c)
    {
      if (loc < 0 || len <= 0) return;
      s = s.Substring(0, loc) + new string(c[0], len) + s.Substring(loc + len);
    }
    private void Fill(M m, string c) => Fill(m.Loc, m.Len, c);
    private string Before(int i, int n = 14)
    {
      int a = Math.Max(0, i - n);
      return s.Substring(a, i - a);
    }
    private string After(int i, int n = 14) => s.Substring(i, Math.Min(n, s.Length - i));
    private int Find(string str, int loc, int len) => s.IndexOf(str, loc, len, StringComparison.Ordinal);

    private bool Take(string k, string p, bool ci = true, int group = 0, string fill = HIT, Func<M, bool>? ok = null)
    {
      if (o.ContainsKey(k)) return false;
      var src = s;
      for (var mt = Rx.Re(p, ci).Match(src); mt.Success; mt = mt.NextMatch())
      {
        if (!mt.Groups[group].Success) continue;
        var m = Rx.Pack(mt);
        if (ok != null && !ok(m)) continue;
        o[k] = m.G[group]!.Trim(' ', '.');
        Fill(m, fill);
        return true;
      }
      return false;
    }

    public void Read()
    {
      asian = s.Has("[" + HC + KC + GC + "]");
      var whole = s.Trim();
      if (Single(whole)) return;
      bool code = whole.Has(@"\b(const|let|var|for|if|while|function|return|def|import|class|struct|func)\b[^\n]*[{}();=]") && whole.Has("[;{}]");
      Hard(code);
      if (code) return;
      Labels();
      Marked();
      Company(false);
      Address();
      Company(true);
      People(whole);
      Compose();
    }

    private bool Single(string one)
    {
      if (one.Contains('\n')) return false;
      var p = one.Grab("^(?:localhost|[a-z0-9.-]+):([0-9]{2,5})$", 1);
      if (p != null && !one.Has("^[0-9.]+:"))
      {
        o["端口"] = p;
        return true;
      }
      if (one.Has("^([A-Z]{2}|[0-9][A-Z]|[A-Z][0-9])[0-9]{3,4}$|^[GDCZTKYLS][0-9]{1,4}$"))
      {
        o["班次"] = one;
        return true;
      }
      if (one.Has("^[A-Za-z0-9][A-Za-z0-9-]{0,38}/[A-Za-z0-9_.-]+$") && one.Has("[A-Za-z]"))
      {
        o["仓库"] = one;
        return true;
      }
      if (one.Has("^[0-9]{6}$"))
      {
        o["邮编"] = one;
        o["验证码"] = one;
        return true;
      }
      if (one.Has("^[0-9]{2,8}$"))
      {
        if (one.Cnt() > 3) o["验证码"] = one;
        if (one.Cnt() == 5) o["邮编"] = one;
        if (int.TryParse(one, NumberStyles.None, CultureInfo.InvariantCulture, out int n) && one.Cnt() < 6 && n > 79 && n < 65536) o["端口"] = one;
        return true;
      }
      if (one.Has("^[a-z0-9]+([-./:][a-z0-9.]+)+$") && one.Has("[a-z]") && one.Cnt() < 60
          && !one.Has(@"\.(com|net|org|cn|io|cc|jp|kr|tw|hk|co|dev|app|ai|me)(\.[a-z]{2})?$"))
      {
        o["模型"] = one;
        return true;
      }
      if (one.Has("^(?=.*[0-9])[A-Z0-9]{10,22}$") && !one.Has("^(1[3-9][0-9]{9}|0[0-9]{9,10}|86[0-9]{11})$"))
      {
        o["单号"] = one;
        return true;
      }
      return false;
    }

    private void Hard(bool code)
    {
      foreach (var m in Rx.Finds(s,
        @"^[^\n]{1,16}[ \t]+(?:[0-9]{2,4}[-/.年][0-9]{1,2}[-/.月][0-9]{1,2}日? +)?(?:[上下]午 ?)?[0-9]{1,2}:[0-9]{2}(?::[0-9]{2})?[ \t]*$"))
        Fill(m, SEP);
      var um = Rx.Find(s,
        @"(?:https?://|www\.)[^\s\x01-\x03，。；、）)>""'」|]+|(?<![\w@.])(?:github|gitlab|gitee|bitbucket)\.(?:com|org)/[\w./-]+", true);
      if (um != null)
      {
        var u = um.All.Swap(@"[.,;:]+$", "");
        o["网址"] = u;
        Fill(um, HIT);
        var r = u.Grab(@"(?:github|gitlab|gitee|bitbucket)\.(?:com|org)/([\w.-]+/[\w.-]+)", true, 1);
        if (r != null) o["仓库"] = r.Swap(@"\.git$", "");
      }
      Take("邮箱", @"[A-Z0-9._%+-]+@[A-Z0-9-]+(?:\.[A-Z0-9-]+)*\.[A-Z]{2,}");
      Take("key", @"(?:api[_ -]?key|access[_ -]?token|token|secret(?:[_ -]?key)?|密钥|密鑰|金鑰|令牌)[""']?\s*[:：=]\s*[""']?([A-Za-z0-9_./+=-]{12,})", group: 1);
      Take("key", @"(?<![A-Za-z0-9])(?:sk|pk|rk|ghp|gho|github_pat|glpat|xox[abp]|hf|AIza|AKIA)[-_]?[A-Za-z0-9_-]{16,}", ci: false);
      Take("模型", @"(?:\bmodel(?:_name|_id)?|模型|モデル|모델)[""']?\s*[:：=]\s*[""']?([A-Za-z][A-Za-z0-9./:-]*[0-9][A-Za-z0-9./:-]*)", group: 1);
      Take("IP", @"(?<![0-9.])(?:[0-9]{1,3}\.){3}[0-9]{1,3}(?![0-9.])", ok: m =>
        m.All.Split('.', StringSplitOptions.RemoveEmptyEntries).All(x => int.Parse(x, CultureInfo.InvariantCulture) < 256)
        && !Before(m.Loc, 12).Has(@"(?:\bv|version|版本|バージョン|버전|build|固件|firmware|release)\s*[:：]?\s*$", true));
      if (o.ContainsKey("IP")) Take("端口", @"\x01:([0-9]{2,5})(?![0-9])", group: 1);
      Take("端口", @"\b(?:localhost|[a-z0-9-]+(?:\.[a-z0-9-]+)*\.(?:com|net|org|cn|io|cc|dev|local|lan|jp|kr|tw|hk)):([0-9]{2,5})(?![0-9])", group: 1);
      Take("端口", @"(?:--port[ =]|\bssh\b[^\n]* -p ?)([0-9]{2,5})(?![0-9])", group: 1);
      if (!o.ContainsKey("端口") && o.TryGetValue("网址", out var uu))
      {
        var pp = uu.Grab(@"^https?://[^/]+:([0-9]{2,5})", 1);
        if (pp != null) o["端口"] = pp;
      }
      Take("端口", @"(?:端口号?|連接埠|\bport|ポート(?:番号)?|포트(?: ?번호)?)\s*[:：=是]?\s*([0-9]{2,5})(?![0-9])", group: 1);
      if (code) return;
      Take("身份证", @"(?<![0-9A-Z])[1-9][0-9]{5}(?:19|20)[0-9]{9}[0-9X](?![0-9A-Z])", ok: m =>
        IdCard(m.All) || Before(m.Loc).Has("(身份证|证件)[^0-9]*$"));
      Take("身份证", @"(?:身[分份][證证](?:字號|號碼|号码?)?|統一證號)\s*[:：]?\s*([A-Z][0-9]{6,9}(?:\([0-9A]\))?)(?![0-9])", group: 1);
      foreach (var m in Rx.Finds(s,
        "(?:" + NOTBANK + @")[^0-9\n]{0,6}[0-9](?:[ -]?[0-9]){5,24}(?![0-9])|(?<![0-9])[0-9](?:[ -]?[0-9]){11,24}[ \t(（]{0,2}(?:" + NOTBANK + ")", true))
        Fill(m, SEP);
      Take("银行卡", @"(?:卡号|卡號|账号|賬號|帳號|銀行帳戶|银行账户|card (?:number|no\.?)|カード番号|카드 ?번호|계좌 ?번호)[^0-9\n]{0,8}([0-9](?:[ -]?[0-9]){11,18})(?![0-9])", group: 1);
      Take("银行卡", @"(?<![0-9A-Za-z-])[3-6][0-9]{3}(?:[ -]?[0-9]){11,15}(?![0-9-])", ok: m => Bank(m.All));
      const string orderHead =
        @"(?:[单單][号號]|(?:订单|訂單|运单|運單|包裹|物流|发票|發票)(?:编号|編號|号码|號碼|号|號)?|快件|注文番号|注文ID|受注番号|伝票番号|(?:お問い?合わ?せ|追跡|送り状)番号|운송장(?: ?번호)?|송장 ?번호|주문 ?번호|tracking(?: (?:number|no\.?|id))?|order(?: (?:number|no\.?|id))?|invoice(?: (?:number|no\.?))?|parcel|package|shipment|paketnummer|sendungsnummer|sendung|colissimo|colis|bestellnummer|n[°º] de (?:suivi|commande)|commande)";
      Take("单号", orderHead + @"\s*(?:[:：#]|是|为|為|は|は、|is)?\s*#?\s*((?=[A-Z0-9-]*[0-9]{4})[A-Z0-9](?:-?[A-Z0-9]){5,29})(?![A-Z0-9])", group: 1);
      Take("单号", @"(?<![A-Z0-9])(?:SF[0-9]{12,15}|(?:YT|JT|JD|ZT|STO|DPK|EMS|LP|CAINIAO)[A-Z0-9]{0,4}[0-9]{10,18}|1Z[0-9A-Z]{16}|[A-Z]{2}[0-9]{9}[A-Z]{2})(?![A-Z0-9])", ci: false);
      Take("验证码",
        @"(?:验证码|驗證碼|校验码|校驗碼|动态码|動態碼|认证码|認証(?:コード|番号)|確認コード|인증 ?번호|verification code|security code|passcode|\botp\b|(?:one-time|confirmation|login|sign-?in|access|auth(?:entication)?) (?:code|password))[^0-9\n]{0,8}(?<![0-9])([0-9]{4,8})(?![0-9])",
        group: 1);
      Take("单号", orderHead + @"\s*[:：#]?\s*([0-9]{4}(?: [0-9]{4}){2,6}(?: [0-9]{1,3})?)(?![0-9])", group: 1);
      Take("验证码", @"(?<!zip |postal |post |area |promo |country )\bcode(?: is|:) ?([0-9]{4,8})(?![0-9])", group: 1);
      Take("验证码", @"(?<![0-9])([0-9]{4,8})(?![0-9])[^0-9\n]{0,24}(?:验证码|驗證碼|verification code|security code|認証コード|인증 ?번호)", group: 1);
      var zm = Rx.Find(s,
        @"(?:邮政?编码?|郵政編碼|郵[遞递][區区][號号]|郵便番号|우편 ?번호|우 ?[:：]|\bzip(?: ?code)?|post ?code|postal(?: code)?|\bplz|code postal|c[oó]digo postal|\bcp|\bcap)\s*[:：]?\s*(?:〒 ?)?([0-9]{5}-[0-9]{4}|[0-9]{3}-?[0-9]{4}(?![0-9])|[0-9]{3,6}(?![0-9])|[A-Z]{1,2}[0-9][A-Z0-9]? ?[0-9][A-Z]{2}|[A-Z][0-9][A-Z] ?[0-9][A-Z][0-9])",
        true);
      if (zm != null)
      {
        if (zm.G[1] != null) o["邮编"] = zm.G[1]!; else o.Remove("邮编");
        Fill(zm, HIT);
      }
      Take("邮编", @"〒 ?([0-9]{3}-?[0-9]{4})(?![0-9])", group: 1);
      foreach (var m in Rx.Finds(s,
        @"(?:整理|受付|会員|予約|確認|お客様|管理|商品|品|店舗|社員|学籍)番号|(?:店|統|统一?|商品|条|條|编|編|工|学|學|代|批|房|桌|座位|会员|會員|客户|訂位|订位|取件|取货|取貨|提货|提取|尾|群|QQ|微信|型)[号號码碼編编](?:号|號|码|碼)?|(?:訂位|订位|交易|组织机构)代[号號码碼]|(?:사업자(?:등록)?|접수|회원|예약|대기) ?번호|\b(?:sku|isbn|imei|s/?n|ref|item|vat|ust-?id|siret|issue)\b\.?",
        true))
      {
        var n = Rx.Find(s, @"\G[^0-9A-Za-z\n]{0,5}[A-Za-z]{0,4}[0-9][0-9A-Za-z-]*(?: [0-9]+)*", false, m.End);
        if (n != null) Fill(n, SEP);
      }
      Dates();
      Money();
      Take("车牌", @"[京津沪渝冀豫云辽黑湘皖鲁新苏浙赣鄂桂甘晋蒙陕吉闽贵粤青藏川宁琼][A-Z][·• ]?(?=[A-Z0-9]*[0-9])[A-Z0-9]{5,6}(?![A-Z0-9])", ci: false);
      Take("车牌",
        @"(?:车牌|車牌|車號|车号|차량 ?번호|ナンバー|licen[cs]e plate|number plate|\bplate|\breg(?:istration)?)(?:号码?|號碼?|プレート| ?(?:no|number)\.?)?\s*(?:[:：]|是|is|は|为|為)?\s*((?=[A-Z0-9 -]*[0-9])[A-Z0-9]{2,4}[- ]?[A-Z0-9]{2,4})(?![A-Z0-9])",
        group: 1);
      Take("车牌", H + @"{1,4} ?[0-9]{2,3} ?[あ-ん] ?(?:[0-9]{2}-[0-9]{2}|[・.]{1,3}[0-9]{1,3})(?![0-9])");
      Take("车牌", @"(?<![0-9가-힣])(?:[가-힣]{2} ?)?[0-9]{2,3}[가-힣] ?[0-9]{4}(?![0-9])", ok: m => !m.All.Has("[년월일시분원층동호번길로]"));
      Take("班次",
        @"(?:のぞみ|ひかり|こだま|みずほ|さくら|つばめ|はやぶさ|はやて|やまびこ|つばさ|こまち|なすの|とき|たにがわ|かがやき|はくたか|つるぎ|あさま|サンダーバード|ひたち|ときわ|あずさ|かいじ|しらさぎ|踊り子) ?[0-9]{1,4}号");
      Take("班次",
        @"(?:航班号?|车次|車次|班次|列车|flight(?: (?:no\.?|number))?|便名|항공편|열차|train(?: no\.?)?|\bvol\b|\bflug\b)\s*[:：]?\s*([A-Z0-9]{0,2} ?[0-9]{1,4})(?![0-9A-Z])",
        group: 1);
      Take("班次",
        @"(?<![A-Z0-9])(?:[GDCZTK][0-9]{1,4}(?=次)|(?:[A-Z]{2}|[0-9][A-Z]|[A-Z][0-9]) ?[0-9]{3,4}(?=次|航班|便|편)|(?:KTX|SRT|ITX)[- ]?[0-9]{1,4})",
        ci: false);
      Take("班次",
        @"(?<![A-Z0-9])(?:[GDC][0-9]{1,4}|(?:C[AZ]|MU|HU|[39]C|MF|ZH|HO|KE|OZ|NH|JL|BR|CI|CX|UA|AA|DL|BA|LH|AF|SQ) ?[0-9]{2,4})(?![A-Z0-9])",
        ci: false, ok: m => s.Has("起飞|起飛|登机|登機|出发|出發|发车|發車|检票|候车|航站楼|航空|華航|華信|→|departs?|boarding|\\bgate\\b|搭乗|出発|탑승|출발", true));
      Phones();
      Take("单号", @"^\s*([0-9]{10,20})(?=[,，\t])", group: 1);
    }

    private void Dates()
    {
      const string mon =
        @"(?:Jan(?:uary)?|Feb(?:ruary)?|Mar(?:ch)?|Apr(?:il)?|May|June?|July?|Aug(?:ust)?|Sept?(?:ember)?|Oct(?:ober)?|Nov(?:ember)?|Dec(?:ember)?|Januar|Februar|März|Mai|Juni|Juli|Oktober|Dezember|janvier|février|mars|avril|juin|juillet|août|septembre|octobre|novembre|décembre)\b\.?";
      const string day = "(?:0?[1-9]|[12][0-9]|3[01])";
      const string mo = "(?:0?[1-9]|1[0-2])";
      var ps = new[]
      {
        "(?<![0-9])(?:19|20)[0-9]{2} ?[年년] ?" + mo + " ?[月월] ?" + day + " ?[日号號일]",
        @"(?<![0-9./-])(?:19|20)[0-9]{2}([-/.])" + mo + @"\1" + day + "(?![0-9])",
        "(?<![0-9])" + mo + " ?月 ?" + day + " ?[日号號]|(?<![0-9])" + mo + "월 ?" + day + "일",
        @"(?<![0-9./-])[0-9]{1,2}([-/.])[0-9]{1,2}\1(?:19|20)[0-9]{2}(?![0-9])",
        @"(?<![\w])" + day + @"(?:st|nd|rd|th|\.|er)? (?:de |of )?" + mon + "(?:,? (?:19|20)[0-9]{2})?",
        @"(?<![\w])" + mon + " " + day + @"(?:st|nd|rd|th)?\b(?:,? (?:19|20)[0-9]{2})?",
      };
      foreach (var p in ps)
      {
        if (Take("日期", p, ok: m =>
          {
            var n = new List<int>();
            foreach (var part in m.All.Split(new[] { '-', '/', '.' }, StringSplitOptions.RemoveEmptyEntries))
              if (part.Length > 0 && part.All(ch => ch >= '0' && ch <= '9') && int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out int v)) n.Add(v);
            return n.Count != 3 || n[0] > 31 || (Math.Min(n[0], n[1]) < 13 && Math.Max(n[0], n[1]) < 32 && Math.Min(n[0], n[1]) > 0);
          }))
          break;
      }
      bool travel = s.Has(@"航班|车次|車次|高[铁鐵]|快[递遞件]|包裹|送[达達]|배송|열차|배달|配[達送]|お届け|出発|到着|flight|train|deliver|parcel|arriv|depart|生日|日期|\bdate\b|납기", true);
      Take("日期", "(?:Mo|Di|Mi|Do|Fr|Sa|So|tag|woch|am),? (" + day + @"\." + mo + @"\.)(?![0-9])", ci: false, group: 1);
      Take("日期", @"(?<![0-9A-Za-z./-])" + mo + "/" + day + @"(?![0-9A-Za-z/])", ok: m =>
        travel || After(m.End, 8).Has(@"^ ?(?:[(（][月火水木金土日一二三四五六월화수목금토일][)）]|[0-9]{1,2}(?::[0-9]{2}|[点點時时시]))"));
    }

    private void Money()
    {
      const string n = @"(?:[0-9]{1,3}(?:\.[0-9]{3})+,[0-9]{2}|[0-9]+,[0-9]{2}(?![0-9])|[0-9][0-9,]*(?:\.[0-9]{1,2})?)";
      var ms = Rx.Finds(s,
        @"(?:NT\$|HK\$|US\$|CA\$|A\$|S\$|RMB|CNY|USD|EUR|GBP|JPY|KRW|TWD|HKD|[¥$₩€£]) ?(" + n + @"(?![0-9]))|(?<![0-9A-Za-z.])(" + n + @") ?(?:元(?![桥橋路里店区區街])|块钱?|塊|円|원|€|£|USD|EUR|RMB)",
        true);
      if (ms.Count == 0) return;
      const string total = "(?:实付|實付|应付|應付|合计|合計|总计|總計|总额|總額|总价|金额|金額|total|amount|due|sum|결제|합계|총|計|ご請求)[^0-9]{0,10}$";
      var m = ms.FirstOrDefault(x => Before(x.Loc).Has(total, true)) ?? ms[0];
      var v = m.G[1] ?? m.G[2]!;
      if (v.Has(",[0-9]{2}$")) v = v.Replace(".", "").Replace(",", ".");
      o["金额"] = new string(v.Where(c => char.IsDigit(c) || c == '.').ToArray());
      foreach (var x in ms) Fill(x, SEP);
    }

    private void Phones()
    {
      const string ext = @"(?: ?(?:#|ext\.?|x|转|轉|分機|内線|내선) ?[0-9]{1,5})?";
      const string label =
        @"(?:电话|電話|手机号?码?|手機|联系方式|聯絡方式|携帯|연락처|전화|휴대폰|핸드폰|번호|\btel|\b(?:tele)?phone|mobile|cell|\bhp|\bph|handy|telefon|t[ée]l(?:[ée]phone)?|whats ?app|[^a-z][tmpoc])(?:番号|号码|號碼|번호|no)?[^0-9A-Za-z\n+(]{0,4}[(（]?$";
      bool hk = s.Has("香港|九[龍龙]|新界|澳門|Hong Kong|Kowloon|\\bHK\\b|Singapore|\\bBlk\\b|\\bS\\(?[0-9]{6}|(?:" + Gaz.hkPlace + ")");
      var found = new List<(M m, string v, int score)>();
      void add(string p, int score, int g = 0, Func<M, bool, bool>? ok = null)
      {
        foreach (var m in Rx.Finds(s, p, true))
        {
          var b = Before(m.Loc);
          bool lab = b.Has(label, true);
          if (ok != null && !ok(m, lab)) continue;
          found.Add((m, m.G[g]!.Trim(' ', '\t'), score + (lab ? 5 : 0)));
        }
      }
      int digits(string x) => x.Count(char.IsDigit);
      add(@"(?<![0-9.+-])(?:(?:\+|00)?86[- ]*|\(\+?86\) ?)?(1[3-9][0-9](?:[- .]?[0-9]{4}[- .]?[0-9]{4}|[0-9][- ][0-9]{4}[- ][0-9]{3}|[- ][0-9]{3}[- ][0-9]{5}))(?![0-9])",
        60, 1, (m, lab) => lab || !Before(m.Loc, 1).Has("[A-Za-z_=]") && !After(m.End, 1).Has("[A-Za-z_]"));
      for (int i = 0; i < found.Count; i++) found[i] = (found[i].m, new string(found[i].v.Where(char.IsDigit).ToArray()), found[i].score);
      add(@"(?:\+[0-9]{1,3}|\((?:\+?(?:852|853|886|65|81|82|44|61|1))\))[ -]?(?:\([0-9]{1,4}\)[ -]?)?[0-9]{1,8}(?:[ .-]?[0-9]{2,5}){1,5}(?![0-9])" + ext, 50,
        0, (m, _) => { int d = digits(m.All); return d >= 9 && d <= 17; });
      add(@"(?<![0-9.+-])(?:09[0-9]{2}[- ]?[0-9]{3}[- ]?[0-9]{3}|01[016-9][-. ]?[0-9]{3,4}[-. ]?[0-9]{4}|0[789]0[- ]?[0-9]{4}[- ]?[0-9]{4}|07[0-9]{3} ?[0-9]{3} ?[0-9]{3}|04[0-9]{2} ?[0-9]{3} ?[0-9]{3})(?![0-9]|-[0-9])",
        55);
      add(@"(?<![0-9.+-])(?:\+?1[-. ]?)?(?:\([2-9][0-9]{2}\) ?|[2-9][0-9]{2}[-. ])[0-9]{3}[-. ][0-9]{4}(?![0-9]|-[0-9])" + ext, 45);
      if (s.Has(@"\b" + Gaz.usAbbr + @",? \(?[0-9]{5}\b", true)) add(@"(?<![0-9.+-])[2-9][0-9]{2}[2-9][0-9]{6}(?![0-9-])", 42);
      add(@"(?<![0-9.+-])(?:\(0[0-9]{1,4}\) ?[0-9]{2,4}[- ]?[0-9]{3,5}|0[0-9]{1,4}([ ./-])[0-9]{2,8}(?:\1[0-9]{2,5}){0,3}|0[0-9]{2,3}[ -][0-9]{4}[ -]?[0-9]{4}|0[0-9]{2,4} [0-9]{3} ?[0-9]{3,4})(?![0-9]|-[0-9])" + ext,
        40, 0, (m, lab) =>
        {
          int d = digits(m.All);
          return d >= 9 && d <= 16 && (lab || !m.All.Has("^[0-9]{5}-[0-9]{4}$")) && !(m.G[1] == " " && Before(m.Loc, 5).Has("[0-9]{4} $"));
        });
      add(@"(?<![0-9.+#-])[2-9][0-9]{3}[ -]?[0-9]{4}(?![0-9]|-[0-9])", 35, 0, (_, lab) => lab || hk);
      add(@"(?<![0-9.+-])(?:[0-9][ -]?){7,12}[0-9](?![0-9])", 20, 0, (_, lab) => lab);
      found = found.OrderBy(f => f.m.Loc).ThenByDescending(f => f.m.Len).ToList();
      int end = -1;
      (string, int)? best = null;
      for (int i = 0; i < found.Count; i++)
      {
        var f = found[i];
        if (f.m.Loc < end) continue;
        end = f.m.End;
        var b = Before(f.m.Loc, 16);
        bool inParen = b.Has("[(（][^)）]*[" + HC + GC + "][^)）]*$");
        int sc = f.score * 10 - i;
        if (b.Has(@"(?:fax|传真|傳真|ファックス|팩스|\bF)\s*[:：.]?\s*(?:\+?[0-9 ()-]*)$", true)
            || b.Has(@"(?:客服|热线|熱線|高客服|hotline|고객센터|フリーダイヤル)[^0-9]{0,8}$", true))
          sc = -1;
        if (inParen) sc -= 300;
        if (sc > 0 && (best == null || sc > best.Value.Item2)) best = (f.v, sc);
        Fill(f.m, HIT);
      }
      if (best != null) o["手机号"] = best.Value.Item1;
      foreach (var m in Rx.Finds(s, "[0-9]{2,4}[- ]?[*xX＊●]{3,}[- ]?[0-9]{2,4}")) Fill(m, SEP);
    }
  }
}

public static partial class Know
{
  private static string Pfx(string s, int n)
  {
    if (s.Length <= n) return s;
    var idx = StringInfo.ParseCombiningCharacters(s);
    return idx.Length <= n ? s : s.Substring(0, idx[n]);
  }
  private static string DropFirst(string s, int n)
  {
    var idx = StringInfo.ParseCombiningCharacters(s);
    return n >= idx.Length ? "" : s.Substring(idx[n]);
  }

  private sealed partial class Reader
  {
    private static int Overlap(int al, int an, int bl, int bn) => Math.Max(0, Math.Min(al + an, bl + bn) - Math.Max(al, bl));

    private void Labels()
    {
      foreach (var m in Rx.Finds(s, @"[(（](?:电话|電話|手机|手機|地址|姓名|住所|주소|전화|tel|phone)[)）]", true)) Fill(m, SEP);
      var L = new List<(string k, int loc, int len)>();
      foreach (var m in Rx.Finds(s, @"(?<=^|[\s\x01-\x03,，;；|/。(（:：])(?:" + LABEL + @")(?:\s*[:：=]\s*|\s*(?=\x01)|(?=[ \n]))", true))
      {
        int i = 1;
        while (i < m.G.Length && m.G[i] == null) i++;
        if (i >= m.G.Length) continue;
        bool colon = m.All.Has("[:：=]");
        if (!colon && !m.All.Has("[" + HC + KC + GC + "]") && !After(m.End, 1).Has(@"\x01"))
        {
          if (!(m.G[i]!.Cnt() > 2 && Before(m.Loc, 1).Has(@"^\n?$")
                && Rx.Finds(s, @"^(?:name|full name|phone|tel|mobile|address|street|city|state|zip|email|company|country)[ \t]+\S", true).Count > 1))
            continue;
        }
        if (!colon && m.G[i]!.Cnt() == 1 && m.G[i] != "姓" && m.G[i] != "名" && !After(m.End, 1).Has(@"\x01")) continue;
        L.Add((LABELS[i - 1].Item1, m.Loc, m.Len));
      }
      foreach (var m in Rx.Finds(s,
        "(?:收[货貨件]|联系|家庭|公司)?(?:地址|住址)(?:是|为|為|在)?(?=" + Gaz.cnProv + "|" + Gaz.cnMuni + "|(?:" + Gaz.cnCity + ")|" + Gaz.twCounty + "|" + Gaz.hkArea + ")"))
        if (!L.Any(x => Overlap(x.loc, x.len, m.Loc, m.Len) > 0)) L.Add(("地址", m.Loc, m.Len));
      if (!(L.Any(x => x.k == "姓") && L.Any(x => x.k == "名")))
        L.RemoveAll(x => (x.k == "姓" || x.k == "名" || x.k == "セイ" || x.k == "メイ") && !s.Substring(x.loc, x.len).Has("[:：=]"));
      foreach (var m in Rx.Finds(s, @"^[ \t]*([\p{L} .-]{1,14})[:：](?!//)"))
        if (!L.Any(x => Overlap(x.loc, x.len, m.Loc, m.Len) > 0)) L.Add(("?", m.Loc, m.Len));
      L = L.OrderBy(x => x.loc).ToList();
      bool split = L.Any(x => x.k == "省市区");
      foreach (var (k, loc, len) in L) Fill(loc, len, split && (k == "地址" || k == "详细地址") ? " " : CUT);
      var seiMei = new[] { "", "" };
      for (int i = 0; i < L.Count; i++)
      {
        var l = L[i];
        int from = l.loc + l.len;
        int stop = i + 1 < L.Count ? L[i + 1].loc : s.Length;
        if (from > stop) continue;
        var m = Rx.Find(s, @"\G[^\n\x01-\x03]*", false, from, stop)!;
        if (m.All.KTrim().Length == 0 && from < stop && After(from, 1) == "\n" && l.k != "" && l.k != "?")
          m = Rx.Find(s, @"\G\n[^\n\x01-\x03]*", false, from, stop) ?? m;
        var v = m.All.KTrim();
        if (v.Length == 0) continue;
        switch (l.k)
        {
          case "":
          {
            bool one = s.Substring(l.loc, l.len).Has("税|[统統]|日期|[Qq]|微信|卡[号號]|[账帳][号號]|[职職]|[国國]|mail|[邮郵信]箱|身份|line|date|金[额額]", true);
            Fill(one ? Rx.Find(s, @"\G\s*[^\s\x01-\x03]*", false, m.Loc, m.End)! : m, SEP);
            break;
          }
          case "姓名":
          {
            var head = v.Split(',', '，', ';', '；', '|', '/')[0].KTrim();
            if (v.Has("^(?:本人|同上|无|無|same)$", true)) break;
            if (!o.ContainsKey("假名"))
            {
              var kk = v.Grab("[(（]([" + KC + " ]{3,})[)）]?", 1);
              if (kk != null) o["假名"] = kk.KTrim();
            }
            if (IsCompany(head))
            {
              if (!o.ContainsKey("公司")) o["公司"] = head;
              Fill(m, HIT);
            }
            else
            {
              var n = NameIn(head);
              if (n != null)
              {
                names.Add((n, 100));
                int q = Find(n, m.Loc, m.Len);
                if (q >= 0) Fill(m.Loc, q + n.Length - m.Loc, HIT);
              }
            }
            break;
          }
          case "公司":
            if (!o.ContainsKey("公司") && v.Cnt() < 50 && !v.Has("[0-9]{2,} ?[号號]"))
            {
              var c = v.Grab("^.*?(?:公司|会社)(?=\\s|$)") ?? v;
              o["公司"] = c;
              int q = Find(c, m.Loc, m.Len);
              if (q >= 0) Fill(q, c.Length, HIT);
            }
            break;
          case "假名":
            o["假名"] = v;
            Fill(m, HIT);
            break;
          case "セイ":
            seiMei[0] = v;
            Fill(m, HIT);
            break;
          case "メイ":
            seiMei[1] = v;
            Fill(m, HIT);
            break;
          case "姓":
          case "名":
            o[l.k] = v;
            Fill(m, HIT);
            break;
          case "邮编市":
          {
            var x = Rx.Find(v, "^([0-9]{4,5}) (.+)$");
            if (x != null)
            {
              o["邮编"] = x.G[1]!;
              named["市"] = x.G[2]!;
            }
            break;
          }
          case "地址":
          {
            if (!named.ContainsKey("地址") && v.Cnt() < 80 && v.Has("[0-9]")) named["地址"] = v;
            var head = v.Split(',')[0].KTrim();
            if (head.Has("^[A-Za-zÀ-ɏ'’.-]+(?: [A-Za-zÀ-ɏ'’.-]+){1,2}$") && !head.Has(westBad, true)
                && !head.Has(@"^(?:the|my|our|your)\b", true) && !IsCompany(head)
                && (v != head || Rx.Find(s, @"\G\s*\n[^\n]*[0-9]", false, m.End) != null))
            {
              names.Add((head, 60));
              int q = Find(head, m.Loc, m.Len);
              if (q >= 0) Fill(q, head.Length, HIT);
            }
            break;
          }
          case "姓,名":
          {
            var w = v.Split(',').Select(x => x.KTrim()).ToArray();
            if (w.Length == 2 && w[0].Length > 0 && w[1].Length > 0)
            {
              o["姓"] = w[0];
              o["名"] = w[1];
              Fill(m, HIT);
            }
            break;
          }
          case "市" when v.Has(@"^[0-9]{4,5} \p{Lu}"):
          {
            var x = Rx.Find(v, "^([0-9]{4,5}) (.+)$")!;
            o["邮编"] = x.G[1]!;
            named["市"] = x.G[2]!;
            break;
          }
          case "省":
          case "市":
          case "区":
          case "郡":
          case "门牌":
          case "详细地址":
          case "补":
            if (v.Cnt() < 80) named[l.k] = v;
            break;
        }
      }
      if (seiMei[0].Length > 0 && seiMei[1].Length > 0) o["假名"] = string.Join(" ", seiMei);
      if (!o.ContainsKey("姓") && o.ContainsKey("名"))
      {
        var n = names.Where(x => x.S == 100).Select(x => x.T).FirstOrDefault();
        if (n != null && !n.Contains(' ')) o["姓"] = n;
      }
      if (o.TryGetValue("姓", out var xs) && !o.ContainsKey("名"))
      {
        var n = names.Where(x => x.S == 100).Select(x => x.T).FirstOrDefault();
        if (n != null && !n.StartsWith(xs, StringComparison.Ordinal) && !n.EndsWith(xs, StringComparison.Ordinal)) o["名"] = n;
      }
      if (o.TryGetValue("姓", out var x1) && o.TryGetValue("名", out var y1))
        names.Add(((x1 + y1).Has("^[A-Za-zÀ-ɏ]") ? y1 + " " + x1 : x1 + y1, 120));
      if (named.ContainsKey("市") && (named.ContainsKey("详细地址") || named.ContainsKey("省") || named.ContainsKey("地址")))
      {
        foreach (var k in new[] { "省", "市", "区", "郡", "门牌", "详细地址", "补" })
        {
          if (named.TryGetValue(k, out var v))
          {
            int q = s.IndexOf(v, StringComparison.Ordinal);
            if (q >= 0) Fill(q, v.Length, SEP);
          }
        }
      }
      else
      {
        named = new();
      }
    }

    public static bool IsZh(string t) =>
      (t.Has("^" + zhName + "$") || t.Has("^" + H + @"{2,8}(?:[·•・]" + H + "{1,10})+$")) && !NOTNAME.Contains(t) && !t.Has(badTail)
      && !t.Has(@"[的了是我你他她它您没请吗呢吧啊很都这们啥哪]|[签簽代]$") && !NOTNAME.Contains(Pfx(t, 2));
    public static bool IsJa(string t) =>
      t.Has("^" + jaName + "$") && !t.Has(@"[方のをにはがで県市区町村丁番階号駅店]$|[をにはが]|(?:ビル|タワー|マンション|ハイツ|ハウス|荘|館|棟|大学|病院|センター|プラザ|役所|学校|工業|商店)$");
    public static bool IsKo(string t) =>
      t.Has("^" + koName + "$") && !NOTNAME.Contains(t) && !t.Has("(?:에서|에게|으로|하고|해요|세요|니다|까지|부터|지만|습니|는데|집|점|층|호|번|시장|동|실|청|역|앞|뒤|옆|관)$");
    public static bool IsWest(string t) => t.Has("^" + westName + "$") && !t.Has(westBad, true);
    public static bool IsName(string t) => IsZh(t) || IsJa(t) || IsKo(t) || IsWest(t);
    public static bool IsCompany(string t) => t.Has(@"公司|集团|集團|会社|\(株\)|회사|\(주\)|\b(?:Inc|LLC|Ltd|GmbH|Corp|SARL|SAS)\b");

    public static string? NameIn(string v0)
    {
      var v = v0.Swap("[(（][^)）]*[)）]?", "").Swap("(?<=.)(?:收|さん|さま|様|님|씨|귀하)$", "").Swap(TITLE, "").KTrim();
      if (v.Has("^" + H + " " + H + " " + H + "$")) return v.Replace(" ", "");
      if (v.Has("^[" + HC + "]{1,2} [" + HC + "]{1,3}$")) return v;
      if (v.Has("^[" + HC + "·•・]{2,12}$") && !v.Has("[区區县縣市省路街][" + HC + "]*[0-9号號]")) return v.Cnt() < 6 || v.Has("[·•・]") ? v : null;
      if (v.Has("^[" + HC + KC + "]{1,6}(?: [" + HC + KC + "]{1,6})?$") || v.Has("^[가-힣]{2,5}(?: [가-힣]{1,3})?$")) return v;
      if (v.Has(@"^[\p{L}'’.-]+(?: [\p{L}'’.-]+){0,3}$") && !v.Has("[" + HC + KC + "가-힣]"))
        return v.Has(@"\b(?:dept|department|team|desk|office|support|service|sales|receiving|accounts|manager|reception|warehouse|returns)\b", true) ? null : v;
      var x = v.Grab(@"(?<=^|\s)" + H + @"{2,4}(?=\s|$)");
      if (x != null && v.Has(@"^[\p{L}'’. -]+$")) return x;
      return v.Grab("^" + zhName + @"(?=\s|$)") ?? v.Grab("^" + jaName + @"(?=\s|$)") ?? v.Grab("^" + koName + @"(?=\s|$)") ?? v.Grab("^" + westName + @"(?=\s|$)");
    }

    private void Marked()
    {
      void Mark(string p, int score = 80, bool ci = false, Func<string, bool>? ok = null)
      {
        foreach (var m in Rx.Finds(s, p, ci))
        {
          var n = m.G[1];
          if (n == null || (ok != null && !ok(n))) continue;
          names.Add((n.KTrim(), score));
          if (m.G.Length > 2 && m.GL[2] != -1) Fill(m.GL[2], m.GN[2], HIT); else Fill(m, HIT);
          return;
        }
      }
      const string B = Reader.B;
      var zh = zhName;
      var end = "(?=" + B + "|就|即可|$)";
      Mark("(?<=^|" + B + "|[0-9号號室楼樓栋座层層户])(" + zh + "|" + H + "{2,8}[·•・]" + H + "{1,10}) ?(?:[(（]收[)）]|收|亲启|親啟|敬启)(?=" + B + "|$)", ok: IsZh);
      Mark("(?:[她他]叫|我叫|名字(?:是|叫)?)(" + zh + "|" + westName + ")" + end, 82, ok: n => IsZh(n) || IsWest(n));
      Mark("(?:我是|名字?(?:是|叫|写|寫|填)|姓名(?:写|寫|是|填)|收件人?(?:写|寫|是|填)|写|寫|填)(" + zh + "|" + westName + ")" + end, 72, ok: n => IsZh(n) || IsWest(n));
      var title = "(?:先生|女士|小姐|太太|阿姨|大爷|大姐|师傅|師傅|老师|老師|教授|医生|醫生|老板|老闆|经理|經理)(?=" + B + "|$)";
      Mark("(?<=^|" + B + ")(" + zh + ")" + title, 70, ok: IsZh);
      Mark("(?<=^|" + B + ")((?:" + Gaz.zhDouble + "|[" + Gaz.zhSingle + "])" + title + ")", 70);
      Mark("(?:收[货貨件]人|联系人|聯絡人|姓名)(" + H + @"{2,4})(?=[\n\x01-\x03,，]|$)", 70,
        ok: n => !n.Has(badTail) && !NOTNAME.Contains(n) && !n.Has("[的了是我你他她它在有请]"));
      Mark(@"(?:收[货貨件]人|联系人|聯絡人|姓名)(\p{Lu}[\p{L}]+(?: \p{Lu}[\p{L}]+)?)(?=" + B + "|$)", 70);
      if (names.Count == 0) Mark("(?<=^|" + B + ")([" + Gaz.zhSingle + "](?:太|总|總|姐|哥|叔|姨))(?=" + B + "|$)", 60);
      Mark("(?<=^|" + B + ")(" + zh + ")(?:您好|你好|，您好|先生您好|女士您好)", ok: IsZh);
      var ja = "[" + HC + KC + "]";
      Mark("(?<=^|" + B + ")(" + jaName + ") ?(?:様|さま|殿|宛て?|さん)(?=" + B + "|$)", ok: IsJa);
      Mark("(?<=^|" + B + ")(" + ja + "{1,5}(?: " + ja + "{1,4})?) ?(?:様|さま|殿|宛て?|さん)(?=" + B + "|$)",
        ok: n => !n.Has("[市区町村階号館丁番]$|ビル|^(?:お客|皆)|会社|御中|方 "));
      Mark("(?<=^|" + B + ")(" + jaName + ")(?:で(?:大丈夫|お願い|す|OK)|です|と申します)", ok: IsJa);
      var jm = Rx.Find(s, "(?<=^|" + B + ")(" + ja + "{1,5} ?" + ja + "{1,4})[(（]([" + KC + "]{1,8} ?[" + KC + "]{1,8})[)）]");
      if (jm != null && !jm.G[1]!.Has("[市区町村階号]$"))
      {
        names.Add((jm.G[1]!, 85));
        if (!o.ContainsKey("假名")) o["假名"] = jm.G[2]!;
        Fill(jm, HIT);
      }
      Mark("(?:이름은|성함은|받는 ?분은|이름) ?(" + koName + ")(?:으로|로|이에요|예요|입니다|이고|이요|" + B + "|$)");
      Mark("(?<=^|" + B + ")(" + koName + ") ?(?:(?:대표|과장|대리|부장|팀장|사장|차장|실장|선생)?님|씨|귀하)(?=" + B + "|$)", ok: n => !NOTNAME.Contains(n));
      const string w = @"[\p{L}][\p{L}'’-]*";
      bool stop(string n) =>
        !n.Has(@"\b(?:my|the|a|an|me|you|us|it|your|our|his|her|be|get|this|that|here|there|not|just|for|to|in|on|at)\b", true) && !n.Has(westBad, true);
      if (s.Has("[" + HC + KC + "가-힣]") && !s.Has(west)) return;
      Mark(@"\b(?:name(?:['’]s| is)|je m['’]appelle|ich heiße|me llamo) (" + w + "(?: " + w + @"){0,2}?)(?= ?(?:[,\n\x01-\x03.;!]| [-–—] |$)| (?:and|here|at)\b)", 80, true, stop);
      Mark(@"\b(?:je suis|ich bin|this is|i['’]?a?m) (" + w + "(?: " + w + @"){0,2}?)(?= ?(?:[,\n\x01-\x03.;!]| [-–—] |$)| (?:and|here|at)\b)", 72, true, stop);
      Mark(@"\bname (" + westName + ")(?=" + B + "|$)", ok: stop);
      Mark(@"\b(?:it['’]s|its) (" + w + " " + w + @")(?= ?[,\x01-\x03\n]| (?:here|from|at)\b)", 75, true, stop);
      Mark(@"\b(?:z\.? ?Hd\.?(?: v(?:on|\.))? (?:Herrn?|Frau)|Herrn?|Frau|Monsieur|Madame|Mme|Mlle|Mr|Mrs|Ms|Miss)\.? (?:Dr\.? )?(" + westName + ")(?=" + B + "|$)", 75, ok: stop);
      Mark(@"\b(?:chez|FAO|F\.A\.O\.?):? (" + westName + ")(?=" + B + "|$)", 75, ok: stop);
      Mark(@"\bc/o (" + westName + @")(?=[,\x01-\x03\n;.]|$)", 45, ok: stop);
      Mark(@"\b(?:[Aa]n|[Ff]or|[Tt]o|[Aa]ttn:?|[Dd]ear|[Hh]i|[Ff]ür|[Pp]our|[Pp]ara|à) (" + westName + @")(?=[,\x01-\x03\n;.]|$| (?:at|on|in|liefern|senden)\b)", 75, ok: stop);
    }

    private void Company(bool late)
    {
      if (o.ContainsKey("公司")) return;
      var P = new List<string>
      {
        "(?<=^|" + B + @")((?:株式会社|有限会社|合同会社|\(株\)|주식회사 ?|\(주\) ?)[^\s\x01-\x03,，、。|/]{2,30})",
        "(?<=^|" + B + @")([^\s\x01-\x03,，、。|/:：]{2,30}(?:株式会社|有限会社|\(株\)|주식회사|\(주\)))(?=" + B + "|$)",
        "(?<=^|" + B + ")([" + HC + @"A-Za-z0-9（）()·&]{2,34}?(?:有限责任公司|有限責任公司|股份有限公司|有限公司|集团公司|集团|集團))(?=" + B + "|$)",
        @"(?<=^|[\n\x01-\x03,|;]|- )[ \t]*((?:\p{Lu}[\p{L}0-9&'’.-]*|&|of|and|et|und)(?: (?:\p{Lu}[\p{L}0-9&'’.-]*|&|of|and|et|und))*,? (?:Inc|LLC|L\.L\.C|Ltd|Limited|GmbH|Corp|Corporation|SARL|SAS|S\.A|AG|KG|PLC|plc|Pty Ltd|Co)\b\.?)",
      };
      if (late)
        P = new List<string>
        {
          @"(?<=^|[\s\x01-\x03,，;；|])([" + HC + @"]{2,20}(?:分?公司|大學|大学|学院|學院|中学|中學|小学|小學|医院|醫院|研究院|事务所|事務所|工作室|出版社|银行|銀行))(?=[\s\x01-\x03,，;；|]|$)",
        };
      foreach (var p in P)
      {
        foreach (var m in Rx.Finds(s, p))
        {
          var c = m.G[1]!.KTrim();
          if (c.Has("^(?:寄|送|在|到|我|你|去|放|回|是|给|来|这|那|从|把)|[0-9]+ ?[号號楼樓室]") || late && c.Cnt() < 4) continue;
          o["公司"] = c.Has(@"(?:Inc|Ltd|Corp|Co|S\.A)$") && m.G[1]!.EndsWith('.') ? c + "." : c;
          Fill(m.GL[1], m.GN[1], SEP);
          return;
        }
      }
    }
  }
}

public static partial class Know
{
  private sealed partial class Reader
  {
    private void Address()
    {
      if (!asian)
      {
        Western();
        return;
      }
      if (Japan()) return;
      if (Korea())
      {
        LoneZip("[0-9]{5}");
        return;
      }
      if (Taiwan())
      {
        LoneZip("[0-9]{5}(?:[0-9])?");
        if (!o.ContainsKey("邮编"))
        {
          var m = Rx.Find(s, @"(?<=[ \x01])([0-9]{3})\s*\z");
          if (m != null) o["邮编"] = m.G[1]!;
        }
        return;
      }
      if (jp) return;
      if (China())
      {
        LoneZip("[0-8][0-9]{5}");
        return;
      }
      if (HongKong() || Street()) return;
      Western();
    }

    private void LoneZip(string p)
    {
      if (o.ContainsKey("邮编")) return;
      var m = Rx.Find(s, @"(?<=^|[\s\x01-\x03,，(（])(" + p + @")(?=$|[\s\x01-\x03,，)）])");
      if (m != null)
      {
        o["邮编"] = m.G[1]!;
        Fill(m, HIT);
      }
    }

    private void Put(int from, int end, string a, (string, string?)[] parts, string detail)
    {
      foreach (var (k, v) in parts) if (!string.IsNullOrEmpty(v)) o[k] = v;
      if (detail.Length > 0)
      {
        o["地址"] = a;
        o["详细地址"] = detail;
      }
      full = detail.Has("[0-9一二三四五六七八九十]");
      if (end > from) Fill(from, end - from, HIT);
    }

    private string Tidy(string x) => x.Swap(@"[\s\x01-\x03]+", " ").KTrim();
    private enum Land { Zh, Tw, Hk, Jp, Kr }

    private static bool Addrish(string t, Land L) => L switch
    {
      Land.Jp => t.Has(jpMark),
      Land.Kr => t.Has(krMark),
      _ => t.Has(zhMark),
    };
    private static bool Nameish(string t, Land L) => L switch
    {
      Land.Jp => IsJa(t) || t.Has("^(?:" + Gaz.jpSur + ")$"),
      Land.Kr => IsKo(t) && !t.Has("(?:빌딩|타워|상가|동|로|길|리)$"),
      _ => IsZh(t),
    };

    private (string text, int end, string? zip) Tail(int start, Land L)
    {
      int i = start, end = start, n = 0;
      var outS = "";
      string? zip = null;
      const string word = @"[^\s\x01-\x03,，、;；。!！?？|~～:：()（）「」“”""]+";
      const string strong = @"^[0-9A-Za-z]{1,5}(?:[-之][0-9A-Za-z]+)*(?:号|號|楼|樓|栋|棟|幢|座|室|层|層|单元|F|階|号室|층|동|호|번지|\b)|^(?:地下|지하|B)[0-9一二三]";
      while (i < s.Length && n < 16)
      {
        char c = s[i];
        if (c == ' ' || c == '\t')
        {
          i++;
          continue;
        }
        if (c == '\u0001' || c == '\u0002' || c == '\u0003')
        {
          if (outS.Length == 0)
          {
            var sk = Rx.Find(s, @"\G[\x01-\x03\s]+", false, i);
            if (sk != null)
            {
              i = sk.End;
              continue;
            }
          }
          break;
        }
        if (c == '\n')
        {
          if (outS.Length == 0)
          {
            i++;
            continue;
          }
          var wn = Rx.Find(s, @"\G\n[ \t]*(" + word + ")([^\n]*)", false, i);
          var tn = wn?.G[1];
          if (wn == null || tn == null || !Addrish(tn, L) || Nameish(tn, L) || IsCompany(tn) || tn.Has("^[0-9]{3,}$")
              || tn.Has("^(?:" + Gaz.cnProv + "|" + Gaz.jpPref + "|" + Gaz.twCounty + "|(?:" + Gaz.cnCity + ")市)")
              || wn.All.Has("(?:하세|합니|なお|です|ます|请|請|谢|謝|不|别|放|的|了)"))
            break;
          outS += " ";
          i++;
          continue;
        }
        if (c == '(' || c == '（')
        {
          var pm = Rx.Find(s, @"\G[(（]([^)）\n]*)[)）]", false, i);
          if (pm == null) break;
          var px = pm.G[1]!;
          string? zz;
          if (L == Land.Kr && (zz = px.Grab(@"^\s*([0-9]{5})\s*$", 1)) != null)
          {
            zip = zz;
            i = pm.End;
            end = i;
            continue;
          }
          bool keep = L == Land.Kr
            ? px.Has("^[가-힣0-9, -]{2,24}$") && px.Has("[동리가읍면]|아파트")
            : px.Cnt() < 16 && px.Has(L == Land.Jp ? jpMark : "(?:号|號|楼|樓|栋|座|室|层|门|区|期|旁|口|内|对面|大厦|大廈|小区)$")
              && !px.Has(@"[打请請不别別放写寫到原搬收叫要的了\x01，,]|备注");
          if (keep && outS.Length > 0)
          {
            outS += Gap(i) + pm.All;
            end = pm.End;
          }
          i = pm.End;
          if (outS.Length == 0) continue;
          if (!keep) end = Math.Max(end, i);
          continue;
        }
        if (c == ',' || c == '，' || c == '、')
        {
          if (outS.Length == 0)
          {
            i++;
            continue;
          }
          var wc = Rx.Find(s, @"\G[,，、]\s*(" + word + ")", false, i);
          var tc = wc?.G[1];
          if (wc == null || tc == null
              || !(tc.Has(strong)
                   || L != Land.Jp && L != Land.Kr
                      && tc.Has("(?:大厦|大廈|小区|小區|花园|花園|公寓|广场|廣場|中心|苑|[0-9A-Za-z一二三四五六七八九十]+(?:室|号|號|楼|樓|栋|棟|幢|层|層|单元|單元|座|户|门|房)|[" + HC + "A-Z][0-9]{2,5})$")
                      && !tc.Has("[放送寄打到了的在是我你他要请請收取]"))
              || Nameish(tc, L) || tc.Has("^[0-9]{5,}$") || tc.Cnt() >= 24)
          {
            var zc = Rx.Find(s, @"\G[,，] ?([0-9]{6})(?![0-9])", false, i);
            if (zc != null && L == Land.Zh)
            {
              zip = zc.G[1];
              end = zc.End;
            }
            break;
          }
          outS += L == Land.Kr ? ", " : c.ToString();
          i++;
          continue;
        }
        var w = Rx.Find(s, @"\G" + word, false, i);
        if (w == null) break;
        var t = w.All;
        if (outS.Length > 0)
        {
          string? digitsP = L switch { Land.Tw => "^[0-9]{3}(?:[0-9]{2,3})?$", Land.Zh => "^[0-9]{6}$", Land.Kr => "^[0-9]{5}$", _ => null };
          if (digitsP != null && t.Has(digitsP) && After(w.End, 3).Has(@"^\s*(?:$|[\n\x01-\x03,，])|^ *[^0-9\s]")
              && (L != Land.Tw || !After(w.End, 3).Has("^ ?[號号樓楼巷弄]")) && (L != Land.Kr || !outS.Has("[로길]$")))
          {
            if (zip == null) zip = t;
            i = w.End;
            end = i;
            continue;
          }
          bool village = L != Land.Jp && L != Land.Kr && Rx.Find(s, @"\G +[0-9]+ ?(?:号|號|组|組|栋|棟|幢|楼|樓|室|弄|单元|社)", false, w.End) != null;
          if (Nameish(t, L) && !village || L == Land.Kr && IsKo(t) && outS.Has("(?:[0-9]|층|호)$")) break;
          if (t.Has("^[0-9]{4}[级級届屆]|^(?:转|轉|收|电话|電話|手机|TEL|tel|Tel)$")) break;
          if (L == Land.Jp && t.Has("^" + H + "{1,3}$") && !t.Has("[階号棟館荘寮]$"))
          {
            var nj = Rx.Find(s, @"\G +([" + HC + KC + @"]{1,4})(?=$|[\s\x01-\x03])", false, w.End);
            if (nj != null && !nj.G[1]!.Has("ビル|階")) break;
          }
          if (!Addrish(t, L))
          {
            if (L == Land.Kr && t.Cnt() < 12 && Rx.Find(s, @"\G +" + word + " +(?:" + word + @" +)?[0-9]+(?:호|층|동)(?![가-힣])", false, w.End) != null)
            {
              outS += " " + t;
              i = w.End;
              end = i;
              n++;
              continue;
            }
            var nx = Rx.Find(s, @"\G +(" + word + ")", false, w.End);
            if (nx == null || !Addrish(nx.G[1]!, L) || !nx.G[1]!.Has("^[0-9A-Z]") || Nameish(nx.G[1]!, L) || t.Cnt() >= 12
                || t.Has("[请請谢謝不别別放写寫的了我您ㅋㅎ]|(?:시|요|에|은|는|は|を|に)$"))
              break;
          }
          if (t.Has("[请請谢謝您我]|^(?:放|送|别|別|不|勿|打|到|急|快递|快遞|周[一二三四五六日末]|週|工作日|白天|晚上|下午|上午|之前|旧|舊)|麻烦|备注|おねがい|お願い|주세요")) break;
        }
        if (L == Land.Zh)
        {
          var cut = Rx.Find(t,
            "(?<=[0-9号室楼层栋座])(?:和|或者?|以及|及|跟|、)?(?=(?:" + H + "{2,3}省|(?:北京|上海|天津|重庆|" + Gaz.cnCity + ")市)" + H + "{1,6}?(?<!校)[市区县])");
          if (cut != null)
          {
            outS += (outS.Length == 0 || outS.EndsWith(' ') ? "" : Gap(i)) + t.Substring(0, cut.Loc);
            end = i + cut.Loc;
            break;
          }
        }
        if (L != Land.Jp && L != Land.Kr)
        {
          var cut = Rx.Find(t, "(?<=[0-9号號室楼樓栋座层層户柜站])(?:就行|就好|就可以|即可|收$|" + DOING + "|谢谢|謝謝|麻烦|哈$|哦$|喔$|吧$|啦$|的$)");
          if (cut != null)
          {
            t = t.Substring(0, cut.Loc);
            outS += (outS.Length == 0 || outS.EndsWith(' ') ? "" : Gap(i)) + t;
            end = i + t.Length;
            break;
          }
        }
        if (names.Count == 0)
        {
          var g = Rx.Find(t, L == Land.Jp ? "(?<=[0-9階室号F])(" + jaName + ")$" : L == Land.Kr ? "(?!)" : "(?<=[0-9号號室楼樓栋座层層户])(" + zhName + ")$");
          if (g != null
              && (L == Land.Jp ? IsJa(g.All) : IsZh(g.All) && !g.All.Has("^[米楼樓路层單单门]|[东東西南北]$|[城园園苑里门門场場庄莊口内旁期院中心]$"))
              && After(w.End, 1).Has(@"^(?:$|[\n\x01 ,，])"))
          {
            names.Add((g.All, 65));
            t = t.Substring(0, g.Loc);
            outS += (outS.Length == 0 || outS.EndsWith(' ') ? "" : Gap(i)) + t;
            end = w.End;
            break;
          }
        }
        outS += (outS.Length == 0 || outS.EndsWith(' ') || outS.EndsWith(',') || outS.EndsWith('，') ? "" : Gap(i)) + t;
        i = w.End;
        end = i;
        n++;
      }
      return (outS.KTrim(), end, zip);
    }

    private string Gap(int i) => i > 0 && Before(i, 1).Has(@"[\s]") ? " " : "";

    private string? ZipBefore(int i, string p)
    {
      if (o.ContainsKey("邮编")) return null;
      var b = Before(i, 12);
      var m = Rx.Find(b, @"(?<![0-9A-Za-z-])[(（]?(" + p + @")[)）]?[ \n]*$");
      if (m == null) return null;
      int at = i - b.Length + m.Loc;
      Fill(at, m.Len, HIT);
      return m.G[1];
    }

    private int Leading(int i) => Rx.Find(s, @"\G[ \t]*", false, i)?.Len ?? 0;

    private static string Join(string?[] a, string sep) => string.Join(sep, a.Where(x => x != null));

    private bool Japan()
    {
      string X = "[" + HC + KC + "ヶケ]";
      var city = "(?:(?:" + Gaz.jpBig + ")市" + X + "{1,4}?区|(?:四日市|廿日市|野々市|八日市場|余市)[市町]|[" + HC + KC + "-[市区]]{1,5}郡[" + HC + KC + "-[市区]]{1,6}?[町村](?!町)|"
        + X + "{1,6}?市(?!市)(?:" + X + "{1,3}区)?|" + X + "{1,5}?区|" + X + "{1,6}?[町村])";
      jp = s.Has("[" + KC + "]|丁目|番地|〒|県|(?:" + Gaz.jpBig + ")市" + X + "{1,4}区") || (o.TryGetValue("邮编", out var z0) && z0.Has("^[0-9]{3}-[0-9]{4}$"))
        || (o.GetValueOrDefault("手机号") ?? "").Has("^0[789]0");
      var tokyo = "(?:" + X + "{1,4}?区|" + X + "{1,5}?市(?!市)|" + X + "{1,6}?[町村])";
      var P = new List<(string, bool)> { ("(東京都) ?(" + tokyo + ")", true), ("(" + Gaz.jpPref + ") ?(" + city + ")", true) };
      if (jp) P.Add(("(?<![" + HC + "])()((?:" + Gaz.jpBig + ")市(?:" + X + "{1,4}?区)?|(?:" + Gaz.jpWard + ")区)(?=" + X + ")", false));
      foreach (var (p, pref) in P)
      {
        foreach (var m in Rx.Finds(s, p))
        {
          var t = Tail(m.End, Land.Jp);
          if (!t.text.Has("[0-9一二三四五六七八九十]") || !(pref || t.text.Has("[0-9]-[0-9]|丁目|番|[町通]"))) continue;
          var z = ZipBefore(m.Loc, "[0-9]{3}-?[0-9]{4}");
          if (z != null) o["邮编"] = z;
          var head = m.All;
          Put(m.Loc, t.end, head + Gap(m.End + Leading(m.End)) + t.text,
            new (string, string?)[] { ("省", m.G[1]), ("市", m.G[2]), ("省市区", pref ? m.G[1]! + " " + m.G[2]! : null) }, t.text);
          return true;
        }
      }
      return false;
    }

    private bool Korea()
    {
      if (!s.Has("[가-힣]")) return false;
      const string si = "[가-힣]{1,5}(?:시|군|구)(?= )";
      var Ps = new[]
      {
        ("(?<![가-힣])(" + Gaz.krProv + ") +((?:" + si + " +){0,2})", false),
        ("(?<![가-힣])()((?:" + si + " +){1,2})", true),
      };
      foreach (var (p, must) in Ps)
      {
        foreach (var m in Rx.Finds(s, p))
        {
          var t = Tail(m.End, Land.Kr);
          if (!t.text.Has("[가-힣0-9](?:로|길)(?: ?[0-9]+(?:번)?길)? ?(?:지하 ?)?[0-9]|[동리가] (?:산 ?)?[0-9]|(?:아파트|[동리]) .*[0-9]+(?:동|호|번지)")
              || (must && !t.text.Has("(?:로|길|동|리|가) ?[0-9]")))
            continue;
          if (!o.ContainsKey("邮编"))
          {
            var z = t.zip ?? ZipBefore(m.Loc, "[0-9]{5}|[0-9]{3}-[0-9]{3}");
            if (z != null) o["邮编"] = z;
          }
          var city = m.G[2]!.KTrim();
          Put(m.Loc, t.end, string.Join(" ", new[] { m.G[1]!, city, t.text }.Where(x => x.Length > 0)),
            new (string, string?)[] { ("省", m.G[1]), ("市", city), ("省市区", city.Length == 0 || m.G[1]!.Length == 0 ? null : m.G[1]! + " " + city) }, t.text);
          var zm = Rx.Find(After(t.end, 12), @"^\s*[(（]?(?:우 ?[:：]? ?)?([0-9]{5})(?![0-9-])");
          if (!o.ContainsKey("邮编") && zm != null)
          {
            o["邮编"] = zm.G[1]!;
            Fill(t.end, zm.Len, HIT);
          }
          return true;
        }
      }
      return false;
    }

    private bool Taiwan()
    {
      var dist = "(?:[前平左]鎮[區区]|新市[區区]|" + H + "{1,3}?[區区鄉乡鎮镇市])";
      foreach (var m in Rx.Finds(s, "(" + Gaz.twCounty + ") ?(" + dist + ")|(?<!" + H + ")(" + Gaz.twBare + ")(" + H + "{1,2}?[區区])"))
      {
        var t = Tail(m.End, Land.Tw);
        var P = m.G[1] ?? m.G[3]!;
        var D = m.G[2] ?? m.G[4]!;
        if (!t.text.Has("[0-9一二三四五六七八九十]+ ?(?:之[0-9]+)?(?:號|号|巷|弄|鄰|樓|楼|段)|[0-9]")) continue;
        if (!o.ContainsKey("邮编"))
        {
          var z = ZipBefore(m.Loc, "[0-9]{3}(?:[0-9]{2,3})?") ?? t.zip;
          if (z != null) o["邮编"] = z;
        }
        Put(m.Loc, t.end, m.All + t.text,
          new (string, string?)[] { ("省", P), ("区", D), ("市", P.EndsWith('市') ? P : D), ("省市区", P + " " + D) }, t.text);
        return true;
      }
      foreach (var m in Rx.Finds(s, "(?<!" + H + ")((?:竹北|苗栗|頭份|彰化|員林|南投|斗六|太保|朴子|屏東|宜蘭|花蓮|[台臺]東|馬公)市)"))
      {
        var t = Tail(m.End, Land.Tw);
        if (!t.text.Has("[0-9]+ ?(?:之[0-9]+)?(?:號|号|巷|弄)")) continue;
        if (!o.ContainsKey("邮编"))
        {
          var z = ZipBefore(m.Loc, "[0-9]{3}(?:[0-9]{2,3})?") ?? t.zip;
          if (z != null) o["邮编"] = z;
        }
        Put(m.Loc, t.end, m.All + t.text, new (string, string?)[] { ("区", m.All), ("市", m.All) }, t.text);
        return true;
      }
      return false;
    }

    private bool China()
    {
      const string N = NOTPLACE;
      const string sp = @"[ ,，\x01-\x03]*";
      var city = "(?:(?:" + Gaz.cnCity + ")(?:市(?!场)|地区|盟|" + H + "{0,10}?自治州|州(?![路街大市]))|(?:" + Gaz.cnCity + ")(?![市县区州])" + N + ")";
      var start = "(?:(?<!" + H + ")|(?<=[在到寄是]))(?:" + Gaz.cnDistName + ")区(?=" + H + ")|" + Gaz.cnProv + N + "|" + Gaz.cnMuni + "(?!市)" + N + "|" + city
        + "|(?:" + Gaz.cnCounty + ")市(?![场区])|(?<![" + HC + "])(?!中[国國])" + H + "{2,4}?(?:省|自治区)(?=" + H + "{2,5}市)|(?<![" + HC + "])(?!中[国國])["
        + HC + "-[址到是在寄]]{2,4}?市(?=" + H + "{1,4}[区县])";
      foreach (var m in Rx.Finds(s, start))
      {
        int at = m.Loc;
        string? prov = null, town = null, area = null;
        int sure = 0;
        string? eat(string p)
        {
          var x = Rx.Find(s, @"\G" + sp + "(" + p + ")", false, at);
          if (x == null) return null;
          at = x.End;
          return x.G[1];
        }
        var p0 = eat(Gaz.cnProv + N + "|" + H + "{2,4}?(?:省|自治区)(?=" + sp + H + "{2,5}市)");
        if (p0 != null)
        {
          prov = p0;
          if (p0.EndsWith('省') || p0.EndsWith('区')) sure++;
        }
        if (prov == null)
        {
          var c = eat(Gaz.cnMuni + "(?!市)" + N);
          if (c != null)
          {
            prov = c;
            town = c;
            if (c.EndsWith('市')) sure++;
            var c2 = eat(Pfx(c, 2) + "市");
            if (c2 != null) town = c2;
            eat("市辖区|县(?=" + H + "{2,4}[县区])");
          }
        }
        if (town == null)
        {
          bool county = Rx.Find(s, @"\G" + sp + "(?:" + Gaz.cnCounty + ")市", false, at) != null;
          bool sub = Rx.Find(s, @"\G" + sp + "(?:" + Gaz.cnCounty + ")市" + sp + H + "{1,4}?(?<![小社园校])区(?!" + H + "?[0-9])", false, at) != null;
          if (!county || sub || Rx.Find(s, @"\G" + sp + "(?:" + Gaz.cnCity + ")市", false, at) != null)
          {
            var c = eat(city + "|" + H + "{2,4}?市(?=" + sp + H + "{1,5}[区县市])"
              + (prov != null && prov.EndsWith('省') ? "|" + H + "{2,5}?市(?!" + H + "?[场])" : ""));
            if (c != null)
            {
              town = c;
              if (c.EndsWith('市') || c.EndsWith('州') || c.EndsWith('盟') || c.EndsWith("地区", StringComparison.Ordinal)) sure++;
            }
          }
        }
        if (town != null)
        {
          var bare = town.Swap("市$", "");
          if (Gaz.cnDistAll.TryGetValue(bare, out var a))
          {
            var d = eat("(?:" + a + ")(?![区县市])(?:新区)?" + N);
            if (d != null) area = d;
          }
        }
        if (area == null)
        {
          var d = eat(town == null ? "(?:" + Gaz.cnCounty + ")市|(?:" + Gaz.cnDistName + ")区|" + dist : dist);
          if (d != null && (town != null || prov != null || d.EndsWith('市') || d.Has("^(?:" + Gaz.cnDistName + ")区$")))
          {
            area = d;
            sure++;
          }
        }
        if (area == null && (prov != null || town != null))
        {
          var d = eat("(?:" + Gaz.cnCounty + ")(?![区县市])" + N + "(?=" + H + ")");
          if (d != null) area = d;
        }
        if (prov == null && town == null && area == null) continue;
        int levels = new[] { prov, town == prov ? null : town, area }.Count(x => x != null);
        int headEnd = at;
        var t = Tail(at, Land.Zh);
        bool hasDoor = t.text.Has(
          "[0-9一二三四五六七八九十百]+ ?(?:[-之][0-9]+)?(?:号|號|弄|栋|幢|楼|室|层|单元|座|组|米|巷|户|档|铺|社|队)(?!线|方案|选手)|[0-9A-Za-z]-?[0-9]{2,}$|[A-Z][0-9]+(?:-[0-9]+)?|[路街道巷村] ?[0-9]+");
        bool hasPlace = t.text.Has("(?:路|街|道|巷|村|镇|乡|小区|大厦|广场|花园|公寓|苑|园区|交叉口|学校|大学|医院)(?:$|[" + HC + " ])");
        var region = s.Substring(m.Loc, headEnd - m.Loc);
        bool labelled = Before(m.Loc, 1).Has(@"\x02");
        if (hasDoor && (sure > 0 || levels > 1 || t.text.Has("^" + H + "{1,10}?(?:路|街|道|巷|弄|村|小区)[^0-9]{0,8}[0-9]"))
            || hasPlace && !hasDoor && sure > 1 && t.text.Cnt() > 3 && !t.text.Has("[的了我]|集散|转运|中转"))
        {
          if (!o.ContainsKey("邮编"))
          {
            var z = t.zip ?? ZipBefore(m.Loc, "[0-9]{6}");
            if (z != null) o["邮编"] = z;
          }
          Put(m.Loc, t.end, Tidy(region.Swap("[,，]", "")) + Gap(headEnd + Leading(headEnd)) + t.text,
            new (string, string?)[] { ("省", prov), ("市", town), ("区", area), ("省市区", town == null ? null : Join(new[] { prov, town, area }, " ")) }, t.text);
          if (t.text.Length == 0) o.Remove("地址");
          return true;
        }
        if ((t.text.Length == 0 || labelled) && levels > 1 && sure > 1 && (labelled || s.KTrim().Cnt() == region.KTrim().Cnt()))
        {
          Put(m.Loc, headEnd, region,
            new (string, string?)[] { ("省", prov), ("市", town), ("区", area), ("省市区", town == null ? null : Join(new[] { prov, town, area }, " ")) }, "");
          return true;
        }
      }
      return false;
    }

    private bool HongKong()
    {
      foreach (var m in Rx.Finds(s, "(?:" + Gaz.hkArea + "|" + Gaz.hkPlace + ")"))
      {
        var t = Tail(m.Loc, Land.Hk);
        if (!t.text.Has("[0-9]+ ?[A-Z]?(?:號|号|樓|楼|室|座|地下|字樓)") || !t.text.Has("道|街|路|邨|苑|里|徑|圍|村|城|閣|大廈|大厦|廣場|中心|花園")) continue;
        Put(m.Loc, t.end, t.text, Array.Empty<(string, string?)>(), t.text);
        o.Remove("详细地址");
        return true;
      }
      if (s.Has(@"\b(?:Kowloon|Hong Kong|New Territories|N\.?T\.?|KLN|HK)\b", true)) return HkEnglish();
      return false;
    }

    private bool Street()
    {
      const string HH = "[" + HC + "-[的了我你他是在到寄送从]]";
      foreach (var m in Rx.Finds(s, "(?<=^|" + B + "|[在到寄送是])" + HH + "{1,12}?(?:路|街|大道|巷|弄|胡同|村|镇|小区|大厦|花园|公寓)"))
      {
        var t = Tail(m.Loc, Land.Zh);
        if (!t.text.Has("(?:路|街|道|巷|弄|胡同|村|镇|小区|大厦|花园|公寓)[^，。]{0,12}?[0-9]+(?:-[0-9]+)? ?(?:号(?!线|方案)|弄|栋|幢|楼|室|单元|座)") || t.text.Cnt() >= 60
            || After(t.end, 4).Has("^ ?" + DOING))
          continue;
        Put(m.Loc, t.end, t.text, Array.Empty<(string, string?)>(), t.text);
        return true;
      }
      return false;
    }
  }
}

public static partial class Know
{
  private sealed partial class Reader
  {
    private readonly record struct Part(string T, int Loc, int Len);
    private int PEnd(Part p) => p.Loc + p.Len;

    private bool AddrPart(string p) =>
      p.Has(door, true)
      && (p.Has("^(?:" + door + ")", true) || p.Has(@"\b" + Gaz.street + @"\b", true) || p.Has(@"\b" + Gaz.unit + @"\b|p\.? ?o\.? ?box", true));

    private List<Part> PartsBefore(int at)
    {
      int cut = 0;
      foreach (var m in Rx.Finds(s, @"[\x01-\x03|;]|\n[ \t]*\n")) if (m.End <= at) cut = m.End;
      var pre = s.Substring(cut, at - cut);
      var res = new List<Part>();
      foreach (var m in Rx.Finds(pre, @"(?:(?! [-–—] )[^,\n])+"))
      {
        var k = Rx.Find(m.All, @"[^\s–—-].*[^\s–—-]|[^\s–—-]");
        if (k == null) continue;
        res.Add(new Part(k.All, cut + m.Loc + k.Loc, k.Len));
      }
      return res;
    }

    private int? StreetStart(List<Part> P, bool noNumber = false)
    {
      int k = -1;
      for (int i = P.Count - 1; i >= 0; i--) if (AddrPart(P[i].T)) { k = i; break; }
      if (k < 0 && noNumber)
        for (int i = P.Count - 1; i >= 0; i--) if (P[i].T.Has(@"\b" + Gaz.street + "$", true) || P[i].T.Has(isHouse)) { k = i; break; }
      if (k < 0) return null;
      bool between(int i) => i > 1 && AddrPart(P[i - 2].T) && P[i - 2].T.Has("^(?:" + door + ")", true) && !IsCompany(P[i - 1].T);
      while (k > 0 && (AddrPart(P[k - 1].T) || P[k - 1].T.Has(isHouse) || between(k))) k--;
      return P[k].Loc + (Rx.Find(P[k].T, door, true)?.Loc ?? 0);
    }

    private ((int loc, int len) street, (int loc, int len) city)? SplitCity(Part p)
    {
      const string dir = @"(?: (?:N|S|E|W|NE|NW|SE|SW|O)\b\.?)?";
      string unit = @"(?:,? *(?:#|(?:" + Gaz.unit + @")\b\.? ?#?)[0-9a-z-]+)*";
      const string qc = "(?:Montr[ée]al|Qu[ée]bec|Laval|Gatineau|Longueuil|Sherbrooke|L[ée]vis|Trois-Rivi[èe]res|Ottawa|Saguenay|Terrebonne|Brossard)";
      var m = Rx.Find(p.T, @"^(.*?[0-9]+ ?(?:bis |ter )?(?:rue|boul\.?|boulevard|avenue|av\.|chemin|rang|route|place|côte) .+?) +(" + qc + ")$", true)
        ?? Rx.Find(p.T,
          @"^(.*?[0-9]+ (?:rue|boul\.?|boulevard|avenue|av\.|chemin|rang|route|place|côte) [^0-9]+?(?: (?:Est|Ouest|Nord|Sud|[EONS])\b\.?" + unit
          + @"|(?:,? *(?:#|(?:" + Gaz.unit + @")\b\.? ?#?)[0-9a-z-]+)+)) +([^0-9]{2,30})$", true);
      if (m != null) return ((p.Loc + m.GL[1], m.GN[1]), (p.Loc + m.GL[2], m.GN[2]));
      m = Rx.Find(p.T, @"^(.*?[0-9].*?(?:\b" + Gaz.street + @"\b\.?(?! (?:" + Gaz.street + @")\b)" + dir + unit + @"|p\.? ?o\.? ?box [0-9]+)) +([^0-9]{2,40})$", true);
      if (m == null) return null;
      return ((p.Loc + m.GL[1], m.GN[1]), (p.Loc + m.GL[2], m.GN[2]));
    }

    private string Flat(int a, int b) =>
      s.Substring(a, b - a).Swap(@"\s*,?\s*\n\s*", ", ").Swap(" +", " ").Trim(' ', ',', '-', '–', '—', '\n');

    private void Western()
    {
      const string zipUS = "[0-9]{5}(?:-[0-9]{4})?";
      const string zipCA = "[A-Z][0-9][A-Z][ -]?[0-9][A-Z][0-9]";
      const string zipGB = "[A-Z]{1,2}[0-9][A-Z0-9]? ?[0-9][A-Z]{2}";
      var Ps = new (string, bool)[]
      {
        (@"(?<=[\s,(])(" + Gaz.usFull + "|" + Gaz.usAbbr + @")\b\.?,?(?:\s*(?:USA|United States),?)?\s+\(?(" + zipUS + @")(?![0-9-])\)?", true),
        (@"(?<=[\s,(])\(?(" + Gaz.caProv + @")\)?,?\s+(" + zipCA + @")\b", true),
        (@"(?<=[\s,(])(NSW|VIC|QLD|WA|SA|TAS|NT|ACT|New South Wales|Victoria|Queensland|South Australia|Western Australia|Tasmania)\.?,?\s+([0-9]{4})(?![0-9])", true),
        (@"(?<=,)\s*(" + Gaz.usAbbr + "|" + Gaz.usFull + @")()(?=\s*(?:$|[\x01-\x03,.]))", false),
      };
      foreach (var (p, ci) in Ps)
        foreach (var m in Rx.Finds(s, p, ci))
          if (State(m))
          {
            Country();
            return;
          }
      foreach (var m in Rx.Finds(s, @"\b(" + zipGB + @"|(?:[AC-FHKNPRTV-Y][0-9]{2}|D6W) ?(?=[A-Z0-9]*[0-9])[0-9AC-FHKNPRTV-Y]{4})\b", true))
        if (Britain(m))
        {
          Country();
          return;
        }
      if (Romaji() || Pinyin() || Singapore() || Europe())
      {
        Country();
        return;
      }
      if (HkEnglish()) return;
      foreach (var m in Rx.Finds(s,
        @"(?<=^|[\n\x01-\x03,;|])[ \t]*([0-9]{1,5}[A-Za-z]?(?: [\p{Lu}0-9][\p{L}0-9'’.]*){1,4}? " + Gaz.street + @"\b\.?(?:,? (?:#|(?:" + Gaz.unit
        + @")\b\.? ?)[0-9A-Za-z-]+)?)(?=$|[\n\x01-\x03,;|])", true))
      {
        var a = m.G[1]!;
        if (!(a.Has("[A-Z]") || a.Has(@"^[0-9]+ \S+ \S+$"))) continue;
        Put(m.Loc, m.End, a, Array.Empty<(string, string?)>(), a);
        return;
      }
    }

    private void Country()
    {
      foreach (var m in Rx.Finds(s,
        @"(?<=\x01)[ ,.]*\n?[ ]*(?:USA|U\.S\.A\.|United States(?: of America)?|UK|United Kingdom|England|Scotland|Wales|N\.? Ireland|Northern Ireland|Ireland|Canada|Australia|Japan|South Korea|Korea|China|Deutschland|Germany|France|Singapore)\b"))
        Fill(m, HIT);
    }

    private bool State(M m)
    {
      var P = PartsBefore(m.Loc);
      if (P.Count == 0) return false;
      var last = P[^1];
      string city = "";
      int end = PEnd(last);
      if (!last.T.Has("[0-9]") && P.Count > 1 && last.T.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length < 5)
      {
        city = last.T;
        P.RemoveAt(P.Count - 1);
        end = PEnd(P[^1]);
      }
      else
      {
        var c = SplitCity(last);
        if (c != null)
        {
          city = s.Substring(c.Value.city.loc, c.Value.city.len);
          end = c.Value.street.loc + c.Value.street.len;
        }
      }
      city = city.Swap("^(?:in|at) ", "");
      if (city.Length == 0 || city.Has("[" + HC + "]")) return false;
      var a = StreetStart(P);
      if (a == null || a.Value >= end) return false;
      var zip = m.G[2] ?? "";
      int stEnd = m.GL[1] + m.GN[1];
      if (zip.Length > 0) o["邮编"] = zip;
      Put(a.Value, m.End, Flat(a.Value, stEnd).Swap("[()]", ""), new (string, string?)[] { ("省", m.G[1]), ("市", city) }, Flat(a.Value, end));
      return true;
    }

    private bool Britain(M m)
    {
      var P = PartsBefore(m.Loc);
      if (P.Count == 0) return false;
      int end0 = PEnd(P[^1]);
      string city = "";
      int end = end0;
      void pop()
      {
        var l = P[^1];
        P.RemoveAt(P.Count - 1);
        city = l.T;
        end = P.Count > 0 ? PEnd(P[^1]) : l.Loc;
      }
      if (P.Count > 2 && P[^1].T.Has("^" + Gaz.gbCounty + "$") && !P[^1].T.Has("^" + Gaz.gbCity + "$") && !P[P.Count - 2].T.Has("[0-9]")) P.RemoveAt(P.Count - 1);
      if (P.Count > 1 && (!P[^1].T.Has("[0-9]") || P[^1].T.Has("^Dublin [0-9]+W?$")))
      {
        pop();
      }
      else
      {
        var c = SplitCity(P[^1]);
        if (c != null)
        {
          var tail = s.Substring(c.Value.city.loc, c.Value.city.len);
          var k = Rx.Find(tail, "(?:^| )(" + Gaz.gbCity + ")$", true);
          if (k != null)
          {
            city = k.G[1]!;
            end = c.Value.city.loc + k.GL[1];
          }
          else
          {
            city = tail;
            end = c.Value.street.loc + c.Value.street.len;
          }
        }
      }
      var a = StreetStart(P, true);
      if (a == null || a.Value >= end) return false;
      o["邮编"] = m.G[1]!;
      if (city.Length == 0)
      {
        var cc = Rx.Find(s, @"\G,? ?(" + Gaz.gbCity + @")\b", false, m.End);
        if (cc != null)
        {
          Put(a.Value, cc.End, Flat(a.Value, end0) + ", " + cc.G[1]!, new (string, string?)[] { ("市", cc.G[1]) }, Flat(a.Value, end));
          return true;
        }
      }
      Put(a.Value, m.End, Flat(a.Value, end0), new (string, string?)[] { ("市", city) }, Flat(a.Value, end));
      return true;
    }

    private bool Romaji()
    {
      const string u = @"\p{Lu}[\p{L}']+-(?:ku|shi|gun|cho|machi|gu|si)";
      var m = Rx.Find(s, "(" + u + "(?:,? " + u + @")*),? +(\p{Lu}\p{L}+(?:-(?:to|fu|ken|do))?)(?:,? +([0-9]{3}-?[0-9]{4}|[0-9]{5})(?![0-9]))?");
      if (m == null) return false;
      var P = PartsBefore(m.Loc);
      var a = StreetStart(P);
      if (a == null || P.Count == 0) return false;
      var l = P[^1];
      if (m.G[3] != null) o["邮编"] = m.G[3]!;
      Put(a.Value, m.End, Flat(a.Value, m.GL[2] + m.GN[2]), new (string, string?)[] { ("省", m.G[2]), ("市", m.G[1]) }, Flat(a.Value, PEnd(l)));
      return true;
    }

    private bool Pinyin()
    {
      const string prov =
        "(?:Beijing|Shanghai|Tianjin|Chongqing|Hebei|Shanxi|Liaoning|Jilin|Heilongjiang|Jiangsu|Zhejiang|Anhui|Fujian|Jiangxi|Shandong|Henan|Hubei|Hunan|Guangdong|Hainan|Sichuan|Guizhou|Yunnan|Shaanxi|Gansu|Qinghai|Inner Mongolia|Guangxi|Ningxia|Xinjiang|Tibet)";
      var m = Rx.Find(s,
        @"(\p{Lu}\p{L}+(?: \p{L}+)? (?:District|County|New Area)),\s*(\p{Lu}\p{L}+(?:'\p{L}+)?(?: City)?)(?:,\s*(" + prov + @"(?: Province)?))?,?\s*([0-9]{6})?(?![0-9])");
      if (m == null) return false;
      var P = PartsBefore(m.Loc);
      var a = StreetStart(P);
      if (a == null || P.Count == 0) return false;
      var l = P[^1];
      if (m.G[4] != null) o["邮编"] = m.G[4]!;
      bool muni = m.G[2]!.Has("^(?:Beijing|Shanghai|Tianjin|Chongqing)");
      int eLoc = m.GL[3] == -1 ? m.GL[2] : m.GL[3];
      int eLen = m.GL[3] == -1 ? m.GN[2] : m.GN[3];
      Put(a.Value, m.End, Flat(a.Value, eLoc + eLen),
        new (string, string?)[] { ("区", m.G[1]), ("市", m.G[2]), ("省", m.G[3] ?? (muni ? m.G[2] : null)) }, Flat(a.Value, PEnd(l)));
      return true;
    }

    private bool Singapore()
    {
      var m = Rx.Find(s, @"(?:,? *\bSingapore|\bS)\s?\(?([0-9]{6})\)?(?![0-9])", true);
      if (m == null) return false;
      var P = PartsBefore(m.Loc);
      var a = StreetStart(P);
      if (a == null || P.Count == 0) return false;
      var l = P[^1];
      o["邮编"] = m.G[1]!;
      var d = Flat(a.Value, PEnd(l));
      Put(a.Value, m.End, d, Array.Empty<(string, string?)>(), d);
      return true;
    }

    private bool HkEnglish()
    {
      var ms = Rx.Finds(s, @"\b(?:Kowloon|Hong Kong|New Territories|N\.T\.|KLN|HK|Macau)\b(?:,? (?:Hong Kong|HK)\b)?", true);
      ms.Reverse();
      foreach (var m in ms)
      {
        var P = PartsBefore(m.Loc);
        if (!P.Any(x => x.T.Has(@"\b" + Gaz.street + @"\b|^[0-9]+/F\b", true))) continue;
        var a = StreetStart(P);
        if (a == null) continue;
        Put(a.Value, m.End, Flat(a.Value, m.End), Array.Empty<(string, string?)>(), Flat(a.Value, m.End));
        o.Remove("详细地址");
        return true;
      }
      return false;
    }

    private bool Europe()
    {
      const string w = @"(?:St\. ?)?\p{Lu}[\p{L}'’-]+";
      const string kind = @"rue|avenue|av\.?|bd\.?|boulevard|place|pl\.|chemin|all[ée]e|impasse|quai|cours|route|square|passage|faubourg|villa|sentier|esplanade";
      const string inline =
        @"(?:\b[0-9]+ ?(?:bis |ter |quater )?(?:" + kind + @") [^0-9]{2,40}|\b\p{Lu}[\p{L}.-]*(?:stra(?:ß|ss)e|str\.|weg|platz|allee|gasse|ring|damm|ufer|markt) [0-9]+ ?[a-z]?)$";
      foreach (var m in Rx.Finds(s,
        @"(?<=^|[,\n]|[-–—] | )[ \t]*(?:[A-Z]{1,2}-)?([0-9]{5}|[0-9]{4}(?: ?[A-Z]{2}(?= ))?) +(" + w
        + @"(?:(?: (?:am|an der|im|in|de|de la|la|le|les|sur|sous|du|des|del|di|aan den))? " + w + @"|[/-]" + w + ")*)"))
      {
        var P = PartsBefore(m.Loc);
        bool ok(string p) =>
          p.Has("^[0-9]+ ?(?:bis|ter|quater|[a-z](?= ))?,? ?(?:" + kind + @")\b", true)
          || p.Has(@"^\p{L}[\p{L}.'’ -]*[\p{L}.] ?[0-9]+ ?[a-z]?(?: ?[-/+] ?[0-9]+ ?[a-z]?)*$") && !p.Has(@"^(?:tel|fax|nr|no)\b", true);
        if (P.Count == 0) continue;
        var l = P[^1];
        int from;
        int kk = -1;
        for (int i = Math.Max(0, P.Count - 4); i < P.Count; i++) if (ok(P[i].T)) { kk = i; break; }
        var q = Rx.Find(l.T, inline);
        if (q != null)
        {
          from = l.Loc + q.Loc;
          if (kk >= 0) from = Math.Min(from, P[kk].Loc);
        }
        else if (kk >= 0 && !Before(m.GL[1], 2).Has(@"[^,\n–—-] $"))
        {
          from = P[kk].Loc;
        }
        else
        {
          continue;
        }
        var city = m.G[2]!.Swap(
          @",? (?:Deutschland|Germany|France|Italia|Italy|España|Spain|Österreich|Austria|Schweiz|Switzerland|Nederland|Netherlands|Belgique|Cedex)$", "");
        var d = Flat(from, PEnd(l));
        o["邮编"] = m.G[1]!;
        Put(from, m.End, d + ", " + city, new (string, string?)[] { ("市", city) }, d);
        return true;
      }
      var nz = Rx.Find(s,
        @"(?<=[,\n])[ \t]*(Auckland|Wellington|Christchurch|Hamilton|Dunedin|Tauranga|Queenstown|Napier|Nelson|Rotorua|Palmerston North) +([0-9]{4})(?![0-9])");
      if (nz != null)
      {
        var P = PartsBefore(nz.Loc);
        var a = StreetStart(P);
        if (a == null || P.Count == 0) return false;
        var l = P[^1];
        var d = Flat(a.Value, PEnd(l));
        o["邮编"] = nz.G[2]!;
        Put(a.Value, nz.End, d + ", " + nz.G[1]!, new (string, string?)[] { ("市", nz.G[1]) }, d);
        return true;
      }
      return false;
    }

    private void People(string whole)
    {
      var text = s;
      bool proof = new[] { "手机号", "地址", "邮箱", "公司", "身份证", "省", "假名" }.Any(k => o.ContainsKey(k));
      jp = jp || text.Has("[" + KC + "]") || (o.TryGetValue("地址", out var a0) && a0.Has("^" + Gaz.jpPref))
        || (o.TryGetValue("邮编", out var z0) && z0.Has("^[0-9]{3}-[0-9]{4}$")) || (o.TryGetValue("手机号", out var p0) && p0.Has("^0[789]0"));
      var left = new List<string>();
      string? lineName = null;
      foreach (var m in Rx.Finds(s, @"(?:(?! [-–—] |(?<=\p{Ll}{2})\. )[^\x01-\x03\n\t,，;；|/。!！?？、()（）【】\[\]""“”「」:：~～—–])+"))
      {
        var f = m.All.Trim(' ', '.', '-', '·');
        f = f.Swap(@"^[0-9]{1,2}[.)] ?", "").Swap(TITLE, "").KTrim();
        if (f.Length == 0 || f.Has("^御中$")) continue;
        left.Add(f);
        if (jp && !o.ContainsKey("假名"))
        {
          var kana = f.Grab(@"(?:^|(?<= ))[" + KATA + @"ー]{2,6} [" + KATA + @"ー]{2,6}(?=$| )");
          if (kana != null)
          {
            o["假名"] = kana;
            f = f.Replace(kana, "").KTrim();
            if (f.Length == 0) continue;
          }
        }
        var Lt = Before(m.Loc, 40).Swap("[ ]+$", "");
        var Rt = After(m.End, 40).Swap("^[ ]+", "");
        bool hitL = Lt.EndsWith(HIT, StringComparison.Ordinal);
        bool hitR = Rt.StartsWith(HIT, StringComparison.Ordinal);
        bool line = (Lt.Length == 0 || Lt.EndsWith('\n')) && (Rt.Length == 0 || Rt.StartsWith('\n'));
        bool first = left.Count == 1;
        int near = (hitL || hitR ? 10
                    : line && (Lt.Trim().EndsWith(HIT, StringComparison.Ordinal) || Rt.Trim().StartsWith(HIT, StringComparison.Ordinal)) ? 7 : 0)
                   + (line ? 6 : 0) + (first ? 3 : 0);
        if (!(proof || f == whole && (!f.Has("^[A-Za-z]") || f.Has("^(?:" + Gaz.given + @")\b")))) continue;
        if ((line || first) && f.Has("^[A-Z]{2,}$") && proof)
        {
          var g = Rx.Find(s, @"\G, (\p{Lu}\p{Ll}+(?: \p{Lu}\p{Ll}+)?)(?=\s*(?:\n|\x01|$))", false, m.End);
          if (g != null)
          {
            o["姓"] = f;
            o["名"] = g.G[1]!;
            names.Add((g.G[1]! + " " + f, 60));
            continue;
          }
        }
        if (IsName(f))
        {
          int sc = 40 + near;
          if (line && lineName != null && Before(m.Loc, 60).Has(Regex.Escape(lineName) + @"\s*\n\s*$")) sc = 0;
          else if (line) lineName = f;
          names.Add((f, sc));
          continue;
        }
        if (f.Has("^[" + Gaz.zhSingle + "] " + H + "{1,2}$") && near > 0)
        {
          names.Add((f, 36 + near));
          continue;
        }
        if (near > 9 && o.TryGetValue("地址", out var ad) && ad.Has("[가-힣]"))
        {
          var x = f.Grab("(?:^| )(" + Gaz.krSur + "[가-힣])$", 1);
          if (x != null && (hitR || f == x) && !x.Has("[로길동리층호집점시군구]$")
              && !new[] { "이름", "주소", "연락", "전화", "성함", "문의", "안내", "배송", "우편", "공동", "정문" }.Contains(x))
          {
            names.Add((x, 26 + near));
            continue;
          }
        }
        if (jp && f.Has("^" + H + "{1,4} [" + HC + KC + "]{1,4}$") && near > 0 && !f.Has("担当|役所|大学|病院|[部課室店階号社]$|(?:営業|本社|支店|受付)|[部科課方] "))
        {
          names.Add((f, 36 + near));
          continue;
        }
        if (jp && (hitL || hitR || line) && f.Has("^(?:" + H + "{3,5}|" + H + "{1,3}[" + HIRA + "]{2,4})$")
            && !f.Has("[部課室店階号社様館駅口市区町村]$|番|御中|営業|会社|不在|配達|希望|時間|お|は|を|に|の"))
        {
          names.Add((f, 24 + near));
          continue;
        }
        if ((line || hitL || hitR) && f.Has("^[A-Z][A-Z'’-]+(?: [A-Z]\\.?)?(?: [A-Z][A-Z'’-]+){1,2}$") && !f.Has(westBad, true))
        {
          names.Add((f, 36 + near));
          continue;
        }
        if (hitR && first && !text.Has("[A-Z]") && f.Has("^[a-z'-]+(?: [a-z'-]+){1,2}$") && !f.Has(westBad, true)
            && !f.Has(@"\b(?:send|it|my|is|the|at|for|in|on|and|here|ship|pls)\b"))
        {
          names.Add((f, 38 + near));
          continue;
        }
        var W = f.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (W.Length <= 1) continue;
        bool one(string w) => w.Cnt() > 1 && (IsZh(w) || IsKo(w) || IsJa(w) || jp && w.Has("^(?:" + Gaz.jpSur + ")$") && w.Cnt() > 1);
        if ((hitR || line || Rt.Length == 0) && one(W[^1]))
        {
          names.Add((W[^1], 31 + near));
          continue;
        }
        if (hitL && one(W[0]))
        {
          names.Add((W[0], 31 + near));
          continue;
        }
        var zhs = W.Where(w => w.Cnt() > 1 && (IsZh(w) || IsKo(w) || !w.Contains(' ') && IsJa(w))).ToList();
        if (zhs.Count == 1 && (hitL && W[0] == zhs[0] || hitR && W[^1] == zhs[0] || line && W[0] == zhs[0] || first && W[0] == zhs[0]))
        {
          names.Add((zhs[0], 30 + near));
          continue;
        }
        var jx = f.Grab("^(" + jaName + ")(?= )") ?? f.Grab("(?<= )(" + jaName + ")$");
        if (jx != null && IsJa(jx) && (hitL && f.StartsWith(jx, StringComparison.Ordinal) || hitR && f.EndsWith(jx, StringComparison.Ordinal) || first && f.StartsWith(jx, StringComparison.Ordinal)))
        {
          names.Add((jx, 28 + near));
          continue;
        }
        string? wx;
        if (hitR && (wx = f.Grab(@"(?:^|(?<= ))" + westName + "$")) != null && IsWest(wx))
          names.Add((wx, 26 + near));
        else if (hitL && (wx = f.Grab("^" + westName + "(?=$| )")) != null && IsWest(wx))
          names.Add((wx, 24 + near));
      }
      if (names.Count == 0 && o.ContainsKey("手机号") && o.ContainsKey("地址") && left.Count == 1 && left[0].Has("^" + H + "{2,4}$")
          && !NOTNAME.Contains(left[0]) && !left[0].Has(badTail))
        names.Add((left[0], 20));
      if (!proof && whole.Cnt() > 12) names.RemoveAll(x => x.S < 80);
      int bi = -1;
      for (int i = 0; i < names.Count; i++) if (bi < 0 || names[i].S > names[bi].S) bi = i;
      if (bi < 0) return;
      var n = names[bi].T;
      n = n.Swap("(?<=.)(?:様|さま)$", "").Swap("(?<=..)(?:先生|女士)$", "")
        .Swap("^(?:找|联系|聯繫|联络|聯絡|给|給)(?=" + H + "{2,4}$)", "")
        .Swap(@",? (?:Jr|Sr)\.?$| I{2,3}$", "").KTrim();
      if (n.Length == 0) return;
      o["姓名"] = n;
      SplitName(n);
    }

    private void SplitName(string n)
    {
      if (o.ContainsKey("姓") || o.ContainsKey("名")) return;
      void set(string a, string b)
      {
        if (a.Length > 0) o["姓"] = a;
        if (b.Length > 0) o["名"] = b;
      }
      var W = n.Split(' ', StringSplitOptions.RemoveEmptyEntries);
      if (n.Has(@"^[\p{L}'’. -]+$") && !n.Has("[" + HC + KC + "가-힣]"))
      {
        if (W.Length <= 1 || (o.GetValueOrDefault("手机号") ?? "").Has(@"^(?:\(?\+?(?:65|85[23]|886|82)\b|1[3-9][0-9]{9}$|[2-9][0-9]{3} ?[0-9]{4}$)")
            || (o.GetValueOrDefault("地址") ?? "").Has("[" + HC + @"가-힣]|-(?:gu|daero|ro)\b"))
          return;
        var particles = new[] { "van", "von", "de", "der", "da", "del", "di", "la", "le", "bin", "al" };
        int p = W.Length - 1;
        for (int j = 1; j < W.Length; j++) if (particles.Contains(W[j].ToLowerInvariant())) { p = j; break; }
        set(string.Join(" ", W.Skip(p)), W[0]);
        return;
      }
      if (W.Length == 2)
      {
        set(W[0], W[1]);
        return;
      }
      if (n.Contains('·') || n.Contains('•') || n.Contains('・')) return;
      var t = n.Grab("^(.{1,2}?)(?:先生|女士|阿姨|大爷|大姐|教授|医生|醫生|老板|老闆|师傅|師傅|小姐|太太|太|经理|經理|老师|老師|总|總|哥|姐|叔|姨)$", 1);
      if (t != null)
      {
        set(t, "");
        return;
      }
      if (IsJa(n))
      {
        var a = n.Grab("^(?:" + Gaz.jpSur + ")");
        if (a != null)
        {
          set(a, DropFirst(n, a.Cnt()));
          return;
        }
      }
      var za = n.Grab("^(?:" + Gaz.zhDouble + "|남궁|황보|제갈|선우|독고)");
      if (za != null && n.Cnt() > za.Cnt())
      {
        set(za, DropFirst(n, za.Cnt()));
        return;
      }
      if (n.Has("^(?:[" + Gaz.zhSingle + "]" + H + "{1,3}|[가-힣]{2,4})$") && !n.Has("^(?:" + Gaz.jpSur + ")$") && (!jp || n.Has("[가-힣]")))
      {
        set(Pfx(n, 1), DropFirst(n, 1));
        return;
      }
      if (n.Has("^(?:" + Gaz.jpSur + ")$")) set(n, "");
    }

    private void Compose()
    {
      if (!named.TryGetValue("市", out var c) || o.ContainsKey("市")) return;
      if (!named.ContainsKey("详细地址"))
      {
        var dd = o.GetValueOrDefault("详细地址") ?? named.GetValueOrDefault("地址");
        if (dd != null) named["详细地址"] = dd;
      }
      if (named.TryGetValue("门牌", out var h) && named.TryGetValue("详细地址", out var d0))
        named["详细地址"] = h.Has("^[0-9]+[a-z]?$", true) && !d0.Has("^[0-9]")
          ? (d0.Has(@"(?:stra(?:ß|ss)e|str\.|weg|platz|allee|gasse)$", true) ? d0 + " " + h : h + " " + d0)
          : h + ", " + d0;
      var d = new List<string>();
      if (named.TryGetValue("详细地址", out var x1)) d.Add(x1);
      if (named.TryGetValue("补", out var x2)) d.Add(x2);
      var p = named.GetValueOrDefault("省");
      var a = named.GetValueOrDefault("区");
      o["市"] = c;
      if (p != null) o["省"] = p;
      if (a != null) o["区"] = a;
      bool west = !(c + string.Concat(d)).Has("[" + HC + KC + "가-힣]");
      var detail = string.Join(west ? ", " : "", d);
      if (!west) o["省市区"] = Join(new[] { p, c == p ? null : c, a }, " ");
      if (detail.Length == 0) return;
      o["详细地址"] = detail;
      o["地址"] = west
        ? Join(new[] { detail, a, c, named.GetValueOrDefault("郡"), p }, ", ")
        : Join(new[] { p, c == p ? null : c, a, detail }, detail.Has("[가-힣]") ? " " : "");
      full = detail.Has("[0-9]");
    }

    public Dictionary<string, string> Result => o;
  }

  public static Dictionary<string, string> Parts(string t, bool key) => One(t.Trim(), key).o;

  private static (Dictionary<string, string> o, bool full) One(string t, bool key)
  {
    if (key)
    {
      if (IdCard(t)) return (new() { ["身份证"] = t }, false);
      if (Bank(t)) return (new() { ["银行卡"] = new string(t.Where(char.IsDigit).ToArray()) }, false);
      if (t.Contains("PRIVATE KEY")) return (new(), false);
      if (!t.Any(char.IsWhiteSpace) && !Hit(t, CJK) && !Hit(t, "^[A-Za-z_-]+[=:]")) return (new() { ["key"] = t }, false);
    }
    if (t.Length == 0 || t.Cnt() >= 400) return (new(), false);
    var (rest, e) = Emergency(t);
    var r = new Reader(rest);
    if (rest.Trim().Length > 0) r.Read();
    foreach (var kv in e) if (!r.o.ContainsKey(kv.Key)) r.o[kv.Key] = kv.Value;
    return (r.o, r.full);
  }

  private const string EH = "(?:紧急联[系络]人?|緊急聯[絡繫]人?|紧急电话|緊急電話|緊急連絡先?|emergency contact|in case of emergency)";
  private const string RELW =
    "父亲|母亲|父親|母親|爸爸|妈妈|媽媽|父母|配偶|丈夫|妻子|老公|老婆|爱人|愛人|儿子|女儿|兒子|女兒|子女|哥哥|姐姐|弟弟|妹妹|兄弟|姐妹|兄妹|姐弟|朋友|同事|同学|同學|室友|父子|母子|父女|母女|夫妻|友人|息子|mother|father|mom|dad|parent|spouse|wife|husband|partner|son|daughter|brother|sister|sibling|friend|colleague|roommate|guardian";

  private static (string rest, Dictionary<string, string> o) Emergency(string t)
  {
    var none = new Dictionary<string, string>();
    if (!Hit(t, EH)) return (t, none);
    var L = t.Split('\n').ToList();
    var E = new List<string>();
    int i = L.FindIndex(x => Hit(x, @"(?:^|[\s,，;；。|【\[(（])" + EH));
    if (i < 0) return (t, none);
    var h = Rx.Re(@"(?:^|(?<=[\s,，;；。|【\[(（]))" + EH, true, false).Match(L[i]);
    if (!h.Success) return (t, none);
    var line = L[i].Substring(h.Index);
    L[i] = L[i].Substring(0, h.Index);
    const string mine = @"(?:地址|住址|住所|邮箱|郵箱|邮编|郵編|公司|单位|單位|身份证|身分證|备注|備註|address|e-?mail)\s*[:：]";
    var mr = Rx.Re(mine, true, false).Match(line);
    if (mr.Success)
    {
      L[i] += " " + line.Substring(mr.Index);
      line = line.Substring(0, mr.Index);
    }
    E.Add(line);
    var bare = Rx.Re(EH + "(?:人|信息|資訊|资料|資料|情報)?", true, false).Replace(line, "").Trim(' ', '\t', ':', '：', '【', '】', '[', ']', '(', ')', '（', '）');
    int j = i + 1;
    while (j < L.Count)
    {
      var x = L[j].Trim(' ', '\t');
      if (x.Length == 0 || x.Has(mine, true)) break;
      bool ok;
      if (x.Has(EH, true) || x.Has("^(?:与本人|與本人)?(?:" + REL + ")", true)) ok = true;
      else if (bare.Length == 0)
        ok = !x.Has(@"^[【\[].*[】\]]$|^[^0-9:：]{1,12}$") || x.Has("^(?:" + RELW + ")$", true);
      else
        ok = x.Has(@"^(?:电话|電話|手机|手機|联系电话|phone|tel|mobile)\s*[:：]", true) && !string.Concat(E).Has("[0-9]{3}[ -]?[0-9]{3,4}[ -]?[0-9]{3,4}");
      if (!ok) break;
      E.Add(L[j]);
      L.RemoveAt(j);
    }
    var e = string.Join("\n", E);
    var o = new Dictionary<string, string>();
    var m = Rx.Find(e, @"(?:与本人|與本人|和本人|本人との)?(?:" + REL + @")(?: to [a-z]+)?\s*[:：]?\s*([^\s,，;；()（）]{1,10})", true);
    if (m != null)
    {
      o["紧急关系"] = m.G[1]!;
      e = e.Substring(0, m.Loc) + " " + e.Substring(m.End);
    }
    else if ((m = Rx.Find(e, @"[(（]((?:" + RELW + @")|[父母夫妻兄姉弟妹娘])[)）]|(?<![\p{L}])(" + RELW + @")(?![\p{L}])", true)) != null)
    {
      o["紧急关系"] = m.G[1] ?? m.G[2]!;
      e = e.Substring(0, m.Loc) + " " + e.Substring(m.End);
    }
    e = e.Swap(EH + "(?:人|信息|資訊|资料|資料|情報)?(?:姓名|氏名|名前|name)?", " ", true).Swap(@"^[\s:：【】\[\]]+", "").Swap(@"\n[\s:：]+", "\n");
    var r = new Reader(e);
    r.Read();
    if (r.o.TryGetValue("姓名", out var n)) o["紧急联系人"] = n;
    if (r.o.TryGetValue("手机号", out var p)) o["紧急电话"] = p;
    return (string.Join("\n", L), o);
  }

  private static string ShipTo(string t)
  {
    const string b = @"(?<=^|[\s,，;；。|【\[「『（(<《])";
    const string tail = @"(?:信息|資訊|资料|資料|情報|地址)?(?=[】\]」』）)>》]|\s|[:：])";
    const string F =
      "(?:" + b + "(?:寄件人|寄件方|寄件|发件人|發件人|发件方|發件方|发货人|發貨人|寄方|寄出人|ご?依頼主|差出人|보내는 ?(?:분|사람))" + tail
      + @"|(?<=^|\n)[ \t]*(?:寄|sender|from)[ \t]*[:：])";
    const string T =
      "(?:" + b + "(?:收件人|收件方|收件|收货人|收貨人|收货方|收貨方|收方|お届け先|届け先|받는 ?(?:분|사람))" + tail
      + @"|(?<=^|\n)[ \t]*(?:收|recipient|(?:ship |deliver )?to)[ \t]*[:：])";
    var M = Rx.Re("(" + F + ")|(" + T + ")", true).Matches(t).Cast<Match>().ToList();
    if (!M.Any(m => m.Groups[1].Success) || !M.Any(m => m.Groups[2].Success)) return t;
    var sb = new StringBuilder(t.Substring(0, M[0].Index));
    for (int i = 0; i < M.Count; i++)
    {
      if (!M[i].Groups[2].Success) continue;
      int end = i + 1 < M.Count ? M[i + 1].Index : t.Length;
      sb.Append('\n').Append(t, M[i].Index, end - M[i].Index);
    }
    return sb.ToString().Trim(' ', '\t', '\n', ';', '；', ',', '，', '【', '[', '「', '『', '（', '(', '<', '《');
  }

  public static List<Dictionary<string, string>> Each(string t, bool key)
  {
    var whole = ShipTo(t).Trim();
    if (!(whole.Cnt() < 2400 && (whole.Contains('\n') || whole.Has("[;；]")))) return new() { Parts(whole, key) };
    List<string> units(string sep) =>
      Rx.Re(sep, false).Replace(whole, "\0").Split('\0').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
    foreach (var sep in new[] { @"\n[ \t]*\n\s*", @"\n", "[;；]" })
    {
      var U = units(sep);
      if (U.Count <= 1 || U.Count >= 12) continue;
      var P = U.Select(x => One(x, key)).ToList();
      var at = Enumerable.Range(0, P.Count).Where(i => P[i].full && P[i].o.ContainsKey("地址")).ToList();
      if (at.Count <= 1) continue;
      if ((P[at[0]].o.ContainsKey("市") || P[at[0]].o.ContainsKey("省"))
          && at.Skip(1).Any(i => !P[i].o.ContainsKey("市") && !P[i].o.ContainsKey("省")))
        continue;
      int step = U.Count / at.Count;
      if (step > 1 && U.Count % at.Count == 0 && at.Zip(at.Skip(1), (a, b) => b - a).All(d => d == step)
          && !at.Any(i => P[i].o.ContainsKey("姓名") && P[i].o.ContainsKey("手机号")))
      {
        var res = new List<Dictionary<string, string>>();
        for (int i = 0; i < U.Count; i += step) res.Add(One(string.Join("\n", U.Skip(i).Take(step)), key).o);
        return res;
      }
      return P.Select(x => x.o).Where(x => x.Count > 0).ToList();
    }
    return new() { Parts(whole, key) };
  }
}
