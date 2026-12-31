(() => {
  const post = (m) => window.chrome?.webview ? window.chrome.webview.postMessage(m) : window.webkit?.messageHandlers?.cards?.postMessage(m);
  const GAP = 8, HAND = 7, P = 10, LG = 15, IN = 10 + 15 + 7;
  const UI = '"Segoe UI Variable Text","Segoe UI","Microsoft YaHei UI","PingFang SC","Hiragino Sans GB",system-ui,sans-serif';
  const TF = `400 11.5px ${UI}`, TB = `600 12px ${UI}`, SUB = `400 10px ${UI}`, MONO = `500 11.5px "Cascadia Mono",Consolas,"SF Mono",ui-monospace,monospace`, TIPF = `600 10px ${UI}`;
  const root = document.getElementById("root"), fx = document.getElementById("fx"), fg = fx.getContext("2d");
  const mc = document.createElement("canvas").getContext("2d");
  const wide = (t, f) => {
    mc.font = f;
    return Math.ceil(mc.measureText(t).width) + 2;
  };
  const now = () => performance.now() / 1e3;
  const wait = (s, f) => setTimeout(f, s * 1e3);
  function lines(t, f, w) {
    mc.font = f;
    let n = 1, cur = "";
    for (const tok of t.match(/[\u3000-\u9fff\uac00-\ud7af\uff00-\uffef]|[^\s\u3000-\u9fff\uac00-\ud7af\uff00-\uffef]+|\s+/g) || []) {
      const next = cur + tok;
      if (mc.measureText(next).width > w && cur.trim()) {
        n++;
        cur = tok.trimStart();
      } else cur = next;
    }
    return n;
  }
  function dim(s) {
    switch (s.kind) {
      case "img": {
        const q = (s.picW || 4) / Math.max(1, s.picH || 3), area = 10400;
        let w = Math.sqrt(area * q), h = w / q;
        if (w > 158) {
          w = 158;
          h = Math.max(44, w / q);
        }
        if (h > 128) {
          h = 128;
          w = Math.max(58, h * q);
        }
        return [Math.ceil(w), Math.ceil(h)];
      }
      case "key":
        return [Math.ceil(IN + 17 + wide(s.body, MONO) + 26 + P), 34];
      case "file":
        return [Math.ceil(44 + Math.min(130, Math.max(wide(s.label, TB), wide(s.body, SUB))) + P + 2), 44];
      case "url": {
        const p = split(s.label);
        return [Math.ceil(IN + Math.min(150, Math.max(wide(p[0], TB), p.length > 1 ? Math.min(130, wide("/" + p[1], SUB)) : 0)) + P), p.length > 1 ? 46 : 34];
      }
      default: {
        const one = s.body.replace(/\n/g, " "), w = wide(one, TB);
        if (w <= 128) return [Math.ceil(IN + w + P), 34];
        return [IN + 150 + P, Math.ceil(Math.min(Math.ceil(lines(one, TF, 148) * 15), 49) + 17)];
      }
    }
  }
  const split = (l) => {
    const i = l.indexOf("/");
    return i < 0 ? [l] : [l.slice(0, i), l.slice(i + 1)];
  };
  function middle(t, f, w) {
    if (wide(t, f) <= w) return t;
    let a = Math.ceil(t.length / 2), b = Math.floor(t.length / 2);
    while (a > 1 && wide(t.slice(0, a) + "…" + t.slice(t.length - b), f) > w) {
      a--;
      b--;
    }
    return t.slice(0, a) + "…" + t.slice(t.length - b);
  }
  const meets = (a, b) => a[0] < b[0] + b[2] && b[0] < a[0] + a[2] && a[1] < b[1] + b[3] && b[1] < a[1] + a[3];
  const inside = (o, r) => r[0] >= o[0] && r[1] >= o[1] && r[0] + r[2] <= o[0] + o[2] && r[1] + r[3] <= o[1] + o[3];
  const grow = (r, d) => [r[0] - d, r[1] - d, r[2] + 2 * d, r[3] + 2 * d];
  function fan(L2, c, keep2, dir2, vis2) {
    const v = grow(vis2, -8), out = [];
    for (const s of L2) {
      const [w, h] = dim(s);
      let best = null;
      for (const spread of [78, 125, 180]) {
        for (let k = 0; k <= spread; k += 3) {
          for (const sg of k === 0 ? [1] : [1, -1]) {
            const a = (dir2 + k * sg) * Math.PI / 180, ux = Math.cos(a), uy = -Math.sin(a);
            for (let q = 40; q < 900; ) {
              const r = [c[0] + ux * q - w / 2, c[1] + uy * q - h / 2, w, h];
              if (!inside(v, r)) {
                if (q > 420) break;
                q += 5;
                continue;
              }
              if (keep2.some((x) => meets(x, r)) || out.some((x) => meets(grow(x, GAP), r))) {
                q += 5;
                continue;
              }
              const cost = q + Math.abs(k) * 0.55;
              if (!best || cost < best[0]) best = [cost, r];
              break;
            }
          }
        }
        if (best) break;
      }
      out.push(best ? best[1] : [v[0] + v[2] / 2 - w / 2, v[1] + v[3] / 2 - h / 2, w, h]);
    }
    return out;
  }
  const SVG = { key: '<path fill="currentColor" fill-rule="evenodd" d="M4.6 1a3.6 3.6 0 0 1 1 7.06V9h1.6v1.5H5.6V12h1.6v1.4H5.6L4.6 14l-1-.6V8.06A3.6 3.6 0 0 1 4.6 1Zm0 1.6a1.2 1.2 0 1 0 0 2.4 1.2 1.2 0 0 0 0-2.4Z" transform="rotate(-45 7 7) translate(2.2 0)"/>', checkmark: '<path d="M2.5 7.5l3 3 6-7" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>', "square.on.square": '<rect x="4.5" y="4.5" width="7.5" height="7.5" rx="1.6" fill="none" stroke="currentColor" stroke-width="1.6"/><path d="M2 9.2V3.6C2 2.7 2.7 2 3.6 2h5.6" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round"/>', "flame.fill": '<path d="M7 1c.4 2.2 3.8 3.6 3.8 7a3.8 3.8 0 0 1-7.6 0c0-1.6.8-2.6 1.6-3.3.1 1 .6 1.8 1.4 2.1C5.8 4.8 6.5 2.6 7 1Z" fill="currentColor"/>', x: '<path d="M4 4l6 6M10 4l-6 6" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round"/>' };
  const svg = (n, px, color = "#fffaf0") => `<svg width="${px}" height="${px}" viewBox="0 0 14 14" style="color:${color}">${SVG[n]}</svg>`;
  function face(s, w, h, theme2) {
    const d = document.createElement("div");
    d.className = "card glass " + theme2;
    d.style.width = w + "px";
    d.style.height = h + "px";
    const X = IN, W = w - X - P, add = (html) => d.insertAdjacentHTML("beforeend", html);
    const text = (t, x, y, ww, hh, f, cls = "") => {
      const e = document.createElement("p");
      e.className = cls;
      Object.assign(e.style, { left: x + "px", top: y + "px", width: ww + "px", height: hh + "px", font: f, lineHeight: hh > 18 ? "15px" : hh + "px" });
      e.textContent = t;
      d.appendChild(e);
      return e;
    };
    if (s.kind === "img" && s.pic) add(`<img class="pic" src="data:image/png;base64,${s.pic}">`);
    if (s.kind === "file" && s.pic) add(`<img src="data:image/png;base64,${s.pic}" style="left:7px;top:6px;width:32px;height:32px">`);
    const lg = s.kind === "img" ? [7, h - 7 - LG, LG] : s.kind === "file" ? [27, 25, 13] : [P, s.kind === "t" && h > 34 ? 9 : (Math.min(h, 34) - LG) / 2, LG];
    if (s.icon) add(`<img class="lg${s.kind === "img" || s.kind === "file" ? " shadow" : ""}" src="data:image/png;base64,${s.icon}" style="left:${lg[0]}px;top:${lg[1]}px;width:${lg[2]}px;height:${lg[2]}px">`);
    switch (s.kind) {
      case "img":
        add('<i class="edge"></i>');
        break;
      case "key": {
        add(`<span style="left:${X}px;top:10px;width:14px;height:14px">${svg("key", 14, "#f19a38")}</span>`);
        text(s.body, X + 17, 9.5, W - 17 - 24, 16, MONO);
        const q = Math.max(1, 10 - Math.floor((s.age || 0) / 60)) + "′";
        text(q, w - P - wide(q, SUB), 11, 24, 13, SUB, "sub");
        break;
      }
      case "url": {
        const p = split(s.label);
        text(p[0], X, 9, W, 16, TB);
        if (p.length > 1) text(middle("/" + p[1], SUB, W), X, 25, W, 13, SUB, "sub");
        break;
      }
      case "file":
        text(middle(s.label, TB, w - 44 - P), 44, 8, w - 44 - P, 16, TB);
        text(s.body, 44, 24, w - 44 - P, 13, SUB, "sub");
        break;
      default: {
        const one = s.body.replace(/\n/g, " ");
        if (h <= 34) text(one, X, 9, W + 4, 16, TB);
        else {
          const e = text(one, X, 8, W, h - 14, TF, "wrap");
          e.style.webkitLineClamp = String(Math.max(1, Math.floor((h - 14) / 15)));
        }
      }
    }
    return d;
  }
  let AC = null, pops = [], popK = 0, popLast = 0, quiet = false;
  function popsInit() {
    if (AC) return;
    AC = new AudioContext();
    const sr = AC.sampleRate;
    for (let i = 0; i < 9; i++) {
      const n = Math.floor(sr * 0.08), b = AC.createBuffer(1, n, sr), c = b.getChannelData(0), f0 = 360 * Math.pow(1.1, i);
      let ph = 0;
      for (let j = 0; j < n; j++) {
        const t = j / sr, f = f0 * Math.pow(2.9, Math.min(1, t / 0.045));
        ph += 2 * Math.PI * f / sr;
        const a = Math.min(1, t / 3e-3) * Math.exp(-t * 62), z = t < 0.018 ? (Math.random() * 2 - 1) * Math.exp(-t / 0.018 * 6) * 0.35 : 0;
        c[j] = Math.max(-1, Math.min(1, (Math.sin(ph) * a + z) * 0.42)) * 0.55;
      }
      pops.push(b);
    }
  }
  function pop() {
    if (quiet || !AC) return;
    const t = now();
    popK = t - popLast < 0.4 ? Math.min(popK + 1, pops.length - 1) : 0;
    popLast = t;
    const s = AC.createBufferSource();
    s.buffer = pops[popK];
    s.connect(AC.destination);
    s.start();
  }
  const sprays = [];
  function spray(h, col, seed) {
    const rnd = (k) => {
      const q = Math.sin((seed * 31 + k) * 127.1) * 43758.5;
      return q - Math.floor(q);
    };
    const cx = h[0] + h[2] / 2, cy = h[1] + h[3] / 2, n = 12, R2 = [];
    for (let k = 0; k < n; k++) {
      const a = (k + rnd(k) * 0.5) / n * 2 * Math.PI, ux = Math.cos(a), uy = Math.sin(a);
      const p0 = [cx + ux * h[2] * 0.44, cy + uy * h[3] * 0.46], m = Math.hypot(ux * h[2], uy * h[3]);
      const dx = ux * h[2] / m * 0.55 + ux * 0.45, dy = uy * h[3] / m * 0.55 + uy * 0.45, len = 22 + rnd(k + 40) * 14;
      R2.push({ dot: k % 3 === 2, p0, dx, dy, len, r: 3 + rnd(k + 9) * 2.2 });
    }
    sprays.push({ t0: now(), R: R2, col });
    if (sprays.length === 1) requestAnimationFrame(drawFx);
  }
  const ease = (t) => {
    let lo = 0, hi = 1;
    for (let i = 0; i < 20; i++) {
      const m2 = (lo + hi) / 2, x = 3 * m2 * (1 - m2) * (1 - m2) * 0.1 + 3 * m2 * m2 * (1 - m2) * 0.3 + m2 * m2 * m2;
      if (x < t) lo = m2;
      else hi = m2;
    }
    const m = (lo + hi) / 2;
    return 3 * m * (1 - m) * (1 - m) * 0.8 + 3 * m * m * (1 - m) + m * m * m;
  };
  function drawFx() {
    const d = devicePixelRatio || 1;
    if (fx.width !== innerWidth * d) {
      fx.width = innerWidth * d;
      fx.height = innerHeight * d;
    }
    fg.setTransform(d, 0, 0, d, 0, 0);
    fg.clearRect(0, 0, innerWidth, innerHeight);
    const D = 0.34;
    for (let i = sprays.length - 1; i >= 0; i--) {
      const s = sprays[i], u = (now() - s.t0) / D;
      if (u >= 0.93) {
        sprays.splice(i, 1);
        continue;
      }
      const e = ease(Math.min(1, u));
      for (const r of s.R) {
        if (r.dot) {
          const x = r.p0[0] + r.dx * r.len * 1.9 * e, y = r.p0[1] + (r.dy * r.len * 1.9 + 5) * e, rr = r.r * (1 - e);
          fg.fillStyle = s.col;
          fg.beginPath();
          fg.arc(x, y, Math.max(0, rr), 0, Math.PI * 2);
          fg.fill();
          continue;
        }
        const a0 = e, a1 = 0.35 + 0.65 * e;
        for (const [w, c] of [[5.6, "#fff"], [3, s.col]]) {
          fg.strokeStyle = c;
          fg.lineCap = "round";
          fg.lineWidth = w * (1 - 0.55 * e);
          fg.beginPath();
          fg.moveTo(r.p0[0] + r.dx * r.len * a0, r.p0[1] + r.dy * r.len * a0);
          fg.lineTo(r.p0[0] + r.dx * r.len * a1, r.p0[1] + r.dy * r.len * a1);
          fg.stroke();
        }
      }
    }
    if (sprays.length) requestAnimationFrame(drawFx);
    else fg.clearRect(0, 0, innerWidth, innerHeight);
  }
  const TINT = { key: "rgb(245,194,74)", url: "rgb(128,186,222)", img: "rgb(242,158,133)", file: "rgb(171,199,120)" };
  let all = [], page = 0, L = [], R = [], dead = new Set(), over = -1, done = false, closing = 0, t0 = 0, box = [], from = [0, 0], spot = [0, 0];
  let keep = [], dir = 90, vis = [0, 0, 0, 0], theme = "dark", words = {}, grab = null, turnAt = 0, acc = 0, hotX = false;
  let picks = [], pickEls = [], choose = false, deals = 0;
  const T = (t) => words[t] || t;
  const pages = () => Math.max(1, Math.ceil(all.length / HAND));
  const home = (i) => R[i] || [0, 0, 0, 0];
  const xr = (i) => {
    const h = home(i);
    return [h[0] - 6, h[1] - 9, 17, 17];
  };
  const inR = (r, x, y, d = 0) => x >= r[0] - d && y >= r[1] - d && x < r[0] + r[2] + d && y < r[1] + r[3] + d;
  const tx = el("dot"), tip = el("dot"), sweep = el("pill warn"), count = el("pill");
  function el(c) {
    const e = document.createElement("div");
    e.className = c;
    e.style.display = "none";
    root.appendChild(e);
    return e;
  }
  const show = (e, b) => e.style.display = b ? "" : "none";
  const place = (e, r) => Object.assign(e.style, { left: r[0] + "px", top: r[1] + "px", width: r[2] + "px", height: r[3] + "px" });
  function sweepRect() {
    const w = wide(T("全扔掉"), TIPF) + 15;
    return [spot[0] - w / 2, spot[1] - 9, w, 18];
  }
  const onAll = (x, y) => !choose && !done && !closing && all.length > 1 && sweep.style.display !== "none" && inR(sweepRect(), x, y, 3);
  const onX = (x, y) => !choose && over >= 0 && over < L.length && !done && inR(xr(over), x, y, 4);
  function at(x, y) {
    if (onAll(x, y)) return 999;
    if (onX(x, y)) return over;
    for (let i = 0; i < L.length; i++) if (!dead.has(i) && inR(home(i), x, y, 3)) return i;
    return -1;
  }
  function rects() {
    if (closing || done) return post({ rects: [], hull: hull() });
    const r = L.map((_, i) => i).filter((i) => !dead.has(i)).map((i) => grow(home(i), 3));
    if (!choose && over >= 0 && over < L.length) r.push(grow(xr(over), 4));
    if (!choose && all.length > 1) r.push(grow(sweepRect(), 3));
    post({ rects: r.map((q) => q.map(Math.round)), hull: hull() });
  }
  function hull() {
    const I = R.filter((_, i) => !dead.has(i));
    if (!I.length) return [from[0], from[1], 0, 0];
    let a = Infinity, b = Infinity, c = -Infinity, d = -Infinity;
    for (const r of I) {
      a = Math.min(a, r[0]);
      b = Math.min(b, r[1]);
      c = Math.max(c, r[0] + r[2]);
      d = Math.max(d, r[1] + r[3]);
    }
    return [a, b, c - a, d - b].map(Math.round);
  }
  const seedT = (i) => {
    const h = home(i);
    return `translate(${from[0] - (h[0] + h[2] / 2)}px,${from[1] - (h[1] + h[3] / 2)}px) scale(.3)`;
  };
  function pick(p) {
    page = Math.min(Math.max(0, p), pages() - 1);
    L = all.slice(page * HAND, page * HAND + HAND);
    R = fan(L, from, keep, dir, vis);
    dead = new Set();
    over = -1;
    box = [];
  }
  function drawPicks() {
    for (const e of pickEls) e.remove();
    pickEls = [];
    if (closing || done) return;
    for (let i = 0; i < L.length; i++) {
      if (dead.has(i)) continue;
      const k = picks.indexOf(L[i].id);
      if (k < 0 || !R[i]) continue;
      const h = R[i], b = document.createElement("div");
      b.className = "badge";
      b.textContent = String(k + 1);
      b.style.left = h[0] + h[2] - 11 + "px";
      b.style.top = h[1] - 10 + "px";
      root.appendChild(b);
      pickEls.push(b);
    }
  }
  function pickToggle(id) {
    const k = picks.indexOf(id);
    if (k >= 0) picks.splice(k, 1);
    else picks.push(id);
    drawPicks();
  }
  function deal() {
    L.forEach((s, i) => {
      const h = home(i), v = face(s, h[2], h[3], theme);
      place(v, h);
      v.style.transform = seedT(i);
      root.appendChild(v);
      box.push(v);
      wait(0.02 + i * 0.028, () => {
        if (closing || !box.includes(v)) return;
        v.style.transition = "transform .42s cubic-bezier(.2,1.25,.35,1), opacity .42s cubic-bezier(.2,1.25,.35,1)";
        v.style.transform = "none";
        v.style.opacity = "1";
      });
    });
    const me = ++deals, late = t0 + 0.34 - now();
    show(count, false);
    show(sweep, false);
    const up = () => {
      if (me !== deals || closing || done || choose) return;
      show(count, pages() > 1);
      if (pages() > 1) {
        count.textContent = `${page + 1} / ${pages()}`;
        const w = wide(count.textContent, TIPF) + 15;
        place(count, [spot[0] - w / 2, spot[1] - 13 - 18 - 9, w, 18]);
      }
      sweepTip(over === 999);
      rects();
    };
    if (late > 0) wait(late, up);
    else up();
    rects();
    drawPicks();
  }
  function sweepTip(big) {
    sweep.textContent = T("全扔掉");
    place(sweep, sweepRect());
    sweep.style.transform = big ? "scale(1.28)" : "none";
    show(sweep, !choose && all.length > 1 && !done && !closing && now() - t0 >= 0.34);
  }
  function tips(i, sym) {
    if (i < 0 || i >= L.length) {
      show(tx, false);
      show(tip, false);
      return;
    }
    place(tx, xr(i));
    tx.innerHTML = svg("x", 13);
    tx.classList.toggle("hot", hotX);
    show(tx, !sym && !choose);
    if (!sym) {
      show(tip, false);
      return;
    }
    const h = home(i), c = [h[0] + h[2] / 2, h[1] + h[3] / 2];
    tip.innerHTML = svg(sym, 14);
    place(tip, [c[0] - 14, c[1] - 14, 28, 28]);
    tip.style.transition = "none";
    tip.style.opacity = "0";
    tip.style.transform = "translateY(6px)";
    show(tip, true);
    requestAnimationFrame(() => {
      tip.style.transition = "opacity .16s, transform .16s cubic-bezier(.2,1.4,.4,1)";
      tip.style.opacity = "1";
      tip.style.transform = "none";
    });
  }
  function hover(i) {
    if (done) return;
    if (i === over) return;
    const o = over;
    over = i;
    tips(i);
    if (o === 999 !== (i === 999)) sweepTip(i === 999);
    for (const k of [o, i]) {
      if (k < 0 || k >= box.length || dead.has(k)) continue;
      box[k].style.transition = "transform .16s ease, opacity .42s";
      box[k].style.transform = k === i ? "translateY(-4px)" : "none";
    }
    rects();
  }
  function gather() {
    for (const e of pickEls) e.remove();
    pickEls = [];
    tips(-1);
    show(sweep, false);
    show(count, false);
    box.forEach((v, i) => {
      if (dead.has(i)) return;
      v.style.transition = "transform .17s ease-in, opacity .17s ease-in";
      v.style.transform = seedT(i);
      v.style.opacity = "0";
    });
  }
  function burst(i) {
    if (i >= box.length || dead.has(i)) return;
    dead.add(i);
    const v = box[i], h = home(i);
    v.style.transition = "transform .06s";
    v.style.transform = `scale(${1 + (h[2] * 0.1 + 4) / h[2]},${1 + (h[3] * 0.14 + 4) / h[3]})`;
    wait(0.06, () => {
      v.remove();
      pop();
      spray(h, TINT[L[i]?.kind] || "rgb(250,184,145)", i);
    });
  }
  function toss(i) {
    if (i < 0 || i >= box.length) return;
    const pi = picks.indexOf(L[i].id);
    if (pi >= 0) picks.splice(pi, 1);
    drawPicks();
    over = -1;
    tips(-1);
    burst(i);
    post({ burn: L[i].id });
    if (dead.size === L.length) {
      if (all.length > L.length) wait(0.3, () => turn(0));
      else {
        done = true;
        wait(0.45, () => post({ fold: 1 }));
      }
    }
    rects();
  }
  function sweepUp() {
    done = true;
    picks = [];
    drawPicks();
    over = -1;
    tips(-1);
    show(sweep, false);
    show(count, false);
    const I = L.map((_, i) => i).filter((i) => !dead.has(i));
    I.forEach((i, k) => wait(k * 0.062, () => burst(i)));
    post({ burnAll: 1 });
    wait(I.length * 0.062 + 0.38, () => post({ fold: 1 }));
    rects();
  }
  function turn(d) {
    const p = Math.min(Math.max(0, page + d), pages() - 1);
    if (p === page && !dead.size) return;
    const gone = new Set([...dead].map((i) => L[i].id)), old = box;
    gather();
    all = all.filter((s) => !gone.has(s.id));
    pick(p);
    wait(0.2, () => old.forEach((v) => v.remove()));
    wait(0.07, () => {
      if (!closing) deal();
    });
  }
  let downAt = null;
  addEventListener("pointermove", (e) => {
    if (grab === null || done || closing || !downAt) return;
    if (Math.hypot(e.clientX - downAt[0], e.clientY - downAt[1]) <= 5) return;
    const id = L[grab].id;
    grab = null;
    if (e.ctrlKey && picks.length > 0 && !picks.includes(id)) {
      picks.push(id);
      drawPicks();
    }
    post(picks.length > 1 && picks.includes(id) ? { drag: picks.slice() } : { drag: id });
  });
  addEventListener("pointerdown", (e) => {
    if (e.button || done || closing) return;
    popsInit();
    const x = e.clientX, y = e.clientY;
    if (onAll(x, y)) return sweepUp();
    if (onX(x, y)) return toss(over);
    const i = at(x, y);
    if (choose) {
      if (i >= 0 && i < L.length) {
        done = true;
        post({ chose: L[i].id });
      } else post({ fold: 1 });
      return;
    }
    if (i >= 0 && i < 999) {
      grab = i;
      downAt = [x, y];
    } else post({ fold: 1 });
  });
  addEventListener("pointerup", (e) => {
    if (grab === null || done || closing) {
      grab = null;
      return;
    }
    const k = grab;
    grab = null;
    if (Math.hypot(e.clientX - downAt[0], e.clientY - downAt[1]) > 5) return;
    if (e.ctrlKey) {
      pickToggle(L[k].id);
      return;
    }
    done = true;
    over = -1;
    show(sweep, false);
    show(count, false);
    box.forEach((v, i) => {
      if (i === k || dead.has(i)) return;
      v.style.transition = "transform .13s ease-in";
      v.style.transform = seedT(i) + " scale(.8)";
      wait(0.12, () => v.remove());
    });
    const id = L[k].id;
    post(picks.length > 1 && picks.includes(id) ? { give: picks.slice() } : { give: id });
    picks = [];
    drawPicks();
    rects();
    lastGive = k;
  });
  let lastGive = -1;
  addEventListener("wheel", (e) => window.cards.wheel(e.deltaY), { passive: true });
  addEventListener("contextmenu", (e) => {
    e.preventDefault();
    if (closing || done || choose) return;
    const i = at(e.clientX, e.clientY);
    if (i >= 0 && i < L.length) post({ menu: L[i].id });
  });
  addEventListener("dragstart", (e) => e.preventDefault());
  window.cards = { open(o) {
    for (const v of root.querySelectorAll(".card")) v.remove();
    for (const e of pickEls) e.remove();
    pickEls = [];
    picks = [];
    all = o.slips;
    from = o.from;
    keep = o.keep;
    dir = o.dir;
    vis = o.vis;
    spot = o.spot;
    theme = o.theme || "dark";
    words = o.words || {};
    quiet = !!o.quiet;
    choose = !!o.choose;
    closing = 0;
    done = false;
    grab = null;
    hotX = false;
    lastGive = -1;
    t0 = now();
    pick(0);
    deal();
    try {
      popsInit();
    } catch (_) {
    }
  }, mouse(x, y) {
    if (closing || now() - t0 < 0.5) return;
    const h = onX(x, y);
    if (h !== hotX) {
      hotX = h;
      tx.classList.toggle("hot", h);
    }
    hover(at(x, y));
  }, wheel(dy) {
    if (closing || done || choose) return;
    const t = now();
    if (t - turnAt < 0.32) return;
    acc += Math.abs(dy) < 20 ? dy * 4 : Math.sign(dy) * 40;
    if (Math.abs(acc) < 36) return;
    const d = acc > 0 ? 1 : -1;
    acc = 0;
    turnAt = t;
    turn(d);
  }, gave(id, sym) {
    const k = L.findIndex((s) => s.id === id);
    if (k >= 0) tips(k, sym);
    wait(0.42, () => post({ fold: 1 }));
  }, state() {
    return { over, page, pages: pages(), done, closing: !!closing, ids: L.map((s) => s.id), rects: R, picks };
  }, close() {
    if (closing) return;
    closing = now();
    gather();
    rects();
  } };
})();
