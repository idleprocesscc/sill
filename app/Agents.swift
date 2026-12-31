import Foundation
import SQLite3

final class Mates {
  struct One {
    var id: String, app: String, name: String, dir: String, on = false, bad = false, wait = false, pid: Int32? = nil, kind = "run",
      since = Date.distantPast, seen = Date.distantPast, bg = false
  }
  static var H = FileManager.default.homeDirectoryForCurrentUser
  static let STALE = 600.0, KEEP = 6 * 3600.0, LIVE = 1800.0
  static let HOMES: [(String, String, Int, String)] = [
    (".codex/sessions", "Codex", 4, ""), (".claude/projects", "Claude Code", 2, ""), (".kiro/sessions", "Kiro", 3, "messages.jsonl"),
    (".kiro/crew/crew-log/sessions", "KiroCrew", 2, "log.jsonl"), (".pi/agent/sessions", "pi", 2, ""),
    (".copilot/session-state", "Copilot", 2, "events.jsonl"),
  ]
  static let APPS = HOMES.map { $0.1 } + ["opencode"]
  private final class Book {
    let u: URL, app: String
    var at: UInt64 = 0, rest = Data(), one: One, warm = false, calls = Set<String>()
    init(_ u: URL, _ app: String) {
      self.u = u
      self.app = app
      let n =
        app.hasPrefix("Kiro") || app == "Copilot"
        ? u.deletingLastPathComponent().lastPathComponent : u.deletingPathExtension().lastPathComponent
      one = One(id: app == "Codex" ? String(n.suffix(36)) : n, app: app, name: "", dir: "")
    }
  }
  private var B: [String: Book] = [:], names: [String: String] = [:], namesAt = Date.distantPast, sweep = Date.distantPast
  private let q = DispatchQueue(label: "mates", qos: .utility), k = NSLock()
  private var busy = false, L: [One] = []
  var onDone: ((One, Double) -> Void)?
  var list: [One] {
    k.lock()
    defer { k.unlock() }
    return L
  }
  func tick() {
    if busy { return }
    busy = true
    q.async { [weak self] in
      guard let s = self else { return }
      s.look()
      DispatchQueue.main.async { s.busy = false }
    }
  }
  func look() {
    let now = Date()
    let fm = FileManager.default
    if now.timeIntervalSince(sweep) > 10 {
      sweep = now
      for (dir, app, deep, file) in Mates.HOMES {
        let root = Mates.H.appendingPathComponent(dir)
        guard let e = fm.enumerator(at: root, includingPropertiesForKeys: [.contentModificationDateKey], options: [.skipsHiddenFiles])
        else { continue }
        for case let u as URL in e {
          if e.level > deep {
            e.skipDescendants()
            continue
          }
          guard u.pathExtension == "jsonl", file.isEmpty || u.lastPathComponent == file, B[u.path] == nil, let m = Mates.when(u),
            now.timeIntervalSince(m) < Mates.KEEP
          else { continue }
          B[u.path] = Book(u, app)
        }
      }
      if let u = Optional(Mates.H.appendingPathComponent(".codex/session_index.jsonl")), let m = Mates.when(u), m > namesAt,
        let t = try? String(contentsOf: u, encoding: .utf8)
      {
        namesAt = m
        for l in t.split(separator: "\n") {
          if let d = Mates.json(Data(l.utf8)), let i = d["id"] as? String, let n = d["thread_name"] as? String { names[i] = n }
        }
      }
    }
    var out: [One] = []
    for (p, b) in B {
      guard let m = Mates.when(b.u) else {
        B[p] = nil
        continue
      }
      if now.timeIntervalSince(m) > Mates.KEEP {
        B[p] = nil
        continue
      }
      if m > b.one.seen {
        read(b)
        b.one.seen = m
        if b.app == "Kiro", let d = try? Data(contentsOf: b.u.deletingLastPathComponent().appendingPathComponent("session.json")),
          let j = Mates.json(d)
        {
          b.one.name = j["title"] as? String ?? ""
          b.one.dir = (j["workspacePaths"] as? [String])?.first ?? b.one.dir
          b.one.bg = ((j["_meta"] as? [String: Any])?["kiro"] as? [String: Any])?["nonInteractive"] as? Bool == true
        }
      }
      if b.one.on, !b.one.wait, b.calls.isEmpty, now.timeIntervalSince(m) > Mates.STALE {
        b.one.on = false
        b.one.wait = false
      }
      if b.app == "pi", b.one.on, b.one.bad, now.timeIntervalSince(m) > 90 { stop(b, m, true) }
      b.warm = true
      if let n = names[b.one.id] { b.one.name = n }
      if !b.one.dir.isEmpty || !b.one.name.isEmpty { out.append(b.one) }
    }
    cards(&out)
    ocode(now)
    out += O.values.filter { now.timeIntervalSince($0.seen) < Mates.KEEP }
    out.sort { ($0.on ? 1 : 0, $0.since) > ($1.on ? 1 : 0, $1.since) }
    k.lock()
    L = out
    k.unlock()
  }
  private func read(_ b: Book) {
    guard let h = try? FileHandle(forReadingFrom: b.u) else { return }
    defer { try? h.close() }
    let end = (try? h.seekToEnd()) ?? 0
    if b.at == 0 {
      try? h.seek(toOffset: 0)
      if let d = try? h.read(upToCount: 65_536) {
        for l in d.split(separator: 10).prefix(6) { if let j = Mates.json(Data(l)) { head(b, j) } }
        if b.one.dir.isEmpty, let s = String(data: d, encoding: .utf8) ?? String(data: d.prefix(4096), encoding: .ascii),
          let r = s.range(of: "\"cwd\":\"")
        {
          b.one.dir = String(s[r.upperBound...].prefix { $0 != "\"" })
        }
      }
      b.at = end > 524_288 ? end - 524_288 : 0
    }
    if end < b.at {
      b.at = 0
      b.rest = Data()
    }
    guard end > b.at else { return }
    try? h.seek(toOffset: b.at)
    guard let d = try? h.readToEnd() else { return }
    b.at += UInt64(d.count)
    b.rest.append(d)
    while let i = b.rest.firstIndex(of: 10) {
      let l = b.rest[b.rest.startIndex..<i]
      b.rest = b.rest[(i + 1)...]
      if l.count < 4_000_000, let j = Mates.json(Data(l)) {
        switch b.app {
        case "Codex": codex(b, j)
        case "Kiro": kiro(b, j)
        case "KiroCrew": crew(b, j)
        case "pi": pi(b, j)
        case "Copilot": copilot(b, j)
        default: claude(b, j)
        }
      }
    }
    b.rest = Data(b.rest)
  }
  private func head(_ b: Book, _ j: [String: Any]) {
    let c = (j["payload"] as? [String: Any])?["cwd"] as? String ?? j["cwd"] as? String
    if let c = c { b.one.dir = c }
    if b.app == "Codex", j["type"] as? String == "session_meta", let s = (j["payload"] as? [String: Any])?["source"] {
      b.one.bg = s as? String == "exec" || (s as? [String: Any])?["subagent"] != nil
    }
  }
  private func start(_ b: Book, _ t: Date) {
    b.one.wait = false
    if !b.one.on {
      b.one.on = true
      b.one.since = t
      b.one.kind = "run"
    }
  }
  private func stop(_ b: Book, _ t: Date, _ good: Bool) {
    b.one.wait = false
    guard b.one.on else { return }
    b.one.on = false
    let o = b.one
    let s = t.timeIntervalSince(o.since)
    if good, b.warm { DispatchQueue.main.async { [weak self] in self?.onDone?(o, s) } }
  }
  private func codex(_ b: Book, _ j: [String: Any]) {
    guard let p = j["payload"] as? [String: Any], let y = p["type"] as? String else { return }
    let t = Mates.time(j)
    switch y {
    case "task_started":
      b.one.on = false
      b.calls = []
      start(b, t)
    case "task_complete":
      b.calls = []
      b.one.bad = p["last_agent_message"] is NSNull
      stop(b, t, true)
    case "turn_aborted":
      b.calls = []
      stop(b, t, false)
    case "custom_tool_call_output", "function_call_output", "local_shell_call_output":
      if let i = p["call_id"] as? String { b.calls.remove(i) }
    case "custom_tool_call", "function_call", "local_shell_call":
      if let i = p["call_id"] as? String { b.calls.insert(i) }
      if b.one.on { b.one.kind = Mates.kind(p["name"] as? String ?? "", (p["input"] as? String) ?? (p["arguments"] as? String) ?? "") }
    default: break
    }
  }
  private func kiro(_ b: Book, _ j: [String: Any]) {
    guard let p = j["payload"] as? [String: Any], let y = p["type"] as? String else { return }
    let t = Mates.time(j)
    switch y {
    case "turn_start":
      b.one.on = false
      b.one.bad = false
      start(b, t)
    case "turn_end":
      let r = p["stopReason"] as? String ?? "end_turn"
      b.one.bad = r == "error"
      stop(b, t, !r.contains("cancel") && !r.contains("abort"))
    case "tool_call":
      if b.one.on { b.one.kind = Mates.kind(p["toolName"] as? String ?? "", (p["args"] as? [String: Any])?["command"] as? String ?? "") }
    case "pending_interaction": if b.one.on { b.one.wait = true }
    case "interaction_resolved": b.one.wait = false
    default: break
    }
  }
  private func crew(_ b: Book, _ j: [String: Any]) {
    guard let y = j["type"] as? String else { return }
    let p = j["data"] as? [String: Any] ?? [:]
    let n = (j["time"] as? Double) ?? 0
    let t = n > 0 ? Date(timeIntervalSince1970: n > 1e11 ? n / 1000 : n) : Date()
    switch y {
    case "session/opened":
      b.one.name = p["agent"] as? String ?? b.one.name
      b.one.dir = p["cwd"] as? String ?? b.one.dir
    case "turn/started":
      if (p["depth"] as? Int ?? 0) == 0 {
        b.one.on = false
        b.one.bad = false
        start(b, t)
      }
    case "turn/completed":
      if (p["depth"] as? Int ?? 0) == 0 {
        let r = p["stop_reason"] as? String ?? "end_turn"
        b.one.bad = r == "error"
        stop(b, t, !r.contains("cancel"))
      }
    case "tool/called":
      if b.one.on {
        b.one.kind =
          ["read": "read", "edit": "write", "delete": "write", "move": "write", "search": "find", "fetch": "find"][
            p["kind"] as? String ?? ""] ?? Mates.kind(p["name"] as? String ?? "", "")
      }
    default: break
    }
  }
  private func pi(_ b: Book, _ j: [String: Any]) {
    let t = Mates.time(j)
    if j["type"] as? String == "session_info", let n = j["name"] as? String { b.one.name = n }
    guard j["type"] as? String == "message", let m = j["message"] as? [String: Any] else { return }
    switch m["role"] as? String {
    case "user":
      b.one.on = false
      b.one.bad = false
      start(b, t)
    case "assistant":
      start(b, t)
      let r = m["stopReason"] as? String ?? ""
      if r == "toolUse" {
        if let u = (m["content"] as? [[String: Any]])?.last(where: { $0["type"] as? String == "toolCall" }) {
          b.one.kind = Mates.kind(u["name"] as? String ?? "", (u["arguments"] as? [String: Any])?["command"] as? String ?? "")
        }
      } else if r == "error" {
        b.one.bad = true
      } else if !r.isEmpty {
        b.one.bad = false
        stop(b, t, r != "aborted")
      }
    default: break
    }
  }
  private func copilot(_ b: Book, _ j: [String: Any]) {
    let d = j["data"] as? [String: Any] ?? [:]
    let t = Mates.time(j)
    if j["agentId"] is String { return }
    switch j["type"] as? String ?? "" {
    case "session.start": if let c = (d["context"] as? [String: Any])?["cwd"] as? String { b.one.dir = c }
    case "user.message", "assistant.turn_start": start(b, t)
    case "abort": stop(b, t, false)
    case "session.shutdown": stop(b, t, false)
    case "hook.start":
      if d["hookType"] as? String == "agentStop" {
        b.one.bad = (d["input"] as? [String: Any])?["stopReason"] as? String == "error"
        stop(b, t, true)
      }
    case "tool.execution_start":
      if b.one.on {
        b.one.kind = Mates.kind(d["toolName"] as? String ?? "", (d["arguments"] as? [String: Any])?["command"] as? String ?? "")
      }
    default: break
    }
  }
  private func cards(_ out: inout [One]) {
    let u = Mates.H.appendingPathComponent(".claude/sessions")
    for f in (try? FileManager.default.contentsOfDirectory(at: u, includingPropertiesForKeys: nil)) ?? [] where f.pathExtension == "json" {
      guard let d = try? Data(contentsOf: f), let j = Mates.json(d), let id = j["sessionId"] as? String, let p = j["pid"] as? Int,
        kill(pid_t(p), 0) == 0, let s = j["status"] as? String, let i = out.firstIndex(where: { $0.id == id })
      else { continue }
      out[i].pid = Int32(p)
      out[i].wait = s == "waiting"
      if s == "idle" {
        out[i].on = false
      } else if !out[i].on {
        out[i].on = true
        out[i].since = ((j["statusUpdatedAt"] as? Double).map { Date(timeIntervalSince1970: $0 / 1000) }) ?? out[i].since
      }
    }
  }
  private var O: [String: One] = [:], ocAt = Date.distantPast, ocWarm = false
  private func ocode(_ now: Date) {
    let p = Mates.H.appendingPathComponent(".local/share/opencode/opencode.db").path
    let m = [p, p + "-wal"].compactMap { Mates.when(URL(fileURLWithPath: $0)) }.max()
    guard let m = m, now.timeIntervalSince(m) < Mates.KEEP else { return }
    for (k, o) in O where o.on && now.timeIntervalSince(m) > Mates.STALE { O[k]!.on = false }
    guard m > ocAt else { return }
    ocAt = m
    var db: OpaquePointer?
    defer { sqlite3_close(db) }
    guard sqlite3_open_v2(p, &db, SQLITE_OPEN_READONLY, nil) == SQLITE_OK else { return }
    sqlite3_busy_timeout(db, 200)
    let q =
      "select s.id, s.title, s.directory, m.time_created, m.time_updated, json_extract(m.data,'$.role'), json_extract(m.data,'$.finish'), json_extract(m.data,'$.time.completed'), json_extract(m.data,'$.error.name'), (select json_extract(p.data,'$.tool') from part p where p.session_id = s.id order by p.time_created desc limit 1) from session s join message m on m.id = (select id from message where session_id = s.id order by time_created desc limit 1) where s.parent_id is null and s.time_updated > \(Int((now.timeIntervalSince1970 - Mates.KEEP) * 1000))"
    var st: OpaquePointer?
    defer { sqlite3_finalize(st) }
    guard sqlite3_prepare_v2(db, q, -1, &st, nil) == SQLITE_OK else { return }
    let S = { (i: Int32) in sqlite3_column_text(st, i).map { String(cString: $0) } ?? "" }
    while sqlite3_step(st) == SQLITE_ROW {
      let id = S(0)
      let made = Date(timeIntervalSince1970: sqlite3_column_double(st, 3) / 1000)
      let upd = Date(timeIntervalSince1970: sqlite3_column_double(st, 4) / 1000)
      let err = S(8)
      let on = err.isEmpty && (S(5) == "user" || S(7).isEmpty || S(6) == "tool-calls")
      var o = O[id] ?? One(id: id, app: "opencode", name: "", dir: "", since: made)
      let was = o.on
      o.name = S(1)
      o.dir = S(2)
      o.seen = upd
      if on, !was {
        o.since = made
        o.bad = false
      }
      o.on = on && now.timeIntervalSince(upd) < Mates.STALE
      if on { o.kind = Mates.kind(S(9), "") }
      if was, !o.on {
        o.bad = !err.isEmpty
        if ocWarm, !err.contains("Abort") {
          let e = o
          let d = upd.timeIntervalSince(o.since)
          DispatchQueue.main.async { [weak self] in self?.onDone?(e, d) }
        }
      }
      O[id] = o
    }
    ocWarm = true
  }
  private func claude(_ b: Book, _ j: [String: Any]) {
    if j["isSidechain"] as? Bool == true { return }
    let y = j["type"] as? String
    let t = Mates.time(j)
    if let e = j["entrypoint"] as? String { b.one.bg = e.hasPrefix("sdk") }
    if y == "custom-title", let n = j["customTitle"] as? String {
      b.one.name = n
      return
    }
    if let c = j["cwd"] as? String { b.one.dir = c }
    guard let m = j["message"] as? [String: Any] else { return }
    let C = m["content"] as? [[String: Any]] ?? []
    if y == "user", j["isMeta"] as? Bool != true {
      let s = m["content"] as? String ?? C.compactMap { $0["text"] as? String }.joined()
      if s.hasPrefix("[Request interrupted") {
        stop(b, t, false)
      } else if !s.hasPrefix("<local-command") && !s.hasPrefix("<command-") {
        start(b, t)
      }
    }
    if y == "assistant" {
      start(b, t)
      if let u = C.last(where: { $0["type"] as? String == "tool_use" }) {
        let i = u["input"] as? [String: Any] ?? [:]
        b.one.kind = Mates.kind(u["name"] as? String ?? "", i["command"] as? String ?? "")
      }
      if let r = m["stop_reason"] as? String, r != "tool_use", r != "pause_turn" { stop(b, t, true) }
    }
  }
  static func kind(_ n: String, _ c: String) -> String {
    let n = n.lowercased()
    if ["write", "edit", "patch"].contains(where: n.contains) || c.contains("*** Begin Patch") || c.contains("apply_patch") {
      return "write"
    }
    if ["task", "agent", "spawn"].contains(where: n.contains) || c.contains("spawn_agent") { return "agent" }
    if n.contains("grep") || n.contains("glob") || n.contains("search") || n.contains("fetch") { return "find" }
    if n.contains("list_dir") || n.contains("list_files") { return "find" }
    if n.hasPrefix("read") || n.contains("view_image") { return "read" }
    let s = c.range(of: "cmd:").map { String(c[$0.upperBound...]) } ?? c
    let w = s.lowercased().split { !($0.isLetter || $0.isNumber || $0 == "_") }.first.map(String.init) ?? ""
    return ["rg", "grep", "find", "fd", "ls", "curl"].contains(w)
      ? "find" : ["cat", "sed", "head", "tail", "less", "nl", "bat"].contains(w) ? "read" : "run"
  }
  static func when(_ u: URL) -> Date? { (try? FileManager.default.attributesOfItem(atPath: u.path))?[.modificationDate] as? Date }
  static func json(_ d: Data) -> [String: Any]? { (try? JSONSerialization.jsonObject(with: d)) as? [String: Any] }
  private static let iso: ISO8601DateFormatter = {
    let f = ISO8601DateFormatter()
    f.formatOptions = [.withInternetDateTime, .withFractionalSeconds]
    return f
  }()
  static func time(_ j: [String: Any]) -> Date { (j["timestamp"] as? String).flatMap(iso.date) ?? Date() }
  static func call(_ o: One) -> String {
    let n =
      o.name.isEmpty
      ? URL(fileURLWithPath: o.dir).lastPathComponent
      : clean(o.name) ?? (o.app == "Kiro" && o.name.hasPrefix("[SESSION CONTEXT") ? "KiroCrew" : o.app)
    return n.count > 18 ? String(n.prefix(17)) + "…" : n
  }
  static func clean(_ s: String) -> String? {
    var t = Substring(s)
    while true {
      t = t.drop { $0.isWhitespace }
      guard let c = t.first else { return nil }
      if c == "[" {
        var d = 0
        var e: Substring.Index? = nil
        for i in t.indices {
          if t[i] == "[" {
            d += 1
          } else if t[i] == "]" {
            d -= 1
            if d == 0 {
              e = i
              break
            }
          }
        }
        guard let e = e else { return nil }
        t = t[t.index(after: e)...]
        continue
      }
      if c == "<" {
        let tag = t.dropFirst().prefix { !$0.isWhitespace && $0 != ">" && $0 != "/" }
        if !tag.isEmpty, let r = t.range(of: "</" + tag + ">") {
          t = t[r.upperBound...]
          continue
        }
        guard let e = t.firstIndex(of: ">") else { return nil }
        t = t[t.index(after: e)...]
        continue
      }
      let l = t.prefix { $0 != "\n" }
      if l.count <= 60 { return l.trimmingCharacters(in: .whitespaces) }
      t = t.dropFirst(l.count)
    }
  }
}
