import AppKit
import Darwin
import Foundation

final class Nod {
  static let WAIT = 90.0, LIMIT = 120
  static var box = App.BOX
  static var sock: URL { box.appendingPathComponent("nod.sock") }
  static var hook: URL { box.appendingPathComponent("nod-hook.sh") }
  struct Ask {
    let id: Int
    let app: String
    let text: String
    let pid: Int32?
    var thing = ""
    var tty: String? = nil
  }
  var onAsk: ((Ask) -> Void)?, onGone: ((Int) -> Void)?
  private var fd: Int32 = -1, key = "", n = 0
  private let k = NSLock()
  private var told: [Int: String] = [:], live = Set<Int>(), freed = Set<Int>()
  func let_go(_ id: Int) -> Bool {
    k.lock()
    defer { k.unlock() }
    return freed.contains(id)
  }
  @discardableResult func start() -> Bool {
    if fd >= 0 { return true }
    try? FileManager.default.createDirectory(at: Nod.box, withIntermediateDirectories: true, attributes: [.posixPermissions: 0o700])
    chmod(Nod.box.path, 0o700)
    var b = [UInt8](repeating: 0, count: 32)
    arc4random_buf(&b, b.count)
    key = b.map { String(format: "%02x", $0) }.joined()
    let kp = Nod.box.appendingPathComponent("nod.key").path
    unlink(kp)
    let kf = open(kp, O_WRONLY | O_CREAT | O_EXCL, 0o600)
    guard kf >= 0 else { return false }
    let line = Array("X-Sill-Key: \(key)\n".utf8)
    _ = line.withUnsafeBytes { write(kf, $0.baseAddress, $0.count) }
    close(kf)
    let sp = Nod.sock.path
    unlink(sp)
    let s = socket(AF_UNIX, SOCK_STREAM, 0)
    guard s >= 0 else { return false }
    var a = sockaddr_un()
    a.sun_family = sa_family_t(AF_UNIX)
    let u = Array(sp.utf8)
    guard u.count < MemoryLayout.size(ofValue: a.sun_path) else {
      close(s)
      return false
    }
    withUnsafeMutableBytes(of: &a.sun_path) { p in
      p.copyBytes(from: u)
      p[u.count] = 0
    }
    let old = umask(0o177)
    let r = withUnsafePointer(to: &a) {
      $0.withMemoryRebound(to: sockaddr.self, capacity: 1) { bind(s, $0, socklen_t(MemoryLayout<sockaddr_un>.size)) }
    }
    umask(old)
    guard r == 0, listen(s, 8) == 0 else {
      close(s)
      return false
    }
    chmod(sp, 0o600)
    fd = s
    Thread.detachNewThread { [weak self] in
      while true {
        let c = accept(s, nil, nil)
        if c < 0 {
          if errno == EINTR { continue }
          return
        }
        Thread.detachNewThread { if let me = self { me.serve(c) } else { close(c) } }
      }
    }
    return true
  }
  func stop() {
    guard fd >= 0 else { return }
    close(fd)
    fd = -1
    unlink(Nod.sock.path)
    unlink(Nod.box.appendingPathComponent("nod.key").path)
    k.lock()
    for i in live { told[i] = "drop" }
    k.unlock()
  }
  var on: Bool { fd >= 0 }
  func answer(_ id: Int, _ a: String) {
    k.lock()
    if live.contains(id) { told[id] = a }
    k.unlock()
  }
  private func serve(_ c: Int32) {
    defer { close(c) }
    var uid = uid_t()
    var gid = gid_t()
    guard getpeereid(c, &uid, &gid) == 0, uid == getuid() else { return }
    var tv = timeval(tv_sec: 5, tv_usec: 0)
    var one: Int32 = 1
    setsockopt(c, SOL_SOCKET, SO_RCVTIMEO, &tv, socklen_t(MemoryLayout<timeval>.size))
    setsockopt(c, SOL_SOCKET, SO_NOSIGPIPE, &one, socklen_t(MemoryLayout<Int32>.size))
    var d = Data()
    var buf = [UInt8](repeating: 0, count: 65536)
    var head: String?
    var want = 0
    while head == nil || d.count < want {
      let r = read(c, &buf, buf.count)
      if r <= 0 { return }
      d.append(buf, count: r)
      if d.count > 1_100_000 { return Nod.reply(c, 413) }
      if head == nil, let e = d.range(of: Data("\r\n\r\n".utf8)) {
        let h = String(decoding: d[..<e.lowerBound], as: UTF8.self)
        head = h
        d = Data(d[e.upperBound...])
        want = Int(Nod.field(h, "content-length") ?? "") ?? -1
        if want < 0 || want > 1_000_000 { return Nod.reply(c, 411) }
      }
    }
    guard let h = head, let got = Nod.field(h, "x-sill-key"), Nod.same(got, key), !key.isEmpty else { return Nod.reply(c, 403) }
    let first = h.split(separator: "\r\n").first.map(String.init) ?? ""
    let path = first.split(separator: " ").dropFirst().first.map(String.init) ?? ""
    let q = URLComponents(string: "http://x" + path)?.queryItems ?? []
    let app = q.first { $0.name == "from" }?.value ?? ""
    let pid = q.first { $0.name == "pid" }?.value.flatMap { Int32($0) }
    guard ["claude", "codex", "kiro"].contains(app), let j = Mates.json(d) else { return Nod.reply(c, 400) }
    if ["AskUserQuestion", "ExitPlanMode"].contains(j["tool_name"] as? String ?? "") { return Nod.reply(c, 204) }
    k.lock()
    n += 1
    let id = n
    live.insert(id)
    k.unlock()
    var a = Ask(id: id, app: app, text: Nod.what(app, j), pid: pid)
    a.thing = Nod.thing(j)
    a.tty = pid.flatMap(Nod.tty)
    var hold = app == "claude"
    if !hold {
      Nod.reply(c, 204)
      shutdown(c, SHUT_RDWR)
    }
    DispatchQueue.main.async { [weak self] in self?.onAsk?(a) }
    let t0 = Date()
    let seen = Nod.probe(app, j)
    var got2: String?
    var p = pollfd(fd: c, events: Int16(POLLIN), revents: 0)
    while Date().timeIntervalSince(t0) < Nod.KEEP {
      k.lock()
      let t = told[id]
      k.unlock()
      if hold {
        if let t = t, t == "allow" || t == "deny" {
          Nod.reply(c, 200, Nod.out(app, t))
          got2 = t
          break
        }
        if t == "pass" || t == "drop" || Date().timeIntervalSince(t0) > Nod.WAIT {
          Nod.reply(c, 204)
          shutdown(c, SHUT_RDWR)
          hold = false
          k.lock()
          freed.insert(id)
          k.unlock()
          if t != "drop" {
            k.lock()
            told[id] = nil
            k.unlock()
          }
        } else {
          p.revents = 0
          if poll(&p, 1, 250) > 0 {
            var x: UInt8 = 0
            if recv(c, &x, 1, MSG_PEEK) <= 0 {
              got2 = "gone"
              break
            }
          }
        }
      } else {
        if t == "drop" { break }
        usleep(250_000)
      }
      if seen() {
        got2 = "gone"
        break
      }
      if let q = pid, kill(q, 0) != 0 {
        got2 = "gone"
        break
      }
    }
    if hold { Nod.reply(c, 204) }
    k.lock()
    told[id] = nil
    live.remove(id)
    freed.remove(id)
    k.unlock()
    DispatchQueue.main.async { [weak self] in self?.onGone?(id) }
    _ = got2
  }
  static let KEEP = 14400.0
  static func probe(_ app: String, _ j: [String: Any]) -> () -> Bool {
    let fm = FileManager.default
    let size = { (p: String) -> UInt64? in (try? fm.attributesOfItem(atPath: p))?[.size] as? UInt64 }
    if app == "kiro" {
      guard let sid = j["session_id"] as? String, !sid.contains("/"), sid.hasPrefix("sess_") else { return { false } }
      let root = home.appendingPathComponent(".kiro/sessions")
      let path = ((try? fm.contentsOfDirectory(atPath: root.path)) ?? []).map {
        root.appendingPathComponent($0).appendingPathComponent(sid).appendingPathComponent("messages.jsonl").path
      }.first { fm.fileExists(atPath: $0) }
      guard let f = path, var at = size(f) else { return { false } }
      var rest = Data()
      return {
        guard let h = FileHandle(forReadingAtPath: f) else { return false }
        defer { try? h.close() }
        guard let e = try? h.seekToEnd(), e > at else { return false }
        try? h.seek(toOffset: at)
        let d = (try? h.readToEnd()) ?? Data()
        at += UInt64(d.count)
        rest.append(d)
        while let i = rest.firstIndex(of: 10) {
          let l = rest[rest.startIndex..<i]
          rest = Data(rest[(i + 1)...])
          if let y = (Mates.json(Data(l))?["payload"] as? [String: Any])?["type"] as? String, y == "interaction_resolved" || y == "turn_end"
          {
            return true
          }
        }
        return false
      }
    }
    guard let tp = j["transcript_path"] as? String else { return { false } }
    let t0 = Date()
    var base: UInt64? = app == "codex" ? size(tp) : nil
    return {
      if base == nil {
        if Date().timeIntervalSince(t0) > 1 { base = size(tp) }
        return false
      }
      if let b = base, let n = size(tp), n > b { return true }
      return false
    }
  }
  static func field(_ h: String, _ n: String) -> String? {
    for l in h.split(separator: "\r\n").dropFirst() {
      let p = l.split(separator: ":", maxSplits: 1)
      if p.count == 2, p[0].trimmingCharacters(in: .whitespaces).lowercased() == n { return p[1].trimmingCharacters(in: .whitespaces) }
    }
    return nil
  }
  static func same(_ a: String, _ b: String) -> Bool {
    let x = Array(a.utf8)
    let y = Array(b.utf8)
    guard x.count == y.count else { return false }
    var r: UInt8 = 0
    for i in x.indices { r |= x[i] ^ y[i] }
    return r == 0
  }
  static func reply(_ c: Int32, _ code: Int, _ body: String = "") {
    let b = Array(body.utf8)
    let t =
      Array(
        "HTTP/1.1 \(code) \(code == 200 ? "OK" : "No")\r\nContent-Type: application/json\r\nContent-Length: \(b.count)\r\nConnection: close\r\n\r\n"
          .utf8) + b
    _ = t.withUnsafeBytes { write(c, $0.baseAddress, $0.count) }
  }
  static func out(_ app: String, _ a: String) -> String {
    let d: [String: Any] =
      a == "allow" ? ["behavior": "allow"] : ["behavior": "deny", "message": "The user declined this on the desktop (Sill)."]
    var h: [String: Any] = ["decision": d]
    if app != "kiro" { h["hookEventName"] = "PermissionRequest" }
    let o: [String: Any] = ["hookSpecificOutput": h]
    return String(data: (try? JSONSerialization.data(withJSONObject: o, options: [.sortedKeys])) ?? Data(), encoding: .utf8) ?? ""
  }
  static let NAMES = ["claude": "Claude Code", "codex": "Codex", "kiro": "Kiro"]
  static func what(_ app: String, _ j: [String: Any]) -> String {
    let t = j["tool_name"] as? String ?? ""
    let i = j["tool_input"] as? [String: Any] ?? [:]
    let pm = j["permission"] as? [String: Any] ?? [:]
    let lt = t.lowercased()
    func s(_ v: Any?) -> String? { (v as? String).flatMap { $0.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty ? nil : $0 } }
    let shell = ["bash", "shell", "exec", "command", "terminal", "powershell"].contains(where: lt.contains)
    let cmd = s(i["command"]) ?? s(i["cmd"]) ?? s(pm["command"])
    let path =
      s(i["file_path"]) ?? s(i["notebook_path"]) ?? s(i["path"]) ?? (i["paths"] as? [String])?.first ?? (pm["paths"] as? [String])?.first
    let url = s(i["url"]) ?? s(pm["resource"])
    var v: String
    var x: String
    if let c = cmd, shell || path == nil {
      v = "想运行"
      x = c
    } else if let p = path {
      let r =
        ["read", "glob", "grep", "ls", "list", "search", "view"].contains(where: lt.contains)
        || (pm["capability"] as? String ?? "").contains("read")
      v = r ? "想读文件" : "想改文件"
      let h = home.path
      x = p.hasPrefix(h + "/") ? "~" + p.dropFirst(h.count) : p
    } else if let u = url {
      v = "想上网"
      x = u
    } else {
      v = "想用"
      x = t
      if let m = s(i["query"]) ?? s(i["pattern"]) ?? s(i["description"]) ?? s(i["prompt"]) { x += " " + m }
    }
    x = x.split(whereSeparator: { $0.isWhitespace }).joined(separator: " ")
    if x.count > 1200 { x = String(x.prefix(800)) + "…" + String(x.suffix(300)) }
    return (NAMES[app] ?? app) + App.T(v) + "\n" + x
  }
  static var home = FileManager.default.homeDirectoryForCurrentUser
  static func thing(_ j: [String: Any]) -> String {
    let i = j["tool_input"] as? [String: Any] ?? [:]
    let pm = j["permission"] as? [String: Any] ?? [:]
    func s(_ v: Any?) -> String? { (v as? String).flatMap { $0.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty ? nil : $0 } }
    return s(i["command"]) ?? s(i["cmd"]) ?? s(pm["command"]) ?? s(i["file_path"]) ?? s(i["path"]) ?? (i["paths"] as? [String])?.first ?? s(
      i["url"]) ?? s(pm["resource"]) ?? ""
  }
  static func tty(_ pid: Int32) -> String? {
    var p = pid
    for _ in 0..<8 {
      var i = kinfo_proc()
      var n = MemoryLayout<kinfo_proc>.stride
      var m: [Int32] = [CTL_KERN, KERN_PROC, KERN_PROC_PID, p]
      guard sysctl(&m, 4, &i, &n, nil, 0) == 0, n > 0 else { return nil }
      let d = i.kp_eproc.e_tdev
      if d != -1, let c = devname(d, S_IFCHR) {
        let t = String(cString: c)
        if t.hasPrefix("tty") { return "/dev/" + t }
      }
      guard i.kp_eproc.e_ppid > 1 else { return nil }
      p = i.kp_eproc.e_ppid
    }
    return nil
  }
  struct Edit {
    let url: URL
    let old: String?
    let new: String?
    let who: String
  }
  static let MARK = "nod-hook.sh"
  static func entry(_ app: String) -> String {
    let c = "\"" + hook.path + "\" " + app
    let q = String(data: try! JSONSerialization.data(withJSONObject: [c], options: [.withoutEscapingSlashes]), encoding: .utf8)!.dropFirst()
      .dropLast()
    return "{\"matcher\": \"\", \"hooks\": [{\"type\": \"command\", \"command\": \(q), \"timeout\": \(LIMIT)}]}"
  }
  static let SCRIPT = """
    #!/bin/sh
    # Sill: hand this permission request to the desktop pet. Claude Code: wait for ○ / ✕. Kiro, Codex: just ring the bell and let go at once, so their own prompt shows right away. If Sill is not running, nobody answers in time, or anything goes wrong, print nothing so the agent asks the usual way.
    D="$(cd "$(dirname "$0")" && pwd)"; S="$D/nod.sock"; K="$D/nod.key"
    if [ ! -S "$S" ] || [ ! -r "$K" ]; then cat >/dev/null; exit 0; fi
    T=3; [ "$1" = claude ] && T=100 # Kiro、Codex 只摇铃：递过去就撒手，那家当场弹自己的框
    /usr/bin/curl -sf --max-time $T --unix-socket "$S" -H "@$K" -H "Content-Type: application/json" --data-binary @- "http://sill/nod?from=$1&pid=$PPID" 2>/dev/null
    exit 0
    """
  static func plan(_ on: Bool) -> [Edit] {
    let fm = FileManager.default
    var E: [Edit] = []
    func read(_ u: URL) -> String? { try? String(contentsOf: u, encoding: .utf8) }
    for (app, dir, file) in [("claude", ".claude", "settings.json"), ("codex", ".codex", "hooks.json")] {
      let d = home.appendingPathComponent(dir)
      guard fm.fileExists(atPath: d.path) else { continue }
      let u = d.appendingPathComponent(file)
      let o = read(u)
      if on {
        if let o = o, o.contains(MARK) { continue }
        if let t = add(o ?? "{}\n", entry(app)) { E.append(Edit(url: u, old: o, new: t, who: NAMES[app]!)) }
      } else if let o = o, o.contains(MARK), let t = drop(o), t != o {
        E.append(Edit(url: u, old: o, new: t, who: NAMES[app]!))
      }
    }
    if fm.fileExists(atPath: home.appendingPathComponent(".kiro").path) {
      let u = home.appendingPathComponent(".kiro/hooks/sill-nod.json")
      let o = read(u)
      let c = String(
        data: try! JSONSerialization.data(withJSONObject: ["\"" + hook.path + "\" kiro"], options: [.withoutEscapingSlashes]),
        encoding: .utf8)!.dropFirst().dropLast()
      let t =
        "{\n  \"version\": \"v1\",\n  \"hooks\": [\n    {\n      \"name\": \"Sill nod\",\n      \"description\": \"Ask on the desktop pet before Kiro's own prompt (added by Sill; turn it off from Sill's menu)\",\n      \"trigger\": \"PermissionRequest\",\n      \"action\": { \"type\": \"command\", \"command\": \(c) },\n      \"timeout\": \(LIMIT)\n    }\n  ]\n}\n"
      if on, o != t {
        E.append(Edit(url: u, old: o, new: t, who: "Kiro"))
      } else if !on, o?.contains(MARK) == true {
        E.append(Edit(url: u, old: o, new: nil, who: "Kiro"))
      }
    }
    if on, read(hook) != SCRIPT {
      E.append(Edit(url: hook, old: read(hook), new: SCRIPT, who: "Sill"))
    } else if !on, fm.fileExists(atPath: hook.path) {
      E.append(Edit(url: hook, old: read(hook), new: nil, who: "Sill"))
    }
    return E
  }
  static func diff(_ E: [Edit]) -> String {
    E.map { e in
      let a = (e.old ?? "").components(separatedBy: "\n")
      let b = (e.new ?? "").components(separatedBy: "\n")
      var i = 0
      var j = 0
      while i < a.count, i < b.count, a[i] == b[i] { i += 1 }
      while j < a.count - i, j < b.count - i, a[a.count - 1 - j] == b[b.count - 1 - j] { j += 1 }
      let p = e.url.path.hasPrefix(home.path) ? "~" + e.url.path.dropFirst(home.path.count) : e.url.path
      let head = e.old == nil ? App.T("（新文件）") : e.new == nil ? App.T("（删掉）") : "@@ \(i + 1)"
      var L = ["── \(e.who)  \(p)  \(head)"]
      for x in a[max(0, i - 2)..<i] { L.append("  " + x) }
      for x in a[i..<(a.count - j)] where e.old != nil { L.append("- " + x) }
      for x in b[i..<(b.count - j)] where e.new != nil { L.append("+ " + x) }
      for x in a[(a.count - j)..<min(a.count, a.count - j + 2)] { L.append("  " + x) }
      return L.joined(separator: "\n")
    }.joined(separator: "\n\n")
  }
  static func apply(_ E: [Edit], keep: Bool = true) -> String? {
    let fm = FileManager.default
    let f = DateFormatter()
    f.dateFormat = "yyyyMMdd-HHmmss"
    let tag = f.string(from: Date())
    for e in E {
      do {
        if keep, e.old != nil, e.who != "Sill" {
          var b = e.url.path + ".sill-bak-" + tag
          var n = 2
          while fm.fileExists(atPath: b) {
            b = e.url.path + ".sill-bak-" + tag + "-\(n)"
            n += 1
          }
          try fm.copyItem(atPath: e.url.path, toPath: b)
        }
        if let t = e.new {
          let d = e.url.deletingLastPathComponent()
          try fm.createDirectory(at: d, withIntermediateDirectories: true)
          if e.who == "Sill" { chmod(d.path, 0o700) }
          try t.write(to: e.url, atomically: true, encoding: .utf8)
          if e.who == "Sill" { chmod(e.url.path, 0o700) }
        } else {
          try fm.removeItem(at: e.url)
        }
      } catch { return e.url.path + "：" + error.localizedDescription }
    }
    return nil
  }
  private static func ws(_ u: [UInt8], _ i: inout Int) { while i < u.count, [9, 10, 13, 32].contains(u[i]) { i += 1 } }
  private static func skip(_ u: [UInt8], _ i: inout Int) -> Bool {
    ws(u, &i)
    guard i < u.count else { return false }
    if u[i] == 34 {
      i += 1
      while i < u.count {
        if u[i] == 92 {
          i += 2
          continue
        }
        if u[i] == 34 {
          i += 1
          return true
        }
        i += 1
      }
      return false
    }
    if u[i] == 123 || u[i] == 91 {
      var d = 0
      while i < u.count {
        let c = u[i]
        if c == 34 {
          guard skip(u, &i) else { return false }
          continue
        }
        if c == 123 || c == 91 {
          d += 1
        } else if c == 125 || c == 93 {
          d -= 1
          if d == 0 {
            i += 1
            return true
          }
        }
        i += 1
      }
      return false
    }
    while i < u.count, ![44, 125, 93, 9, 10, 13, 32].contains(u[i]) { i += 1 }
    return true
  }
  private static func member(_ u: [UInt8], _ o: Int, _ key: String) -> (Int, Int, Int)? {
    var i = o + 1
    while true {
      ws(u, &i)
      guard i < u.count, u[i] == 34 else { return nil }
      let ks = i
      guard skip(u, &i) else { return nil }
      let name = String(decoding: u[(ks + 1)..<(i - 1)], as: UTF8.self)
      ws(u, &i)
      guard i < u.count, u[i] == 58 else { return nil }
      i += 1
      ws(u, &i)
      let vs = i
      guard skip(u, &i) else { return nil }
      if name == key { return (vs, i, ks) }
      ws(u, &i)
      guard i < u.count, u[i] == 44 else { return nil }
      i += 1
    }
  }
  private static func items(_ u: [UInt8], _ a: Int) -> [(Int, Int)] {
    var i = a + 1
    var L: [(Int, Int)] = []
    ws(u, &i)
    if i < u.count, u[i] == 93 { return [] }
    while true {
      ws(u, &i)
      let s = i
      guard skip(u, &i) else { return L }
      L.append((s, i))
      ws(u, &i)
      guard i < u.count, u[i] == 44 else { return L }
      i += 1
    }
  }
  private static func indent(_ u: [UInt8], _ at: Int) -> String {
    var s = at
    while s > 0, u[s - 1] != 10 { s -= 1 }
    var e = s
    while e < u.count, u[e] == 32 || u[e] == 9 { e += 1 }
    return String(decoding: u[s..<e], as: UTF8.self)
  }
  private static func empty(_ u: [UInt8], _ at: Int) -> Bool {
    var i = at + 1
    ws(u, &i)
    return i < u.count && (u[i] == 125 || u[i] == 93)
  }
  static func add(_ t: String, _ e: String) -> String? {
    var u = Array(t.utf8)
    var r = 0
    ws(u, &r)
    guard r < u.count, u[r] == 123 else { return nil }
    func put(_ o: Int, _ item: (String?) -> String) {
      var i = o + 1
      ws(u, &i)
      let gap = String(decoding: u[(o + 1)..<i], as: UTF8.self)
      if i < u.count, u[i] == 125 || u[i] == 93 {
        let p = indent(u, o)
        u.replaceSubrange((o + 1)..<i, with: Array(("\n" + p + "  " + item(p + "  ") + "\n" + p).utf8))
      } else {
        let ind = gap.contains("\n") ? String(gap[gap.index(after: gap.lastIndex(of: "\n")!)...]) : nil
        u.insert(contentsOf: Array((item(ind) + "," + gap).utf8), at: i)
      }
    }
    func pr(_ d: String?) -> String { d.map { "\"PermissionRequest\": [\n\($0)  \(e)\n\($0)]" } ?? "\"PermissionRequest\": [\(e)]" }
    if let (hs, _, _) = member(u, r, "hooks") {
      guard u[hs] == 123 else { return nil }
      if let (ps, _, _) = member(u, hs, "PermissionRequest") {
        guard u[ps] == 91 else { return nil }
        put(ps) { _ in e }
      } else {
        put(hs, pr)
      }
    } else {
      put(r) { d in d.map { "\"hooks\": {\n\($0)  " + pr($0 + "  ") + "\n\($0)}" } ?? "\"hooks\": {" + pr(nil) + "}" }
    }
    let s = String(decoding: u, as: UTF8.self)
    guard let j = Mates.json(Data(s.utf8)), (((j["hooks"] as? [String: Any])?["PermissionRequest"] as? [Any])?.count ?? 0) > 0 else {
      return nil
    }
    return s
  }
  private static func cut(_ u: inout [UInt8], _ o: Int, _ ks: Int, _ ve: Int) {
    var i = ve
    ws(u, &i)
    if i < u.count, u[i] == 44 {
      var b = i + 1
      ws(u, &b)
      u.removeSubrange(ks..<b)
      return
    }
    var k = ks
    while k > o + 1, [9, 10, 13, 32].contains(u[k - 1]) { k -= 1 }
    if u[k - 1] == 44 {
      u.removeSubrange((k - 1)..<ve)
      return
    }
    u.removeSubrange((o + 1)..<i)
  }
  static func drop(_ t: String) -> String? {
    var u = Array(t.utf8)
    var r = 0
    ws(u, &r)
    guard r < u.count, u[r] == 123, let (hs, _, hk) = member(u, r, "hooks"), u[hs] == 123,
      let (ps, pe, pk) = member(u, hs, "PermissionRequest"), u[ps] == 91
    else { return t }
    let L = items(u, ps)
    let mine = L.filter { String(decoding: u[$0.0..<$0.1], as: UTF8.self).contains(MARK) }
    if mine.isEmpty { return t }
    if mine.count == L.count {
      cut(&u, hs, pk, pe)
      if empty(u, hs), let (_, he, _) = member(u, r, "hooks") { cut(&u, r, hk, he) }
    } else {
      for (s, e) in mine.reversed() { cut(&u, ps, s, e) }
    }
    let s = String(decoding: u, as: UTF8.self)
    guard Mates.json(Data(s.utf8)) != nil, !s.contains(MARK) else { return nil }
    return s
  }
}
extension Nod {
  static func keys(_ app: String, _ yes: Bool) -> ([String], [CGKeyCode])? {
    switch app {
    case "kiro": return yes ? (["Enter"], [36]) : (["Down", "Enter"], [125, 36])
    case "codex": return yes ? (["y"], [16]) : (["Escape"], [53])
    default: return nil
    }
  }
  static func squash(_ s: String) -> String {
    String(s.unicodeScalars.filter { !CharacterSet.whitespacesAndNewlines.contains($0) }.map(Character.init))
  }
  static func box(_ app: String, _ screen: String, _ thing: String) -> Bool {
    let z = squash(screen)
    let t = squash(thing)
    guard !t.isEmpty else { return false }
    let mark =
      app == "kiro"
      ? ["requiresapproval", "❯Allowonce", "Denyonce", "esctoclose"]
      : ["Wouldyouliketo", "Yes,proceed(y)", "Pressentertoconfirmoresctocancel"]
    return mark.allSatisfy(z.contains) && z.contains(String(t.prefix(28)))
  }
  static func sh(_ exe: String, _ args: [String], _ wait: Double = 6) -> String? {
    let p = Process()
    let o = Pipe()
    p.executableURL = URL(fileURLWithPath: exe)
    p.arguments = args
    p.standardOutput = o
    p.standardError = FileHandle.nullDevice
    do { try p.run() } catch { return nil }
    let h = o.fileHandleForReading
    DispatchQueue.global().asyncAfter(deadline: .now() + wait) { if p.isRunning { p.terminate() } }
    let d = h.readDataToEndOfFile()
    p.waitUntilExit()
    return p.terminationStatus == 0 ? String(decoding: d, as: UTF8.self) : nil
  }
  static let TMUX = ["/opt/homebrew/bin/tmux", "/usr/local/bin/tmux", "/usr/bin/tmux"].first {
    FileManager.default.isExecutableFile(atPath: $0)
  }
  static let LOOK: [String: String] = [
    "com.apple.Terminal": """
    on run argv
      set target to item 1 of argv
      set act to item 2 of argv
      tell application "Terminal"
        repeat with i from 1 to count of windows
          try
            repeat with j from 1 to count of tabs of window i
              if tty of tab j of window i is target then
                if act is "go" then
                  set selected of tab j of window i to true
                  set index of window i to 1
                  activate
                  return "hit" & linefeed & (contents of tab j of window 1)
                end if
                if act is "front" and not (selected of tab j of window i and i is 1) then return "away"
                return "hit" & linefeed & (contents of tab j of window i)
              end if
            end repeat
          end try
        end repeat
      end tell
      return "none"
    end run
    """,
    "com.googlecode.iterm2": """
    on run argv
      set target to item 1 of argv
      set act to item 2 of argv
      tell application "iTerm2"
        repeat with i from 1 to count of windows
          try
            repeat with j from 1 to count of tabs of window i
              repeat with k from 1 to count of sessions of tab j of window i
                if tty of session k of tab j of window i is target then
                  set s to session k of tab j of window i
                  if act is "go" then
                    select window i
                    select tab j of window i
                    select s
                    activate
                  end if
                  if act is "front" and not (id of s is id of current session of current window) then return "away"
                  return "hit" & linefeed & (contents of session k of tab j of window i)
                end if
              end repeat
            end repeat
          end try
        end repeat
      end tell
      return "none"
    end run
    """,
  ]
  static func host(_ pid: Int32?) -> NSRunningApplication? {
    guard var p = pid else { return nil }
    let A = NSWorkspace.shared.runningApplications.filter { $0.activationPolicy == .regular }
    for _ in 0..<14 {
      if let x = A.first(where: { $0.processIdentifier == p }) { return x }
      var i = kinfo_proc()
      var n = MemoryLayout<kinfo_proc>.stride
      var m: [Int32] = [CTL_KERN, KERN_PROC, KERN_PROC_PID, p]
      guard sysctl(&m, 4, &i, &n, nil, 0) == 0, i.kp_eproc.e_ppid > 1 else { return nil }
      p = i.kp_eproc.e_ppid
    }
    return nil
  }
  static func press(_ a: Ask, _ yes: Bool) -> String? {
    guard let (tk, vk) = keys(a.app, yes) else { return "这家不按键" }
    guard let tty = a.tty else { return "找不着终端" }
    if let tm = TMUX, let L = sh(tm, ["list-panes", "-a", "-F", "#{pane_tty} #{pane_id}"], 3),
      let pane = L.split(separator: "\n").first(where: { $0.hasPrefix(tty + " ") })?.split(separator: " ").last.map(String.init)
    {
      guard let scr = sh(tm, ["capture-pane", "-p", "-t", pane], 3) else { return "tmux 读不了屏" }
      guard box(a.app, scr, a.thing) else { return "框对不上" }
      for k in tk {
        guard sh(tm, ["send-keys", "-t", pane, k], 3) != nil else { return "tmux 按不下去" }
        usleep(50_000)
      }
      return nil
    }
    guard AXIsProcessTrusted() else { return "没有辅助功能权限" }
    guard let app = host(a.pid), let id = app.bundleIdentifier, let script = LOOK[id] else { return "这个终端认不了标签" }
    let look = { (act: String) -> String? in sh("/usr/bin/osascript", ["-e", script, tty, act], 8) }
    guard let r = look("look"), r.hasPrefix("hit\n") else { return "终端里没找着那个标签" }
    guard box(a.app, String(r.dropFirst(4)), a.thing) else { return "框对不上" }
    guard look("go")?.hasPrefix("hit") == true else { return "选不中那个标签" }
    DispatchQueue.main.sync { _ = app.activate() }
    let end = Date().addingTimeInterval(2)
    let MOD: CGEventFlags = [.maskCommand, .maskShift, .maskControl, .maskAlternate]
    while Date() < end,
      !(NSWorkspace.shared.frontmostApplication?.processIdentifier == app.processIdentifier
        && CGEventSource.flagsState(.hidSystemState).intersection(MOD).isEmpty)
    { usleep(60_000) }
    guard NSWorkspace.shared.frontmostApplication?.processIdentifier == app.processIdentifier else { return "终端没到最前头" }
    guard CGEventSource.flagsState(.hidSystemState).intersection(MOD).isEmpty else { return "按着修饰键" }
    guard let f = look("front"), f.hasPrefix("hit\n"), box(a.app, String(f.dropFirst(4)), a.thing) else { return "最前头那个不是它了" }
    let src = CGEventSource(stateID: .privateState)
    for k in vk {
      for d in [true, false] {
        let e = CGEvent(keyboardEventSource: src, virtualKey: k, keyDown: d)
        e?.flags = []
        e?.postToPid(app.processIdentifier)
      }
      usleep(50_000)
    }
    return nil
  }
}
