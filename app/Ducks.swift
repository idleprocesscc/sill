import AppKit

final class Ducks {
  private var p: NSPanel?, at: NSPoint?, rep: NSBitmapImageRep?
  private let v = Pad()
  private var n = 0
  var onTap: ((Double, Double) -> Void)? {
    get { v.onTap }
    set { v.onTap = newValue }
  }
  func set(_ o: Any, _ win: NSWindow, _ off: Bool) {
    guard let d = o as? [String: Any], let x = d["x"] as? Double, let w = d["w"] as? Double, let h = d["h"] as? Double, w > 0, h > 0 else {
      at = nil
      rep = nil
      p?.ignoresMouseEvents = true
      p?.orderOut(nil)
      return
    }
    let panel = p ?? make(win)
    if let b = d["png"] as? String, let q = Data(base64Encoded: b), let i = NSImage(data: q) {
      i.size = NSSize(width: w, height: h)
      v.image = i
      rep = NSBitmapImageRep(data: q)
    }
    if at == nil || d["fresh"] != nil {
      let f = win.frame
      let s = (win.screen ?? NSScreen.screens.first { $0.frame.intersects(f) } ?? NSScreen.main!).visibleFrame
      at = NSPoint(x: min(max(f.minX + CGFloat(x), s.minX), s.maxX - CGFloat(w)), y: s.minY - CGFloat(d["foot"] as? Double ?? 0))
    }
    let r = NSRect(origin: at!, size: NSSize(width: w, height: h))
    if panel.frame != r { panel.setFrame(r, display: true) }
    tick(win, off)
  }
  func tick(_ win: NSWindow, _ off: Bool) {
    guard let p = p else { return }
    if off || at == nil || !win.isVisible {
      if p.isVisible { p.orderOut(nil) }
      p.ignoresMouseEvents = true
      return
    }
    if !p.isVisible { p.order(.below, relativeTo: win.windowNumber) }
    n += 1
    if n % 3 == 0, NSEvent.pressedMouseButtons & 1 == 0 {
      let g = !solid(NSEvent.mouseLocation, p.frame)
      if p.ignoresMouseEvents != g { p.ignoresMouseEvents = g }
    }
  }
  private func solid(_ m: NSPoint, _ f: NSRect) -> Bool {
    guard let r = rep, f.insetBy(dx: -3, dy: -3).contains(m) else { return false }
    let sx = CGFloat(r.pixelsWide) / f.width
    let sy = CGFloat(r.pixelsHigh) / f.height
    for (dx, dy) in [(0, 0), (3, 0), (-3, 0), (0, 3), (0, -3)] as [(CGFloat, CGFloat)] {
      let px = Int((m.x + dx - f.minX) * sx)
      let py = Int((f.maxY - m.y - dy) * sy)
      if px >= 0, py >= 0, px < r.pixelsWide, py < r.pixelsHigh, (r.colorAt(x: px, y: py)?.alphaComponent ?? 0) > 0.35 { return true }
    }
    return false
  }
  private func make(_ win: NSWindow) -> NSPanel {
    let p = NSPanel(
      contentRect: NSRect(x: 0, y: 0, width: 10, height: 10), styleMask: [.borderless, .nonactivatingPanel], backing: .buffered,
      defer: false)
    p.isOpaque = false
    p.backgroundColor = .clear
    p.hasShadow = false
    p.ignoresMouseEvents = true
    p.hidesOnDeactivate = false
    p.level = win.level
    p.collectionBehavior = win.collectionBehavior
    v.imageScaling = .scaleAxesIndependently
    p.contentView = v
    self.p = p
    return p
  }
}
private final class Pad: NSImageView {
  var onTap: ((Double, Double) -> Void)?
  override func acceptsFirstMouse(for e: NSEvent?) -> Bool { true }
  override func mouseDown(with e: NSEvent) {
    let q = convert(e.locationInWindow, from: nil)
    onTap?(Double(q.x), Double(bounds.height - q.y))
  }
}
