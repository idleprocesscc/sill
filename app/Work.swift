import AppKit

final class TipPic {
  let img: NSImage, top: CGFloat, cx: CGFloat, wide: CGFloat, eye: CGFloat, full: CGFloat, flat: Bool
  static let U = App.BOX.appendingPathComponent("tip.png")
  init?(_ d: Data, _ w: Double, _ eye: Double, _ flat: Bool) {
    guard let r = NSBitmapImageRep(data: d), r.pixelsWide > 20, w > 20 else { return nil }
    let k = CGFloat(r.pixelsWide) / w
    let W = r.pixelsWide
    let H = r.pixelsHigh
    var t = -1
    var l = W
    var g = 0
    guard let c = r.cgImage,
      let x = CGContext(
        data: nil, width: W, height: H, bitsPerComponent: 8, bytesPerRow: W * 4, space: CGColorSpaceCreateDeviceRGB(),
        bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)
    else { return nil }
    x.draw(c, in: CGRect(x: 0, y: 0, width: W, height: H))
    guard let p = x.data?.assumingMemoryBound(to: UInt8.self) else { return nil }
    for y in 0..<H {
      var hit = 0
      for i in 0..<W where p[(y * W + i) * 4 + 3] > 120 {
        hit += 1
        if t >= 0, y < t + Int(CGFloat(H) * 0.22) {
          l = min(l, i)
          g = max(g, i)
        }
      }
      if t < 0, hit > 2 { t = y }
    }
    guard t >= 0, g > l else { return nil }
    let m = NSImage(size: NSSize(width: CGFloat(W) / k, height: CGFloat(H) / k))
    m.addRepresentation(r)
    img = m
    top = CGFloat(t) / k
    cx = CGFloat(l + g) / 2 / k
    wide = CGFloat(g - l) / k
    self.eye = max(20, min(CGFloat(H) / k * 0.5, CGFloat(eye) - top))
    let h = CGFloat(H) / k
    self.flat = flat
    full = flat ? h * 0.937 + 2 - top : self.eye + h * 0.097 + 2
  }
  func save(_ d: Data) {
    try? FileManager.default.createDirectory(at: App.BOX, withIntermediateDirectories: true)
    try? d.write(to: TipPic.U)
    UserDefaults.standard.set([Double(img.size.width), Double(eye + top), flat ? 1 : 0], forKey: "tip")
  }
  static func load() -> TipPic? {
    guard let d = try? Data(contentsOf: U), let a = UserDefaults.standard.array(forKey: "tip") as? [Double], a.count == 3 else {
      return nil
    }
    return TipPic(d, a[0], a[1], a[2] == 1)
  }
}
final class Nub: NSView {
  weak var boss: App?
  var side = 0, lone = false, over = false, down: NSPoint?, was: CGFloat = 0, moved = false, lift: CGFloat = 0, goal: CGFloat = 0,
    turn: CGFloat = 0, wob: [CGFloat] = [], clock: Timer?
  static let IN: CGFloat = 16
  override var isOpaque: Bool { false }
  override func acceptsFirstMouse(for e: NSEvent?) -> Bool { true }
  var small: CGFloat { max(11, (boss?.H ?? 250) * 0.07) }
  func size(_ p: TipPic) -> NSSize { NSSize(width: p.wide + 24, height: (lone ? 0 : Nub.IN) + lift + 8) }
  override func draw(_ d: NSRect) {
    guard let p = boss?.tipPic, let g = NSGraphicsContext.current?.cgContext else { return }
    let z = size(p)
    if side > 0 {
      g.translateBy(x: 0, y: bounds.height)
      g.rotate(by: -.pi / 2)
    } else if side < 0 {
      g.translateBy(x: bounds.width, y: 0)
      g.rotate(by: .pi / 2)
    }
    if !lone { g.clip(to: CGRect(x: 0, y: Nub.IN - 2, width: z.width, height: z.height)) }
    let y = z.height - 8
    let q = y - p.wide * 0.7
    g.translateBy(x: z.width / 2, y: q)
    g.rotate(by: turn)
    g.translateBy(x: -z.width / 2, y: -q)
    p.img.draw(in: NSRect(x: z.width / 2 - p.cx, y: y - p.img.size.height + p.top, width: p.img.size.width, height: p.img.size.height))
  }
  func twitch() {
    wob = [0.10, -0.09, 0.07, -0.05, 0.02, 0]
    run()
  }
  func run() {
    if clock != nil { return }
    let t = Timer(timeInterval: 1.0 / 12, repeats: true) { [weak self] t in
      guard let s = self, let b = s.boss, b.work || b.rising else {
        t.invalidate()
        self?.clock = nil
        return
      }
      s.lift += (s.goal - s.lift) * (b.sinking || b.rising ? 0.42 : 0.55)
      if b.sinking { s.lift -= 2 }
      s.lift = max(0, s.lift)
      if abs(s.goal - s.lift) < 0.7 { s.lift = s.goal }
      if !s.wob.isEmpty { s.turn = s.wob.removeFirst() }
      b.tipPlace()
      s.needsDisplay = true
      if s.lift == s.goal, s.wob.isEmpty {
        t.invalidate()
        s.clock = nil
      }
    }
    clock = t
    RunLoop.main.add(t, forMode: .common)
  }
  override func updateTrackingAreas() {
    super.updateTrackingAreas()
    trackingAreas.forEach(removeTrackingArea)
    addTrackingArea(NSTrackingArea(rect: bounds, options: [.mouseEnteredAndExited, .activeAlways], owner: self))
  }
  override func mouseEntered(with e: NSEvent) {
    over = true
    boss?.chipTick()
  }
  override func mouseExited(with e: NSEvent) {
    over = false
    boss?.chipTick()
  }
  override func mouseDown(with e: NSEvent) {
    down = NSEvent.mouseLocation
    was = side == 0 ? boss?.chipX ?? 0.8 : boss?.chipY ?? 0.6
    moved = false
  }
  override func mouseDragged(with e: NSEvent) {
    guard let d = down, let b = boss, let r = b.chipOn else { return }
    let m = NSEvent.mouseLocation
    let k = side == 0 ? m.x - d.x : m.y - d.y
    if abs(k) > 4 { moved = true }
    if moved {
      let v = min(0.94, max(0.06, was + k / max(200, side == 0 ? r.width : r.height)))
      if side == 0 { b.chipX = v } else { b.chipY = v }
      b.chipTick(true)
    }
  }
  override func mouseUp(with e: NSEvent) {
    if down != nil, !moved { boss?.chipTap() }
    down = nil
  }
  override func rightMouseDown(with e: NSEvent) {
    let m = NSMenu()
    boss?.fill(m)
    NSMenu.popUpContextMenu(m, with: e, for: self)
  }
  override func draggingEntered(_ s: NSDraggingInfo) -> NSDragOperation {
    over = true
    boss?.chipTick()
    return .copy
  }
  override func draggingUpdated(_ s: NSDraggingInfo) -> NSDragOperation { .copy }
  override func draggingExited(_ s: NSDraggingInfo?) {
    over = false
    boss?.chipTick()
  }
  override func performDragOperation(_ s: NSDraggingInfo) -> Bool {
    over = false
    let n = boss?.slipN ?? 0
    for i in (s.draggingPasteboard.pasteboardItems ?? []).prefix(6) { boss?.hold(i) }
    return (boss?.slipN ?? 0) > n
  }
}
final class Chip: NSView {
  weak var boss: App?
  var side = 1, text = "", red: CGFloat = 0, over = false, pin = false, down: (NSPoint, CGFloat)?, moved = false
  static let IN: CGFloat = 14, HT: CGFloat = 28
  override var isFlipped: Bool { true }
  override var isOpaque: Bool { false }
  override func acceptsFirstMouse(for e: NSEvent?) -> Bool { true }
  static let F = NSFont.systemFont(ofSize: 13, weight: .bold)
  static func wide(_ t: String) -> CGFloat { max(25, ceil((t as NSString).size(withAttributes: [.font: F]).width) + 17) }
  override func draw(_ d: NSRect) {
    let w = bounds.width - Chip.IN - 5
    let h = Chip.HT
    let x0 = Chip.IN
    let y: CGFloat = 4
    if side < 0 {
      let t = NSAffineTransform()
      t.translateX(by: bounds.width, yBy: 0)
      t.scaleX(by: -1, yBy: 1)
      t.concat()
    }
    let q = [
      NSPoint(x: 0, y: y + 0.6), NSPoint(x: x0 + w - 8, y: y), NSPoint(x: x0 + w, y: y + 7.4), NSPoint(x: x0 + w - 0.5, y: y + h - 6.2),
      NSPoint(x: x0 + w - 5.2, y: y + h - 0.2), NSPoint(x: 0, y: y + h),
    ]
    let p = NSBezierPath()
    p.move(to: q[0])
    q.dropFirst().forEach { p.line(to: $0) }
    p.close()
    let c = red > 0 ? (0.89, 0.34, 0.25) : (1, 0.965, 0.886) as (CGFloat, CGFloat, CGFloat)
    let k: CGFloat = over ? 0.97 : 1
    NSGraphicsContext.saveGraphicsState()
    let sh = NSShadow()
    sh.shadowColor = NSColor(white: 0, alpha: 0.26)
    sh.shadowBlurRadius = 3
    sh.shadowOffset = NSSize(width: 0, height: -1)
    sh.set()
    NSColor(red: c.0 * k, green: c.1 * k, blue: c.2 * k, alpha: 1).setFill()
    p.fill()
    NSGraphicsContext.restoreGraphicsState()
    NSGraphicsContext.saveGraphicsState()
    p.addClip()
    let f = NSBezierPath()
    f.move(to: NSPoint(x: x0 - 2, y: y + h * 0.54))
    f.line(to: NSPoint(x: x0 + 14, y: y + h + 1))
    f.line(to: NSPoint(x: 0, y: y + h + 1))
    f.line(to: NSPoint(x: 0, y: y + h * 0.54))
    f.close()
    NSColor(red: 0.45, green: 0.2, blue: 0.14, alpha: 0.2).setFill()
    f.fill()
    NSGraphicsContext.restoreGraphicsState()
    let L = [q[5], q[4], q[3], q[2]]
    var seg: [CGFloat] = []
    for i in 0..<3 { seg.append(hypot(L[i + 1].x - L[i].x, L[i + 1].y - L[i].y)) }
    let all = seg[0] + seg[1] + seg[2] * 0.8
    var run: CGFloat = 0
    NSColor(red: 0.33, green: 0.225, blue: 0.195, alpha: 1).setFill()
    pen: for i in 0..<3 {
      let n = max(1, Int(seg[i] / 0.4))
      for j in 0..<n {
        let u = CGFloat(j) / CGFloat(n)
        let r = (run + seg[i] * u) / all
        if r > 1 { break pen }
        let s = 1.8 * pow(min(1, (1 - r) / 0.7), 0.8)
        if s < 0.2 { continue }
        NSBezierPath(
          ovalIn: NSRect(x: L[i].x + (L[i + 1].x - L[i].x) * u - s / 2, y: L[i].y + (L[i + 1].y - L[i].y) * u - s / 2, width: s, height: s)
        ).fill()
      }
      run += seg[i]
    }
    if pin { Pin.draw(NSPoint(x: x0 + w - 4, y: y + 4.5), 4.2, up: 0) }
    let z = (text as NSString).size(withAttributes: [.font: Chip.F])
    let cx = x0 + w / 2 - 1
    if side < 0 {
      let t = NSAffineTransform()
      t.translateX(by: cx * 2, yBy: 0)
      t.scaleX(by: -1, yBy: 1)
      t.concat()
    }
    (text as NSString).draw(
      at: NSPoint(x: cx - z.width / 2, y: y + h / 2 - z.height / 2),
      withAttributes: [
        .font: Chip.F, .foregroundColor: red > 0 ? NSColor(red: 1, green: 0.97, blue: 0.93, alpha: 1) : INK,
        NSAttributedString.Key(kCTLanguageAttributeName as String): "zh-Hans",
      ])
  }
}
extension App {
  var work: Bool { ud.bool(forKey: "work") }
  var chipY: CGFloat {
    get { CGFloat(ud.object(forKey: "chipY") as? Double ?? 0.62) }
    set { ud.set(Double(newValue), forKey: "chipY") }
  }
  var chipX: CGFloat {
    get { CGFloat(ud.object(forKey: "chipX") as? Double ?? 0.8) }
    set { ud.set(Double(newValue), forKey: "chipX") }
  }
  func bare() -> Panel {
    let d = Panel(contentRect: .zero, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
    d.isOpaque = false
    d.backgroundColor = .clear
    d.hasShadow = false
    d.hidesOnDeactivate = false
    d.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .ignoresCycle]
    return d
  }
  func setWork(_ on: Bool) {
    if cardsV != nil { fold() }
    if on, fmOn { fmGo("off") }
    tipWait?.cancel()
    tipWait = nil
    if on, rising || sinking { return }
    if on, !work || chipW == nil || tipPic == nil {
      let w = DispatchWorkItem { [weak self] in
        guard let s = self, s.tipWait != nil else { return }
        s.tipWait = nil
        s.hideAway()
      }
      tipWait = w
      js("pet.tip()")
      DispatchQueue.main.asyncAfter(deadline: .now() + 1.2, execute: w)
      return
    }
    if on {
      hideAway()
      return
    }
    guard work, !rising, !sinking else { return }
    tagW?.orderOut(nil)
    rising = true
    if let v = chipV, let p = tipPic {
      v.goal = p.full
      v.run()
    }
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.75) { [weak self] in self?.comeBack() }
  }
  func comeBack() {
    let c = chipW?.frame ?? .zero
    let sd = chipV?.side ?? 0
    let w = H * 1.24
    ud.set(false, forKey: "work")
    chipLone = false
    notes?.resettle()
    win.alphaValue = 1
    calm = 0
    shown = true
    alive = tickNow
    js("pet.awake(true)")
    let dx = tipPic.map { $0.img.size.width / 2 - $0.cx } ?? 0
    if let n = front(), n.side == sd {
      win.alphaValue = 0
      if sd == 0 {
        rx = min(1, max(0, (c.midX + dx - w / 2 - n.r.minX) / max(1, n.r.width - w)))
      } else {
        ry = min(1, max(0, (c.midY - CGFloat(sd) * dx - n.r.minY) / max(1, n.r.height)))
      }
      seat = n
      setF(place(n))
      tuck(n.id)
      lastSeen = tickNow
      js("pet.perch(true,\(sd),false,true)")
      DispatchQueue.main.asyncAfter(deadline: .now() + 0.6) { [weak self] in self?.swapIn() }
    } else {
      upright()
      setF(
        NSRect(
          x: min(max(c.midX - w / 2, area.minX), area.maxX - w), y: max(area.minY, min(c.midY - H * 0.6, area.maxY - H)), width: w,
          height: H))
      chipW?.orderOut(nil)
      rising = false
      leave()
    }
  }
  func swapIn() {
    guard rising, !work else { return }
    rising = false
    win.alphaValue = 1
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.035) { [weak self] in
      if let s = self, !s.work {
        s.chipW?.orderOut(nil)
        s.tagW?.orderOut(nil)
      }
    }
  }
  func hideAway() {
    guard tipPic != nil else {
      ud.set(false, forKey: "work")
      return
    }
    ud.set(true, forKey: "work")
    if chipW == nil {
      let d = bare()
      let v = Nub()
      v.boss = self
      v.registerForDraggedTypes([.fileURL, .URL, .png, .tiff, .string])
      d.contentView = v
      chipW = d
      chipV = v
      let e = bare()
      let t = Chip()
      t.boss = self
      e.ignoresMouseEvents = true
      e.contentView = t
      tagW = e
      tagV = t
    }
    let s = seat
    let f = win.frame
    let g = raw(true)
    seat = nil
    moving = nil
    old = nil
    want = nil
    falling = false
    drag = false
    sinking = true
    let out = { [weak self] in
      guard let b = self else { return }
      b.win.orderOut(nil)
      b.hand.orderOut(nil)
      b.js("pet.awake(false)")
      b.shown = false
    }
    if let s = s, let g = g, g.id == s.id, let v = chipV, let p = tipPic {
      if s.side == 0 {
        chipX = min(0.97, max(0.03, (f.midX - p.img.size.width / 2 + p.cx - g.r.minX) / g.r.width))
      } else {
        chipY = min(0.97, max(0.03, (f.midY + CGFloat(s.side) * (p.img.size.width / 2 - p.cx) - g.r.minY) / g.r.height))
      }
      v.side = s.side
      v.lift = p.full
      sinkSide = s.side
      chipTick(true)
      DispatchQueue.main.asyncAfter(deadline: .now() + 0.06, execute: out)
      sunk(0.75)
    } else {
      chipV?.lift = 0
      var n = 0
      let t = Timer(timeInterval: 1.0 / 24, repeats: true) { [weak self] t in
        guard let b = self, b.work else {
          t.invalidate()
          return
        }
        n += 1
        b.win.setFrameOrigin(NSPoint(x: f.minX, y: f.minY + (n < 3 ? CGFloat(n) * 4 : 8 - CGFloat(n - 2) * b.H * 0.13)))
        if n > 10 {
          t.invalidate()
          out()
          b.sunk(0.15)
        }
      }
      RunLoop.main.add(t, forMode: .common)
    }
  }
  func sunk(_ s: Double) {
    DispatchQueue.main.asyncAfter(deadline: .now() + s) { [weak self] in
      guard let b = self, b.sinking else { return }
      b.sinking = false
      b.sinkSide = nil
      b.chipTick(true)
    }
  }
  func chipTap() {
    if slips.isEmpty || chipLone { notes?.peekAll() }
    if !slips.isEmpty { unfold() }
  }
  func chipSay() -> (String, CGFloat) {
    if tickNow < chipShoutTill { return (chipShout, 1) }
    if let n = notes?.P.filter({ $0.hot > 0.02 }).max(by: { $0.hot < $1.hot })?.n, let d = n.due ?? n.at {
      let f = DateFormatter()
      f.dateFormat = Calendar.current.isDateInToday(d) ? "H:mm" : "M.d"
      return (f.string(from: d), 1)
    }
    return (slips.isEmpty ? "·" : "\(slips.count)", 0)
  }
  func chipTick(_ now: Bool = false) {
    guard work, !rising, let w = chipW, let v = chipV, let g = tagW, let c = tagV, tipPic != nil else { return }
    let (t, r0) = chipSay()
    let r = sinking ? 0 : r0
    let s = v.small + 3
    var under: Int?
    var side = -1
    var home: NSRect
    if let n = settle(raw(true)), room(n, 0) >= s || room(n, 1) >= s || room(n, -1) >= s {
      side = sinkSide ?? (room(n, 0) >= s ? 0 : room(n, 1) >= room(n, -1) ? 1 : -1)
      home = n.r
      under = n.id
      v.goal = sinking ? 0 : min(max(v.small, room(n, side) - 2), tipGoal(r))
    } else {
      home = (NSScreen.main ?? NSScreen.screens[0]).visibleFrame
      v.goal = sinking ? 0 : tipGoal(r)
    }
    let lone = under == nil
    if lone != chipLone {
      chipLone = lone
      notes?.resettle()
    }
    if chipOn != home || v.side != side || v.lone != lone {
      chipOn = home
      v.side = side
      v.lone = lone
      v.needsDisplay = true
    }
    if v.goal != v.lift { v.run() }
    tipPlace()
    let L: [NSWindow] = r > 0 ? [w, g] : [w]
    if r > 0 {
      let k = side == 0 ? (room1(home) ? 1 : -1) : side
      let z = NSSize(width: Chip.IN + Chip.wide(t) + 5, height: Chip.HT + 8)
      let cy = side == 0 ? home.maxY - 44 : w.frame.minY - 20
      let up = under == nil
      if c.text != t || c.red != r || c.side != k {
        c.text = t
        c.red = r
        c.side = k
        c.needsDisplay = true
      }
      g.setFrame(
        NSRect(
          origin: up
            ? NSPoint(x: home.maxX - z.width + Chip.IN, y: cy)
            : NSPoint(x: k > 0 ? home.maxX - Chip.IN : home.minX - z.width + Chip.IN, y: cy), size: z), display: true)
    } else if g.isVisible {
      g.orderOut(nil)
    }
    if let id = under {
      let O = order()
      for x in L {
        if x.level != .normal { x.level = .normal }
        let a = O.firstIndex(of: id)
        let b = O.firstIndex(of: x.windowNumber)
        if let a = a, b == nil || b! <= a || b! > a + L.count { x.order(.below, relativeTo: id) }
      }
    } else {
      for x in L where x.level != .floating || !x.isVisible {
        x.level = .floating
        x.orderFrontRegardless()
      }
    }
  }
  func settle(_ f: Spot?) -> Spot? {
    if f?.id == nubOn?.id {
      nubOn = f
      nubNew = 0
      return f
    }
    if nubNew == 0 { nubNew = tickNow }
    if tickNow - nubNew < 0.7, !sinking, let o = nubOn,
      let L = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]],
      let q = L.first(where: { $0[kCGWindowNumber as String] as? Int == o.id }), let b = q[kCGWindowBounds as String] as? [String: CGFloat],
      let m = NSScreen.screens.first
    {
      var k = o
      k.r = NSRect(x: b["X"]!, y: m.frame.maxY - b["Y"]! - b["Height"]!, width: b["Width"]!, height: b["Height"]!)
      return k
    }
    nubOn = f
    nubNew = 0
    return f
  }
  func room1(_ r: NSRect) -> Bool {
    let a = (NSScreen.screens.first { $0.frame.contains(NSPoint(x: r.midX, y: r.midY)) } ?? NSScreen.screens[0]).visibleFrame
    return a.maxX - r.maxX >= r.minX - a.minX
  }
  func tipGoal(_ r: CGFloat) -> CGFloat {
    guard let v = chipV, let p = tipPic else { return 0 }
    return rising ? p.full : r > 0 ? v.small * 1.5 : v.small
  }
  func tipPlace() {
    guard let w = chipW, let v = chipV, let p = tipPic, let r = chipOn else { return }
    let z = v.size(p)
    let q = v.lone ? 0 : Nub.IN
    let f =
      v.side == 0
      ? NSRect(
        x: min(max(r.minX + 8, r.minX + r.width * chipX - z.width / 2), max(r.minX + 8, r.maxX - z.width - 8)), y: r.maxY - q,
        width: z.width, height: z.height)
      : NSRect(
        x: v.lone ? r.maxX - z.height : v.side > 0 ? r.maxX - q : r.minX - z.height + q, y: r.minY + r.height * chipY - z.width / 2,
        width: z.height, height: z.width)
    if w.frame != f {
      w.setFrame(f, display: true)
      v.needsDisplay = true
    }
  }
}
