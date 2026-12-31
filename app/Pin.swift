import AppKit

enum Pin {
  static var kind = 1
  static func c(_ h: UInt32, _ a: CGFloat = 1) -> NSColor {
    NSColor(red: CGFloat(h >> 16 & 255) / 255, green: CGFloat(h >> 8 & 255) / 255, blue: CGFloat(h & 255) / 255, alpha: a)
  }
  static func poly(_ q: [NSPoint]) -> NSBezierPath {
    let p = NSBezierPath()
    p.move(to: q[0])
    q.dropFirst().forEach { p.line(to: $0) }
    p.close()
    return p
  }
  static func draw(_ c0: NSPoint, _ r: CGFloat, up: CGFloat) {
    let O: [(CGFloat, CGFloat)] = [(0.22, -1.0), (0.86, -0.56), (0.98, 0.20), (0.52, 0.88), (-0.28, 0.98), (-0.94, 0.42), (-0.86, -0.50)]
    let c = NSPoint(x: c0.x + up * r * 0.16, y: c0.y - up * r * 0.42)
    let at = { (v: (CGFloat, CGFloat), k: CGFloat) in NSPoint(x: c.x + v.0 * r * k, y: c.y + v.1 * r * k) }
    let o = O.map { at($0, 1) }
    let on = up < 0.5
    let S = NSPoint(x: c0.x - r * (on ? 0.26 : 0.92), y: c0.y + r * (on ? 0.22 : 0.80))
    let k: CGFloat = on ? 0.98 : 0.86
    Pin.c(0x5a2a16, 0.30).setFill()
    poly(O.map { NSPoint(x: S.x + $0.0 * r * k, y: S.y + $0.1 * r * k) }).fill()
    let p = poly(o)
    Pin.c(0xcf4334).setFill()
    p.fill()
    NSGraphicsContext.saveGraphicsState()
    p.addClip()
    if kind > 0 {
      Pin.c(0xa52a1f).setFill()
      poly([o[6], at((-0.30, 0.18), 1), at((0.30, 0.42), 1), o[3], at((0, 2), 1), at((-2, 1), 1)]).fill()
    }
    if kind > 1 {
      Pin.c(0xf0907c).setFill()
      poly([at((0.22, -0.66), 1), at((0.60, -0.40), 1), at((0.52, -0.12), 1), at((0.10, -0.40), 1)]).fill()
    }
    NSGraphicsContext.restoreGraphicsState()
    let L = [o[0], o[6], o[5], o[4], o[3]]
    var seg: [CGFloat] = []
    for i in 0..<4 { seg.append(hypot(L[i + 1].x - L[i].x, L[i + 1].y - L[i].y)) }
    let all = seg.reduce(0, +)
    let W = max(0.9, r * 0.17)
    var run: CGFloat = 0
    Pin.c(0x43180f).setFill()
    for i in 0..<4 {
      let m = max(1, Int(seg[i] / 0.25))
      for j in 0..<m {
        let u = CGFloat(j) / CGFloat(m)
        let d = (run + seg[i] * u) / all
        let w = W * pow(min(1, d / 0.35), 0.8) * pow(min(1, (1 - d) / 0.45), 0.8)
        if w < 0.16 { continue }
        NSBezierPath(
          ovalIn: NSRect(x: L[i].x + (L[i + 1].x - L[i].x) * u - w / 2, y: L[i].y + (L[i + 1].y - L[i].y) * u - w / 2, width: w, height: w)
        ).fill()
      }
      run += seg[i]
    }
  }
}
