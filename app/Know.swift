import Foundation

enum Know {
  static func hit(_ s: String, _ r: String) -> Bool { s.range(of: r, options: [.regularExpression, .caseInsensitive]) != nil }
  static let CJK = "[\\p{Han}\\p{Hiragana}\\p{Katakana}가-힣]"
  static let FIELD: [(String, String)] = [
    (
      "",
      "密码|密碼|口令|password|passwd|passcode|\\bpwd\\b|\\bpass\\b|\\bpin\\b(?! ?code)|パスワード|비밀번호|搜索|搜尋|search|検索|검색|用户名|使用者名稱|username|user name|ユーザー名|아이디|备注|備註|remark"
    ), ("邮箱", "邮箱|電子郵件|电子邮件|電郵|信箱|e-?mail|メール|이메일|correo|@"), ("key", "api[ _-]?(key|キー|키)|token|トークン|토큰|secret|密钥|密鑰|金鑰|令牌|^\\s*key\\s*$"),
    ("仓库", "仓库|repo(sitory)?\\b|リポジトリ|저장소"), ("网址", "url|网址|網址|链接|連結|リンク|링크|endpoint|エンドポイント|website|ウェブサイト|웹사이트|接口地址|homepage"),
    ("IP", "\\bip\\b|ip ?地址|主机|主機|\\bhost(name)?\\b|ホスト|호스트|服务器地址|伺服器"), ("端口", "端口|連接埠|\\bport\\b|ポート|포트"),
    ("手机号", "手机|手機|电话|電話|联系方式|聯絡|携帯|phone|mobile|\\btel\\b|휴대폰|휴대전화|전화|연락처|tel[eé]fono|t[eé]l[eé]phone|telefon"),
    ("身份证", "身份证|身分證|证件号|id card|id number"), ("银行卡", "银行卡|信用卡|卡号|卡號|card number|cc-number|银行账[号户]|カード番号|카드 ?번호"),
    ("邮编", "邮编|邮政编码|郵遞區號|郵便番号|우편번호|zip|postal|postcode|plz|c[oó]digo postal"),
    ("验证码", "验证码|驗證碼|校验码|認証コード|確認コード|인증 ?번호|\\botp\\b|verification code"),
    ("单号", "单号|單號|订单号|訂單編號|注文番号|追跡番号|주문 ?번호|운송장|tracking|order (no|number|id)"), ("车牌", "车牌|車牌|license plate|plate number"),
    ("班次", "航班|车次|車次|班次|flight|便名|항공편|train (no|number)"), ("日期", "日期|出生|生日|日付|生年月日|날짜|생년월일|\\bdate\\b|birthday"),
    ("金额", "金额|金額|价格|價格|单价|总价|금액|가격|amount|price"), ("模型", "模型|model|モデル|모델"),
    ("公司", "公司|单位|單位|学校|學校|机构|抬头|抬頭|会社|勤務先|회사|기관|company|organi[sz]ation|school"), ("省市区", "省.{0,3}市.{0,3}区|所在地区|所在地$"),
    ("省", "省份|^\\s*省\\s*$|縣市|都道府県|시/?도|province|\\bstate\\b"), ("市", "市区町村|城市|^\\s*市\\s*$|\\bcity\\b|시/?군/?구|ciudad|ville"),
    ("区", "区县|鄉鎮市區|^\\s*[区县]\\s*$|district"), ("详细地址", "番地|丁目|상세 ?주소"), ("假名", "フリガナ|ふりがな|カナ"),
    ("姓", "last ?name|family ?name|surname|^\\s*(姓|성|セイ)\\s*$|apellido"), ("名", "first ?name|given ?name|^\\s*(名|メイ)\\s*$"),
    ("姓名", "姓名|氏名|お名前|名前|이름|성명|받는 ?(사람|분)|收件人|收貨人|收货人|联系人|聯絡人|受取人|お届け先|宛名|full ?name|your name|^\\s*(name|nombre|nom)\\s*[*:：]?\\s*$"),
    ("地址", "地址|住所|주소|address|street|direcci[oó]n|adresse"),
  ]
  static let OTHER = "紧急联系|緊急聯絡|推荐人|推薦人|介绍人|介紹人|担保人|緊急連絡|紹介者|emergency|referr(er|al|ed)|reference (name|phone)"
  static let WHERE =
    "地址|住址|住所|postal address|(mailing|shipping|billing|street|home|work|company|delivery|recipient) address|address ?(line)? ?[12]\\b"
  static let LINE2 = "(address|addr)[ _-]?(line)?[ _-]?2|地址(行)? ?2|第二行|住所 ?[(（]?[2２][)）]?"
  static let OTP =
    "验证码|驗證碼|校验码|校驗碼|动态码|動態碼|动态密码|動態密碼|认证码|認證碼|口令|captcha|verif|\\botp\\b|\\bcvv2?\\b|\\bcvc2?\\b|passcode|security code|one-?time (?:code|password|pin)|認証コード|認証番号|確認コード|ワンタイム|인증"
  static let SENDER = "寄件人|寄件方|发件人|發件人|寄方|发货人|發貨人|寄送人|ご依頼主|差出人|\\bsender\\b|\\bfrom (?:name|address|phone)"
  static let EMG = "紧急|緊急|emergency|\\bICE\\b"
  static let REL = "关系|關係|続柄|관계|relationship|\\brelation\\b"
  static func emgField(_ s: String) -> String? {
    if hit(s, EMG) {
      if hit(s, REL) { return "紧急关系" }
      if hit(s, "电话|電話|手机|手機|方式|号码|號碼|番号|phone|\\btel|mobile|number|連絡先\\s*$") { return "紧急电话" }
      if hit(s, "姓名|名字|氏名|名前|name|联系人|聯絡人|聯繫人|连络人|連絡者|contact\\s*$|紧急联系人?\\s*$|緊急聯絡人\\s*$") { return "紧急联系人" }
      return ""
    }
    if hit(s, REL), !hit(s, OTHER) { return "紧急关系" }
    return nil
  }
  static func seiMei(_ s: String) -> String? {
    if hit(s, "カナ|フリガナ|ふりがな|よみ|\\bkana\\b") { return nil }
    let lone = { (c: String) in "(?<![\\p{Han}\\p{Hiragana}\\p{Katakana}])" + c + "(?![\\p{Han}\\p{Hiragana}\\p{Katakana}])" }
    if hit(s, lone("姓")) { return "姓" }
    if hit(s, lone("名")) { return "名" }
    return nil
  }
  static func field(_ own: String, _ before: String, _ group: String = "") -> String {
    if !group.isEmpty, hit(group, EMG), !hit(own + " " + before, EMG) {
      switch field(own, before) {
      case "姓名": return "紧急联系人"
      case "手机号": return "紧急电话"
      case "紧急关系": return "紧急关系"
      default: return ""
      }
    }
    for s in [own, before] where !s.isEmpty { if let k = emgField(s) { return k } }
    if hit(own, OTP) || hit(String(before.suffix(16)), OTP) { return "" }
    if hit(own + " " + before.suffix(16), SENDER) || hit(own + " " + before.suffix(16), NOTBANK) { return "" }
    if hit(own, "^\\s*web ?address\\s*[*:：]?\\s*$") { return "网址" }
    if let k = seiMei(own) { return k }
    if let k = seiMei(before), own.trimmingCharacters(in: .whitespaces).isEmpty || hit(own, "^\\s*(?:お?名前|ご?氏名|姓名|name|full ?name)\\s*$") {
      return k
    }
    if hit(own + " " + before.suffix(16), "礼品卡|禮品卡|会员卡|會員卡|gift ?card|coupon|voucher|优惠券")
      || hit(own, "max.{0,8}token|token.{0,8}(limit|count|数|數|上限|budget)|\\btokens\\b")
    {
      return ""
    }
    if hit(own, "验证码|驗證碼|校验码|認証コード|確認コード|인증 ?번호|\\botp\\b|(verification|security|confirmation|one-?time).{0,6}code") { return "验证码" }
    if before.count <= 16, hit(before, "密码|密碼|password|passwd|パスワード|비밀번호"), !hit(before, "忘|forgot|忘れ") { return "" }
    for s in [own, before] where !s.isEmpty {
      if hit(s, OTHER) { return "" }
      if hit(s, WHERE), !hit(s, "\\bip\\b|网址|網址|邮箱|郵箱|e-?mail|接口|服务器|伺服器|主机|web") { return hit(s, LINE2) ? "" : "地址" }
      for (k, r) in FIELD where hit(s, r) { return k }
    }
    return ""
  }
  struct Legend {
    var group = "", before = "", seen = Set<String>(), last = ""
    mutating func text(_ v: String) {
      if !Know.hit(v, "[\\p{L}\\p{N}]") { return }
      if !before.isEmpty, Know.hit(group, Know.SENDER), Know.hit(before, "收件|收货|收貨|收方|お届け先|recipient|ship to") {
        group = ""
        seen = []
      }
      if !before.isEmpty, before.count <= 24, !Know.hit(before, "^[（(【\\[*※]|^\\s*(?:请|請|please)"),
        Know.hit(before, Know.EMG) || Know.field("", before).isEmpty
      {
        group = before
        seen = []
      }
      before = String(v.prefix(40))
    }
    mutating func head(_ v: String) {
      group = String(v.prefix(40))
      before = ""
      seen = []
    }
    mutating func box(_ own: String) -> String {
      let k = box0(own)
      last = k
      return k
    }
    mutating func box0(_ own: String) -> String {
      let b = before
      before = ""
      let k0 = Know.field(own, b)
      if !group.isEmpty, Know.hit(group, Know.SENDER) { return "" }
      if last == "紧急联系人", k0 == "手机号", !Know.hit(own + " " + b, "本人|自己|你的|您的|your") { return "紧急电话" }
      guard !group.isEmpty, Know.hit(group, Know.EMG) else { return k0 }
      let k = Know.field(own, b, group)
      if k.isEmpty && !k0.isEmpty || !k.isEmpty && seen.contains(k) {
        group = ""
        seen = []
        return k0
      }
      if !k.isEmpty { seen.insert(k) }
      return k
    }
  }
  static func idcard(_ s: String) -> Bool {
    guard hit(s, "^[1-9][0-9]{5}(19|20)[0-9]{9}[0-9X]$") else { return false }
    let w = [7, 9, 10, 5, 8, 4, 2, 1, 6, 3, 7, 9, 10, 5, 8, 4, 2]
    let d = Array(s.uppercased())
    let k = zip(w, d).reduce(0) { $0 + $1.0 * Int(String($1.1))! } % 11
    return Array("10X98765432")[k] == d[17]
  }
  static func bank(_ s: String) -> Bool {
    let d = s.filter { $0 != " " && $0 != "-" }
    guard hit(d, "^[3-6][0-9]{14,18}$") else { return false }
    var n = 0
    for (i, c) in d.reversed().enumerated() {
      var v = Int(String(c))!
      if i % 2 == 1 {
        v *= 2
        if v > 9 { v -= 9 }
      }
      n += v
    }
    return n % 10 == 0
  }
  static let NOTBANK =
    "(?:就[诊診]|[诊診][疗療]|医[保疗]|醫[保療]|社保|校园|校園|学生|學生|会员|會員|积分|積分|饭|飯|一卡通|借[书書]|门禁|門禁|健身|加油|公交)卡[号號]?|病[历歷案][号號]|(?:住院|门诊|門診|患者|学|學|学籍|學籍)[号號]|診察券(?:番号)?|学生証(?:番号)?|会員(?:番号|カード)|(?:patient|member(?:ship)?|student|library|loyalty) ?(?:card|id|no\\.?|number)|\\bMRN\\b"
  static func secret(_ t: String) -> Bool {
    let s = t.trimmingCharacters(in: .whitespacesAndNewlines)
    if idcard(s) || bank(s) { return true }
    if s.components(separatedBy: CharacterSet(charactersIn: "0123456789Xx").inverted).contains(where: {
      idcard($0) || $0.count > 14 && bank($0)
    }) || spaced(s) || password(s) {
      return true
    }
    return s.count < 2400 && each(s, false).contains { $0["银行卡"] != nil || $0["身份证"] != nil || $0["key"] != nil }
  }
  static let PW =
    "(?:(?<![A-Za-z])(?:pass(?:word|wd|code)?|pwd|pw|pin(?! ?code))(?![A-Za-z])|密码|密碼|口令|暗証番号|パスワード|비밀번호|비번|mot de passe|passwort|kennwort|contraseña)"
  static func password(_ s: String) -> Bool {
    if hit(s, "(?<!boarding |bus |day |season |hall |ski |free |e-|学)" + PW + "\\s*(?:[:：=]|是|为|為|は|:)\\s*[^\\s?？]{4,}") { return true }
    if hit(s, "(?:密码|密碼|口令|パスワード|비밀번호|\\bpassw(?:or)?d|\\bpwd)\\s+(?=[^\\s]*[0-9])[!-~]{6,}") { return true }
    return !s.contains("://") && hit(s, "^(?=\\S*[A-Z])(?=\\S*[a-z])(?=\\S*[0-9])(?=\\S*[!#$%^&*?~+=])[!-~]{8,40}$")
  }
  static func spaced(_ s: String) -> Bool {
    guard
      let x = try? NSRegularExpression(
        pattern: "(?<![0-9])(?:[0-9]{4}([ -])[0-9]{4}\\1[0-9]{4}\\1[0-9]{3,7}|3[47][0-9]{2}[ -][0-9]{6}[ -][0-9]{5})(?![0-9])")
    else { return false }
    return x.matches(in: s, range: NSRange(s.startIndex..., in: s)).contains { Range($0.range, in: s).map { bank(String(s[$0])) } == true }
  }
}
enum Words {
  static let cnCity = """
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
    """
  static let cnCounty = """
    昆山 常熟 张家港 太仓 江阴 宜兴 溧阳 丹阳 扬中 句容 仪征 高邮 靖江 泰兴 兴化 如皋 海安 启东 东台 邳州 新沂 义乌 东阳 永康 兰溪 慈溪 余姚 诸暨 嵊州 海宁 桐乡 平湖 温岭 临海 玉环 瑞安 乐清 龙港 江山 建德 龙泉
    晋江 石狮 南安 福清 福安 福鼎 邵武 武夷山 建瓯 永安 漳平 胶州 平度 莱西 寿光 诸城 青州 高密 昌邑 安丘 龙口 莱阳 莱州 招远 栖霞 海阳 荣成 乳山 曲阜 邹城 新泰 肥城 滕州 乐陵 禹城 临清 邹平
    荥阳 新密 新郑 登封 巩义 汝州 舞钢 林州 卫辉 辉县 长垣 沁阳 孟州 禹州 长葛 义马 灵宝 永城 项城 邓州 济源 仙桃 潜江 天门 大冶 丹江口 宜都 当阳 枝江 老河口 枣阳 宜城 钟祥 京山 应城 安陆 汉川 石首 洪湖 松滋 监利 麻城 武穴 赤壁 广水 利川
    浏阳 宁乡 醴陵 湘乡 韶山 耒阳 常宁 武冈 邵东 汨罗 临湘 津市 沅江 资兴 洪江 冷水江 涟源 吉首 四会 台山 开平 鹤山 恩平 廉江 雷州 吴川 高州 化州 信宜 兴宁 陆丰 阳春 英德 连州 普宁 罗定 乐昌 南雄
    都江堰 彭州 邛崃 崇州 简阳 广汉 什邡 绵竹 江油 阆中 峨眉山 华蓥 万源 射洪 隆昌 会理 西昌 康定 马尔康 清镇 仁怀 赤水 盘州 凯里 都匀 福泉 兴义 兴仁 安宁 宣威 腾冲 香格里拉 个旧 开远 蒙自 弥勒 景洪 芒市 瑞丽
    兴平 彬州 韩城 华阴 神木 子长 敦煌 玉门 华亭 合作 格尔木 德令哈 灵武 青铜峡 石河子 库尔勒 伊宁 奎屯 阜康 库车 辛集 晋州 新乐 遵化 迁安 滦州 武安 南宫 沙河 涿州 定州 安国 高碑店 泊头 任丘 黄骅 河间 霸州 三河 深州 平泉
    古交 高平 介休 永济 河津 原平 侯马 霍州 孝义 汾阳 怀仁 新民 瓦房店 庄河 海城 东港 凤城 凌海 北镇 盖州 大石桥 灯塔 调兵山 开原 北票 凌源 兴城 榆树 德惠 公主岭 蛟河 桦甸 舒兰 磐石 双辽 梅河口 集安 临江 扶余 洮南 大安 延吉 图们 敦化 珲春 龙井 和龙
    尚志 五常 讷河 虎林 密山 铁力 同江 富锦 绥芬河 海林 宁安 穆棱 北安 五大连池 安达 肇东 海伦 巢湖 无为 桐城 天长 明光 界首 潜山 宁国 广德 乐平 瑞昌 共青城 庐山 贵溪 瑞金 龙南 井冈山 丰城 樟树 高安 德兴
    满洲里 扎兰屯 牙克石 根河 额尔古纳 霍林郭勒 丰镇 乌兰浩特 二连浩特 锡林浩特 琼海 文昌 万宁 东方 五指山 北流 桂平 岑溪 东兴 凭祥 靖西 平果 荔浦 合山 横州
    """
  static let hkPlace = """
    中環 上環 西環 金鐘 灣仔 銅鑼灣 天后 炮台山 北角 鰂魚涌 太古 西灣河 筲箕灣 柴灣 小西灣 杏花邨 跑馬地 大坑 半山 薄扶林 香港仔 鴨脷洲 黃竹坑 赤柱 堅尼地城 西營盤 石塘咀 數碼港 田灣 華富
    尖沙咀 佐敦 油麻地 旺角 太子 大角咀 深水埗 長沙灣 荔枝角 美孚 石硤尾 九龍塘 九龍城 九龍灣 土瓜灣 紅磡 何文田 黃大仙 鑽石山 慈雲山 樂富 新蒲崗 牛池灣 彩虹 觀塘 牛頭角 藍田 油塘 秀茂坪 啟德
    荃灣 葵涌 葵芳 青衣 屯門 元朗 天水圍 沙田 大圍 火炭 馬鞍山 大埔 粉嶺 上水 將軍澳 西貢 坑口 調景嶺 東涌 大嶼山 長洲 洪水橋 錦上路 深井 流浮山 石門
    中环 上环 金钟 湾仔 铜锣湾 鲗鱼涌 柴湾 观塘 荃湾 屯门 将军澳 红磡 黄大仙 长沙湾 九龙湾 九龙塘 东涌 粉岭 天水围
    """
  static let jpBig = """
    札幌 仙台 さいたま 千葉 横浜 川崎 相模原 新潟 静岡 浜松 名古屋 京都 大阪 堺 神戸 岡山 広島 北九州 福岡 熊本
    """
  static let jpWard = """
    千代田 中央 港 新宿 文京 台東 墨田 江東 品川 目黒 大田 世田谷 渋谷 中野 杉並 豊島 北 荒川 板橋 練馬 足立 葛飾 江戸川
    """
  static let jpSurname = """
    佐藤 鈴木 高橋 田中 伊藤 渡辺 渡邊 渡邉 山本 中村 小林 加藤 吉田 山田 佐々木 山口 松本 井上 木村 斎藤 斉藤 齋藤 齊藤 清水 山崎 山﨑 森 池田 橋本 阿部 石川 山下
    中島 石井 小川 前田 岡田 長谷川 藤田 後藤 近藤 村上 遠藤 青木 坂本 福田 太田 西村 藤井 岡本 藤原 金子 三浦 中野 中川 原田 松田 竹内 小野 田村 中山 和田 石田 森田
    上田 原 内田 柴田 酒井 宮崎 横山 高木 安藤 宮本 大野 小島 谷口 工藤 今井 高田 増田 丸山 杉山 村田 大塚 新井 藤本 小山 平野 河野 上野 野口 武田 松井 千葉 菅原 岩崎
    久保 木下 佐野 野村 松尾 市川 菊地 菊池 杉本 古川 大西 島田 水野 桜井 高野 渡部 吉川 山内 西田 飯田 西川 小松 北村 安田 五十嵐 川口 平田 関 中田 久保田 服部 東
    岩田 土屋 川崎 福島 本田 辻 樋口 秋山 田口 永井 山中 中西 吉村 川上 石原 大橋 松岡 馬場 浜田 森本 星野 矢野 浅野 松下 大久保 吉岡 小池 野田 荒木 大谷 松浦 熊谷
    黒田 尾崎 永田 川村 望月 荒井 堀 西山 広瀬 栗原 早川 松村 菅野 福井 岡崎 内藤 広田 白石 西野 桑原 小泉 片山 堀内 相沢 結城 藤沢 沢田 三宅 成田 柳田 白井 河合 小西
    青山 児玉 須藤 北川 黒川 荻野 栗田 高山 宮田 奥村 川島 水谷 笠原 遠山 橘 桐生 一ノ瀬 天野 大島 植田 神田 本間 森下 萩原 関口 坂口 篠原 川端 上原 比嘉 金城 島袋
    大城 宮城
    """
  static let westGiven = """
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
    """
  static let jpKen = """
    青森 岩手 宮城 秋田 山形 福島 茨城 栃木 群馬 埼玉 千葉 神奈川 新潟 富山 石川 福井 山梨 長野 岐阜 静岡 愛知 三重 滋賀 兵庫 奈良 和歌山 鳥取 島根 岡山 広島 山口 徳島
    香川 愛媛 高知 福岡 佐賀 長崎 熊本 大分 宮崎 鹿児島 沖縄
    """
  static let cnDistrict: [String: String] = [
    "北京": "东城 西城 朝阳 海淀 丰台 石景山 通州 顺义 昌平 大兴 房山 门头沟 怀柔 平谷 密云 延庆 亦庄", "上海": "浦东 黄浦 徐汇 长宁 静安 普陀 虹口 杨浦 闵行 宝山 嘉定 金山 松江 青浦 奉贤 崇明",
    "天津": "和平 河东 河西 南开 河北 红桥 东丽 西青 津南 北辰 武清 宝坻 滨海 宁河 静海 蓟州", "重庆": "渝中 江北 南岸 九龙坡 沙坪坝 大渡口 渝北 巴南 北碚 万州 涪陵 永川 江津 合川 长寿 璧山 铜梁 大足 荣昌 綦江",
    "广州": "天河 越秀 海珠 荔湾 白云 黄埔 番禺 花都 南沙 增城 从化", "深圳": "南山 福田 罗湖 宝安 龙岗 龙华 盐田 坪山 光明", "杭州": "西湖 上城 拱墅 滨江 萧山 余杭 临平 钱塘 富阳 临安 下城 江干",
    "南京": "玄武 秦淮 建邺 鼓楼 浦口 栖霞 雨花台 江宁 六合 溧水 高淳", "苏州": "姑苏 吴中 相城 虎丘 吴江 昆山 常熟 张家港 太仓", "成都": "锦江 青羊 金牛 武侯 成华 龙泉驿 青白江 新都 温江 双流 郫都 新津",
    "武汉": "江岸 江汉 硚口 汉阳 武昌 青山 洪山 东西湖 汉南 蔡甸 江夏 黄陂 新洲", "西安": "新城 碑林 莲湖 灞桥 未央 雁塔 阎良 临潼 长安 高陵 鄠邑", "长沙": "芙蓉 天心 岳麓 开福 雨花 望城",
    "郑州": "中原 二七 管城 金水 惠济 郑东新区",
    "青岛": "市南 市北 黄岛 崂山 李沧 城阳 即墨", "济南": "历下 市中 槐荫 天桥 历城 长清 章丘", "沈阳": "和平 沈河 大东 皇姑 铁西 苏家屯 浑南 沈北", "大连": "中山 西岗 沙河口 甘井子 旅顺口 金州",
    "厦门": "思明 海沧 湖里 集美 同安 翔安",
    "福州": "鼓楼 台江 仓山 马尾 晋安 长乐", "宁波": "海曙 江北 北仑 镇海 鄞州 奉化", "佛山": "禅城 南海 顺德 三水 高明", "无锡": "梁溪 锡山 惠山 滨湖 新吴 江阴 宜兴", "合肥": "瑶海 庐阳 蜀山 包河",
    "昆明": "五华 盘龙 官渡 西山 呈贡",
    "南宁": "兴宁 青秀 江南 西乡塘 良庆 邕宁", "哈尔滨": "道里 南岗 道外 平房 松北 香坊 呼兰 阿城", "长春": "南关 宽城 朝阳 二道 绿园 双阳", "石家庄": "长安 桥西 新华 裕华",
    "贵阳": "南明 云岩 花溪 乌当 白云 观山湖",
    "南昌": "东湖 西湖 青云谱 青山湖 新建 红谷滩", "太原": "小店 迎泽 杏花岭 尖草坪 万柏林 晋源", "珠海": "香洲 斗门 金湾", "海口": "秀英 龙华 琼山 美兰", "兰州": "城关 七里河 西固 安宁 红古",
    "宜宾": "翠屏 南溪 叙州",
    "乌鲁木齐": "天山 沙依巴克 新市 水磨沟 头屯河 米东", "金华": "义乌 东阳 永康 婺城 金东", "泉州": "晋江 石狮 鲤城 丰泽 洛江", "温州": "鹿城 龙湾 瓯海 瑞安 乐清", "嘉兴": "南湖 秀洲 海宁 桐乡 平湖",
    "绍兴": "越城 柯桥 上虞 诸暨 嵊州", "常州": "天宁 钟楼 新北 武进 金坛 溧阳", "惠州": "惠城 惠阳", "徐州": "云龙 鼓楼 泉山 铜山 贾汪", "烟台": "芝罘 福山 牟平 莱山 蓬莱",
  ]
  static let zhSurname =
    "赵趙钱錢孙孫李周吴吳郑鄭王冯馮陈陳褚卫衛蒋蔣沈韩韓杨楊朱秦尤许許何吕呂施张張孔曹严嚴华華金魏陶姜戚谢謝邹鄒喻柏窦竇章云雲苏蘇潘葛奚范彭郎鲁魯韦韋昌马馬苗凤鳳花方俞任袁柳鲍鮑史唐费費廉岑薛雷贺賀倪汤湯滕殷罗羅毕畢郝邬鄔安常乐樂于时時傅皮卞齐齊康伍余元卜顾顧孟平黄黃和穆萧蕭肖尹姚邵湛汪祁毛禹狄米贝貝明臧计計伏成戴谈談宋茅庞龐熊纪紀舒屈项項祝董梁杜阮蓝藍闵閔席季麻强強贾賈路娄婁危江童颜顏郭梅盛林刁钟鍾鐘徐邱骆駱高夏蔡田樊胡凌霍虞万萬支柯管卢盧莫经經房裘缪繆干解应應宗丁宣邓鄧郁单單杭洪包诸諸左石崔吉钮鈕龚龔程嵇邢裴陆陸荣榮翁荀羊惠甄曲封芮储儲靳段焦巴牧隗山谷车車侯宓蓬全班仰秋仲伊宫宮宁甯寧仇栾欒甘厉厲祖武符刘劉景詹束龙龍叶葉幸司韶黎蓟薄印宿白怀懷蒲邰从從鄂索咸籍赖賴卓蔺藺屠蒙池乔喬阴鬱胥苍蒼双雙闻聞党黨翟谭譚贡貢劳勞姬申扶堵冉宰郦桑桂濮牛寿壽通边邊扈燕冀郏浦尚农農温溫别庄莊晏柴瞿阎閻充慕连連茹习習宦艾鱼魚容向古易慎戈廖庾终終暨居衡步都耿满滿弘匡国國文寇广廣禄东東欧歐沃利蔚越隆师師巩鞏聂聶晁勾敖融冷辛阚闞那简簡饶饒曾沙养養须須丰豐巢关關相查后荆荊红紅游竺权權盖蓋益桓公帅帥缑亢况況佘商牟佟仝苟晋晉楚闫法汝涂塗钦欽归歸海岳佴苑尧代覃祖豆谌隋冼麦麥练練禤植官区佀楼樓揭郜原邝鄺原占初由库肇信展战戰逯"
  static let notName = """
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
    """
}
private enum Gaz {
  static func alt(_ s: String) -> String {
    s.split(whereSeparator: { $0 == " " || $0 == "\n" }).map(String.init).sorted { $0.count > $1.count }.joined(separator: "|")
  }
  static let cnProv =
    "(?:内蒙古自治区|广西壮族自治区|宁夏回族自治区|新疆维吾尔自治区|西藏自治区|(?:河北|山西|辽宁|吉林|黑龙江|江苏|浙江|安徽|福建|江西|山东|河南|湖北|湖南|广东|海南|四川|贵州|云南|陕西|甘肃|青海)省?|内蒙古|广西|宁夏|新疆|西藏)"
  static let cnMuni = "(?:北京|上海|天津|重庆)市?"
  static let cnCity = alt(Words.cnCity)
  static let cnCounty = alt(Words.cnCounty)
  static let cnDistAll = Words.cnDistrict.mapValues { alt($0) }
  static let cnDistName = alt(Words.cnDistrict.values.joined(separator: " "))
  static let twCounty =
    "(?:(?:[台臺][北中南]|新北|桃[園园]|高雄|基隆)市|(?:新竹|嘉[義义])[市縣县]|(?:苗栗|彰化|南投|[雲云][林]|屏[東东]|宜[蘭兰]|花[蓮莲]|[台臺][東东]|澎湖|金[門门]|[連连]江)[縣县])"
  static let twBare = "(?:[台臺][北中南]|新北|桃[園园]|高雄|基隆|新竹|嘉[義义]|苗栗|彰化|南投|雲林|屏[東东]|宜[蘭兰]|花[蓮莲]|[台臺][東东]|澎湖)"
  static let hkArea = "(?:香港(?:島|岛)?|九[龍龙]|新界|港[島岛]|澳[門门])"
  static let hkPlace = alt(Words.hkPlace)
  static let jpPref = "(?:東京都|北海道|京都府|大阪府|(?:\(alt(Words.jpKen)))県)"
  static let jpBig = alt(Words.jpBig)
  static let jpWard = alt(Words.jpWard)
  static let jpSur = alt(Words.jpSurname)
  static let krProv =
    "(?:서울(?:특별시|시)?|(?:부산|대구|인천|광주|대전|울산)(?:광역시|시)?|세종(?:특별자치시|시)?|제주(?:특별자치도|도)?|(?:경기|강원|충청북|충청남|전라북|전라남|경상북|경상남)도|강원특별자치도|전북특별자치도|경기|강원|충북|충남|전북|전남|경북|경남)"
  static let krSur = "(?:남궁|황보|제갈|선우|독고|사공|서문|[김이박최정강조윤장임한오서신권황안송류유전홍고문양손배백허남심노하곽성차주우구민진나지엄채원천방공현함변염여추도소석선설마길연위표명기반왕금옥육인맹제모탁국은편용])"
  static let zhDouble = "欧阳|歐陽|司马|司馬|上官|诸葛|諸葛|东方|東方|皇甫|尉迟|尉遲|令狐|慕容|司徒|夏侯|公孙|公孫|轩辕|軒轅|宇文|长孙|長孫|端木|百里|呼延|南宫|南宮|司空|澹台|东郭|独孤|獨孤|范姜|張簡"
  static let zhSingle = Words.zhSurname
  static let given = alt(Words.westGiven)
  static let usAbbr =
    "(?:A[LKZR]|C[AOT]|D[EC]|FL|GA|HI|I[DLNA]|K[SY]|LA|M[EDAINSOT]|N[EVHJMYCD]|O[HKR]|PA|PR|RI|S[CD]|T[NX]|UT|V[TA]|W[AVIY])"
  static let usFull =
    "(?:Alabama|Alaska|Arizona|Arkansas|California|Colorado|Connecticut|Delaware|Florida|Georgia|Hawaii|Idaho|Illinois|Indiana|Iowa|Kansas|Kentucky|Louisiana|Maine|Maryland|Massachusetts|Michigan|Minnesota|Mississippi|Missouri|Montana|Nebraska|Nevada|New Hampshire|New Jersey|New Mexico|New York|North Carolina|North Dakota|Ohio|Oklahoma|Oregon|Pennsylvania|Rhode Island|South Carolina|South Dakota|Tennessee|Texas|Utah|Vermont|Virginia|Washington|West Virginia|Wisconsin|Wyoming)"
  static let caProv =
    "(?:AB|BC|MB|NB|NL|NS|NT|NU|ON|PE|QC|SK|YT|Alberta|British Columbia|Manitoba|New Brunswick|Nova Scotia|Ontario|Qu[ée]bec|Saskatchewan|Newfoundland)"
  static let gbCity =
    "(?:London|Manchester|Birmingham|Leeds|Liverpool|Sheffield|Bristol|Glasgow|Edinburgh|Cardiff|Belfast|Newcastle(?: upon Tyne)?|Nottingham|Leicester|Coventry|Bradford|Hull|Plymouth|Southampton|Portsmouth|Brighton|Hove|Reading|Derby|Oxford|Cambridge|York|Bath|Norwich|Exeter|Aberdeen|Dundee|Swansea|Milton Keynes|Wolverhampton|Sunderland|Cheltenham|Gloucester|Lincoln|Chester|Durham|Lancaster|Preston|Bolton|Stockport|Croydon|Luton|Ipswich|Winchester|Canterbury|Inverness|Stirling|Perth)"
  static let gbCounty =
    "(?:(?:Greater|West|East|North|South|County) [A-Z][a-z]+|[A-Z][a-z]+shire|Kent|Surrey|Essex|Devon|Cornwall|Norfolk|Suffolk|Dorset|Somerset|Cumbria|Merseyside|Middlesex|Rutland|Bucks|Herts|Berks|Oxon|Wilts|Hants|Northants|Notts|Lancs|Leics|Cambs|Beds|Glos|Staffs|Lincs|Worcs|Yorks|Middx)"
  static let street =
    "(?:street|st|avenue|ave|av|road|rd|boulevard|blvd|drive|dr|lane|ln|way|court|ct|place|pl|highway|hwy|parkway|pkwy|square|sq|terrace|ter|broadway|crescent|cres|close|circle|cir|trail|trl|esplanade|parade|pde|gardens|grove|mews|row|walk|hill|quay|alley|plaza|loop|pike|rue|chemin|route)"
  static let unit =
    "(?:flat|unit|apartment|apt|app|suite|ste|room|rm|level|lvl|shop|office|floor|fl|building|bldg|blk|block|tower|phase|wing|penthouse|studio|lot|bureau|appt|appartement|porte)"
}
private struct M {
  let r: NSRange
  let g: [String?]
  let gr: [NSRange]
  var end: Int { r.location + r.length }
  var all: String { g[0]! }
}
private enum Rx {
  private static var cache: [String: NSRegularExpression] = [:]
  private static let lock = NSLock()
  static func re(_ p: String, _ ci: Bool) -> NSRegularExpression {
    lock.lock()
    defer { lock.unlock() }
    let k = ci ? "i" + p : "c" + p
    if let r = cache[k] { return r }
    let r = try! NSRegularExpression(pattern: p, options: ci ? [.caseInsensitive, .anchorsMatchLines] : [.anchorsMatchLines])
    cache[k] = r
    return r
  }
  static func pack(_ m: NSTextCheckingResult, _ s: NSString) -> M {
    let gr = (0..<m.numberOfRanges).map { m.range(at: $0) }
    return M(r: m.range, g: gr.map { $0.location == NSNotFound ? nil : s.substring(with: $0) }, gr: gr)
  }
}
extension NSString {
  fileprivate func find(_ p: String, ci: Bool = false, from: Int = 0, to: Int? = nil) -> M? {
    Rx.re(p, ci).firstMatch(
      in: self as String, options: [.withTransparentBounds, .withoutAnchoringBounds],
      range: NSRange(location: from, length: (to ?? length) - from)
    ).map { Rx.pack($0, self) }
  }
  fileprivate func finds(_ p: String, ci: Bool = false) -> [M] {
    Rx.re(p, ci).matches(in: self as String, range: NSRange(location: 0, length: length)).map { Rx.pack($0, self) }
  }
}
extension String {
  fileprivate var ns: NSString { self as NSString }
  fileprivate var trim: String { trimmingCharacters(in: Reader.EDGE) }
  fileprivate func has(_ p: String, ci: Bool = false) -> Bool { ns.find(p, ci: ci) != nil }
  fileprivate func grab(_ p: String, ci: Bool = false, _ i: Int = 0) -> String? { ns.find(p, ci: ci)?.g[i] }
  fileprivate func swap(_ p: String, _ w: String, ci: Bool = false) -> String {
    Rx.re(p, ci).stringByReplacingMatches(in: self, range: NSRange(location: 0, length: ns.length), withTemplate: w)
  }
}
private final class Reader {
  static let HIT = "\u{1}", CUT = "\u{2}", SEP = "\u{3}"
  static let EDGE = CharacterSet(charactersIn: " \n\t\u{1}\u{2}\u{3},，、。.;；:：|/-–—·~～").union(.whitespacesAndNewlines)
  static let B = "[\\s\\x01-\\x03,，、。;；:：|/()（）【】\\[\\]!！?？~～]"
  static let H = "\\p{Han}", K = "\\p{Hiragana}\\p{Katakana}ー", G = "가-힣"
  var o: [String: String] = [:]
  var s: NSMutableString
  var full = false
  private var names: [(String, Int)] = []
  private var named: [String: String] = [:]
  private var asian = false, jp = false
  init(_ t: String) { s = NSMutableString(string: Reader.wash(t)) }
  static func wash(_ t: String) -> String {
    var u = String.UnicodeScalarView()
    for c in t.unicodeScalars {
      switch c.value {
      case 0xFF10...0xFF19, 0xFF21...0xFF3A, 0xFF41...0xFF5A, 0xFF03, 0xFF04, 0xFF0B, 0xFF0D, 0xFF0E, 0xFF0F, 0xFF20:
        u.append(Unicode.Scalar(c.value - 0xFEE0)!)
      case 0x3000, 0xA0, 0x2002...0x200A: u.append(" ")
      case 0x2010, 0x2011, 0x2012, 0x2212: u.append("-")
      case 0x00...0x08, 0x0B...0x0C, 0x0E...0x1F, 0x7F: continue
      case 0x200B...0x200F, 0xFE00...0xFE0F, 0x2060, 0xFEFF, 0x0D: continue
      case 0xFFE5: u.append("¥")
      case 0x3231: u.append(contentsOf: "(株)".unicodeScalars)
      case 0x321C: u.append(contentsOf: "(주)".unicodeScalars)
      case 0x2500...0x25FF, 0x2600...0x27BF, 0x1F000...0x1FAFF, 0x2B00...0x2BFF, 0x20E3, 0x2022: u.append("\u{3}")
      default: u.append(c)
      }
    }
    var x = String(u)
    if x.has("[\u{FF61}-\u{FF9F}]") { x = x.precomposedStringWithCompatibilityMapping }
    x = x.swap("^[ \\t]*(\(H)) (\(H)) (\(H))[ \\t]*$", "$1$2$3").swap(" · ", ", ")
    if !x.contains(","), !x.contains("，"), x.ns.finds(" - ").count > 2 { x = x.replacingOccurrences(of: " - ", with: ", ") }
    x = x.swap(
      "(?<![0-9])([0-9]{1,4}(?: ?(?:bis|ter))?), ?(?=(?:rue|avenue|boulevard|place|chemin|all[ée]e|impasse|quai|cours|route|square)\\b)",
      "$1 ", ci: true)
    return unwrap(x)
  }
  static func unwrap(_ x: String) -> String {
    let n = x.ns
    guard n.finds("\\n").count > 1 else { return x }
    let place = "(?:\(Gaz.cnProv)|\(Gaz.cnMuni)|(?:\(Gaz.cnCity))市|\(Gaz.twCounty)|\(Gaz.jpPref))"
    let spread = n.finds("(?<=\(H))\\n(?=\(H))").contains { m in
      let a = max(0, m.r.location - 4)
      let left = n.substring(with: NSRange(location: a, length: m.r.location - a)).components(separatedBy: "\n").last!
      let right = n.substring(with: NSRange(location: m.end, length: min(4, n.length - m.end))).components(separatedBy: "\n")[0]
      return (left + right).ns.finds(place).contains { $0.r.location < left.ns.length && $0.end > left.ns.length && !left.has(place + "$") }
    }
    return spread ? x.replacingOccurrences(of: "\n", with: "") : x
  }
  private func fill(_ r: NSRange, _ c: String) { s.replaceCharacters(in: r, with: String(repeating: c, count: r.length)) }
  private func before(_ i: Int, _ n: Int = 14) -> String {
    let a = max(0, i - n)
    return s.substring(with: NSRange(location: a, length: i - a))
  }
  private func after(_ i: Int, _ n: Int = 14) -> String { s.substring(with: NSRange(location: i, length: min(n, s.length - i))) }
  @discardableResult private func take(
    _ k: String, _ p: String, ci: Bool = true, group: Int = 0, as fill: String = Reader.HIT, _ ok: (M) -> Bool = { _ in true }
  ) -> Bool {
    guard o[k] == nil, let m = s.finds(p, ci: ci).first(where: { $0.g[group] != nil && ok($0) }) else { return false }
    o[k] = m.g[group]!.trimmingCharacters(in: CharacterSet(charactersIn: " ."))
    self.fill(m.r, fill)
    return true
  }
  func read() {
    asian = (s as String).has("[\(Reader.H)\(Reader.K)\(Reader.G)]")
    let whole = (s as String).trimmingCharacters(in: .whitespacesAndNewlines)
    if single(whole) { return }
    let code =
      whole.has("\\b(const|let|var|for|if|while|function|return|def|import|class|struct|func)\\b[^\\n]*[{}();=]") && whole.has("[;{}]")
    hard(code)
    if code { return }
    labels()
    marked()
    company()
    address()
    company(late: true)
    people(whole)
    compose()
  }
  private func single(_ one: String) -> Bool {
    guard !one.contains("\n") else { return false }
    if let p = one.grab("^(?:localhost|[a-z0-9.-]+):([0-9]{2,5})$", 1), !one.has("^[0-9.]+:") {
      o["端口"] = p
      return true
    }
    if one.has("^([A-Z]{2}|[0-9][A-Z]|[A-Z][0-9])[0-9]{3,4}$|^[GDCZTKYLS][0-9]{1,4}$") {
      o["班次"] = one
      return true
    }
    if one.has("^[A-Za-z0-9][A-Za-z0-9-]{0,38}/[A-Za-z0-9_.-]+$"), one.has("[A-Za-z]") {
      o["仓库"] = one
      return true
    }
    if one.has("^[0-9]{6}$") {
      o["邮编"] = one
      o["验证码"] = one
      return true
    }
    if one.has("^[0-9]{2,8}$") {
      if one.count > 3 { o["验证码"] = one }
      if one.count == 5 { o["邮编"] = one }
      if let n = Int(one), one.count < 6, n > 79, n < 65536 { o["端口"] = one }
      return true
    }
    if one.has("^[a-z0-9]+([-./:][a-z0-9.]+)+$"), one.has("[a-z]"), one.count < 60,
      !one.has("\\.(com|net|org|cn|io|cc|jp|kr|tw|hk|co|dev|app|ai|me)(\\.[a-z]{2})?$")
    {
      o["模型"] = one
      return true
    }
    if one.has("^(?=.*[0-9])[A-Z0-9]{10,22}$"), !one.has("^(1[3-9][0-9]{9}|0[0-9]{9,10}|86[0-9]{11})$") {
      o["单号"] = one
      return true
    }
    return false
  }
  private func hard(_ code: Bool) {
    for m in s.finds(
      "^[^\\n]{1,16}[ \\t]+(?:[0-9]{2,4}[-/.年][0-9]{1,2}[-/.月][0-9]{1,2}日? +)?(?:[上下]午 ?)?[0-9]{1,2}:[0-9]{2}(?::[0-9]{2})?[ \\t]*$")
    { fill(m.r, Reader.SEP) }
    if let m = s.find(
      "(?:https?://|www\\.)[^\\s\\x01-\\x03，。；、）)>\"'」|]+|(?<![\\w@.])(?:github|gitlab|gitee|bitbucket)\\.(?:com|org)/[\\w./-]+", ci: true)
    {
      let u = m.all.swap("[.,;:]+$", "")
      o["网址"] = u
      fill(m.r, Reader.HIT)
      if let r = u.grab("(?:github|gitlab|gitee|bitbucket)\\.(?:com|org)/([\\w.-]+/[\\w.-]+)", ci: true, 1) {
        o["仓库"] = r.swap("\\.git$", "")
      }
    }
    take("邮箱", "[A-Z0-9._%+-]+@[A-Z0-9-]+(?:\\.[A-Z0-9-]+)*\\.[A-Z]{2,}")
    take(
      "key", "(?:api[_ -]?key|access[_ -]?token|token|secret(?:[_ -]?key)?|密钥|密鑰|金鑰|令牌)[\"']?\\s*[:：=]\\s*[\"']?([A-Za-z0-9_./+=-]{12,})",
      group: 1)
    take("key", "(?<![A-Za-z0-9])(?:sk|pk|rk|ghp|gho|github_pat|glpat|xox[abp]|hf|AIza|AKIA)[-_]?[A-Za-z0-9_-]{16,}", ci: false)
    take("模型", "(?:\\bmodel(?:_name|_id)?|模型|モデル|모델)[\"']?\\s*[:：=]\\s*[\"']?([A-Za-z][A-Za-z0-9./:-]*[0-9][A-Za-z0-9./:-]*)", group: 1)
    take("IP", "(?<![0-9.])(?:[0-9]{1,3}\\.){3}[0-9]{1,3}(?![0-9.])") { m in
      m.all.split(separator: ".").allSatisfy { Int($0)! < 256 }
        && !self.before(m.r.location, 12).has("(?:\\bv|version|版本|バージョン|버전|build|固件|firmware|release)\\s*[:：]?\\s*$", ci: true)
    }
    if o["IP"] != nil { take("端口", "\\x01:([0-9]{2,5})(?![0-9])", group: 1) }
    take(
      "端口", "\\b(?:localhost|[a-z0-9-]+(?:\\.[a-z0-9-]+)*\\.(?:com|net|org|cn|io|cc|dev|local|lan|jp|kr|tw|hk)):([0-9]{2,5})(?![0-9])",
      group: 1)
    take("端口", "(?:--port[ =]|\\bssh\\b[^\\n]* -p ?)([0-9]{2,5})(?![0-9])", group: 1)
    if o["端口"] == nil, let u = o["网址"], let p = u.grab("^https?://[^/]+:([0-9]{2,5})", 1) { o["端口"] = p }
    take("端口", "(?:端口号?|連接埠|\\bport|ポート(?:番号)?|포트(?: ?번호)?)\\s*[:：=是]?\\s*([0-9]{2,5})(?![0-9])", group: 1)
    if code { return }
    take("身份证", "(?<![0-9A-Z])[1-9][0-9]{5}(?:19|20)[0-9]{9}[0-9X](?![0-9A-Z])") { m in
      Know.idcard(m.all) || self.before(m.r.location).has("(身份证|证件)[^0-9]*$")
    }
    take("身份证", "(?:身[分份][證证](?:字號|號碼|号码?)?|統一證號)\\s*[:：]?\\s*([A-Z][0-9]{6,9}(?:\\([0-9A]\\))?)(?![0-9])", group: 1)
    for m in s.finds(
      "(?:\(Know.NOTBANK))[^0-9\\n]{0,6}[0-9](?:[ -]?[0-9]){5,24}(?![0-9])|(?<![0-9])[0-9](?:[ -]?[0-9]){11,24}[ \\t(（]{0,2}(?:\(Know.NOTBANK))",
      ci: true)
    { fill(m.r, Reader.SEP) }
    take(
      "银行卡", "(?:卡号|卡號|账号|賬號|帳號|銀行帳戶|银行账户|card (?:number|no\\.?)|カード番号|카드 ?번호|계좌 ?번호)[^0-9\\n]{0,8}([0-9](?:[ -]?[0-9]){11,18})(?![0-9])",
      group: 1)
    take("银行卡", "(?<![0-9A-Za-z-])[3-6][0-9]{3}(?:[ -]?[0-9]){11,15}(?![0-9-])") { Know.bank($0.all) }
    let orderHead =
      "(?:[单單][号號]|(?:订单|訂單|运单|運單|包裹|物流|发票|發票)(?:编号|編號|号码|號碼|号|號)?|快件|注文番号|注文ID|受注番号|伝票番号|(?:お問い?合わ?せ|追跡|送り状)番号|운송장(?: ?번호)?|송장 ?번호|주문 ?번호|tracking(?: (?:number|no\\.?|id))?|order(?: (?:number|no\\.?|id))?|invoice(?: (?:number|no\\.?))?|parcel|package|shipment|paketnummer|sendungsnummer|sendung|colissimo|colis|bestellnummer|n[°º] de (?:suivi|commande)|commande)"
    take(
      "单号", orderHead + "\\s*(?:[:：#]|是|为|為|は|は、|is)?\\s*#?\\s*((?=[A-Z0-9-]*[0-9]{4})[A-Z0-9](?:-?[A-Z0-9]){5,29})(?![A-Z0-9])", group: 1)
    take(
      "单号",
      "(?<![A-Z0-9])(?:SF[0-9]{12,15}|(?:YT|JT|JD|ZT|STO|DPK|EMS|LP|CAINIAO)[A-Z0-9]{0,4}[0-9]{10,18}|1Z[0-9A-Z]{16}|[A-Z]{2}[0-9]{9}[A-Z]{2})(?![A-Z0-9])",
      ci: false)
    take(
      "验证码",
      "(?:验证码|驗證碼|校验码|校驗碼|动态码|動態碼|认证码|認証(?:コード|番号)|確認コード|인증 ?번호|verification code|security code|passcode|\\botp\\b|(?:one-time|confirmation|login|sign-?in|access|auth(?:entication)?) (?:code|password))[^0-9\\n]{0,8}(?<![0-9])([0-9]{4,8})(?![0-9])",
      group: 1)
    take("单号", orderHead + "\\s*[:：#]?\\s*([0-9]{4}(?: [0-9]{4}){2,6}(?: [0-9]{1,3})?)(?![0-9])", group: 1)
    take("验证码", "(?<!zip |postal |post |area |promo |country )\\bcode(?: is|:) ?([0-9]{4,8})(?![0-9])", group: 1)
    take("验证码", "(?<![0-9])([0-9]{4,8})(?![0-9])[^0-9\\n]{0,24}(?:验证码|驗證碼|verification code|security code|認証コード|인증 ?번호)", group: 1)
    if let m = s.find(
      "(?:邮政?编码?|郵政編碼|郵[遞递][區区][號号]|郵便番号|우편 ?번호|우 ?[:：]|\\bzip(?: ?code)?|post ?code|postal(?: code)?|\\bplz|code postal|c[oó]digo postal|\\bcp|\\bcap)\\s*[:：]?\\s*(?:〒 ?)?([0-9]{5}-[0-9]{4}|[0-9]{3}-?[0-9]{4}(?![0-9])|[0-9]{3,6}(?![0-9])|[A-Z]{1,2}[0-9][A-Z0-9]? ?[0-9][A-Z]{2}|[A-Z][0-9][A-Z] ?[0-9][A-Z][0-9])",
      ci: true)
    {
      o["邮编"] = m.g[1]
      fill(m.r, Reader.HIT)
    }
    take("邮编", "〒 ?([0-9]{3}-?[0-9]{4})(?![0-9])", group: 1)
    for m in s.finds(
      "(?:整理|受付|会員|予約|確認|お客様|管理|商品|品|店舗|社員|学籍)番号|(?:店|統|统一?|商品|条|條|编|編|工|学|學|代|批|房|桌|座位|会员|會員|客户|訂位|订位|取件|取货|取貨|提货|提取|尾|群|QQ|微信|型)[号號码碼編编](?:号|號|码|碼)?|(?:訂位|订位|交易|组织机构)代[号號码碼]|(?:사업자(?:등록)?|접수|회원|예약|대기) ?번호|\\b(?:sku|isbn|imei|s/?n|ref|item|vat|ust-?id|siret|issue)\\b\\.?",
      ci: true)
    {
      if let n = s.find("\\G[^0-9A-Za-z\\n]{0,5}[A-Za-z]{0,4}[0-9][0-9A-Za-z-]*(?: [0-9]+)*", from: m.end) { fill(n.r, Reader.SEP) }
    }
    dates()
    money()
    take("车牌", "[京津沪渝冀豫云辽黑湘皖鲁新苏浙赣鄂桂甘晋蒙陕吉闽贵粤青藏川宁琼][A-Z][·• ]?(?=[A-Z0-9]*[0-9])[A-Z0-9]{5,6}(?![A-Z0-9])", ci: false)
    take(
      "车牌",
      "(?:车牌|車牌|車號|车号|차량 ?번호|ナンバー|licen[cs]e plate|number plate|\\bplate|\\breg(?:istration)?)(?:号码?|號碼?|プレート| ?(?:no|number)\\.?)?\\s*(?:[:：]|是|is|は|为|為)?\\s*((?=[A-Z0-9 -]*[0-9])[A-Z0-9]{2,4}[- ]?[A-Z0-9]{2,4})(?![A-Z0-9])",
      group: 1)
    take("车牌", "\(Reader.H){1,4} ?[0-9]{2,3} ?[あ-ん] ?(?:[0-9]{2}-[0-9]{2}|[・.]{1,3}[0-9]{1,3})(?![0-9])")
    take("车牌", "(?<![0-9가-힣])(?:[가-힣]{2} ?)?[0-9]{2,3}[가-힣] ?[0-9]{4}(?![0-9])") { m in !m.all.has("[년월일시분원층동호번길로]") }
    take(
      "班次", "(?:のぞみ|ひかり|こだま|みずほ|さくら|つばめ|はやぶさ|はやて|やまびこ|つばさ|こまち|なすの|とき|たにがわ|かがやき|はくたか|つるぎ|あさま|サンダーバード|ひたち|ときわ|あずさ|かいじ|しらさぎ|踊り子) ?[0-9]{1,4}号")
    take(
      "班次",
      "(?:航班号?|车次|車次|班次|列车|flight(?: (?:no\\.?|number))?|便名|항공편|열차|train(?: no\\.?)?|\\bvol\\b|\\bflug\\b)\\s*[:：]?\\s*([A-Z0-9]{0,2} ?[0-9]{1,4})(?![0-9A-Z])",
      group: 1)
    take(
      "班次",
      "(?<![A-Z0-9])(?:[GDCZTK][0-9]{1,4}(?=次)|(?:[A-Z]{2}|[0-9][A-Z]|[A-Z][0-9]) ?[0-9]{3,4}(?=次|航班|便|편)|(?:KTX|SRT|ITX)[- ]?[0-9]{1,4})",
      ci: false)
    take(
      "班次",
      "(?<![A-Z0-9])(?:[GDC][0-9]{1,4}|(?:C[AZ]|MU|HU|[39]C|MF|ZH|HO|KE|OZ|NH|JL|BR|CI|CX|UA|AA|DL|BA|LH|AF|SQ) ?[0-9]{2,4})(?![A-Z0-9])",
      ci: false
    ) { m in (self.s as String).has("起飞|起飛|登机|登機|出发|出發|发车|發車|检票|候车|航站楼|航空|華航|華信|→|departs?|boarding|\\bgate\\b|搭乗|出発|탑승|출발", ci: true) }
    phones()
    take("单号", "^\\s*([0-9]{10,20})(?=[,，\\t])", group: 1)
  }
  private func dates() {
    let mon =
      "(?:Jan(?:uary)?|Feb(?:ruary)?|Mar(?:ch)?|Apr(?:il)?|May|June?|July?|Aug(?:ust)?|Sept?(?:ember)?|Oct(?:ober)?|Nov(?:ember)?|Dec(?:ember)?|Januar|Februar|März|Mai|Juni|Juli|Oktober|Dezember|janvier|février|mars|avril|juin|juillet|août|septembre|octobre|novembre|décembre)\\b\\.?"
    let day = "(?:0?[1-9]|[12][0-9]|3[01])"
    let mo = "(?:0?[1-9]|1[0-2])"
    for p in [
      "(?<![0-9])(?:19|20)[0-9]{2} ?[年년] ?\(mo) ?[月월] ?\(day) ?[日号號일]", "(?<![0-9./-])(?:19|20)[0-9]{2}([-/.])\(mo)\\1\(day)(?![0-9])",
      "(?<![0-9])\(mo) ?月 ?\(day) ?[日号號]|(?<![0-9])\(mo)월 ?\(day)일",
      "(?<![0-9./-])[0-9]{1,2}([-/.])[0-9]{1,2}\\1(?:19|20)[0-9]{2}(?![0-9])",
      "(?<![\\w])\(day)(?:st|nd|rd|th|\\.|er)? (?:de |of )?\(mon)(?:,? (?:19|20)[0-9]{2})?",
      "(?<![\\w])\(mon) \(day)(?:st|nd|rd|th)?\\b(?:,? (?:19|20)[0-9]{2})?",
    ] {
      if take(
        "日期", p,
        { m in
          let n = m.all.split(whereSeparator: { "-/.".contains($0) }).compactMap { Int($0) }
          return n.count != 3 || n[0] > 31 || (min(n[0], n[1]) < 13 && max(n[0], n[1]) < 32 && min(n[0], n[1]) > 0)
        })
      {
        break
      }
    }
    let travel = (s as String).has(
      "航班|车次|車次|高[铁鐵]|快[递遞件]|包裹|送[达達]|배송|열차|배달|配[達送]|お届け|出発|到着|flight|train|deliver|parcel|arriv|depart|生日|日期|\\bdate\\b|납기", ci: true)
    take("日期", "(?:Mo|Di|Mi|Do|Fr|Sa|So|tag|woch|am),? (\(day)\\.\(mo)\\.)(?![0-9])", ci: false, group: 1)
    take("日期", "(?<![0-9A-Za-z./-])\(mo)/\(day)(?![0-9A-Za-z/])") { m in
      travel || self.after(m.end, 8).has("^ ?(?:[(（][月火水木金土日一二三四五六월화수목금토일][)）]|[0-9]{1,2}(?::[0-9]{2}|[点點時时시]))")
    }
  }
  private func money() {
    let n = "(?:[0-9]{1,3}(?:\\.[0-9]{3})+,[0-9]{2}|[0-9]+,[0-9]{2}(?![0-9])|[0-9][0-9,]*(?:\\.[0-9]{1,2})?)"
    let ms = s.finds(
      "(?:NT\\$|HK\\$|US\\$|CA\\$|A\\$|S\\$|RMB|CNY|USD|EUR|GBP|JPY|KRW|TWD|HKD|[¥$₩€£]) ?(\(n)(?![0-9]))|(?<![0-9A-Za-z.])(\(n)) ?(?:元(?![桥橋路里店区區街])|块钱?|塊|円|원|€|£|USD|EUR|RMB)",
      ci: true)
    guard !ms.isEmpty else { return }
    let total = "(?:实付|實付|应付|應付|合计|合計|总计|總計|总额|總額|总价|金额|金額|total|amount|due|sum|결제|합계|총|計|ご請求)[^0-9]{0,10}$"
    let m = ms.first { before($0.r.location).has(total, ci: true) } ?? ms[0]
    var v = m.g[1] ?? m.g[2]!
    if v.has(",[0-9]{2}$") { v = v.replacingOccurrences(of: ".", with: "").replacingOccurrences(of: ",", with: ".") }
    o["金额"] = v.filter { $0.isNumber || $0 == "." }
    for x in ms { fill(x.r, Reader.SEP) }
  }
  private func phones() {
    let ext = "(?: ?(?:#|ext\\.?|x|转|轉|分機|内線|내선) ?[0-9]{1,5})?"
    let label =
      "(?:电话|電話|手机号?码?|手機|联系方式|聯絡方式|携帯|연락처|전화|휴대폰|핸드폰|번호|\\btel|\\b(?:tele)?phone|mobile|cell|\\bhp|\\bph|handy|telefon|t[ée]l(?:[ée]phone)?|whats ?app|[^a-z][tmpoc])(?:番号|号码|號碼|번호|no)?[^0-9A-Za-z\\n+(]{0,4}[(（]?$"
    let hk = (s as String).has("香港|九[龍龙]|新界|澳門|Hong Kong|Kowloon|\\bHK\\b|Singapore|\\bBlk\\b|\\bS\\(?[0-9]{6}|(?:\(Gaz.hkPlace))")
    var found: [(m: M, v: String, score: Int)] = []
    func add(_ p: String, _ score: Int, _ g: Int = 0, _ ok: (M, Bool) -> Bool = { _, _ in true }) {
      for m in s.finds(p, ci: true) {
        let b = before(m.r.location)
        let lab = b.has(label, ci: true)
        guard ok(m, lab) else { continue }
        found.append((m, m.g[g]!.trimmingCharacters(in: .whitespaces), score + (lab ? 5 : 0)))
      }
    }
    let digits = { (x: String) in x.filter { $0.isNumber }.count }
    add(
      "(?<![0-9.+-])(?:(?:\\+|00)?86[- ]*|\\(\\+?86\\) ?)?(1[3-9][0-9](?:[- .]?[0-9]{4}[- .]?[0-9]{4}|[0-9][- ][0-9]{4}[- ][0-9]{3}|[- ][0-9]{3}[- ][0-9]{5}))(?![0-9])",
      60, 1
    ) { m, lab in lab || !self.before(m.r.location, 1).has("[A-Za-z_=]") && !self.after(m.end, 1).has("[A-Za-z_]") }
    for i in found.indices { found[i].v = found[i].v.filter { $0.isNumber } }
    add(
      "(?:\\+[0-9]{1,3}|\\((?:\\+?(?:852|853|886|65|81|82|44|61|1))\\))[ -]?(?:\\([0-9]{1,4}\\)[ -]?)?[0-9]{1,8}(?:[ .-]?[0-9]{2,5}){1,5}(?![0-9])"
        + ext, 50
    ) { m, _ in (9...17).contains(digits(m.all)) }
    add(
      "(?<![0-9.+-])(?:09[0-9]{2}[- ]?[0-9]{3}[- ]?[0-9]{3}|01[016-9][-. ]?[0-9]{3,4}[-. ]?[0-9]{4}|0[789]0[- ]?[0-9]{4}[- ]?[0-9]{4}|07[0-9]{3} ?[0-9]{3} ?[0-9]{3}|04[0-9]{2} ?[0-9]{3} ?[0-9]{3})(?![0-9]|-[0-9])",
      55)
    add("(?<![0-9.+-])(?:\\+?1[-. ]?)?(?:\\([2-9][0-9]{2}\\) ?|[2-9][0-9]{2}[-. ])[0-9]{3}[-. ][0-9]{4}(?![0-9]|-[0-9])" + ext, 45)
    if (s as String).has("\\b\(Gaz.usAbbr),? \\(?[0-9]{5}\\b", ci: true) { add("(?<![0-9.+-])[2-9][0-9]{2}[2-9][0-9]{6}(?![0-9-])", 42) }
    add(
      "(?<![0-9.+-])(?:\\(0[0-9]{1,4}\\) ?[0-9]{2,4}[- ]?[0-9]{3,5}|0[0-9]{1,4}([ ./-])[0-9]{2,8}(?:\\1[0-9]{2,5}){0,3}|0[0-9]{2,3}[ -][0-9]{4}[ -]?[0-9]{4}|0[0-9]{2,4} [0-9]{3} ?[0-9]{3,4})(?![0-9]|-[0-9])"
        + ext, 40
    ) { m, lab in
      (9...16).contains(digits(m.all)) && (lab || !m.all.has("^[0-9]{5}-[0-9]{4}$"))
        && !(m.g[1] == " " && self.before(m.r.location, 5).has("[0-9]{4} $"))
    }
    add("(?<![0-9.+#-])[2-9][0-9]{3}[ -]?[0-9]{4}(?![0-9]|-[0-9])", 35) { _, lab in lab || hk }
    add("(?<![0-9.+-])(?:[0-9][ -]?){7,12}[0-9](?![0-9])", 20) { _, lab in lab }
    found.sort { $0.m.r.location != $1.m.r.location ? $0.m.r.location < $1.m.r.location : $0.m.r.length > $1.m.r.length }
    var end = -1
    var best: (String, Int)?
    for (i, f) in found.enumerated() where f.m.r.location >= end {
      end = f.m.end
      let b = before(f.m.r.location, 16)
      let inParen = b.has("[(（][^)）]*[\(Reader.H)\(Reader.G)][^)）]*$")
      var sc = f.score * 10 - i
      if b.has("(?:fax|传真|傳真|ファックス|팩스|\\bF)\\s*[:：.]?\\s*(?:\\+?[0-9 ()-]*)$", ci: true)
        || b.has("(?:客服|热线|熱線|高客服|hotline|고객센터|フリーダイヤル)[^0-9]{0,8}$", ci: true)
      {
        sc = -1
      }
      if inParen { sc -= 300 }
      if sc > 0, best == nil || sc > best!.1 { best = (f.v, sc) }
      fill(f.m.r, Reader.HIT)
    }
    if let v = best?.0 { o["手机号"] = v }
    for m in s.finds("[0-9]{2,4}[- ]?[*xX＊●]{3,}[- ]?[0-9]{2,4}") { fill(m.r, Reader.SEP) }
  }
  private static let LABELS: [(String, String)] = [
    (
      "",
      "寄件人|发件人|寄件|開戶行|开户行(?:及账号)?|開戶銀行|备注|備註|備考|メモ|비고|메모|배송 ?메모|note|notes|remarks?|职位|職稱|部门|部門|部署|国家|國家|国|country|land|pays|统一编号|統編|税号|传真|傳真|fax|應付金額|金额|金額|日期|入住日期|email|e-?mail|邮箱|電郵|信箱|メール(?:アドレス)?|이메일|网址|網址|微信|QQ|line|身份证号?|卡号|账号|帳號"
    ),
    ("姓", "(?:お名前|ご?氏名|名前)\\s*[(（]\\s*姓\\s*[)）]|姓\\s*[(（](?:漢字|全角)[)）]"),
    ("名", "(?:お名前|ご?氏名|名前)\\s*[(（]\\s*名\\s*[)）]|名\\s*[(（](?:漢字|全角)[)）]"),
    (
      "姓名",
      "收件人姓名|收貨人姓名|收货人姓名|收件人?|收[货貨]人?|收款户名|户名|戶名|客户姓名|姓名|联系人|聯絡人|聯繫人|联络人|取件人|买家|買家|お名前|ご?氏名|名前|お届け先名|ご?担当者?|宛名|受取人|받는 ?분|받는 ?사람|받는이|수령인|수취인|이름|성명|성함|담당자|full name|recipient|name|z\\.? ?hd\\.?(?: von)?|attn|attention|contact(?: name| person)?|customer|empfänger(?:in)?|destinataire|nombre|destinatario|nom"
    ),
    (
      "手机号",
      "(?:收件人|收货人)?(?:联系)?(?:电话|手机)(?:号码?)?|联系方式|聯絡電話|(?:連絡)?電話(?:番号|號碼)?|手機(?:號碼)?|お電話(?:番号)?|携帯(?:電話)?(?:番号)?|总机|總機|座机|연락처|전화(?: ?번호)?|휴대폰(?: ?번호)?|핸드폰|번호|telephone|telefon|telefono|teléfono|téléphone|tel|tél|phone(?: number)?|mobile|cell|handy|hp|ph|[TMPOCE]"
    ),
    ("详细地址", "address line ?1|address ?1|street address"), ("补", "address line ?2|address ?2"),
    ("门牌", "house (?:name|number|no\\.?)(?: ?(?:/|or|&) ?(?:name|number|no\\.?))?|hausnummer|building name"),
    ("姓,名", "last(?: ?name)?, ?first(?: ?name)?|surname, ?(?:first|given) ?names?"),
    (
      "地址",
      "(?:收[货貨件]|寄[送件]?|联系|公司|家庭|邮寄|配送|宅配)?地址(?:[、/]?电话)?|宅配|寄[送到]|送到|ご?住所|お届け先(?:住所)?|送付先|주소|배송지|받는 ?곳|address|add|addr|anschrift|adresse|dirección|direccion|ship(?:ping)?(?: to| address)?|deliver(?: to)?|delivery address|send to|to"
    ),
    ("省市区", "所在地区|所在地區|省市区|地区|地區|所在地"),
    ("详细地址", "(?:详细|詳細|街道)地址|详址|門牌|番地|建物名|상세 ?주소|street|stra(?:ß|ss)e(?:(?: und|,| &| ?/)? ?(?:haus)?(?:nummer|nr\\.?))?|rue"),
    ("补", "apt|suite|建物名・部屋番号|マンション名"),
    ("省", "省份?|省/直辖市|縣市|都道府県|시/?도|state|province|bundesland"), ("市", "城市|市|市区町村|시/?군/?구|city|town|suburb|ort|stadt|ville|ciudad"),
    ("区", "区/?县?|区县|鄉鎮市區|district"), ("郡", "county|comté"),
    ("邮编市", "PLZ ?[/,] ?(?:Ort|Stadt|Wohnort)|code postal et ville"),
    ("邮编", "邮编|邮政编码|郵遞區號|郵便番号|우편 ?번호|zip(?: ?code)?|post ?code|postal(?: code)?|plz|code postal"),
    (
      "公司",
      "公司(?:名称?|名稱)?|单位(?:名称)?|單位|抬头|抬頭|发票抬头|名称|名稱|学校|会社名|勤務先|貴社名|회사(?:명)?|상호|company(?: name)?|organi[sz]ation|firma|société|entreprise|empresa"
    ),
    ("假名", "(?:お名前|ご?氏名) ?[(（]?(?:カナ|フリガナ|ふりがな)[)）]?|フリガナ|ふりがな|カナ|よみ"), ("セイ", "セイ|せい"), ("メイ", "メイ|めい"),
    ("姓", "姓|성|last ?name|family ?name|surname|nachname|apellidos?"), ("名", "名|first ?name|given ?names?|forenames?|vornamen?|prénoms?"),
  ]
  private static let LABEL = LABELS.map { "(" + $0.1 + ")" }.joined(separator: "|")
  private func labels() {
    for m in s.finds("[(（](?:电话|電話|手机|手機|地址|姓名|住所|주소|전화|tel|phone)[)）]", ci: true) { fill(m.r, Reader.SEP) }
    var L: [(k: String, r: NSRange)] = []
    for m in s.finds("(?<=^|[\\s\\x01-\\x03,，;；|/。(（:：])(?:\(Reader.LABEL))(?:\\s*[:：=]\\s*|\\s*(?=\\x01)|(?=[ \\n]))", ci: true) {
      let i = (1..<m.g.count).first { m.g[$0] != nil }!
      let colon = m.all.has("[:：=]")
      if !colon, !m.all.has("[\(Reader.H)\(Reader.K)\(Reader.G)]"), !after(m.end, 1).has("\\x01") {
        guard m.g[i]!.count > 2, before(m.r.location, 1).has("^\\n?$"),
          s.finds("^(?:name|full name|phone|tel|mobile|address|street|city|state|zip|email|company|country)[ \\t]+\\S", ci: true).count > 1
        else { continue }
      }
      if !colon, m.g[i]!.count == 1, !["姓", "名"].contains(m.g[i]!), !after(m.end, 1).has("\\x01") { continue }
      L.append((Reader.LABELS[i - 1].0, m.r))
    }
    for m in s.finds(
      "(?:收[货貨件]|联系|家庭|公司)?(?:地址|住址)(?:是|为|為|在)?(?=\(Gaz.cnProv)|\(Gaz.cnMuni)|(?:\(Gaz.cnCity))|\(Gaz.twCounty)|\(Gaz.hkArea))")
    where !L.contains(where: { NSIntersectionRange($0.r, m.r).length > 0 }) { L.append(("地址", m.r)) }
    if !(L.contains { $0.k == "姓" } && L.contains { $0.k == "名" }) {
      L.removeAll { ["姓", "名", "セイ", "メイ"].contains($0.k) && !s.substring(with: $0.r).has("[:：=]") }
    }
    for m in s.finds("^[ \\t]*([\\p{L} .-]{1,14})[:：](?!//)") where !L.contains(where: { NSIntersectionRange($0.r, m.r).length > 0 }) {
      L.append(("?", m.r))
    }
    L.sort { $0.r.location < $1.r.location }
    let split = L.contains { $0.k == "省市区" }
    for (k, r) in L { fill(r, split && (k == "地址" || k == "详细地址") ? " " : Reader.CUT) }
    var seiMei = ["", ""]
    for (i, l) in L.enumerated() {
      let from = l.r.location + l.r.length
      let stop = i + 1 < L.count ? L[i + 1].r.location : s.length
      guard from <= stop else { continue }
      var m = s.find("\\G[^\\n\\x01-\\x03]*", from: from, to: stop)!
      if m.all.trim.isEmpty, from < stop, after(from, 1) == "\n", l.k != "", l.k != "?" {
        m = s.find("\\G\\n[^\\n\\x01-\\x03]*", from: from, to: stop) ?? m
      }
      let v = m.all.trim
      guard !v.isEmpty else { continue }
      switch l.k {
      case "":
        let one = s.substring(with: l.r).has("税|[统統]|日期|[Qq]|微信|卡[号號]|[账帳][号號]|[职職]|[国國]|mail|[邮郵信]箱|身份|line|date|金[额額]", ci: true)
        fill(one ? s.find("\\G\\s*[^\\s\\x01-\\x03]*", from: m.r.location, to: m.end)!.r : m.r, Reader.SEP)
      case "姓名":
        let head = v.components(separatedBy: CharacterSet(charactersIn: ",，;；|/"))[0].trim
        if v.has("^(?:本人|同上|无|無|same)$", ci: true) { break }
        if o["假名"] == nil, let k = v.grab("[(（]([\(Reader.K) ]{3,})[)）]?", 1) { o["假名"] = k.trim }
        if Reader.isCompany(head) {
          if o["公司"] == nil { o["公司"] = head }
          fill(m.r, Reader.HIT)
        } else if let n = Reader.nameIn(head) {
          names.append((n, 100))
          let q = s.range(of: n, range: m.r)
          if q.location != NSNotFound { fill(NSRange(location: m.r.location, length: q.location + q.length - m.r.location), Reader.HIT) }
        }
      case "公司":
        if o["公司"] == nil, v.count < 50, !v.has("[0-9]{2,} ?[号號]") {
          let c = v.grab("^.*?(?:公司|会社)(?=\\s|$)") ?? v
          o["公司"] = c
          fill(s.range(of: c, range: m.r), Reader.HIT)
        }
      case "假名":
        o["假名"] = v
        fill(m.r, Reader.HIT)
      case "セイ":
        seiMei[0] = v
        fill(m.r, Reader.HIT)
      case "メイ":
        seiMei[1] = v
        fill(m.r, Reader.HIT)
      case "姓", "名":
        o[l.k] = v
        fill(m.r, Reader.HIT)
      case "邮编市":
        if let x = v.ns.find("^([0-9]{4,5}) (.+)$") {
          o["邮编"] = x.g[1]
          named["市"] = x.g[2]
        }
      case "地址":
        if named["地址"] == nil, v.count < 80, v.has("[0-9]") { named["地址"] = v }
        let head = v.components(separatedBy: ",")[0].trim
        if head.has("^[A-Za-zÀ-ɏ'’.-]+(?: [A-Za-zÀ-ɏ'’.-]+){1,2}$"), !head.has(Reader.westBad, ci: true),
          !head.has("^(?:the|my|our|your)\\b", ci: true), !Reader.isCompany(head),
          v != head || s.find("\\G\\s*\\n[^\\n]*[0-9]", from: m.end) != nil
        {
          names.append((head, 60))
          fill(s.range(of: head, range: m.r), Reader.HIT)
        }
      case "姓,名":
        let w = v.components(separatedBy: ",").map { $0.trim }
        if w.count == 2, !w[0].isEmpty, !w[1].isEmpty {
          o["姓"] = w[0]
          o["名"] = w[1]
          fill(m.r, Reader.HIT)
        }
      case "市" where v.has("^[0-9]{4,5} \\p{Lu}"):
        let x = v.ns.find("^([0-9]{4,5}) (.+)$")!
        o["邮编"] = x.g[1]
        named["市"] = x.g[2]
      case "省", "市", "区", "郡", "门牌", "详细地址", "补": if v.count < 80 { named[l.k] = v }
      default: break
      }
    }
    if !seiMei[0].isEmpty, !seiMei[1].isEmpty { o["假名"] = seiMei.joined(separator: " ") }
    if o["姓"] == nil, o["名"] != nil, let n = names.first(where: { $0.1 == 100 })?.0, !n.contains(" ") { o["姓"] = n }
    if let x = o["姓"], o["名"] == nil, let n = names.first(where: { $0.1 == 100 })?.0, !n.hasPrefix(x), !n.hasSuffix(x) { o["名"] = n }
    if let x = o["姓"], let y = o["名"] { names.append(((x + y).has("^[A-Za-zÀ-ɏ]") ? y + " " + x : x + y, 120)) }
    if named["市"] != nil, named["详细地址"] != nil || named["省"] != nil || named["地址"] != nil {
      for k in ["省", "市", "区", "郡", "门牌", "详细地址", "补"] {
        if let v = named[k] {
          let q = s.range(of: v)
          if q.location != NSNotFound { fill(q, Reader.SEP) }
        }
      }
    } else {
      named = [:]
    }
  }
  static let zhName = "(?:(?:\(Gaz.zhDouble))\(H){1,2}|[\(Gaz.zhSingle)]\(H){1,2})"
  static let jaName = "(?:(?:\(Gaz.jpSur)) ?[\(H)\(K)]{1,4})"
  static let koName = "(?:\(Gaz.krSur)[가-힣]{2}|(?:남궁|황보|제갈|선우|독고)[가-힣]{1,2})"
  static let west = "(?:\\p{Lu}[\\p{Ll}'’]+(?:[\\p{Lu}][\\p{Ll}]+)?(?:-\\p{L}[\\p{Ll}]+)?|\\p{Lu}['’]\\p{Lu}[\\p{Ll}]+)"
  static let westName =
    "(?:(?:\(west)|\\p{Lu}\\.(?: ?\\p{Lu}\\.)*)(?: \\p{Lu}\\.?)?(?: (?:van|der|de|von|da|del|la|bin|al|den|di|dos|le|ten|zu))*(?: \(west)){1,3}(?:,? (?:Jr|Sr)\\.?| I{2,3}\\b)?)"
  static let NOTNAME = Set(Words.notName.split(separator: " ").map(String.init))
  static let badTail = "(?:[组組屯寨部处科室店路街巷弄号號楼樓层層栋区區县縣市省镇鎮乡鄉村厦廈柜櫃司]|小区|小區|花园|公寓|广场|工程师|工程師|经理|經理)$"
  static let TITLE =
    "^(?:(?:Mr|Mrs|Ms|Miss|Dr|Prof|Professor|M|Mme|Mlle|Monsieur|Madame|Mademoiselle|Herrn?|Frau|Fam|Sra?|Señora?|Sig|Capt|Rev|Sir|Lady)\\.? )+"
  static func isZh(_ t: String) -> Bool {
    (t.has("^\(zhName)$") || t.has("^\(H){2,8}(?:[·•・]\(H){1,10})+$")) && !NOTNAME.contains(t) && !t.has(badTail)
      && !t.has("[的了是我你他她它您没请吗呢吧啊很都这们啥哪]|[签簽代]$") && !NOTNAME.contains(String(t.prefix(2)))
  }
  static func isJa(_ t: String) -> Bool {
    t.has("^\(jaName)$") && !t.has("[方のをにはがで県市区町村丁番階号駅店]$|[をにはが]|(?:ビル|タワー|マンション|ハイツ|ハウス|荘|館|棟|大学|病院|センター|プラザ|役所|学校|工業|商店)$")
  }
  static func isKo(_ t: String) -> Bool {
    t.has("^\(koName)$") && !NOTNAME.contains(t) && !t.has("(?:에서|에게|으로|하고|해요|세요|니다|까지|부터|지만|습니|는데|집|점|층|호|번|시장|동|실|청|역|앞|뒤|옆|관)$")
  }
  static let westBad =
    "\\b(?:dept|receiving|accounts|customer|service|returns|warehouse|reception|street|st|avenue|ave|road|rd|lane|drive|house|cottage|floor|suite|unit|building|court|bakery|city|the|best|kind|warm|regards|thanks|thank|cheers|sincerely|dear|senior|junior|head|chief|lead|manager|director|engineer|designer|product|sales|marketing|office|officer|assistant|president|editor|editorial|team|support|ship|deliver|delivery|order|invoice|amount|date|card|united|kingdom|states|canada|australia|germany|deutschland|france|japan|korea|china|singapore|hong kong|kowloon|new|north|south|east|station|airport|monday|tuesday|wednesday|thursday|friday|saturday|sunday|january|february|march|july|september|october|november|december|inc|llc|ltd|gmbh|group|university|college|school|hospital|department|please|leave|front|desk|ring|buzzer|tel|phone|mobile|email|address|to|from|mit|freundlichen|grüßen|cordialement|studios?|labs?|shop|store|google|apple|claude|github|main|check|your|our|my|hello|hey|order|parcel|customs|authority)\\b"
  static func isWest(_ t: String) -> Bool { t.has("^\(westName)$") && !t.has(westBad, ci: true) }
  static func isName(_ t: String) -> Bool { isZh(t) || isJa(t) || isKo(t) || isWest(t) }
  static func isCompany(_ t: String) -> Bool { t.has("公司|集团|集團|会社|\\(株\\)|회사|\\(주\\)|\\b(?:Inc|LLC|Ltd|GmbH|Corp|SARL|SAS)\\b") }
  static func nameIn(_ v0: String) -> String? {
    let v = v0.swap("[(（][^)）]*[)）]?", "").swap("(?<=.)(?:收|さん|さま|様|님|씨|귀하)$", "").swap(Reader.TITLE, "").trim
    if v.has("^\(H) \(H) \(H)$") { return v.replacingOccurrences(of: " ", with: "") }
    if v.has("^[\(H)]{1,2} [\(H)]{1,3}$") { return v }
    if v.has("^[\(H)·•・]{2,12}$"), !v.has("[区區县縣市省路街][\(H)]*[0-9号號]") { return v.count < 6 || v.has("[·•・]") ? v : nil }
    if v.has("^[\(H)\(K)]{1,6}(?: [\(H)\(K)]{1,6})?$") || v.has("^[가-힣]{2,5}(?: [가-힣]{1,3})?$") { return v }
    if v.has("^[\\p{L}'’.-]+(?: [\\p{L}'’.-]+){0,3}$"), !v.has("[\(H)\(K)가-힣]") {
      return v.has(
        "\\b(?:dept|department|team|desk|office|support|service|sales|receiving|accounts|manager|reception|warehouse|returns)\\b", ci: true)
        ? nil : v
    }
    if let x = v.grab("(?<=^|\\s)\(H){2,4}(?=\\s|$)"), v.has("^[\\p{L}'’. -]+$") { return x }
    return v.grab("^\(zhName)(?=\\s|$)") ?? v.grab("^\(jaName)(?=\\s|$)") ?? v.grab("^\(koName)(?=\\s|$)")
      ?? v.grab("^\(westName)(?=\\s|$)")
  }
  private func marked() {
    func mark(_ p: String, _ score: Int = 80, ci: Bool = false, _ ok: (String) -> Bool = { _ in true }) {
      for m in s.finds(p, ci: ci) {
        guard let n = m.g[1], ok(n) else { continue }
        names.append((n.trim, score))
        fill(m.gr.count > 2 && m.gr[2].location != NSNotFound ? m.gr[2] : m.r, Reader.HIT)
        return
      }
    }
    let B = Reader.B
    let zh = Reader.zhName
    let end = "(?=\(B)|就|即可|$)"
    mark("(?<=^|\(B)|[0-9号號室楼樓栋座层層户])(\(zh)|\(Reader.H){2,8}[·•・]\(Reader.H){1,10}) ?(?:[(（]收[)）]|收|亲启|親啟|敬启)(?=\(B)|$)") {
      Reader.isZh($0)
    }
    mark("(?:[她他]叫|我叫|名字(?:是|叫)?)(\(zh)|\(Reader.westName))\(end)", 82) { Reader.isZh($0) || Reader.isWest($0) }
    mark("(?:我是|名字?(?:是|叫|写|寫|填)|姓名(?:写|寫|是|填)|收件人?(?:写|寫|是|填)|写|寫|填)(\(zh)|\(Reader.westName))\(end)", 72) {
      Reader.isZh($0) || Reader.isWest($0)
    }
    let title = "(?:先生|女士|小姐|太太|阿姨|大爷|大姐|师傅|師傅|老师|老師|教授|医生|醫生|老板|老闆|经理|經理)(?=\(B)|$)"
    mark("(?<=^|\(B))(\(zh))\(title)", 70) { Reader.isZh($0) }
    mark("(?<=^|\(B))((?:\(Gaz.zhDouble)|[\(Gaz.zhSingle)])\(title))", 70)
    mark("(?:收[货貨件]人|联系人|聯絡人|姓名)(\(Reader.H){2,4})(?=[\\n\\x01-\\x03,，]|$)", 70) {
      !$0.has(Reader.badTail) && !Reader.NOTNAME.contains($0) && !$0.has("[的了是我你他她它在有请]")
    }
    mark("(?:收[货貨件]人|联系人|聯絡人|姓名)(\\p{Lu}[\\p{L}]+(?: \\p{Lu}[\\p{L}]+)?)(?=\(B)|$)", 70)
    if names.isEmpty { mark("(?<=^|\(B))([\(Gaz.zhSingle)](?:太|总|總|姐|哥|叔|姨))(?=\(B)|$)", 60) }
    mark("(?<=^|\(B))(\(zh))(?:您好|你好|，您好|先生您好|女士您好)") { Reader.isZh($0) }
    let ja = "[\(Reader.H)\(Reader.K)]"
    mark("(?<=^|\(B))(\(Reader.jaName)) ?(?:様|さま|殿|宛て?|さん)(?=\(B)|$)") { Reader.isJa($0) }
    mark("(?<=^|\(B))(\(ja){1,5}(?: \(ja){1,4})?) ?(?:様|さま|殿|宛て?|さん)(?=\(B)|$)") { !$0.has("[市区町村階号館丁番]$|ビル|^(?:お客|皆)|会社|御中|方 ") }
    mark("(?<=^|\(B))(\(Reader.jaName))(?:で(?:大丈夫|お願い|す|OK)|です|と申します)") { Reader.isJa($0) }
    if let m = s.find("(?<=^|\(B))(\(ja){1,5} ?\(ja){1,4})[(（]([\(Reader.K)]{1,8} ?[\(Reader.K)]{1,8})[)）]"), !m.g[1]!.has("[市区町村階号]$") {
      names.append((m.g[1]!, 85))
      if o["假名"] == nil { o["假名"] = m.g[2] }
      fill(m.r, Reader.HIT)
    }
    mark("(?:이름은|성함은|받는 ?분은|이름) ?(\(Reader.koName))(?:으로|로|이에요|예요|입니다|이고|이요|\(B)|$)")
    mark("(?<=^|\(B))(\(Reader.koName)) ?(?:(?:대표|과장|대리|부장|팀장|사장|차장|실장|선생)?님|씨|귀하)(?=\(B)|$)") { !Reader.NOTNAME.contains($0) }
    let w = "[\\p{L}][\\p{L}'’-]*"
    let stop = { (n: String) in
      !n.has("\\b(?:my|the|a|an|me|you|us|it|your|our|his|her|be|get|this|that|here|there|not|just|for|to|in|on|at)\\b", ci: true)
        && !n.has(Reader.westBad, ci: true)
    }
    guard !(s as String).has("[\(Reader.H)\(Reader.K)가-힣]") || (s as String).has("\(Reader.west)") else { return }
    mark(
      "\\b(?:name(?:['’]s| is)|je m['’]appelle|ich heiße|me llamo) (\(w)(?: \(w)){0,2}?)(?= ?(?:[,\\n\\x01-\\x03.;!]| [-–—] |$)| (?:and|here|at)\\b)",
      80, ci: true, stop)
    mark(
      "\\b(?:je suis|ich bin|this is|i['’]?a?m) (\(w)(?: \(w)){0,2}?)(?= ?(?:[,\\n\\x01-\\x03.;!]| [-–—] |$)| (?:and|here|at)\\b)", 72,
      ci: true, stop)
    mark("\\bname (\(Reader.westName))(?=\(B)|$)") { stop($0) }
    mark("\\b(?:it['’]s|its) (\(w) \(w))(?= ?[,\\x01-\\x03\\n]| (?:here|from|at)\\b)", 75, ci: true, stop)
    mark(
      "\\b(?:z\\.? ?Hd\\.?(?: v(?:on|\\.))? (?:Herrn?|Frau)|Herrn?|Frau|Monsieur|Madame|Mme|Mlle|Mr|Mrs|Ms|Miss)\\.? (?:Dr\\.? )?(\(Reader.westName))(?=\(B)|$)",
      75, stop)
    mark("\\b(?:chez|FAO|F\\.A\\.O\\.?):? (\(Reader.westName))(?=\(B)|$)", 75, stop)
    mark("\\bc/o (\(Reader.westName))(?=[,\\x01-\\x03\\n;.]|$)", 45, stop)
    mark(
      "\\b(?:[Aa]n|[Ff]or|[Tt]o|[Aa]ttn:?|[Dd]ear|[Hh]i|[Ff]ür|[Pp]our|[Pp]ara|à) (\(Reader.westName))(?=[,\\x01-\\x03\\n;.]|$| (?:at|on|in|liefern|senden)\\b)",
      75, stop)
  }
  private func company(late: Bool = false) {
    guard o["公司"] == nil else { return }
    let H = Reader.H
    let B = Reader.B
    var P = [
      "(?<=^|\(B))((?:株式会社|有限会社|合同会社|\\(株\\)|주식회사 ?|\\(주\\) ?)[^\\s\\x01-\\x03,，、。|/]{2,30})",
      "(?<=^|\(B))([^\\s\\x01-\\x03,，、。|/:：]{2,30}(?:株式会社|有限会社|\\(株\\)|주식회사|\\(주\\)))(?=\(B)|$)",
      "(?<=^|\(B))([\(H)A-Za-z0-9（）()·&]{2,34}?(?:有限责任公司|有限責任公司|股份有限公司|有限公司|集团公司|集团|集團))(?=\(B)|$)",
      "(?<=^|[\\n\\x01-\\x03,|;]|- )[ \\t]*((?:\\p{Lu}[\\p{L}0-9&'’.-]*|&|of|and|et|und)(?: (?:\\p{Lu}[\\p{L}0-9&'’.-]*|&|of|and|et|und))*,? (?:Inc|LLC|L\\.L\\.C|Ltd|Limited|GmbH|Corp|Corporation|SARL|SAS|S\\.A|AG|KG|PLC|plc|Pty Ltd|Co)\\b\\.?)",
    ]
    if late {
      P = [
        "(?<=^|[\\s\\x01-\\x03,，;；|])([\(H)]{2,20}(?:分?公司|大學|大学|学院|學院|中学|中學|小学|小學|医院|醫院|研究院|事务所|事務所|工作室|出版社|银行|銀行))(?=[\\s\\x01-\\x03,，;；|]|$)"
      ]
    }
    for p in P {
      for m in s.finds(p) {
        let c = m.g[1]!.trim
        if c.has("^(?:寄|送|在|到|我|你|去|放|回|是|给|来|这|那|从|把)|[0-9]+ ?[号號楼樓室]") || late && c.count < 4 { continue }
        o["公司"] = c.has("(?:Inc|Ltd|Corp|Co|S\\.A)$") && m.g[1]!.hasSuffix(".") ? c + "." : c
        fill(m.gr[1], Reader.SEP)
        return
      }
    }
  }
  private func address() {
    guard asian else {
      western()
      return
    }
    if japan() { return }
    if korea() {
      loneZip("[0-9]{5}")
      return
    }
    if taiwan() {
      loneZip("[0-9]{5}(?:[0-9])?")
      if o["邮编"] == nil, let m = s.find("(?<=[ \\x01])([0-9]{3})\\s*\\z") { o["邮编"] = m.g[1] }
      return
    }
    if jp { return }
    if china() {
      loneZip("[0-8][0-9]{5}")
      return
    }
    if hongkong() || street() { return }
    western()
  }
  private func loneZip(_ p: String) {
    if o["邮编"] == nil, let m = s.find("(?<=^|[\\s\\x01-\\x03,，(（])(\(p))(?=$|[\\s\\x01-\\x03,，)）])") {
      o["邮编"] = m.g[1]
      fill(m.r, Reader.HIT)
    }
  }
  private func put(_ from: Int, _ end: Int, _ a: String, _ parts: [(String, String?)], _ detail: String) {
    for (k, v) in parts { if let v = v, !v.isEmpty { o[k] = v } }
    if !detail.isEmpty {
      o["地址"] = a
      o["详细地址"] = detail
    }
    full = detail.has("[0-9一二三四五六七八九十]")
    if end > from { fill(NSRange(location: from, length: end - from), Reader.HIT) }
  }
  private func tidy(_ x: String) -> String { x.swap("[\\s\\x01-\\x03]+", " ").trim }
  private enum Land { case zh, tw, hk, jp, kr }
  private static let zhMark =
    "[0-9]|^[A-Za-z]$|(?:路|街|道|巷|弄|里|胡同|村|镇|鎮|乡|鄉|鄰|庄|莊|屯|组|組|号|號|楼|樓|栋|棟|幢|座|室|层|層|单元|單元|门|門|户|院|园|園|苑|邨|城|厦|廈|场|場|店|仓库|库|柜|櫃|站|区|區|期|中心|公寓|花园|驿站|段|国际|家园|嘉园|名都|府|湾|山庄|别墅|宿舍|学校|大学|大學|学院|學院|中学|中學|小学|小學|医院|醫院|研究所|研究院|酒店|宾馆|饭店|超市|商城|市场|市場|食堂|图书馆|实验室|档|铺|舖|大道|广场|前台|对面|旁|口|内|交叉口|街道|办事处|丰巢|地下|[门梯户手][左右]|[路街口院侧][东西南北]|[东西南北](?:侧|面|边|头))$"
  private static let jpMark =
    "[0-9]|(?:ビル|ビルディング|マンション|ハイツ|コーポ|荘|館|会館|タワー|レジデンス|アパート|メゾン|ハウス|パレス|寮|旅館|ホテル|民宿|階|号室|号|番|番地|棟|プラザ|センター|ヒルズ|コート|ガーデン|部屋|大学|病院|学校|工場|本社|支店|役所|町|丁目|上ル|下ル|入ル)|^(?:ペンション|メゾン|ハイツ|コーポ|パーク|ホテル|グラン|ロイヤル)"
  private static let krMark =
    "[0-9]+(?:층|동|호|번지|호실|번길|F|관|차|단지|[-,0-9])*$|^[A-Za-z지하]{1,2}[0-9]*(?:동|호|층)?$|(?:빌딩|타워|아파트|빌라|오피스텔|상가|센터|프라자|플라자|맨션|하우스|로|길|동|리|읍|면|층|호|관|단지|마을|캐슬|파크|시티|스퀘어|병원|학교|대학교|대학|시청|구청|역|상가|몰|자이|래미안|푸르지오|힐스테이트|아이파크|더샵)$"
  private func addrish(_ t: String, _ L: Land) -> Bool {
    switch L {
    case .jp: return t.has(Reader.jpMark)
    case .kr: return t.has(Reader.krMark)
    default: return t.has(Reader.zhMark)
    }
  }
  private func nameish(_ t: String, _ L: Land) -> Bool {
    switch L {
    case .jp: return Reader.isJa(t) || t.has("^(?:\(Gaz.jpSur))$")
    case .kr: return Reader.isKo(t) && !t.has("(?:빌딩|타워|상가|동|로|길|리)$")
    default: return Reader.isZh(t)
    }
  }
  private func tail(_ start: Int, _ L: Land) -> (text: String, end: Int, zip: String?) {
    var i = start
    var end = start
    var out = ""
    var zip: String?
    var n = 0
    let word = "[^\\s\\x01-\\x03,，、;；。!！?？|~～:：()（）「」“”\"]+"
    let strong = "^[0-9A-Za-z]{1,5}(?:[-之][0-9A-Za-z]+)*(?:号|號|楼|樓|栋|棟|幢|座|室|层|層|单元|F|階|号室|층|동|호|번지|\\b)|^(?:地下|지하|B)[0-9一二三]"
    while i < s.length, n < 16 {
      let c = s.substring(with: NSRange(location: i, length: 1))
      if c == " " || c == "\t" {
        i += 1
        continue
      }
      if "\u{1}\u{2}\u{3}".contains(c) {
        if out.isEmpty, let m = s.find("\\G[\\x01-\\x03\\s]+", from: i) {
          i = m.end
          continue
        }
        break
      }
      if c == "\n" {
        if out.isEmpty {
          i += 1
          continue
        }
        guard let w = s.find("\\G\\n[ \\t]*(\(word))([^\\n]*)", from: i), let t = w.g[1], addrish(t, L), !nameish(t, L),
          !Reader.isCompany(t), !t.has("^[0-9]{3,}$"), !t.has("^(?:\(Gaz.cnProv)|\(Gaz.jpPref)|\(Gaz.twCounty)|(?:\(Gaz.cnCity))市)"),
          !(w.all).has("(?:하세|합니|なお|です|ます|请|請|谢|謝|不|别|放|的|了)")
        else { break }
        out += " "
        i += 1
        continue
      }
      if c == "(" || c == "（" {
        guard let m = s.find("\\G[(（]([^)）\\n]*)[)）]", from: i) else { break }
        let x = m.g[1]!
        if L == .kr, let z = x.grab("^\\s*([0-9]{5})\\s*$", 1) {
          zip = z
          i = m.end
          end = i
          continue
        }
        let keep =
          L == .kr
          ? x.has("^[가-힣0-9, -]{2,24}$") && x.has("[동리가읍면]|아파트")
          : x.count < 16 && x.has(L == .jp ? Reader.jpMark : "(?:号|號|楼|樓|栋|座|室|层|门|区|期|旁|口|内|对面|大厦|大廈|小区)$")
            && !x.has("[打请請不别別放写寫到原搬收叫要的了\\x01，,]|备注")
        if keep, !out.isEmpty {
          out += gap(i) + m.all
          end = m.end
        }
        i = m.end
        if out.isEmpty { continue }
        if !keep { end = max(end, i) }
        continue
      }
      if ",，、".contains(c) {
        if out.isEmpty {
          i += 1
          continue
        }
        guard let w = s.find("\\G[,，、]\\s*(\(word))", from: i), let t = w.g[1],
          t.has(strong)
            || L != .jp && L != .kr
              && t.has(
                "(?:大厦|大廈|小区|小區|花园|花園|公寓|广场|廣場|中心|苑|[0-9A-Za-z一二三四五六七八九十]+(?:室|号|號|楼|樓|栋|棟|幢|层|層|单元|單元|座|户|门|房)|[\(Reader.H)A-Z][0-9]{2,5})$"
              ) && !t.has("[放送寄打到了的在是我你他要请請收取]"),
          !nameish(t, L), !t.has("^[0-9]{5,}$"), t.count < 24
        else {
          if let z = s.find("\\G[,，] ?([0-9]{6})(?![0-9])", from: i), L == .zh {
            zip = z.g[1]
            end = z.end
          }
          break
        }
        out += L == .kr ? ", " : c
        i += 1
        continue
      }
      guard let w = s.find("\\G" + word, from: i) else { break }
      var t = w.all
      if !out.isEmpty {
        let digits = [Land.tw: "^[0-9]{3}(?:[0-9]{2,3})?$", .zh: "^[0-9]{6}$", .kr: "^[0-9]{5}$"][L]
        if let d = digits, t.has(d), after(w.end, 3).has("^\\s*(?:$|[\\n\\x01-\\x03,，])|^ *[^0-9\\s]"),
          L != .tw || !after(w.end, 3).has("^ ?[號号樓楼巷弄]"), L != .kr || !out.has("[로길]$")
        {
          if zip == nil { zip = t }
          i = w.end
          end = i
          continue
        }
        let village = L != .jp && L != .kr && s.find("\\G +[0-9]+ ?(?:号|號|组|組|栋|棟|幢|楼|樓|室|弄|单元|社)", from: w.end) != nil
        if nameish(t, L) && !village || L == .kr && Reader.isKo(t) && out.has("(?:[0-9]|층|호)$") { break }
        if t.has("^[0-9]{4}[级級届屆]|^(?:转|轉|收|电话|電話|手机|TEL|tel|Tel)$") { break }
        if L == .jp, t.has("^\(Reader.H){1,3}$"), !t.has("[階号棟館荘寮]$"),
          let nx = s.find("\\G +([\(Reader.H)\(Reader.K)]{1,4})(?=$|[\\s\\x01-\\x03])", from: w.end), !nx.g[1]!.has("ビル|階")
        {
          break
        }
        if !addrish(t, L) {
          if L == .kr, t.count < 12, s.find("\\G +\(word) +(?:\(word) +)?[0-9]+(?:호|층|동)(?![가-힣])", from: w.end) != nil {
            out += " " + t
            i = w.end
            end = i
            n += 1
            continue
          }
          guard let nx = s.find("\\G +(\(word))", from: w.end), addrish(nx.g[1]!, L), nx.g[1]!.has("^[0-9A-Z]"), !nameish(nx.g[1]!, L),
            t.count < 12, !t.has("[请請谢謝不别別放写寫的了我您ㅋㅎ]|(?:시|요|에|은|는|は|を|に)$")
          else { break }
        }
        if t.has("[请請谢謝您我]|^(?:放|送|别|別|不|勿|打|到|急|快递|快遞|周[一二三四五六日末]|週|工作日|白天|晚上|下午|上午|之前|旧|舊)|麻烦|备注|おねがい|お願い|주세요") { break }
      }
      if L == .zh,
        let cut = t.ns.find(
          "(?<=[0-9号室楼层栋座])(?:和|或者?|以及|及|跟|、)?(?=(?:\(Reader.H){2,3}省|(?:北京|上海|天津|重庆|\(Gaz.cnCity))市)\(Reader.H){1,6}?(?<!校)[市区县])")
      {
        out += (out.isEmpty || out.hasSuffix(" ") ? "" : gap(i)) + t.ns.substring(to: cut.r.location)
        end = i + cut.r.location
        break
      }
      if L != .jp, L != .kr, let cut = t.ns.find("(?<=[0-9号號室楼樓栋座层層户柜站])(?:就行|就好|就可以|即可|收$|\(Reader.DOING)|谢谢|謝謝|麻烦|哈$|哦$|喔$|吧$|啦$|的$)") {
        t = t.ns.substring(to: cut.r.location)
        out += (out.isEmpty || out.hasSuffix(" ") ? "" : gap(i)) + t
        end = i + t.ns.length
        break
      }
      if names.isEmpty,
        let g = t.ns.find(L == .jp ? "(?<=[0-9階室号F])(\(Reader.jaName))$" : L == .kr ? "(?!)" : "(?<=[0-9号號室楼樓栋座层層户])(\(Reader.zhName))$"),
        L == .jp ? Reader.isJa(g.all) : Reader.isZh(g.all) && !g.all.has("^[米楼樓路层單单门]|[东東西南北]$|[城园園苑里门門场場庄莊口内旁期院中心]$"),
        after(w.end, 1).has("^(?:$|[\\n\\x01 ,，])")
      {
        names.append((g.all, 65))
        t = t.ns.substring(to: g.r.location)
        out += (out.isEmpty || out.hasSuffix(" ") ? "" : gap(i)) + t
        end = w.end
        break
      }
      out += (out.isEmpty || out.hasSuffix(" ") || out.hasSuffix(",") || out.hasSuffix("，") ? "" : gap(i)) + t
      i = w.end
      end = i
      n += 1
    }
    return (out.trim, end, zip)
  }
  private func gap(_ i: Int) -> String { i > 0 && before(i, 1).has("[\\s]") ? " " : "" }
  private func zipBefore(_ i: Int, _ p: String) -> String? {
    guard o["邮编"] == nil, let m = before(i, 12).ns.find("(?<![0-9A-Za-z-])[(（]?(\(p))[)）]?[ \\n]*$") else { return nil }
    let at = i - before(i, 12).ns.length + m.r.location
    fill(NSRange(location: at, length: m.r.length), Reader.HIT)
    return m.g[1]
  }
  private func japan() -> Bool {
    let X = "[\(Reader.H)\(Reader.K)ヶケ]"
    let city =
      "(?:(?:\(Gaz.jpBig))市\(X){1,4}?区|(?:四日市|廿日市|野々市|八日市場|余市)[市町]|[\(Reader.H)\(Reader.K)&&[^市区]]{1,5}郡[\(Reader.H)\(Reader.K)&&[^市区]]{1,6}?[町村](?!町)|\(X){1,6}?市(?!市)(?:\(X){1,3}区)?|\(X){1,5}?区|\(X){1,6}?[町村])"
    jp =
      (s as String).has("[\(Reader.K)]|丁目|番地|〒|県|(?:\(Gaz.jpBig))市\(X){1,4}区") || o["邮编"]?.has("^[0-9]{3}-[0-9]{4}$") == true
      || (o["手机号"] ?? "").has("^0[789]0")
    let tokyo = "(?:\(X){1,4}?区|\(X){1,5}?市(?!市)|\(X){1,6}?[町村])"
    var P: [(String, Bool)] = [("(東京都) ?(\(tokyo))", true), ("(\(Gaz.jpPref)) ?(\(city))", true)]
    if jp { P.append(("(?<![\(Reader.H)])()((?:\(Gaz.jpBig))市(?:\(X){1,4}?区)?|(?:\(Gaz.jpWard))区)(?=\(X))", false)) }
    for (p, pref) in P {
      for m in s.finds(p) {
        let t = tail(m.end, .jp)
        guard t.text.has("[0-9一二三四五六七八九十]"), pref || t.text.has("[0-9]-[0-9]|丁目|番|[町通]") else { continue }
        if let z = zipBefore(m.r.location, "[0-9]{3}-?[0-9]{4}") { o["邮编"] = z }
        let head = m.all
        put(
          m.r.location, t.end, head + gap(m.end + leading(m.end)) + t.text,
          [("省", m.g[1]), ("市", m.g[2]), ("省市区", pref ? m.g[1]! + " " + m.g[2]! : nil)], t.text)
        return true
      }
    }
    return false
  }
  private func leading(_ i: Int) -> Int { s.find("\\G[ \\t]*", from: i)?.r.length ?? 0 }
  private func korea() -> Bool {
    guard (s as String).has("[가-힣]") else { return false }
    let si = "[가-힣]{1,5}(?:시|군|구)(?= )"
    for (p, must) in [("(?<![가-힣])(\(Gaz.krProv)) +((?:\(si) +){0,2})", false), ("(?<![가-힣])()((?:\(si) +){1,2})", true)] {
      for m in s.finds(p) {
        let t = tail(m.end, .kr)
        guard t.text.has("[가-힣0-9](?:로|길)(?: ?[0-9]+(?:번)?길)? ?(?:지하 ?)?[0-9]|[동리가] (?:산 ?)?[0-9]|(?:아파트|[동리]) .*[0-9]+(?:동|호|번지)"),
          !must || t.text.has("(?:로|길|동|리|가) ?[0-9]")
        else { continue }
        if o["邮编"] == nil { if let z = t.zip ?? zipBefore(m.r.location, "[0-9]{5}|[0-9]{3}-[0-9]{3}") { o["邮编"] = z } }
        let city = m.g[2]!.trim
        put(
          m.r.location, t.end, [m.g[1]!, city, t.text].filter { !$0.isEmpty }.joined(separator: " "),
          [("省", m.g[1]), ("市", city), ("省市区", city.isEmpty || m.g[1]!.isEmpty ? nil : m.g[1]! + " " + city)], t.text)
        let z = after(t.end, 12).ns.find("^\\s*[(（]?(?:우 ?[:：]? ?)?([0-9]{5})(?![0-9-])")
        if o["邮编"] == nil, let z = z {
          o["邮编"] = z.g[1]
          fill(NSRange(location: t.end, length: z.r.length), Reader.HIT)
        }
        return true
      }
    }
    return false
  }
  private func taiwan() -> Bool {
    let H = Reader.H
    let dist = "(?:[前平左]鎮[區区]|新市[區区]|\(H){1,3}?[區区鄉乡鎮镇市])"
    for m in s.finds("(\(Gaz.twCounty)) ?(\(dist))|(?<!\(H))(\(Gaz.twBare))(\(H){1,2}?[區区])") {
      let t = tail(m.end, .tw)
      let P = m.g[1] ?? m.g[3]!
      let D = m.g[2] ?? m.g[4]!
      guard t.text.has("[0-9一二三四五六七八九十]+ ?(?:之[0-9]+)?(?:號|号|巷|弄|鄰|樓|楼|段)|[0-9]") else { continue }
      if o["邮编"] == nil, let z = zipBefore(m.r.location, "[0-9]{3}(?:[0-9]{2,3})?") ?? t.zip { o["邮编"] = z }
      put(m.r.location, t.end, m.all + t.text, [("省", P), ("区", D), ("市", P.hasSuffix("市") ? P : D), ("省市区", P + " " + D)], t.text)
      return true
    }
    for m in s.finds("(?<!\(H))((?:竹北|苗栗|頭份|彰化|員林|南投|斗六|太保|朴子|屏東|宜蘭|花蓮|[台臺]東|馬公)市)") {
      let t = tail(m.end, .tw)
      guard t.text.has("[0-9]+ ?(?:之[0-9]+)?(?:號|号|巷|弄)") else { continue }
      if o["邮编"] == nil, let z = zipBefore(m.r.location, "[0-9]{3}(?:[0-9]{2,3})?") ?? t.zip { o["邮编"] = z }
      put(m.r.location, t.end, m.all + t.text, [("区", m.all), ("市", m.all)], t.text)
      return true
    }
    return false
  }
  private static let NOTPLACE = "(?![东西南北中]?[一二三四五六七八九十]?(?:路|街|大道|道(?![里外])|巷|弄|桥|站|城(?!区)|机场|大厦|大学|银行|分行|公园|广场|宾馆|饭店|酒店))"
  private static let dist =
    "(?:(?:工业园区|[市新][中南北辖]?区|[路道镇乡]?[\\p{Han}&&[^路街道巷弄号村镇乡区县市的了在到是和与，、]]{1,14}?(?:经济技术开发区|高新技术产业开发区|开发区|自治县|自治旗|林区|新区|特区|矿区|工业园区))|市[中南北]区|新市区|[\\p{Han}&&[^的了在到是]][\\p{Han}&&[^路街道巷弄号村镇乡区县市的了在到是]]{0,5}(?:(?<![小社园校厂库景])区|县|市(?![场区政民])|(?<=[左右中前后特克喇沁翁牛敖汉鲁科尔])旗|左旗|右旗))"
  private func china() -> Bool {
    let H = Reader.H
    let N = Reader.NOTPLACE
    let sp = "[ ,，\\x01-\\x03]*"
    let city = "(?:(?:\(Gaz.cnCity))(?:市(?!场)|地区|盟|\(H){0,10}?自治州|州(?![路街大市]))|(?:\(Gaz.cnCity))(?![市县区州])\(N))"
    let start =
      "(?:(?<!\(H))|(?<=[在到寄是]))(?:\(Gaz.cnDistName))区(?=\(H))|\(Gaz.cnProv)\(N)|\(Gaz.cnMuni)(?!市)\(N)|\(city)|(?:\(Gaz.cnCounty))市(?![场区])|(?<![\(H)])(?!中[国國])\(H){2,4}?(?:省|自治区)(?=\(H){2,5}市)|(?<![\(H)])(?!中[国國])[\\p{Han}&&[^址到是在寄]]{2,4}?市(?=\(H){1,4}[区县])"
    for m in s.finds(start) {
      var at = m.r.location
      var prov: String?
      var town: String?
      var area: String?
      var sure = 0
      func eat(_ p: String) -> String? {
        guard let x = s.find("\\G\(sp)(\(p))", from: at) else { return nil }
        at = x.end
        return x.g[1]
      }
      if let p = eat("\(Gaz.cnProv)\(N)|\(H){2,4}?(?:省|自治区)(?=\(sp)\(H){2,5}市)") {
        prov = p
        if p.hasSuffix("省") || p.hasSuffix("区") { sure += 1 }
      }
      if prov == nil, let c = eat("\(Gaz.cnMuni)(?!市)\(N)") {
        prov = c
        town = c
        if c.hasSuffix("市") { sure += 1 }
        if let c2 = eat("\(c.prefix(2))市") { town = c2 }
        _ = eat("市辖区|县(?=\(H){2,4}[县区])")
      }
      if town == nil {
        let county = s.find("\\G\(sp)(?:\(Gaz.cnCounty))市", from: at) != nil
        let sub = s.find("\\G\(sp)(?:\(Gaz.cnCounty))市\(sp)\(H){1,4}?(?<![小社园校])区(?!\(H)?[0-9])", from: at) != nil
        if !county || sub || s.find("\\G\(sp)(?:\(Gaz.cnCity))市", from: at) != nil,
          let c = eat(
            city + "|\(H){2,4}?市(?=\(sp)\(H){1,5}[区县市])" + (prov != nil && prov!.hasSuffix("省") ? "|\(H){2,5}?市(?!\(H)?[场])" : ""))
        {
          town = c
          if c.hasSuffix("市") || c.hasSuffix("州") || c.hasSuffix("盟") || c.hasSuffix("地区") { sure += 1 }
        }
      }
      if let t = town {
        let bare = t.swap("市$", "")
        if let a = Gaz.cnDistAll[bare], let d = eat("(?:\(a))(?![区县市])(?:新区)?\(N)") { area = d }
      }
      if area == nil, let d = eat(town == nil ? "(?:\(Gaz.cnCounty))市|(?:\(Gaz.cnDistName))区|\(Reader.dist)" : Reader.dist) {
        if town != nil || prov != nil || d.hasSuffix("市") || d.has("^(?:\(Gaz.cnDistName))区$") {
          area = d
          sure += 1
        }
      }
      if area == nil, prov != nil || town != nil, let d = eat("(?:\(Gaz.cnCounty))(?![区县市])\(N)(?=\(H))") { area = d }
      guard prov != nil || town != nil || area != nil else { continue }
      let levels = [prov, town == prov ? nil : town, area].compactMap { $0 }.count
      let headEnd = at
      let t = tail(at, .zh)
      let door = t.text.has(
        "[0-9一二三四五六七八九十百]+ ?(?:[-之][0-9]+)?(?:号|號|弄|栋|幢|楼|室|层|单元|座|组|米|巷|户|档|铺|社|队)(?!线|方案|选手)|[0-9A-Za-z]-?[0-9]{2,}$|[A-Z][0-9]+(?:-[0-9]+)?|[路街道巷村] ?[0-9]+"
      )
      let place = t.text.has("(?:路|街|道|巷|村|镇|乡|小区|大厦|广场|花园|公寓|苑|园区|交叉口|学校|大学|医院)(?:$|[\(H) ])")
      let region = s.substring(with: NSRange(location: m.r.location, length: headEnd - m.r.location))
      let labelled = before(m.r.location, 1).has("\\x02")
      if door && (sure > 0 || levels > 1 || t.text.has("^\(H){1,10}?(?:路|街|道|巷|弄|村|小区)[^0-9]{0,8}[0-9]"))
        || place && !door && sure > 1 && t.text.count > 3 && !t.text.has("[的了我]|集散|转运|中转")
      {
        if o["邮编"] == nil { if let z = t.zip ?? zipBefore(m.r.location, "[0-9]{6}") { o["邮编"] = z } }
        put(
          m.r.location, t.end, tidy(region.swap("[,，]", "")) + gap(headEnd + leading(headEnd)) + t.text,
          [
            ("省", prov), ("市", town), ("区", area),
            ("省市区", town == nil ? nil : [prov, town, area].compactMap { $0 }.joined(separator: " ")),
          ], t.text)
        if t.text.isEmpty { o["地址"] = nil }
        return true
      }
      if t.text.isEmpty || labelled, levels > 1, sure > 1, labelled || (s as String).trim.count == region.trim.count {
        put(
          m.r.location, headEnd, region,
          [
            ("省", prov), ("市", town), ("区", area),
            ("省市区", town == nil ? nil : [prov, town, area].compactMap { $0 }.joined(separator: " ")),
          ], "")
        return true
      }
    }
    return false
  }
  private func hongkong() -> Bool {
    for m in s.finds("(?:\(Gaz.hkArea)|\(Gaz.hkPlace))") {
      let t = tail(m.r.location, .hk)
      guard t.text.has("[0-9]+ ?[A-Z]?(?:號|号|樓|楼|室|座|地下|字樓)"), t.text.has("道|街|路|邨|苑|里|徑|圍|村|城|閣|大廈|大厦|廣場|中心|花園") else { continue }
      put(m.r.location, t.end, t.text, [], t.text)
      o["详细地址"] = nil
      return true
    }
    if (s as String).has("\\b(?:Kowloon|Hong Kong|New Territories|N\\.?T\\.?|KLN|HK)\\b", ci: true) { return hkEnglish() }
    return false
  }
  static let DOING = "(?:开会|開會|见面|見面|集合|碰头|碰面|吃饭|吃飯|聚餐|面试|面試|报到|報到|签到|培训|等你|等我|见$)"
  private func street() -> Bool {
    let H = "[\\p{Han}&&[^的了我你他是在到寄送从]]"
    for m in s.finds("(?<=^|\(Reader.B)|[在到寄送是])\(H){1,12}?(?:路|街|大道|巷|弄|胡同|村|镇|小区|大厦|花园|公寓)") {
      let t = tail(m.r.location, .zh)
      guard t.text.has("(?:路|街|道|巷|弄|胡同|村|镇|小区|大厦|花园|公寓)[^，。]{0,12}?[0-9]+(?:-[0-9]+)? ?(?:号(?!线|方案)|弄|栋|幢|楼|室|单元|座)"), t.text.count < 60,
        !after(t.end, 4).has("^ ?\(Reader.DOING)")
      else { continue }
      put(m.r.location, t.end, t.text, [], t.text)
      return true
    }
    return false
  }
  private typealias Part = (t: String, r: NSRange)
  private static let isHouse =
    "^(?:The|Old|Résidence|Residence|Résid\\.|Bâtiment|Bât\\.|Immeuble|Domaine|Villa) [\\p{L} '’-]+$|\\b(?:House|Cottage|Court|Lodge|Farm|Barn|Mill|Building|Towers?|Hall|Villa|Mansions?|Centre|Center|Plaza|Estate|Works|Rectory|Vicarage|Apartments|Chambers|Wharf|College|University|Hospital|School|Abbey|Priory|Manor|Grange)$"
  private static let door =
    "(?<=^|\\s)(?:(?:\(Gaz.unit))\\b\\.? ?#?[0-9a-z]{1,5}\\b|p\\.? ?o\\.? ?box|(?:lg|ug|[gblmu])/f\\b|(?:rr|hc) ?[0-9]+,? box|(?:highway|hwy|county road|route|rte) ?[0-9]+\\b|[nsew][0-9]{3,}[nsew]?[0-9]*\\b|[0-9]+(?:st|nd|rd|th) (?:floor|fl)\\b|ground floor|[0-9]+[a-z]?(?:[-/][0-9a-z]+)*\\b|[0-9]+-[0-9]+)"
  private func addrPart(_ p: String) -> Bool {
    p.has(Reader.door, ci: true)
      && (p.has("^(?:\(Reader.door))", ci: true) || p.has("\\b\(Gaz.street)\\b", ci: true)
        || p.has("\\b\(Gaz.unit)\\b|p\\.? ?o\\.? ?box", ci: true))
  }
  private func partsBefore(_ at: Int) -> [Part] {
    let cut = s.finds("[\\x01-\\x03|;]|\\n[ \\t]*\\n").last { $0.end <= at }?.end ?? 0
    let pre = s.substring(with: NSRange(location: cut, length: at - cut)).ns
    return pre.finds("(?:(?! [-–—] )[^,\\n])+").compactMap { m in
      guard let k = m.all.ns.find("[^\\s–—-].*[^\\s–—-]|[^\\s–—-]") else { return nil }
      return (k.all, NSRange(location: cut + m.r.location + k.r.location, length: k.r.length))
    }
  }
  private func streetStart(_ P: [Part], noNumber: Bool = false) -> Int? {
    guard
      var k = P.lastIndex(where: { addrPart($0.t) })
        ?? (noNumber ? P.lastIndex(where: { $0.t.has("\\b\(Gaz.street)$", ci: true) || $0.t.has(Reader.isHouse) }) : nil)
    else { return nil }
    let between = { (i: Int) in
      i > 1 && self.addrPart(P[i - 2].t) && P[i - 2].t.has("^(?:\(Reader.door))", ci: true) && !Reader.isCompany(P[i - 1].t)
    }
    while k > 0, addrPart(P[k - 1].t) || P[k - 1].t.has(Reader.isHouse) || between(k) { k -= 1 }
    return P[k].r.location + (P[k].t.ns.find(Reader.door, ci: true)?.r.location ?? 0)
  }
  private func splitCity(_ p: Part) -> (street: NSRange, city: NSRange)? {
    let dir = "(?: (?:N|S|E|W|NE|NW|SE|SW|O)\\b\\.?)?"
    let unit = "(?:,? *(?:#|(?:\(Gaz.unit))\\b\\.? ?#?)[0-9a-z-]+)*"
    let qc = "(?:Montr[ée]al|Qu[ée]bec|Laval|Gatineau|Longueuil|Sherbrooke|L[ée]vis|Trois-Rivi[èe]res|Ottawa|Saguenay|Terrebonne|Brossard)"
    if let m = p.t.ns.find(
      "^(.*?[0-9]+ ?(?:bis |ter )?(?:rue|boul\\.?|boulevard|avenue|av\\.|chemin|rang|route|place|côte) .+?) +(\(qc))$", ci: true)
      ?? p.t.ns.find(
        "^(.*?[0-9]+ (?:rue|boul\\.?|boulevard|avenue|av\\.|chemin|rang|route|place|côte) [^0-9]+?(?: (?:Est|Ouest|Nord|Sud|[EONS])\\b\\.?\(unit)|(?:,? *(?:#|(?:\(Gaz.unit))\\b\\.? ?#?)[0-9a-z-]+)+)) +([^0-9]{2,30})$",
        ci: true)
    {
      return (
        NSRange(location: p.r.location + m.gr[1].location, length: m.gr[1].length),
        NSRange(location: p.r.location + m.gr[2].location, length: m.gr[2].length)
      )
    }
    guard
      let m = p.t.ns.find(
        "^(.*?[0-9].*?(?:\\b\(Gaz.street)\\b\\.?(?! (?:\(Gaz.street))\\b)\(dir)\(unit)|p\\.? ?o\\.? ?box [0-9]+)) +([^0-9]{2,40})$",
        ci: true)
    else { return nil }
    return (
      NSRange(location: p.r.location + m.gr[1].location, length: m.gr[1].length),
      NSRange(location: p.r.location + m.gr[2].location, length: m.gr[2].length)
    )
  }
  private func flat(_ a: Int, _ b: Int) -> String {
    s.substring(with: NSRange(location: a, length: b - a)).swap("\\s*,?\\s*\\n\\s*", ", ").swap(" +", " ").trimmingCharacters(
      in: CharacterSet(charactersIn: " ,-–—\n"))
  }
  private func western() {
    let zipUS = "[0-9]{5}(?:-[0-9]{4})?"
    let zipCA = "[A-Z][0-9][A-Z][ -]?[0-9][A-Z][0-9]"
    let zipGB = "[A-Z]{1,2}[0-9][A-Z0-9]? ?[0-9][A-Z]{2}"
    for (p, ci) in [
      ("(?<=[\\s,(])(\(Gaz.usFull)|\(Gaz.usAbbr))\\b\\.?,?(?:\\s*(?:USA|United States),?)?\\s+\\(?(\(zipUS))(?![0-9-])\\)?", true),
      ("(?<=[\\s,(])\\(?(\(Gaz.caProv))\\)?,?\\s+(\(zipCA))\\b", true),
      (
        "(?<=[\\s,(])(NSW|VIC|QLD|WA|SA|TAS|NT|ACT|New South Wales|Victoria|Queensland|South Australia|Western Australia|Tasmania)\\.?,?\\s+([0-9]{4})(?![0-9])",
        true
      ), ("(?<=,)\\s*(\(Gaz.usAbbr)|\(Gaz.usFull))()(?=\\s*(?:$|[\\x01-\\x03,.]))", false),
    ] {
      for m in s.finds(p, ci: ci) {
        if state(m) {
          country()
          return
        }
      }
    }
    for m in s.finds("\\b(\(zipGB)|(?:[AC-FHKNPRTV-Y][0-9]{2}|D6W) ?(?=[A-Z0-9]*[0-9])[0-9AC-FHKNPRTV-Y]{4})\\b", ci: true) {
      if britain(m) {
        country()
        return
      }
    }
    if romaji() || pinyin() || singapore() || europe() {
      country()
      return
    }
    if hkEnglish() { return }
    for m in s.finds(
      "(?<=^|[\\n\\x01-\\x03,;|])[ \\t]*([0-9]{1,5}[A-Za-z]?(?: [\\p{Lu}0-9][\\p{L}0-9'’.]*){1,4}? \(Gaz.street)\\b\\.?(?:,? (?:#|(?:\(Gaz.unit))\\b\\.? ?)[0-9A-Za-z-]+)?)(?=$|[\\n\\x01-\\x03,;|])",
      ci: true)
    {
      let a = m.g[1]!
      guard a.has("[A-Z]") || a.has("^[0-9]+ \\S+ \\S+$") else { continue }
      put(m.r.location, m.end, a, [], a)
      return
    }
  }
  private func country() {
    for m in s.finds(
      "(?<=\\x01)[ ,.]*\\n?[ ]*(?:USA|U\\.S\\.A\\.|United States(?: of America)?|UK|United Kingdom|England|Scotland|Wales|N\\.? Ireland|Northern Ireland|Ireland|Canada|Australia|Japan|South Korea|Korea|China|Deutschland|Germany|France|Singapore)\\b"
    ) { fill(m.r, Reader.HIT) }
  }
  private func state(_ m: M) -> Bool {
    var P = partsBefore(m.r.location)
    guard let last = P.last else { return false }
    var city = ""
    var end = last.r.location + last.r.length
    if !last.t.has("[0-9]"), P.count > 1, last.t.split(separator: " ").count < 5 {
      city = last.t
      P.removeLast()
      end = P.last!.r.location + P.last!.r.length
    } else if let c = splitCity(last) {
      city = s.substring(with: c.city)
      end = c.street.location + c.street.length
    }
    city = city.swap("^(?:in|at) ", "")
    guard !city.isEmpty, !city.has("[\(Reader.H)]"), let a = streetStart(P), a < end else { return false }
    let zip = m.g[2] ?? ""
    let stEnd = m.gr[1].location + m.gr[1].length
    if !zip.isEmpty { o["邮编"] = zip }
    put(a, m.end, flat(a, stEnd).swap("[()]", ""), [("省", m.g[1]), ("市", city)], flat(a, end))
    return true
  }
  private func britain(_ m: M) -> Bool {
    var P = partsBefore(m.r.location)
    guard let end0 = P.last.map({ $0.r.location + $0.r.length }) else { return false }
    var city = ""
    var end = end0
    func pop() {
      let l = P.removeLast()
      city = l.t
      end = P.last.map { $0.r.location + $0.r.length } ?? l.r.location
    }
    if P.count > 2, P.last!.t.has("^\(Gaz.gbCounty)$"), !P.last!.t.has("^\(Gaz.gbCity)$"), !P[P.count - 2].t.has("[0-9]") { P.removeLast() }
    if P.count > 1, !P.last!.t.has("[0-9]") || P.last!.t.has("^Dublin [0-9]+W?$") {
      pop()
    } else if let c = splitCity(P.last!) {
      let tail = s.substring(with: c.city)
      if let k = tail.ns.find("(?:^| )(\(Gaz.gbCity))$", ci: true) {
        city = k.g[1]!
        end = c.city.location + k.gr[1].location
      } else {
        city = tail
        end = c.street.location + c.street.length
      }
    }
    guard let a = streetStart(P, noNumber: true), a < end else { return false }
    o["邮编"] = m.g[1]
    if city.isEmpty, let c = s.find("\\G,? ?(\(Gaz.gbCity))\\b", from: m.end) {
      put(a, c.end, flat(a, end0) + ", " + c.g[1]!, [("市", c.g[1])], flat(a, end))
      return true
    }
    put(a, m.end, flat(a, end0), [("市", city)], flat(a, end))
    return true
  }
  private func romaji() -> Bool {
    let u = "\\p{Lu}[\\p{L}']+-(?:ku|shi|gun|cho|machi|gu|si)"
    guard let m = s.find("(\(u)(?:,? \(u))*),? +(\\p{Lu}\\p{L}+(?:-(?:to|fu|ken|do))?)(?:,? +([0-9]{3}-?[0-9]{4}|[0-9]{5})(?![0-9]))?")
    else { return false }
    let P = partsBefore(m.r.location)
    guard let a = streetStart(P), let l = P.last else { return false }
    if let z = m.g[3] { o["邮编"] = z }
    put(a, m.end, flat(a, m.gr[2].location + m.gr[2].length), [("省", m.g[2]), ("市", m.g[1])], flat(a, l.r.location + l.r.length))
    return true
  }
  private func pinyin() -> Bool {
    let prov =
      "(?:Beijing|Shanghai|Tianjin|Chongqing|Hebei|Shanxi|Liaoning|Jilin|Heilongjiang|Jiangsu|Zhejiang|Anhui|Fujian|Jiangxi|Shandong|Henan|Hubei|Hunan|Guangdong|Hainan|Sichuan|Guizhou|Yunnan|Shaanxi|Gansu|Qinghai|Inner Mongolia|Guangxi|Ningxia|Xinjiang|Tibet)"
    guard
      let m = s.find(
        "(\\p{Lu}\\p{L}+(?: \\p{L}+)? (?:District|County|New Area)),\\s*(\\p{Lu}\\p{L}+(?:'\\p{L}+)?(?: City)?)(?:,\\s*(\(prov)(?: Province)?))?,?\\s*([0-9]{6})?(?![0-9])"
      )
    else { return false }
    let P = partsBefore(m.r.location)
    guard let a = streetStart(P), let l = P.last else { return false }
    if let z = m.g[4] { o["邮编"] = z }
    let muni = m.g[2]!.has("^(?:Beijing|Shanghai|Tianjin|Chongqing)")
    let e = m.gr[3].location == NSNotFound ? m.gr[2] : m.gr[3]
    put(
      a, m.end, flat(a, e.location + e.length), [("区", m.g[1]), ("市", m.g[2]), ("省", m.g[3] ?? (muni ? m.g[2] : nil))],
      flat(a, l.r.location + l.r.length))
    return true
  }
  private func singapore() -> Bool {
    guard let m = s.find("(?:,? *\\bSingapore|\\bS)\\s?\\(?([0-9]{6})\\)?(?![0-9])", ci: true) else { return false }
    let P = partsBefore(m.r.location)
    guard let a = streetStart(P), let l = P.last else { return false }
    o["邮编"] = m.g[1]
    let d = flat(a, l.r.location + l.r.length)
    put(a, m.end, d, [], d)
    return true
  }
  private func hkEnglish() -> Bool {
    for m in s.finds("\\b(?:Kowloon|Hong Kong|New Territories|N\\.T\\.|KLN|HK|Macau)\\b(?:,? (?:Hong Kong|HK)\\b)?", ci: true).reversed() {
      let P = partsBefore(m.r.location)
      guard P.contains(where: { $0.t.has("\\b\(Gaz.street)\\b|^[0-9]+/F\\b", ci: true) }), let a = streetStart(P) else { continue }
      put(a, m.end, flat(a, m.end), [], flat(a, m.end))
      o["详细地址"] = nil
      return true
    }
    return false
  }
  private func europe() -> Bool {
    let w = "(?:St\\. ?)?\\p{Lu}[\\p{L}'’-]+"
    let kind =
      "rue|avenue|av\\.?|bd\\.?|boulevard|place|pl\\.|chemin|all[ée]e|impasse|quai|cours|route|square|passage|faubourg|villa|sentier|esplanade"
    let inline =
      "(?:\\b[0-9]+ ?(?:bis |ter |quater )?(?:\(kind)) [^0-9]{2,40}|\\b\\p{Lu}[\\p{L}.-]*(?:stra(?:ß|ss)e|str\\.|weg|platz|allee|gasse|ring|damm|ufer|markt) [0-9]+ ?[a-z]?)$"
    for m in s.finds(
      "(?<=^|[,\\n]|[-–—] | )[ \\t]*(?:[A-Z]{1,2}-)?([0-9]{5}|[0-9]{4}(?: ?[A-Z]{2}(?= ))?) +(\(w)(?:(?: (?:am|an der|im|in|de|de la|la|le|les|sur|sous|du|des|del|di|aan den))? \(w)|[/-]\(w))*)"
    ) {
      let P = partsBefore(m.r.location)
      let ok = { (p: String) in
        p.has("^[0-9]+ ?(?:bis|ter|quater|[a-z](?= ))?,? ?(?:\(kind))\\b", ci: true)
          || p.has("^\\p{L}[\\p{L}.'’ -]*[\\p{L}.] ?[0-9]+ ?[a-z]?(?: ?[-/+] ?[0-9]+ ?[a-z]?)*$")
            && !p.has("^(?:tel|fax|nr|no)\\b", ci: true)
      }
      guard let l = P.last else { continue }
      var from: Int
      if let q = l.t.ns.find(inline, ci: false) {
        from = l.r.location + q.r.location
        if let k = P.indices.suffix(4).first(where: { ok(P[$0].t) }) { from = min(from, P[k].r.location) }
      } else if let k = P.indices.suffix(4).first(where: { ok(P[$0].t) }), !before(m.gr[1].location, 2).has("[^,\\n–—-] $") {
        from = P[k].r.location
      } else {
        continue
      }
      let city = m.g[2]!.swap(
        ",? (?:Deutschland|Germany|France|Italia|Italy|España|Spain|Österreich|Austria|Schweiz|Switzerland|Nederland|Netherlands|Belgique|Cedex)$",
        "")
      let d = flat(from, l.r.location + l.r.length)
      o["邮编"] = m.g[1]
      put(from, m.end, d + ", " + city, [("市", city)], d)
      return true
    }
    if let m = s.find(
      "(?<=[,\\n])[ \\t]*(Auckland|Wellington|Christchurch|Hamilton|Dunedin|Tauranga|Queenstown|Napier|Nelson|Rotorua|Palmerston North) +([0-9]{4})(?![0-9])"
    ) {
      let P = partsBefore(m.r.location)
      guard let a = streetStart(P), let l = P.last else { return false }
      let d = flat(a, l.r.location + l.r.length)
      o["邮编"] = m.g[2]
      put(a, m.end, d + ", " + m.g[1]!, [("市", m.g[1])], d)
      return true
    }
    return false
  }
  private func people(_ whole: String) {
    let text = s as String
    let H = Reader.H
    let K = Reader.K
    let proof = ["手机号", "地址", "邮箱", "公司", "身份证", "省", "假名"].contains { o[$0] != nil }
    jp =
      jp || text.has("[\(K)]") || o["地址"]?.has("^\(Gaz.jpPref)") == true || o["邮编"]?.has("^[0-9]{3}-[0-9]{4}$") == true
      || o["手机号"]?.has("^0[789]0") == true
    var left: [String] = []
    var lineName: String?
    for m in s.finds("(?:(?! [-–—] |(?<=\\p{Ll}{2})\\. )[^\\x01-\\x03\\n\\t,，;；|/。!！?？、()（）【】\\[\\]\"“”「」:：~～—–])+") {
      var f = m.all.trimmingCharacters(in: CharacterSet(charactersIn: " .-·"))
      f = f.swap("^[0-9]{1,2}[.)] ?", "").swap(Reader.TITLE, "").trim
      guard !f.isEmpty, !f.has("^御中$") else { continue }
      left.append(f)
      if jp, o["假名"] == nil, let k = f.grab("(?:^|(?<= ))[\\p{Katakana}ー]{2,6} [\\p{Katakana}ー]{2,6}(?=$| )") {
        o["假名"] = k
        f = f.replacingOccurrences(of: k, with: "").trim
        if f.isEmpty { continue }
      }
      let L = before(m.r.location, 40).swap("[ ]+$", "")
      let R = after(m.end, 40).swap("^[ ]+", "")
      let hitL = L.hasSuffix(Reader.HIT)
      let hitR = R.hasPrefix(Reader.HIT)
      let line = (L.isEmpty || L.hasSuffix("\n")) && (R.isEmpty || R.hasPrefix("\n"))
      let first = left.count == 1
      let near =
        (hitL || hitR
          ? 10
          : line
            && (L.trimmingCharacters(in: .whitespacesAndNewlines).hasSuffix(Reader.HIT)
              || R.trimmingCharacters(in: .whitespacesAndNewlines).hasPrefix(Reader.HIT))
            ? 7 : 0) + (line ? 6 : 0) + (first ? 3 : 0)
      guard proof || f == whole && (!f.has("^[A-Za-z]") || f.has("^(?:\(Gaz.given))\\b")) else { continue }
      if line || first, f.has("^[A-Z]{2,}$"),
        let g = s.find("\\G, (\\p{Lu}\\p{Ll}+(?: \\p{Lu}\\p{Ll}+)?)(?=\\s*(?:\\n|\\x01|$))", from: m.end), proof
      {
        o["姓"] = f
        o["名"] = g.g[1]!
        names.append((g.g[1]! + " " + f, 60))
        continue
      }
      if Reader.isName(f) {
        var sc = 40 + near
        if line, let p = lineName, before(m.r.location, 60).has("\(NSRegularExpression.escapedPattern(for: p))\\s*\\n\\s*$") {
          sc = 0
        } else if line {
          lineName = f
        }
        names.append((f, sc))
        continue
      }
      if f.has("^[\(Gaz.zhSingle)] \(H){1,2}$"), near > 0 {
        names.append((f, 36 + near))
        continue
      }
      if near > 9, o["地址"]?.has("[가-힣]") == true, let x = f.grab("(?:^| )(\(Gaz.krSur)[가-힣])$", 1), hitR || f == x,
        !x.has("[로길동리층호집점시군구]$"), !["이름", "주소", "연락", "전화", "성함", "문의", "안내", "배송", "우편", "공동", "정문"].contains(x)
      {
        names.append((x, 26 + near))
        continue
      }
      if jp, f.has("^\(H){1,4} [\(H)\(K)]{1,4}$"), near > 0, !f.has("担当|役所|大学|病院|[部課室店階号社]$|(?:営業|本社|支店|受付)|[部科課方] ") {
        names.append((f, 36 + near))
        continue
      }
      if jp, hitL || hitR || line, f.has("^(?:\(H){3,5}|\(H){1,3}[\\p{Hiragana}]{2,4})$"),
        !f.has("[部課室店階号社様館駅口市区町村]$|番|御中|営業|会社|不在|配達|希望|時間|お|は|を|に|の")
      {
        names.append((f, 24 + near))
        continue
      }
      if line || hitL || hitR, f.has("^[A-Z][A-Z'’-]+(?: [A-Z]\\.?)?(?: [A-Z][A-Z'’-]+){1,2}$"), !f.has(Reader.westBad, ci: true) {
        names.append((f, 36 + near))
        continue
      }
      if hitR, first, !text.has("[A-Z]"), f.has("^[a-z'-]+(?: [a-z'-]+){1,2}$"), !f.has(Reader.westBad, ci: true),
        !f.has("\\b(?:send|it|my|is|the|at|for|in|on|and|here|ship|pls)\\b")
      {
        names.append((f, 38 + near))
        continue
      }
      let W = f.split(separator: " ").map(String.init)
      guard W.count > 1 else { continue }
      let one = { (w: String) in
        w.count > 1 && (Reader.isZh(w) || Reader.isKo(w) || Reader.isJa(w) || self.jp && w.has("^(?:\(Gaz.jpSur))$") && w.count > 1)
      }
      if hitR || line || R.isEmpty, one(W.last!) {
        names.append((W.last!, 31 + near))
        continue
      }
      if hitL, one(W[0]) {
        names.append((W[0], 31 + near))
        continue
      }
      let zh = W.filter { $0.count > 1 && (Reader.isZh($0) || Reader.isKo($0) || !$0.contains(" ") && Reader.isJa($0)) }
      if zh.count == 1, hitL && W[0] == zh[0] || hitR && W.last! == zh[0] || line && W[0] == zh[0] || first && W[0] == zh[0] {
        names.append((zh[0], 30 + near))
        continue
      }
      if let x = f.grab("^(\(Reader.jaName))(?= )") ?? f.grab("(?<= )(\(Reader.jaName))$"), Reader.isJa(x),
        hitL && f.hasPrefix(x) || hitR && f.hasSuffix(x) || first && f.hasPrefix(x)
      {
        names.append((x, 28 + near))
        continue
      }
      if hitR, let x = f.grab("(?:^|(?<= ))\(Reader.westName)$"), Reader.isWest(x) {
        names.append((x, 26 + near))
      } else if hitL, let x = f.grab("^\(Reader.westName)(?=$| )"), Reader.isWest(x) {
        names.append((x, 24 + near))
      }
    }
    if names.isEmpty, o["手机号"] != nil, o["地址"] != nil, left.count == 1, left[0].has("^\(H){2,4}$"), !Reader.NOTNAME.contains(left[0]),
      !left[0].has(Reader.badTail)
    {
      names.append((left[0], 20))
    }
    if !proof, whole.count > 12 { names.removeAll { $0.1 < 80 } }
    guard
      var n = names.enumerated().max(by: { $0.element.1 != $1.element.1 ? $0.element.1 < $1.element.1 : $0.offset > $1.offset })?.element.0
    else { return }
    n =
      n.swap("(?<=.)(?:様|さま)$", "").swap("(?<=..)(?:先生|女士)$", "").swap("^(?:找|联系|聯繫|联络|聯絡|给|給)(?=\\p{Han}{2,4}$)", "").swap(
        ",? (?:Jr|Sr)\\.?$| I{2,3}$", ""
      ).trim
    guard !n.isEmpty else { return }
    o["姓名"] = n
    splitName(n)
  }
  private func splitName(_ n: String) {
    guard o["姓"] == nil, o["名"] == nil else { return }
    func set(_ a: String, _ b: String) {
      if !a.isEmpty { o["姓"] = a }
      if !b.isEmpty { o["名"] = b }
    }
    let W = n.split(separator: " ").map(String.init)
    if n.has("^[\\p{L}'’. -]+$"), !n.has("[\(Reader.H)\(Reader.K)가-힣]") {
      guard W.count > 1, !(o["手机号"] ?? "").has("^(?:\\(?\\+?(?:65|85[23]|886|82)\\b|1[3-9][0-9]{9}$|[2-9][0-9]{3} ?[0-9]{4}$)"),
        !(o["地址"] ?? "").has("[\(Reader.H)가-힣]|-(?:gu|daero|ro)\\b")
      else { return }
      let p =
        W.dropFirst().firstIndex { ["van", "von", "de", "der", "da", "del", "di", "la", "le", "bin", "al"].contains($0.lowercased()) } ?? W
        .count - 1
      set(W[p...].joined(separator: " "), W[0])
    } else if W.count == 2 {
      set(W[0], W[1])
    } else if n.contains("·") || n.contains("•") || n.contains("・") {
      return
    } else if let t = n.grab("^(.{1,2}?)(?:先生|女士|阿姨|大爷|大姐|教授|医生|醫生|老板|老闆|师傅|師傅|小姐|太太|太|经理|經理|老师|老師|总|總|哥|姐|叔|姨)$", 1) {
      set(t, "")
    } else if Reader.isJa(n), let a = n.grab("^(?:\(Gaz.jpSur))") {
      set(a, String(n.dropFirst(a.count)))
    } else if let a = n.grab("^(?:\(Gaz.zhDouble)|남궁|황보|제갈|선우|독고)"), n.count > a.count {
      set(a, String(n.dropFirst(a.count)))
    } else if n.has("^(?:[\(Gaz.zhSingle)]\(Reader.H){1,3}|[가-힣]{2,4})$"), !n.has("^(?:\(Gaz.jpSur))$"), !jp || n.has("[가-힣]") {
      set(String(n.prefix(1)), String(n.dropFirst()))
    } else if n.has("^(?:\(Gaz.jpSur))$") {
      set(n, "")
    }
  }
  private func compose() {
    guard let c = named["市"], o["市"] == nil else { return }
    if named["详细地址"] == nil, let d = o["详细地址"] ?? named["地址"] { named["详细地址"] = d }
    if let h = named["门牌"], let d = named["详细地址"] {
      named["详细地址"] =
        h.has("^[0-9]+[a-z]?$", ci: true) && !d.has("^[0-9]")
        ? (d.has("(?:stra(?:ß|ss)e|str\\.|weg|platz|allee|gasse)$", ci: true) ? d + " " + h : h + " " + d) : h + ", " + d
    }
    let d = [named["详细地址"], named["补"]].compactMap { $0 }
    let p = named["省"]
    let a = named["区"]
    o["市"] = c
    if let p = p { o["省"] = p }
    if let a = a { o["区"] = a }
    let west = !(c + d.joined()).has("[\(Reader.H)\(Reader.K)가-힣]")
    let detail = d.joined(separator: west ? ", " : "")
    if !west { o["省市区"] = [p, c == p ? nil : c, a].compactMap { $0 }.joined(separator: " ") }
    guard !detail.isEmpty else { return }
    o["详细地址"] = detail
    o["地址"] =
      west
      ? [detail, a, c, named["郡"], p].compactMap { $0 }.joined(separator: ", ")
      : ([p, c == p ? nil : c, a, detail].compactMap { $0 }.joined(separator: detail.has("[가-힣]") ? " " : ""))
    full = detail.has("[0-9]")
  }
}
extension Know {
  static func parts(_ t: String, _ key: Bool) -> [String: String] { one(t.trimmingCharacters(in: .whitespacesAndNewlines), key).o }
  private static func one(_ t: String, _ key: Bool) -> (o: [String: String], full: Bool) {
    if key {
      if idcard(t) { return (["身份证": t], false) }
      if bank(t) { return (["银行卡": t.filter { $0.isNumber }], false) }
      if t.contains("PRIVATE KEY") { return ([:], false) }
      if !t.contains(where: { $0.isWhitespace }), !hit(t, CJK), !hit(t, "^[A-Za-z_-]+[=:]") { return (["key": t], false) }
    }
    guard !t.isEmpty, t.count < 400 else { return ([:], false) }
    let (rest, e) = emergency(t)
    let r = Reader(rest)
    if !rest.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty { r.read() }
    return (r.o.merging(e) { a, _ in a }, r.full)
  }
  static let EH = "(?:紧急联[系络]人?|緊急聯[絡繫]人?|紧急电话|緊急電話|緊急連絡先?|emergency contact|in case of emergency)"
  static let RELW =
    "父亲|母亲|父親|母親|爸爸|妈妈|媽媽|父母|配偶|丈夫|妻子|老公|老婆|爱人|愛人|儿子|女儿|兒子|女兒|子女|哥哥|姐姐|弟弟|妹妹|兄弟|姐妹|兄妹|姐弟|朋友|同事|同学|同學|室友|父子|母子|父女|母女|夫妻|友人|息子|mother|father|mom|dad|parent|spouse|wife|husband|partner|son|daughter|brother|sister|sibling|friend|colleague|roommate|guardian"
  static func emergency(_ t: String) -> (String, [String: String]) {
    guard hit(t, EH) else { return (t, [:]) }
    var L = t.components(separatedBy: "\n")
    var E: [String] = []
    guard let i = L.firstIndex(where: { hit($0, "(?:^|[\\s,，;；。|【\\[(（])" + EH) }),
      let h = L[i].range(of: "(?:^|(?<=[\\s,，;；。|【\\[(（]))" + EH, options: [.regularExpression, .caseInsensitive])
    else { return (t, [:]) }
    var line = String(L[i][h.lowerBound...])
    L[i] = String(L[i][..<h.lowerBound])
    let mine = "(?:地址|住址|住所|邮箱|郵箱|邮编|郵編|公司|单位|單位|身份证|身分證|备注|備註|address|e-?mail)\\s*[:：]"
    if let r = line.range(of: mine, options: [.regularExpression, .caseInsensitive]) {
      L[i] += " " + line[r.lowerBound...]
      line = String(line[..<r.lowerBound])
    }
    E.append(line)
    let bare = line.replacingOccurrences(of: EH + "(?:人|信息|資訊|资料|資料|情報)?", with: "", options: [.regularExpression, .caseInsensitive])
      .trimmingCharacters(in: CharacterSet(charactersIn: " \t:：【】[]()（）"))
    let j = i + 1
    while j < L.count {
      let x = L[j].trimmingCharacters(in: .whitespaces)
      if x.isEmpty || x.has(mine, ci: true) { break }
      let ok: Bool
      if x.has(EH, ci: true) || x.has("^(?:与本人|與本人)?(?:\(REL))", ci: true) {
        ok = true
      } else if bare.isEmpty {
        ok = !x.has("^[【\\[].*[】\\]]$|^[^0-9:：]{1,12}$") || x.has("^(?:\(RELW))$", ci: true)
      } else {
        ok = x.has("^(?:电话|電話|手机|手機|联系电话|phone|tel|mobile)\\s*[:：]", ci: true) && !E.joined().has("[0-9]{3}[ -]?[0-9]{3,4}[ -]?[0-9]{3,4}")
      }
      guard ok else { break }
      E.append(L[j])
      L.remove(at: j)
    }
    var e = E.joined(separator: "\n")
    var o: [String: String] = [:]
    if let m = e.ns.find("(?:与本人|與本人|和本人|本人との)?(?:\(REL))(?: to [a-z]+)?\\s*[:：]?\\s*([^\\s,，;；()（）]{1,10})", ci: true) {
      o["紧急关系"] = m.g[1]
      e = e.ns.replacingCharacters(in: m.r, with: " ")
    } else if let m = e.ns.find("[(（]((?:\(RELW))|[父母夫妻兄姉弟妹娘])[)）]|(?<![\\p{L}])(\(RELW))(?![\\p{L}])", ci: true) {
      o["紧急关系"] = m.g[1] ?? m.g[2]
      e = e.ns.replacingCharacters(in: m.r, with: " ")
    }
    e = e.swap(EH + "(?:人|信息|資訊|资料|資料|情報)?(?:姓名|氏名|名前|name)?", " ", ci: true).swap("^[\\s:：【】\\[\\]]+", "").swap("\\n[\\s:：]+", "\n")
    let r = Reader(e)
    r.read()
    if let n = r.o["姓名"] { o["紧急联系人"] = n }
    if let p = r.o["手机号"] { o["紧急电话"] = p }
    return (L.joined(separator: "\n"), o)
  }
  static func shipTo(_ t: String) -> String {
    let b = "(?<=^|[\\s,，;；。|【\\[「『（(<《])"
    let tail = "(?:信息|資訊|资料|資料|情報|地址)?(?=[】\\]」』）)>》]|\\s|[:：])"
    let F =
      "(?:" + b + "(?:寄件人|寄件方|寄件|发件人|發件人|发件方|發件方|发货人|發貨人|寄方|寄出人|ご?依頼主|差出人|보내는 ?(?:분|사람))" + tail
      + "|(?<=^|\\n)[ \\t]*(?:寄|sender|from)[ \\t]*[:：])"
    let T =
      "(?:" + b + "(?:收件人|收件方|收件|收货人|收貨人|收货方|收貨方|收方|お届け先|届け先|받는 ?(?:분|사람))" + tail
      + "|(?<=^|\\n)[ \\t]*(?:收|recipient|(?:ship |deliver )?to)[ \\t]*[:：])"
    let ns = t as NSString
    let M = Rx.re("(" + F + ")|(" + T + ")", true).matches(in: t, range: NSRange(location: 0, length: ns.length))
    guard M.contains(where: { $0.range(at: 1).location != NSNotFound }), M.contains(where: { $0.range(at: 2).location != NSNotFound })
    else { return t }
    var out = ns.substring(to: M[0].range.location)
    for (i, m) in M.enumerated() where m.range(at: 2).location != NSNotFound {
      let end = i + 1 < M.count ? M[i + 1].range.location : ns.length
      out += "\n" + ns.substring(with: NSRange(location: m.range.location, length: end - m.range.location))
    }
    return out.trimmingCharacters(in: CharacterSet(charactersIn: " \t\n;；,，【[「『（(<《"))
  }
  static func each(_ t: String, _ key: Bool) -> [[String: String]] {
    let whole = shipTo(t).trimmingCharacters(in: .whitespacesAndNewlines)
    guard whole.count < 2400, whole.contains("\n") || whole.has("[;；]") else { return [parts(whole, key)] }
    func units(_ sep: String) -> [String] {
      whole.swap(sep, "\u{0}").components(separatedBy: "\u{0}").map { $0.trimmingCharacters(in: .whitespacesAndNewlines) }.filter {
        !$0.isEmpty
      }
    }
    for sep in ["\\n[ \\t]*\\n\\s*", "\\n", "[;；]"] {
      let U = units(sep)
      guard U.count > 1, U.count < 12 else { continue }
      let P = U.map { one($0, key) }
      let at = P.indices.filter { P[$0].full && P[$0].o["地址"] != nil }
      guard at.count > 1 else { continue }
      if P[at[0]].o["市"] != nil || P[at[0]].o["省"] != nil, at.dropFirst().contains(where: { P[$0].o["市"] == nil && P[$0].o["省"] == nil }) {
        continue
      }
      let step = U.count / at.count
      if step > 1, U.count % at.count == 0, zip(at, at.dropFirst()).allSatisfy({ $1 - $0 == step }),
        !at.contains(where: { P[$0].o["姓名"] != nil && P[$0].o["手机号"] != nil })
      {
        return stride(from: 0, to: U.count, by: step).map { one(U[$0..<$0 + step].joined(separator: "\n"), key).o }
      }
      return P.map { $0.o }.filter { !$0.isEmpty }
    }
    return [parts(whole, key)]
  }
}
