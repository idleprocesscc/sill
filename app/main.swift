import AVFoundation
import AppKit
import Security
import ServiceManagement
import WebKit

let HOME = FileManager.default.homeDirectoryForCurrentUser
let LOOKS = ["原样", "黑白漫画", "老赛璐璐", "原画稿", "PC-98", "Game Boy", "孔版", "默片", "N64"]
let FRAMES = ["不抽", "一拍一", "一拍二", "一拍三", "一拍四"]
let HEADS = ["狐狸", "熊", "奶牛", "三花"]
let TAP = false
let SLOW = Double(ProcessInfo.processInfo.environment["QQSLOW"] ?? "1") ?? 1
struct Slip {
  var id: Int
  var kind: String
  var mum = false
  var label: String
  var types: [NSPasteboard.PasteboardType: Data]
  var thumb = ""
  var body = ""
  var app = ""
  var path = ""
  var icon: NSImage?
  var pic: NSImage?
  var at = ProcessInfo.processInfo.systemUptime
}
final class PetWeb: WKWebView, NSDraggingSource {
  override func acceptsFirstMouse(for e: NSEvent?) -> Bool { true }
  var grab: (Int, NSPoint)?
  func slipAt(_ e: NSEvent) -> Int? {
    let p = convert(e.locationInWindow, from: nil)
    let y = isFlipped ? p.y : bounds.height - p.y
    return boss?.slipRects.first { $0.1.contains(NSPoint(x: p.x, y: y)) }?.0
  }
  override func mouseDown(with e: NSEvent) {
    if let i = slipAt(e) {
      grab = (i, e.locationInWindow)
    } else {
      grab = nil
      super.mouseDown(with: e)
    }
  }
  override func mouseDragged(with e: NSEvent) {
    guard let g = grab else {
      super.mouseDragged(with: e)
      return
    }
    guard g.0 >= 0, hypot(e.locationInWindow.x - g.1.x, e.locationInWindow.y - g.1.y) > 5,
      let s = boss?.slips.first(where: { $0.id == g.0 }), let b = boss
    else { return }
    grab = (-1, g.1)
    let d = NSDraggingItem(pasteboardWriter: b.outItem(s))
    let sz = NSSize(width: 96, height: 24)
    let p = convert(e.locationInWindow, from: nil)
    d.setDraggingFrame(NSRect(x: p.x - 20, y: p.y - 12, width: sz.width, height: sz.height), contents: b.ghost(s, sz))
    b.js("pet.slipOut(\(s.id))")
    beginDraggingSession(with: [d], event: e, source: self)
  }
  override func mouseUp(with e: NSEvent) {
    guard let g = grab else {
      super.mouseUp(with: e)
      return
    }
    grab = nil
    if g.0 >= 0 { boss?.unfold() }
  }
  func draggingSession(_ s: NSDraggingSession, sourceOperationMaskFor c: NSDraggingContext) -> NSDragOperation { [.copy, .generic, .link] }
  func draggingSession(_ s: NSDraggingSession, endedAt p: NSPoint, operation o: NSDragOperation) {
    grab = nil
    if let s = boss?.slips.first { boss?.give(s.id) }
    boss?.js("pet.slipBack()")
  }
  var boss: App? { NSApp.delegate as? App }
  override func draggingEntered(_ s: NSDraggingInfo) -> NSDragOperation {
    if s.draggingSource is PetWeb { return [] }
    zone = 0
    return draggingUpdated(s)
  }
  var zone = 0
  func side2(_ s: NSDraggingInfo) -> Int { 2 }
  override func draggingUpdated(_ s: NSDraggingInfo) -> NSDragOperation {
    if s.draggingSource is PetWeb { return [] }
    let z = side2(s)
    if z != zone {
      zone = z
      boss?.js("pet.zone(\(z))")
    }
    return .copy
  }
  override func draggingExited(_ s: NSDraggingInfo?) {
    zone = 0
    boss?.js("pet.zone(0)")
  }
  override func draggingEnded(_ s: NSDraggingInfo) {
    zone = 0
    boss?.js("pet.zone(0)")
  }
  override func prepareForDragOperation(_ s: NSDraggingInfo) -> Bool { true }
  override func performDragOperation(_ s: NSDraggingInfo) -> Bool {
    guard let b = boss else { return false }
    let n = b.slipN
    for i in (s.draggingPasteboard.pasteboardItems ?? []).prefix(6) { b.hold(i) }
    return b.slipN > n
  }
  override func concludeDragOperation(_ s: NSDraggingInfo?) {}
  override func scrollWheel(with e: NSEvent) {
    if let v = boss?.cardsV {
      v.wheel(e)
    } else if let b = boss, b.fmOn, e.momentumPhase.isEmpty {
      b.fmVol(
        b.radio.vol + Float(e.hasPreciseScrollingDeltas ? e.scrollingDeltaY * 0.004 : e.scrollingDeltaY * 0.05)
          * (e.isDirectionInvertedFromDevice ? -1 : 1))
    }
  }
  override func willOpenMenu(_ menu: NSMenu, with event: NSEvent) {
    menu.removeAllItems()
    (NSApp.delegate as? App)?.fill(menu)
  }
}
final class Stamp: NSView {
  var left = false
  override var isOpaque: Bool { false }
  override func draw(_ r: NSRect) {
    let ink = NSColor(red: 0.29, green: 0.165, blue: 0.133, alpha: 1)
    let k: CGFloat = left ? -1 : 1
    let c = NSPoint(x: 32, y: 32)
    func P(_ L: [(CGFloat, CGFloat)]) -> NSBezierPath {
      let b = NSBezierPath()
      for (i, p) in L.enumerated() {
        let q = NSPoint(x: c.x + p.0 * k, y: c.y + p.1)
        i == 0 ? b.move(to: q) : b.line(to: q)
      }
      b.lineJoinStyle = .round
      b.lineCapStyle = .round
      return b
    }
    let f = P([(-7, 2), (-2, 7), (6, 6), (12, -1), (9, -10), (1, -12), (-6, -6)])
    f.close()
    NSColor(red: 1, green: 0.914, blue: 0.847, alpha: 1).setFill()
    f.fill()
    ink.setStroke()
    f.lineWidth = 2
    f.stroke()
    let s = P([(12, -1), (27, -14), (18, -24), (9, -10)])
    s.close()
    NSColor(red: 0.247, green: 0.42, blue: 0.341, alpha: 1).setFill()
    s.fill()
    s.lineWidth = 2
    s.stroke()
    for l in [[(-12, 6), (-19, 10)], [(-6, 13), (-9, 21)], [(4, 13), (6, 21)]] as [[(CGFloat, CGFloat)]] {
      let b = P(l)
      b.lineWidth = 2.6
      NSColor(red: 0.91, green: 0.376, blue: 0.31, alpha: 1).setStroke()
      b.stroke()
    }
  }
}
struct Shake {
  var dir: CGFloat = 0, from: CGFloat = 0, ext: CGFloat = 0, flips: [Double] = []
  mutating func reset(_ x: CGFloat) {
    dir = 0
    from = x
    ext = x
    flips = []
  }
  mutating func feed(_ x: CGFloat, _ t: Double, _ far: CGFloat) -> Bool {
    if dir == 0 {
      if abs(x - from) > 4 {
        dir = x > from ? 1 : -1
        ext = x
      }
      return false
    }
    if (x - ext) * dir > 0 {
      ext = x
      return false
    }
    guard (ext - x) * dir > 6 else { return false }
    if abs(ext - from) >= far { flips.append(t) } else { flips = [] }
    from = ext
    ext = x
    dir = -dir
    flips = flips.filter { t - $0 <= 1.0 }
    return flips.count >= 3
  }
}
final class Panel: NSPanel { override func constrainFrameRect(_ f: NSRect, to s: NSScreen?) -> NSRect { f } }
let INK = NSColor(red: 0.29, green: 0.165, blue: 0.133, alpha: 1)
final class Face: NSView {
  let s: Slip
  override var isFlipped: Bool { true }
  override var isOpaque: Bool { false }
  override var allowsVibrancy: Bool { false }
  var solid = false, inked = false, part = 0, pen = INK, mono: NSColor?
  init(_ s: Slip, _ z: NSSize) {
    self.s = s
    super.init(frame: NSRect(origin: .zero, size: z))
  }
  required init?(coder: NSCoder) { fatalError() }
  static let P: CGFloat = 10, LG: CGFloat = 15, IN: CGFloat = 10 + 15 + 7, TF = NSFont.systemFont(ofSize: 11.5),
    TB = NSFont.systemFont(ofSize: 12, weight: .semibold), MONO = NSFont.monospacedSystemFont(ofSize: 11.5, weight: .medium),
    SUB = NSFont.systemFont(ofSize: 10)
  static func para(_ wrap: NSLineBreakMode) -> NSParagraphStyle {
    let p = NSMutableParagraphStyle()
    p.lineBreakMode = wrap
    p.lineSpacing = 1.5
    return p
  }
  static func wide(_ t: String, _ f: NSFont) -> CGFloat { ceil((t as NSString).size(withAttributes: [.font: f]).width) + 2 }
  static func dim(_ s: Slip) -> NSSize {
    switch s.kind {
    case "img":
      let p = s.pic?.size ?? NSSize(width: 4, height: 3)
      let q = p.width / max(1, p.height)
      let area: CGFloat = 10400
      var w = sqrt(area * q)
      var h = w / q
      if w > 158 {
        w = 158
        h = max(44, w / q)
      }
      if h > 128 {
        h = 128
        w = max(58, h * q)
      }
      return NSSize(width: w, height: h)
    case "key": return NSSize(width: IN + 17 + wide(s.body, MONO) + 26 + P, height: 34)
    case "file": return NSSize(width: 44 + min(130, max(wide(s.label, TB), wide(s.body, SUB))) + P + 2, height: 44)
    case "url":
      let p = s.label.split(separator: "/", maxSplits: 1).map(String.init)
      return NSSize(
        width: IN + min(150, max(wide(p.first ?? "", TB), p.count > 1 ? min(130, wide("/" + p[1], SUB)) : 0)) + P,
        height: p.count > 1 ? 46 : 34)
    default:
      let one = s.body.replacingOccurrences(of: "\n", with: " ")
      let w = wide(one, TB)
      if w <= 128 { return NSSize(width: IN + w + P, height: 34) }
      let r = (one as NSString).boundingRect(
        with: NSSize(width: 148, height: 999), options: [.usesLineFragmentOrigin],
        attributes: [.font: TF, .paragraphStyle: para(.byWordWrapping)])
      return NSSize(width: IN + 150 + P, height: min(ceil(r.height), 49) + 17)
    }
  }
  func t(_ x: String, _ r: NSRect, _ f: NSFont, _ c: NSColor? = nil, _ m: NSLineBreakMode = .byTruncatingTail) {
    if part == 1 { return }
    (x as NSString).draw(
      with: r, options: [.usesLineFragmentOrigin, .truncatesLastVisibleLine],
      attributes: [
        .font: f, .foregroundColor: inked ? (c == .secondaryLabelColor ? pen.withAlphaComponent(0.88) : pen) : (c ?? .labelColor),
        .paragraphStyle: Face.para(m),
      ])
  }
  func sym(_ n: String, _ r: NSRect, _ c: NSColor) {
    if part == 1 { return }
    let g = NSImage.SymbolConfiguration(pointSize: r.height, weight: .semibold).applying(.init(paletteColors: [inked ? pen : c]))
    if let i = NSImage(systemSymbolName: n, accessibilityDescription: nil)?.withSymbolConfiguration(g) {
      let k = min(r.width / i.size.width, r.height / i.size.height)
      let z = NSSize(width: i.size.width * k, height: i.size.height * k)
      pic(i, NSRect(x: r.midX - z.width / 2, y: r.midY - z.height / 2, width: z.width, height: z.height))
    }
  }
  func pic(_ i: NSImage?, _ r: NSRect) {
    i?.draw(
      in: r, from: .zero, operation: .sourceOver, fraction: 1, respectFlipped: true,
      hints: [.interpolation: NSImageInterpolation.high.rawValue])
  }
  func cut() -> [NSPoint] {
    let b = bounds.insetBy(dx: 1.6, dy: 1.6)
    let h = { (k: Int) -> CGFloat in
      let v = sin(Double(self.s.id * 7 + k) * 127.1 + 3.7) * 43758.5453
      return CGFloat(v - floor(v))
    }
    let c = (0..<8).map { 3.4 + h($0) * 4.2 }
    return [
      NSPoint(x: b.minX + c[0], y: b.minY), NSPoint(x: b.minX, y: b.minY + c[1]), NSPoint(x: b.minX + h(9) * 1.2, y: b.maxY - c[2]),
      NSPoint(x: b.minX + c[3], y: b.maxY), NSPoint(x: b.maxX - c[4], y: b.maxY - h(10) * 1.0), NSPoint(x: b.maxX, y: b.maxY - c[5]),
      NSPoint(x: b.maxX - h(11) * 1.2, y: b.minY + c[6]), NSPoint(x: b.maxX - c[7], y: b.minY + h(12) * 0.8),
    ]
  }
  func brush(_ q: [NSPoint]) {
    let L = [q[0], q[1], q[2], q[3], q[4], q[5], q[6]]
    var seg: [CGFloat] = []
    for i in 0..<L.count - 1 { seg.append(hypot(L[i + 1].x - L[i].x, L[i + 1].y - L[i].y)) }
    let left = seg[0] + seg[1] + seg[2]
    let all = left + seg[3] + seg[4] + seg[5] * 0.45
    var run: CGFloat = 0
    NSColor(red: 0.33, green: 0.225, blue: 0.195, alpha: 1).setFill()
    for i in 0..<L.count - 1 {
      let n = max(1, Int(seg[i] / 0.7))
      for j in 0..<n {
        let u = CGFloat(j) / CGFloat(n)
        let d = run + seg[i] * u
        if d > all { return }
        let k = min(1, d / max(1, left * 0.55))
        let e = min(1, (all - d) / max(1, all * 0.42))
        let w = 1.75 * pow(k, 0.7) * pow(e, 0.75)
        if w < 0.22 { continue }
        let x = L[i].x + (L[i + 1].x - L[i].x) * u
        let y = L[i].y + (L[i + 1].y - L[i].y) * u
        NSBezierPath(ovalIn: NSRect(x: x - w / 2, y: y - w / 2, width: w, height: w)).fill()
      }
      run += seg[i]
    }
  }
  override func draw(_ d: NSRect) {
    let b = bounds
    let P = Face.P
    let isPic = s.kind == "img"
    let X = Face.IN
    let W = b.width - X - P
    let rad = Cards.RAD
    let Q = cut()
    let edge =
      inked
      ? {
        let p = NSBezierPath()
        p.move(to: Q[0])
        Q.dropFirst().forEach { p.line(to: $0) }
        p.close()
        return p
      }() : NSBezierPath(roundedRect: b, xRadius: rad, yRadius: rad)
    NSGraphicsContext.saveGraphicsState()
    edge.addClip()
    if solid {
      NSColor.windowBackgroundColor.setFill()
      b.fill()
    }
    if inked, part != 2 {
      let c = ["key": (1, 0.878, 0.541), "url": (0.85, 0.91, 0.95), "file": (0.90, 0.925, 0.84)][s.kind] ?? (1, 0.98, 0.94)
      NSColor(red: c.0, green: c.1, blue: c.2, alpha: 1).setFill()
      b.fill()
      if !isPic {
        let f = NSBezierPath()
        f.move(to: NSPoint(x: 0, y: b.maxY - min(15, b.height * 0.42)))
        f.line(to: NSPoint(x: 5, y: b.maxY - min(10, b.height * 0.30)))
        f.line(to: NSPoint(x: min(34, b.width * 0.3), y: b.maxY))
        f.line(to: NSPoint(x: 0, y: b.maxY))
        f.close()
        NSColor(red: 0.45, green: 0.22, blue: 0.17, alpha: 0.17).setFill()
        f.fill()
      }
    }
    if isPic, part != 2, let p = s.pic {
      let z = max(b.width / max(1, p.size.width), b.height / max(1, p.size.height))
      let q = NSSize(width: p.size.width * z, height: p.size.height * z)
      pic(p, NSRect(x: b.midX - q.width / 2, y: b.midY - q.height / 2, width: q.width, height: q.height))
    }
    let L = Face.LG
    let lg =
      isPic
      ? NSRect(x: 7, y: b.maxY - 7 - L, width: L, height: L)
      : s.kind == "file"
        ? NSRect(x: 27, y: 25, width: 13, height: 13)
        : NSRect(x: P, y: s.kind == "t" && b.height > 34 ? 9 : (min(b.height, 34) - L) / 2, width: L, height: L)
    if s.kind == "file", part != 2 { pic(s.pic, NSRect(x: 7, y: 6, width: 32, height: 32)) }
    if part != 1, let i0 = s.icon {
      let i = mono.map { Face.duo(i0, pen, $0) } ?? i0
      NSGraphicsContext.saveGraphicsState()
      if isPic || s.kind == "file" {
        let h = NSShadow()
        h.shadowColor = NSColor(white: 0, alpha: 0.4)
        h.shadowBlurRadius = 3
        h.set()
      }
      pic(i, lg)
      NSGraphicsContext.restoreGraphicsState()
    }
    switch s.kind {
    case "img": break
    case "key":
      sym("key.fill", NSRect(x: X, y: 10, width: 13, height: 14), .systemOrange)
      t(s.body, NSRect(x: X + 17, y: 9.5, width: W - 17 - 24, height: 16), Face.MONO)
      let m = Int((ProcessInfo.processInfo.systemUptime - s.at) / 60)
      let q = "\(max(1, 10 - m))′"
      t(q, NSRect(x: b.maxX - P - Face.wide(q, Face.SUB), y: 11, width: 24, height: 13), Face.SUB, .secondaryLabelColor)
    case "url":
      let p = s.label.split(separator: "/", maxSplits: 1).map(String.init)
      t(p.first ?? "", NSRect(x: X, y: 9, width: W, height: 16), Face.TB)
      if p.count > 1 { t("/" + p[1], NSRect(x: X, y: 25, width: W, height: 13), Face.SUB, .secondaryLabelColor, .byTruncatingMiddle) }
    case "file":
      t(s.label, NSRect(x: 44, y: 8, width: b.width - 44 - P, height: 16), Face.TB, nil, .byTruncatingMiddle)
      t(s.body, NSRect(x: 44, y: 24, width: b.width - 44 - P, height: 13), Face.SUB, .secondaryLabelColor)
    default:
      let one = s.body.replacingOccurrences(of: "\n", with: " ")
      if b.height <= 34 {
        t(one, NSRect(x: X, y: 9, width: W + 4, height: 16), Face.TB)
      } else {
        t(one, NSRect(x: X, y: 9, width: W, height: b.height - 14), Face.TF, nil, .byWordWrapping)
      }
    }
    NSGraphicsContext.restoreGraphicsState()
    if inked {
      if part != 2 { brush(Q) }
    } else if isPic {
      NSColor(white: 1, alpha: 0.28).setStroke()
      let e = NSBezierPath(roundedRect: b.insetBy(dx: 0.5, dy: 0.5), xRadius: rad - 0.5, yRadius: rad - 0.5)
      e.lineWidth = 1
      e.stroke()
    }
  }
  static func duo(_ i: NSImage, _ dark: NSColor, _ light: NSColor) -> NSImage {
    let n = 64
    let r = NSBitmapImageRep(
      bitmapDataPlanes: nil, pixelsWide: n, pixelsHigh: n, bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false,
      colorSpaceName: .deviceRGB, bytesPerRow: n * 4, bitsPerPixel: 32)!
    r.size = NSSize(width: n, height: n)
    NSGraphicsContext.saveGraphicsState()
    NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: r)
    NSGraphicsContext.current?.imageInterpolation = .high
    i.draw(in: NSRect(x: 0, y: 0, width: n, height: n))
    NSGraphicsContext.restoreGraphicsState()
    guard let p = r.bitmapData, let a = dark.usingColorSpace(.deviceRGB), let b = light.usingColorSpace(.deviceRGB) else { return i }
    var lo: CGFloat = 1
    var hi: CGFloat = 0
    func lum(_ k: Int) -> CGFloat {
      let al = max(1, CGFloat(p[k + 3]))
      return (0.3 * CGFloat(p[k]) + 0.59 * CGFloat(p[k + 1]) + 0.11 * CGFloat(p[k + 2])) / al
    }
    for k in stride(from: 0, to: n * n * 4, by: 4) where p[k + 3] > 200 {
      let l = lum(k)
      lo = min(lo, l)
      hi = max(hi, l)
    }
    let A = [a.redComponent, a.greenComponent, a.blueComponent]
    let B = [b.redComponent, b.greenComponent, b.blueComponent]
    for k in stride(from: 0, to: n * n * 4, by: 4) where p[k + 3] > 0 {
      let u = min(1, max(0, (lum(k) - lo) / max(0.12, hi - lo))) * 0.92
      let al = CGFloat(p[k + 3])
      for c in 0..<3 { p[k + c] = UInt8(max(0, min(255, (A[c] + (B[c] - A[c]) * u) * al))) }
    }
    let m = NSImage(size: NSSize(width: n, height: n))
    m.addRepresentation(r)
    return m
  }
  func bitmap() -> NSBitmapImageRep? {
    let r = bitmapImageRepForCachingDisplay(in: bounds)
    r.map { cacheDisplay(in: bounds, to: $0) }
    return r
  }
}
final class Pops {
  static let it = Pops()
  var P: [AVAudioPlayer] = []
  var k = 0, last = 0.0
  init() {
    let sr = 44100.0
    for i in 0..<9 {
      let n = Int(sr * 0.08)
      let f0 = 360 * pow(1.10, Double(i))
      var ph = 0.0
      var pcm = [Int16]()
      for j in 0..<n {
        let t = Double(j) / sr
        let f = f0 * pow(2.9, min(1, t / 0.045))
        ph += 2 * .pi * f / sr
        let a = min(1, t / 0.003) * exp(-t * 62)
        let z = t < 0.018 ? Double.random(in: -1...1) * exp(-t / 0.018 * 6) * 0.35 : 0
        pcm.append(Int16(max(-1, min(1, (sin(ph) * a + z) * 0.42)) * 32000))
      }
      var d = Data()
      func u32(_ v: Int) { withUnsafeBytes(of: UInt32(v).littleEndian) { d.append(contentsOf: $0) } }
      func u16(_ v: Int) { withUnsafeBytes(of: UInt16(v).littleEndian) { d.append(contentsOf: $0) } }
      d.append("RIFF".data(using: .ascii)!)
      u32(36 + n * 2)
      d.append("WAVEfmt ".data(using: .ascii)!)
      u32(16)
      u16(1)
      u16(1)
      u32(44100)
      u32(88200)
      u16(2)
      u16(16)
      d.append("data".data(using: .ascii)!)
      u32(n * 2)
      pcm.withUnsafeBytes { d.append(contentsOf: $0) }
      if let p = try? AVAudioPlayer(data: d) {
        p.volume = 0.55
        P.append(p)
      }
    }
  }
  func warm() { P.forEach { $0.prepareToPlay() } }
  func pop() {
    let u = UserDefaults.standard
    let now = ProcessInfo.processInfo.systemUptime
    if u.bool(forKey: "mute") || u.bool(forKey: "work") || u.string(forKey: "look") == "默片"
      || Calendar.current.component(.hour, from: Date()) < 8 || P.isEmpty
    {
      return
    }
    k = now - last < 0.4 ? min(k + 1, P.count - 1) : 0
    last = now
    P[k].currentTime = 0
    P[k].play()
  }
}
final class Tip: NSView {
  var text = "", sym = "", icon: NSImage?, x = false, hot = false, warn = false, k: CGFloat = 1
  override var isOpaque: Bool { false }
  override func hitTest(_ p: NSPoint) -> NSView? { nil }
  static let F = NSFont.systemFont(ofSize: 10, weight: .semibold), BG = NSColor(red: 0.29, green: 0.165, blue: 0.133, alpha: 0.94),
    FG = NSColor(red: 1, green: 0.98, blue: 0.94, alpha: 1)
  static func size(_ t: String, _ icon: Bool) -> NSSize { NSSize(width: Face.wide(t, F) + (icon ? 31 : 15), height: 18) }
  override func draw(_ d: NSRect) {
    if k != 1 { NSGraphicsContext.current?.cgContext.scaleBy(x: k, y: k) }
    let full = NSRect(x: 0, y: 0, width: bounds.width / k, height: bounds.height / k)
    let b = full.insetBy(dx: 0.5, dy: 0.5)
    if sym == "pin.fill" {
      let m = NSAffineTransform()
      m.translateX(by: 0, yBy: bounds.height)
      m.scaleX(by: 1, yBy: -1)
      m.concat()
      Pin.draw(NSPoint(x: bounds.midX + 1, y: bounds.midY), 6.4, up: 1)
      return
    }
    if !sym.isEmpty {
      (warn ? NSColor(red: 0.91, green: 0.50, blue: 0.24, alpha: 1) : Tip.BG).setFill()
      NSBezierPath(ovalIn: b).fill()
      if let i = NSImage(systemSymbolName: sym, accessibilityDescription: nil)?.withSymbolConfiguration(
        .init(pointSize: full.height * 0.45, weight: .bold).applying(.init(paletteColors: [Tip.FG])))
      {
        i.draw(in: NSRect(x: full.midX - i.size.width / 2, y: full.midY - i.size.height / 2, width: i.size.width, height: i.size.height))
      }
      return
    }
    if x {
      (hot ? NSColor(red: 0.85, green: 0.33, blue: 0.22, alpha: 1) : Tip.BG).setFill()
      NSBezierPath(ovalIn: b).fill()
      let q = b.insetBy(dx: b.width * 0.33, dy: b.height * 0.33)
      let p = NSBezierPath()
      p.move(to: NSPoint(x: q.minX, y: q.minY))
      p.line(to: NSPoint(x: q.maxX, y: q.maxY))
      p.move(to: NSPoint(x: q.minX, y: q.maxY))
      p.line(to: NSPoint(x: q.maxX, y: q.minY))
      p.lineWidth = 1.7
      p.lineCapStyle = .round
      Tip.FG.setStroke()
      p.stroke()
      return
    }
    (warn ? NSColor(red: 0.85, green: 0.33, blue: 0.22, alpha: 1) : Tip.BG).setFill()
    NSBezierPath(roundedRect: b, xRadius: 9, yRadius: 9).fill()
    (text as NSString).draw(
      at: NSPoint(x: icon == nil ? (full.width - (text as NSString).size(withAttributes: [.font: Tip.F]).width) / 2 : 7, y: 2.5),
      withAttributes: [.font: Tip.F, .foregroundColor: Tip.FG])
    if let i = icon { i.draw(in: NSRect(x: bounds.maxX - 21, y: 2, width: 14, height: 14)) }
  }
}
final class Cards: NSView, NSDraggingSource {
  var choose: ((Int) -> Void)?, chosen = 0
  let tx = Tip(), pn = Tip(), tip = Tip()
  func pr(_ i: Int) -> NSRect {
    let h = home(i)
    return NSRect(x: h.maxX - 11, y: h.maxY - 8, width: 17, height: 17)
  }
  func onPin(_ p: NSPoint) -> Bool { over >= 0 && over < L.count && !done && !pn.isHidden && pr(over).insetBy(dx: -4, dy: -4).contains(p) }
  var done = false, dead = Set<Int>(), born = ProcessInfo.processInfo.systemUptime
  func xr(_ i: Int) -> NSRect {
    let h = home(i)
    return NSRect(x: h.minX - 6, y: h.maxY - 8, width: 17, height: 17)
  }
  var cmdWas = false, picks: [Int] = [], marks: [Int: Tip] = [:]
  func pickToggle(_ id: Int) {
    if let k = picks.firstIndex(of: id) { picks.remove(at: k) } else { picks.append(id) }
    badge()
  }
  func badge() {
    bell()
    marks.values.forEach { $0.removeFromSuperview() }
    marks = [:]
    guard closing == 0 else { return }
    for (i, x) in L.enumerated() where !dead.contains(i) {
      guard let k = picks.firstIndex(of: x.id) else { continue }
      let m = Tip()
      let h = home(i)
      m.text = "\(k + 1)"
      m.wantsLayer = true
      m.layer?.zPosition = 45
      m.frame = NSRect(x: h.maxX - 11, y: h.maxY - 10, width: 18, height: 18)
      addSubview(m)
      marks[x.id] = m
    }
  }
  func picked() -> [Slip] { picks.compactMap { id in all.first { $0.id == id } } }
  func ignoreModifierKeys(for session: NSDraggingSession) -> Bool { true }
  var menuing = false
  override func rightMouseDown(with e: NSEvent) {
    let p = convert(e.locationInWindow, from: nil)
    guard choose == nil, !done, let b = boss,
      let i = L.indices.first(where: { !dead.contains($0) && home($0).insetBy(dx: -3, dy: -3).contains(p) }), let id = App.bundleOf(L[i])
    else { return }
    let name = L[i].app.isEmpty ? id : L[i].app
    let m = NSMenu()
    let k = NSMenuItem(
      title: App.T("不收「{}」复制的东西").replacingOccurrences(of: "{}", with: name), action: #selector(App.doNoApp), keyEquivalent: "")
    k.target = b
    k.representedObject = [id, name]
    m.addItem(k)
    menuing = true
    NSMenu.popUpContextMenu(m, with: e, for: self)
    menuing = false
    lastIn = ProcessInfo.processInfo.systemUptime
  }
  var held = false
  let sweep = Tip()
  var spot = NSPoint.zero
  func onAll(_ p: NSPoint) -> Bool {
    !done && closing == 0 && all.count > 1 && sweep.superview != nil && sweep.frame.insetBy(dx: -3, dy: -3).contains(p)
  }
  func sweepTip(_ big: Bool) {
    guard choose == nil, closing == 0, !done else {
      sweep.isHidden = true
      return
    }
    if sweep.superview == nil {
      sweep.wantsLayer = true
      sweep.layer?.zPosition = 41
      addSubview(sweep)
    }
    sweep.text = App.T("全扔掉")
    sweep.warn = true
    sweep.k = big ? 1.28 : 1
    let z = Tip.size(sweep.text, false)
    let w = z.width * sweep.k
    let h = z.height * sweep.k
    sweep.frame = NSRect(x: spot.x - w / 2, y: spot.y - h / 2, width: w, height: h)
    sweep.isHidden = all.count < 2
    sweep.needsDisplay = true
  }
  func sweepUp() {
    done = true
    over = -1
    tips(-1)
    sweep.isHidden = true
    count.isHidden = true
    let I = L.indices.filter { !dead.contains($0) }
    for (k, i) in I.enumerated() {
      DispatchQueue.main.asyncAfter(deadline: .now() + Double(k) * 0.062 * SLOW) { [weak self] in self?.burst(i) }
    }
    boss?.burnAll()
    DispatchQueue.main.asyncAfter(deadline: .now() + (Double(I.count) * 0.062 + 0.38) * SLOW) { [weak self] in self?.boss?.fold() }
  }
  var bells: [Int: (Tip, When.Due)] = [:], rung = Set<Int>()
  func br(_ i: Int) -> NSRect {
    let h = home(i)
    return NSRect(x: h.maxX - 12, y: h.minY - 7, width: 20, height: 20)
  }
  func bell() {
    bells.values.forEach { $0.0.removeFromSuperview() }
    bells = [:]
    guard closing == 0, !done else { return }
    for (i, x) in L.enumerated() where !dead.contains(i) && x.kind == "t" {
      guard let t = x.types[.string].flatMap({ String(data: $0, encoding: .utf8) }), let d = When.due(t) else { continue }
      let m = Tip()
      m.sym = rung.contains(x.id) ? "checkmark" : "bell.fill"
      m.warn = !rung.contains(x.id)
      m.wantsLayer = true
      m.layer?.zPosition = 46
      m.frame = br(i)
      addSubview(m)
      bells[x.id] = (m, d)
    }
  }
  func onBell(_ p: NSPoint) -> Int? {
    guard !done, closing == 0 else { return nil }
    return L.indices.first { i in !dead.contains(i) && bells[L[i].id] != nil && br(i).insetBy(dx: -4, dy: -4).contains(p) }
  }
  func ring(_ i: Int) {
    let id = L[i].id
    guard let b = bells[id], !rung.contains(id), let s = boss else { return }
    rung.insert(id)
    b.0.sym = "checkmark"
    b.0.warn = false
    b.0.needsDisplay = true
    s.notes?.ask(b.1, s.headC, s.H)
    s.notes?.P.last?.tick()
    s.learned("due")
  }
  func onX(_ p: NSPoint) -> Bool { over >= 0 && !done && xr(over).insetBy(dx: -4, dy: -4).contains(p) }
  func tips(_ i: Int, _ say: String? = nil) {
    if choose != nil {
      [tx, pn, tip].forEach { $0.isHidden = true }
      return
    }
    guard i >= 0, i < L.count else {
      tx.isHidden = true
      pn.isHidden = true
      tip.isHidden = true
      return
    }
    for v in [tx, pn, tip] where v.superview == nil {
      v.wantsLayer = true
      v.layer?.zPosition = 50
      addSubview(v)
    }
    tx.x = true
    tx.frame = xr(i)
    tx.isHidden = say != nil
    tx.needsDisplay = true
    pn.sym = "pin.fill"
    pn.frame = pr(i)
    pn.isHidden = say != nil || !["t", "url"].contains(L[i].kind) || picks.contains(L[i].id)
    pn.needsDisplay = true
    guard let g = say else {
      tip.isHidden = true
      return
    }
    let h = home(i)
    let c = NSPoint(x: h.midX, y: h.midY)
    tip.sym = g
    tip.isHidden = false
    tip.alphaValue = 0
    tip.frame = NSRect(x: c.x - 14, y: c.y - 20, width: 28, height: 28)
    tip.needsDisplay = true
    NSAnimationContext.runAnimationGroup {
      $0.duration = 0.16
      $0.timingFunction = CAMediaTimingFunction(controlPoints: 0.2, 1.4, 0.4, 1)
      tip.animator().alphaValue = 1
      tip.animator().frame = NSRect(x: c.x - 14, y: c.y - 14, width: 28, height: 28)
    }
  }
  weak var boss: App?
  var L: [Slip] = [], R: [NSRect] = [], from = NSPoint.zero, t0 = 0.0, closing = 0.0, over = -1, grab: (Int, NSPoint)?, lastIn = 0.0,
    box: [NSView] = []
  static let GAP: CGFloat = 8, PAD: CGFloat = 26, RAD: CGFloat = 13
  var skins: [Int: NSImage] = [:], inked = false
  static func dim(_ s: Slip) -> NSSize {
    let z = Face.dim(s)
    return NSSize(width: ceil(z.width), height: ceil(z.height))
  }
  static func fan(_ L: [Slip], _ c: NSPoint, _ keep: [NSRect], _ dir: Double, _ vis: NSRect) -> ([NSRect], [Double]) {
    let D = L.map(dim)
    let v = vis.insetBy(dx: 8, dy: 8)
    var out: [NSRect] = []
    var tilt: [Double] = []
    for d in D {
      var best: (Double, NSRect, Double)?
      for spread in [78.0, 125.0, 180.0] {
        var k = 0.0
        while k <= spread {
          for sg in (k == 0 ? [1.0] : [1.0, -1.0]) {
            let a = (dir + k * sg) * .pi / 180
            let ux = cos(a)
            let uy = sin(a)
            var q = 40.0
            while q < 900 {
              let r = NSRect(
                x: c.x + CGFloat(ux * q) - d.width / 2, y: c.y + CGFloat(uy * q) - d.height / 2, width: d.width, height: d.height)
              if !v.contains(r) {
                if q > 420 { break }
                q += 5
                continue
              }
              if keep.contains(where: { $0.intersects(r) }) || out.contains(where: { $0.insetBy(dx: -GAP, dy: -GAP).intersects(r) }) {
                q += 5
                continue
              }
              let cost = q + abs(k) * 0.55
              if best == nil || cost < best!.0 { best = (cost, r, k * sg) }
              break
            }
          }
          k += 3
        }
        if best != nil { break }
      }
      let b = best ?? (0, NSRect(x: v.midX - d.width / 2, y: v.midY - d.height / 2, width: d.width, height: d.height), 0)
      out.append(b.1)
      let off = Double(b.1.midX - c.x) / max(60, Double(hypot(b.1.midX - c.x, b.1.midY - c.y)))
      tilt.append(-off * 5 * (b.1.midY >= c.y ? 1 : -1))
    }
    return (out, tilt)
  }
  func home(_ i: Int) -> NSRect { i < R.count ? R[i] : .zero }
  override var isOpaque: Bool { false }
  override func acceptsFirstMouse(for e: NSEvent?) -> Bool { true }
  override func hitTest(_ p: NSPoint) -> NSView? { at(p) >= 0 ? self : nil }
  func at(_ p: NSPoint) -> Int {
    onAll(p)
      ? 999
      : onX(p) || onPin(p)
        ? over : onBell(p) ?? L.indices.first { !dead.contains($0) && home($0).insetBy(dx: -3, dy: -3).contains(p) } ?? -1
  }
  func seed(_ i: Int) -> NSRect {
    let z = home(i).size
    let k: CGFloat = 0.30
    return NSRect(x: from.x - z.width * k / 2, y: from.y - z.height * k / 2, width: z.width * k, height: z.height * k)
  }
  static let HAND = 7
  var all: [Slip] = [], page = 0, lay: (([Slip]) -> [NSRect])!, host: NSView!, iv: [Int: NSImageView] = [:], acc: CGFloat = 0, turnAt = 0.0,
    count = Tip()
  var pages: Int { max(1, (all.count + Cards.HAND - 1) / Cards.HAND) }
  var hull: NSRect { R.isEmpty ? NSRect(origin: from, size: .zero) : R.dropFirst().reduce(R[0]) { $0.union($1) } }
  func pick(_ p: Int) {
    page = min(max(0, p), pages - 1)
    L = Array(all.dropFirst(page * Cards.HAND).prefix(Cards.HAND))
    R = lay(L)
    dead = []
    over = -1
    box = []
    if inked, let b = boss {
      for (i, x) in L.enumerated() where skins[x.id] == nil {
        let f = Face(x, R[i].size)
        f.inked = true
        f.part = boss?.crisp == false ? 0 : 1
        if let g = f.bitmap()?.representation(using: .png, properties: [:]) { b.js("pet.skin(\(x.id),'\(g.base64EncodedString())')") }
      }
    }
  }
  func write(_ id: Int, _ d: Data) -> NSImage? {
    guard boss?.crisp != false, let k = L.firstIndex(where: { $0.id == id }), k < R.count, let r = NSBitmapImageRep(data: d) else {
      return nil
    }
    let z = R[k].size
    let f = Face(L[k], z)
    f.inked = true
    f.part = 2
    f.pen = Paper.inkOf(r)
    if ["黑白漫画", "默片", "Game Boy", "孔版", "原画稿"].contains(boss?.ud.string(forKey: "look") ?? "") { f.mono = Paper.paperOf(r) }
    guard let w = f.bitmap() else { return nil }
    let o = NSBitmapImageRep(
      bitmapDataPlanes: nil, pixelsWide: Int(z.width * 2), pixelsHigh: Int(z.height * 2), bitsPerSample: 8, samplesPerPixel: 4,
      hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
    o.size = z
    NSGraphicsContext.saveGraphicsState()
    NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: o)
    let b = NSRect(origin: .zero, size: z)
    NSGraphicsContext.current?.imageInterpolation = .none
    r.draw(in: b)
    NSGraphicsContext.current?.imageInterpolation = .high
    w.draw(in: b, from: .zero, operation: .sourceOver, fraction: 1, respectFlipped: false, hints: nil)
    NSGraphicsContext.restoreGraphicsState()
    let m = NSImage(size: z)
    m.addRepresentation(o)
    return m
  }
  func deal() {
    wantsLayer = true
    if host == nil {
      host = self
      if !inked, #available(macOS 26.0, *) {
        let c = NSGlassEffectContainerView(frame: bounds)
        c.spacing = 6
        let inner = NSView(frame: bounds)
        c.contentView = inner
        addSubview(c)
        host = inner
      }
    }
    for (i, s) in L.enumerated() {
      let f = Face(s, home(i).size)
      var v: NSView
      if inked {
        let g = NSImageView(frame: seed(i))
        g.imageScaling = .scaleAxesIndependently
        f.inked = true
        iv[s.id] = g
        g.image =
          skins[s.id]
          ?? f.bitmap().map {
            let m = NSImage(size: f.bounds.size)
            m.addRepresentation($0)
            return m
          }
        g.wantsLayer = true
        g.layer?.magnificationFilter = .nearest
        let h = NSShadow()
        h.shadowColor = NSColor(white: 0, alpha: 0.28)
        h.shadowBlurRadius = 5
        h.shadowOffset = NSSize(width: 0, height: -2)
        g.shadow = h
        v = g
      } else if #available(macOS 26.0, *) {
        let g = NSGlassEffectView(frame: seed(i))
        g.cornerRadius = Cards.RAD
        g.style = .regular
        g.contentView = f
        v = g
      } else {
        let g = NSVisualEffectView(frame: seed(i))
        g.material = .popover
        g.state = .active
        g.wantsLayer = true
        g.layer?.cornerRadius = Cards.RAD
        g.layer?.cornerCurve = .continuous
        g.layer?.masksToBounds = true
        g.addSubview(f)
        v = g
      }
      v.alphaValue = 0
      host.addSubview(v)
      box.append(v)
      let to = home(i)
      DispatchQueue.main.asyncAfter(deadline: .now() + 0.02 + Double(i) * 0.028) { [weak self, weak v] in
        guard let s = self, let v = v, s.closing == 0, s.box.contains(where: { $0 === v }) else { return }
        NSAnimationContext.runAnimationGroup {
          $0.duration = 0.42
          $0.timingFunction = CAMediaTimingFunction(controlPoints: 0.2, 1.25, 0.35, 1)
          $0.allowsImplicitAnimation = true
          v.animator().frame = to
          v.animator().alphaValue = 1
        }
      }
    }
    bells.values.forEach { $0.0.removeFromSuperview() }
    bells = [:]
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.35) { [weak self] in self?.badge() }
    let wait = born + 0.34 - ProcessInfo.processInfo.systemUptime
    count.isHidden = true
    sweep.isHidden = true
    let show = { [weak self] in
      guard let s = self, s.closing == 0, !s.done else { return }
      if s.pages > 1 {
        if s.count.superview == nil {
          s.count.wantsLayer = true
          s.count.layer?.zPosition = 40
          s.addSubview(s.count)
        }
        s.count.text = "\(s.page + 1) / \(s.pages)"
        let z = Tip.size(s.count.text, false)
        s.count.frame = NSRect(x: s.spot.x - z.width / 2, y: s.spot.y + 13, width: z.width, height: z.height)
        s.count.needsDisplay = true
      }
      s.count.isHidden = s.pages < 2
      s.sweepTip(s.over == 999)
    }
    if wait > 0 { DispatchQueue.main.asyncAfter(deadline: .now() + wait, execute: show) } else { show() }
  }
  override func scrollWheel(with e: NSEvent) { wheel(e) }
  func wheel(_ e: NSEvent) {
    guard choose == nil, closing == 0, !done, e.momentumPhase.isEmpty else { return }
    let now = ProcessInfo.processInfo.systemUptime
    if e.phase == .began { acc = 0 }
    guard now - turnAt > 0.32 else { return }
    acc += e.hasPreciseScrollingDeltas ? e.scrollingDeltaY : (e.scrollingDeltaY > 0 ? 40 : -40)
    guard abs(acc) >= 36 else { return }
    let d = acc < 0 ? 1 : -1
    acc = 0
    turnAt = now
    turn(d)
  }
  func turn(_ d: Int) {
    let p = min(max(0, page + d), pages - 1)
    guard p != page || !dead.isEmpty else { return }
    let gone = Set(dead.map { L[$0].id })
    let old = box
    gather()
    all.removeAll { gone.contains($0.id) }
    pick(p)
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.2) { old.forEach { $0.removeFromSuperview() } }
    DispatchQueue.main.asyncAfter(deadline: .now() + (inked ? 0.16 : 0.07)) { [weak self] in
      guard let s = self, s.closing == 0 else { return }
      s.deal()
    }
  }
  func gather() {
    bells.values.forEach { $0.0.removeFromSuperview() }
    bells = [:]
    marks.values.forEach { $0.removeFromSuperview() }
    marks = [:]
    tips(-1)
    sweep.isHidden = true
    count.isHidden = true
    for (i, v) in box.enumerated() where !dead.contains(i) {
      NSAnimationContext.runAnimationGroup {
        $0.duration = 0.17
        $0.timingFunction = CAMediaTimingFunction(name: .easeIn)
        v.animator().frame = seed(i)
        v.animator().alphaValue = 0
      }
    }
  }
  func hover(_ i: Int) {
    guard !done else { return }
    if let w = window {
      let p = NSEvent.mouseLocation
      let h = onX(NSPoint(x: p.x - w.frame.minX, y: p.y - w.frame.minY))
      if h != tx.hot {
        tx.hot = h
        tx.needsDisplay = true
      }
    }
    guard i != over else { return }
    let o = over
    over = i
    tips(i)
    if (o == 999) != (i == 999) { sweepTip(i == 999) }
    for k in [o, i] where k >= 0 && k < box.count && !dead.contains(k) {
      NSAnimationContext.runAnimationGroup {
        $0.duration = 0.16
        $0.allowsImplicitAnimation = true
        box[k].animator().frame = k == i ? home(k).offsetBy(dx: 0, dy: 4) : home(k)
      }
    }
  }
  override func mouseDown(with e: NSEvent) {
    let p = convert(e.locationInWindow, from: nil)
    let i = at(p)
    if done { return }
    if choose != nil {
      if i >= 0, i < L.count { chosen = L[i].id }
      held = true
      boss?.fold()
      return
    }
    if onAll(p) {
      sweepUp()
      return
    }
    if let i = onBell(p) {
      held = true
      ring(i)
      return
    }
    if onX(p) {
      held = true
      toss(over)
      return
    }
    if onPin(p) {
      held = true
      let s = L[over]
      let h = home(over)
      let o = window!.frame.origin
      if let t = s.types[.string].flatMap({ String(data: $0, encoding: .utf8) }) {
        boss?.notes?.add(String(t.prefix(20000)), NSPoint(x: h.midX + o.x, y: h.midY + o.y))
      }
      boss?.fold()
      return
    }
    if i >= 0 { grab = (i, p) } else { boss?.fold() }
  }
  var outMany: [Slip] = []
  var out: Int?
  override func mouseDragged(with e: NSEvent) {
    guard let g = grab, g.0 < L.count, let b = boss else { return }
    let p = convert(e.locationInWindow, from: nil)
    guard hypot(p.x - g.1.x, p.y - g.1.y) > 5 else { return }
    grab = nil
    out = L[g.0].id
    let cmd = e.modifierFlags.contains(.command)
    if cmd, !picks.isEmpty, !picks.contains(L[g.0].id) { picks.append(L[g.0].id) }
    let P = picked()
    let many = P.count > 1 && picks.contains(L[g.0].id)
    outMany = many ? P : []
    let hz = home(g.0).size
    let f = Face(L[g.0], hz)
    f.solid = true
    f.appearance = effectiveAppearance
    let im = NSImage(size: hz)
    if let r = f.bitmapImageRepForCachingDisplay(in: f.bounds) {
      f.cacheDisplay(in: f.bounds, to: r)
      im.addRepresentation(r)
    }
    let z = NSSize(width: hz.width * 0.7, height: hz.height * 0.7)
    let W = many ? b.bundle(P) : [b.outItem(L[g.0])]
    let D = W.enumerated().map { (n, w) -> NSDraggingItem in
      let d = NSDraggingItem(pasteboardWriter: w)
      let o = CGFloat(n) * 7
      d.setDraggingFrame(NSRect(x: p.x - 24 + o, y: p.y - z.height + 16 - o, width: z.width, height: z.height), contents: im)
      return d
    }
    let ds = beginDraggingSession(with: D, event: e, source: self)
    ds.animatesToStartingPositionsOnCancelOrFail = false
    if many { ds.draggingFormation = .none }
    if cmd {
      window?.ignoresMouseEvents = true
      over = -1
      tips(-1)
    } else {
      boss?.fold()
    }
  }
  override func mouseUp(with e: NSEvent) {
    if let g = grab, g.0 < L.count, let b = boss {
      grab = nil
      if e.modifierFlags.contains(.command) {
        pickToggle(L[g.0].id)
        return
      }
      done = true
      over = -1
      let k = g.0
      let many = picks.count > 1 && picks.contains(L[k].id)
      let P = picked()
      picks = []
      badge()
      tips(k, many ? b.sendMany(P) : b.send(L[k].id))
      sweep.isHidden = true
      count.isHidden = true
      for (i, v) in box.enumerated() where i != k && !dead.contains(i) {
        NSAnimationContext.runAnimationGroup {
          $0.duration = 0.13
          $0.allowsImplicitAnimation = true
          $0.timingFunction = CAMediaTimingFunction(name: .easeIn)
          v.animator().frame = seed(i).insetBy(dx: home(i).width * 0.1, dy: home(i).height * 0.1)
        }
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.12) { v.removeFromSuperview() }
      }
      DispatchQueue.main.asyncAfter(deadline: .now() + 0.42) { [weak b] in b?.fold() }
    }
  }
  func toss(_ i: Int) {
    guard i >= 0, i < box.count, let b = boss else { return }
    picks.removeAll { $0 == L[i].id }
    DispatchQueue.main.async { [weak self] in self?.badge() }
    over = -1
    tips(-1)
    burst(i)
    b.burn(L[i].id)
    if dead.count == L.count {
      if all.count > L.count {
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.3) { [weak self] in self?.turn(0) }
      } else {
        done = true
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.45) { [weak b] in b?.fold() }
      }
    }
  }
  func burst(_ i: Int) {
    guard i < box.count, !dead.contains(i) else { return }
    dead.insert(i)
    let v = box[i]
    let h = home(i)
    let c = Cards.tint(L[i].kind)
    NSAnimationContext.runAnimationGroup {
      $0.duration = 0.06 * SLOW
      $0.allowsImplicitAnimation = true
      v.animator().frame = h.insetBy(dx: -h.width * 0.05 - 2, dy: -h.height * 0.07 - 2)
    }
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.06 * SLOW) { [weak self] in
      v.removeFromSuperview()
      if self?.boss != nil { Pops.it.pop() }
      self?.spray(h, c, i)
    }
  }
  static func tint(_ k: String) -> NSColor {
    switch k {
    case "key": return NSColor(red: 0.96, green: 0.76, blue: 0.29, alpha: 1)
    case "url": return NSColor(red: 0.50, green: 0.73, blue: 0.87, alpha: 1)
    case "img": return NSColor(red: 0.95, green: 0.62, blue: 0.52, alpha: 1)
    case "file": return NSColor(red: 0.67, green: 0.78, blue: 0.47, alpha: 1)
    default: return NSColor(red: 0.98, green: 0.72, blue: 0.57, alpha: 1)
    }
  }
  func spray(_ h: NSRect, _ col: NSColor, _ seed: Int) {
    guard let root = layer else { return }
    let g = CALayer()
    g.zPosition = 60
    root.addSublayer(g)
    let D = 0.34 * SLOW
    let n = 12
    let rnd = { (k: Int) -> CGFloat in
      let q = sin(Double(seed * 31 + k) * 127.1) * 43758.5
      return CGFloat(q - floor(q))
    }
    let out = CAMediaTimingFunction(controlPoints: 0.1, 0.8, 0.3, 1)
    func anim(_ l: CALayer, _ k: String, _ a: Any, _ b: Any) {
      let x = CABasicAnimation(keyPath: k)
      x.fromValue = a
      x.toValue = b
      x.duration = D
      x.timingFunction = out
      x.fillMode = .forwards
      x.isRemovedOnCompletion = false
      l.add(x, forKey: k)
    }
    for k in 0..<n {
      let a = (CGFloat(k) + rnd(k) * 0.5) / CGFloat(n) * 2 * .pi
      let ux = cos(a)
      let uy = sin(a)
      let p0 = CGPoint(x: h.midX + ux * h.width * 0.44, y: h.midY + uy * h.height * 0.46)
      let m = hypot(ux * h.width, uy * h.height)
      let dx = ux * h.width / m * 0.55 + ux * 0.45
      let dy = uy * h.height / m * 0.55 + uy * 0.45
      let len = 22 + rnd(k + 40) * 14
      if k % 3 == 2 {
        let r = 3.0 + rnd(k + 9) * 2.2
        let d = CALayer()
        d.bounds = CGRect(x: 0, y: 0, width: r * 2, height: r * 2)
        d.cornerRadius = r
        d.backgroundColor = col.cgColor
        d.position = p0
        g.addSublayer(d)
        anim(d, "position", NSValue(point: p0), NSValue(point: CGPoint(x: p0.x + dx * len * 1.9, y: p0.y + dy * len * 1.9 - 5)))
        anim(d, "transform.scale", 1.0, 0.0)
        continue
      }
      for (w, c) in [(5.6, NSColor.white), (3.0, col)] {
        let s = CAShapeLayer()
        let p = CGMutablePath()
        p.move(to: p0)
        p.addLine(to: CGPoint(x: p0.x + dx * len, y: p0.y + dy * len))
        s.path = p
        s.strokeColor = c.cgColor
        s.lineWidth = w
        s.lineCap = .round
        s.fillColor = nil
        g.addSublayer(s)
        anim(s, "strokeStart", 0.0, 1.0)
        anim(s, "strokeEnd", 0.35, 1.0)
        anim(s, "lineWidth", w, w * 0.45)
      }
    }
    DispatchQueue.main.asyncAfter(deadline: .now() + D * 0.93) { g.removeFromSuperlayer() }
  }
  func draggingSession(_ s: NSDraggingSession, sourceOperationMaskFor c: NSDraggingContext) -> NSDragOperation { [.copy, .generic, .link] }
  func draggingSession(_ s: NSDraggingSession, willBeginAt p: NSPoint) {}
  func draggingSession(_ s: NSDraggingSession, endedAt p: NSPoint, operation o: NSDragOperation) {
    let esc = CGEventSource.keyState(.hidSystemState, key: 53)
    let P = outMany.isEmpty ? out.flatMap { boss?.slip($0) }.map { [$0] } ?? [] : outMany
    if outMany.isEmpty, let i = out { boss?.give(i) } else { boss?.giveText(P) }
    if boss?.trusted == true { if o.rawValue == 0, !esc { boss?.follow(P, p) } } else { boss?.hint(P, o, p) }
    let n = outMany.count
    outMany = []
    out = nil
    if closing == 0 {
      picks = []
      badge()
      lastIn = ProcessInfo.processInfo.systemUptime
    }
  }
}
final class Next: NSView {
  weak var boss: App?
  let n = Tip(), x = Tip(), all = Tip()
  var know = false
  var f: Face?
  override var isOpaque: Bool { false }
  override func acceptsFirstMouse(for e: NSEvent?) -> Bool { true }
  func show(_ s: Slip, _ i: Int, _ all: Int) -> NSSize {
    subviews.forEach { $0.removeFromSuperview() }
    cells = []
    x.isHidden = false
    x.hot = false
    let z = Face.dim(s)
    let g = Face(s, z)
    g.inked = true
    g.setFrameOrigin(NSPoint(x: 9, y: 2))
    f = g
    addSubview(g)
    n.text = "\(i) / \(all)"
    let nz = Tip.size(n.text, false)
    n.frame = NSRect(x: 0, y: z.height - 6, width: nz.width, height: nz.height)
    x.x = true
    x.frame = NSRect(x: z.width + 1, y: z.height - 7, width: 17, height: 17)
    for v in [n, x] {
      v.removeFromSuperview()
      addSubview(v)
      v.needsDisplay = true
    }
    know = false
    self.all.removeFromSuperview()
    return NSSize(width: z.width + 19, height: z.height + 14)
  }
  var rows: [(Slip, Int)] = [], top = 0, cells: [(Face, Tip?)] = [], hot = -1
  func guess(_ R: [(Slip, Int)]) -> NSSize {
    rows = R
    top = 0
    return lay()
  }
  func lay() -> NSSize {
    subviews.forEach { $0.removeFromSuperview() }
    cells = []
    f = nil
    know = true
    hot = -1
    let R = Array(rows.dropFirst(top).prefix(3))
    let Z = R.map { r -> NSSize in
      let z = Face.dim(r.0)
      return NSSize(width: z.width, height: rows.count > 1 ? min(z.height, 34) : z.height)
    }
    let fw = Z.map { $0.width }.max()!
    let H = Z.reduce(0) { $0 + $1.height + 4 } - 4
    let W = 8 + fw + (R.contains { $0.1 > 1 } ? 26 : 2)
    var y = H + 2
    for (i, r) in R.enumerated() {
      y -= Z[i].height
      let g = Face(r.0, NSSize(width: fw, height: Z[i].height))
      g.inked = true
      g.setFrameOrigin(NSPoint(x: 6, y: y))
      addSubview(g)
      var a: Tip?
      if r.1 > 1 {
        let q = Tip()
        q.sym = "list.bullet"
        q.frame = NSRect(x: 6 + fw + 4, y: y + Z[i].height / 2 - 10, width: 20, height: 20)
        q.isHidden = true
        addSubview(q)
        a = q
      }
      cells.append((g, a))
      y -= 4
    }
    if rows.count > 3 {
      n.text = "\(top + 1)–\(top + R.count) / \(rows.count)"
      let s = Tip.size(n.text, false)
      n.frame = NSRect(x: 6 + fw - s.width, y: 0, width: s.width, height: s.height)
      addSubview(n)
      n.needsDisplay = true
    }
    x.x = true
    x.hot = false
    x.isHidden = true
    addSubview(x)
    return NSSize(width: W, height: H + 11)
  }
  override func updateTrackingAreas() {
    super.updateTrackingAreas()
    trackingAreas.forEach(removeTrackingArea)
    addTrackingArea(NSTrackingArea(rect: bounds, options: [.mouseMoved, .mouseEnteredAndExited, .activeAlways], owner: self))
  }
  func point(_ p: NSPoint?) {
    guard know else { return }
    let i =
      p.flatMap { q in
        cells.firstIndex {
          NSRect(x: 0, y: $0.0.frame.minY - 2, width: bounds.width, height: $0.0.frame.height + 4).contains(q)
            || !x.isHidden && hot >= 0 && $0.0 === cells[hot].0 && x.frame.insetBy(dx: -4, dy: -4).contains(q)
        }
      } ?? -1
    if i != hot {
      hot = i
      for (k, c) in cells.enumerated() {
        c.1?.isHidden = k != i
        c.0.setFrameOrigin(NSPoint(x: k == i ? 8 : 6, y: c.0.frame.minY))
      }
      if i >= 0 {
        let b = cells[i].0.frame
        x.frame = NSRect(x: 0, y: b.maxY - 9, width: 17, height: 17)
        x.isHidden = false
      } else {
        x.isHidden = true
      }
    }
    let h = p.map { x.frame.insetBy(dx: -3, dy: -3).contains($0) } ?? false
    if h != x.hot {
      x.hot = h
      x.needsDisplay = true
    }
  }
  override func mouseMoved(with e: NSEvent) { point(convert(e.locationInWindow, from: nil)) }
  override func mouseEntered(with e: NSEvent) { point(convert(e.locationInWindow, from: nil)) }
  override func mouseExited(with e: NSEvent) { point(nil) }
  override func scrollWheel(with e: NSEvent) {
    guard know, rows.count > 3, e.momentumPhase.isEmpty else { return }
    let d = e.hasPreciseScrollingDeltas ? e.scrollingDeltaY : e.scrollingDeltaY * 12
    acc += d
    guard abs(acc) > 18 else { return }
    let k = acc < 0 ? 1 : -1
    acc = 0
    let q = min(max(0, top + k), rows.count - 3)
    guard q != top, let w = window else { return }
    top = q
    let z = lay()
    let f = w.frame
    w.setFrame(NSRect(x: f.minX, y: f.maxY - z.height, width: z.width, height: z.height), display: true)
  }
  var acc: CGFloat = 0
  override func mouseDown(with e: NSEvent) {
    let p = convert(e.locationInWindow, from: nil)
    let out = !x.isHidden && x.frame.insetBy(dx: -3, dy: -3).contains(p)
    if know {
      if out {
        boss?.knowHush()
        return
      }
      for (i, c) in cells.enumerated() {
        if let a = c.1, a.frame.insetBy(dx: -4, dy: -6).contains(p) {
          boss?.knowFill(true, top + i)
          return
        }
        if c.0.frame.contains(p) {
          boss?.knowFill(false, top + i)
          return
        }
      }
    } else if out {
      boss?.lineEnd("叉掉")
    } else {
      boss?.lineRush()
    }
  }
}
struct Slot {
  var el: AXUIElement
  var r: NSRect
  var kind: String
  var empty: Bool
  var west = false
}
struct Spot {
  var id: Int
  var r: NSRect
  var side = 0
  var vis = NSRect.zero
}
extension NSMenuItem { var key: String { representedObject as? String ?? title } }
final class App: NSObject, NSApplicationDelegate, NSMenuDelegate, WKScriptMessageHandler {
  var bar: NSStatusItem?
  var win: NSPanel!, web: PetWeb!, drag = false, off = NSPoint.zero, vy: CGFloat = 0, fallFrom: CGFloat = 0, falling = false, seat: Spot?,
    want: Spot?, wantN = 0, rx: CGFloat = 0.74, ry: CGFloat = 0.62, moving: Spot?, flips: [Double] = [], old: Int?, duckAt = 0.0,
    steadyAt = 0.0, settle = 0.5, lastSeen = 0.0, benched = 0.0, shown = true, pin: (Int, Int)?, calm = 0, newId = -1, newAt = 0.0,
    stamp: NSPanel!, stampV = Stamp(), left = false, mon: Any?, hand: Panel!, handV = NSImageView(), ticks = 0, lastM = NSPoint.zero
  var shake = Shake(), shook = false, shakeCool = 0.0, rollSeed = 0
  var chipW: Panel?, chipV: Nub?, tagW: Panel?, tagV: Chip?, tipPic = TipPic.load(), tipWait: DispatchWorkItem?, rising = false,
    nubOn: Spot?, nubNew = 0.0, sinking = false, sinkSide: Int?, chipOn: NSRect?, chipShout = "", chipShoutTill = 0.0, chipTo = NSRect.zero,
    chipLone = false
  var base: NSRect { work ? (chipW?.frame ?? win.frame) : win.frame }
  let ud = UserDefaults.standard
  var H: CGFloat {
    let v = ud.double(forKey: "size")
    return v > 0 ? min(v, 250) : 215
  }
  var area: NSRect { (win.screen ?? NSScreen.main!).visibleFrame }
  func applicationDidFinishLaunching(_ n: Notification) {
    if ud.bool(forKey: "nod") { nodOn() }
    let s = NSScreen.main!.visibleFrame
    let h = H
    let w = h * 1.24
    let x = ud.object(forKey: "x") != nil ? CGFloat(ud.double(forKey: "x")) : s.maxX - w - 260
    win = Panel(
      contentRect: NSRect(x: min(max(x, s.minX), s.maxX - w), y: s.minY - 11, width: w, height: h),
      styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
    win.isOpaque = false
    win.backgroundColor = .clear
    win.hasShadow = false
    win.level = .floating
    win.hidesOnDeactivate = false
    win.collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle, .fullScreenAuxiliary]
    let c = WKWebViewConfiguration()
    c.userContentController.add(self, name: "pet")
    c.mediaTypesRequiringUserActionForPlayback = []
    web = PetWeb(frame: win.contentView!.bounds, configuration: c)
    web.autoresizingMask = [.width, .height]
    web.setValue(false, forKey: "drawsBackground")
    win.contentView!.addSubview(web)
    web.registerForDraggedTypes(
      [.fileURL, .URL, .png, .tiff, .string] + NSFilePromiseReceiver.readableDraggedTypes.map { NSPasteboard.PasteboardType($0) })
    let u = Bundle.main.resourceURL!.appendingPathComponent("index.html")
    web.loadFileURL(u, allowingReadAccessTo: u.deletingLastPathComponent())
    win.orderFrontRegardless()
    hand = Panel(contentRect: win.frame, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
    hand.isOpaque = false
    hand.backgroundColor = .clear
    hand.hasShadow = false
    hand.ignoresMouseEvents = true
    hand.hidesOnDeactivate = false
    hand.level = .normal
    hand.collectionBehavior = win.collectionBehavior
    handV.imageScaling = .scaleAxesIndependently
    hand.contentView = handV
    stamp = NSPanel(
      contentRect: NSRect(x: 0, y: 0, width: 64, height: 64), styleMask: [.borderless, .nonactivatingPanel], backing: .buffered,
      defer: false)
    stamp.isOpaque = false
    stamp.backgroundColor = .clear
    stamp.hasShadow = false
    stamp.level = .statusBar
    stamp.ignoresMouseEvents = true
    stamp.hidesOnDeactivate = false
    stamp.collectionBehavior = win.collectionBehavior
    stamp.contentView = stampV
    if ud.bool(forKey: "slap") { mon = NSEvent.addGlobalMonitorForEvents(matching: .leftMouseDown) { [weak self] _ in self?.slap() } }
    recall()
    ears()
    win.alphaValue = 0
    DispatchQueue.main.asyncAfter(deadline: .now() + 4) { [weak self] in
      if let s = self, !s.woke {
        s.woke = true
        s.win.alphaValue = 1
      }
    }
    notes = Notes(self)
    axQ.async { _ = Know.each("小橙子 13800000000 海边省灯塔市礁石区浪花路 7 号", false) }
    let key = { [weak self] (e: NSEvent) in
      if e.keyCode == 40, e.modifierFlags.intersection([.command, .shift, .option, .control]) == [.control, .option], !e.isARepeat {
        self?.setWork(!(self?.work ?? false))
      }
    }
    NSEvent.addGlobalMonitorForEvents(matching: .keyDown) { key($0) }
    NSEvent.addLocalMonitorForEvents(matching: .keyDown) {
      key($0)
      return $0
    }
    ud.set(false, forKey: "work")
    let t = Timer(timeInterval: 1.0 / 60, repeats: true) { [weak self] _ in self?.tick() }
    t.tolerance = 0.004
    RunLoop.main.add(t, forMode: .common)
  }
  var perchOn: Bool { ud.object(forKey: "perch") == nil || ud.bool(forKey: "perch") }
  var G: CGFloat { H * 0.063 }
  var headC: NSPoint {
    if work, let c = chipW?.frame { return NSPoint(x: c.midX, y: c.midY) }
    let f = win.frame
    switch seat?.side {
    case 1: return NSPoint(x: f.minX + H * 0.36, y: f.midY)
    case -1: return NSPoint(x: f.maxX - H * 0.36, y: f.midY)
    case 0: return NSPoint(x: f.midX, y: f.minY + H * 0.3)
    default: return NSPoint(x: f.midX, y: f.minY + H * 0.45)
    }
  }
  func setF(_ r: NSRect) {
    if win.frame != r {
      win.setFrame(r, display: true)
      hand.setFrame(r, display: true)
    }
  }
  func upright() {
    let f = win.frame
    let w = H * 1.24
    if f.size != NSSize(width: w, height: H) { setF(NSRect(x: f.midX - w / 2, y: f.midY - H / 2, width: w, height: H)) }
  }
  func slap() {
    guard perchOn, !drag, !falling, moving == nil, win.isVisible else { return }
    let m = NSEvent.mouseLocation
    let c = headC
    js("pet.slap(\((m.x - c.x) / 520),\((m.y - c.y) / 420))")
    left.toggle()
    stampV.left = left
    stampV.needsDisplay = true
    stamp.setFrameOrigin(NSPoint(x: m.x - 32, y: m.y - 38))
    stamp.orderFrontRegardless()
    let k = left
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.17) { [weak self] in if self?.left == k { self?.stamp.orderOut(nil) } }
  }
  func raw(_ any: Bool = false) -> Spot? {
    guard perchOn || any, let app = NSWorkspace.shared.frontmostApplication,
      let L = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]],
      let main = NSScreen.screens.first
    else { return nil }
    var nm: [Int: String] = [:]
    let W = L.compactMap { w -> (Int, NSRect)? in
      guard (w[kCGWindowOwnerPID as String] as? Int32) == app.processIdentifier, (w[kCGWindowLayer as String] as? Int) == 0,
        let b = w[kCGWindowBounds as String] as? [String: CGFloat], let id = w[kCGWindowNumber as String] as? Int, b["Width"]! >= 300,
        b["Height"]! >= 160
      else { return nil }
      nm[id] = w[kCGWindowName as String] as? String ?? ""
      return (id, NSRect(x: b["X"]!, y: main.frame.maxY - b["Y"]! - b["Height"]!, width: b["Width"]!, height: b["Height"]!))
    }
    guard var p = W.first else { return nil }
    if p.0 != rawLast, let o = W.first(where: { $0.0 == rawLast }),
      p.1.width * p.1.height < o.1.width * o.1.height * 0.7 || App.wraps(p.1, o.1) || temp(p, o, nm, app.processIdentifier, main.frame.maxY)
    {
      p = o
    }
    rawLast = p.0
    let r = p.1
    let sc = NSScreen.screens.first { $0.frame.contains(NSPoint(x: r.midX, y: min(r.maxY, $0.frame.maxY) - 1)) } ?? main
    let v = sc.visibleFrame
    if r.width >= sc.frame.width - 2 && r.height >= v.height - 2 { return nil }
    return Spot(id: p.0, r: r, side: 9, vis: v)
  }
  var tmpC: [Int: Bool] = [:]
  func temp(_ p: (Int, NSRect), _ o: (Int, NSRect), _ nm: [Int: String], _ pid: pid_t, _ top: CGFloat) -> Bool {
    if let k = tmpC[p.0] { return k }
    if tmpC.count > 64 { tmpC = [:] }
    var k = false
    if let a = nm[o.0], let b = nm[p.0], !a.isEmpty, b.isEmpty { k = true }
    if !k, trusted {
      let e = AXUIElementCreateApplication(pid)
      AXUIElementSetMessagingTimeout(e, 0.15)
      let ws = (App.ax(e, "AXWindows") as? [AXUIElement]) ?? []
      func frame(_ w: AXUIElement) -> NSRect? {
        var P = CGPoint.zero
        var Z = CGSize.zero
        guard let a = App.ax(w, "AXPosition"), let b = App.ax(w, "AXSize") else { return nil }
        AXValueGetValue(a as! AXValue, .cgPoint, &P)
        AXValueGetValue(b as! AXValue, .cgSize, &Z)
        return NSRect(x: P.x, y: top - P.y - Z.height, width: Z.width, height: Z.height)
      }
      func near(_ a: NSRect, _ b: NSRect) -> Bool {
        abs(a.minX - b.minX) < 3 && abs(a.minY - b.minY) < 3 && abs(a.width - b.width) < 3 && abs(a.height - b.height) < 3
      }
      let wp = ws.first { frame($0).map { near($0, p.1) } == true }
      let wo = ws.first { frame($0).map { near($0, o.1) } == true }
      if !ws.isEmpty, wo != nil, wp == nil { k = true }
      if let w = wp {
        let sr = App.axs(w, "AXSubrole")
        if !sr.isEmpty, sr != "AXStandardWindow" { k = true }
        if (App.ax(w, "AXModal") as? Bool) == true { k = true }
        if let m = wo {
          if !App.axs(m, "AXTitle").isEmpty, App.axs(w, "AXTitle").isEmpty { k = true }
          if App.ax(m, "AXMinimizeButton") != nil, App.ax(w, "AXMinimizeButton") == nil { k = true }
        }
      }
    }
    tmpC[p.0] = k
    if k {}
    return k
  }
  static func wraps(_ b: NSRect, _ a: NSRect) -> Bool {
    b.contains(a) && abs((a.minX - b.minX) - (b.maxX - a.maxX)) < 3 && abs((a.minY - b.minY) - (b.maxY - a.maxY)) < 3
  }
  var rawLast = -1
  func room(_ n: Spot, _ side: Int) -> CGFloat {
    side == 0 ? n.vis.maxY - n.r.maxY : side == 1 ? n.vis.maxX - n.r.maxX : n.r.minX - n.vis.minX
  }
  func front() -> Spot? {
    guard var n = raw() else { return nil }
    if let p = pin {
      if p.0 == n.id, room(n, p.1) >= H * (p.1 == 0 ? 0.5 : 0.45) {
        n.side = p.1
        return n
      }
      if p.0 != n.id { pin = nil }
    }
    return sided(n)
  }
  func sided(_ m: Spot) -> Spot? {
    var n = m
    if room(n, 0) >= H * 0.52 {
      n.side = 0
      return n
    }
    let s = room(n, 1) >= room(n, -1) ? 1 : -1
    if room(n, s) >= H * 0.45 {
      n.side = s
      return n
    }
    return nil
  }
  static let MOVE = 2.0
  var prev: Spot?
  func spot(_ id: Int) -> Spot? {
    guard let w = (CGWindowListCopyWindowInfo([.optionIncludingWindow], CGWindowID(id)) as? [[String: Any]])?.first,
      (w[kCGWindowIsOnscreen as String] as? Bool) == true, let b = w[kCGWindowBounds as String] as? [String: CGFloat],
      let main = NSScreen.screens.first
    else { return nil }
    let r = NSRect(x: b["X"]!, y: main.frame.maxY - b["Y"]! - b["Height"]!, width: b["Width"]!, height: b["Height"]!)
    let sc = NSScreen.screens.first { $0.frame.contains(NSPoint(x: r.midX, y: min(r.maxY, $0.frame.maxY) - 1)) } ?? main
    if r.width >= sc.frame.width - 2 && r.height >= sc.visibleFrame.height - 2 { return nil }
    return sided(Spot(id: id, r: r, side: 9, vis: sc.visibleFrame))
  }
  @discardableResult func back(_ cloud: Bool) -> Bool {
    guard perchOn, let p = prev, p.id != seat?.id, let n = spot(p.id) else {
      prev = nil
      return false
    }
    prev = nil
    seat = n
    moving = nil
    old = nil
    duckAt = 0
    want = nil
    wantN = 0
    newId = -1
    rawLast = n.id
    win.alphaValue = 0
    setF(place(n))
    tuck(n.id)
    js("pet.poofIn(\(n.side))")
    lastSeen = ProcessInfo.processInfo.systemUptime
    show()
    return true
  }
  func place(_ n: Spot) -> NSRect {
    let w = H * 1.24
    let k = H * 0.62
    if n.side == 0 {
      var cx = n.r.minX + w / 2 + (n.r.width - w) * rx
      cx = n.r.width >= 2 * k ? min(max(cx, n.r.minX + k), n.r.maxX - k) : n.r.midX
      return NSRect(x: cx - w / 2, y: n.r.maxY - G + 2, width: w, height: H)
    }
    let lo = max(n.r.minY + k, n.vis.minY + w / 2)
    let hi = min(n.r.maxY - k, n.vis.maxY - w / 2)
    let c0 = n.r.minY + n.r.height * ry
    let cy = lo <= hi ? min(max(c0, lo), hi) : min(max(n.r.midY, n.vis.minY + w / 2), n.vis.maxY - w / 2)
    let y = cy - w / 2
    return NSRect(x: n.side == 1 ? n.r.maxX - G + 2 : n.r.minX - H + G - 2, y: y, width: H, height: w)
  }
  func order() -> [Int] {
    (CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]] ?? []).compactMap {
      $0[kCGWindowNumber as String] as? Int
    }
  }
  func tuck(_ id: Int) {
    if win.level != .normal { win.level = .normal }
    let o = order()
    guard let t = o.firstIndex(of: id) else { return }
    let me = o.firstIndex(of: win.windowNumber)
    let h = o.firstIndex(of: hand.windowNumber)
    if me != t + 1 { win.order(.below, relativeTo: id) }
    if h == nil || h! + 1 != t { hand.order(.above, relativeTo: id) }
  }
  func surface() {
    hand.orderOut(nil)
    win.level = .floating
    win.orderFrontRegardless()
  }
  func go(_ n: Spot) {
    let now = ProcessInfo.processInfo.systemUptime
    if (seat ?? moving)?.id != n.id { flips = flips.filter { now - $0 < 14 } + [now] }
    settle = seat?.id == n.id ? 0.25 : flips.count >= 4 ? 2.6 : flips.count == 3 ? 1.4 : 0.55
    moving = n
    steadyAt = now
    if let o = seat {
      old = o.id
      prevWas = prev
      if o.id != n.id, !lost(o.id) { prev = o }
    }
    seat = nil
  }
  var prevWas: Spot?
  var poofAt = -9.0
  var poofing: Bool { ProcessInfo.processInfo.systemUptime - poofAt < 0.42 }
  func lost(_ id: Int) -> Bool {
    guard let w = (CGWindowListCopyWindowInfo([.optionIncludingWindow], CGWindowID(id)) as? [[String: Any]])?.first else { return true }
    return !((w[kCGWindowIsOnscreen as String] as? Bool) ?? false)
  }
  func poofOut() {
    guard win.alphaValue == 1, !poofing else { return }
    guard win.occlusionState.contains(.visible) else {
      win.alphaValue = 0
      handV.image = nil
      return
    }
    poofAt = ProcessInfo.processInfo.systemUptime
    js("pet.poof()")
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.085) { [weak self] in self?.handV.image = nil }
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.40) { [weak self] in
      guard let s = self else { return }
      if s.win.alphaValue == 1 { s.win.alphaValue = 0 }
      s.js("pet.unpoof()")
    }
  }
  func waitTick() {
    let now = ProcessInfo.processInfo.systemUptime
    guard let m = moving, ticks % 6 == 0, !poofing else { return }
    if let o = old, win.alphaValue == 1, lost(o) {
      poofOut()
      return
    }
    guard let f = front() else {
      if now - steadyAt > settle {
        moving = nil
        old = nil
        duckAt = 0
        win.alphaValue = 0
        surface()
        upright()
        var o = win.frame.origin
        o.y = area.minY - 11
        win.setFrameOrigin(o)
        js("pet.ground()")
        show()
      }
      return
    }
    if let o = old, f.id == o, win.alphaValue == 1, duckAt == 0 {
      seat = f
      moving = nil
      old = nil
      prev = prevWas
      setF(place(f))
      tuck(f.id)
      return
    }
    if f.id != m.id {
      go(f)
      return
    }
    if f.r != m.r || f.side != m.side {
      moving = f
      steadyAt = now
      return
    }
    if now - steadyAt > settle {
      if win.alphaValue == 0 {
        arrive()
      } else if duckAt == 0 {
        duckAt = now
        js("pet.duck()")
      } else if now - duckAt > 1 {
        arrive()
      }
    }
  }
  var woke = false
  func show() { DispatchQueue.main.asyncAfter(deadline: .now() + 0.14) { [weak self] in self?.win.alphaValue = 1 } }
  func arrive() {
    guard var n = moving else { return }
    moving = nil
    duckAt = 0
    if let f = front() { n = f }
    seat = n
    old = nil
    win.alphaValue = 0
    setF(place(n))
    tuck(n.id)
    let now = ProcessInfo.processInfo.systemUptime
    js("pet.perch(true,\(n.side),\(now - lastSeen > 1200))")
    lastSeen = now
    show()
  }
  func leave() {
    seat = nil
    moving = nil
    old = nil
    surface()
    win.alphaValue = 1
    upright()
    falling = true
    vy = 3
    fallFrom = win.frame.minY
    js("pet.hop()")
  }
  func stay(_ s: Spot, _ f: Spot?) -> Spot? {
    guard let L = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]],
      let main = NSScreen.screens.first
    else { return nil }
    let me = ProcessInfo.processInfo.processIdentifier
    let c = headC
    let face = NSRect(x: c.x - H * 0.26, y: c.y - H * 0.26, width: H * 0.52, height: H * 0.52)
    for w in L {
      guard let b = w[kCGWindowBounds as String] as? [String: CGFloat], let id = w[kCGWindowNumber as String] as? Int,
        (w[kCGWindowOwnerPID as String] as? Int32) != me, (w[kCGWindowLayer as String] as? Int) == 0
      else { continue }
      let r = NSRect(x: b["X"]!, y: main.frame.maxY - b["Y"]! - b["Height"]!, width: b["Width"]!, height: b["Height"]!)
      if id == s.id {
        var n = s
        n.r = r
        if room(n, n.side) < H * 0.45 { return nil }
        if let f = f, f.id != s.id {
          let dx = max(f.r.minX - c.x, 0, c.x - f.r.maxX)
          let dy = max(f.r.minY - c.y, 0, c.y - f.r.maxY)
          if hypot(dx, dy) > 460 { return nil }
        }
        return n
      }
      let q = r.intersection(face)
      if !q.isNull, q.width * q.height > face.width * face.height * 0.12 { return nil }
    }
    return nil
  }
  var hang = false
  var rush: Bool { hang || bubR != nil || (cardsV.map { $0.closing == 0 && !$0.done } ?? false) }
  func perchTick(_ held: Bool = false) {
    let f = front()
    let now = ProcessInfo.processInfo.systemUptime
    if seat == nil || f == nil || f?.id == seat?.id || f?.id != newId {
      newId = f?.id ?? -1
      newAt = now
    }
    if let s = seat, !held, lost(s.id) {
      if poofing { return }
      if back(true) { return }
    }
    let wait = rush ? 0 : App.MOVE
    if let s = seat, let f = f, f.id != s.id, !held, now - newAt > wait {
      newId = -1
      go(f)
      return
    }
    if let s = seat, f?.id != s.id, let n = stay(s, raw()) {
      seat = n
      setF(place(n))
      if !held { tuck(n.id) }
      want = nil
      wantN = 0
      return
    }
    if let s = seat {
      if let n = f, n.id == s.id, n.side == s.side {
        seat = n
        setF(place(n))
        if !held { tuck(n.id) }
        want = nil
        wantN = 0
        return
      }
      if let n = f, n.id != s.id, !lost(s.id), now - newAt <= wait { return }
      wantN += 1
      if wantN > (held ? 12 : 2) {
        wantN = 0
        if let n = f { go(n) } else { leave() }
      }
      return
    }
    if ProcessInfo.processInfo.systemUptime < benched { return }
    guard calm <= 0 else {
      calm -= 1
      return
    }
    if let n = f {
      if want?.id == n.id, want?.r == n.r {
        wantN += 1
      } else {
        want = n
        wantN = 0
      }
      if wantN > 4 {
        wantN = 0
        go(n)
      }
    }
  }
  var bub: NSPanel?, bubV = NSImageView(), bubR: NSRect?, bubScr = NSRect.zero, bubScrAt = 0
  func bubSet(_ o: Any) {
    guard let d = o as? [String: Any], let x = d["x"] as? Double, let y = d["y"] as? Double, let w = d["w"] as? Double,
      let h = d["h"] as? Double, w > 0, h > 0
    else {
      bubR = nil
      bub?.orderOut(nil)
      return
    }
    let p =
      bub
      ?? {
        let p = NSPanel(
          contentRect: NSRect(x: 0, y: 0, width: w, height: h), styleMask: [.borderless, .nonactivatingPanel], backing: .buffered,
          defer: false)
        p.isOpaque = false
        p.backgroundColor = .clear
        p.hasShadow = false
        p.ignoresMouseEvents = true
        p.hidesOnDeactivate = false
        p.level = NSWindow.Level(rawValue: NSWindow.Level.floating.rawValue + 1)
        p.collectionBehavior = win.collectionBehavior
        bubV.imageScaling = .scaleAxesIndependently
        p.contentView = bubV
        bub = p
        return p
      }()
    if let b = d["png"] as? String, let q = Data(base64Encoded: b), let i = NSImage(data: q) {
      i.size = NSSize(width: w, height: h)
      bubV.image = i
    }
    let fresh = bubR == nil
    bubR = NSRect(x: x, y: y, width: w, height: h)
    bubTick()
    if fresh {
      bubScr = .zero
      bubTick()
      p.orderFrontRegardless()
    }
  }
  func bubTick() {
    guard let r = bubR, let p = bub else { return }
    let f = win.frame
    if work || !shown || !win.isVisible || win.alphaValue < 0.5 {
      if p.isVisible { p.orderOut(nil) }
      return
    }
    let v = (win.screen ?? NSScreen.screens.first(where: { $0.frame.intersects(f) }) ?? NSScreen.main!).visibleFrame
    let sc = NSRect(x: v.minX - f.minX, y: f.maxY - v.maxY, width: v.width, height: v.height)
    if sc != bubScr, ticks - bubScrAt >= 6 || bubScr == .zero {
      bubScr = sc
      bubScrAt = ticks
      js("pet.scr(\(sc.minX),\(sc.minY),\(sc.maxX),\(sc.maxY))")
    }
    var o = NSPoint(x: f.minX + r.minX, y: f.maxY - r.maxY)
    o.x = min(max(o.x, v.minX), v.maxX - r.width)
    o.y = min(max(o.y, v.minY), v.maxY - r.height)
    let n = NSRect(origin: o, size: r.size)
    if p.frame != n { p.setFrame(n, display: true) }
    if !p.isVisible { p.orderFrontRegardless() }
  }
  func js(_ s: String) { web.evaluateJavaScript("window.pet&&(" + s + ")", completionHandler: nil) }
  var hotTill = 0.0
  var tickNow: Double { ProcessInfo.processInfo.systemUptime }
  func tick() {
    ticks += 1
    bubTick()
    if ducks.onTap == nil { ducks.onTap = { [weak self] x, y in self?.js("pet.duckTap(\(x),\(y))") } }
    ducks.tick(win, work)
    if work {
      if ticks % 30 == 15 { cmds() }
      if NSEvent.pressedMouseButtons & 1 == 1 || ticks % (tickNow < hotTill ? 3 : 12) == 0 {
        let o = chipOn
        chipTick()
        if chipOn != o { hotTill = tickNow + 1.2 }
      }
      return
    }
    if ticks % 30 == 0, moving == nil, win.alphaValue == 1 {
      let v = win.occlusionState.contains(.visible)
      if v != shown {
        shown = v
        js("pet.awake(\(v))")
      }
    }
    if !shown {
      if ticks % 30 == 15 { cmds() }
      if ticks % 4 == 0, seat != nil, !NSScreen.screens.contains(where: { $0.frame.intersects(win.frame) }) { perchTick() }
      return
    }
    let m = NSEvent.mouseLocation
    var f = win.frame
    if drag {
      win.setFrameOrigin(NSPoint(x: m.x - off.x, y: m.y - off.y))
      let t = ProcessInfo.processInfo.systemUptime
      if !shook, t > shakeCool, shake.feed(win.frame.minX, t, max(60, H * 0.32)) {
        shook = true
        js("pet.dizzy(true)")
      }
      if NSEvent.pressedMouseButtons & 1 == 0 { drop() }
      return
    }
    if falling {
      vy -= 0.9
      f.origin.y += vy
      if f.origin.y <= area.minY - 11 {
        f.origin.y = area.minY - 11
        falling = false
        js("pet.landed(\(fallFrom - f.origin.y))")
        ud.set(Double(f.origin.x), forKey: "x")
      }
      win.setFrameOrigin(f.origin)
      return
    }
    if moving != nil {
      waitTick()
      if ticks % 30 == 15 { cmds() }
      return
    }
    if seat != nil, ticks % 60 == 0 { lastSeen = ProcessInfo.processInfo.systemUptime }
    if let s = seat, ticks % 2 == 0, win.alphaValue == 1, !poofing, lost(s.id) { poofOut() }
    if poofing { return }
    let held = seat != nil && NSEvent.pressedMouseButtons & 1 == 1
    let fast = held || tickNow < hotTill
    if held || ticks % (fast ? 3 : 12) == 0 {
      let was = win.frame
      let ws = seat?.id
      perchTick(held)
      if win.frame != was || seat?.id != ws || wantN > 0 { hotTill = tickNow + 1.2 }
    }
    if NSEvent.pressedMouseButtons & 1 == 1, ticks % 2 == 0 {
      let c = NSPasteboard(name: .drag).changeCount
      if c != dragN, f.insetBy(dx: -60, dy: -60).contains(m) {
        if win.ignoresMouseEvents { win.ignoresMouseEvents = false }
        if !dragNear { dragNear = true }
      }
    } else if NSEvent.pressedMouseButtons & 1 == 0 {
      dragN = NSPasteboard(name: .drag).changeCount
      dragNear = false
    }
    if dragNear { return }
    if ticks % 6 == 0 {
      if f.contains(m), NSEvent.pressedMouseButtons & 1 == 1 {
        win.ignoresMouseEvents = false
      } else if f.contains(m) {
        web.evaluateJavaScript("window.pet?pet.hit(\(m.x - f.minX),\(f.maxY - m.y)):false") { [weak self] r, _ in
          guard let s = self, !s.drag else { return }
          let q = NSPoint(x: m.x - f.minX, y: f.maxY - m.y)
          s.win.ignoresMouseEvents = !((r as? Bool) ?? false) && !s.slipRects.contains { $0.1.contains(q) }
        }
      } else {
        win.ignoresMouseEvents = true
      }
    }
    if ticks % 8 == 0, m != lastM {
      lastM = m
      let c = headC
      js("pet.look(\((m.x - c.x) / 520),\((m.y - c.y) / 420))")
    }
    if ticks % 30 == 15 { cmds() }
  }
  var dragN = NSPasteboard(name: .drag).changeCount, dragNear = false
  var playing = false, playCap = 360.0, soonAt = 0.0
  var forceNap: Bool? = nil
  var doing = "", smoking = false, asleep = false, smokeOff = 0.0
  var glass: NSPanel?
  var alive = ProcessInfo.processInfo.systemUptime
  func revive() {
    if work {
      alive = ProcessInfo.processInfo.systemUptime
      return
    }
    let now = ProcessInfo.processInfo.systemUptime
    if !shown || win.alphaValue < 0.5 {
      alive = now
      return
    }
    if now - alive > 12 {
      alive = now
      smoking = false
      asleep = false
      web.reload()
    }
  }
  func crack() {
    let f = win.frame
    let S = NSSize(width: 760, height: 600)
    let r = NSRect(x: f.midX - S.width / 2, y: f.midY - S.height / 2 + f.height * 0.06, width: S.width, height: S.height)
    let p =
      glass
      ?? {
        let p = NSPanel(contentRect: r, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        p.isOpaque = false
        p.backgroundColor = .clear
        p.hasShadow = false
        p.ignoresMouseEvents = true
        p.level = .floating
        p.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
        p.contentView = NSView()
        p.contentView!.wantsLayer = true
        glass = p
        return p
      }()
    p.setFrame(r, display: true)
    let L = p.contentView!.layer!
    L.sublayers?.forEach { $0.removeFromSuperlayer() }
    let c = CGPoint(x: S.width / 2, y: S.height / 2)
    let path = CGMutablePath()
    let n = 13
    var spokes: [[CGPoint]] = []
    for i in 0..<n {
      var a = CGFloat(i) / CGFloat(n) * 2 * .pi + .random(in: -0.16...0.16)
      var pt = c
      var s = [c]
      let far = CGFloat.random(in: 150...290)
      path.move(to: c)
      var d: CGFloat = 0
      while d < far {
        let st = CGFloat.random(in: 26...58)
        d += st
        a += .random(in: -0.20...0.20)
        pt = CGPoint(x: pt.x + cos(a) * st, y: pt.y + sin(a) * st)
        path.addLine(to: pt)
        s.append(pt)
        if .random(in: 0...1) < 0.28 {
          let b = a + (Bool.random() ? 0.7 : -0.7)
          let e = CGFloat.random(in: 18...52)
          path.addLine(to: CGPoint(x: pt.x + cos(b) * e, y: pt.y + sin(b) * e))
          path.move(to: pt)
        }
      }
      spokes.append(s)
    }
    for ring in [1, 2, 3] {
      for i in 0..<n where .random(in: 0...1) < (ring == 1 ? 0.95 : 0.55) {
        let a = spokes[i]
        let b = spokes[(i + 1) % n]
        if a.count > ring, b.count > ring {
          path.move(to: a[ring])
          path.addLine(to: b[ring])
        }
      }
    }
    for (w, col, dx) in [(3.2, NSColor(white: 0.12, alpha: 0.55), 1.2), (1.5, NSColor(white: 1, alpha: 0.95), 0.0)]
      as [(CGFloat, NSColor, CGFloat)]
    {
      let s = CAShapeLayer()
      s.path = path
      s.strokeColor = col.cgColor
      s.fillColor = nil
      s.lineWidth = w
      s.lineJoin = .miter
      s.position = CGPoint(x: dx, y: -dx)
      L.addSublayer(s)
    }
    p.alphaValue = 1
    p.orderFrontRegardless()
    DispatchQueue.main.asyncAfter(deadline: .now() + 1.1) {
      NSAnimationContext.runAnimationGroup(
        {
          $0.duration = 0.5
          p.animator().alphaValue = 0
        }, completionHandler: { if p.alphaValue < 0.05 { p.orderOut(nil) } })
    }
  }
  lazy var radio: Radio = {
    let r = Radio(Bundle.main.url(forResource: "stations", withExtension: "json"))
    r.title = tr("世界角落 FM")
    r.tell = { [weak self] o in
      guard let s = self, let d = try? JSONSerialization.data(withJSONObject: o), let t = String(data: d, encoding: .utf8) else { return }
      s.fmOn = o["on"] as? Bool ?? false
      s.js("pet.fm(\(t))")
    }
    return r
  }()
  var fmOn = false, gazeT = 0.0, gazeAt = 0.0
  var fmSoon: DispatchWorkItem?
  func fmVol(_ v: Float) {
    radio.vol = v
    js("pet.vol(\(radio.vol))")
  }
  func fmGo(_ a: String) {
    if let w = fmSoon {
      w.cancel()
      fmSoon = nil
      if a == "off" || a == "on" { return }
    }
    if a != "off", !fmOn, !ud.bool(forKey: "fmHello") {
      ud.set(true, forKey: "fmHello")
      if asleep { forceNap = nil }
      js("pet.hello('你听，这是世界某个角落，此刻的声音。',8600)")
      let w = DispatchWorkItem { [weak self] in
        self?.fmSoon = nil
        self?.radio.go(a)
      }
      fmSoon = w
      DispatchQueue.main.asyncAfter(deadline: .now() + 7.8, execute: w)
    } else {
      radio.go(a)
    }
  }
  @objc func doFm(_ s: NSMenuItem) { fmGo(fmOn ? "off" : "on") }
  var touchAt = 0.0
  func tell(_ t: String, _ soft: Bool, _ still: @escaping () -> Bool) {
    if work {
      run("knock \(soft ? 1 : 2) " + t)
      return
    }
    let at = ProcessInfo.processInfo.systemUptime
    let line = tr("到点啦") + (lang == "en" ? ", " : lang == "ja" ? "、" : "，") + t
    if asleep {
      asleep = false
      js("pet.sleep(false)")
    }
    if !nodQ.isEmpty {
      dueQ.append(line)
      return
    }
    dueRaise(line)
  }
  var meet = -1, meetAt = 0.0, lessons: [(String, String)] = []
  func hello(_ t: String) {
    if asleep {
      asleep = false
      js("pet.sleep(false)")
    }
    let q = String(data: try! JSONEncoder().encode([t]), encoding: .utf8)!
    js("pet.say(\(q)[0])")
    meetAt = tickNow
  }
  func teach(_ k: String, _ t: String) {
    guard !ud.bool(forKey: "noteach"), !ud.bool(forKey: "taught-" + k), !lessons.contains(where: { $0.0 == k }) else { return }
    lessons.append((k, t))
  }
  func learned(_ k: String) {
    lessons.removeAll { $0.0 == k }
    if !ud.bool(forKey: "noteach") { ud.set(true, forKey: "taught-" + k) }
  }
  static var paneOS: (Int, Int) {
    let v = ProcessInfo.processInfo.operatingSystemVersion
    return (v.majorVersion, v.minorVersion)
  }
  static var paneName: String {
    let (a, b) = paneOS
    return a > 27 || (a == 27 && b >= 3) ? "系统与 App 保护覆盖" : a == 27 ? "设备控制和数据访问" : "辅助功能"
  }
  static var paneURL: String {
    let (a, b) = paneOS
    return a > 27 || (a == 27 && b >= 3)
      ? "x-apple.systempreferences:com.apple.settings.PrivacySecurity.extension?Privacy_Accessibility"
      : "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility"
  }
  static let BUILD: String = {
    let i = Bundle.main.infoDictionary ?? [:]
    let m =
      (Bundle.main.executableURL.flatMap { try? FileManager.default.attributesOfItem(atPath: $0.path)[.modificationDate] as? Date })?
      .timeIntervalSince1970 ?? 0
    return "\(i["CFBundleShortVersionString"] ?? "")(\(i["CFBundleVersion"] ?? ""))@\(Int(m))"
  }()
  func axLost() -> Bool {
    if trusted {
      ud.set(App.BUILD, forKey: "axVer")
      return false
    }
    guard ud.bool(forKey: "door"), ud.string(forKey: "axAsk") != App.BUILD else { return false }
    if let v = ud.string(forKey: "axVer") {
      guard v != App.BUILD else { return false }
    } else if ud.string(forKey: "axAsk") != nil {
      return false
    }
    ud.set(App.BUILD, forKey: "axAsk")
    return true
  }
  func meetTick() {
    guard !work, !drag, !falling, moving == nil else { return }
    let t = tickNow - meetAt
    switch meet {
    case 0:
      if t > 2 {
        meet = 1
        hello("嗨，我是 Sill。")
      }
    case 1:
      if t > 4 {
        meet = 2
        hello("你复制的，我替你记着。")
      }
    case 2:
      if t > 3.5 {
        hello("都只待在这台电脑里。")
        ud.set(true, forKey: "met")
        meet = trusted ? -1 : 3
      }
    case 3:
      if t > 4 {
        meet = 4
        hello("想让我帮你贴，开一下门？")
      }
    case 4:
      if t > 3 {
        meet = 5
        ud.set(true, forKey: "door")
        ask()
        DispatchQueue.main.asyncAfter(deadline: .now() + 1.2) { [weak self] in
          if let me = self, !me.trusted, let u = URL(string: App.paneURL) {
            NSWorkspace.shared.open(u)
            me.hello(me.tr("去「{}」里把我打开").replacingOccurrences(of: "{}", with: me.tr(App.paneName)))
          }
        }
        meetAt = tickNow
      }
    case 5:
      if trusted {
        meet = -1
        ud.set(App.BUILD, forKey: "axVer")
        hello("好啦。")
      } else if t > 180 {
        meet = -1
      }
    case 6:
      if t > 2 {
        meet = 7
        hello("换了新版本，系统不认得我了")
      }
    case 7:
      if t > 3.5 {
        meet = 5
        if let u = URL(string: App.paneURL) { NSWorkspace.shared.open(u) }
        hello(tr("去「{}」里把旧的我删掉，再加回来").replacingOccurrences(of: "{}", with: tr(App.paneName)))
        meetAt = tickNow
      }
    default:
      if let l = lessons.first, t > 5, cardsV == nil {
        learned(l.0)
        hello(l.1)
      }
    }
  }
  func loud(_ o: Mates.One) -> Bool { App.ALLMATES || o.app == "Codex" }
  static let ALLMATES = true
  let mates = Mates()
  var waving = Set<String>()
  let ducks = Ducks()
  var duckN: Int?
  let nod = Nod()
  var nodQ: [Nod.Ask] = [], nodUp = 0, nodMk: [Int: Nod.Ask] = [:], dueQ: [String] = [], dueUp: String?
  static let NODGIVE = 120.0, NODHERE = 30.0
  var nodSeen = 0.0
  func nodOn() {
    nod.onAsk = { [weak self] a in self?.nodIn(a) }
    nod.onGone = { [weak self] i in self?.nodOut(i) }
    if !nod.start() {}
    if let o = try? String(contentsOf: Nod.hook, encoding: .utf8), o != Nod.SCRIPT {
      try? Nod.SCRIPT.write(to: Nod.hook, atomically: true, encoding: .utf8)
      chmod(Nod.hook.path, 0o700)
    }
  }
  func nodIn(_ a: Nod.Ask) {
    if work || !shown {
      nod.answer(a.id, a.app == "claude" ? "pass" : "drop")
      return
    }
    if nodQ.isEmpty, let d = dueUp {
      dueQ.insert(d, at: 0)
      dueUp = nil
    }
    nodQ.append(a)
    if nodQ.count == 1 { nodShow() }
  }
  func nodShow() {
    guard let a = nodQ.first else {
      if dueUp == nil, !dueQ.isEmpty { dueRaise(dueQ.removeFirst()) }
      return
    }
    guard nodUp != a.id, let d = try? JSONEncoder().encode([a.text]), let q = String(data: d, encoding: .utf8) else { return }
    nodUp = a.id
    nodSeen = 0
    js("pet.knock(\(q)[0],1,false,'批准',\(a.id))")
    nodWait(a)
  }
  func nodWait(_ a: Nod.Ask) {
    DispatchQueue.main.asyncAfter(deadline: .now() + 1) { [weak self] in
      guard let s = self, s.nodUp == a.id else { return }
      if CGEventSource.secondsSinceLastEventType(.hidSystemState, eventType: CGEventType(rawValue: ~0)!) < App.NODHERE { s.nodSeen += 1 }
      if s.nodSeen >= App.NODGIVE { s.nodGive(a) } else { s.nodWait(a) }
    }
  }
  func nodGive(_ a: Nod.Ask) {
    nodUp = 0
    js("pet.nodOff(\(a.id))")
    if a.app == "claude" { nod.answer(a.id, "pass") }
    nodQ.removeAll { $0.id == a.id }
    nodMk[a.id] = a
    js("pet.nodMark(\(a.id),true)")
    nodNext()
  }
  func nodNext() { DispatchQueue.main.asyncAfter(deadline: .now() + 1.4) { [weak self] in self?.nodShow() } }
  func nodOut(_ i: Int) {
    if nodMk.removeValue(forKey: i) != nil { js("pet.nodMark(\(i),false)") }
    let was = nodQ.first?.id == i
    nodQ.removeAll { $0.id == i }
    guard was else { return }
    if nodUp == i {
      nodUp = 0
      js("pet.nodOff(\(i))")
    }
    nodNext()
  }
  func nodTap(_ k: String, _ i: Int) {
    guard let a = nodQ.first(where: { $0.id == i }) else { return }
    let name = Nod.NAMES[a.app] ?? ""
    if a.app == "claude", k != "窗", nod.let_go(i) {
      bring(a.pid, name)
    } else if a.app == "claude" || k == "窗" {
      nod.answer(i, k == "是" ? "allow" : k == "否" ? "deny" : "pass")
      if k == "窗" { bring(a.pid, name) }
    } else {
      DispatchQueue.global(qos: .userInitiated).async { [weak self] in
        let r = Nod.press(a, k == "是")
        DispatchQueue.main.async { if r != nil { self?.bring(a.pid, name) } }
      }
    }
    nodQ.removeAll { $0.id == i }
    if nodUp == i { nodUp = 0 }
    nodNext()
  }
  func nodMarkTap(_ i: Int) { if let a = nodMk[i] { bring(a.pid, Nod.NAMES[a.app] ?? "") } }
  func dueRaise(_ line: String) {
    dueUp = line
    let q = String(data: try! JSONEncoder().encode([line]), encoding: .utf8)!
    js("pet.knock(\(q)[0],1,true,'到点')")
  }
  @objc func doNod() {
    let on = !ud.bool(forKey: "nod")
    let E = Nod.plan(on)
    if on {
      let a = NSAlert()
      a.messageText = tr("替我点头")
      a.informativeText = tr(E.isEmpty ? "钩子已经装好了" : "开了以后，这几个文件要改：")
      if !E.isEmpty {
        let v = NSTextView(frame: NSRect(x: 0, y: 0, width: 560, height: 300))
        v.string = Nod.diff(E)
        v.isEditable = false
        v.font = .monospacedSystemFont(ofSize: 10.5, weight: .regular)
        let sc = NSScrollView(frame: v.frame)
        sc.documentView = v
        sc.hasVerticalScroller = true
        sc.hasHorizontalScroller = true
        v.isHorizontallyResizable = true
        v.textContainer?.widthTracksTextView = false
        v.textContainer?.containerSize = NSSize(width: 4000, height: CGFloat.greatestFiniteMagnitude)
        a.accessoryView = sc
      }
      a.addButton(withTitle: tr("好"))
      a.addButton(withTitle: tr("取消"))
      NSApp.activate(ignoringOtherApps: true)
      guard a.runModal() == .alertFirstButtonReturn else { return }
    }
    if let e = Nod.apply(E) {
      let a = NSAlert()
      a.messageText = tr("没改成")
      a.informativeText = e
      a.runModal()
      return
    }
    ud.set(on, forKey: "nod")
    if on {
      nodOn()
    } else {
      nod.stop()
      for i in nodMk.keys { js("pet.nodMark(\(i),false)") }
      nodMk = [:]
    }
  }
  func mate(_ home: String) -> (String, Bool, Mates.One?) {
    let c = ud.string(forKey: "mate") ?? "auto"
    if c == "off" { return ("", false, nil) }
    if mates.onDone == nil { mates.onDone = { [weak self] o, s in self?.mateBack(o, s) } }
    mates.tick()
    wave(c)
    if c == "auto", !home.isEmpty { return (home, true, nil) }
    let L = mates.list
    let o = c == "auto" ? L.first { $0.on && loud($0) } : L.first { $0.id == c && $0.on }
    return (o?.kind ?? "", o != nil, o)
  }
  func flock(_ c: Mates.One?) -> Int {
    guard let c = c else { return 0 }
    let key = { (s: String) in s.hasSuffix("/") && s.count > 1 ? String(s.dropLast()) : s }
    let a = key(c.dir)
    return mates.list.filter { x in
      guard x.bg, x.on, x.id != c.id || x.app != c.app else { return false }
      let b = key(x.dir)
      if a.isEmpty || b.isEmpty { return x.app == c.app }
      return b == a || b.hasPrefix(a == "/" ? a : a + "/")
    }.count
  }
  func mateBack(_ o: Mates.One, _ s: Double) {
    let c = ud.string(forKey: "mate") ?? "auto"
    guard c != "off", s > 20 || o.bad, !work, !asleep else { return }
    if o.id == c || c == "auto" && loud(o) {
      if smoking {
        smoking = false
        js("pet.busy(false)")
      }
      js("pet.done(\(!o.bad))")
    } else if loud(o), let d = try? JSONEncoder().encode([Mates.call(o) + App.T(o.bad ? "，摔了" : "，好了")]),
      let q = String(data: d, encoding: .utf8)
    {
      js("pet.say(\(q)[0])")
    }
  }
  func fetch() {
    guard let o = mates.list.first(where: { waving.contains($0.id) }) else { return }
    bring(o.pid, o.app)
  }
  func bring(_ pid: Int32?, _ app: String) {
    let A = NSWorkspace.shared.runningApplications.filter { $0.activationPolicy == .regular }
    let by = { (N: [String]) in N.lazy.compactMap { n in A.first { $0.localizedName == n } }.first }
    var a: NSRunningApplication?
    if var p = pid {
      for _ in 0..<12 {
        if let x = A.first(where: { $0.processIdentifier == p }) {
          a = x
          break
        }
        var i = kinfo_proc()
        var n = MemoryLayout<kinfo_proc>.stride
        var m: [Int32] = [CTL_KERN, KERN_PROC, KERN_PROC_PID, p]
        guard sysctl(&m, 4, &i, &n, nil, 0) == 0, i.kp_eproc.e_ppid > 1 else { break }
        p = i.kp_eproc.e_ppid
      }
    }
    (a ?? by(["Codex": ["Codex", "ChatGPT"], "KiroCrew": ["Kiro Crew", "KiroCrew"], "Kiro": ["Kiro", "Kiro Crew"]][app] ?? [])
      ?? by(["Ghostty", "iTerm2", "Terminal", "WezTerm", "Warp", "kitty", "Alacritty"]))?.activate()
  }
  func wave(_ c: String) {
    if !nodQ.isEmpty { return }
    let W = mates.list.filter { $0.wait && ($0.id == c || App.ALLMATES || $0.app != "Claude Code") }
    let n = Set(W.map { $0.id })
    if let o = W.first(where: { !waving.contains($0.id) }), !work, let d = try? JSONEncoder().encode([Mates.call(o) + App.T("，等你点头")]),
      let q = String(data: d, encoding: .utf8)
    {
      js("pet.knock(\(q)[0],1,false,'点头')")
    } else if n.isEmpty, !waving.isEmpty {
      js("pet.knock(null)")
    }
    waving = n
  }
  @objc func doMate(_ s: NSMenuItem) { ud.set(s.key, forKey: "mate") }
  func mateMenu(_ m: NSMenu) {
    let c = ud.string(forKey: "mate") ?? "auto"
    func row(_ t: String, _ k: String, _ on: Bool = false) {
      let i = NSMenuItem(title: (on ? "● " : "") + t, action: #selector(doMate), keyEquivalent: "")
      i.target = self
      i.representedObject = k
      i.state = k == c ? .on : .off
      m.addItem(i)
    }
    let now = Date()
    let all = mates.list
    let pin = c == "auto" || c == "off" ? nil : all.first { $0.id == c }
    let L = all.filter { !$0.bg && $0.id != pin?.id && ($0.on || now.timeIntervalSince($0.seen) < Mates.LIVE) }
    func title(_ o: Mates.One) -> String { Mates.call(o) + (o.wait ? "  ✋" : "") }
    if let o = pin {
      row(title(o) + "  · " + o.app, o.id, o.on)
      m.addItem(.separator())
    }
    row("谁在忙就陪谁", "auto")
    for a in Mates.APPS {
      let G = L.filter { $0.app == a }
      if G.isEmpty { continue }
      m.addItem(.separator())
      let h = NSMenuItem(title: a, action: nil, keyEquivalent: "")
      h.isEnabled = false
      m.addItem(h)
      for o in G.prefix(3) { row(title(o), o.id, o.on) }
      if G.count > 3 {
        let x = NSMenuItem(title: "更多…", action: nil, keyEquivalent: "")
        let s = NSMenu()
        x.submenu = s
        m.addItem(x)
        for o in G.dropFirst(3) {
          let i = NSMenuItem(title: (o.on ? "● " : "") + title(o), action: #selector(doMate), keyEquivalent: "")
          i.target = self
          i.representedObject = o.id
          s.addItem(i)
        }
      }
    }
    m.addItem(.separator())
    row("谁也不陪", "off")
    m.addItem(.separator())
    let k = NSMenuItem(title: "替我点头", action: #selector(doNod), keyEquivalent: "")
    k.target = self
    k.state = ud.bool(forKey: "nod") ? .on : .off
    m.addItem(k)
  }
  func soon() {
    let n = ProcessInfo.processInfo.systemUptime
    guard n - soonAt > 20 else { return }
    soonAt = n
    let now = Date()
    let m =
      (notes?.P ?? []).compactMap { p in p.n.ok != false && !p.n.rang ? p.n.at : nil }.filter { $0 > now }.min().map {
        $0.timeIntervalSince(now) / 60
      } ?? 9999
    js("pet.soon(\(Int(m * 10)) / 10,\(mates.list.contains { $0.on && (App.ALLMATES || $0.app != "Claude Code") }))")
  }
  func cmds() {
    revive()
    watch()
    meetTick()
    let bu = HOME.appendingPathComponent("Library/Application Support/Sill/agent")
    let at = (try? FileManager.default.attributesOfItem(atPath: bu.path)[.modificationDate]) as? Date
    let w2 =
      at.map { Date().timeIntervalSince($0) < 900 } == true
      ? ((try? String(contentsOf: bu, encoding: .utf8)) ?? "").trimmingCharacters(in: .whitespacesAndNewlines) : ""
    let wp = w2.split(separator: " ")
    let w = wp.first.map(String.init) ?? ""
    let d0 = ["", "0"].contains(w) ? "" : ["read", "write", "find", "agent"].contains(w) ? w : "run"
    let (d, b, o) = mate(d0)
    let dn = !d0.isEmpty && wp.count > 1 ? Int(wp[1]) ?? flock(o) : flock(o)
    if dn != duckN {
      duckN = dn
      js("pet.ducks(\(dn))")
    }
    if b != smoking || d != doing {
      if smoking, !b { smokeOff = ProcessInfo.processInfo.systemUptime }
      smoking = b
      doing = d
      js("pet.busy('\(d)')")
    }
    do {
      let i = CGEventSource.secondsSinceLastEventType(.hidSystemState, eventType: CGEventType(rawValue: ~0)!)
      let n = ProcessInfo.processInfo.systemUptime
      let dt = min(5, n - gazeAt)
      gazeAt = n
      if i > 300 || fmOn { gazeT = 0 } else { gazeT += dt }
      if gazeT > 3000, !work, !asleep, !drag {
        gazeT = 0
        js("pet.poke()")
      }
    }
    let idle = CGEventSource.secondsSinceLastEventType(.hidSystemState, eventType: CGEventType(rawValue: ~0)!)
    let nap = ud.object(forKey: "nap") as? Double ?? 600
    if fmOn, idle > 10800 { fmGo("off") }
    soon()
    if !asleep { js("pet.idle(\(Int(idle * 10)) / 10)") }
    let z =
      forceNap
      ?? (idle > (playing ? max(nap, playCap) : nap) && !smoking && !fmOn && meet < 0
        && ProcessInfo.processInfo.systemUptime - smokeOff > 25 && !drag && !falling && moving == nil)
    if z != asleep {
      asleep = z
      js("pet.sleep(\(z))")
    }
  }
  func run(_ l: String) {
    let p = l.split(separator: " ", maxSplits: 1).map(String.init)
    guard let k = p.first else { return }
    let a = p.count > 1 ? p[1] : ""
    let q = String(data: try! JSONEncoder().encode([a]), encoding: .utf8)! + "[0]"
    switch k {
    case "say": js("pet.say(\(q))")
    case "act": js("pet.act(\(q))")
    case "wear": js("pet.wear(\(q))")
    case "go": js("pet.go(\(Double(a) ?? 200))")
    case "rec":
      let v = a.split(separator: " ", maxSplits: 1)
      if v.count == 2, let n = Double(v[0]), let t = String(data: try! JSONEncoder().encode([String(v[1])]), encoding: .utf8) {
        js("pet.rec(\(n),\(t)[0])")
      }
    case "perch":
      ud.set(a != "0", forKey: "perch")
      calm = 0
      if !perchOn, seat != nil { leave() }
    case "ducks": js("pet.ducks(\(Int(a) ?? -1))")
    case "quack": js("pet.duckQuack(\(a != "0"))")
    case "slap": slap()
    case "peek":
      calm = 60
      seat = nil
      let sd = Int(a) ?? 0
      let f = win.frame
      let w = H * 1.24
      let z = sd == 0 ? NSSize(width: w, height: H) : NSSize(width: H, height: w)
      setF(NSRect(origin: f.origin, size: z))
      js("pet.perch(\(a != "no"),\(Int(a) ?? 0))")
    case "mute":
      ud.set(a != "0", forKey: "mute")
      js("pet.mute(\(a != "0"))")
    case "knock" where work:
      let v = a.split(separator: " ", maxSplits: 1).map(String.init)
      chipShout = String((v.first.flatMap(Int.init) != nil ? v.dropFirst().first ?? "" : a).prefix(12))
      chipShoutTill = tickNow + 20
      chipTick(true)
      chipV?.twitch()
    case "chip": chipTap()
    case "over":
      chipV?.over = a != "0"
      chipTick()
    case "work": setWork(a != "0")
    case "knock":
      let v = a.split(separator: " ", maxSplits: 1).map(String.init)
      let lv = v.first.flatMap(Int.init)
      let t = lv == nil ? a : (v.count > 1 ? v[1] : "有情况！")
      js(
        a == "off"
          ? "pet.knock(null)"
          : "pet.knock(\(String(data: try! JSONEncoder().encode([t.isEmpty ? "有情况！" : t]), encoding: .utf8)!)[0],\(max(1, min(3, lv ?? 1))))"
      )
    case "nap": if let n = Double(a), n > 1 { ud.set(n, forKey: "nap") } else { forceNap = a == "1" ? true : a == "0" ? false : nil }
    case "lang":
      if App.LANGS.values.contains(a) {
        ud.set(a, forKey: "lang")
        js("pet.lang('\(lang)')")
      }
    case "fm":
      if a == "poke" { js("pet.poke()") } else if a == "hello0" { ud.removeObject(forKey: "fmHello") } else { fmGo(a.isEmpty ? "spin" : a) }
    case "knit": js("pet.knit()")
    case "smile": js("pet.smile()")
    case "kiss": js("pet.kiss()")
    case "done":
      if smoking {
        smoking = false
        js("pet.busy(false)")
      }
      js("pet.done(true)")
    case "fail":
      if smoking {
        smoking = false
        js("pet.busy(false)")
      }
      js("pet.done(false)")
    case "style":
      if LOOKS.contains(a) {
        ud.set(a, forKey: "look")
        js("pet.style(\(q))")
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.4) { [weak self] in self?.notes?.restyle() }
      }
    case "frames":
      if FRAMES.contains(a) {
        ud.set(a, forKey: "frames")
        js("pet.frames(\(q))")
      }
    case "tap": js("pet.tap()")
    case "hug": js("pet.hug(\(a == "1"))")
    case "look":
      let v = a.split(separator: " ")
      if v.count == 2, let x = Double(v[0]), let y = Double(v[1]) { js("pet.look(\(x),\(y))") }
    case "guest": if let c = App.guestCode(a) { js("pet.guest('\(c)')") }
    case "head":
      if HEADS.contains(a) || a == "客人" && ud.string(forKey: "guest") != nil
        || a.hasPrefix("摇:") && rolled.contains(Int(a.dropFirst(2)) ?? -1)
      {
        if cardsV?.choose != nil {
          cardsV?.choose = nil
          fold()
        }
        ud.set(a, forKey: "head")
        js("pet.head(\(q))")
      }
    case "roll": js("pet.roll()")
    case "note":
      notes?.add(
        a.replacingOccurrences(of: "⏎", with: "\n"), NSPoint(x: area.maxX - 160, y: area.maxY - 130 - CGFloat(notes!.P.count % 6) * 90),
        tint: 2, ok: true)
    case "crisp": ud.set(a != "0", forKey: "crisp")
    case "voice":
      if ["清脆", "少年", "慵懒", "低沉"].contains(a) {
        ud.set(a, forKey: "voice")
        js("pet.voice('\(a)',true)")
      }
    case "name": ud.set(String(a.prefix(12)), forKey: "name")
    case "tell": tell(a, false) { true }
    case "due":
      if a == "0" || a == "1" {
        ud.set(a != "0", forKey: "due")
      } else if let d = When.due(a.replacingOccurrences(of: "⏎", with: "\n")) {
        notes?.ask(d, headC, H)
      }
    case "slips":
      ud.set(a != "0", forKey: "slips")
      if a == "0" { doBurn() }
    default: break
    }
  }
  var slips: [Slip] = [], slipRects: [(Int, NSRect)] = [], slipN = 0
  var seenPB: Int = {
    let n = NSPasteboard.general.changeCount
    let k = UserDefaults.standard.object(forKey: "pb") as? Int ?? n
    return k <= n && n - k < 50 ? k : n
  }()
  { didSet { UserDefaults.standard.set(seenPB, forKey: "pb") } }
  var emptyAt = 0.0
  var slipsOn: Bool { ud.object(forKey: "slips") == nil || ud.bool(forKey: "slips") }
  func outItem(_ s: Slip) -> NSPasteboardItem {
    let i = NSPasteboardItem()
    if s.kind == "file" || s.types[.fileURL] != nil {
      if let d = s.types[.fileURL] {
        if let u = realFile(d) { i.setString(u.absoluteString, forType: .fileURL) } else { i.setData(d, forType: .fileURL) }
      }
      return i
    }
    if s.kind == "img" {
      let d = s.types[.png] ?? s.types[.tiff].flatMap { NSBitmapImageRep(data: $0)?.representation(using: .png, properties: [:]) }
      if let d = d {
        let dir = FileManager.default.temporaryDirectory.appendingPathComponent("sill-out")
        try? FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true)
        let u = dir.appendingPathComponent("图-\(s.id).png")
        try? d.write(to: u)
        i.setString(u.absoluteString, forType: .fileURL)
        i.setData(d, forType: .png)
      }
      return i
    }
    if let t = s.types[.string].flatMap({ String(data: $0, encoding: .utf8) }) {
      i.setString(t, forType: .string)
      if s.kind == "url" { i.setString(t, forType: .URL) }
    }
    return i
  }
  func item(_ s: Slip) -> NSPasteboardItem {
    if s.types[.fileURL] != nil { return outItem(s) }
    let i = NSPasteboardItem()
    for (t, d) in s.types { i.setData(d, forType: t) }
    return i
  }
  func realFile(_ d: Data) -> URL? {
    guard let t = String(data: d, encoding: .utf8), let u0 = URL(string: t.trimmingCharacters(in: CharacterSet(charactersIn: "\0\n ")))
    else { return nil }
    let u = ((u0 as NSURL).filePathURL ?? u0).standardizedFileURL
    guard
      ["/Library/Containers/", "/Library/Group Containers/", "/Library/Caches/", "/private/var/", "/var/folders/"].contains(where: {
        u.path.contains($0)
      })
    else { return u }
    let dir = FileManager.default.temporaryDirectory.appendingPathComponent("sill-out")
    let q = dir.appendingPathComponent(u.lastPathComponent)
    if u.deletingLastPathComponent().path == dir.standardizedFileURL.path { return u }
    try? FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true)
    try? FileManager.default.removeItem(at: q)
    return (try? FileManager.default.copyItem(at: u, to: q)) == nil ? u : q
  }
  func ghost(_ s: Slip, _ z: NSSize) -> NSImage {
    NSImage(size: z, flipped: false) { r in
      let b = NSBezierPath(roundedRect: r.insetBy(dx: 1.5, dy: 1.5), xRadius: 3, yRadius: 3)
      NSColor(red: 1, green: 0.98, blue: 0.94, alpha: 1).setFill()
      b.fill()
      NSColor(red: 0.29, green: 0.165, blue: 0.133, alpha: 1).setStroke()
      b.lineWidth = 1.6
      b.stroke()
      (s.label as NSString).draw(
        in: r.insetBy(dx: 7, dy: 4),
        withAttributes: [
          .font: NSFont.systemFont(ofSize: 11, weight: .bold), .foregroundColor: NSColor(red: 0.29, green: 0.165, blue: 0.133, alpha: 1),
        ])
      return true
    }
  }
  func give(_ id: Int) {
    guard let s = slips.first(where: { $0.id == id }) else { return }
    let pb = NSPasteboard.general
    pb.clearContents()
    pb.writeObjects([item(s)])
    seenPB = pb.changeCount
    pbAt = seenPB
    js("pet.slipGive(\(id))")
  }
  var trusted: Bool { AXIsProcessTrusted() }
  func target() -> NSRunningApplication? {
    guard trusted, let a = NSWorkspace.shared.frontmostApplication, a.bundleIdentifier != "com.apple.finder",
      a.processIdentifier != getpid()
    else { return nil }
    return a
  }
  var tapOn: Bool { ud.object(forKey: "tap") as? Bool ?? TAP }
  @objc func doKnow() {
    let on = trusted && (ud.object(forKey: "know") == nil || ud.bool(forKey: "know"))
    ud.set(!on, forKey: "know")
    if on { knowHide() } else if !trusted { ask() }
  }
  @objc func doTap() {
    let b = !tapOn
    ud.set(b, forKey: "tap")
    if b, !trusted {
      teach("ax", "想要我替你贴，得先放我进来")
      ask()
    }
  }
  func send(_ id: Int) -> String {
    guard slips.contains(where: { $0.id == id }) else { return "flame.fill" }
    give(id)
    guard tapOn else { return "square.on.square" }
    guard let a = target() else { return "square.on.square" }
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.06) { [weak self] in
      guard NSWorkspace.shared.frontmostApplication?.processIdentifier == a.processIdentifier else { return }
      let src = CGEventSource(stateID: .privateState)
      for d in [true, false] {
        let e = CGEvent(keyboardEventSource: src, virtualKey: 9, keyDown: d)
        e?.flags = .maskCommand
        e?.post(tap: .cgSessionEventTap)
      }
    }
    return "checkmark"
  }
  func runs(_ P: [Slip]) -> [[Slip]] {
    var o: [[Slip]] = []
    for x in P {
      let t = x.kind != "img" && x.kind != "file"
      if t, let l = o.last, l[0].kind != "img", l[0].kind != "file" { o[o.count - 1].append(x) } else { o.append([x]) }
    }
    return o
  }
  func joined(_ P: [Slip]) -> String {
    P.compactMap { $0.types[.string].flatMap { String(data: $0, encoding: .utf8) } }.joined(separator: "\n")
  }
  func textItem(_ P: [Slip]) -> NSPasteboardItem {
    let i = NSPasteboardItem()
    i.setString(joined(P), forType: .string)
    return i
  }
  func bundle(_ P: [Slip]) -> [NSPasteboardItem] {
    if trusted {
      let i = NSPasteboardItem()
      i.setString("\(P.count)", forType: App.HANDFUL)
      return [i]
    }
    let F = P.filter { $0.kind == "img" || $0.kind == "file" }
    let T = P.filter { $0.kind != "img" && $0.kind != "file" }
    return F.map(outItem) + (T.isEmpty || !F.isEmpty && trusted ? [] : [textItem(T)])
  }
  func giveText(_ P: [Slip]) {
    let T = P.filter { $0.kind != "img" && $0.kind != "file" }
    guard !T.isEmpty else { return }
    let pb = NSPasteboard.general
    pb.clearContents()
    pb.writeObjects([textItem(T)])
    seenPB = pb.changeCount
  }
  func hint(_ P: [Slip], _ o: NSDragOperation, _ p: NSPoint) {
    let T = P.filter { $0.kind != "img" && $0.kind != "file" }
    let mixed = T.count < P.count
    guard !T.isEmpty, mixed ? !trusted && o.rawValue != 0 : o.rawValue == 0, !CGEventSource.keyState(.hidSystemState, key: 53),
      let top = NSScreen.screens.first?.frame.maxY,
      let L = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]],
      L.contains(where: { w in
        guard (w[kCGWindowLayer as String] as? Int) == 0, (w[kCGWindowOwnerPID as String] as? Int32) != getpid(),
          let b = w[kCGWindowBounds as String] as? [String: CGFloat]
        else { return false }
        return CGRect(x: b["X"]!, y: b["Y"]!, width: b["Width"]!, height: b["Height"]!).contains(CGPoint(x: p.x, y: top - p.y))
      })
    else { return }
    if let d = try? JSONEncoder().encode([App.T(mixed ? "字在我这儿，按 ⌘V" : "它不接字，按 ⌘V")]), let q = String(data: d, encoding: .utf8) {
      DispatchQueue.main.asyncAfter(deadline: .now() + 0.5) { [weak self] in self?.js("pet.say(\(q)[0])") }
    }
  }
  static let HANDFUL = NSPasteboard.PasteboardType("app.sill.handful")
  func follow(_ P: [Slip], _ p: NSPoint) {
    guard trusted, !P.isEmpty, let top = NSScreen.screens.first?.frame.maxY,
      let L = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]]
    else { return }
    let pt = CGPoint(x: p.x, y: top - p.y)
    let under = L.filter { w in
      guard let b = w[kCGWindowBounds as String] as? [String: CGFloat], (w[kCGWindowAlpha as String] as? Double ?? 1) > 0.05 else {
        return false
      }
      return CGRect(x: b["X"]!, y: b["Y"]!, width: b["Width"]!, height: b["Height"]!).contains(pt)
    }
    if win.frame.contains(p) { return }
    guard
      let w = under.first(where: { ($0[kCGWindowLayer as String] as? Int) == 0 && ($0[kCGWindowOwnerPID as String] as? Int32) != getpid() }
      ), let pid = w[kCGWindowOwnerPID as String] as? Int32, let a = NSRunningApplication(processIdentifier: pid)
    else { return }
    let finder = a.bundleIdentifier == "com.apple.finder"
    let Q = finder ? P.filter { $0.kind == "img" || $0.kind == "file" } : P
    guard !Q.isEmpty else { return }
    a.activate()
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.35) { [weak self] in
      guard let s = self, NSWorkspace.shared.frontmostApplication?.processIdentifier == pid else { return }
      s.axQ.async {
        let ok = finder || App.aim(pid, pt)
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.12) { [weak self] in
          guard let s = self, NSWorkspace.shared.frontmostApplication?.processIdentifier == pid else { return }
          if !ok {
            let r = s.focus()?.0 ?? ""
            guard r.isEmpty || r == "AXWebArea" else {
              s.giveText(Q)
              s.say("没找着能写字的地方，按 ⌘V")
              return
            }
          }
          s.pour(s.runs(Q), 0, pid)
        }
      }
    }
  }
  func say(_ t: String) {
    if let d = try? JSONEncoder().encode([App.T(t)]), let q = String(data: d, encoding: .utf8) { js("pet.say(\(q)[0])") }
  }
  func pour(_ G: [[Slip]], _ n: Int, _ pid: pid_t) {
    guard n < G.count, NSWorkspace.shared.frontmostApplication?.processIdentifier == pid else {
      if n >= G.count { js("pet.smile()") }
      return
    }
    let g = G[n]
    let pic = g[0].kind == "img" || g[0].kind == "file"
    let pb = NSPasteboard.general
    pb.clearContents()
    pb.writeObjects([g.count > 1 ? textItem(g) : pic ? outItem(g[0]) : item(g[0])])
    seenPB = pb.changeCount
    pressV()
    DispatchQueue.main.asyncAfter(deadline: .now() + (pic ? 0.55 : 0.30)) { [weak self] in self?.pour(G, n + 1, pid) }
  }
  static func aim(_ pid: pid_t, _ pt: CGPoint) -> Bool {
    let a = AXUIElementCreateApplication(pid)
    AXUIElementSetMessagingTimeout(a, 0.3)
    func seek() -> (AXUIElement, CGRect, CGFloat)? {
      guard let w = web ?? topWin(pid) ?? (ax(a, "AXWindows") as? [AXUIElement])?.first else { return nil }
      var best: (AXUIElement, CGRect, CGFloat)?
      var n = 0
      let t0 = ProcessInfo.processInfo.systemUptime
      func walk(_ e: AXUIElement, _ d: Int) {
        n += 1
        if n > 5000 || d > 70 || ProcessInfo.processInfo.systemUptime - t0 > 0.8 { return }
        let r = axs(e, "AXRole")
        if r == "AXToolbar" || r == "AXMenuBar" { return }
        if BOXES.contains(r), axs(e, "AXSubrole") != "AXSecureTextField" {
          var P = CGPoint.zero
          var Z = CGSize.zero
          if let p = ax(e, "AXPosition") { AXValueGetValue(p as! AXValue, .cgPoint, &P) }
          if let z = ax(e, "AXSize") { AXValueGetValue(z as! AXValue, .cgSize, &Z) }
          if Z.width > 90, Z.height > 12 {
            let dx = max(P.x - pt.x, 0, pt.x - P.x - Z.width)
            let dy = max(P.y - pt.y, 0, pt.y - P.y - Z.height)
            let q = hypot(dx, dy) + (r == "AXTextArea" || hypot(dx, dy) == 0 ? 0 : 60)
            if best == nil || q <= best!.2 { best = (e, CGRect(origin: P, size: Z), q) }
          }
        }
        for c in ax(e, "AXChildren") as? [AXUIElement] ?? [] { walk(c, d + 1) }
      }
      walk(w, 0)
      return best
    }
    var web: AXUIElement?
    func point() {
      var hit: AXUIElement?
      AXUIElementCopyElementAtPosition(AXUIElementCreateSystemWide(), Float(pt.x), Float(pt.y), &hit)
      var u = hit
      var own: pid_t = 0
      if let h = hit { AXUIElementGetPid(h, &own) }
      guard own != getpid() else { return }
      for _ in 0..<70 {
        guard let x = u else { break }
        if axs(x, "AXRole") == "AXWebArea" { web = x }
        u = ax(x, "AXParent").map { $0 as! AXUIElement }
      }
    }
    point()
    var b = seek()
    if b == nil {
      AXUIElementSetAttributeValue(a, "AXManualAccessibility" as CFString, kCFBooleanTrue)
      for _ in 0..<8 {
        usleep(220_000)
        point()
        b = seek()
        if b != nil { break }
      }
    }
    guard let (e, r, _) = b else { return false }
    func on() -> Bool {
      guard let f = ax(a, "AXFocusedUIElement") else { return false }
      let x = f as! AXUIElement
      return CFEqual(x, e) || BOXES.contains(axs(x, "AXRole")) && r.insetBy(dx: -4, dy: -4).contains(axr0(x).origin)
    }
    func tap(_ c: CGPoint) {
      let was = CGEvent(source: nil)?.location ?? c
      let src = CGEventSource(stateID: .privateState)
      for t in [CGEventType.leftMouseDown, .leftMouseUp] {
        CGEvent(mouseEventSource: src, mouseType: t, mouseCursorPosition: c, mouseButton: .left)?.post(tap: .cghidEventTap)
        usleep(30_000)
      }
      if hypot(was.x - c.x, was.y - c.y) > 2 { CGWarpMouseCursorPosition(was) }
      usleep(120_000)
    }
    if r.contains(pt) {
      tap(pt)
      return true
    }
    AXUIElementSetAttributeValue(e, "AXFocused" as CFString, kCFBooleanTrue)
    usleep(120_000)
    if on() { return true }
    tap(CGPoint(x: r.midX, y: min(r.midY, r.minY + 24)))
    return true
  }
  static func axr0(_ e: AXUIElement) -> CGRect {
    var P = CGPoint.zero
    var Z = CGSize.zero
    if let p = ax(e, "AXPosition") { AXValueGetValue(p as! AXValue, .cgPoint, &P) }
    if let z = ax(e, "AXSize") { AXValueGetValue(z as! AXValue, .cgSize, &Z) }
    return CGRect(origin: P, size: Z)
  }
  func pressV() {
    let src = CGEventSource(stateID: .privateState)
    for d in [true, false] {
      let e = CGEvent(keyboardEventSource: src, virtualKey: 9, keyDown: d)
      e?.flags = .maskCommand
      e?.post(tap: .cgSessionEventTap)
    }
  }
  func sendMany(_ P: [Slip]) -> String {
    guard tapOn else {
      let pb = NSPasteboard.general
      pb.clearContents()
      pb.writeObjects(
        P.filter { $0.kind == "img" || $0.kind == "file" }.map(outItem)
          + (P.contains { $0.kind != "img" && $0.kind != "file" } ? [textItem(P.filter { $0.kind != "img" && $0.kind != "file" })] : []))
      seenPB = pb.changeCount
      return "square.on.square"
    }
    guard let a = target() else {
      giveText(P)
      return "square.on.square"
    }
    for (n, g) in runs(P).enumerated() {
      DispatchQueue.main.asyncAfter(deadline: .now() + 0.06 + Double(n) * 0.40) { [weak self] in
        guard let s = self, NSWorkspace.shared.frontmostApplication?.processIdentifier == a.processIdentifier else { return }
        let pb = NSPasteboard.general
        pb.clearContents()
        pb.writeObjects([g.count > 1 ? s.textItem(g) : s.item(g[0])])
        s.seenPB = pb.changeCount
        s.pressV()
      }
    }
    return "checkmark"
  }
  var line: [Int] = [], lineAll = 0, lineMon: Any?, lineT: Timer?, lineAt = 0.0, stepAt = 0.0, rushing = false, nextW: Panel?, nextV: Next?
  func slip(_ id: Int) -> Slip? { slips.first { $0.id == id } }
  func focus() -> (String, NSRect)? {
    guard trusted else { return nil }
    let sys = AXUIElementCreateSystemWide()
    AXUIElementSetMessagingTimeout(sys, 0.15)
    var v: AnyObject?
    guard AXUIElementCopyAttributeValue(sys, "AXFocusedUIElement" as CFString, &v) == .success, let v = v,
      CFGetTypeID(v) == AXUIElementGetTypeID()
    else { return nil }
    let e = v as! AXUIElement
    AXUIElementSetMessagingTimeout(e, 0.15)
    var r: AnyObject?
    var p: AnyObject?
    var z: AnyObject?
    AXUIElementCopyAttributeValue(e, "AXRole" as CFString, &r)
    AXUIElementCopyAttributeValue(e, "AXPosition" as CFString, &p)
    AXUIElementCopyAttributeValue(e, "AXSize" as CFString, &z)
    var P = CGPoint.zero
    var Z = CGSize.zero
    if let p = p { AXValueGetValue(p as! AXValue, .cgPoint, &P) }
    if let z = z { AXValueGetValue(z as! AXValue, .cgSize, &Z) }
    let top = NSScreen.screens.first?.frame.maxY ?? 0
    return (r as? String ?? "", NSRect(x: P.x, y: top - P.y - Z.height, width: Z.width, height: Z.height))
  }
  func lineUp(_ P: [Slip]) {
    guard P.count > 1, trusted else {
      if !P.isEmpty { _ = sendMany(P) }
      return
    }
    lineEnd(nil)
    knowHide()
    line = P.map { $0.id }
    lineAll = line.count
    lineAt = ProcessInfo.processInfo.systemUptime
    give(line[0])
    lineMon = NSEvent.addGlobalMonitorForEvents(matching: .keyDown) { [weak self] e in
      guard let s = self, !s.rushing, !e.isARepeat, e.keyCode == 9,
        e.modifierFlags.intersection([.command, .shift, .option, .control]) == .command
      else { return }
      DispatchQueue.main.asyncAfter(deadline: .now() + 0.15) { s.lineStep() }
    }
    lineT = Timer.scheduledTimer(withTimeInterval: 0.2, repeats: true) { [weak self] _ in
      guard let s = self else { return }
      if ProcessInfo.processInfo.systemUptime - s.lineAt > 300 { s.lineEnd("五分钟没动") } else { s.linePlace() }
    }
    lineShow()
  }
  func lineStep() {
    let now = ProcessInfo.processInfo.systemUptime
    guard !line.isEmpty, now - stepAt > 0.12 else { return }
    stepAt = now
    lineAt = now
    line.removeFirst()
    while let i = line.first, slip(i) == nil { line.removeFirst() }
    guard let i = line.first else {
      lineEnd("贴完了")
      return
    }
    give(i)
    lineShow()
  }
  func lineShow() {
    guard let i = line.first, let s = slip(i) else { return }
    nextMake()
    let z = nextV!.show(s, lineAll - line.count + 1, lineAll)
    nextW!.setContentSize(z)
    linePlace()
    nextW!.orderFrontRegardless()
  }
  func linePlace() {
    guard let w = nextW, !line.isEmpty else { return }
    let z = w.frame.size
    let a = area
    var o: NSPoint
    if let (r, f) = focus(), ["AXTextField", "AXTextArea", "AXComboBox", "AXSearchField"].contains(r), f.width > 24, f.height > 8,
      f.height < 420, a.intersects(f)
    {
      o = NSPoint(x: f.maxX + 8, y: f.maxY - z.height)
      if o.x + z.width > a.maxX { o = NSPoint(x: f.maxX - z.width, y: f.maxY + 4) }
    } else {
      let c = headC
      let right = c.x + H * 0.36 + z.width < a.maxX
      o = NSPoint(x: right ? c.x + H * 0.34 : c.x - H * 0.34 - z.width, y: c.y - z.height / 2)
    }
    o.x = min(max(a.minX + 4, o.x), a.maxX - z.width - 4)
    o.y = min(max(a.minY + 4, o.y), a.maxY - z.height - 4)
    if hypot(o.x - w.frame.minX, o.y - w.frame.minY) > 1 { w.setFrameOrigin(o) }
  }
  func lineEnd(_ why: String?) {
    if let y = why, !line.isEmpty || y == "贴完了" {}
    line = []
    rushing = false
    if let m = lineMon {
      NSEvent.removeMonitor(m)
      lineMon = nil
    }
    lineT?.invalidate()
    lineT = nil
    nextW?.orderOut(nil)
  }
  func press(_ k: CGKeyCode, _ f: CGEventFlags = []) {
    let src = CGEventSource(stateID: .privateState)
    for d in [true, false] {
      let e = CGEvent(keyboardEventSource: src, virtualKey: k, keyDown: d)
      e?.flags = f
      e?.post(tap: .cgSessionEventTap)
    }
  }
  func lineRush() {
    guard !rushing, let a = target(), !line.isEmpty else { return }
    let P = line.compactMap(slip)
    if focus()?.0 == "AXTextArea" {
      lineEnd("并成一段")
      _ = sendMany(P)
      return
    }
    rushing = true
    hold0(a.processIdentifier)
    rushOne(a.processIdentifier)
  }
  var winAt: AXUIElement?, pbAt = 0
  static func topWin(_ pid: pid_t) -> AXUIElement? {
    let a = AXUIElementCreateApplication(pid)
    AXUIElementSetMessagingTimeout(a, 0.15)
    return ax(a, "AXFocusedWindow").map { $0 as! AXUIElement }
  }
  func hold0(_ pid: pid_t) {
    winAt = App.topWin(pid)
    pbAt = NSPasteboard.general.changeCount
  }
  func steady(_ pid: pid_t) -> Bool {
    guard NSWorkspace.shared.frontmostApplication?.processIdentifier == pid, NSPasteboard.general.changeCount == pbAt else { return false }
    guard let w = winAt else { return true }
    return App.topWin(pid).map { CFEqual($0, w) } == true
  }
  static func typable() -> Bool {
    let sys = AXUIElementCreateSystemWide()
    AXUIElementSetMessagingTimeout(sys, 0.2)
    guard let v = ax(sys, "AXFocusedUIElement") else { return true }
    let e = v as! AXUIElement
    return axs(e, "AXSubrole") != "AXSecureTextField"
      && !["AXCheckBox", "AXRadioButton", "AXButton", "AXPopUpButton", "AXLink"].contains(axs(e, "AXRole"))
  }
  func rushOne(_ pid: pid_t) {
    guard rushing, let i = line.first, steady(pid) else {
      rushing = false
      return
    }
    give(i)
    lineShow()
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.06) { [weak self] in
      guard let s = self, s.rushing else { return }
      guard s.steady(pid), App.typable() else {
        s.rushing = false
        return
      }
      s.pressV()
      DispatchQueue.main.asyncAfter(deadline: .now() + 0.22) {
        guard s.rushing, s.steady(pid) else {
          s.rushing = false
          return
        }
        if s.line.count > 1 { s.press(48) }
        s.lineStep()
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.12) { s.rushOne(pid) }
      }
    }
  }
  let axQ = DispatchQueue(label: "ax")
  var knowBusy = false, knowSlots: [Slot] = [], knowAt: AXUIElement?, hushed: AXUIElement?, knowOn = false, knowTick = 0.0
  static func ax(_ e: AXUIElement, _ k: String) -> AnyObject? {
    var v: AnyObject?
    return AXUIElementCopyAttributeValue(e, k as CFString, &v) == .success ? v : nil
  }
  static func axs(_ e: AXUIElement, _ k: String) -> String { ax(e, k) as? String ?? "" }
  static func axr(_ e: AXUIElement, _ top: CGFloat) -> NSRect {
    var P = CGPoint.zero
    var Z = CGSize.zero
    if let p = ax(e, "AXPosition") { AXValueGetValue(p as! AXValue, .cgPoint, &P) }
    if let z = ax(e, "AXSize") { AXValueGetValue(z as! AXValue, .cgSize, &Z) }
    return NSRect(x: P.x, y: top - P.y - Z.height, width: Z.width, height: Z.height)
  }
  static let BOXES: Set<String> = ["AXTextField", "AXTextArea", "AXComboBox"]
  static func scan(_ f: AXUIElement, _ top: CGFloat) -> [Slot] {
    var web: AXUIElement?
    var u: AXUIElement? = f
    for _ in 0..<60 {
      guard let x = u else { break }
      if axs(x, "AXRole") == "AXWebArea" { web = x }
      u = ax(x, "AXParent").map { $0 as! AXUIElement }
    }
    guard let root = web else { return [] }
    var out: [Slot] = []
    var lg = Know.Legend()
    var n = 0
    var cjk = false
    let t0 = ProcessInfo.processInfo.systemUptime
    func walk(_ e: AXUIElement, _ d: Int) {
      n += 1
      if n > 2000 || d > 60 || ProcessInfo.processInfo.systemUptime - t0 > 0.15 { return }
      let r = axs(e, "AXRole")
      if r == "AXStaticText" {
        let v = axs(e, "AXValue").trimmingCharacters(in: .whitespacesAndNewlines)
        if !v.isEmpty { lg.text(v) }
        return
      }
      if r == "AXHeading" {
        var h = axs(e, "AXTitle")
        if h.isEmpty { h = (ax(e, "AXChildren") as? [AXUIElement] ?? []).map { axs($0, "AXValue") }.joined() }
        h = h.trimmingCharacters(in: .whitespacesAndNewlines)
        if !h.isEmpty {
          lg.head(h)
          return
        }
      }
      if BOXES.contains(r) {
        let own = [axs(e, "AXTitle"), axs(e, "AXDescription"), axs(e, "AXPlaceholderValue"), axs(e, "AXDOMIdentifier")].joined(
          separator: " "
        ).trimmingCharacters(in: .whitespaces)
        let v = axs(e, "AXValue").trimmingCharacters(in: .whitespacesAndNewlines)
        if Know.hit(own + lg.before, Know.CJK) { cjk = true }
        let k = lg.box(own)
        out.append(
          Slot(
            el: e, r: axr(e, top), kind: axs(e, "AXSubrole") == "AXSecureTextField" ? "" : k,
            empty: v.isEmpty || v == axs(e, "AXPlaceholderValue")))
        return
      }
      for c in ax(e, "AXChildren") as? [AXUIElement] ?? [] { walk(c, d + 1) }
    }
    walk(root, 0)
    let W = axr(root, top)
    for i in out.indices {
      out[i].west = !cjk
      let q = out[i].r
      if q.width < 20 || q.height < 8 || W.width > 0 && (q.midX < W.minX || q.midX > W.maxX) { out[i].kind = "" }
    }
    if out.contains(where: { ["省市区", "区", "市"].contains($0.kind) }) {
      for i in out.indices where out[i].kind == "地址" { out[i].kind = "详细地址" }
    }
    return out
  }
  struct Cand {
    var s: Slip
    var p: [String: String]
    var who: String { p["地址"] ?? "" }
  }
  static let WHO: Set<String> = ["地址", "详细地址", "省", "市", "区", "省市区", "姓名", "姓", "名", "假名", "公司", "邮编", "手机号", "邮箱"]
  func cands() -> [Cand] {
    slips.filter { $0.kind != "img" && $0.kind != "file" && !$0.mum }.flatMap { s -> [Cand] in
      guard let t = s.types[.string].flatMap({ String(data: $0, encoding: .utf8) }) else { return [] }
      return Know.each(t, s.kind == "key").map { Cand(s: s, p: $0) }
    }
  }
  func opts(_ s0: Slot, _ C: [Cand]) -> [Cand] {
    let k = s0.kind
    guard !k.isEmpty else { return [] }
    var seen = Set<String>()
    let L = C.filter { c in
      guard let v = c.p[k] else { return false }
      return seen.insert(v + "|" + c.who).inserted
    }
    guard App.WHO.contains(k) else { return L }
    let same = { (c: Cand) in Know.hit(c.p["地址"] ?? c.p["姓名"] ?? c.p[k]!, Know.CJK) != s0.west }
    return L.filter(same) + L.filter { !same($0) }
  }
  static func near(_ S: [Slot], _ me: Slot) -> [Slot] {
    var G: [[Slot]] = [[]]
    var seen = Set<String>()
    var last = ""
    for s in S {
      if WHO.contains(s.kind) {
        if s.kind != last, seen.contains(s.kind) {
          G.append([])
          seen = []
        }
        seen.insert(s.kind)
        last = s.kind
      }
      G[G.count - 1].append(s)
    }
    return G.first { $0.contains { CFEqual($0.el, me.el) } } ?? S
  }
  func value(_ s0: Slot, _ base: Cand, _ C: [Cand] = []) -> (Slip, String)? {
    let k = s0.kind
    if let v = base.p[k] {
      if k != "验证码", base.p["验证码"] == v { return nil }
      return (base.s, v)
    }
    guard !k.isEmpty, !App.WHO.contains(k), !["身份证", "银行卡", "验证码"].contains(k) else { return nil }
    let L = C.filter { $0.p[k] != nil }
    return Set(L.map { $0.p[k]! }).count == 1 ? (L[0].s, L[0].p[k]!) : nil
  }
  static func blank(_ e: AXUIElement) -> Bool {
    if axs(e, "AXSubrole") == "AXSecureTextField" { return false }
    var v: AnyObject?
    let r = AXUIElementCopyAttributeValue(e, "AXValue" as CFString, &v)
    if r == .noValue { return true }
    guard r == .success else { return false }
    let t = (v as? String ?? "").trimmingCharacters(in: .whitespacesAndNewlines)
    return t.isEmpty || t == axs(e, "AXPlaceholderValue")
  }
  func piece(_ m: (Slip, String)) -> Slip {
    var s = m.0
    if s.kind == "t" {
      s.label = m.1
      s.body = m.1
      s.types = [.string: m.1.data(using: .utf8)!]
    }
    return s
  }
  func know() {
    guard ud.object(forKey: "know") == nil || ud.bool(forKey: "know"), trusted, slipsOn, line.isEmpty, !rushing, !knowBusy, cardsV == nil
    else { return }
    if slips.isEmpty {
      knowHide()
      return
    }
    let now = ProcessInfo.processInfo.systemUptime
    guard now - knowTick > 0.35,
      CGEventSource.secondsSinceLastEventType(.hidSystemState, eventType: CGEventType(rawValue: ~0)!) < 120 || now < awake
    else { return }
    knowTick = now
    knowBusy = true
    let showing = knowOn
    let top = NSScreen.screens.first?.frame.maxY ?? 0
    axQ.async { [weak self] in
      let sys = AXUIElementCreateSystemWide()
      AXUIElementSetMessagingTimeout(sys, 0.2)
      var S: [Slot] = []
      var at: AXUIElement?
      if let v = App.ax(sys, "AXFocusedUIElement") {
        let e = v as! AXUIElement
        if App.BOXES.contains(App.axs(e, "AXRole")) {
          if let s = self, !showing, let p = s.scanEl, CFEqual(p, e), now - s.scanAt < 2 {
            DispatchQueue.main.async { s.knowBusy = false }
            return
          }
          at = e
          S = App.scan(e, top)
          self?.scanEl = e
          self?.scanAt = now
        }
      }
      DispatchQueue.main.async {
        guard let s = self else { return }
        s.knowBusy = false
        guard s.line.isEmpty, !s.rushing else { return }
        s.knowSee(at, S)
      }
    }
  }
  var scanEl: AXUIElement?, scanAt = 0.0
  func knowSee(_ at: AXUIElement?, _ S: [Slot]) {
    let C = cands()
    guard let e = at, let me = S.first(where: { CFEqual($0.el, e) }), me.empty, case let O = opts(me, C), !O.isEmpty else {
      if let h = hushed, at == nil || !CFEqual(h, at!) { hushed = nil }
      knowHide()
      return
    }
    if let h = hushed {
      if CFEqual(h, e) { return }
      hushed = nil
    }
    knowSlots = App.near(S, me).filter { $0.empty }
    knowOpts = O
    knowC = C
    let rows = O.map { c -> (Slip, Int) in
      var v = c.p[me.kind]!
      if O.count > 1, !["地址", "详细地址"].contains(me.kind), let a = c.p["详细地址"] ?? c.p["地址"] { v += " · " + a }
      return (piece((c.s, v)), max(1, knowSlots.filter { value($0, c, C) != nil }.count))
    }
    let same = knowOn && knowAt.map { CFEqual($0, e) } == true
    knowAt = e
    let key = rows.map { "\($0.0.id)|\($0.0.body)|\($0.1)" }.joined(separator: "‖")
    if !same || key != knowKey {
      knowKey = key
      knowOn = true
      nextMake()
      let z = nextV!.guess(rows)
      nextW!.setContentSize(z)
    }
    let w = nextW!
    let z = w.frame.size
    let a = area
    let up = min(z.height, 48)
    var o = NSPoint(x: me.r.maxX + 8, y: me.r.midY + up / 2 + 4 - z.height)
    let bump = S.contains { !CFEqual($0.el, e) && $0.r.intersects(NSRect(origin: o, size: z)) }
    if bump, me.r.width > z.width + 60 {
      o.x = me.r.maxX - z.width - 4
    } else if o.x + z.width > a.maxX {
      o = NSPoint(x: me.r.maxX - z.width, y: me.r.maxY + 4)
    }
    o.x = min(max(a.minX + 4, o.x), a.maxX - z.width - 4)
    o.y = min(max(a.minY + 4, o.y), a.maxY - z.height - 4)
    w.setFrameOrigin(o)
    w.orderFrontRegardless()
  }
  var knowOpts: [Cand] = [], knowC: [Cand] = []
  var notes: Notes?
  var knowKey = "", mine = Set<Int>(), awake = 0.0
  func knowHide() {
    guard knowOn else { return }
    knowOn = false
    knowAt = nil
    knowKey = ""
    if line.isEmpty { nextW?.orderOut(nil) }
  }
  func knowHush() {
    hushed = knowAt
    knowHide()
  }
  func knowFill(_ every: Bool, _ row: Int = 0) {
    guard slipsOn, let e = knowAt, let a = target(), row < knowOpts.count, slips.contains(where: { $0.id == knowOpts[row].s.id }) else {
      knowDrop()
      return
    }
    hold0(a.processIdentifier)
    let b = knowOpts[row]
    let C = knowC.filter { c in slips.contains { $0.id == c.s.id } }
    let J = (every ? knowSlots : knowSlots.filter { CFEqual($0.el, e) }).compactMap { s in
      value(s, b, every ? C : []).map { (s.el, $0.1, s.kind) }
    }
    knowHide()
    rushing = true
    knowOne(J, 0, a.processIdentifier)
  }
  var wipeAt = -1
  func wipe() {
    let n = wipeAt
    wipeAt = -1
    guard n >= 0 else { return }
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.5) { [weak self] in
      let pb = NSPasteboard.general
      guard let s = self, pb.changeCount == n else { return }
      pb.clearContents()
      s.seenPB = pb.changeCount
      s.pbAt = s.seenPB
    }
  }
  func knowOne(_ J: [(AXUIElement, String, String)], _ i: Int, _ pid: pid_t) {
    guard rushing, i < J.count, steady(pid) else {
      rushing = false
      wipe()
      return
    }
    let e = J[i].0
    AXUIElementSetMessagingTimeout(e, 0.3)
    AXUIElementSetAttributeValue(e, "AXFocused" as CFString, kCFBooleanTrue)
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.12) { [weak self] in
      guard let s = self else { return }
      let sys = AXUIElementCreateSystemWide()
      AXUIElementSetMessagingTimeout(sys, 0.2)
      guard let f = App.ax(sys, "AXFocusedUIElement"), CFEqual(f as! AXUIElement, e) else {
        s.knowOne(J, i + 1, pid)
        return
      }
      guard s.steady(pid) else {
        s.rushing = false
        s.wipe()
        return
      }
      guard App.blank(e) else {
        s.knowOne(J, i + 1, pid)
        return
      }
      let pb = NSPasteboard.general
      pb.clearContents()
      pb.setString(J[i].1, forType: .string)
      pb.setData(Data(), forType: NSPasteboard.PasteboardType("org.nspasteboard.ConcealedType"))
      s.seenPB = pb.changeCount
      s.pbAt = s.seenPB
      s.wipeAt = ["身份证", "银行卡"].contains(J[i].2) ? pb.changeCount : -1
      s.pressV()
      DispatchQueue.main.asyncAfter(deadline: .now() + 0.2) { s.knowOne(J, i + 1, pid) }
    }
  }
  func nextMake() {
    if nextW != nil { return }
    let d = Panel(contentRect: .zero, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
    d.isOpaque = false
    d.backgroundColor = .clear
    d.hasShadow = false
    d.level = .statusBar
    d.hidesOnDeactivate = false
    d.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
    let v = Next()
    v.boss = self
    d.contentView = v
    nextW = d
    nextV = v
  }
  @objc func ask() {
    _ = AXIsProcessTrustedWithOptions([kAXTrustedCheckOptionPrompt.takeUnretainedValue() as String: true] as CFDictionary)
  }
  func knowDrop() {
    knowHide()
    knowOpts = []
    knowC = []
    knowSlots = []
    rushing = false
  }
  func burnAll() {
    knowDrop()
    let pb = NSPasteboard.general
    if pb.changeCount == seenPB, let d = pb.data(forType: .string), slips.contains(where: { $0.kind == "key" && $0.types[.string] == d }) {
      pb.clearContents()
      seenPB = pb.changeCount
    }
    slips = []
    showSlips(false)
  }
  func burn(_ id: Int) {
    knowDrop()
    guard let s = slips.first(where: { $0.id == id }) else { return }
    slips.removeAll { $0.id == id }
    let pb = NSPasteboard.general
    if s.kind == "key", let t = s.types[.string], pb.changeCount == seenPB, pb.data(forType: .string) == t {
      pb.clearContents()
      seenPB = pb.changeCount
    }
    showSlips(false)
  }
  static let BOX = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0].appendingPathComponent("Sill")
  static let MUM: Set<String> = [
    "org.nspasteboard.ConcealedType", "org.nspasteboard.TransientType", "org.nspasteboard.AutoGeneratedType", "com.agilebits.onepassword",
  ]
  func keep() {
    let L = slips.filter { $0.kind != "key" }.map { s in
      [
        "kind": s.kind, "label": s.label, "body": s.body, "app": s.app, "path": s.path,
        "at": Date().addingTimeInterval(s.at - ProcessInfo.processInfo.systemUptime),
        "types": Dictionary(uniqueKeysWithValues: s.types.map { ($0.key.rawValue, $0.value) }),
      ] as [String: Any]
    }
    try? FileManager.default.createDirectory(at: App.BOX, withIntermediateDirectories: true, attributes: [.posixPermissions: 0o700])
    let u = App.BOX.appendingPathComponent("slips.box")
    try? FileManager.default.removeItem(at: App.BOX.appendingPathComponent("slips.plist"))
    guard keepOn, !L.isEmpty else {
      try? FileManager.default.removeItem(at: u)
      return
    }
    if let d = try? PropertyListSerialization.data(fromPropertyList: L, format: .binary, options: 0), let x = Lock.shut(d) {
      try? x.write(to: u, options: .atomic)
      try? FileManager.default.setAttributes([.posixPermissions: 0o600], ofItemAtPath: u.path)
    }
  }
  var noApps: [String: String] {
    get { ud.dictionary(forKey: "noApps") as? [String: String] ?? [:] }
    set { ud.set(newValue, forKey: "noApps") }
  }
  static func bundleOf(_ s: Slip) -> String? { s.path.isEmpty ? nil : Bundle(path: s.path)?.bundleIdentifier }
  @objc func doNoApp(_ i: NSMenuItem) {
    guard let a = i.representedObject as? [String], a.count == 2 else { return }
    noApps[a[0]] = a[1]
  }
  @objc func doYesApp(_ i: NSMenuItem) {
    guard let a = i.representedObject as? [String], let id = a.first else { return }
    noApps[id] = nil
  }
  var keepOn: Bool { ud.object(forKey: "keep") == nil || ud.bool(forKey: "keep") }
  @objc func doKeep() {
    ud.set(!keepOn, forKey: "keep")
    keep()
  }
  func recall() {
    let old = try? Data(contentsOf: App.BOX.appendingPathComponent("slips.plist"))
    guard slipsOn, keepOn, let d = (try? Data(contentsOf: App.BOX.appendingPathComponent("slips.box"))).flatMap(Lock.open) ?? old,
      let L = (try? PropertyListSerialization.propertyList(from: d, format: nil)) as? [[String: Any]]
    else { return }
    for x in L.reversed() {
      guard let t = x["types"] as? [String: Data], let a = x["at"] as? Date, -a.timeIntervalSinceNow < 14400 else { continue }
      let i = NSPasteboardItem()
      for (k, v) in t { i.setData(v, forType: NSPasteboard.PasteboardType(k)) }
      hold(i, quiet: true)
      if !slips.isEmpty {
        slips[0].at = ProcessInfo.processInfo.systemUptime + a.timeIntervalSinceNow
        slips[0].app = x["app"] as? String ?? ""
        let p = x["path"] as? String ?? ""
        slips[0].path = p
        slips[0].icon = p.isEmpty ? nil : NSWorkspace.shared.icon(forFile: p)
      }
    }
    keep()
  }
  func showSlips(_ new: Bool) {
    keep()
    if new, work { chipV?.twitch() }
    let a = slips.prefix(7).map { ["id": $0.id, "k": $0.kind] as [String: Any] }
    if let d = try? JSONSerialization.data(withJSONObject: a), let t = String(data: d, encoding: .utf8) { js("pet.slips(\(t),\(new))") }
  }
  var stash: [Slip] = [], backd: NSPanel?
  var crisp: Bool { ud.object(forKey: "crisp") == nil || ud.bool(forKey: "crisp") }
  var inkedOn: Bool { ud.bool(forKey: "inked") }
  var deck: Panel?, cardsV: Cards?, foldAt = 0.0
  func unfold() {
    learned("cloud")
    if let v = cardsV, v.closing == 0 {
      fold()
      return
    }
    guard !slips.isEmpty, ProcessInfo.processInfo.systemUptime - foldAt > 0.3 else { return }
    let p = base
    let hd = headC
    let sd = work ? (chipV?.side ?? 1) : seat?.side ?? 0
    let H = work ? 90 : self.H
    let body =
      work
      ? p
      : sd == 0
        ? NSRect(x: hd.x - H * 0.34, y: p.minY, width: H * 0.68, height: H * 0.70)
        : NSRect(x: hd.x - H * 0.40, y: hd.y - H * 0.36, width: H * 0.80, height: H * 0.72)
    let keep0 =
      [body] + (notes?.blocks() ?? [])
      + (work ? [] : slipRects).map { NSRect(x: p.minX + $0.1.minX, y: p.maxY - $0.1.maxY, width: $0.1.width, height: $0.1.height) }
    let u = NSRect(x: hd.x - 640, y: hd.y - 560, width: 1280, height: 1120).intersection(area)
    let o = u.origin
    let z = u.size
    let dir = sd == 1 ? 0.0 : sd == -1 ? 180.0 : 90.0
    let vis = u
    let right = hd.x + H * 0.36 + 60 < u.maxX
    let sp0 =
      sd == 0
      ? NSPoint(x: hd.x + (right ? 1 : -1) * (H * 0.36 + 26), y: p.minY + (work ? 30 : G + 14))
      : NSPoint(x: hd.x - CGFloat(sd) * H * 0.02, y: max(u.minY + 12, hd.y - H * 0.50))
    let sp = NSPoint(x: min(max(sp0.x, u.minX + 36), u.maxX - 36), y: sp0.y)
    let keep = keep0 + [NSRect(x: sp.x - 32, y: sp.y - 12, width: 64, height: slips.count > Cards.HAND ? 46 : 26)]
    let d = Panel(contentRect: NSRect(origin: o, size: z), styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
    d.isOpaque = false
    d.backgroundColor = .clear
    d.hasShadow = false
    d.level = .statusBar
    d.hidesOnDeactivate = false
    d.ignoresMouseEvents = true
    d.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
    let v = Cards(frame: NSRect(origin: .zero, size: z))
    v.boss = self
    v.inked = inkedOn
    v.all = slips
    v.lay = { Cards.fan($0, hd, keep, dir, vis).0.map { $0.offsetBy(dx: -o.x, dy: -o.y) } }
    v.from = NSPoint(x: hd.x - o.x, y: hd.y - o.y)
    v.spot = NSPoint(x: sp.x - o.x, y: sp.y - o.y)
    v.t0 = ProcessInfo.processInfo.systemUptime
    v.lastIn = v.t0
    d.contentView = v
    deck?.orderOut(nil)
    deck = d
    cardsV = v
    d.orderFrontRegardless()
    v.pick(0)
    if v.inked {
      v.t0 += 0.2
      DispatchQueue.main.asyncAfter(deadline: .now() + 0.16) { [weak v] in v?.deal() }
    } else {
      v.deal()
    }
    js("pet.dealt(true)")
    Pops.it.warm()
    let t = Timer(timeInterval: 1.0 / 60, repeats: true) { [weak self, weak v] t in
      guard let s = self, let v = v, let w = v.window else {
        t.invalidate()
        return
      }
      let now = ProcessInfo.processInfo.systemUptime
      let m = NSEvent.mouseLocation
      let q = NSPoint(x: m.x - w.frame.minX, y: m.y - w.frame.minY)
      let i = v.at(q)
      if NSEvent.pressedMouseButtons & 1 == 0 { v.held = false }
      let hull = v.hull.offsetBy(dx: w.frame.minX, dy: w.frame.minY)
      if hull.insetBy(dx: -60, dy: -60).contains(m) || s.base.contains(m) || v.menuing { v.lastIn = now }
      let hold = NSEvent.modifierFlags.contains(.command)
      if v.cmdWas, !hold, v.closing == 0, !v.done, v.grab == nil, v.picks.count > 1, NSEvent.pressedMouseButtons & 1 == 0 {
        let P = v.picked()
        s.fold()
        s.lineUp(P)
      }
      v.cmdWas = hold
      if hold {
        v.lastIn = now
        v.t0 = max(v.t0, now - 60)
      }
      if v.closing == 0, !hold,
        now - v.lastIn > (v.picks.isEmpty ? 3 : 15)
          || (NSEvent.pressedMouseButtons & 1 == 1 && !v.held && !hull.contains(m) && !s.base.contains(m)) || now - v.t0 > 180
      {
        s.fold()
      }
      if NSEvent.pressedMouseButtons & 1 == 0 { w.ignoresMouseEvents = i < 0 }
      if v.closing == 0, !hold, i < 0, !v.held, NSEvent.pressedMouseButtons & 1 == 1, now - v.t0 > 0.4, v.grab == nil, !s.base.contains(m) {
        s.fold()
      }
      if v.closing == 0, now - v.t0 > 0.5, NSEvent.pressedMouseButtons & 1 == 0 { v.hover(i) }
      if v.closing > 0, now - v.closing > 0.20 {
        t.invalidate()
        w.orderOut(nil)
        if s.cardsV === v {
          s.cardsV = nil
          s.deck = nil
        }
      }
    }
    RunLoop.main.add(t, forMode: .common)
  }
  func fold() {
    guard let v = cardsV, v.closing == 0 else { return }
    v.closing = ProcessInfo.processInfo.systemUptime
    foldAt = v.closing
    v.gather()
    js("pet.dealt(false)")
    if let c = v.choose {
      v.choose = nil
      c(v.chosen)
    }
  }
  static let KEEP = 99991, AGAIN = 99992
  var rolled: [Int] { (ud.array(forKey: "rolled") ?? []).compactMap { $0 as? Int ?? Int("\($0)") } }
  func keepRoll(_ n: Int) {
    var L = rolled.filter { $0 != n } + [n]
    if L.count > 6 {
      for o in L.prefix(L.count - 6) { App.dropRollPic(o) }
      L.removeFirst(L.count - 6)
    }
    ud.set(L, forKey: "rolled")
    ud.set("摇:\(n)", forKey: "head")
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.35) { [weak self] in self?.shootRoll(n) }
  }
  static func rollURL(_ n: Int) -> URL { BOX.appendingPathComponent("thumbs/摇-\(n).png") }
  static func rollPic(_ n: Int) -> NSImage? {
    let k = "摇:\(n)"
    if let i = pics[k] { return i }
    guard let i = NSImage(contentsOf: rollURL(n)) else { return nil }
    i.size = NSSize(width: 38, height: 38)
    pics[k] = i
    return i
  }
  static func dropRollPic(_ n: Int) {
    pics["摇:\(n)"] = nil
    try? FileManager.default.removeItem(at: rollURL(n))
  }
  static func snapThumb(_ w: WKWebView, _ h: CGFloat, _ to: URL, _ done: ((Bool) -> Void)? = nil) {
    let b = w.bounds
    let c = WKSnapshotConfiguration()
    c.rect = NSRect(
      x: b.midX - h * 0.332, y: (w.isFlipped ? h * 0.168 : b.height - h * 0.168 - h * 0.664), width: h * 0.664, height: h * 0.664)
    w.takeSnapshot(with: c) { i, _ in
      guard let i = i,
        let r = NSBitmapImageRep(
          bitmapDataPlanes: nil, pixelsWide: 80, pixelsHigh: 80, bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false,
          colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)
      else {
        done?(false)
        return
      }
      r.size = NSSize(width: 80, height: 80)
      NSGraphicsContext.saveGraphicsState()
      let g = NSGraphicsContext(bitmapImageRep: r)
      NSGraphicsContext.current = g
      g?.imageInterpolation = .high
      NSColor.clear.set()
      NSRect(x: 0, y: 0, width: 80, height: 80).fill()
      i.draw(in: NSRect(x: 0, y: 0, width: 80, height: 80))
      NSGraphicsContext.restoreGraphicsState()
      try? FileManager.default.createDirectory(
        at: to.deletingLastPathComponent(), withIntermediateDirectories: true, attributes: [.posixPermissions: 0o700])
      var ok = false
      if let d = r.representation(using: .png, properties: [:]) { ok = (try? d.write(to: to)) != nil }
      done?(ok)
    }
  }
  func shootRoll(_ n: Int) {
    guard let w = web, !work, seat == nil, cardsV?.choose == nil, ud.string(forKey: "head") == "摇:\(n)", rolled.contains(n) else { return }
    App.snapThumb(w, H, App.rollURL(n)) { ok in if ok { App.pics["摇:\(n)"] = nil } }
  }
  func offer(_ n: Int) {
    rollSeed = n
    if let v = cardsV {
      v.choose = nil
      fold()
    }
    func card(_ id: Int, _ t: String, _ i: String) -> Slip {
      var s = Slip(id: id, kind: "t", label: "", types: [:])
      s.body = App.T(t)
      s.icon = App.pic("图标-" + i)
      return s
    }
    let C = [card(App.KEEP, "留下", "留下"), card(App.AGAIN, "再摇", "摇一个")]
    let p = base
    let hd = headC
    let sd = seat?.side ?? 0
    let H = self.H
    let foot = NSPoint(x: hd.x, y: p.minY + G + H * 0.10)
    let body =
      sd == 0
      ? NSRect(x: hd.x - H * 0.58, y: p.minY, width: H * 1.16, height: H * 0.72)
      : NSRect(x: hd.x - H * 0.40, y: hd.y - H * 0.36, width: H * 0.80, height: H * 0.72)
    let u = NSRect(x: hd.x - 640, y: hd.y - 560, width: 1280, height: 1120).intersection(area)
    let o = u.origin
    let z = u.size
    let right = hd.x + H * 0.36 + 150 < u.maxX
    let dir = sd == 1 ? 0.0 : sd == -1 ? 180.0 : right ? 0.0 : 180.0
    let keep = [body] + (notes?.blocks() ?? [])
    let d = Panel(contentRect: NSRect(origin: o, size: z), styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
    d.isOpaque = false
    d.backgroundColor = .clear
    d.hasShadow = false
    d.level = .statusBar
    d.hidesOnDeactivate = false
    d.ignoresMouseEvents = true
    d.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
    let v = Cards(frame: NSRect(origin: .zero, size: z))
    v.boss = self
    v.inked = inkedOn
    v.all = C
    v.choose = { [weak self] k in
      guard let s = self else { return }
      if k == App.AGAIN {
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.22) { [weak s] in s?.js("pet.roll()") }
      } else {
        s.keepRoll(n)
      }
    }
    v.lay = { Cards.fan($0, sd == 0 ? foot : hd, keep, dir, u).0.map { $0.offsetBy(dx: -o.x, dy: -o.y) } }
    v.from = NSPoint(x: foot.x - o.x, y: foot.y - o.y)
    v.spot = v.from
    v.t0 = ProcessInfo.processInfo.systemUptime
    v.lastIn = v.t0
    d.contentView = v
    deck?.orderOut(nil)
    deck = d
    cardsV = v
    d.orderFrontRegardless()
    v.pick(0)
    if v.inked {
      v.t0 += 0.2
      DispatchQueue.main.asyncAfter(deadline: .now() + 0.16) { [weak v] in v?.deal() }
    } else {
      v.deal()
    }
    js("pet.dealt(true)")
    Pops.it.warm()
    let t = Timer(timeInterval: 1.0 / 60, repeats: true) { [weak self, weak v] t in
      guard let s = self, let v = v, let w = v.window else {
        t.invalidate()
        return
      }
      let now = ProcessInfo.processInfo.systemUptime
      let m = NSEvent.mouseLocation
      let i = v.at(NSPoint(x: m.x - w.frame.minX, y: m.y - w.frame.minY))
      let down = NSEvent.pressedMouseButtons & 1 == 1
      if !down { v.held = false }
      let hull = v.hull.offsetBy(dx: w.frame.minX, dy: w.frame.minY)
      if v.closing == 0, now - v.t0 > 10 || down && !v.held && i < 0 && now - v.t0 > 0.4 && !hull.contains(m) && !s.base.contains(m) {
        s.fold()
      }
      if !down { w.ignoresMouseEvents = i < 0 }
      if v.closing == 0, now - v.t0 > 0.5, !down { v.hover(i) }
      if v.closing > 0, now - v.closing > 0.20 {
        t.invalidate()
        w.orderOut(nil)
        if s.cardsV === v {
          s.cardsV = nil
          s.deck = nil
        }
      }
    }
    RunLoop.main.add(t, forMode: .common)
  }
  @objc func doRoll() { run("roll") }
  @objc func doUnroll(_ s: NSMenuItem) {
    guard let n = s.representedObject as? Int else { return }
    ud.set(rolled.filter { $0 != n }, forKey: "rolled")
    App.dropRollPic(n)
    if ud.string(forKey: "head") == "摇:\(n)" { run("head " + HEADS[0]) }
  }
  func watch() {
    know()
    let now = ProcessInfo.processInfo.systemUptime
    let n0 = slips.count
    slips.removeAll { $0.kind == "key" && now - $0.at > 600 || now - $0.at > 14400 }
    if slips.count != n0 { showSlips(false) }
    let pb = NSPasteboard.general
    guard pb.changeCount != seenPB else {
      emptyAt = 0
      return
    }
    guard slipsOn else {
      seenPB = pb.changeCount
      return
    }
    if (pb.pasteboardItems ?? []).allSatisfy({ $0.types.isEmpty }) {
      if emptyAt == 0 { emptyAt = now }
      if now - emptyAt < 3 { return }
    }
    emptyAt = 0
    seenPB = pb.changeCount
    let T = Set((pb.types ?? []).map { $0.rawValue })
    if !T.isDisjoint(with: App.MUM) { return }
    if let b = NSWorkspace.shared.frontmostApplication?.bundleIdentifier, noApps[b] != nil { return }
    if #available(macOS 15.4, *), pb.accessBehavior == .alwaysDeny { return }
    if let c = App.guestCode(pb.string(forType: .string)) {
      js("pet.guest('\(c)')")
      return
    }
    if let it = pb.pasteboardItems?.first {
      if !line.isEmpty { lineEnd("又复制了别的") }
      hold(it)
      if slips.first?.kind == "t", let s = it.string(forType: .string), ud.object(forKey: "due") == nil || ud.bool(forKey: "due"),
        let d = When.due(s)
      {
        notes?.ask(d, headC, H)
        teach("due", "这个要我记着吗？点一下那张纸")
      } else {
        teach("cloud", "揣好啦，点点我头上这朵云")
        if !trusted, let s = it.string(forType: .string),
          Know.each(s, false).contains(where: { $0["地址"] != nil && ($0["姓名"] != nil || $0["手机号"] != nil) })
        {
          teach("form", "填表我也会，右键里打开「帮我填表」")
        }
      }
    }
  }
  static func guestCode(_ t: String?) -> String? {
    guard let t = t?.trimmingCharacters(in: .whitespacesAndNewlines), t.hasPrefix("qq人:"), t.count < 6000 else { return nil }
    let c = String(t.dropFirst(4))
    return c.range(of: "^[A-Za-z0-9_-]{40,}$", options: .regularExpression) != nil ? c : nil
  }
  func small(_ i: NSImage) -> NSImage {
    let k = min(1, 360 / max(1, i.size.width))
    let z = NSSize(width: i.size.width * k, height: i.size.height * k)
    let m = NSImage(size: z)
    m.lockFocus()
    i.draw(in: NSRect(origin: .zero, size: z))
    m.unlockFocus()
    return m
  }
  func png(_ i: NSImage) -> String {
    let z = NSSize(width: 60, height: 60 * i.size.height / max(1, i.size.width))
    let m = NSImage(size: z)
    m.lockFocus()
    i.draw(in: NSRect(origin: .zero, size: z))
    m.unlockFocus()
    return m.tiffRepresentation.flatMap { NSBitmapImageRep(data: $0)?.representation(using: .png, properties: [:]) }?.base64EncodedString()
      ?? ""
  }
  func hold(_ it: NSPasteboardItem, quiet: Bool = false) {
    var types: [NSPasteboard.PasteboardType: Data] = [:]
    var sum = 0
    for t in it.types.prefix(12) {
      if let d = it.data(forType: t) {
        sum += d.count
        if sum > 30_000_000 { return }
        types[t] = d
      }
    }
    if types.isEmpty { return }
    if types[.png] != nil { types[.tiff] = nil }
    let mum = !App.MUM.isDisjoint(with: it.types.map { $0.rawValue })
    if mum, it.string(forType: .string) == nil || it.string(forType: .fileURL) != nil { return }
    slipN += 1
    var s = Slip(id: slipN, kind: "t", label: "", types: types)
    if let u = it.string(forType: .fileURL).flatMap({ URL(string: $0) }) {
      s.kind = "file"
      s.label = u.lastPathComponent
      let z = (try? u.resourceValues(forKeys: [.fileSizeKey]))?.fileSize
      s.body = z.map { ByteCountFormatter.string(fromByteCount: Int64($0), countStyle: .file) } ?? App.T("文件夹")
      s.pic = NSWorkspace.shared.icon(forFile: u.path)
      if ["png", "jpg", "jpeg", "heic", "gif", "webp"].contains(u.pathExtension.lowercased()), let i = NSImage(contentsOf: u) {
        s.kind = "img"
        s.pic = small(i)
        s.thumb = png(s.pic!)
      }
    } else if let x = it.string(forType: .string)?.trimmingCharacters(in: .whitespacesAndNewlines), !x.isEmpty {
      if mum || keyish(x) {
        s.mum = mum && !keyish(x)
        let x = x.count < 16 ? "" : x
        s.kind = "key"
        s.label = x.isEmpty ? "••••••" : "*" + x.suffix(4)
        s.body =
          (x.range(of: "^[A-Za-z]+[-_]([A-Za-z0-9]{1,5}[-_]){0,2}", options: .regularExpression).map { String(x[$0]) } ?? "") + "••••••"
          + x.suffix(4)
      } else if x.range(of: "^https?://\\S+$", options: .regularExpression) != nil {
        s.kind = "url"
        s.label = x.replacingOccurrences(of: "^https?://(www\\.)?", with: "", options: .regularExpression)
      } else {
        s.label = x.replacingOccurrences(of: "\\s+", with: " ", options: .regularExpression)
        s.body = String(x.prefix(400))
      }
    } else if let d = it.data(forType: .png) ?? it.data(forType: .tiff), let i = NSImage(data: d) {
      s.kind = "img"
      s.label = App.T("图")
      s.pic = small(i)
      s.thumb = png(s.pic!)
    } else {
      return
    }
    if let a = NSWorkspace.shared.frontmostApplication {
      s.app = a.localizedName ?? ""
      s.icon = a.icon
      s.path = a.bundleURL?.path ?? ""
    }
    s.label = String(s.label.prefix(120))
    let same = it.string(forType: .string)
    if let t = same { slips.removeAll { $0.types[.string].flatMap { String(data: $0, encoding: .utf8) } == t } }
    slips.insert(s, at: 0)
    if slips.count > 60 { slips.removeLast(slips.count - 60) }
    var all = 0
    if let k = slips.firstIndex(where: {
      all += $0.types.values.reduce(0) { $0 + $1.count }
      return all > 60_000_000
    }), k > 0 {
      slips.removeLast(slips.count - k)
    }
    if !quiet { showSlips(true) }
  }
  func keyish(_ t: String) -> Bool {
    let s = t.trimmingCharacters(in: .whitespacesAndNewlines)
    if s.contains("PRIVATE KEY") || Know.secret(s) { return true }
    if s.range(
      of:
        "(?i)(api[ _-]?key|access[ _-]?key|secret|token|passw(or)?d|\\bpwd|密码|密碼|密钥|密鑰|秘钥|金鑰|令牌|授权码|授權碼|口令|パスワード)[A-Za-z0-9_]*[\"']?\\s*(=|:|：|是|为)\\s*\\S{6,}",
      options: .regularExpression) != nil
    {
      return true
    }
    if s.range(of: "(?i)(passw(or)?d|\\bpwd|密码|密碼|口令|パスワード)\\s+(?=[!-~]*[0-9])(?=[!-~]*[a-z])[!-~]{6,}", options: .regularExpression) != nil
      || s.range(of: "://[^/\\s:@]+:[^/\\s@]+@", options: .regularExpression) != nil
      || s.range(
        of:
          "(?<![A-Za-z0-9/+=._-])(?=[A-Za-z0-9/+]*[0-9])(?=[A-Za-z0-9/+]*[A-Z])(?=[A-Za-z0-9/+]*[a-z])[A-Za-z0-9+][A-Za-z0-9/+]{39}(?![A-Za-z0-9/+=._-])",
        options: .regularExpression) != nil
    {
      return true
    }
    for w in s.split(whereSeparator: { " \n\t\"'=,;".contains($0) }) {
      let x = String(w)
      if x.range(of: "^(sk-|sk_|pk_|rk_|ghp_|gho_|github_pat_|xox[a-z]-|AKIA|AIza|hf_|eyJ|glpat-|Bearer)", options: .regularExpression)
        != nil, x.count > 12
      {
        return true
      }
      if x.count >= 24, !x.contains("/"), !x.contains("."), x.range(of: "^[A-Za-z0-9_\\-+]+$", options: .regularExpression) != nil,
        x.range(of: "[0-9]", options: .regularExpression) != nil, x.range(of: "[A-Za-z]", options: .regularExpression) != nil
      {
        return true
      }
    }
    return s.range(of: "^[a-z]{4}-[a-z]{4}-[a-z]{4}-[a-z]{4}$", options: .regularExpression) != nil
  }
  func keyfile(_ u: URL) -> Bool {
    let n = u.lastPathComponent.lowercased()
    return ["key", "pem", "p12", "p8", "env", "keychain-db", "mobileprovision"].contains(u.pathExtension.lowercased())
      || n.hasPrefix(".env") || n.hasPrefix("id_") || u.path.contains("/keys/")
      || (["txt", "json", "md", ""].contains(u.pathExtension.lowercased())
        && ((try? u.resourceValues(forKeys: [.fileSizeKey]).fileSize) ?? 0) < 4000
        && keyish((try? String(contentsOf: u, encoding: .utf8)) ?? ""))
  }
  func drop() {
    drag = false
    moving = nil
    seat = nil
    old = nil
    let dz = shook
    shook = false
    if dz { shakeCool = ProcessInfo.processInfo.systemUptime + 3 }
    if !dz, let n = raw() {
      let c = NSPoint(x: win.frame.midX, y: win.frame.minY + H * 0.4)
      let w = H * 1.24
      let L: [(Int, CGFloat)] = [
        (0, c.x > n.r.minX - 70 && c.x < n.r.maxX + 70 ? abs(c.y - 25 - n.r.maxY) : 9999),
        (1, c.y > n.r.minY && c.y < n.r.maxY ? abs(c.x - n.r.maxX) : 9999),
        (-1, c.y > n.r.minY && c.y < n.r.maxY ? abs(c.x - n.r.minX) : 9999),
      ]
      if let b = L.min(by: { $0.1 < $1.1 }), b.1 < 200, room(n, b.0) >= H * 0.45 {
        benched = 0
        pin = (n.id, b.0)
        if b.0 == 0 {
          rx = min(1, max(0, (win.frame.minX - n.r.minX) / max(1, n.r.width - w)))
        } else {
          ry = min(0.95, max(0.05, (c.y - n.r.minY) / n.r.height))
        }
        var k = n
        k.side = b.0
        go(k)
        return
      }
    }
    benched = ProcessInfo.processInfo.systemUptime + 7200
    falling = true
    vy = 0
    fallFrom = win.frame.minY
  }
  func userContentController(_ c: WKUserContentController, didReceive m: WKScriptMessage) {
    guard let d = m.body as? [String: Any] else { return }
    if let p = d["play"] as? Bool {
      playing = p
      playCap = (d["cap"] as? Double).flatMap { $0 > 0 ? $0 : nil } ?? 360
    }
    if let dx = d["move"] as? Double {
      var o = win.frame.origin
      o.x += dx
      let a = area
      if o.x < a.minX - 40 || o.x > a.maxX - win.frame.width + 40 {
        js("pet.wall()")
      } else {
        win.setFrameOrigin(o)
        ud.set(Double(o.x), forKey: "x")
      }
    }
    if let b = d["tip"] as? String, let q = Data(base64Encoded: b) {
      if let t = TipPic(q, d["w"] as? Double ?? 0, d["eye"] as? Double ?? 0, (d["p"] as? Int) == 1) {
        tipPic = t
        t.save(q)
      }
      if let w = tipWait {
        w.perform()
        w.cancel()
      }
    }
    if d["on"] != nil { swapIn() }
    if let o = d["obub"] { bubSet(o) }
    if let h = d["hang"] as? Bool { hang = h }
    if d["ready"] != nil { hang = false }
    if let o = d["ducks"] { ducks.set(o, win, work) }
    if let b = d["hands"] as? String { handV.image = b.isEmpty ? nil : Data(base64Encoded: b).flatMap { NSImage(data: $0) } }
    if (d["log"] as? String)?.hasPrefix("ack") == true {
      dueUp = nil
      if !waving.isEmpty { fetch() }
    }
    if let i = d["nodMark"] as? Int {
      nodMarkTap(i)
      touchAt = ProcessInfo.processInfo.systemUptime
    }
    if let k = d["nod"] as? String, let i = d["id"] as? Int {
      nodTap(k, i)
      touchAt = ProcessInfo.processInfo.systemUptime
    }
    if d["deal"] != nil || d["drag"] != nil
      || (d["log"] as? String).map({ ["kiss", "pat", "hug", "ack", "lift"].contains(String($0.split(separator: " ").first ?? "")) }) == true
    {
      touchAt = ProcessInfo.processInfo.systemUptime
    }
    if d["ready"] != nil {
      if !ud.bool(forKey: "met"), meet < 0 {
        meet = 0
        meetAt = tickNow
      } else if meet < 0, !trusted, !ud.bool(forKey: "door"), !ud.bool(forKey: "noteach") {
        meet = 3
        meetAt = tickNow
      } else if meet < 0, axLost() {
        meet = 6
        meetAt = tickNow
      }
      if fmOn { radio.say() }
      js("pet.vol(\(radio.vol),true)")
      js("pet.lang('\(lang)')")
      if let v = ud.string(forKey: "voice"), ["清脆", "少年", "慵懒", "低沉"].contains(v) { js("pet.voice('\(v)')") }
      js("pet.mute(\(ud.bool(forKey: "mute")))")
      if let a = ud.string(forKey: "carry"), App.ACC.contains(a) { js("pet.carry('\(a)',true)") }
      if let g = App.guestCode("qq人:" + (ud.string(forKey: "guest") ?? "")) {
        web.evaluateJavaScript(
          "window.pet&&void pet.guest('\(g)',true).then(()=>{if('\(ud.string(forKey: "head") ?? "")'==='客人')pet.head('客人')})",
          completionHandler: nil)
      }
      for k in ["look", "frames", "head"] { if let v = ud.string(forKey: k) { run((k == "look" ? "style " : k + " ") + v) } }
      if let s = seat { js("pet.perch(true,\(s.side),false)") }
      if !woke {
        woke = true
        if !work {
          if perchOn, seat == nil, let n = front() {
            moving = n
            arrive()
          } else {
            show()
          }
        }
      }
      if !work { js("pet.awake(\(shown))") }
    }
    if let i = d["skin"] as? Int, i >= 100000, let b = d["png"] as? String, let q = Data(base64Encoded: b) {
      notes?.skin(i, q)
    } else if let i = d["skin"] as? Int, let b = d["png"] as? String, let q = Data(base64Encoded: b), let m0 = NSImage(data: q) {
      let m = cardsV?.write(i, q) ?? m0
      cardsV?.skins[i] = m
      cardsV?.iv[i]?.image = m
    }
    if let L = d["slipRects"] as? [[Double]] { slipRects = L.map { (Int($0[0]), NSRect(x: $0[1], y: $0[2], width: $0[3], height: $0[4])) } }
    if let v = d["vol"] as? Double { radio.vol = Float(v) }
    if let k = d["fm"] as? String { fmGo(["left", "right", "off"].contains(k) ? k : "spin") }
    if let k = d["deal"] as? Int { if k == 0 { if cardsV?.closing == 0 { fold() } } else { unfold() } }
    if d["ready"] != nil { showSlips(false) }
    if d["ready"] != nil {
      bubSet(0)
      ducks.set(0, win, work)
      duckN = nil
    }
    if let g = d["guest"] as? String, App.guestCode("qq人:" + g) != nil {
      ud.set(g, forKey: "guest")
      ud.set("客人", forKey: "head")
    }
    if d["alive"] != nil { alive = ProcessInfo.processInfo.systemUptime }

    if d["crack"] != nil { crack() }
    if d["ducked"] != nil, duckAt > 0 { arrive() }
    if let n = d["rolled"] as? Int { offer(n) }
    if d["drag"] != nil {
      duckAt = 0
      seat = nil
      moving = nil
      old = nil
      surface()
      upright()
      let m = NSEvent.mouseLocation
      off = NSPoint(x: m.x - win.frame.minX, y: m.y - win.frame.minY)
      drag = true
      shake.reset(win.frame.minX)
      shook = false
    }
    if d["drop"] != nil, drag { drop() }
  }
  @objc func doWork() { setWork(!work) }
  static let words: [String: [String: String]] =
    Bundle.main.url(forResource: "words", withExtension: "json").flatMap { try? Data(contentsOf: $0) }.flatMap {
      try? JSONSerialization.jsonObject(with: $0) as? [String: [String: String]]
    } ?? [:]
  static let LANGS = ["中文": "zh", "English": "en", "日本語": "ja"]
  var lang: String {
    ud.string(forKey: "lang").flatMap { App.LANGS.values.contains($0) ? $0 : nil }
      ?? {
        let l = Locale.preferredLanguages.first ?? "zh"
        return l.hasPrefix("ja") ? "ja" : l.hasPrefix("zh") ? "zh" : "en"
      }()
  }
  var pet: String {
    let n = (ud.string(forKey: "name") ?? "").trimmingCharacters(in: .whitespacesAndNewlines)
    return n.isEmpty ? "Sill" : n
  }
  @objc func doName() {
    let a = NSAlert()
    let f = NSTextField(frame: NSRect(x: 0, y: 0, width: 200, height: 24))
    a.messageText = tr("他叫什么？")
    a.icon = App.pic("脑袋-" + (ud.string(forKey: "head") ?? "狐狸")) ?? NSApp.applicationIconImage
    f.stringValue = ud.string(forKey: "name") ?? ""
    f.placeholderString = "Sill"
    a.accessoryView = f
    a.addButton(withTitle: tr("好"))
    a.addButton(withTitle: tr("取消"))
    a.window.initialFirstResponder = f
    NSApp.activate(ignoringOtherApps: true)
    if a.runModal() == .alertFirstButtonReturn {
      let n = String(f.stringValue.trimmingCharacters(in: .whitespacesAndNewlines).prefix(12))
      let was = pet
      ud.set(n, forKey: "name")
      if pet != was { call(pet) }
    }
  }
  func call(_ n: String) {
    let q = String(data: try! JSONEncoder().encode([n + (lang == "zh" ? "！" : "!")]), encoding: .utf8)!
    js("pet.say(\(q)[0])")
  }
  static func T(_ t: String) -> String {
    let l =
      UserDefaults.standard.string(forKey: "lang").flatMap { LANGS.values.contains($0) ? $0 : nil }
      ?? {
        let l = Locale.preferredLanguages.first ?? "zh"
        return l.hasPrefix("ja") ? "ja" : l.hasPrefix("zh") ? "zh" : "en"
      }()
    return words[l]?[t] ?? t
  }
  func tr(_ t: String) -> String {
    if t == "脑袋" { return "Your " + pet }
    let p = t.components(separatedBy: "  ")
    return (App.words[lang]?[p[0]] ?? p[0]) + (p.count > 1 ? "  " + p[1] : "")
  }
  func trAll(_ m: NSMenu) {
    for i in m.items {
      if i.representedObject == nil { i.representedObject = i.title }
      i.title = tr(i.title)
      if let s = i.submenu { trAll(s) }
    }
  }
  func fill(_ menu: NSMenu) {
    build(menu)
    trAll(menu)
  }
  @objc func doVoice(_ s: NSMenuItem) { run("voice " + s.key) }
  @objc func doLang(_ s: NSMenuItem) {
    ud.set(App.LANGS[s.key] ?? "zh", forKey: "lang")
    js("pet.lang('\(lang)')")
    js("pet.say('你好呀')")
  }
  static var pics: [String: NSImage] = [:]
  static func pic(_ n: String) -> NSImage? {
    if let i = pics[n] { return i }
    guard let u = Bundle.main.url(forResource: n, withExtension: "png", subdirectory: "thumbs"), let i = NSImage(contentsOf: u) else {
      return nil
    }
    i.size = NSSize(width: 38, height: 38)
    pics[n] = i
    return i
  }
  func build(_ menu: NSMenu) {
    func icon(_ n: String) -> NSImage? {
      let i = App.pic("图标-" + n)
      i?.size = NSSize(width: 18, height: 18)
      return i
    }
    func one(_ m: NSMenu, _ t: String, _ i: String, _ a: Selector?, _ on: Bool = false) {
      let k = NSMenuItem(title: t, action: a, keyEquivalent: "")
      k.target = self
      k.image = icon(i)
      k.state = on ? .on : .off
      m.addItem(k)
    }
    func box(_ m: NSMenu, _ t: String, _ i: String) -> NSMenu {
      let k = NSMenuItem(title: t, action: nil, keyEquivalent: "")
      let s = NSMenu()
      k.image = icon(i)
      k.submenu = s
      m.addItem(k)
      return s
    }
    func list(_ m: NSMenu, _ t: String, _ i: String, _ L: [String], _ a: Selector, _ on: String = "", pics: Bool = false) {
      let s = box(m, t, i)
      for x in L {
        let k = NSMenuItem(title: x, action: a, keyEquivalent: "")
        k.target = self
        if pics { k.image = App.pic(t + "-" + x) }
        k.state = x == on ? .on : .off
        s.addItem(k)
      }
    }
    if work {
      one(menu, "叫小人回来  ⌃⌥K", "叫小人回来", #selector(doWork))
      one(menu, "新便利贴", "新便利贴", #selector(doNote))
      menu.addItem(.separator())
      one(menu, "退出", "让他先回去", #selector(bye))
      return
    }
    one(menu, "新便利贴", "新便利贴", #selector(doNote))
    one(menu, "世界角落 FM", "世界角落 FM", #selector(doFm), fmOn)
    mateMenu(box(menu, "陪谁干活", "动一动"))
    one(menu, "上班模式  ⌃⌥K", "上班模式", #selector(doWork))
    menu.addItem(.separator())
    list(
      menu, "脑袋", "脑袋", HEADS + (ud.string(forKey: "guest") != nil ? ["客人"] : []), #selector(doHead), ud.string(forKey: "head") ?? "狐狸",
      pics: true)
    if let h = menu.items.last?.submenu {
      let cur = ud.string(forKey: "head") ?? "狐狸"
      for n in rolled {
        let t = "№" + String(format: "%04d", n % 10000)
        let k = NSMenuItem(title: t, action: #selector(doHead), keyEquivalent: "")
        k.target = self
        k.representedObject = "摇:\(n)"
        k.state = cur == "摇:\(n)" ? .on : .off
        k.keyEquivalentModifierMask = []
        k.image = App.rollPic(n)
        if k.image == nil, cur == "摇:\(n)" { shootRoll(n) }
        h.addItem(k)
        let x = NSMenuItem(title: "删掉  " + t, action: #selector(doUnroll), keyEquivalent: "")
        x.target = self
        x.representedObject = n
        x.image = k.image
        x.keyEquivalentModifierMask = .option
        x.isAlternate = true
        h.addItem(x)
      }
      one(h, "摇一个", "摇一个", #selector(doRoll))
      h.addItem(.separator())
      let k = NSMenuItem(title: "改名…", action: #selector(doName), keyEquivalent: "")
      k.target = self
      h.addItem(k)
    }
    let acc = ud.string(forKey: "carry").flatMap { App.ACC.contains($0) ? $0 : nil }
    one(menu, acc.map { tr("配饰") + (lang == "en" ? ": " : "：") + tr($0) } ?? "配饰", "换衣服", #selector(doAcc))
    if acc != nil { one(menu, "摘掉", "", #selector(doAccOff)) }
    list(menu, "画风", "画风", LOOKS, #selector(doLook), ud.string(forKey: "look") ?? "原样")
    menu.addItem(.separator())
    one(menu, "帮我抱着复制过的", "帮我抱着复制过的", #selector(doSlips), slipsOn)
    if slipsOn { one(menu, "帮我填表", "点牌", #selector(doKnow), trusted && (ud.object(forKey: "know") == nil || ud.bool(forKey: "know"))) }
    one(menu, "扒在我窗口上", "扒在我窗口上", #selector(doPerch), perchOn && benched < ProcessInfo.processInfo.systemUptime)
    one(menu, ud.bool(forKey: "mute") ? "让他出声" : "让他小声点（静音）", ud.bool(forKey: "mute") ? "出声" : "静音", #selector(doMute))
    let m = box(menu, "更多", "更多")
    if slipsOn { one(m, "点牌直接贴过去", "直接贴", #selector(doTap), tapOn && trusted) }
    if slipsOn { one(m, "关了也记得", "保留", #selector(doKeep), keepOn) }
    if slipsOn, !noApps.isEmpty {
      let s = box(m, "不收的 App", "不收")
      for (id, n) in noApps.sorted(by: { $0.value < $1.value }) {
        let k = NSMenuItem(title: n, action: #selector(doYesApp), keyEquivalent: "")
        k.target = self
        k.representedObject = [id, n]
        k.toolTip = App.T("点一下放回来")
        if let u = NSWorkspace.shared.urlForApplication(withBundleIdentifier: id) {
          let ic = NSWorkspace.shared.icon(forFile: u.path)
          ic.size = NSSize(width: 16, height: 16)
          k.image = ic
        }
        s.addItem(k)
      }
    }
    list(m, "牌面", "牌面", ["玻璃", "跟他同款"], #selector(doInk), inkedOn ? "跟他同款" : "玻璃")
    list(m, "大小", "大小", ["小", "中", "大"], #selector(doSize), [180: "小", 215: "中", 250: "大"][Int(H)] ?? "")
    list(m, "声音", "出声", ["清脆", "少年", "慵懒", "低沉"], #selector(doVoice), ud.string(forKey: "voice") ?? "清脆")
    list(m, "语言", "语言", ["中文", "English", "日本語"], #selector(doLang), App.LANGS.first { $0.value == lang }?.key ?? "中文")
    m.addItem(.separator())
    one(m, "给项目点星星", "星星", #selector(doStar))
    if m.items.last?.image == nil { m.items.last?.image = NSImage(systemSymbolName: "star", accessibilityDescription: nil) }
    menu.addItem(.separator())
    one(menu, "退出", "让他先回去", #selector(bye))
    one(menu, "卸载 Sill…", "卸载", #selector(doGone))
  }
  @objc func doAct(_ s: NSMenuItem) { run("act " + s.key) }
  @objc func doHead(_ s: NSMenuItem) { run("head " + s.key) }
  @objc func doLook(_ s: NSMenuItem) { run("style " + s.key) }
  @objc func doFrames(_ s: NSMenuItem) { run("frames " + s.key) }
  @objc func doScarf() {
    let b = !ud.bool(forKey: "scarf")
    ud.set(b, forKey: "scarf")
    js("pet.wear('\(b ? "围巾" : "光着")')")
  }
  static let ACC = ["橘子", "煎蛋", "鸭子", "菱形", "感叹号", "葱", "山葵", "马桶塞"]
  @objc func doAcc() {
    let o = ud.string(forKey: "carry0")
    let n = App.ACC.filter { $0 != o }.randomElement()!
    ud.set(n, forKey: "carry")
    ud.set(n, forKey: "carry0")
    js("pet.carry('\(n)')")
  }
  @objc func doAccOff() {
    ud.removeObject(forKey: "carry")
    js("pet.carry(null)")
  }
  @objc func doWear(_ s: NSMenuItem) { run("wear " + s.key) }
  @objc func doSize(_ s: NSMenuItem) {
    let h: CGFloat = ["小": 180, "中": 215, "大": 250][s.key] ?? 215
    ud.set(Double(h), forKey: "size")
    if let n = seat {
      setF(place(n))
    } else {
      let c = win.frame.midX
      let w = h * 1.24
      setF(NSRect(x: c - w / 2, y: area.minY - 11, width: w, height: h))
    }
  }
  @objc func doPerch() {
    if perchOn, benched > ProcessInfo.processInfo.systemUptime {
      benched = 0
      return
    }
    ud.set(!perchOn, forKey: "perch")
    calm = 0
    benched = 0
    if !perchOn, seat != nil { leave() }
  }
  @objc func doStar() { NSWorkspace.shared.open(URL(string: "https://github.com/idleprocesscc/sill")!) }
  @objc func doInk(_ s: NSMenuItem) { ud.set(s.key != "玻璃", forKey: "inked") }
  @objc func doSlips() {
    ud.set(!slipsOn, forKey: "slips")
    if !slipsOn { doBurn() }
  }
  @objc func doBurn() { burnAll() }
  @objc func doNote() {
    let c = headC
    notes?.add("", NSPoint(x: c.x + (c.x > area.midX ? -170 : 170), y: c.y + 30), write: true)
  }
  @objc func doMute() {
    let b = !ud.bool(forKey: "mute")
    ud.set(b, forKey: "mute")
    js("pet.mute(\(b))")
  }
  @objc func again() {
    let c = NSWorkspace.OpenConfiguration()
    c.createsNewApplicationInstance = true
    c.activates = false
    NSWorkspace.shared.openApplication(at: Bundle.main.bundleURL, configuration: c) { _, _ in
      DispatchQueue.main.async { NSApp.terminate(nil) }
    }
  }
  func ears() {
    let b = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
    let i = NSImage(size: NSSize(width: 18, height: 18), flipped: false) { _ in
      func P(_ L: [(CGFloat, CGFloat)]) -> NSBezierPath {
        let p = NSBezierPath()
        for (k, q) in L.enumerated() {
          let z = NSPoint(x: q.0, y: q.1)
          k == 0 ? p.move(to: z) : p.line(to: z)
        }
        p.close()
        return p
      }
      NSColor.black.setFill()
      let h = P([(3.4, 5), (3, 15.6), (7.4, 11.4), (10.6, 11.4), (15, 15.6), (14.6, 5)])
      for x in [6.1, 10.3] as [CGFloat] { h.append(P([(x, 7), (x, 9.2), (x + 1.6, 9.2), (x + 1.6, 7)]).reversed) }
      h.fill()
      P([(1, 2.6), (1, 3.9), (17, 3.9), (17, 2.6)]).fill()
      return true
    }
    i.isTemplate = true
    b.button?.image = i
    b.button?.toolTip = pet
    let m = NSMenu()
    m.delegate = self
    b.menu = m
    bar = b
  }
  func menuNeedsUpdate(_ m: NSMenu) {
    guard m === bar?.menu else { return }
    m.removeAllItems()
    for (t, i, a, k) in [
      ("叫他出来", "叫小人回来", #selector(callOut), false), ("上班模式", "上班模式", #selector(doWork), work), ("重新启动", "重新启动", #selector(again), false),
      ("退出", "让他先回去", #selector(bye), false),
    ] as [(String, String, Selector, Bool)] {
      if i == "重新启动" { m.addItem(.separator()) }
      let x = NSMenuItem(title: tr(t), action: a, keyEquivalent: "")
      x.target = self
      x.state = k ? .on : .off
      let p = App.pic("图标-" + i)
      p?.size = NSSize(width: 18, height: 18)
      x.image = p
      m.addItem(x)
    }
  }
  @objc func callOut() { rescue() }
  func applicationShouldHandleReopen(_ a: NSApplication, hasVisibleWindows f: Bool) -> Bool {
    rescue()
    return false
  }
  func rescue() {
    tipWait?.cancel()
    tipWait = nil
    rising = false
    sinking = false
    sinkSide = nil
    ud.set(false, forKey: "work")
    chipLone = false
    chipW?.orderOut(nil)
    tagW?.orderOut(nil)
    if cardsV != nil { fold() }
    seat = nil
    moving = nil
    old = nil
    want = nil
    drag = false
    falling = false
    asleep = false
    forceNap = nil
    calm = 60
    let A = (NSScreen.main ?? NSScreen.screens[0]).visibleFrame
    let w = H * 1.24
    surface()
    setF(NSRect(x: A.midX - w / 2, y: A.midY - H / 2, width: w, height: H))
    win.alphaValue = 1
    shown = true
    alive = tickNow
    js("pet.awake(true)")
    js("pet.sleep(false)")
    js("pet.ground()")
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.4) { [weak self] in self?.js("pet.act('挥手')") }
  }
  @objc func bye() {
    nod.stop()
    NSApp.terminate(nil)
  }
  @objc func doGone() {
    let a = NSAlert()
    a.alertStyle = .warning
    a.messageText = tr("卸载 Sill？")
    a.informativeText = tr(
      "会删掉：\n· 「替我点头」装进各 agent 配置里的钩子（只拆 Sill 加的那几条，别的原样不动）\n· 剪贴板存档、便签和所有设置\n· 钥匙串里 Sill 的那把钥匙\n· 开机自启\n· Sill 本身（挪进废纸篓）\n\n删了找不回来。系统设置里给过的权限要你自己删，卸载完会帮你打开那一页。"
    )
    let b = a.addButton(withTitle: tr("卸载"))
    b.hasDestructiveAction = true
    b.keyEquivalent = ""
    let c = a.addButton(withTitle: tr("取消"))
    c.keyEquivalent = "\r"
    NSApp.activate(ignoringOtherApps: true)
    guard a.runModal() == .alertFirstButtonReturn else { return }
    nod.stop()
    for w in NSApp.windows { w.orderOut(nil) }
    if let b = bar { NSStatusBar.system.removeStatusItem(b) }
    let w = Gone.here()
    WKWebsiteDataStore.default().removeData(ofTypes: WKWebsiteDataStore.allWebsiteDataTypes(), modifiedSince: .distantPast) { [weak self] in
      let bad = Gone.run(w)
      let t = { (x: String) in self?.tr(x) ?? App.T(x) }
      let e = NSAlert()
      e.messageText = t(bad.isEmpty ? "卸载好了" : "卸载完了，有几步没做成：")
      e.informativeText =
        (bad.isEmpty ? "" : bad.map { "· " + $0 }.joined(separator: "\n") + "\n\n")
        + t("还差一步：系统设置 → 隐私与安全性 → {} 里那一行要你自己删。点「好」帮你打开那一页。").replacingOccurrences(of: "{}", with: t(App.paneName))
      e.addButton(withTitle: t("好"))
      NSApp.activate(ignoringOtherApps: true)
      e.runModal()
      if let u = URL(string: App.paneURL) { NSWorkspace.shared.open(u) }
      Gone.sweep(w)
      exit(0)
    }
  }
}
enum Gone {
  struct Where { let home: URL, box: URL, tmp: URL, bid: String, app: URL?, real: Bool }
  struct Oops: LocalizedError { let errorDescription: String? }
  static func here() -> Where {
    Where(
      home: FileManager.default.homeDirectoryForCurrentUser, box: App.BOX, tmp: FileManager.default.temporaryDirectory,
      bid: Bundle.main.bundleIdentifier ?? "", app: Bundle.main.bundleURL, real: true)
  }
  static func there(_ u: URL) -> Bool { (try? FileManager.default.attributesOfItem(atPath: u.path)) != nil }
  static func rm(_ u: URL) throws { if there(u) { try FileManager.default.removeItem(at: u) } }
  static func plist(_ b: String) -> URL {
    FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent("Library/Preferences/\(b).plist")
  }
  static func okBid(_ b: String) -> Bool {
    b.contains(".") && b.range(of: "^[A-Za-z0-9][A-Za-z0-9.-]*$", options: .regularExpression) != nil && !b.contains("..")
  }
  static func run(_ w: Where) -> [String] {
    let fm = FileManager.default
    var bad: [String] = []
    func step(_ name: String, _ f: () throws -> Void) {
      do { try f() } catch { bad.append(App.T(name) + "：" + error.localizedDescription) }
    }
    let bidOK = okBid(w.bid)
    step("钩子") {
      Nod.home = w.home
      Nod.box = w.box
      var why: [String] = []
      for e in Nod.plan(false) {
        var e = e
        if e.who != "Sill", let t = e.new, t.trimmingCharacters(in: .whitespacesAndNewlines) == "{}",
          !((try? fm.contentsOfDirectory(atPath: e.url.deletingLastPathComponent().path)) ?? []).contains(where: {
            $0.hasPrefix(e.url.lastPathComponent + ".sill-bak-")
          })
        {
          e = Nod.Edit(url: e.url, old: e.old, new: nil, who: e.who)
        }
        if let x = Nod.apply([e], keep: false) { why.append(x) }
      }
      if !why.isEmpty { throw Oops(errorDescription: why.joined(separator: "；")) }
    }
    step("数据目录") { try rm(w.box) }
    step("偏好设置") {
      guard bidOK else { throw Oops(errorDescription: "bundle id") }
      let d = UserDefaults.standard
      d.removePersistentDomain(forName: w.bid)
      d.synchronize()
      if let left = d.persistentDomain(forName: w.bid), !left.isEmpty { throw Oops(errorDescription: "\(left.count)") }
      try? rm(plist(w.bid))
    }
    step("钥匙串") {
      guard bidOK else { throw Oops(errorDescription: "bundle id") }
      SecKeychainSetUserInteractionAllowed(false)
      defer { SecKeychainSetUserInteractionAllowed(true) }
      let q: [String: Any] = [kSecClass as String: kSecClassGenericPassword, kSecAttrService as String: w.bid]
      var r = SecItemDelete(q as CFDictionary)
      var n = 0
      while r == errSecSuccess, n < 64 {
        r = SecItemDelete(q as CFDictionary)
        n += 1
      }
      if w.real { Lock.held = nil }
      guard r == errSecItemNotFound else { throw Oops(errorDescription: (SecCopyErrorMessageString(r, nil) as String?) ?? "\(r)") }
    }
    step("开机自启") {
      if w.real {
        let s = SMAppService.mainApp
        if s.status == .enabled || s.status == .requiresApproval { try s.unregister() }
      }
      guard let a = w.app?.standardizedFileURL.path, a.hasSuffix(".app") else { return }
      let d = w.home.appendingPathComponent("Library/LaunchAgents")
      for f in (try? fm.contentsOfDirectory(at: d, includingPropertiesForKeys: nil)) ?? [] where f.pathExtension == "plist" {
        guard let p = NSDictionary(contentsOf: f) as? [String: Any] else { continue }
        let L = [p["Program"] as? String].compactMap { $0 } + ((p["ProgramArguments"] as? [String]) ?? [])
        guard L.contains(where: { $0 == a || $0 == a + "/" || $0.hasPrefix(a + "/Contents/") }) else { continue }
        if w.real, let l = p["Label"] as? String { _ = Nod.sh("/bin/launchctl", ["bootout", "gui/\(getuid())/\(l)"], 5) }
        try fm.removeItem(at: f)
      }
    }
    step("缓存") {
      var L = [w.tmp.appendingPathComponent("sill-out")]
      if bidOK {
        L +=
          ["WebKit", "Caches", "HTTPStorages"].map { w.home.appendingPathComponent("Library/\($0)/\(w.bid)") } + [
            w.home.appendingPathComponent("Library/Saved Application State/\(w.bid).savedState")
          ]
      }
      var why: [String] = []
      for u in L { do { try rm(u) } catch { why.append(u.lastPathComponent + "：" + error.localizedDescription) } }
      if !why.isEmpty { throw Oops(errorDescription: why.joined(separator: "；")) }
    }
    step("挪进废纸篓") { if let a = w.app, a.pathExtension == "app" { try fm.trashItem(at: a, resultingItemURL: nil) } }
    return bad
  }
  static func sweep(_ w: Where) {
    try? rm(w.box)
    if okBid(w.bid) {
      UserDefaults.standard.removePersistentDomain(forName: w.bid)
      UserDefaults.standard.synchronize()
      try? rm(plist(w.bid))
    }
  }
}
let app = NSApplication.shared
let dg = App()
app.delegate = dg
app.setActivationPolicy(.accessory)
app.run()
