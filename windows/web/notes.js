(() => {
  const post = (m) => window.chrome?.webview?.postMessage(m);
  const PAD = 13, TOP = 23, INK = [74, 42, 34];
  const TINTS = [[1, 0.95, 0.72], [1, 0.98, 0.94], [1, 0.87, 0.8], [0.86, 0.92, 0.95], [0.9, 0.94, 0.83]];
  const cv = document.getElementById("c"), g = cv.getContext("2d"), rowsEl = document.getElementById("rows"), ed = document.getElementById("ed"), xb = document.getElementById("x");
  const mc = document.createElement("canvas").getContext("2d");
  let v = null, rects = [], tall = 0, W = 64, H = 52, off = 0, inside = false, editing = false, overPin = false;
  const rgb = (c, a = 1) => `rgba(${Math.round(c[0])},${Math.round(c[1])},${Math.round(c[2])},${a})`;
  const mix = (a, b, k) => [a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k, a[2] + (b[2] - a[2]) * k];
  function read(t) {
    const o = [];
    t.split("\n").forEach((l, i) => {
      const s = l.trim();
      if (!s) return;
      let r = s.match(/^([-*+•·] ?\[[ xX]?\]|\[[ xX]?\]|[-*+•·](?= )) */);
      if (r) {
        const b = s.slice(r[0].length);
        if (b) o.push({ s: b, box: true, off: /x/i.test(r[0]), i });
        return;
      }
      r = s.match(/^#{1,3} +(?=\S)/);
      if (r) {
        o.push({ s: s.slice(r[0].length), box: false, off: false, i, head: (r[0].match(/#/g) || []).length });
        return;
      }
      o.push({ s, box: false, off: false, i, head: 0 });
    });
    return o;
  }
  const esc = (s) => s.replace(/[&<>]/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;" })[c]);
  function md(s) {
    return esc(s).replace(/\*\*\*(?=\S)(.+?)(?<=\S)\*\*\*/g, "<b><i>$1</i></b>").replace(/\*\*(?=\S)(.+?)(?<=\S)\*\*/g, "<b style='font-weight:900'>$1</b>").replace(/(?<![*\w])\*(?=[^\s*])(.+?)(?<=[^\s*])\*(?![*\w])/g, "<i>$1</i>").replace(/(?<![_A-Za-z0-9])_(?=[^\s_])(.+?)(?<=[^\s_])_(?![_A-Za-z0-9])/g, "<i>$1</i>");
  }
  const font = (head) => {
    const sz = [12.5, 19, 16, 14][head || 0];
    const w = head ? head < 3 ? 900 : 700 : v.long || v.text.includes("**") ? 400 : 600;
    return `${w} ${sz}px "Segoe UI Variable Text","Segoe UI","Microsoft YaHei UI",system-ui,sans-serif`;
  };
  const markFont = `800 34px "Segoe UI Variable Display","Segoe UI","Arial Rounded MT Bold",system-ui,sans-serif`;
  const smallFont = `700 9.5px "Segoe UI","Microsoft YaHei UI",system-ui,sans-serif`;
  const measure = (t, f) => {
    mc.font = f;
    const m = mc.measureText(t);
    return [m.width, 34 * 1.05];
  };
  function fit() {
    const R = read(v.text), todo = R.some((r) => r.box);
    rowsEl.innerHTML = "";
    const els = R.map((r) => {
      const e = document.createElement("div");
      e.className = "row" + (r.off ? " off" : "");
      e.style.font = font(r.head);
      e.innerHTML = md(r.s);
      rowsEl.appendChild(e);
      return e;
    });
    let long = 0;
    els.forEach((e) => {
      e.style.whiteSpace = "pre";
      long += Math.max(e.getBoundingClientRect().width + 6, 60);
      e.style.whiteSpace = "";
    });
    const cap = v.w ? v.w - PAD * 2 : Math.min(400, Math.max(190, Math.sqrt(long * 19 * 1.7)));
    let w = v.w ? cap : 64, y = TOP;
    rects = [];
    R.forEach((r, i) => {
      const ind = r.box ? 19 : 0, e = els[i];
      e.style.maxWidth = cap - ind + "px";
      const b = e.getBoundingClientRect();
      rects.push({ x: PAD + ind, y, w: Math.ceil(b.width) + 2, h: Math.ceil(b.height), r });
      if (!v.w) w = Math.max(w, Math.ceil(b.width) + ind + 2);
      y += Math.ceil(b.height) + (todo ? 7 : 3);
    });
    const mk = v.mark;
    if (mk) {
      const bw = measure(mk.big, markFont)[0], sw = mk.small ? Math.max(...mk.small.split("\n").map((l) => measure(l, smallFont)[0])) : 0;
      if (!v.w) w = Math.max(w, bw * 0.92 + (mk.small ? sw + 6 : 0) + (v.ghost ? 20 : 0));
      y = Math.max(y + (mk.small ? 18 : 14), TOP + 34 * 1.05 * 0.74);
    }
    tall = Math.max(y + 11, 52);
    W = Math.ceil(w + PAD * 2);
    H = Math.ceil(v.h ? Math.max(46, v.h) : Math.min(tall, 380));
    off = Math.min(Math.max(0, off), Math.max(0, tall - H));
    place();
    post({ size: [W, H] });
  }
  function place() {
    rects.forEach((q, i) => {
      const e = rowsEl.children[i];
      if (!e) return;
      Object.assign(e.style, { left: q.x + "px", top: q.y - off + "px" });
    });
    rowsEl.style.clipPath = `polygon(0 ${6 + 14}px, ${innerWidth}px ${6 + 14}px, ${innerWidth}px ${innerHeight - 9}px, 0 ${innerHeight - 9}px)`;
    rowsEl.style.display = editing ? "none" : "";
    draw();
  }
  function hash(k) {
    let a = 7;
    for (const ch of new TextEncoder().encode(v.id)) a = (a * 31 + ch) % 9973;
    const q = Math.sin((a + k) * 127.1) * 43758.5;
    return q - Math.floor(q);
  }
  function edge(b) {
    const c = [...Array(8)].map((_, i) => 3 + hash(i) * 5);
    return [[b.x0 + c[0], b.y0], [b.x0, b.y0 + c[1]], [b.x0 + hash(9) * 1.5, b.y1 - c[2]], [b.x0 + c[3], b.y1], [b.x1 - c[4], b.y1 - hash(10) * 1.5], [b.x1, b.y1 - c[5]], [b.x1 - hash(11) * 1.5, b.y0 + c[6]], [b.x1 - c[7], b.y0 + hash(12)]];
  }
  const poly = (Q) => {
    g.beginPath();
    g.moveTo(Q[0][0], Q[0][1]);
    Q.slice(1).forEach((p) => g.lineTo(p[0], p[1]));
    g.closePath();
  };
  function brush(Q) {
    const L = Q.slice(0, 7), seg = [];
    for (let i = 0; i < 6; i++) seg.push(Math.hypot(L[i + 1][0] - L[i][0], L[i + 1][1] - L[i][1]));
    const left = seg[0] + seg[1] + seg[2], all = left + seg[3] + seg[4] + seg[5] * 0.45;
    let run = 0;
    g.fillStyle = "rgb(84,57,50)";
    for (let i = 0; i < 6; i++) {
      const m = Math.max(1, Math.floor(seg[i] / 0.7));
      for (let j = 0; j < m; j++) {
        const u = j / m, d = run + seg[i] * u;
        if (d > all) return;
        const w = 1.75 * Math.pow(Math.min(1, d / Math.max(1, left * 0.55)), 0.7) * Math.pow(Math.min(1, (all - d) / Math.max(1, all * 0.42)), 0.75);
        if (w < 0.22) continue;
        g.beginPath();
        g.arc(L[i][0] + (L[i + 1][0] - L[i][0]) * u, L[i][1] + (L[i + 1][1] - L[i][1]) * u, w / 2, 0, Math.PI * 2);
        g.fill();
      }
      run += seg[i];
    }
  }
  function pin(c0, r, up) {
    const O = [[0.22, -1], [0.86, -0.56], [0.98, 0.2], [0.52, 0.88], [-0.28, 0.98], [-0.94, 0.42], [-0.86, -0.5]];
    const c = [c0[0] + up * r * 0.16, c0[1] - up * r * 0.42], at = (q, k2) => [c[0] + q[0] * r * k2, c[1] + q[1] * r * k2], o = O.map((q) => at(q, 1));
    const on = up < 0.5, S = [c0[0] - r * (on ? 0.26 : 0.92), c0[1] + r * (on ? 0.22 : 0.8)], k = on ? 0.98 : 0.86;
    g.fillStyle = "rgba(90,42,22,.30)";
    poly(O.map((q) => [S[0] + q[0] * r * k, S[1] + q[1] * r * k]));
    g.fill();
    g.fillStyle = "#cf4334";
    poly(o);
    g.fill();
    g.save();
    poly(o);
    g.clip();
    g.fillStyle = "#a52a1f";
    poly([o[6], at([-0.3, 0.18], 1), at([0.3, 0.42], 1), o[3], at([0, 2], 1), at([-2, 1], 1)]);
    g.fill();
    g.restore();
    const L = [o[0], o[6], o[5], o[4], o[3]], seg = [];
    for (let i = 0; i < 4; i++) seg.push(Math.hypot(L[i + 1][0] - L[i][0], L[i + 1][1] - L[i][1]));
    const all = seg.reduce((a, b) => a + b, 0), Wd = Math.max(0.9, r * 0.17);
    let run = 0;
    g.fillStyle = "#43180f";
    for (let i = 0; i < 4; i++) {
      const m = Math.max(1, Math.floor(seg[i] / 0.25));
      for (let j = 0; j < m; j++) {
        const u = j / m, d = (run + seg[i] * u) / all, w = Wd * Math.pow(Math.min(1, d / 0.35), 0.8) * Math.pow(Math.min(1, (1 - d) / 0.45), 0.8);
        if (w < 0.16) continue;
        g.beginPath();
        g.arc(L[i][0] + (L[i + 1][0] - L[i][0]) * u, L[i][1] + (L[i + 1][1] - L[i][1]) * u, w / 2, 0, Math.PI * 2);
        g.fill();
      }
      run += seg[i];
    }
  }
  const ink = () => v.hot >= 2 ? [255, 247, 235] : INK;
  function markStyle() {
    const al = 0.1 + 0.24 * Math.pow(v.near, 1.6);
    if (v.ghost) return { fill: null, stroke: rgb(ink(), 0.34) };
    if (v.hot >= 2) return { fill: "rgba(255,237,219,.42)" };
    const c = mix([74, 42, 34], [219, 51, 31], Math.min(1, v.hot * 1.6));
    return { fill: rgb(c, al + 0.36 * v.hot) };
  }
  function draw() {
    const d = devicePixelRatio || 1;
    cv.width = innerWidth * d;
    cv.height = innerHeight * d;
    g.setTransform(d, 0, 0, d, 0, 0);
    g.clearRect(0, 0, innerWidth, innerHeight);
    if (!v) return;
    const b = { x0: 6, y0: 6, x1: innerWidth - 6, y1: innerHeight - 6 };
    const Q = edge(b);
    g.save();
    g.shadowColor = "rgba(0,0,0,.26)";
    g.shadowBlur = 8;
    g.shadowOffsetY = 2;
    const T = v.hot >= 2 ? [0.89, 0.34, 0.25] : mix(TINTS[v.tint % 5], [1, 0.8, 0.7], Math.min(1, v.hot * 1.2) * 0.7);
    g.fillStyle = rgb(T.map((x) => x * 255));
    poly(Q);
    g.fill();
    g.restore();
    g.save();
    poly(Q);
    g.clip();
    g.fillStyle = "rgba(115,56,43,.15)";
    g.beginPath();
    g.moveTo(b.x0, b.y1 - 15);
    g.lineTo(b.x0 + 6, b.y1 - 10);
    g.lineTo(b.x0 + Math.min(38, (b.x1 - b.x0) * 0.3), b.y1);
    g.lineTo(b.x0, b.y1);
    g.closePath();
    g.fill();
    if (v.mark) {
      const s = markStyle(), bell = v.ghost;
      g.font = markFont;
      g.textBaseline = "alphabetic";
      const bw = g.measureText(v.mark.big).width, x = b.x1 - bw - 3 - (bell ? 20 : 0), y = b.y1 + 2;
      if (s.fill) {
        g.fillStyle = s.fill;
        g.fillText(v.mark.big, x, y);
      } else {
        g.strokeStyle = s.stroke;
        g.lineWidth = 1.2;
        g.strokeText(v.mark.big, x, y);
      }
      if (v.mark.small) {
        g.font = smallFont;
        g.fillStyle = rgb(ink(), v.ghost ? 0.38 : Math.min(0.7, 0.1 + 0.24 * Math.pow(v.near, 1.6) + 0.22));
        g.textAlign = "right";
        const L = v.mark.small.split("\n");
        L.forEach((l, i) => g.fillText(l, x - 5, b.y1 - 6 - (L.length - 1 - i) * 11));
        g.textAlign = "left";
      }
    }
    g.restore();
    brush(Q);
    pin([(b.x0 + b.x1) / 2, b.y0 + 4], 6.2, v.stuck ? 0 : 1);
    if (!editing) {
      g.save();
      g.beginPath();
      g.rect(b.x0, b.y0 + 14, b.x1 - b.x0, b.y1 - b.y0 - 17);
      g.clip();
      rects.forEach((q) => {
        if (!q.r.box) return;
        const cy = q.y - off + 3 + 5.5, cx = PAD + 5.5;
        g.strokeStyle = rgb(ink(), q.r.off ? 0.42 : 1);
        g.lineWidth = 1.4;
        g.beginPath();
        g.arc(cx, cy, 5.5, 0, Math.PI * 2);
        g.stroke();
        if (q.r.off) {
          g.lineWidth = 1.6;
          g.lineCap = "round";
          g.beginPath();
          g.moveTo(cx - 5.5 + 2.6, cy - 0.4);
          g.lineTo(cx - 0.6, cy + 5.5 - 2.8);
          g.lineTo(cx + 5.5 - 1, cy - 5.5 + 0.8);
          g.stroke();
        }
      });
      if (tall > innerHeight + 1) {
        const vh = innerHeight - 34, q = Math.max(18, vh * innerHeight / tall), yy = 18 + (vh - q) * off / Math.max(1, tall - innerHeight);
        g.fillStyle = rgb(ink(), inside ? 0.35 : 0.16);
        g.beginPath();
        g.roundRect(b.x1 - 5, yy, 2.6, q, 1.3);
        g.fill();
      }
      g.restore();
    }
    if (v.ghost) {
      const bx = innerWidth - 29, by = innerHeight - 29;
      g.fillStyle = "rgb(237,133,77)";
      g.beginPath();
      g.arc(bx + 8.5, by + 8.5, 7.5, 0, Math.PI * 2);
      g.fill();
      g.strokeStyle = "#fff";
      g.lineWidth = 2;
      g.lineCap = "round";
      g.lineJoin = "round";
      g.beginPath();
      g.moveTo(bx + 1 + 4, by + 8.5 - 0.3);
      g.lineTo(bx + 8.5 - 0.8, by + 16 - 4.3);
      g.lineTo(bx + 16 - 3.6, by + 1 + 4.8);
      g.stroke();
    } else if (inside && !editing) {
      g.strokeStyle = rgb(INK, 0.5);
      g.lineWidth = 1.5;
      g.lineCap = "round";
      for (const q of [5, 9]) {
        g.beginPath();
        g.moveTo(b.x1 - 4, b.y1 - 4 - q);
        g.lineTo(b.x1 - 4 - q, b.y1 - 4);
        g.stroke();
      }
    }
    xb.style.display = inside && !editing ? "flex" : "none";
  }
  const inR = (x, y, r) => x >= r[0] && y >= r[1] && x < r[0] + r[2] && y < r[1] + r[3];
  const pinBox = () => [innerWidth / 2 - 13, 0, 26, 19];
  const grip = () => [innerWidth - 19, innerHeight - 19, 19, 19];
  const bellBox = () => [innerWidth - 29 - 4, innerHeight - 29 - 4, 25, 25];
  function markBox() {
    if (!v.mark) return [0, 0, 0, 0];
    if (v.ghost) return bellBox();
    g.font = markFont;
    const bw = g.measureText(v.mark.big).width, h = 34 * 1.05;
    return [innerWidth - bw - 10, innerHeight - h * 0.8 - 6, bw, h * 0.8 - 8 + 14];
  }
  let down = null, pull = null;
  const endPull = () => {
    if (!pull) return;
    pull = null;
    post({ resized: 1 });
  };
  addEventListener("pointercancel", () => {
    if (pull) endPull();
    down = null;
  });
  addEventListener("pointerdown", (e) => {
    if (e.button !== 0) return;
    if (pull) endPull();
    down = null;
    const x = e.clientX, y = e.clientY;
    if (editing) {
      if (v.ghost && inR(x, y, bellBox())) {
        post({ keep: 1 });
        return;
      }
      if (e.target === ed) return;
      finish();
      return;
    }
    if (xb.style.display !== "none" && inR(x, y, [-3, -3, 23, 23])) {
      post({ pop: 1 });
      return;
    }
    if (inR(x, y, pinBox())) {
      post({ pin: !v.stuck });
      return;
    }
    if (inR(x, y, grip()) && !(v.ghost && inR(x, y, bellBox()))) {
      pull = { ox: innerWidth - e.clientX, oy: innerHeight - e.clientY };
      post({ pull: [innerWidth, innerHeight] });
      document.documentElement.setPointerCapture?.(e.pointerId);
      return;
    }
    if (e.detail === 2) {
      post({ edit: 1 });
      return;
    }
    down = { sx: e.screenX, sy: e.screenY, x, y, moved: false };
    post({ down: 1 });
  });
  addEventListener("pointermove", (e) => {
    const x = e.clientX, y = e.clientY;
    if (down && !(e.buttons & 1)) down = null;
    const o = !editing && inR(x, y, pinBox());
    if (o !== overPin) overPin = o;
    xb.classList.toggle("hot", inR(x, y, [-3, -3, 23, 23]));
    if (pull) {
      if (!(e.buttons & 1)) {
        endPull();
        return;
      }
      post({ resize: [Math.min(900, Math.max(96, e.clientX + pull.ox)), Math.max(46, e.clientY + pull.oy)] });
      return;
    }
    if (down && !down.moved && Math.hypot(e.screenX - down.sx, e.screenY - down.sy) >= 4 && !v.stuck) {
      down.moved = true;
      post({ drag: 1 });
    }
  });
  addEventListener("pointerup", (e) => {
    if (pull) {
      endPull();
      return;
    }
    if (!down) return;
    const d = down;
    down = null;
    if (d.moved) return;
    if (v.mark && inR(d.x, d.y, markBox())) {
      post({ tick: 1 });
      return;
    }
    const i = rects.findIndex((q) => inR(d.x, d.y, [0, q.y - 3 - off, PAD + 19, q.h + 6]));
    if (i >= 0 && rects[i].r.box) post({ check: rects[i].r.i });
  });
  addEventListener("contextmenu", (e) => {
    e.preventDefault();
    if (!editing) post({ menu: 1 });
  });
  addEventListener("dragstart", (e) => e.preventDefault());
  addEventListener("wheel", (e) => {
    if (editing || tall <= innerHeight + 1) return;
    off = Math.min(Math.max(0, off + e.deltaY * 0.5), tall - innerHeight);
    place();
  }, { passive: true });
  function grow() {
    ed.style.height = "0px";
    const full = Math.max(ed.scrollHeight + 6, 22), has = !!v.mark;
    const h = v.h ? Math.max(22, v.h - (has ? 59 : 35)) : Math.min(full, 360);
    ed.style.height = h + "px";
    const w = Math.max(W - PAD * 2 + 10, 170);
    ed.style.width = w + "px";
    post({ size: [Math.ceil(w + PAD * 2 - 10), Math.ceil(h + (has ? 59 : 35))] });
  }
  ed.addEventListener("input", () => {
    post({ text: ed.value });
    grow();
  });
  ed.addEventListener("keydown", (e) => {
    if (e.key === "Escape") {
      e.preventDefault();
      finish();
      return;
    }
    if (e.key === "Enter" && !e.shiftKey && !e.isComposing) {
      const a = ed.selectionStart, s = ed.value, ls = s.lastIndexOf("\n", a - 1) + 1, le = s.indexOf("\n", a), line = s.slice(ls, le < 0 ? s.length : le);
      if (/^\s*[-*+•] /.test(line)) {
        e.preventDefault();
        if (!line.replace(/[ \-*+•[\]x]/g, "").trim()) ed.setRangeText("", ls, le < 0 ? s.length : le, "end");
        else ed.setRangeText("\n- ", a, ed.selectionEnd, "end");
        ed.dispatchEvent(new Event("input"));
      }
    }
  });
  ed.addEventListener("blur", () => {
    if (editing) finish();
  });
  function finish() {
    if (!editing) return;
    editing = false;
    ed.style.display = "none";
    post({ done: ed.value });
  }
  window.note = { set(view) {
    v = view;
    inside = !!view.inside;
    if (editing) {
      draw();
      grow();
      return;
    }
    fit();
  }, hover(on) {
    inside = !!on;
    if (!inside) {
      xb.classList.remove("hot");
      overPin = false;
    }
    draw();
  }, endPull, edit() {
    editing = true;
    off = 0;
    Object.assign(ed.style, { display: "block", left: PAD - 5 + 5 + "px", top: TOP - 1 + "px", font: font(0) });
    ed.value = v.text;
    place();
    grow();
    ed.focus();
    ed.setSelectionRange(ed.value.length, ed.value.length);
  }, finish, redraw: draw };
  addEventListener("resize", () => {
    if (v) {
      if (editing) draw();
      else place();
    }
  });
  post({ ready: 1, dpr: devicePixelRatio });
})();
