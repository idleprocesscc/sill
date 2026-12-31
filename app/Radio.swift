import AVFoundation
import MediaPlayer
import MediaToolbox
import Network

final class Radio {
  struct St: Codable {
    var id: String, kind: String, name: String, line: String, tz: String, lat: Double, lng: Double, url: String, orca: String?,
      mean: Double?, fm: Double, from: [String: String]?
  }
  final class Ear {
    var hits = 0, loud: Float = 0, g: Float = 0, to: Float = 0, boost: Float = 1
    init(_ b: Float) { boost = b }
  }
  var L: [St] = [], cur: St?, on = false, tuning = false, tell: (([String: Any]) -> Void)?, title = "世界角落 FM"
  private var player: AVPlayer?, ear: Ear?, turn = 0, wired = false, watch: Timer?, lastT = 0.0, still = 0
  private let hiss = Hiss()
  static var mum = false
  static let UA = "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/19.0 Safari/605.1.15"
  init(_ u: URL?) { if let u = u, let d = try? Data(contentsOf: u) { L = (try? JSONDecoder().decode([St].self, from: d)) ?? [] } }
  func go(_ a: String) {
    let p = a.split(separator: " ").map(String.init)
    let at = L.firstIndex { $0.id == (cur?.id ?? UserDefaults.standard.string(forKey: "fmLast") ?? "") }
    guard !L.isEmpty else { return }
    switch p.first ?? "spin" {
    case "off": off()
    case "lost":
      cur = cur ?? any()
      on = true
      hiss.start()
      lose()
    case "on": tune(at.map { L[$0] } ?? any(), 3)
    case "left", "right": tune(L[((at ?? 0) + (p[0] == "right" ? 1 : L.count - 1)) % L.count], 3)
    case "tune":
      guard p.count > 1 else { return }
      let q = p[1]
      tune(L.first { $0.id == q } ?? L.min { abs($0.fm - (Double(q) ?? 98)) < abs($1.fm - (Double(q) ?? 98)) }!, 0)
    default: tune(any(), 3)
    }
  }
  private func any() -> St {
    let k = ["mic", "mic", "mic", "mic", "mic", "sea", "sea", "radio", "radio", "radio", "radio", "radio"].randomElement()!
    let A = L.filter { $0.id != cur?.id }
    return A.filter { $0.kind == k }.randomElement() ?? A.randomElement() ?? L[0]
  }
  var vol: Float = UserDefaults.standard.object(forKey: "fmVol") as? Float ?? 0.8 {
    didSet {
      vol = max(0, min(1, vol))
      UserDefaults.standard.set(vol, forKey: "fmVol")
      if !tuning { ear?.to = loud }
    }
  }
  private var loud: Float { vol * vol * 1.56 }
  func off() {
    turn += 1
    on = false
    tuning = false
    let p = player
    let e = ear
    player = nil
    ear = nil
    e?.to = 0
    hiss.to = 0
    hiss.rest()
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.6) {
      p?.pause()
      p?.replaceCurrentItem(with: nil)
    }
    watch?.invalidate()
    watch = nil
    say()
    keys()
  }
  private func tune(_ c: St, _ more: Int) {
    turn += 1
    let me = turn
    let p0 = player
    let e0 = ear
    let t0 = Date()
    player = nil
    ear = nil
    e0?.to = 0
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.6) {
      p0?.pause()
      p0?.replaceCurrentItem(with: nil)
    }
    cur = c
    on = true
    tuning = true
    hiss.start(min(1, loud))
    say()
    keys()
    if line.currentPath.status == .unsatisfied {
      DispatchQueue.main.asyncAfter(deadline: .now() + 0.6) { [weak self] in self?.miss(me, 0) }
      return
    }
    find(c) { [weak self] u in
      guard let s = self, s.turn == me else { return }
      guard let u = u else {
        s.miss(me, more)
        return
      }
      let want = (c.kind == "radio" ? -21.0 : -26.0) - (c.mean ?? -24)
      let e = Ear(Float(pow(10, max(-14, min(30, want)) / 20)))
      let it = AVPlayerItem(asset: AVURLAsset(url: u, options: ["AVURLAssetHTTPHeaderFieldsKey": ["User-Agent": Radio.UA]]))
      let pr = AVMutableAudioMixInputParameters()
      let m = AVMutableAudioMix()
      pr.audioTapProcessor = Radio.tap(e)
      m.inputParameters = [pr]
      it.audioMix = m
      it.preferredForwardBufferDuration = 1
      let p = AVPlayer(playerItem: it)
      p.isMuted = Radio.mum
      p.play()
      s.player = p
      s.ear = e
      func wait() {
        guard s.turn == me else {
          p.pause()
          return
        }
        let age = Date().timeIntervalSince(t0)
        if p.currentTime().seconds > 0.25, age > 1.4 {
          s.land(c)
        } else if age > 7 || it.status == .failed, age > 1 {
          p.pause()
          s.miss(me, more)
        } else {
          DispatchQueue.main.asyncAfter(deadline: .now() + 0.15, execute: wait)
        }
      }
      wait()
    }
  }
  private func miss(_ me: Int, _ more: Int) {
    guard turn == me else { return }
    if more > 0, line.currentPath.status == .satisfied { tune(any(), more - 1) } else { lose() }
  }
  private func lose() {
    turn += 1
    let me = turn
    player?.pause()
    player = nil
    ear = nil
    tuning = true
    var o = card()
    o["lost"] = true
    tell?(o)
    keys()
    DispatchQueue.main.asyncAfter(deadline: .now() + 1.8) { [weak self] in
      if let s = self, s.turn == me {
        s.hiss.to = 0
        s.hiss.rest()
      }
    }
    DispatchQueue.main.asyncAfter(deadline: .now() + 15) { [weak self] in if let s = self, s.turn == me { s.off() } }
  }
  private let line: NWPathMonitor = {
    let m = NWPathMonitor()
    m.start(queue: .main)
    return m
  }()
  private func land(_ c: St) {
    tuning = false
    ear?.to = loud
    hiss.to = 0
    hiss.rest()
    UserDefaults.standard.set(c.id, forKey: "fmLast")
    say()
    keys()
    lastT = 0
    still = 0
    watch?.invalidate()
    watch = Timer.scheduledTimer(withTimeInterval: 4, repeats: true) { [weak self] _ in
      guard let s = self, s.on, !s.tuning, let p = s.player else { return }
      let t = p.currentTime().seconds
      s.still = t > s.lastT + 0.2 ? 0 : s.still + 1
      s.lastT = t
      if s.still >= 3 {
        s.still = 0
        s.tune(c, 1)
      }
    }
  }
  private func find(_ c: St, _ done: @escaping (URL?) -> Void) {
    guard let o = c.orca, let u = URL(string: o + "/latest.txt") else {
      done(URL(string: c.url))
      return
    }
    var r = URLRequest(url: u)
    r.timeoutInterval = 6
    URLSession.shared.dataTask(with: r) { d, _, _ in
      let t = d.flatMap { String(data: $0, encoding: .utf8) }?.trimmingCharacters(in: .whitespacesAndNewlines) ?? ""
      DispatchQueue.main.async {
        done(t.range(of: "^[0-9]+$", options: .regularExpression) != nil ? URL(string: "\(o)/hls/\(t)/live.m3u8") : URL(string: c.url))
      }
    }.resume()
  }
  func card() -> [String: Any] {
    guard let c = cur else { return ["on": false] }
    let f = DateFormatter()
    f.timeZone = TimeZone(identifier: c.tz)
    f.dateFormat = "HH:mm"
    let t = f.string(from: Date())
    return [
      "id": c.id, "kind": c.kind, "fm": c.fm, "name": c.name, "line": c.line, "tz": c.tz, "lat": c.lat, "lng": c.lng, "from": c.from ?? [:],
      "local": t, "hour": Int(t.prefix(2)) ?? 0, "on": on, "tuning": tuning,
    ]
  }
  var health: String {
    "\(cur?.name ?? "-") on \(on) tuning \(tuning) 位置 \(Int(player?.currentTime().seconds ?? -1)) 耳朵 \(ear.map { "进 \($0.hits) 次 g \($0.g) 响 \($0.loud)" } ?? "没有") 沙 \(hiss.to)"
  }
  func say() { tell?(card()) }
  private func keys() {
    let n = MPNowPlayingInfoCenter.default()
    let C = MPRemoteCommandCenter.shared()
    if !wired {
      wired = true
      let h = { (f: @escaping (Radio) -> Void) in
        { [weak self] (_: MPRemoteCommandEvent) -> MPRemoteCommandHandlerStatus in
          guard let s = self else { return .commandFailed }
          f(s)
          return .success
        }
      }
      C.pauseCommand.addTarget(handler: h { $0.off() })
      C.stopCommand.addTarget(handler: h { $0.off() })
      C.playCommand.addTarget(handler: h { if !$0.on { $0.go("on") } })
      C.togglePlayPauseCommand.addTarget(handler: h { $0.go($0.on ? "off" : "on") })
      C.nextTrackCommand.addTarget(handler: h { $0.go("spin") })
    }
    n.nowPlayingInfo = [
      MPMediaItemPropertyTitle: title, MPNowPlayingInfoPropertyIsLiveStream: true, MPNowPlayingInfoPropertyPlaybackRate: on ? 1.0 : 0.0,
    ]
    n.playbackState = on ? .playing : .paused
  }
  static func tap(_ e: Ear) -> MTAudioProcessingTap? {
    var cb = MTAudioProcessingTapCallbacks(
      version: kMTAudioProcessingTapCallbacksVersion_0, clientInfo: Unmanaged.passRetained(e).toOpaque(),
      init: { _, ci, so in so.pointee = ci }, finalize: { t in Unmanaged<Ear>.fromOpaque(MTAudioProcessingTapGetStorage(t)).release() },
      prepare: nil, unprepare: nil,
      process: { t, n, _, bl, no, fo in
        guard MTAudioProcessingTapGetSourceAudio(t, n, bl, fo, nil, no) == noErr else { return }
        let e = Unmanaged<Ear>.fromOpaque(MTAudioProcessingTapGetStorage(t)).takeUnretainedValue()
        var end = e.g
        for b in UnsafeMutableAudioBufferListPointer(bl) {
          guard let d = b.mData?.assumingMemoryBound(to: Float.self) else { continue }
          let ch = max(1, Int(b.mNumberChannels))
          let N = Int(b.mDataByteSize) / 4 / ch
          var g = e.g
          for i in 0..<N {
            g += (e.to - g) * 0.00012
            for c in 0..<ch {
              let x = d[i * ch + c] * e.boost
              let a = abs(x)
              d[i * ch + c] = (a < 0.45 ? x : (x < 0 ? -1 : 1) * (0.45 + 0.25 * tanhf((a - 0.45) / 0.25))) * g
            }
          }
          end = g
        }
        e.g = end
        e.hits += 1
        var q: Float = 0
        var k = 0
        for b in UnsafeMutableAudioBufferListPointer(bl) {
          if let d = b.mData?.assumingMemoryBound(to: Float.self) {
            for i in stride(from: 0, to: Int(b.mDataByteSize) / 4, by: 16) {
              q += d[i] * d[i]
              k += 1
            }
          }
        }
        e.loud = e.loud * 0.9 + 0.1 * sqrtf(q / Float(max(1, k)))
      })
    var o: MTAudioProcessingTap?
    return MTAudioProcessingTapCreate(kCFAllocatorDefault, &cb, kMTAudioProcessingTapCreationFlag_PostEffects, &o) == noErr ? o : nil
  }
}
final class Hiss {
  private let eng = AVAudioEngine()
  private var src: AVAudioSourceNode?, off = 0
  var to: Float = 0
  private var g: Float = 0, a: Float = 0, b: Float = 0, h: Float = 0, p0: Float = 0, p1: Float = 0, p2: Float = 0, n = 0
  func start(_ k: Float = 1) {
    off += 1
    to = Radio.mum ? 0 : 0.028 * k
    let me = off
    DispatchQueue.main.asyncAfter(deadline: .now() + 1.5) { [weak self] in if let s = self, s.off == me { s.to = min(s.to, 0.005 * k) } }
    if src == nil {
      let f = AVAudioFormat(standardFormatWithSampleRate: 44100, channels: 1)!
      let s = AVAudioSourceNode(format: f) { [unowned self] _, _, N, bl -> OSStatus in
        let d = UnsafeMutableAudioBufferListPointer(bl)[0].mData!.assumingMemoryBound(to: Float.self)
        for i in 0..<Int(N) {
          let w = Float.random(in: -1...1)
          p0 = 0.99765 * p0 + w * 0.0990460
          p1 = 0.96300 * p1 + w * 0.2965164
          p2 = 0.57000 * p2 + w * 1.0526913
          let x = (p0 + p1 + p2 + w * 0.1848) * 0.35
          a += (x - a) * 0.42
          h += (a - h) * 0.069
          let t = Float(n) / 44100
          let sw = 0.85 + 0.15 * sinf(t * 1.7) * sinf(t * 0.9)
          n = (n + 1) % 4_410_000
          g += (to - g) * 0.00014
          d[i] = (a - h) * sw * g * 2.2
        }
        return noErr
      }
      src = s
      eng.attach(s)
      eng.connect(s, to: eng.mainMixerNode, format: f)
    }
    if !eng.isRunning { try? eng.start() }
  }
  func rest() {
    off += 1
    let me = off
    DispatchQueue.main.asyncAfter(deadline: .now() + 1.6) { [weak self] in
      guard let s = self, s.off == me else { return }
      s.eng.pause()
    }
  }
}
