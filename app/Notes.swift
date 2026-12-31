import AppKit

struct Note: Codable {
  var id = UUID().uuidString, text = "", x = 0.0, y = 0.0, done: [Int] = [], at: Date?, rang = false, tint = 0, side = 0,
    pin: Bool? = false, rep: String?, ok: Bool? = false, w: Double?, h: Double?, due: Date?, dayOnly: Bool?, born: Date?
  var z: CGFloat { 1 }
  var long: Bool { text.count > 90 }
  var stuck: Bool { pin == true }
}
extension When {
  static func rule(_ t0: String) -> String? {
    let t = cn(t0.precomposedStringWithCompatibilityMapping)
    let N = "([0-9]{1,3}|[一二两三四五六七八九十]{1,3})?"
    if let g = m(t, "每隔?" + N + "个?(半)?(分钟|小时|钟头)"), !(g[1].isEmpty && g[3] == "分钟") {
      let n = num(g[1]) ?? (g[2].isEmpty ? 1 : 0)
      let k = g[3] == "分钟" ? n : n * 60 + (g[2].isEmpty ? 0 : 30)
      guard k >= 5 else { return nil }
      var a = 9
      var b = 23
      if let r = m(t, "([0-9]{1,2}|[一二两三四五六七八九十]{1,3})点?(?:到|至|-|~)([0-9]{1,2}|[一二两三四五六七八九十]{1,3})点"), let x = num(r[1]), var y = num(r[2])
      {
        if y <= x, y < 12 { y += 12 }
        if x < 24, y <= 24, x < y {
          a = x
          b = y
        }
      }
      return "every:\(k):\(a):\(b)"
    }
    let M = "([0-9]{1,2}|[一二两三四五六七八九十]{1,3})"
    if let g = m(t, "每个?月(?:的)?" + M + "[号日]"), let d = num(g[1]), d > 0, d < 32 { return "month:\(d)" }
    if m(t, "隔(天|日)(?!就|再)") != nil, m(t, "每隔") == nil { return "days:2" }
    if m(t, "隔周") != nil { return "days:14" }
    if let g = m(t, "每(隔)?" + M + "个?(天|日|周|星期|礼拜)(?![一二三四五六日天])"), let n = num(g[2]), n > 0 {
      let k = (n + (g[1].isEmpty ? 0 : 1)) * (["天", "日"].contains(g[3]) ? 1 : 7)
      if k > 1, k < 400 { return "days:\(k)" }
    }
    if m(t, "工作日|每个?上班") != nil { return "work" }
    if m(t, "每个?(周|星期|礼拜)[一二三四五六日天](?!次|回)") != nil { return "week" }
    if m(t, "每[天日]|每个?(早上|晚上|中午|早|晚)") != nil { return "day" }
    return nil
  }
  static func next(_ r: String?, _ at: Date, _ now: Date) -> Date? {
    guard let r = r else { return nil }
    let C = Calendar.current
    if r.hasPrefix("every:") {
      let q = r.split(separator: ":").compactMap { Int($0) }
      guard q.count == 3 else { return nil }
      let c = max(now, at) + Double(q[0]) * 60
      let h = C.component(.hour, from: c)
      if h >= q[1], h < q[2] { return c }
      let d = h < q[1] ? c : C.date(byAdding: .day, value: 1, to: c)!
      return C.date(bySettingHour: q[1], minute: 0, second: 0, of: d)
    }
    if let g = m(r, "^month:([0-9]+)$"), let k = Int(g[1]) { return month(k, at, max(now, at)) }
    let step = m(r, "^days:([0-9]+)$").flatMap { Int($0[1]) } ?? (r == "week" ? 7 : 1)
    var d = at
    repeat { d = C.date(byAdding: .day, value: step, to: d)! } while d <= now || (r == "work" && C.isDateInWeekend(d))
    return d
  }
  static func month(_ k: Int, _ at: Date, _ now: Date) -> Date {
    let C = Calendar.current
    let h = C.dateComponents([.hour, .minute], from: at)
    var c = C.dateComponents([.year, .month], from: now)
    while true {
      c.day = 1
      let first = C.date(from: c)!
      let n = C.range(of: .day, in: .month, for: first)!.count
      let d = C.date(bySettingHour: h.hour!, minute: h.minute!, second: 0, of: C.date(byAdding: .day, value: min(k, n) - 1, to: first)!)!
      if d > now { return d }
      c = C.dateComponents([.year, .month], from: C.date(byAdding: .month, value: 1, to: first)!)
    }
  }
  static let DO =
    "买|给.{1,6}(?:剪|洗|喂|修|换)|交(?!通|流|叉)|寄|取(?!决)|拿(?!铁)|领|打(?:电话|扫|印|包|疫苗|针|卡)|给.{1,8}(?:打|发|买|送|回|寄|带|写|转)|回(?:复|邮件|信|电话|老家|家乡|国(?!内|外)|.{1,6}(?:消息|微信|邮件|电话))|联系|预约|约|订|定(?=.{0,4}(?:票|酒店|餐|位))|洗|倒垃圾|扔|喂|浇|还(?=.{0,8}(?:书|钱|款|卡|车|伞|充电))|缴|付|充(?:值|电|话费)|续(?:费|订|签|约)|写|改(?!天|变)|发(?=.{0,8}(?:邮件|快递|消息|文件|稿|票|朋友圈|报告|给))|查(?=.{1,12}$)|带(?!来)|送|修|换(?!句)|整理|收(?:衣服|拾|快递|被子|房租)|晒|遛|剪|理发|健身|跑步|复(?:诊|查|习)|开会|提交|准备|完成|上传|下载|备份|更新|安装|报(?:名|销|税)|体检|吃药|挂号|签(?:字|合同|到)|装|搬|看(?:牙|医生|病|房)|去(?!年|世|掉)|接(?=.{1,8}$)|关(?:窗|灯|门|火|空调)|练|背(?=.{0,3}(?:单词|书))|做(?=.{1,10}$)"
  static let DOEN =
    "buy|get(?! well| lost| real| over| used)|pick up|call|email|e-mail|text|message|pay|send|mail|return|book|reserve|schedule|cancel|renew|submit|finish|write|read|review|reply|clean|wash|water|feed|walk|fix|repair|replace|order|print|sign|update|backup|back up|pack|prepare|make|bring|take|drop off|ask|check|visit|clear|move|install|remember to|don't forget"
  static func task(_ s0: String) -> Bool {
    let s = s0.trimmingCharacters(in: .whitespaces)
    let hit = { (r: String) in s.range(of: r, options: [.regularExpression, .caseInsensitive]) != nil }
    if s.count < 2 || hit("https?://|[?？]|[吗呢吧啊呀哦了]$|[=<>{}]|^[^\\p{L}]*$") { return false }
    if s.range(of: "[ぁ-ヿ]", options: .regularExpression) != nil {
      return s.count <= 24 && hit("(買う|買い物|出す|提出|返信|返却|返す|電話|予約|払う|支払い|送る|洗う|掃除|洗濯|準備|確認|申し込み|更新|取りに行く|片付け|する|行く|やる)$")
    }
    if s.range(of: "\\p{Han}", options: .regularExpression) != nil {
      if s.count > 20 || hit("[。；;！!]|[，,].*[，,]|^(?:我|你|他|她|它|这|那|如果|因为|虽然|其实)(?!要|得)")
        || hit("的[^，,]{1,6}$") && !hit("^(?:记得|别忘|去|买|取|拿)")
      {
        return false
      }
      let c = s.replacingOccurrences(
        of:
          "^(?:今天|明天|后天|今晚|明早|明晚|周末|下?(?:周|星期|礼拜)[一二三四五六日天]|[0-9]{1,2}月[0-9]{1,2}[日号]|[0-9]{1,2}[日号])?(?:早上|上午|中午|下午|晚上)?(?:之?前|内)?\\s*(?:我?要|得|需要)?",
        with: "", options: .regularExpression)
      return hit("^(?:要记得|记得|别忘了?|不要忘|待办|todo)")
        || c.range(of: "^(?:去|把.{1,8})?(?:" + DO + ")", options: .regularExpression) != nil && c.count > 1
    }
    return s.split(separator: " ").count <= 9 && !hit("[.;!]\\s+\\S") && hit("^(?:to[- ]?do:? *|" + DOEN + ")\\b")
      && s.split(separator: " ").count > 1
  }
  static func boxed(_ t: String, _ old: String = "") -> String {
    let L = t.components(separatedBy: "\n")
    let R = Paper.read(t)
    if R.isEmpty || R.contains(where: { $0.head > 0 || $0.s.count > 40 }) { return t }
    let O = Set(Paper.read(old).filter { $0.box }.map { $0.s })
    let one = R.count == 1
    if one, !R[0].box, parse(R[0].s) != nil || rule(R[0].s) != nil { return t }
    let some = R.contains { $0.box || task($0.s) }
    let all =
      R.count > 1 && R.allSatisfy { $0.box || $0.s.count <= 14 && !$0.s.hasSuffix("：") && !$0.s.hasSuffix(":") }
      && R.filter { $0.box || task($0.s) }.count * 2 >= R.count
    guard some else { return t }
    var o = L
    for x in R where !x.box && !O.contains(x.s) && (all || task(x.s)) && m(x.s, HEAD) == nil { o[x.i] = "- " + x.s }
    return o.joined(separator: "\n")
  }
  static func begin(_ t0: String, _ r: String?, _ now: Date) -> Date? {
    let t = cn(t0.precomposedStringWithCompatibilityMapping)
    let C = Calendar.current
    let a = parse(t0, now)
    if let g = r.flatMap({ m($0, "^month:([0-9]+)$") }) { return a.map { month(Int(g[1])!, $0, now) } ?? first(r!, now) }
    if r == nil, let g = m(t, "([0-9]{1,3}|[一二两三四五六七八九十]{1,3})个?(天|周|星期|礼拜)(以|之)?后"), let n = num(g[1]), n > 0 {
      let h = a ?? C.date(bySettingHour: 9, minute: 0, second: 0, of: now)!
      let q = C.dateComponents([.hour, .minute], from: h)
      let d = C.date(byAdding: .day, value: g[2] == "天" ? n : n * 7, to: now)!
      return C.date(bySettingHour: q.hour!, minute: q.minute!, second: 0, of: d)
    }
    if a == nil, r == nil, Paper.read(t0).contains(where: { $0.box }),
      let g = m(t, "(明天|后天)|(下?)(?:周|星期|礼拜)([一二三四五六日天])|([0-9]{1,2})月([0-9]{1,2})[日号]|(?<![0-9月])([0-9]{1,2})[日号](?![线楼门机院床桌店])")
    {
      return parse(g[0] + " 09:00", now).flatMap { $0 > now ? $0 : nil }
    }
    return a ?? r.flatMap { first($0, now) }
  }
  static func first(_ r: String, _ now: Date) -> Date? {
    let C = Calendar.current
    let nine = C.date(bySettingHour: 9, minute: 0, second: 0, of: now)!
    if let g = m(r, "^month:([0-9]+)$") { return month(Int(g[1])!, nine, now) }
    return r.hasPrefix("days:") ? C.date(byAdding: .day, value: 1, to: nine) : nil
  }
  static func label(_ r: String?, _ at: Date) -> String {
    let f = DateFormatter()
    f.locale = Locale(identifier: ["en": "en_US", "ja": "ja_JP"][App.T("_l")] ?? "zh_CN")
    f.dateFormat = "H:mm"
    let h = f.string(from: at)
    guard let r = r else { return Paper.clock(at) }
    if r.hasPrefix("every:") {
      let q = r.split(separator: ":").compactMap { Int($0) }
      return
        (q[0] % 60 == 0
        ? (q[0] == 60 ? App.T("每小时") : App.T("每 N 小时").replacingOccurrences(of: "N", with: "\(q[0] / 60)"))
        : App.T("每 N 分").replacingOccurrences(of: "N", with: "\(q[0])")) + (q[1] == 9 && q[2] == 23 ? "" : "  \(q[1])–\(q[2])")
    }
    if let g = m(r, "^(days|month):([0-9]+)$") {
      let n = Int(g[2])!
      let w = g[1] == "month" ? "每月 N 号" : n % 7 == 0 ? "每 N 周" : "每 N 天"
      return App.T(w).replacingOccurrences(of: "N", with: "\(w == "每 N 周" ? n / 7 : n)") + " " + h
    }
    f.dateFormat = "EEEEE"
    return (r == "day" ? App.T("每天 ") : r == "work" ? App.T("工作日 ") : App.T("每周") + f.string(from: at) + " ") + h
  }
  static func bare(_ s: String) -> String {
    let s0 = s
    let N = "([0-9]{1,3}|[零一二两三四五六七八九十]{1,3})"
    var t = cn(s)
    for r in [
      N + "点?(到|至|-|~)" + N + "点", "每隔?" + N + "?个?半?(分钟|小时|钟头)", "每隔?" + N + "个?(天|日|周|星期|礼拜)(?![一二三四五六日天])", "每个?月的?" + N + "[号日]",
      "隔[天日周]", N + "个?(天|周|星期|礼拜)(以|之)?后", N + "?个?半?个?(分钟|小时)(以|之)?后",
      "(每[天日早晚]|每个?|下?(周|星期|礼拜)[一二三四五六日天]|工作日|今天|明天|后天|今早|今晚|明早|明晚|凌晨|早上|上午|中午|下午|傍晚|晚上)+(?=.*(" + N + "点|:[0-9]{2}))",
      "[0-9]{1,2}月[0-9]{1,2}日(?:[(（][月火水木金土日][)）])?[,、]?(?=.*(" + N + "点|[0-9]:[0-9]{2}))", "[0-9]{1,2}[:：][0-9]{2}",
      N + "点(半|一刻|三刻|整|" + N + "分?)?",
    ] { t = t.replacingOccurrences(of: r, with: " ", options: .regularExpression) }
    t = t.trimmingCharacters(in: CharacterSet(charactersIn: " ,，。、的"))
    if rule(s0)?.hasPrefix("days:") == true || rule(s0)?.hasPrefix("month:") == true {
      t = t.replacingOccurrences(of: "一[次回]$|の?$", with: "", options: .regularExpression)
    }
    if s.range(of: "\\p{Han}|[ぁ-ヿ]", options: .regularExpression) == nil {
      t = t.replacingOccurrences(of: "\\p{Han}+", with: " ", options: .regularExpression).replacingOccurrences(
        of: "\\s*\\b(on|at|by|every|each)\\s*(?=[.,!?]|$)", with: "", options: [.regularExpression, .caseInsensitive]
      ).replacingOccurrences(of: "\\s{2,}", with: " ", options: .regularExpression).trimmingCharacters(
        in: CharacterSet(charactersIn: " ,."))
    }
    for p in ["からの", "から", "までに", "まで", "に", "は", "の"] where t.hasPrefix(p) && s.range(of: "[ぁ-ヿ]", options: .regularExpression) != nil {
      t = String(t.dropFirst(p.count)).trimmingCharacters(in: .whitespaces)
      break
    }
    return t.isEmpty ? s : t
  }
}
enum When {
  static let EN = ["mon": "一", "tue": "二", "wed": "三", "thu": "四", "fri": "五", "sat": "六", "sun": "日"],
    MO = ["jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct", "nov", "dec"]
  static func swap(_ s: String, _ r: String, _ f: ([String]) -> String) -> String {
    guard let x = try? NSRegularExpression(pattern: r, options: .caseInsensitive) else { return s }
    var o = ""
    var at = s.startIndex
    for g in x.matches(in: s, range: NSRange(s.startIndex..., in: s)) {
      guard let w = Range(g.range, in: s) else { continue }
      o += s[at..<w.lowerBound] + f((0..<g.numberOfRanges).map { Range(g.range(at: $0), in: s).map { String(s[$0]) } ?? "" })
      at = w.upperBound
    }
    return o + s[at...]
  }
  static let WD = "(mon|tue|wed|thu|fri|sat|sun)(?:days?|s|nes(?:days?)?|rs(?:days?)?|r|ur(?:days?)?)?",
    MN = "(jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec)(?:[a-z]*)\\.?"
  static func cn(_ t0: String) -> String {
    var t = t0
    if t.range(of: "[ぁ-ヿ]|[0-9]時|[0-9](分|日|週間)後|[0-9]分毎|[0-9]分ごと|明日|本日|毎|午[前後]|曜|隔[日週]|[日週間](ごと|おき)", options: .regularExpression) != nil {
      let W = ["月": "一", "火": "二", "水": "三", "木": "四", "金": "五", "土": "六", "日": "日"]
      t = swap(t, "(毎週の?|来週の?|今週の?)?([月火水木金土日])曜日?") { ($0[1].hasPrefix("毎") ? "每周" : $0[1].hasPrefix("来") ? "下周" : "周") + W[$0[2]]! }
      for (a, b) in [
        ("明後日", "后天"), ("明日の?朝", "明早"), ("明日の?(夜|晩)", "明晚"), ("今日の?(夜|晩)|今夜", "今晚"), ("明日", "明天"), ("今日|本日", "今天"), ("毎日", "每天"),
        ("毎朝", "每天早上"), ("毎晩", "每天晚上"), ("平日", "工作日"), ("正午", "中午12点"), ("午前", "上午"), ("午後", "下午"), ("(?<=[天日 ]|^)朝(?=の?[0-9])", "早上"),
        ("(?<=[天日 ]|^)(夜|晩)(?=の?[0-9])", "晚上"),
      ] { t = swap(t, a) { _ in b } }
      t = swap(t, "([0-9]{1,3})分(おき|ごと|毎)") { "每\($0[1])分钟" }
      t = swap(t, "([0-9]{1,2})?時間(おき|ごと|毎)") { "每\($0[1])小时" }
      t = swap(t, "毎月の?([0-9]{1,2})日") { "每月\($0[1])号" }
      t = swap(t, "隔日") { _ in "每2天" }
      t = swap(t, "隔週") { _ in "每2周" }
      t = swap(t, "([0-9]{1,2})(日|週間?)(ごと|おき)") { "每\($0[3] == "おき" ? "隔" : "")\($0[1])\($0[2] == "日" ? "天" : "周")" }
      t = swap(t, "([0-9]{1,3})(日|週間)後") { "\($0[1])\($0[2] == "日" ? "天" : "周")后" }
      t = swap(t, "([0-9]{1,3})分後") { "\($0[1])分钟后" }
      t = swap(t, "([0-9]{1,2})時間(半)?後") { "\($0[1])个\($0[2])小时后" }
      t = swap(t, "(天|周[一二三四五六日]|[早晚]|上午|下午|早上|晚上)の(?=[0-9上下早晚])") { $0[1] }
      t = swap(t, "([0-9]{1,2})時(?!間)(半|[0-9]{1,2}分)?") { "\($0[1])点\($0[2])" }
      return t
    }
    guard t.range(of: "\\p{Han}", options: .regularExpression) == nil else { return t }
    t = swap(t, "\\b(?:in )?(?:half an hour|30 ?min(?:ute)?s?)(?: from now| later)\\b|\\bin half an hour\\b") { _ in "30分钟后" }
    t = swap(t, "\\bin (an?|[0-9]{1,3}) ?(h(?:ou)?rs?|h|min(?:ute)?s?|m)\\b") {
      "\($0[1].lowercased().hasPrefix("a") ? "1" : $0[1])\($0[2].lowercased().hasPrefix("h") ? "小时" : "分钟")后"
    }
    t = swap(t, "\\bin (an?|[0-9]{1,3}) (day|week)s?\\b") {
      "\($0[1].lowercased().hasPrefix("a") ? "1" : $0[1])\($0[2].lowercased() == "day" ? "天" : "周")后"
    }
    t = swap(t, "\\bevery (?:([0-9]{1,3}) ?)?(hours?|hrs?|min(?:ute)?s?)\\b|\\b(hourly)\\b") {
      $0[3].isEmpty ? "每\($0[1])\($0[2].lowercased().hasPrefix("h") ? "小时" : "分钟")" : "每小时"
    }
    t = swap(t, "\\b(?:every|each) (?:week ?day|work ?day)s?\\b|\\b(?:on )?week ?days\\b") { _ in "工作日" }
    t = swap(t, "\\b(?:every|each) " + WD + "\\b") { "每周" + EN[$0[1].lowercased()]! }
    t = swap(t, "\\bevery other (day|week)\\b") { $0[1].lowercased() == "day" ? "每2天" : "每2周" }
    t = swap(t, "\\bevery ([0-9]{1,2}|two|three|four|five|six) (day|week)s\\b") {
      let W = ["two": "2", "three": "3", "four": "4", "five": "5", "six": "6"]
      return "每\(W[$0[1].lowercased()] ?? $0[1])\($0[2].lowercased() == "day" ? "天" : "周")"
    }
    t = swap(
      t,
      "\\b(?:monthly|(?:every|each) month) on (?:the )?([0-3]?[0-9])(?:st|nd|rd|th)?\\b|\\bon the ([0-3]?[0-9])(?:st|nd|rd|th)? of (?:every|each) month\\b"
    ) { "每月\($0[1])\($0[2])号" }
    t = swap(t, "\\b(?:every ?day|each day|daily)\\b") { _ in "每天" }
    t = swap(t, "\\bevery (morning|evening|night)\\b") { "每天" + ($0[1].lowercased() == "morning" ? "早上" : "晚上") }
    t = swap(t, "\\b(?:the )?day after tomorrow\\b") { _ in "后天" }
    t = swap(t, "\\btomorrow (morning|evening|night)\\b") { $0[1].lowercased() == "morning" ? "明早" : "明晚" }
    t = swap(t, "\\b(?:tomorrow|tmrw|tmr)\\b") { _ in "明天" }
    t = swap(t, "\\btonight\\b|\\bthis evening\\b") { _ in "今晚" }
    t = swap(t, "\\btoday\\b|\\bthis (?:morning|afternoon)\\b") { _ in "今天" }
    t = swap(t, "\\b(?:on )?" + MN + " ([0-3]?[0-9])(?:st|nd|rd|th)?\\b(?!:)") { "\(MO.firstIndex(of: $0[1].lowercased())! + 1)月\($0[2])日" }
    t = swap(t, "\\b(?:on )?([0-3]?[0-9])(?:st|nd|rd|th)?(?: of)? " + MN + "(?![a-z])") {
      "\(MO.firstIndex(of: $0[2].lowercased())! + 1)月\($0[1])日"
    }
    t = swap(t, "\\b(?:(?:on|this) )?(next )?" + WD + "\\b(?=[ ,.]|$)") { w in
      let full = w[0].lowercased().hasSuffix("day") || w[0].lowercased().hasSuffix("days")
      return full || !["sun", "sat", "mon", "wed"].contains(w[0].lowercased().trimmingCharacters(in: .whitespaces))
        || t.range(of: "[0-9]", options: .regularExpression) != nil ? (w[1].isEmpty ? "周" : "下周") + EN[w[2].lowercased()]! : w[0]
    }
    t = swap(t, "\\b(?:at )?noon\\b") { _ in "中午12点" }
    t = swap(t, "\\b(?:at )?midnight\\b") { _ in "晚上12点" }
    t = swap(t, "\\b(?:at |by |@ ?)?([0-9]{1,2})(?::([0-9]{2}))? ?([ap])\\.?m\\b\\.?") {
      let h = Int($0[1])!
      let a = $0[3].lowercased() == "a"
      return h > 12 || h < 1
        ? $0[0] : (a ? (h == 12 ? "凌晨0" : "早上\(h)") : (h == 12 ? "中午12" : "下午\(h)")) + "点" + ($0[2].isEmpty ? "" : $0[2] + "分")
    }
    t = swap(
      t,
      "\\bat ([0-9]{1,2})(?::([0-9]{2}))?(?: o'?clock)?\\b(?!:)(?!%|st|nd|rd|th)"
        + (m(t, "每|周[一二三四五六日]|今[天晚]|明[天早晚]|后天|月[0-9]{1,2}日|工作日") == nil ? "(?! ?[a-z])" : "")
    ) { "\($0[1])点" + ($0[2].isEmpty ? "" : $0[2] + "分") }
    t = swap(t, "\\b([0-9]{1,2}) o'?clock\\b") { "\($0[1])点" }
    return t
  }
  static let CN: [Character: Int] = ["零": 0, "一": 1, "二": 2, "两": 2, "三": 3, "四": 4, "五": 5, "六": 6, "七": 7, "八": 8, "九": 9]
  static func num(_ s: String) -> Int? {
    if let n = Int(s) { return n }
    guard !s.isEmpty else { return nil }
    if let i = s.firstIndex(of: "十") {
      let a = s[..<i]
      let b = s[s.index(after: i)...]
      guard a.count < 2, b.count < 2, let x = a.isEmpty ? 1 : CN[a.first!], let y = b.isEmpty ? 0 : CN[b.first!] else { return nil }
      return x * 10 + y
    }
    return s.count == 1 ? CN[s.first!] : nil
  }
  static func m(_ t: String, _ r: String) -> [String]? {
    guard let x = try? NSRegularExpression(pattern: r), let g = x.firstMatch(in: t, range: NSRange(t.startIndex..., in: t)) else {
      return nil
    }
    return (0..<g.numberOfRanges).map { Range(g.range(at: $0), in: t).map { String(t[$0]) } ?? "" }
  }
  static func parse(_ t0: String, _ now: Date = Date()) -> Date? {
    var t = cn(t0.precomposedStringWithCompatibilityMapping)
    var N = "([0-9]{1,2}|[零一二两三四五六七八九十]{1,3})"
    var C = Calendar.current
    if let g = m(t, "([0-9]{1,3}|[一二两三四五六七八九十]{1,3})个?(半)?(分钟|小时)(以|之)?后"), let n = num(g[1]) {
      return now + Double(n) * (g[3] == "分钟" ? 60 : 3600) + (g[2].isEmpty ? 0 : 1800)
    }
    if m(t, "半个?小时(以|之)?后") != nil { return now + 1800 }
    let day = m(t, "(今天|今早|今晚|明天|明早|明晚|后天)")?[1] ?? ""
    let per = {
      let R = "(凌晨|早上|上午|中午|下午|傍晚|晚上|今早|明早|今晚|明晚|每晚|每早)"
      guard let k = t.range(of: "(?<![0-9]|[0-9]:)[0-9]{1,2}:[0-9]{2}|" + N + "点", options: .regularExpression) else {
        return m(t, R)?[1] ?? ""
      }
      return m(String(t[..<k.lowerBound]), ".*" + R)?[1] ?? ""
    }()
    let wk = m(t, "(下?)(?:周|星期|礼拜)([一二三四五六日天])")
    let md = m(t, "([0-9]{1,2})月([0-9]{1,2})[日号]") ?? m(t, "(?<![0-9])(?:20[0-9]{2}/)?(1[0-2]|0?[1-9])/(3[01]|[12][0-9]|0?[1-9])(?![0-9/])")
    if let w = wk { t = t.replacingOccurrences(of: w[0], with: " ") }
    let yr = m(t, "(20[0-9]{2})[/年.-](1[0-2]|0?[1-9])[/月.-](3[01]|[12][0-9]|0?[1-9])(?![0-9])")
    let nm = m(t, "下个?月([0-9]{1,2}|[一二三四五六七八九十]{1,3})[日号]")
    let dd = md == nil && wk == nil && day.isEmpty ? m(t, "(?<![0-9月/])(3[01]|[12]?[0-9])[日号]" + NO) : nil
    var h = 0
    var mi = 0
    var over = 0
    var same = false
    if let g = m(t, "(?<![0-9]|[0-9]:)([0-9]{1,2}):([0-9]{2})(?![0-9:])"), let a = Int(g[1]), let b = Int(g[2]), a < 24, b < 60 {
      h = a
      mi = b
    } else if let g = m(t, "(?<![0-9.零一二两三四五六七八九十])" + N + "点(半|一刻|三刻|整|" + N + "分?)?(?![点儿也都没建])"), let a = num(g[1]), a < 25 {
      if g[1] == "一", per.isEmpty, day.isEmpty, wk == nil, g[2].isEmpty { return nil }
      h = a % 24
      mi = g[2] == "半" ? 30 : g[2] == "一刻" ? 15 : g[2] == "三刻" ? 45 : num(g[3]) ?? 0
    } else {
      return nil
    }
    guard mi < 60 else { return nil }
    let pm = ["下午", "傍晚", "晚上", "今晚", "明晚", "每晚"].contains(per) || per == "中午" && h < 11
    let am = ["凌晨", "早上", "上午", "今早", "明早", "每早"].contains(per)
    if pm, h < 12 {
      h += 12
    } else if ["晚上", "今晚", "明晚", "每晚"].contains(per), h == 12 {
      h = 0
      over = 1
    }
    var base = C.startOfDay(for: now)
    var fixed = false
    if day.hasPrefix("明") {
      base = C.date(byAdding: .day, value: 1, to: base)!
      fixed = true
    } else if day == "后天" {
      base = C.date(byAdding: .day, value: 2, to: base)!
      fixed = true
    } else if let w = wk {
      let q = ["一": 0, "二": 1, "三": 2, "四": 3, "五": 4, "六": 5, "日": 6, "天": 6][w[2]]!
      let g = (C.component(.weekday, from: now) + 5) % 7
      let d = w[1].isEmpty ? (q - g + 7) % 7 : q - g + 7
      base = C.date(byAdding: .day, value: d, to: base)!
      fixed = d != 0 || !w[1].isEmpty
      if d == 0, w[1].isEmpty, rule(t0) == nil {
        fixed = true
        same = true
      }
    } else if let y = yr {
      var c = DateComponents()
      c.year = Int(y[1])
      c.month = Int(y[2])
      c.day = Int(y[3])
      guard let e = C.date(from: c), e >= base else { return nil }
      base = e
      fixed = true
    } else if let g = nm, let v = num(g[1]), v > 0 {
      let s0 = C.date(byAdding: .month, value: 1, to: C.date(from: C.dateComponents([.year, .month], from: now))!)!
      guard v <= C.range(of: .day, in: .month, for: s0)!.count else { return nil }
      base = C.date(byAdding: .day, value: v - 1, to: s0)!
      fixed = true
    } else if let d = dd, let v = Int(d[1]), v > 0 {
      let n = C.component(.day, from: now)
      var c = C.dateComponents([.year, .month], from: now)
      c.day = v
      if v < n { c.month! += 1 }
      guard let e = C.date(from: c) else { return nil }
      base = e
      fixed = true
    } else if let d = md, var c = Optional(C.dateComponents([.year], from: now)) {
      c.month = Int(d[1])
      c.day = Int(d[2])
      guard let e = C.date(from: c) else { return nil }
      base = e < base ? C.date(byAdding: .year, value: 1, to: e)! : e
      fixed = true
    }
    func at(_ h: Int, _ add: Int = 0) -> Date {
      C.date(bySettingHour: h, minute: mi, second: 0, of: C.date(byAdding: .day, value: add, to: base)!)!
    }
    if over == 1 {
      base = C.date(byAdding: .day, value: 1, to: base)!
      return at(0)
    }
    let loose = !pm && !am && per.isEmpty && h > 0 && h < 12 && !(m(t, "[0-9]{2}:[0-9]{2}") != nil)
    if loose, !fixed, let q = rule(t0), ["day", "work"].contains(q) || q.hasPrefix("days:") || q.hasPrefix("month:") {
      let g = h < 6 ? h + 12 : h
      return at(g) > now ? at(g) : at(g, 1)
    }
    if fixed {
      let r = loose && h < 8 ? at(h + 12) : at(h)
      return same && r <= now ? C.date(byAdding: .day, value: 7, to: r)! : r
    }
    for c in loose ? [at(h), at(h + 12)] : [at(h)] where c > now { return c }
    return at(loose && h < 8 ? h + 12 : h, 1)
  }
}
final class Bell: NSView {
  override var isFlipped: Bool { true }
  override var isOpaque: Bool { false }
  override func hitTest(_ p: NSPoint) -> NSView? { nil }
  override func draw(_ d: NSRect) {
    let r = bounds.insetBy(dx: 1, dy: 1)
    NSColor(red: 0.93, green: 0.52, blue: 0.30, alpha: 1).setFill()
    NSBezierPath(ovalIn: r).fill()
    let v = NSBezierPath()
    v.move(to: NSPoint(x: r.minX + 4, y: r.midY + 0.3))
    v.line(to: NSPoint(x: r.midX - 0.8, y: r.maxY - 4.3))
    v.line(to: NSPoint(x: r.maxX - 3.6, y: r.minY + 4.8))
    v.lineWidth = 2
    v.lineCapStyle = .round
    v.lineJoinStyle = .round
    NSColor.white.setStroke()
    v.stroke()
  }
}
final class NotePanel: NSPanel {
  override var canBecomeKey: Bool { true }
  override func constrainFrameRect(_ f: NSRect, to s: NSScreen?) -> NSRect { f }
}
final class Paper: NSView, NSTextViewDelegate {
  var n: Note
  weak var host: Notes?
  let x = Tip(), bell = Bell()
  var ed: NSTextView?, box: NSScrollView?, overPin = false, maybe = false, down: (NSPoint, NSPoint)?, moved = false, inside = false,
    hush = false
  override var isFlipped: Bool { true }
  override var isOpaque: Bool { false }
  var F: NSFont { NSFont.systemFont(ofSize: 12.5, weight: n.long || n.text.contains("**") ? .regular : .semibold) }
  var tall: CGFloat = 0, off: CGFloat = 0
  static let TOP: CGFloat = 23, PAD: CGFloat = 13,
    TINTS: [(CGFloat, CGFloat, CGFloat)] = [(1, 0.95, 0.72), (1, 0.98, 0.94), (1, 0.87, 0.80), (0.86, 0.92, 0.95), (0.90, 0.94, 0.83)]
  init(_ n: Note, _ h: Notes?) {
    self.n = n
    host = h
    super.init(frame: .zero)
    x.x = true
    x.isHidden = true
    bell.isHidden = true
    addSubview(x)
    addSubview(bell)
    fit()
  }
  required init?(coder: NSCoder) { fatalError() }
  struct Row {
    var s: String
    var box: Bool
    var off: Bool
    var i: Int
    var head = 0
  }
  static func read(_ t: String) -> [Row] {
    t.components(separatedBy: "\n").enumerated().compactMap { (i, l) in
      let s = l.trimmingCharacters(in: .whitespaces)
      if s.isEmpty { return nil }
      if let r = s.range(of: "^([-*+•·] ?\\[[ xX]?\\]|\\[[ xX]?\\]|[-*+•·](?= )) *", options: .regularExpression) {
        let b = String(s[r.upperBound...])
        return b.isEmpty ? nil : Row(s: b, box: true, off: s[r].lowercased().contains("x"), i: i)
      }
      if let r = s.range(of: "^#{1,3} +(?=\\S)", options: .regularExpression) {
        return Row(s: String(s[r.upperBound...]), box: false, off: false, i: i, head: s[r].filter { $0 == "#" }.count)
      }
      return Row(s: s, box: false, off: false, i: i)
    }
  }
  var rows: [Row] { Paper.read(n.text) }
  var todo: Bool { rows.contains { $0.box } }
  static let PS: NSParagraphStyle = {
    let p = NSMutableParagraphStyle()
    p.lineSpacing = 2.5
    p.lineBreakMode = .byWordWrapping
    return p
  }()
  func attr(_ s0: String, _ off: Bool, _ head: Int = 0) -> NSAttributedString {
    let sz: CGFloat = [12.5, 19, 16, 14][head]
    let base = head > 0 ? NSFont.systemFont(ofSize: sz, weight: head < 3 ? .heavy : .bold) : F
    let A: [NSAttributedString.Key: Any] = [
      .font: base, .foregroundColor: off ? ink.withAlphaComponent(0.42) : ink, .strikethroughStyle: off ? 1 : 0,
      .strikethroughColor: ink.withAlphaComponent(0.55), .paragraphStyle: Paper.PS,
      NSAttributedString.Key(kCTLanguageAttributeName as String): "zh-Hans",
    ]
    let m = NSMutableAttributedString(string: s0, attributes: A)
    for (r, bold, slant) in [
      ("\\*\\*\\*(?=\\S)(.+?)(?<=\\S)\\*\\*\\*", true, true), ("\\*\\*(?=\\S)(.+?)(?<=\\S)\\*\\*", true, false),
      ("(?<![*\\w])\\*(?=[^\\s*])(.+?)(?<=[^\\s*])\\*(?![*\\w])", false, true),
      ("(?<![_A-Za-z0-9])_(?=[^\\s_])(.+?)(?<=[^\\s_])_(?![_A-Za-z0-9])", false, true),
    ] {
      let x = try! NSRegularExpression(pattern: r)
      while let g = x.firstMatch(in: m.string, range: NSRange(location: 0, length: (m.string as NSString).length)) {
        let q = NSMutableAttributedString(attributedString: m.attributedSubstring(from: g.range(at: 1)))
        let all = NSRange(location: 0, length: q.length)
        if bold { q.addAttribute(.font, value: NSFont.systemFont(ofSize: sz, weight: .heavy), range: all) }
        if slant { q.addAttribute(.obliqueness, value: 0.22, range: all) }
        m.replaceCharacters(in: g.range, with: q)
      }
    }
    return m
  }
  static func plain(_ s: String) -> String {
    s.replacingOccurrences(of: "\\*{1,3}(?=\\S)(.+?)(?<=\\S)\\*{1,3}", with: "$1", options: .regularExpression).replacingOccurrences(
      of: "^#{1,3} +", with: "", options: .regularExpression)
  }
  var rects: [NSRect] = []
  func fit() {
    let k = n.z
    let R0 = rows
    let long = CGFloat(R0.map { attr($0.s, false, $0.head).size().width + 6 }.reduce(0) { $0 + max($1, 60) })
    let cap: CGFloat = n.w.map { CGFloat($0) - Paper.PAD * 2 } ?? min(400, max(190, sqrt(long * 19 * 1.7)))
    var w: CGFloat = n.w == nil ? 64 : cap
    var y: CGFloat = Paper.TOP
    rects = []
    for l in R0 {
      let ind: CGFloat = l.box ? 19 * k : 0
      let r = attr(l.s, false, l.head).boundingRect(with: NSSize(width: cap - ind, height: 20000), options: [.usesLineFragmentOrigin])
      rects.append(NSRect(x: Paper.PAD + ind, y: y, width: ceil(r.width) + 2, height: ceil(r.height)))
      if n.w == nil { w = max(w, ceil(r.width) + ind + 2) }
      y += ceil(r.height) + (todo ? 7 : 3) * k
    }
    if let m = mark {
      w = n.w != nil ? w : max(w, m.big.size().width * 0.92 + (m.small.map { $0.size().width + 6 } ?? 0) + (n.ok == false ? 20 : 0))
      y = max(y + (m.small == nil ? 14 : 18) * k, Paper.TOP + m.big.size().height * 0.74)
    }
    tall = max(y + 11, 52)
    let z = NSSize(width: w + Paper.PAD * 2, height: n.h.map { max(46, CGFloat($0)) } ?? min(tall, 380))
    off = min(max(0, off), max(0, tall - z.height))
    setFrameSize(z)
    bell.isHidden = mark == nil || n.ok != false
    bell.frame = NSRect(x: z.width - 29, y: z.height - 29, width: 17, height: 17)
    x.frame = NSRect(x: 0, y: 0, width: 17, height: 17)
    needsDisplay = true
  }
  var end: Date? {
    guard let a = n.due ?? n.at else { return nil }
    return n.dayOnly == true ? Calendar.current.date(bySettingHour: 18, minute: 0, second: 0, of: a) : a
  }
  var span: TimeInterval {
    guard let b = n.born, let e = end, e > b else { return 4 * 3600 }
    return e.timeIntervalSince(b)
  }
  var hot: CGFloat {
    guard n.ok != false, n.rep == nil, let l = end?.timeIntervalSinceNow else { return 0 }
    return l <= 0 ? 2 : CGFloat(max(0, 1 - l / min(86400, max(120, span / 4))))
  }
  static func mix(_ a: (CGFloat, CGFloat, CGFloat), _ b: (CGFloat, CGFloat, CGFloat), _ k: CGFloat) -> (CGFloat, CGFloat, CGFloat) {
    (a.0 + (b.0 - a.0) * k, a.1 + (b.1 - a.1) * k, a.2 + (b.2 - a.2) * k)
  }
  var ink: NSColor {
    if let s = skinInk, skin != nil { return s }
    return hot >= 2 ? NSColor(red: 1, green: 0.97, blue: 0.92, alpha: 1) : INK
  }
  var near: CGFloat {
    guard let l = end?.timeIntervalSinceNow else { return 0 }
    return CGFloat(1 - min(1, max(0, l / min(span, 2 * 86400))))
  }
  var mark: (big: NSAttributedString, small: NSAttributedString?)? {
    guard let a = n.at, !n.rang || n.rep == nil else { return nil }
    var big = ""
    var side = ""
    if let r = n.rep, r.hasPrefix("every:") {
      let q = r.split(separator: ":").compactMap { Int($0) }
      let h = q[0] % 60 == 0
      big = "\(h ? q[0] / 60 : q[0])"
      side = App.T(h ? "小时一次" : "分钟一次") + (q[1] == 9 && q[2] == 23 ? "" : "\n\(q[1])–\(q[2])" + App.T(" 点"))
    } else {
      let L =
        (n.due.map { d in
          n.dayOnly == true
            ? {
              let f = DateFormatter()
              f.dateFormat = "M.d"
              return f.string(from: d)
            }() : Paper.clock(d)
        } ?? When.label(n.rep, a)).split(separator: " ").map(String.init)
      big = L.last ?? ""
      side = L.dropLast().joined(separator: " ")
      if n.text.contains(side) { side = "" }
    }
    let f = NSFont.systemFont(ofSize: 34 * n.z, weight: .heavy)
    let B = NSFont(descriptor: f.fontDescriptor.withDesign(.rounded) ?? f.fontDescriptor, size: 34 * n.z) ?? f
    let al = 0.10 + 0.24 * pow(near, 1.6)
    let ghost = n.ok == false
    var A: [NSAttributedString.Key: Any] = [.font: B, .kern: -1.2 * n.z]
    if ghost {
      A[.strokeWidth] = 2.4
      A[.strokeColor] = ink.withAlphaComponent(0.34)
      A[.foregroundColor] = NSColor.clear
    } else if hot >= 2 {
      A[.foregroundColor] = NSColor(red: 1, green: 0.93, blue: 0.86, alpha: 0.42)
    } else if skin != nil, hot < 0.02 {
      A[.foregroundColor] = ink.withAlphaComponent(al + 0.06)
    } else {
      let c = Paper.mix((0.29, 0.165, 0.133), (0.86, 0.20, 0.12), min(1, hot * 1.6))
      A[.foregroundColor] = NSColor(red: c.0, green: c.1, blue: c.2, alpha: al + 0.36 * hot)
    }
    let P = NSMutableParagraphStyle()
    P.alignment = .right
    return (
      NSAttributedString(string: big, attributes: A),
      side.isEmpty
        ? nil
        : NSAttributedString(
          string: side,
          attributes: [
            .font: NSFont.systemFont(ofSize: 9.5 * n.z, weight: .bold),
            .foregroundColor: ink.withAlphaComponent(ghost ? 0.38 : min(0.7, al + 0.22)), .paragraphStyle: P,
          ])
    )
  }
  func paintMark(_ b: NSRect) {
    guard let m = mark else { return }
    let z = m.big.size()
    let o = NSPoint(x: b.maxX - z.width - 3 - (bell.isHidden ? 0 : 20), y: b.maxY - z.height + 6 * n.z)
    m.big.draw(at: o)
    if let s = m.small {
      let q = s.size()
      s.draw(in: NSRect(x: o.x - q.width - 5 * n.z, y: b.maxY - q.height - 6 * n.z, width: q.width + 1, height: q.height + 1))
    }
  }
  static func clock(_ d: Date) -> String {
    let f = DateFormatter()
    let C = Calendar.current
    f.dateFormat = C.isDateInToday(d) ? "H:mm" : C.isDateInTomorrow(d) ? "'\(App.T("明天"))' H:mm" : "M.d H:mm"
    return f.string(from: d)
  }
  func paper(_ raw: Bool) {
    let b = bounds.insetBy(dx: 6, dy: 6)
    let h = { (k: Int) -> CGFloat in
      let v = sin(Double(self.n.id.utf8.reduce(7) { ($0 &* 31 &+ Int($1)) % 9973 } + k) * 127.1) * 43758.5
      return CGFloat(v - floor(v))
    }
    let c = (0..<8).map { 3 + h($0) * 5 }
    let Q = [
      NSPoint(x: b.minX + c[0], y: b.minY), NSPoint(x: b.minX, y: b.minY + c[1]), NSPoint(x: b.minX + h(9) * 1.5, y: b.maxY - c[2]),
      NSPoint(x: b.minX + c[3], y: b.maxY), NSPoint(x: b.maxX - c[4], y: b.maxY - h(10) * 1.5), NSPoint(x: b.maxX, y: b.maxY - c[5]),
      NSPoint(x: b.maxX - h(11) * 1.5, y: b.minY + c[6]), NSPoint(x: b.maxX - c[7], y: b.minY + h(12)),
    ]
    let p = NSBezierPath()
    p.move(to: Q[0])
    Q.dropFirst().forEach { p.line(to: $0) }
    p.close()
    NSGraphicsContext.saveGraphicsState()
    if !raw {
      let sh = NSShadow()
      sh.shadowColor = NSColor(white: 0, alpha: 0.26)
      sh.shadowBlurRadius = 5
      sh.shadowOffset = NSSize(width: 0, height: -2)
      sh.set()
    }
    let T = hot >= 2 ? (0.89, 0.34, 0.25) : Paper.mix(Paper.TINTS[n.tint % 5], (1, 0.80, 0.70), min(1, hot * 1.2) * 0.7)
    NSColor(red: T.0, green: T.1, blue: T.2, alpha: 1).setFill()
    p.fill()
    NSGraphicsContext.restoreGraphicsState()
    NSGraphicsContext.saveGraphicsState()
    p.addClip()
    let q = NSBezierPath()
    q.move(to: NSPoint(x: b.minX, y: b.maxY - 15))
    q.line(to: NSPoint(x: b.minX + 6, y: b.maxY - 10))
    q.line(to: NSPoint(x: b.minX + min(38, b.width * 0.3), y: b.maxY))
    q.line(to: NSPoint(x: b.minX, y: b.maxY))
    q.close()
    NSColor(red: 0.45, green: 0.22, blue: 0.17, alpha: 0.15).setFill()
    q.fill()
    if !raw { paintMark(b) }
    NSGraphicsContext.restoreGraphicsState()
    let L = Array(Q[0...6])
    var seg: [CGFloat] = []
    for i in 0..<6 { seg.append(hypot(L[i + 1].x - L[i].x, L[i + 1].y - L[i].y)) }
    let left = seg[0] + seg[1] + seg[2]
    let all = left + seg[3] + seg[4] + seg[5] * 0.45
    var run: CGFloat = 0
    NSColor(red: 0.33, green: 0.225, blue: 0.195, alpha: 1).setFill()
    pen: for i in 0..<6 {
      let m = max(1, Int(seg[i] / 0.7))
      for j in 0..<m {
        let u = CGFloat(j) / CGFloat(m)
        let d = run + seg[i] * u
        if d > all { break pen }
        let w = 1.75 * pow(min(1, d / max(1, left * 0.55)), 0.7) * pow(min(1, (all - d) / max(1, all * 0.42)), 0.75)
        if w < 0.22 { continue }
        NSBezierPath(
          ovalIn: NSRect(x: L[i].x + (L[i + 1].x - L[i].x) * u - w / 2, y: L[i].y + (L[i + 1].y - L[i].y) * u - w / 2, width: w, height: w)
        ).fill()
      }
      run += seg[i]
    }
    Pin.draw(NSPoint(x: b.midX, y: b.minY + 4), 6.2, up: n.stuck ? 0 : 1)
  }
  var skin: NSImage?, skinInk: NSColor?, skinKey = "", askKey = "", sid = 0
  var wantKey: String {
    let l = UserDefaults.standard.string(forKey: "look") ?? "原样"
    return l == "原样" || host == nil ? "" : "\(l)|\(Int(bounds.width))x\(Int(bounds.height))|\(n.tint)|\(n.stuck)|\(Int(min(hot, 2) * 8))"
  }
  func askSkin() {
    let k = wantKey
    if k == askKey { return }
    askKey = k
    if k.isEmpty {
      skin = nil
      skinInk = nil
      skinKey = ""
      needsDisplay = true
      return
    }
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.08) { [weak self] in
      guard let s = self, s.askKey == k, s.pull == nil else {
        self?.askKey = ""
        return
      }
      let z = s.bounds.size
      let r = NSBitmapImageRep(
        bitmapDataPlanes: nil, pixelsWide: Int(z.width * 2), pixelsHigh: Int(z.height * 2), bitsPerSample: 8, samplesPerPixel: 4,
        hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
      r.size = z
      guard let c = NSGraphicsContext(bitmapImageRep: r) else { return }
      NSGraphicsContext.saveGraphicsState()
      let fc = NSGraphicsContext(cgContext: c.cgContext, flipped: true)
      NSGraphicsContext.current = fc
      let t = NSAffineTransform()
      t.translateX(by: 0, yBy: z.height)
      t.scaleX(by: 1, yBy: -1)
      t.concat()
      s.paper(true)
      NSGraphicsContext.restoreGraphicsState()
      if let d = r.representation(using: .png, properties: [:]) { s.host?.boss?.js("pet.skin(\(s.sid),'\(d.base64EncodedString())')") }
    }
  }
  static func paperOf(_ r: NSBitmapImageRep) -> NSColor {
    r.colorAt(x: r.pixelsWide / 2, y: r.pixelsHigh / 4)?.usingColorSpace(.deviceRGB) ?? .white
  }
  static func inkOf(_ r: NSBitmapImageRep) -> NSColor {
    var C: [(CGFloat, NSColor)] = []
    for y in stride(from: 6, to: r.pixelsHigh, by: max(3, r.pixelsHigh / 40)) {
      for x in stride(from: 6, to: r.pixelsWide, by: max(3, r.pixelsWide / 60)) {
        if let c = r.colorAt(x: x, y: y)?.usingColorSpace(.deviceRGB), c.alphaComponent > 0.9 {
          C.append((c.redComponent * 0.3 + c.greenComponent * 0.59 + c.blueComponent * 0.11, c))
        }
      }
    }
    C.sort { $0.0 < $1.0 }
    guard let lo = C.first, let hi = C.last else { return INK }
    let mid = C[C.count / 2].0
    let dark = lo.0 < 0.42 && mid - lo.0 > 0.3 ? lo.1 : NSColor(red: 0.13, green: 0.11, blue: 0.12, alpha: 1)
    return mid > 0.5 ? dark : hi.0 - mid > 0.35 ? hi.1 : NSColor(white: 0.97, alpha: 1)
  }
  func gotSkin(_ d: Data) {
    guard !askKey.isEmpty, let r = NSBitmapImageRep(data: d) else { return }
    let m = NSImage(size: bounds.size)
    m.addRepresentation(r)
    skin = m
    skinKey = askKey
    skinInk = Paper.inkOf(r)
    needsDisplay = true
  }
  override func draw(_ d: NSRect) {
    let b = bounds.insetBy(dx: 6, dy: 6)
    askSkin()
    if let s = skin, !wantKey.isEmpty, pull == nil {
      NSGraphicsContext.current?.imageInterpolation = .none
      s.draw(
        in: bounds, from: .zero, operation: .sourceOver, fraction: 1, respectFlipped: true,
        hints: [.interpolation: NSImageInterpolation.none.rawValue])
      paintMark(b)
    } else {
      paper(false)
    }
    if inside, ed == nil, bell.isHidden {
      INK.withAlphaComponent(0.5).setStroke()
      for q in [5.0, 9.0] {
        let g = NSBezierPath()
        g.move(to: NSPoint(x: b.maxX - 4, y: b.maxY - 4 - q))
        g.line(to: NSPoint(x: b.maxX - 4 - q, y: b.maxY - 4))
        g.lineWidth = 1.5
        g.lineCapStyle = .round
        g.stroke()
      }
    }
    guard ed == nil else { return }
    NSGraphicsContext.saveGraphicsState()
    defer { NSGraphicsContext.restoreGraphicsState() }
    NSBezierPath(rect: NSRect(x: b.minX, y: b.minY + 14, width: b.width, height: b.height - 17)).addClip()
    let mv = NSAffineTransform()
    mv.translateX(by: 0, yBy: -off)
    mv.concat()
    if tall > bounds.height + 1 {
      let v = bounds.height - 34
      let q = max(18, v * bounds.height / tall)
      let yy = 18 + off + (v - q) * off / max(1, tall - bounds.height)
      ink.withAlphaComponent(inside ? 0.35 : 0.16).setFill()
      NSBezierPath(roundedRect: NSRect(x: b.maxX - 5, y: yy, width: 2.6, height: q), xRadius: 1.3, yRadius: 1.3).fill()
    }
    for (i, l) in rows.enumerated() where i < rects.count {
      let off = l.off
      attr(l.s, off, l.head).draw(with: rects[i], options: [.usesLineFragmentOrigin])
      if l.box {
        let k = n.z
        let r = NSRect(x: Paper.PAD, y: rects[i].minY + 3 * k, width: 11 * k, height: 11 * k)
        let o = NSBezierPath(ovalIn: r)
        (off ? ink.withAlphaComponent(0.42) : ink).setStroke()
        o.lineWidth = 1.4
        o.stroke()
        if off {
          let v = NSBezierPath()
          v.move(to: NSPoint(x: r.minX + 2.6 * k, y: r.midY + 0.4 * k))
          v.line(to: NSPoint(x: r.midX - 0.6 * k, y: r.maxY - 2.8 * k))
          v.line(to: NSPoint(x: r.maxX - 1, y: r.minY + 0.8))
          v.lineWidth = 1.6 * k
          v.lineCapStyle = .round
          v.stroke()
        }
      }
    }
  }
  override func acceptsFirstMouse(for e: NSEvent?) -> Bool { true }
  override func updateTrackingAreas() {
    super.updateTrackingAreas()
    trackingAreas.forEach(removeTrackingArea)
    addTrackingArea(NSTrackingArea(rect: bounds, options: [.mouseEnteredAndExited, .mouseMoved, .activeAlways], owner: self))
  }
  var pinBox: NSRect { NSRect(x: bounds.midX - 13, y: 0, width: 26, height: 19) }
  override func mouseMoved(with e: NSEvent) {
    let o = ed == nil && pinBox.contains(convert(e.locationInWindow, from: nil))
    if o != overPin {
      overPin = o
      needsDisplay = true
    }
  }
  func stick(_ on: Bool) {
    n.pin = on
    n.side = 0
    if on, maybe {
      maybe = false
      n.ok = true
      fit()
      host?.resize(self)
    }
    if let f = window?.frame {
      n.x = Double(f.minX)
      n.y = Double(f.minY)
    }
    host?.save()
    needsDisplay = true
    if on { Pops.it.pop() }
  }
  override func rightMouseDown(with e: NSEvent) {
    let m = NSMenu()
    for (s, a) in [("复制", #selector(copyAll)), ("大小合适就好", #selector(auto)), ("换个颜色", #selector(tint)), ("改字", #selector(editNow))] {
      let i = NSMenuItem(title: App.T(s), action: a, keyEquivalent: "")
      i.target = self
      m.addItem(i)
    }
    NSMenu.popUpContextMenu(m, with: e, for: self)
  }
  @objc func copyAll() {
    NSPasteboard.general.clearContents()
    NSPasteboard.general.setString(n.text, forType: .string)
  }
  @objc func auto() {
    n.w = nil
    n.h = nil
    off = 0
    fit()
    host?.resize(self)
  }
  @objc func tint() {
    n.tint = (n.tint + 1) % 5
    needsDisplay = true
    host?.save()
  }
  @objc func editNow() { edit() }
  var touch = 0
  override func mouseEntered(with e: NSEvent) {
    touch += 1
    inside = true
    needsDisplay = true
    x.isHidden = ed != nil
    host?.slide(self, true)
  }
  override func mouseExited(with e: NSEvent) {
    inside = false
    overPin = false
    needsDisplay = true
    x.isHidden = true
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.35) { [weak self] in
      guard let s = self, !s.inside, s.down == nil, s.pull == nil, s.ed == nil else { return }
      if s.n.side != 0 { s.host?.slide(s, false) } else { s.host?.later(s) }
    }
  }
  override func mouseDown(with e: NSEvent) {
    touch += 1
    let p = convert(e.locationInWindow, from: nil)
    if ed != nil {
      if !bell.isHidden, bell.frame.insetBy(dx: -4, dy: -4).contains(p) {
        n.ok = true
        Pops.it.pop()
      }
      maybe = false
      finish()
      return
    }
    if !x.isHidden, x.frame.insetBy(dx: -3, dy: -3).contains(p) {
      host?.pop(self)
      return
    }
    if pinBox.contains(p) {
      stick(!n.stuck)
      return
    }
    if grip.contains(p), bell.isHidden || !bell.frame.contains(p) {
      pull = (NSEvent.mouseLocation, 1, window!.frame)
      return
    }
    if e.clickCount == 2 {
      edit()
      return
    }
    down = (NSEvent.mouseLocation, window!.frame.origin)
    moved = false
  }
  override func mouseDragged(with e: NSEvent) {
    touch += 1
    if let g = pull {
      let m = NSEvent.mouseLocation
      n.w = Double(min(900, max(96, g.2.width + m.x - g.0.x)))
      n.h = Double(max(46, g.2.height - m.y + g.0.y))
      fit()
      window!.setFrame(NSRect(x: g.2.minX, y: g.2.maxY - frame.height, width: frame.width, height: frame.height), display: true)
      return
    }
    guard let d = down, !n.stuck else { return }
    let m = NSEvent.mouseLocation
    if !moved, hypot(m.x - d.0.x, m.y - d.0.y) < 4 { return }
    moved = true
    n.side = 0
    window!.setFrameOrigin(NSPoint(x: d.1.x + m.x - d.0.x, y: d.1.y + m.y - d.0.y))
  }
  override func mouseUp(with e: NSEvent) {
    touch += 1
    if pull != nil {
      pull = nil
      if let h = n.h, abs(CGFloat(h) - tall) < 14 || CGFloat(h) > tall { n.h = CGFloat(h) > tall + 14 ? h : nil }
      fit()
      host?.resize(self)
      return
    }
    guard down != nil else { return }
    down = nil
    if moved {
      host?.drop(self)
      return
    }
    let p = convert(e.locationInWindow, from: nil)
    if mark != nil, markBox.contains(p) {
      tick()
      return
    }
    let R = rows
    let up = off
    guard
      let i = rects.firstIndex(where: { NSRect(x: 0, y: $0.minY - 3 - up, width: Paper.PAD + 19 * n.z, height: $0.height + 6).contains(p) }
      ), R[i].box
    else { return }
    check(i)
    if rows.filter({ $0.box }).allSatisfy({ $0.off }), n.rep == nil, !rows.contains(where: { !$0.box }) || n.at == nil || n.rang {
      DispatchQueue.main.asyncAfter(deadline: .now() + 0.9) { [weak self] in
        guard let s = self, s.todo, s.rows.filter({ $0.box }).allSatisfy({ $0.off }) else { return }
        s.host?.pop(s)
      }
    }
  }
  func check(_ i: Int) {
    let r = rows[i]
    var L = n.text.components(separatedBy: "\n")
    L[r.i] = "- [" + (r.off ? " " : "x") + "] " + r.s
    n.text = L.joined(separator: "\n")
    if !r.off { Pops.it.pop() }
    advance()
    needsDisplay = true
    host?.save()
  }
  func advance() {
    guard n.due != nil, n.rep == nil, rows.filter({ $0.box }).count > 1 else { return }
    let now = Date()
    if let x = When.next(in: n.text, now) {
      n.due = x.at
      n.dayOnly = !x.clock
      n.at = When.ring(x, now)
      n.rang = false
    } else if !rows.contains(where: { $0.box && !$0.off }) {
      n.at = nil
      n.due = nil
    }
  }
  var markBox: NSRect {
    guard let m = mark else { return .zero }
    let z = m.big.size()
    return bell.isHidden
      ? NSRect(x: bounds.maxX - z.width - 10, y: bounds.maxY - z.height * 0.8 - 6, width: z.width, height: z.height * 0.8 - 8)
      : bell.frame.insetBy(dx: -5, dy: -5)
  }
  var grip: NSRect { NSRect(x: bounds.maxX - 19, y: bounds.maxY - 19, width: 19, height: 19) }
  var pull: (NSPoint, CGFloat, NSRect)?
  override func scrollWheel(with e: NSEvent) {
    guard ed == nil, tall > bounds.height + 1 else { return }
    off = min(max(0, off - e.scrollingDeltaY * (e.hasPreciseScrollingDeltas ? 1 : 10)), tall - bounds.height)
    needsDisplay = true
  }
  func tick() {
    if n.ok == false {
      n.ok = true
      if maybe {
        maybe = false
        host?.save()
        host?.later(self)
      }
      Pops.it.pop()
      fit()
      host?.resize(self)
    } else {
      turn()
    }
  }
  func turn() {
    if n.due != nil {
      n.due = nil
      n.at = nil
      fit()
      host?.resize(self)
      return
    }
    switch n.rep {
    case nil: n.rep = "day"
    case "day": n.rep = "work"
    case "work": n.rep = "week"
    default:
      n.rep = nil
      n.at = nil
    }
    if n.rep == "work", let a = n.at, Calendar.current.isDateInWeekend(a) { n.at = When.next("work", a, Date()) }
    fit()
    host?.resize(self)
  }
  func edit() {
    n.side = 0
    off = 0
    let t = NSTextView(frame: NSRect(x: 0, y: 0, width: max(bounds.width - Paper.PAD * 2 + 10, 170), height: max(bounds.height - 26, 40)))
    t.isVerticallyResizable = true
    t.string = n.text
    t.font = F
    t.textColor = INK
    t.insertionPointColor = INK
    t.drawsBackground = false
    t.isRichText = false
    t.allowsUndo = true
    t.delegate = self
    t.defaultParagraphStyle = Paper.PS
    ed = t
    x.isHidden = true
    let sc = NSScrollView(frame: NSRect(x: Paper.PAD - 5, y: Paper.TOP - 1, width: t.frame.width, height: t.frame.height))
    sc.drawsBackground = false
    sc.hasVerticalScroller = false
    sc.documentView = t
    box = sc
    addSubview(sc, positioned: .below, relativeTo: x)
    grow()
    window?.makeKey()
    window?.makeFirstResponder(t)
    t.setSelectedRange(NSRange(location: (n.text as NSString).length, length: 0))
    NotificationCenter.default.addObserver(self, selector: #selector(finish), name: NSWindow.didResignKeyNotification, object: window)
  }
  func grow() {
    guard let t = ed, let l = t.layoutManager, let c = t.textContainer else { return }
    l.ensureLayout(for: c)
    let full = max(l.usedRect(for: c).height + 6, 22)
    let h = n.h.map { max(22, CGFloat($0) - (mark == nil ? 35 : 59)) } ?? min(full, 360)
    t.setFrameSize(NSSize(width: t.frame.width, height: full))
    box?.setFrameSize(NSSize(width: t.frame.width, height: h))
    t.scrollRangeToVisible(t.selectedRange())
    let has = mark != nil
    let W = t.frame.width + Paper.PAD * 2 - 10
    setFrameSize(NSSize(width: W, height: h + (has ? 59 : 35)))
    bell.isHidden = !has || n.ok != false
    bell.frame = NSRect(x: W - 29, y: bounds.height - 29, width: 17, height: 17)
    host?.resize(self)
    needsDisplay = true
  }
  func hear() {
    if n.due != nil { return }
    if n.long {
      n.at = nil
      n.rep = nil
      return
    }
    let r = When.rule(n.text)
    let now = Date()
    let was = (n.rep, n.at)
    defer { if n.rep != was.0 || n.at != was.1 && r?.hasPrefix("every:") != true { n.ok = false } }
    n.rang = false
    if When.begin(n.text, r, now) != was.1 || n.born == nil { n.born = now }
    n.rep = r
    if let r = r, r.hasPrefix("every:") {
      n.at = When.next(r, now, now)
    } else {
      n.at = When.begin(n.text, r, now)
      if n.at == nil { n.rep = nil } else if r == "work", Calendar.current.isDateInWeekend(n.at!) { n.at = When.next("work", n.at!, now) }
    }
  }
  func textDidChange(_ x: Notification) {
    if let t = ed {
      n.text = t.string
      hear()
    }
    grow()
  }
  func textView(_ t: NSTextView, doCommandBy s: Selector) -> Bool {
    if s == #selector(cancelOperation(_:)) {
      finish()
      return true
    }
    if s == #selector(insertNewline(_:)) {
      let q = t.string as NSString
      let l = q.substring(with: q.lineRange(for: NSRange(location: t.selectedRange().location, length: 0))).trimmingCharacters(
        in: .newlines)
      if l.range(of: "^\\s*[-*+•] ", options: .regularExpression) != nil {
        if l.trimmingCharacters(in: CharacterSet(charactersIn: " -*+•[]x")).isEmpty {
          t.insertText("", replacementRange: q.lineRange(for: NSRange(location: t.selectedRange().location, length: 0)))
        } else {
          t.insertText("\n- ", replacementRange: t.selectedRange())
        }
        return true
      }
    }
    return false
  }
  @objc func finish() {
    guard let t = ed else { return }
    NotificationCenter.default.removeObserver(self, name: NSWindow.didResignKeyNotification, object: window)
    let old = n.text
    let r0 = n.rep
    ed = nil
    n.text = t.string.trimmingCharacters(in: .whitespacesAndNewlines)
    box?.removeFromSuperview()
    box = nil
    if n.text.isEmpty {
      host?.pop(self)
      return
    }
    n.text = When.boxed(n.text, old)
    let v = n.at
    hear()
    if r0 == n.rep, v != nil, n.rep?.hasPrefix("every:") == true { n.at = v }
    fit()
    host?.resize(self)
    if !inside { host?.later(self) }
  }
}
final class Notes {
  weak var boss: App?
  var seq = 0
  var P: [Paper] = [], T: Timer?
  let U = App.BOX.appendingPathComponent("notes.json")
  init(_ b: App) {
    boss = b
    if let d = try? Data(contentsOf: U), let L = try? JSONDecoder().decode([Note].self, from: d) { L.forEach { put($0) } }
    T = Timer.scheduledTimer(withTimeInterval: 5, repeats: true) { [weak self] _ in self?.tick() }
  }
  func save() {
    try? FileManager.default.createDirectory(at: App.BOX, withIntermediateDirectories: true, attributes: [.posixPermissions: 0o700])
    if let d = try? JSONEncoder().encode(P.filter { !$0.maybe }.map { $0.n }) {
      try? d.write(to: U, options: .atomic)
      try? FileManager.default.setAttributes([.posixPermissions: 0o600], ofItemAtPath: U.path)
    }
  }
  func add(_ t: String, _ c: NSPoint, tint: Int? = nil, write: Bool = false, ok: Bool = false) {
    var n = Note()
    n.text = When.boxed(t.trimmingCharacters(in: .whitespacesAndNewlines))
    n.tint = tint ?? P.count % 5
    n.x = Double(c.x)
    n.y = Double(c.y)
    let p = put(n)
    p.hear()
    if ok { p.n.ok = true }
    p.fit()
    let w = p.window!
    w.setContentSize(p.frame.size)
    w.setFrameOrigin(NSPoint(x: c.x - p.bounds.width / 2, y: c.y - p.bounds.height / 2))
    keepIn(p)
    pinIn(p)
    save()
    if write { p.edit() } else { later(p) }
  }
  func ask(_ d: When.Due, _ c: NSPoint, _ H: CGFloat) {
    P.filter { $0.maybe }.forEach { drop(maybe: $0) }
    var n = Note()
    n.text = d.what
    n.tint = 0
    if !d.soon {
      n.due = d.at
      n.dayOnly = !d.clock
    }
    n.at = d.ring
    n.born = Date()
    n.ok = false
    let p = put(n)
    p.maybe = true
    p.fit()
    let w = p.window!
    let a = scr(p)
    let z = p.frame.size
    w.setContentSize(z)
    let right = c.x + H * 0.36 + z.width + 8 < a.maxX
    w.setFrameOrigin(
      NSPoint(x: right ? c.x + H * 0.36 : c.x - H * 0.36 - z.width, y: min(max(a.minY + 8, c.y - z.height * 0.3), a.maxY - z.height - 8)))
    pinIn(p)
    wait(p, 10)
  }
  func wait(_ p: Paper, _ s: Double) {
    DispatchQueue.main.asyncAfter(deadline: .now() + s) { [weak self, weak p] in
      guard let s = self, let p = p, p.maybe else { return }
      if p.inside || p.ed != nil { s.wait(p, 3) } else { s.drop(maybe: p) }
    }
  }
  func drop(maybe p: Paper) {
    p.maybe = false
    P.removeAll { $0 === p }
    guard let w = p.window else { return }
    NSAnimationContext.runAnimationGroup(
      {
        $0.duration = 0.25
        w.animator().alphaValue = 0
      }, completionHandler: { w.orderOut(nil) })
  }
  func pinIn(_ p: Paper) {
    guard let w = p.window else { return }
    let f = w.frame
    w.setFrameOrigin(NSPoint(x: f.minX, y: f.minY + 14))
    w.alphaValue = 0
    NSAnimationContext.runAnimationGroup {
      $0.duration = 0.18
      $0.timingFunction = CAMediaTimingFunction(controlPoints: 0.3, 1.5, 0.5, 1)
      w.animator().alphaValue = 1
      w.animator().setFrame(f, display: true)
    }
    Pops.it.pop()
  }
  @discardableResult func put(_ n: Note) -> Paper {
    let p = Paper(n, self)
    seq += 1
    p.sid = 100000 + seq
    let w = NotePanel(
      contentRect: NSRect(x: n.x, y: n.y, width: p.bounds.width, height: p.bounds.height), styleMask: [.borderless, .nonactivatingPanel],
      backing: .buffered, defer: false)
    w.isOpaque = false
    w.backgroundColor = .clear
    w.hasShadow = false
    w.level = .floating
    w.hidesOnDeactivate = false
    w.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
    w.contentView = p
    P.append(p)
    keepIn(p)
    w.orderFrontRegardless()
    return p
  }
  func scr(_ p: Paper) -> NSRect { (p.window?.screen ?? NSScreen.main ?? NSScreen.screens[0]).visibleFrame }
  func keepIn(_ p: Paper) {
    guard let w = p.window, p.n.side == 0 else {
      slide(p, false)
      return
    }
    let a = scr(p)
    let f = w.frame
    w.setFrameOrigin(NSPoint(x: min(max(a.minX, f.minX), a.maxX - f.width), y: min(max(a.minY, f.minY), a.maxY - f.height)))
    p.n.x = Double(w.frame.minX)
    p.n.y = Double(w.frame.minY)
  }
  func resize(_ p: Paper) {
    guard let w = p.window else { return }
    let f = w.frame
    let z = p.frame.size
    w.setFrame(NSRect(x: f.minX, y: f.maxY - z.height, width: z.width, height: z.height), display: true)
    if p.ed == nil { keepIn(p) }
    save()
  }
  func drop(_ p: Paper) {
    guard let w = p.window else { return }
    let a = scr(p)
    let f = w.frame
    if f.maxX > a.maxX + 14 || f.minX < a.minX - 14 {
      tuck(p)
    } else {
      p.n.side = 0
      keepIn(p)
    }
    save()
  }
  func later(_ p: Paper) {
    guard !p.n.stuck, !p.maybe else { return }
    let k = p.touch
    DispatchQueue.main.asyncAfter(deadline: .now() + 3.5) { [weak self, weak p] in
      guard let s = self, let p = p, p.touch == k, !p.n.stuck, !p.inside, p.down == nil, p.ed == nil, p.n.side == 0,
        s.P.contains(where: { $0 === p })
      else { return }
      s.tuck(p)
      s.save()
    }
  }
  func tuck(_ p: Paper) {
    guard let w = p.window else { return }
    let a = scr(p)
    let f = w.frame
    p.n.side = f.midX > a.midX ? 1 : -1
    let O = P.filter { $0 !== p && $0.n.side == p.n.side }.map { (CGFloat($0.n.y), CGFloat($0.n.y) + $0.bounds.height) }
    let free = { (y: CGFloat) in y >= a.minY && y + f.height <= a.maxY && !O.contains { y < $0.1 - 6 && y + f.height > $0.0 + 6 } }
    let y0 = min(max(a.minY, f.minY), a.maxY - f.height)
    var y = y0
    for d in stride(from: CGFloat(0), to: a.height, by: 8) {
      if free(y0 - d) {
        y = y0 - d
        break
      }
      if free(y0 + d) {
        y = y0 + d
        break
      }
    }
    p.n.y = Double(y)
    slide(p, false)
  }
  func peekAll() {
    for p in P where p.n.side != 0 {
      slide(p, true)
      DispatchQueue.main.asyncAfter(deadline: .now() + 4) { [weak self, weak p] in
        if let p = p, !p.inside, p.n.side != 0 { self?.slide(p, false) }
      }
    }
  }
  func blocks() -> [NSRect] {
    P.compactMap { p in
      guard let w = p.window else { return nil }
      if p.n.side == 0 { return w.frame }
      guard boss?.chipLone == true else { return nil }
      let a = scr(p)
      let f = w.frame
      return NSRect(x: p.n.side > 0 ? a.maxX - f.width : a.minX, y: CGFloat(p.n.y), width: f.width, height: f.height)
    }
  }
  func resettle() { for p in P where p.n.side != 0 && !p.inside { slide(p, false) } }
  func peek(_ p: Paper) -> CGFloat {
    if boss?.chipLone == true { return -4 }
    let w = p.bounds.width
    return p.hot >= 2 ? min(w, max(70, w * 0.62)) : 22 + max(0, min(w * 0.5, 90) - 22) * p.hot
  }
  func slide(_ p: Paper, _ show: Bool) {
    guard p.n.side != 0, let w = p.window else { return }
    let a = scr(p)
    let f = w.frame
    let x = p.n.side > 0 ? (show ? a.maxX - f.width : a.maxX - peek(p)) : (show ? a.minX : a.minX - f.width + peek(p))
    NSAnimationContext.runAnimationGroup {
      $0.duration = 0.22
      $0.timingFunction = CAMediaTimingFunction(controlPoints: 0.2, 1.1, 0.4, 1)
      w.animator().setFrame(NSRect(x: x, y: CGFloat(p.n.y), width: f.width, height: f.height), display: true)
    }
  }
  func pop(_ p: Paper) {
    P.removeAll { $0 === p }
    save()
    Pops.it.pop()
    guard let w = p.window else { return }
    NSAnimationContext.runAnimationGroup(
      {
        $0.duration = 0.10
        w.animator().alphaValue = 0
        w.animator().setFrame(w.frame.insetBy(dx: -4, dy: -4), display: true)
      }, completionHandler: { w.orderOut(nil) })
  }
  func tick() {
    let now = Date()
    for p in P where p.mark != nil && p.ed == nil {
      p.needsDisplay = true
      if p.n.side != 0, !p.inside, p.down == nil, let w = p.window {
        let x = p.n.side > 0 ? scr(p).maxX - peek(p) : scr(p).minX - w.frame.width + peek(p)
        if abs(w.frame.minX - x) > 3 { slide(p, false) }
      }
    }
    for p in P {
      guard let a = p.n.at, p.n.ok != false, !p.n.rang, a <= now, p.ed == nil else { continue }
      let every = p.n.rep?.hasPrefix("every:") == true
      let away = CGEventSource.secondsSinceLastEventType(.hidSystemState, eventType: CGEventType(rawValue: ~0)!) > 300
      if let b = When.next(p.n.rep, a, now) {
        p.n.at = b
        if !every, p.todo { p.n.text = p.n.text.replacingOccurrences(of: "- [x] ", with: "- [ ] ") }
      } else {
        p.n.rang = true
        p.advance()
      }
      let R = p.rows
      let say = String(
        When.bare(Paper.plain(R.first { When.parse($0.s) != nil || When.rule($0.s) != nil }?.s ?? R.first { !$0.off }?.s ?? "")).prefix(18))
      if now.timeIntervalSince(a) < (every ? 600 : 7200), !(every && away) {
        if p.n.side != 0 {
          slide(p, true)
          DispatchQueue.main.asyncAfter(deadline: .now() + 8) { [weak self, weak p] in if let p = p, !p.inside { self?.slide(p, false) } }
        }
        boss?.tell(say, every) { [weak self, weak p] in
          guard let s = self, let p = p else { return false }
          return s.P.contains { $0 === p } && p.rows.contains { !$0.off }
        }
        shake(p)
      }
      p.fit()
      resize(p)
    }
  }
  func skin(_ i: Int, _ d: Data) { P.first { $0.sid == i }?.gotSkin(d) }
  func restyle() {
    P.forEach {
      $0.askKey = "-"
      $0.needsDisplay = true
    }
  }
  func shake(_ p: Paper) {
    guard let w = p.window else { return }
    let o = w.frame.origin
    guard p.n.side == 0 else { return }
    for k in 0..<10 {
      DispatchQueue.main.asyncAfter(deadline: .now() + Double(k) * 0.05) {
        w.setFrameOrigin(NSPoint(x: o.x + (k == 9 ? 0 : k % 2 == 0 ? 4 : -4), y: o.y))
      }
    }
  }
}
extension When {
  struct Due {
    var at: Date
    var ring: Date
    var what: String
    var clock: Bool
    var soon = false
  }
  static func soon(_ s0: String) -> String {
    var s = s0
    if let r = s.range(of: "(请|烦请|麻烦)?(您|你|大家|各位)?(务必)?(尽快|尽早|抓紧(时间)?|及时|近期|有空)(地)?", options: .regularExpression) {
      let b = String(s[r.upperBound...])
      if b.count > 3 { s = b }
    }
    s = s.replacingOccurrences(of: "[,，](可|请)?(点击|戳|复制|登录|详询|如有).*$", with: "", options: .regularExpression).replacingOccurrences(
      of: "https?://\\S+|[a-z0-9.-]+\\.(cn|com)/\\S*", with: "", options: .regularExpression
    ).replacingOccurrences(of: "^(将|把)", with: "", options: .regularExpression).replacingOccurrences(
      of: "[:：]\\s*", with: " ", options: .regularExpression
    ).trimmingCharacters(in: CharacterSet(charactersIn: " ,，。、"))
    return s.count > 46 ? String(s.prefix(44)) + "…" : s.isEmpty ? s0 : s
  }
  static func en(_ t: String, _ now: Date) -> Due? {
    let C = Calendar.current
    let act =
      "\\b(due|deadline|by|before|until|expires?|expiring|ends?|ending|renews?|renewal|will be charged|rsvp|submit|reply|respond|register|appointment|meeting|call|interview|flight|departs?|check[- ]?in|pick ?up|deliver(y|ed)?|remind(er)?|don't forget|cancel(l?ed)?|terminated|suspended|closed)\\b"
    func has(_ s: String, _ r: String) -> Bool { s.range(of: r, options: [.regularExpression, .caseInsensitive]) != nil }
    guard has(t, act), let D = try? NSDataDetector(types: NSTextCheckingResult.CheckingType.date.rawValue) else { return nil }
    var S: [String] = []
    t.enumerateSubstrings(in: t.startIndex..., options: .bySentences) { s, _, _, _ in
      s.map { x in
        S += x.components(separatedBy: "\n").map { $0.trimmingCharacters(in: CharacterSet(charactersIn: " •-*\t")) }.filter { $0.count > 3 }
      }
    }
    for s0 in S where has(s0, act) {
      var s = s0
      for r in ["\\b([0-3]?[0-9])(?:st|nd|rd|th)?(?: of)? (Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*\\.?,? (20[0-9]{2})\\b"] {
        s = s.replacingOccurrences(of: r, with: "$2 $1, $3", options: [.regularExpression, .caseInsensitive])
      }
      for g in D.matches(in: s, range: NSRange(s.startIndex..., in: s)) {
        guard var d = g.date, let r = Range(g.range, in: s) else { continue }
        let w = String(s[r])
        if g.duration > 0, has(w, "\\b(ends?|until|till|through|thru)\\b") { d += g.duration }
        let clock = has(w, "[0-9]:[0-9]{2}|\\b[0-9]{1,2} ?[ap]\\.?m|noon|midnight")
        guard has(w, "[0-9]|today|tonight|tomorrow|mon|tue|wed|thu|fri|sat|sun"), !has(s, "^(published|posted|updated|sent|created)\\b")
        else { continue }
        if !has(w, "20[0-9]{2}"), d < C.startOfDay(for: now), now.timeIntervalSince(d) > 90 * 86400 {
          d = C.date(byAdding: .year, value: 1, to: d)!
        }
        if !clock { d = C.date(bySettingHour: 18, minute: 0, second: 0, of: d)! }
        guard d > now, d.timeIntervalSince(now) < 370 * 86400 else { continue }
        let sub = has(s, "\\b(expires?|expiring|ends?|ending|renews?|renewal|charged|trial|cancel(l?ed)?|terminated|suspended)\\b")
        let day = C.startOfDay(for: d)
        var ring =
          sub
          ? C.date(bySettingHour: 10, minute: 0, second: 0, of: C.date(byAdding: .day, value: -1, to: day)!)!
          : clock ? d - (d.timeIntervalSince(now) > 6 * 3600 ? 2 * 3600 : 1800) : C.date(bySettingHour: 9, minute: 0, second: 0, of: d)!
        if ring <= now { ring = min(now + 1800, d - 60) }
        var q = s.replacingCharacters(
          in: r,
          with: w.range(of: "^(ends?|expires?|renews?)\\b", options: [.regularExpression, .caseInsensitive]).map { String(w[$0]) } ?? "")
        q = q.replacingOccurrences(
          of: "\\s*\\b(on|at|by|before|until|in|from)\\b\\s*(?=[.,!?]|$)", with: "", options: [.regularExpression, .caseInsensitive]
        ).replacingOccurrences(
          of: "^(please|your|dear \\w+,|hi \\w+,|reminder:|just a reminder that)\\s+", with: "",
          options: [.regularExpression, .caseInsensitive]
        ).replacingOccurrences(of: "\\b(to|on|at|by) (?=(in|at|on)\\b)", with: "", options: .regularExpression).replacingOccurrences(
          of: "\\s{2,}", with: " ", options: .regularExpression
        ).trimmingCharacters(in: CharacterSet(charactersIn: " .,!?:-"))
        q = q.prefix(1).uppercased() + q.dropFirst()
        return Due(at: d, ring: max(ring, now + 60), what: q.count > 80 ? String(q.prefix(78)) + "…" : q, clock: clock)
      }
    }
    return nil
  }
  static func ja(_ t: String, _ now: Date) -> Due? {
    let C = Calendar.current
    let act = "会議|ミーティング|打ち合わせ|打合せ|締め?切|期限|まで|提出|予約|面接|集合|参加|開催|日時|リマインド|忘れ|お願い|更新|期間終了|受け取り|通院|歯医者"
    guard m(t, act) != nil, m(t, "セール|クーポン|%OFF|配信停止|キャンペーン") == nil else { return nil }
    let S = t.components(separatedBy: CharacterSet(charactersIn: "\n。！!")).map { $0.trimmingCharacters(in: .whitespaces) }.filter {
      !$0.isEmpty
    }
    for s in S {
      let c = cn(s)
      let clock = m(c, "[0-9]{1,2}:[0-9]{2}|[0-9]{1,2}点|(分钟|小时)后") != nil
      let lim = m(s, "まで|締め?切|期限") != nil
      guard clock || lim, let d = clock ? parse(s, now) : parse(c + " 18:00", now),
        clock || m(c, "[0-9]{1,2}月[0-9]{1,2}日|周[一二三四五六日]|今天|明天|后天") != nil, d > now, d.timeIntervalSince(now) < 200 * 86400
      else { continue }
      var r = lim ? clock ? d - 7200 : C.date(bySettingHour: 9, minute: 0, second: 0, of: d)! : d - 900
      if r <= now { r = min(now + 1800, d - 60) }
      let D = "(?:(?:20[0-9]{2}年)?[0-9]{1,2}月[0-9]{1,2}日|[0-9]{1,2}/[0-9]{1,2}|(?:来週の?|今週の?)?[月火水木金土日]曜日?|明後日|明日|今日|本日)"
      let H = "(?:午前|午後|朝|夜)?の?[0-9]{1,2}(?:時(?:半|[0-9]{1,2}分)?|:[0-9]{2})"
      let Z = "(?:\\s*[~〜-]\\s*[0-9]{1,2}(?:時|:[0-9]{2})?)?(?:までに|まで|から|に|より)?"
      var w = s
      for q in [
        D + "\\s*(?:[(（][月火水木金土日][)）])?\\s*の?\\s*(?:" + H + ")?" + Z, H + Z, "^\\s*(?:日時|時間)\\s*[:：]?",
        "(?:を?お願い(?:いた)?します|してください|ください|です|があります)\\s*$",
      ] { w = w.replacingOccurrences(of: q, with: " ", options: .regularExpression) }
      w = w.replacingOccurrences(of: "\\s+", with: " ", options: .regularExpression).trimmingCharacters(
        in: CharacterSet(charactersIn: " 、，,:：はがをに"))
      if w.count < 2 { w = S.first { $0 != s && $0.count > 3 && m($0, "^(各位|皆様|お疲れ|場所)") == nil } ?? s }
      return Due(at: d, ring: max(r, now + 60), what: w.count > 46 ? String(w.prefix(44)) + "…" : w, clock: clock)
    }
    return nil
  }
  static let AD =
    "退订|回[TtNn]\\b|拒收请回复|限时(优惠|抢|特|折)|优惠券|满[0-9]+[减送]|[0-9.]+折|抢购|秒杀|大促|狂欢|立减|领取.{0,4}(红包|福利|礼)|红包|unsubscribe|[0-9]+% ?off|shop now|offers? (ends?|expires?|valid)|sale ends|final hours|last chance|limited[- ]time|promo ?code|for \\$0"
  static func due(_ t0: String, _ now: Date = Date()) -> Due? {
    let t = hours(ends(pre(t0.precomposedStringWithCompatibilityMapping, now), now)).trimmingCharacters(in: .whitespacesAndNewlines)
    if t.range(of: AD, options: [.regularExpression, .caseInsensitive]) != nil { return nil }
    if t.count < 2000, t.count > 8, t.range(of: "\\p{Han}|[ぁ-ヿ가-힣]", options: .regularExpression) == nil { return en(t, now) }
    if t.count < 700, t.range(of: "[ぁ-ヿ]", options: .regularExpression) != nil { return ja(t, now) }
    guard t.count >= 6, t.count < 700, m(t, "https?://\\S+$") == nil || t.count > 60 else { return nil }
    let I = items(t, now)
    let D = I.filter { $0.at != nil }
    if I.count >= 2, !D.isEmpty { return list(I, now) }
    if I.count == 1, let x = D.first { return Due(at: x.at!, ring: ring(x, now), what: x.what, clock: x.clock) }
    return one(t, now)
  }
  static func one(_ t: String, _ now: Date) -> Due? {
    let C = Calendar.current
    guard m(t, "请|务必|截止|之前|下班|前把|前将|前交|麻烦|辛苦|内完成|提交|报送|上报|反馈|报名|参加|召开|开会|会议|集合|记得|别忘|提醒|通知|交|填报|值班|预约|取件|到期|过期|失效|续费|扣款|还款") != nil else {
      return nil
    }
    let S = t.components(separatedBy: CharacterSet(charactersIn: "\n。！!;；")).map { $0.trimmingCharacters(in: .whitespaces) }.filter {
      !$0.isEmpty
    }.flatMap(split)
    var hit: (String, Date, Bool, Bool)?
    for s in S {
      if let q = rule(s), q == "week" || q.hasPrefix("days:") || q.hasPrefix("month:") { continue }
      if m(s, PAST) != nil || idle(s) { continue }
      let lim = lim(s)
      guard let (d, clock) = day(s, now, lim) else { continue }
      if d <= now { continue }
      if hit == nil || lim && !hit!.2 { hit = (s, d, lim, clock) }
    }
    if hit == nil,
      let s = S.first(where: {
        m($0, "尽快|尽早|抓紧|及时|速速|近期|有空(记得|帮)") != nil && m($0, "上传|提交|办理|完成|更新|缴|交|补|填|回复|反馈|确认|处理|领取|取件|续|报|寄|买|送|带|联系|核实") != nil
      })
    {
      let e = C.date(bySettingHour: 20, minute: 0, second: 0, of: now)!
      let d = now < e - 1800 ? e : C.date(bySettingHour: 9, minute: 0, second: 0, of: C.date(byAdding: .day, value: 1, to: now)!)!
      return Due(at: d, ring: d, what: soon(s), clock: true, soon: true)
    }
    guard let h = hit, h.1.timeIntervalSince(now) < 200 * 86400 else { return nil }
    var r = h.1
    if h.2 {
      r = h.3 ? h.1 - (h.1.timeIntervalSince(now) > 6 * 3600 ? 2 * 3600 : 1800) : C.date(bySettingHour: 9, minute: 0, second: 0, of: h.1)!
    } else {
      r = h.1 - 900
    }
    if m(h.0, "到期|过期|失效|续费|扣款|还款") != nil {
      r = C.date(bySettingHour: 10, minute: 0, second: 0, of: C.date(byAdding: .day, value: -1, to: h.1)!)!
    }
    if r <= now { r = min(now + 1800, h.1 - 60) }
    return Due(
      at: h.1, ring: max(r, now + 60),
      what: title(S, h.0).replacingOccurrences(of: "(?<=\\p{Han}) ?, ?(?=\\p{Han})", with: "，", options: .regularExpression), clock: h.3)
  }
  struct Item {
    var what: String
    var at: Date?
    var clock: Bool
    var lim: Bool
  }
  static func ends(_ s: String, _ now: Date) -> String {
    let C = Calendar.current
    let mo = C.component(.month, from: now)
    let y = C.component(.year, from: now)
    func last(_ k: Int, _ y: Int) -> String {
      var c = DateComponents()
      c.year = y
      c.month = k
      c.day = 1
      return "\(k)月\(C.range(of: .day, in: .month, for: C.date(from: c)!)!.count)日前"
    }
    let t = swap(s, "(?:(本|这个?)|(下个?)|(?<![0-9])([0-9]{1,2}|[一二三四五六七八九十]{1,3}))?月底(?:之|以)?前?") { g in
      if !g[2].isEmpty { return mo == 12 ? last(1, y + 1) : last(mo + 1, y) }
      if !g[3].isEmpty, let k = num(g[3]), k >= 1, k <= 12 { return last(k, k < mo ? y + 1 : y) }
      return g[3].isEmpty ? last(mo, y) : g[0]
    }
    return swap(t, "(?<![明去前])年底(?:之|以)?前?") { _ in "12月31日前" }
  }
  static func pre(_ s: String, _ now: Date) -> String {
    let C = Calendar.current
    var t = s
    if t.contains("大后天") {
      let d = C.date(byAdding: .day, value: 3, to: now)!
      t = t.replacingOccurrences(of: "大后天", with: "\(C.component(.month, from: d))月\(C.component(.day, from: d))日")
    }
    t = t.replacingOccurrences(of: "(?<=[本这每上下])(周|星期)日(?=报(?![名到]))", with: "$1\u{200B}日", options: .regularExpression)
    t = swap(t, "(?:(20[0-9]{2})年)?(?<![0-9])([0-9]{1,2})月([0-9]{1,2})[日号]") { g in
      guard let mo = Int(g[2]), let d = Int(g[3]), mo >= 1, mo <= 12 else { return g[0] }
      var c = DateComponents()
      c.year = Int(g[1]) ?? C.component(.year, from: now)
      c.month = mo
      c.day = 1
      let n = C.range(of: .day, in: .month, for: C.date(from: c)!)!.count
      return d >= 1 && d <= n ? g[0] : " "
    }
    t = t.replacingOccurrences(
      of: "(?:工作日|周一至周五|每天)?(?:[0-9]{1,2}|[一二三四五六七八九十]{1,3})点(?:以|之)?后(?=联系|致电|来电|拨打|咨询)", with: " ", options: .regularExpression)
    return t.replacingOccurrences(
      of: "(?m)^(\\s*(?:[【\\[][^】\\]\\n]{0,12}[】\\]])?\\s*(?:下个?(?:周|星期|礼拜)|下个?月)[^\\n:：，,。0-9]{0,8}[:：])[ \\t]*(?=\\S)", with: "$1\n",
      options: .regularExpression)
  }
  static func hours(_ s: String) -> String {
    let T = "(?:早上|上午|中午|下午|晚上)?(?:[0-9]{1,2}:[0-9]{2}|[0-9零一二两三四五六七八九十]{1,3}点(?:半|[0-9]{1,2}分?)?)"
    let R = T + "\\s*(?:-|~|～|—|–|至|到)\\s*" + T
    return s.replacingOccurrences(
      of:
        "(?:营业|客服|服务|办公|开放|门诊|接待|咨询|热线|开馆|售票|配送|运营|在线|工作)(?:时间|时段)[:：为是]?\\s*(?:(?:每天|每日|工作日|周末|节假日|全年|(?:周|星期)[一二三四五六日天](?:至|到|-|~)(?:周|星期)?[一二三四五六日天])[:：]?\\s*)?"
        + R + "|(?:每天|每日)?" + R + "\\s*(?:营业|开放|接待|服务|在线|开门)", with: " ", options: .regularExpression)
  }
  static let CHAT =
    "太(?:好看|好吃|好玩|好听|棒|赞|美|爽|精彩)了|推荐给你|^现在是|大概.{0,3}点(?:左右)?到|了[0-9一二三四五六七八九十]{1,2}点多|好困|好累|好烦|好饿|困死|累死|烦死|饿死|不想(起|上班|去|动)|呜{2,}|唉|啊{2,}|哈{2,}|😭|🥱|😴|😩"
  static func idle(_ s: String) -> Bool {
    let ask = m(s, "记得|别忘|提醒|请|务必|帮我|叫我|喊我") != nil
    if m(s, CHAT) != nil, !ask { return true }
    let e = s.trimmingCharacters(in: CharacterSet(charactersIn: " ,，。.!！~～"))
    return m(e, "^(我|俺|本人)(?!们)") != nil && (m(e, "[了啦]$") != nil || m(e, "了[,，]?(?:你呢|呢|哈+|哦|噢)$") != nil) && !ask
      && m(e, "要|得|该|准备|打算|会|改|推|延") == nil
  }
  static func lim(_ s: String) -> Bool {
    m(s, "到期|过期|失效|续费|扣款|还款|截止|截至|内完成|[天日周]之?内|为止|(?<=[一-龥0-9)\\s])(?<![提目当空])前(?![往台面期三两几段后列年任]|提(?!交|出|供|报))") != nil
      || m(s, "[0-9][日号]" + NO + ".*(报送|提交|上报|上交|填报|反馈|报名|交)") != nil
  }
  static let NUM =
    "[①-⑳]|[（(][0-9一二三四五六七八九十]{1,2}[)）]|(?:(?<=^|\\s|[。；;，,：:])(?:[0-9]{1,2}[.、)）](?![0-9])|[一二三四五六七八九十][、.]|(?:另外|此外|还有|同时|以及)[,，、]?))"
  static let SL = "(?<![0-9./:])(1[0-2]|0?[1-9])/(3[01]|[12][0-9]|0?[1-9])(?![0-9/.%:])"
  static let NO = "(?![线楼院床桌店窗位厅馆室座栋层柜道站厂库码箱厢铺摊格屋闸仓字]|门(?!诊)|口(?!试)|房间|机(?!场)|车(?![检险])|台(?!风)|球(?!赛)|(?<=日)游)"
  static let DAY =
    SL + "|下个?月[0-9一二三四五六七八九十]{1,3}[日号]|[0-9]{1,2}月[0-9]{1,2}[日号]|(?<![0-9月])[0-9]{1,2}[日号]" + NO
    + "|(本|这|下)?(周|星期|礼拜)[一二三四五六日天]|今[天晚早]|明[天晚早]|后天|周末|月底|下班前"
  static func clauses(_ s: String) -> [String] {
    let c = s.components(separatedBy: CharacterSet(charactersIn: ",，"))
    guard c.filter({ m($0, DAY) != nil }).count > 1 else { return [s] }
    var o: [String] = []
    for x in c { if m(x, DAY) != nil || o.isEmpty { o.append(x) } else { o[o.count - 1] += "，" + x } }
    return o
  }
  static let EVENT =
    "开.{0,6}会|会议|例会|聚餐|集合|出发|演出|彩排|考试|面试|上课|复诊|体检|党课|培训|讲座|评审|答辩|值班|团建|直播|航班|起飞|检查|查.{0,4}表|报到|大寿|寿宴|生日|婚礼|结婚|喜酒|满月酒|订婚|葬礼|追悼|" + HUI
  static let HUI =
    "(?<=[一-龥])(?<![不学机社体理领误只都也就还才应该将能可肯准总怎哪谁我你他她它们咱您定然必许待等省教工协商公金后午上概计统师时候说讲想又再便的一二三四五六七八九十日天])(?<![天日一二三四五六今明昨后]晚)会(?![员计所长场址馆话意心儿客徽费标])(?=$|[^一-龥]|[先改要别记推延定时前后上请取照即还都也就需必和与及完结散开见呢吧啊哈])"
  static let WHO = "(?:[^，,。]{1,6}?(?:说|讲|交代|嘱咐|叮嘱)[了过]?[:：]?)?(?:(?:让|叫|帮|喊)(?:我们|咱们|我|咱))?"
  static let PAST = "上(个)?(周|星期|礼拜|月)|昨[天日晚]|前天|已经|已于|已(提交|交|缴|报|办|完成|处理|发送|寄出)|开过|交过|过了|结束了|完成了"
  static let MONTH =
    "(jan(?:uary)?|feb(?:ruary)?|mar(?:ch)?|apr(?:il)?|may|june?|july?|aug(?:ust)?|sep(?:t(?:ember)?)?|oct(?:ober)?|nov(?:ember)?|dec(?:ember)?)\\.?"
  static func mdEN(_ t: String) -> String {
    let f = { (mo: String, d: String, all: String) -> String in
      guard let n = Int(d), n >= 1, n <= 31 else { return all }
      return "\(MO.firstIndex(of: String(mo.lowercased().prefix(3)))! + 1)月\(n)日"
    }
    return swap(
      swap(t, "(?<![A-Za-z])" + MONTH + "\\s?([0-3]?[0-9])(?:st|nd|rd|th)?(?![0-9:A-Za-z])") { f($0[1], $0[2], $0[0]) },
      "(?<![0-9:./A-Za-z])([0-3]?[0-9])(?:st|nd|rd|th)?\\s?(?:of\\s)?" + MONTH + "(?![A-Za-z])"
    ) { f($0[2], $0[1], $0[0]) }
  }
  static let HEAD =
    "^(?:(?:" + DAY
    + "|下个?(?:周|星期|礼拜)|下个?月|(?:本|这个?)(?:周|星期|礼拜|月))\\s*的?)?\\s*(?:要[做干办交带买弄]的(?:事情?)?|(?:的)?(?:工作|会议|学习|值班)?安排|待办(?:事项)?|计划|清单|任务|[Tt]o ?[Dd]o(?:s| list)?)(?:如下)?\\s*[:：]?$"
  static func items(_ t0: String, _ now: Date) -> [Item] {
    var S: [String] = []
    let t = mdEN(t0)
    var num = m(t, "[①-⑳]|[（(][0-9一二三四五六七八九十]{1,2}[)）]|(?:^|\\s|[。；;，,：:])(?:[0-9]{1,2}[.、)）](?![0-9])|[一二三四五六七八九十][、.])") != nil
    var carry: String?
    var under = false
    var nw = false
    var nmo = false
    for line in t.components(separatedBy: "\n") {
      let h = line.trimmingCharacters(in: .whitespaces).replacingOccurrences(
        of: "^(?:[-*+•·]\\s*(?:\\[[ xX]?\\]\\s*)?|\\[[ xX]?\\]\\s*)", with: "", options: .regularExpression
      ).replacingOccurrences(of: "^[【\\[][^】\\]]{0,12}[】\\]]\\s*(?=.*(?:安排|待办|计划|清单|任务|[:：]$))", with: "", options: .regularExpression)
      let dh = m(h, DAY)?[0]
      let hw = m(h, "下个?(周|星期|礼拜)") != nil
      let hm = m(h, "下个?月(?![0-9一二三四五六七八九十])") != nil
      if m(h, HEAD) != nil || (dh != nil || hw || hm) && h.count < 30 && m(h, "[:：]$") != nil {
        carry = dh
        under = true
        num = true
        nw = hw
        nmo = hm
        if m(h, HEAD) != nil
          || h.replacingOccurrences(
            of: DAY + "|下个?(周|星期|礼拜)|下个?月|凌晨|早上|上午|中午|下午|傍晚|晚上|[0-9:：]+|[零一二两三四五六七八九十]+点[半整]?|如下|的|[,，\\s]", with: "",
            options: .regularExpression
          ).count < 2
        {
          continue
        }
      }
      for l in line.components(separatedBy: CharacterSet(charactersIn: "。！!;；")) {
        for p in l.replacingOccurrences(of: NUM, with: "\u{1}", options: .regularExpression).components(separatedBy: "\u{1}") {
          guard under else {
            S.append(p)
            continue
          }
          var q = p.replacingOccurrences(
            of: "^\\s*(?:[-*+•·]\\s*(?:\\[[ xX]?\\]\\s*)?|\\[[ xX]?\\]\\s*)", with: "", options: .regularExpression)
          if nw { q = q.replacingOccurrences(of: "(?<![上下本这个])(周|星期|礼拜)(?=[一二三四五六日天])", with: "下$1", options: .regularExpression) }
          if nmo {
            q = q.replacingOccurrences(of: "(?<![0-9月])([0-9]{1,2})[日号]" + NO + "(?![之以]?内)", with: "下个月$1号", options: .regularExpression)
          }
          S.append(carry != nil && m(q, DAY) == nil && !q.trimmingCharacters(in: .whitespaces).isEmpty ? carry! + " " + q : q)
        }
      }
    }
    S = S.map {
      $0.replacingOccurrences(of: "(本|这)周(之)?内", with: "周日前", options: .regularExpression).replacingOccurrences(
        of: "(本|这)月(之)?内",
        with: "\(Calendar.current.component(.month, from: now))月\(Calendar.current.range(of: .day, in: .month, for: now)!.count)日前",
        options: .regularExpression
      ).trimmingCharacters(in: CharacterSet(charactersIn: " \t,，、:："))
    }.filter { $0.count >= 2 }.flatMap(split).flatMap(clauses).map { $0.trimmingCharacters(in: CharacterSet(charactersIn: " ,，、")) }
    var o: [Item] = []
    for s in S {
      if let q = rule(s), q == "week" || q.hasPrefix("days:") || q.hasPrefix("month:") { continue }
      if m(s, PAST) != nil || idle(s) { continue }
      if let (d, c) = day(s, now, true) {
        if d > now, d.timeIntervalSince(now) < 200 * 86400, m(s, "今[天晚早]") == nil || Calendar.current.isDate(d, inSameDayAs: now),
          m(s, "(将|会)(在|于)|预计|自动") == nil,
          num || c && m(s, "[0-9:点]") != nil || lim(s)
            || m(
              s.replacingOccurrences(
                of: DAY + "|凌晨|早上|上午|中午|下午|傍晚|晚上|[0-9:：]+|[零一二两三四五六七八九十]+点[半整]?|记得|别忘了?|请|务必|需要|要|得|\\s", with: "",
                options: .regularExpression), "^" + WHO + "(?:去|把.{1,8})?(?:" + DO + ")") != nil
            || m(s, EVENT) != nil
        {
          o.append(Item(what: name(S, s), at: d, clock: c, lim: lim(s)))
        }
        continue
      }
      if m(s, "^(各位|大家|亲爱的|通知|关于|@)|[:：]$|收到请|谢谢|辛苦|知悉|准时|配合|理解|支持|注意安全|如有疑问") == nil, task(title([], s)) || m(s, "^(请|需|务必|记得|别忘)") != nil
      {
        o.append(Item(what: title([], s), at: nil, clock: false, lim: false))
      }
    }
    return o
  }
  static func name(_ S: [String], _ s: String) -> String {
    let a = title([], s)
    return a.count >= 2 && m(s, "^(会议|活动|开会|报到)?时间") == nil ? a : title(S, s)
  }
  static func ring(_ x: Item, _ now: Date, raw: Bool = false) -> Date {
    let C = Calendar.current
    let d = x.at!
    var r =
      x.lim
      ? (x.clock ? d - (d.timeIntervalSince(now) > 6 * 3600 ? 2 * 3600 : 1800) : C.date(bySettingHour: 9, minute: 0, second: 0, of: d)!)
      : x.clock ? d - 900 : C.date(bySettingHour: 9, minute: 0, second: 0, of: d)!
    if m(x.what, "到期|过期|失效|续费|扣款|还款") != nil {
      r = C.date(bySettingHour: 10, minute: 0, second: 0, of: C.date(byAdding: .day, value: -1, to: d)!)!
    }
    if raw { return r }
    if r <= now { r = min(now + 1800, d - 60) }
    return max(r, now + 60)
  }
  static func stamp(_ x: Item) -> String {
    guard let d = x.at else { return "" }
    let f = DateFormatter()
    f.locale = Locale(identifier: "zh_CN")
    f.dateFormat = x.clock ? "M月d日(EEEEE) H:mm" : "M月d日(EEEEE)"
    return "　" + f.string(from: d).replacingOccurrences(of: "(EEEEE)", with: "") + (x.lim ? "前" : "")
  }
  static func list(_ I: [Item], _ now: Date) -> Due {
    let f = I.filter { $0.at != nil }.min { ring($0, now) < ring($1, now) }!
    return Due(at: f.at!, ring: ring(f, now), what: I.map { "- [ ] " + $0.what + stamp($0) }.joined(separator: "\n"), clock: f.clock)
  }
  static func next(in t: String, _ now: Date) -> Item? {
    Paper.read(t).filter { $0.box && !$0.off }.compactMap { r -> Item? in
      guard let (d, c) = day(r.s, now, true), d > now else { return nil }
      let x = Item(what: r.s, at: d, clock: c, lim: lim(r.s))
      return ring(x, now, raw: true) > now ? x : nil
    }.min { ring($0, now) < ring($1, now) }
  }
  static func split(_ s: String) -> [String] {
    let c = s.components(separatedBy: CharacterSet(charactersIn: ",，"))
    let K = "[0-9]{1,2}:[0-9]{2}|[0-9零一二两三四五六七八九十]点"
    let D = "[0-9]{1,2}月[0-9]{1,2}[日号]|(?<![0-9月])[0-9]{1,2}[日号]" + NO + "|下?(周|星期|礼拜)[一二三四五六日天]|今天|明天|后天|今晚|明早|明晚|今早"
    guard c.filter({ m($0, K) != nil }).count > 1 else { return [s] }
    var last = ""
    return c.map { x in
      if let g = m(x, D) {
        last = g[0].replacingOccurrences(of: "[早晚]$", with: "天", options: .regularExpression)
        return x
      }
      return m(x, K) != nil ? last + x : x
    }
  }
  static func day(_ s: String, _ now: Date, _ lim: Bool) -> (Date, Bool)? {
    let C = Calendar.current
    let t = ends(s, now).replacingOccurrences(of: "[(（](周|星期)[一二三四五六日天][)）]", with: "", options: .regularExpression)
    let off = m(t, "下班(之|以)?前") != nil
    if m(t, "[0-9]{1,2}:[0-9]{2}|[0-9零一二两三四五六七八九十]点|(分钟|小时)(以|之)?后") != nil,
      let d = m(t, "[天周]后") == nil ? parse(t, now) : begin(t, nil, now)
    {
      return (d, true)
    }
    var b: Date?
    let z = C.startOfDay(for: now)
    if let g = m(t, "(?<![0-9月])([0-9]{1,2}|[一二两三四五六七八九十]{1,3})个?(工作)?([日天周])(之|以)?内"), let n = num(g[1]), n > 0 {
      var d = z
      var k = 0
      let work = !g[2].isEmpty
      while k < n * (g[3] == "周" ? 7 : 1) {
        d = C.date(byAdding: .day, value: 1, to: d)!
        if !work || !C.isDateInWeekend(d) { k += 1 }
      }
      b = d
    } else if let g = m(t, "(20[0-9]{2})[年./-]([0-9]{1,2})[月./-]([0-9]{1,2})") {
      var c = DateComponents()
      c.year = Int(g[1])
      c.month = Int(g[2])
      c.day = Int(g[3])
      guard let d = C.date(from: c), d >= z else { return nil }
      b = d
    } else if let g = m(t, "下个?月([0-9]{1,2}|[一二三四五六七八九十]{1,3})[日号]"), let n = num(g[1]), n > 0 {
      let s0 = C.date(byAdding: .month, value: 1, to: C.date(from: C.dateComponents([.year, .month], from: now))!)!
      guard n <= C.range(of: .day, in: .month, for: s0)!.count else { return nil }
      b = C.date(byAdding: .day, value: n - 1, to: s0)
    } else if let g = m(t, "([0-9]{1,2})月([0-9]{1,2})[日号]") ?? m(t, "(?<![0-9.])([0-9]{1,2})[./]([0-9]{1,2})(?=\\s*(之|以)?前)") ?? m(t, SL) {
      var c = C.dateComponents([.year], from: now)
      c.month = Int(g[1])
      c.day = Int(g[2])
      if let d = C.date(from: c) { b = d < z ? C.date(byAdding: .year, value: 1, to: d) : d }
    } else if let g = m(t, "(?<![0-9月])([0-9]{1,2})[日号]" + NO), let n = Int(g[1]), n > 0, n < 32 {
      var c = C.dateComponents([.year, .month], from: now)
      c.day = n
      if let d = C.date(from: c) { b = d < z ? C.date(byAdding: .month, value: 1, to: d) : d }
    } else if let g = m(t, "(?<!上|上个)(本|这|下)?(?:周|星期|礼拜)([一二三四五六日天])") {
      let q = ["一": 0, "二": 1, "三": 2, "四": 3, "五": 4, "六": 5, "日": 6, "天": 6][g[2]]!
      let w = (C.component(.weekday, from: now) + 5) % 7
      b = C.date(byAdding: .day, value: q - w + (g[1] == "下" ? 7 : q < w ? 7 : 0), to: z)
    } else if m(t, "后天") != nil {
      b = C.date(byAdding: .day, value: 2, to: z)
    } else if m(t, "明[天日早晚]") != nil {
      b = C.date(byAdding: .day, value: 1, to: z)
    } else if m(t, "今[天日晚]|当[天日]") != nil || off {
      b = z
    }
    guard let d = b, lim || off else { return nil }
    let h = off ? 18 : m(t, "上午|中午|午前") != nil ? 12 : m(t, "下午|今晚|晚上") != nil ? 18 : -1
    if h > 0 { return (C.date(bySettingHour: h, minute: 0, second: 0, of: d)!, true) }
    return (C.date(bySettingHour: 18, minute: 0, second: 0, of: d)!, C.isDate(d, inSameDayAs: now))
  }
  static func title(_ S: [String], _ s0: String) -> String {
    var s = s0
    let D =
      SL + "|(20[0-9]{2}年)?[0-9]{1,2}月[0-9]{1,2}[日号]|(下个?月)?[0-9]{1,2}[日号]" + NO + "|(本|这|下)?(周|星期)[一二三四五六日天]|今天|明天|后天|今晚|明早|明晚|当天|今日|明日"
    for r in [
      "@\\S+\\s*", "(大家|麻烦|辛苦|烦请|帮忙|记得|别忘了?|亲(?=[,，]))", "(?<![0-9.])[0-9]{1,2}[./][0-9]{1,2}\\s*(之|以)?前", "[【\\[][^】\\]]{0,16}[】\\]]",
      "^(各位|大家|亲爱的)[^,，:：]{0,10}[,，:：]\\s*", "[(（](周|星期)[一二三四五六日天][)）]",
      "(请|务必|需|烦请)?(各[^,，。请于在]{1,10})?(于|在|截止到?|截至)?\\s*(" + D
        + ")\\s*(凌晨|早上|上午|中午|下午|傍晚|晚上)?\\s*([0-9]{1,2}:[0-9]{2}|[0-9零一二两三四五六七八九十]{1,3}点(半|一刻|三刻|整|[0-9一二三四五十]{1,3}分?)?)?\\s*(下班)?(之|以)?(前|内)?",
      "(于|在)?(上午|下午|晚上)?([0-9]{1,2}:[0-9]{2}|[0-9零一二两三四五六七八九十]{1,3}点(半|整)?)(之|以)?前?", "下班(之|以)?前",
      "[,，]?\\s*(谢谢|感谢|收到请回复|逾期不予受理|请准时参加|请知悉|辛苦了?)$",
    ] { s = s.replacingOccurrences(of: r, with: " ", options: .regularExpression) }
    s = s.replacingOccurrences(of: "\\s+", with: " ", options: .regularExpression).trimmingCharacters(
      in: CharacterSet(charactersIn: " ,，、:：.。请将把-"))
    if m(s, "^(会议|活动|开会|报到)?时间$|^时间") != nil || s0.range(of: "^(会议|活动|开会|报到)?时间[:：]", options: .regularExpression) != nil {
      let spot = S.compactMap { m($0, "地点[:：]\\s*(.{2,20})")?[1] }.first
      let head = S.first {
        $0 != s0 && $0.range(of: "[:：]", options: .regularExpression) == nil && $0.count < 40 && !$0.hasPrefix("请")
          && m($0, "会|活动|培训|通知") != nil
      }
      let h1 = (head ?? "开会").replacingOccurrences(of: "@\\S+\\s*", with: "", options: .regularExpression).replacingOccurrences(
        of: "^关于(召开|举办|开展|组织)?|的?(通知|函)$", with: "", options: .regularExpression)
      s = (h1.isEmpty ? "开会" : h1) + (spot.map { "　" + $0 } ?? "")
    }
    if s.count < 4, let o = S.first(where: { $0 != s0 && $0.count > 4 && m($0, "^@\\S+$") == nil }) { s = title([], o) }
    if s.isEmpty { s = s0 }
    return s.count > 46 ? String(s.prefix(44)) + "…" : s
  }
}
