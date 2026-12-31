const STEP = 1e3 / 12;
const OX = 20;
const TOSS = [[0.95, 1.06, 0.15, 0], [0.56, 1.08, 0.1, -0.05], [0.13, 1.04, 0.05, -0.08], [0, 0.74, -0.04, 0.2], [0.2, 1.07, 0.03, 0.12], [0.26, 1, 0.02, -0.07], [0.11, 1.02, 0, -0.05], [0, 0.9, -0.02, 0.07], [0, 1.03, 0, 0.02]];
const WOB = [0.2, -0.15, 0.11, -0.04, 0];
const QUACK = [[1.1, -0.26], [1.06, -0.3], [1.03, -0.22], [1, -0.12]];
const HOP = [[0, 0.86, 0.05], [0.16, 1.07, -0.06], [0.05, 1.02, -0.04], [0, 0.95, 0.04]];
const VOX = { A: { T: 0.22, g: 0.085 }, B: { T: 0.28, g: 0.34 }, C: { T: 0.12, g: 0.075 } };
function voiceOf(s) {
  const k = s > 1.05 ? "B" : s < 0.95 ? "C" : "A", mid = { B: 1.1, A: 1, C: 0.9 }[k];
  return { k, f: 1 - (s - mid) / 0.05 * 0.1 };
}
const env = (t, T, r) => Math.min(1, t / 6e-3) * (t > T * (1 - r) ? Math.pow(Math.max(0, Math.cos(Math.min(1, (t - T * (1 - r)) / (T * r)) * Math.PI / 2)), 1.5) : 1);
function duckVoice(AC, dest, v, at = 0) {
  const t0 = AC.currentTime + at, sr = AC.sampleRate, V = VOX[v.k], n = Math.ceil(V.T * sr), T = V.T, g = AC.createGain();
  g.gain.value = V.g;
  g.connect(dest);
  if (v.k === "B") {
    const o = AC.createOscillator(), e = AC.createGain();
    o.type = "sawtooth";
    o.frequency.setValueAtTime(520 * v.f, t0);
    o.frequency.exponentialRampToValueAtTime(360 * v.f, t0 + T);
    const c = new Float32Array(64);
    for (let i = 0; i < 64; i++) c[i] = env(i / 63 * T, T, 0.3);
    e.gain.setValueCurveAtTime(c, t0, T);
    o.connect(e);
    for (const [f, q, a] of [[1100, 6, 1], [2500, 8, 0.4], [3600, 9, 0.2]]) {
      const b2 = AC.createBiquadFilter(), m = AC.createGain();
      b2.type = "bandpass";
      b2.frequency.value = f;
      b2.Q.value = q;
      m.gain.value = a;
      e.connect(b2).connect(m).connect(g);
    }
    o.start(t0);
    o.stop(t0 + T + 0.02);
    return;
  }
  const b = AC.createBuffer(1, n, sr), d = b.getChannelData(0);
  let ph = 0, pk = 0;
  for (let i = 0; i < n; i++) {
    const t = i / sr, u = Math.PI * t / T;
    let x;
    if (v.k === "A") {
      ph += 2 * Math.PI * (1900 + 600 * Math.pow(Math.sin(u), 1.5)) * v.f / sr;
      x = (Math.sin(ph) + 0.35 * Math.sin(2 * ph) + 0.15 * Math.sin(3 * ph) + 0.05 * (Math.random() * 2 - 1)) * (1 + 0.15 * Math.sin(2 * Math.PI * 38 * t));
    } else {
      ph += 2 * Math.PI * (1500 + 400 * Math.sin(u)) * v.f / sr;
      x = Math.sin(ph) + 0.3 * Math.sin(2 * ph);
    }
    d[i] = x * env(t, T, v.k === "A" ? 0.25 : 0.35);
    pk = Math.max(pk, Math.abs(d[i]));
  }
  for (let i = 0; i < n; i++) d[i] /= pk;
  const s = AC.createBufferSource();
  s.buffer = b;
  s.connect(g);
  s.start(t0);
}
function makeDucks(T, o) {
  const { makeQQ, makeLook, cfg, post, puff, hs, fh, lineW, sfx } = o;
  let proto = null, hd0 = null, key = "", dq = null, look = null, R = null, S = null, cam = null, sun = null, gl = null, cv = null, cg = null, dpr = 1;
  let D = [], N = 0, want = null, auto = 0, row = null, P = [], timer = 0, sig = "", quack = true, seed = 0, lastPost = 0, ink = "#4a2a22";
  function model() {
    const c = cfg(), lk = c.look === "石化" ? dq?.cfg.look || "原样" : c.look, k = JSON.stringify([c.line, lk]);
    if (k === key && proto) return;
    key = k;
    if (proto) proto.traverse((x) => {
      x.geometry?.dispose();
      x.material?.dispose?.();
    });
    for (const d of D) if (d.w) {
      S.remove(d.w);
      d.w = null;
    }
    dq = makeQQ(T, { eye: c.eye, line: c.line, look: lk, head: "人", hat: "没有", hair: { ...c.hair, tie: "没有" }, carry: "鸭子", facePx: 64 });
    let m = null;
    dq.group.traverse((x) => {
      if (!m && x.isMesh && x.name === "hat") m = x;
    });
    proto = m.parent.parent;
    proto.parent.remove(proto);
    proto.position.set(0, 0.02, 0);
    proto.rotation.set(0, 0, 0);
    proto.scale.setScalar(1);
    proto.updateMatrix();
    hd0 = proto.children.findIndex((x) => x.isGroup && Math.abs(x.position.y - 0.4) < 0.02);
    if (R) look = makeLook(T, R, dq);
  }
  function stage() {
    if (R) return;
    gl = document.createElement("canvas");
    R = new T.WebGLRenderer({ canvas: gl, antialias: true, alpha: true, preserveDrawingBuffer: true });
    R.outputColorSpace = T.LinearSRGBColorSpace;
    R.setClearColor(0, 0);
    R.shadowMap.enabled = true;
    S = new T.Scene();
    cam = new T.OrthographicCamera(-1, 1, 1, -1, 0.1, 40);
    sun = new T.DirectionalLight("#fff", 3);
    sun.castShadow = true;
    sun.shadow.mapSize.set(512, 512);
    S.add(sun);
    S.add(sun.target);
    const gd = new T.Mesh(new T.PlaneGeometry(60, 60), new T.ShadowMaterial({ opacity: 0.22 }));
    gd.rotation.x = -Math.PI / 2;
    gd.receiveShadow = true;
    gd.name = "gd";
    S.add(gd);
    cv = document.createElement("canvas");
    cg = cv.getContext("2d");
    if (dq) look = makeLook(T, R, dq);
  }
  const geom = (h) => {
    const U = h / 4.28, slot = U * 0.92, pad = U * 0.3, plus = U * 0.55;
    return { U, slot, pad, plus, w: Math.ceil(pad * 2 + slot * 3 + plus), h: Math.ceil(U * 2), foot: 3 };
  };
  function size(G) {
    stage();
    model();
    dpr = Math.min(devicePixelRatio || 1, 2);
    R.setPixelRatio(dpr);
    R.setSize(G.w, G.h, false);
    cv.width = G.w * dpr;
    cv.height = G.h * dpr;
    const w = G.w / G.U, h = G.h / G.U, m = G.foot / G.U, th = 0.1, ty = (h / 2 - m) / Math.cos(th), t = new T.Vector3(OX + w / 2, ty, 0);
    Object.assign(cam, { left: -w / 2, right: w / 2, top: h / 2, bottom: -h / 2 });
    cam.position.set(t.x, t.y + Math.sin(th) * 12, Math.cos(th) * 12);
    cam.lookAt(t);
    cam.updateProjectionMatrix();
    S.getObjectByName("gd").position.set(OX + w / 2, 0, 0);
    sun.target.position.set(OX + w / 2, 0, 0);
    sun.position.set(OX + w / 2 + 2, 6.6, 3.6);
    Object.assign(sun.shadow.camera, { left: -w, right: w, top: w, bottom: -w, near: 0.5, far: 20 });
    sun.shadow.camera.updateProjectionMatrix();
    dq.outline(lineW, G.h, G.w / G.h);
  }
  function born(now) {
    const id = ++N, r = (k) => hs(id * 7.13 + k * 1.91 + seed * 3.3), s = 0.85 + 0.3 * r(1);
    return { id, t0: now, slot: -1, s, v: voiceOf(s), hop: -1, yaw: -0.85 + 1.8 * r(2), tilt: r(3) < 0.5 ? -1 : 1, j: (r(4) - 0.5) * 0.12, wob: now + 3500 + r(5) * 4500, wobT: -1, gone: 0, w: null };
  }
  function seat(now) {
    const used = new Set(D.filter((d) => d.slot >= 0).map((d) => d.slot));
    for (const d of D) if (d.slot < 0 && !d.gone) {
      for (let i = 0; i < 3; i++) if (!used.has(i)) {
        d.slot = i;
        used.add(i);
        d.t0 = now;
        break;
      }
    }
  }
  function tick(now, st) {
    auto = st.work && st.kind === "agent" ? 1 : 0;
    const n = want ?? auto;
    let live = D.filter((d) => !d.gone);
    if (n > live.length) {
      if (!row) open(st);
      for (let i = live.length; i < n; i++) D.push(born(now));
    }
    if (n < live.length) {
      const k = live.length - n, L = [...live.filter((d) => d.slot < 0), ...live.filter((d) => d.slot >= 0).sort((a, b) => a.t0 - b.t0)];
      L.slice(0, k).forEach((d, i) => {
        if (d.slot < 0) {
          d.gone = 1;
          d.dead = 1;
        } else d.gone = Math.max(now + i * 140, d.t0 + TOSS.length * STEP) + (quack ? QUACK.length * STEP : 0);
      });
    }
    D = D.filter((d) => !d.dead);
    if (!timer && D.length) {
      draw(now);
      frame();
    }
  }
  function open(st) {
    const G = geom(fh()), U = G.U, x = st.x, off = st.perched ? U * 0.1 : U * 0.66;
    let dir = 1;
    if (st.scr) {
      const [l, , r] = st.scr;
      if (x + off + G.w - G.pad > r && x - off - G.w + G.pad >= l) dir = -1;
    }
    const a = x + dir * off;
    row = { ...G, dir, x: Math.round(dir > 0 ? a - G.pad : a - G.w + G.pad), fresh: true };
    size(row);
  }
  const cx = (d) => {
    const G = row, c = G.pad + G.slot * (d.slot + 0.5) + d.j * G.slot;
    return G.dir > 0 ? c : G.w - c;
  };
  function frame() {
    timer = setTimeout(() => {
      timer = 0;
      draw(performance.now());
      if (D.length || P.length || row) frame();
    }, STEP);
  }
  function pose(d, now) {
    const k = Math.floor((now - d.t0) / STEP);
    let y = 0, sy = 1, rz = 0, nod = 0, hz = 0, q = 0;
    if (k < TOSS.length) {
      [y, sy, rz, nod] = TOSS[Math.max(0, k)];
      rz *= d.tilt;
    } else if (d.hop >= 0 && now - d.hop < HOP.length * STEP) {
      [y, sy, nod] = HOP[Math.floor((now - d.hop) / STEP)];
      d.wobT = -1;
    } else if (!d.gone && now >= d.wob) {
      if (d.wobT < 0) d.wobT = now;
      const i = Math.floor((now - d.wobT) / STEP);
      if (i < WOB.length) hz = WOB[i] * d.tilt;
      else {
        d.wobT = -1;
        d.wob = now + 3500 + hs(d.id + now * 1e-3) * 5e3;
      }
    }
    if (d.gone && quack && now >= d.gone - QUACK.length * STEP && now < d.gone) {
      const i = Math.floor((now - (d.gone - QUACK.length * STEP)) / STEP);
      [sy, nod] = QUACK[Math.min(i, QUACK.length - 1)];
      q = 1;
    }
    return { y, sy, rz, nod, hz, q };
  }
  function draw(now) {
    if (!row) return;
    model();
    const G = row, U = G.U;
    for (const d of D) if (d.gone && now >= d.gone && !d.poofed) {
      d.poofed = 1;
      if (d.w) {
        S.remove(d.w);
        d.w = null;
      }
      const x = cx(d), y = G.h - G.foot - U * 0.3 * d.s, h = fh() * 0.42 * d.s;
      for (let i = 0; i < 9; i++) {
        const n = (d.id * 31 + i) * 3 + 1, a = i * 0.698 + hs(n);
        P.push({ n, t: now - i % 3 * 30, life: 620 * (0.85 + 0.4 * hs(n * 7)), x: x + Math.cos(a) * h * 0.13, y: y + Math.sin(a) * h * 0.05, vx: Math.cos(a) * h * 0.09, vy: Math.sin(a) * h * 0.05 - h * 0.03, r: h * (0.08 + 0.03 * hs(n * 11)), a: hs(n * 13) * 6.28 });
      }
    }
    D = D.filter((d) => !d.poofed);
    seat(now);
    for (const d of D) if (d.gone && quack && !d.said && d.slot >= 0 && now >= d.gone - QUACK.length * STEP) {
      d.said = 1;
      say(d);
    }
    const vis = D.filter((d) => d.slot >= 0), more = D.filter((d) => d.slot < 0 && !d.gone).length, Q = vis.map((d) => [d, pose(d, now)]);
    const s = [G.w, G.h, more, P.length ? now : 0, ...Q.map(([d, p]) => [d.id, d.slot, p.y, p.sy, p.rz, p.nod, p.hz, p.q].join())].join("|");
    if (!vis.length && !P.length) {
      D = [];
      if (row) {
        row = null;
        sig = "";
        post({ ducks: 0 });
      }
      return;
    }
    if (s === sig) return;
    sig = s;
    for (const [d, p] of Q) {
      if (!d.w) {
        d.w = new T.Group();
        d.w.add(proto.clone(true));
        S.add(d.w);
      }
      const w = d.w, g = w.children[0], hd = g.children[hd0];
      w.position.set(OX + cx(d) / U, p.y, 0);
      w.rotation.set(0, d.yaw, p.rz);
      const k = d.s, sx = 1 / Math.sqrt(p.sy);
      w.scale.set(k * sx, k * p.sy, k * sx);
      const h0 = proto.children[hd0];
      hd.rotation.set(h0.rotation.x + p.nod, h0.rotation.y, h0.rotation.z + p.hz);
    }
    for (const d of D) if (d.w && d.slot < 0) {
      S.remove(d.w);
      d.w = null;
    }
    R.setClearColor(0, 0);
    R.clear();
    look ? look.draw(S, cam, { paper: false }) : R.render(S, cam);
    cg.setTransform(1, 0, 0, 1, 0, 0);
    cg.clearRect(0, 0, cv.width, cv.height);
    cg.setTransform(dpr, 0, 0, dpr, 0, 0);
    cg.drawImage(gl, 0, 0, G.w, G.h);
    if (P.length) puff(cg, now, P, fh() * 0.0105);
    for (const [d, p] of Q) if (p.q) {
      const f = U * 0.3, x = cx(d) + G.dir * U * 0.3 * d.s, y = G.h - G.foot - U * 0.86 * d.s;
      cg.save();
      cg.translate(x, y);
      cg.rotate(-0.12 * G.dir);
      cg.font = `900 ${f}px "Hiragino Sans GB","PingFang SC",sans-serif`;
      cg.textAlign = "center";
      cg.textBaseline = "middle";
      cg.lineJoin = "round";
      cg.lineWidth = f * 0.3;
      cg.strokeStyle = "#fff";
      cg.strokeText(o.w_ ? o.w_("嘎") : "嘎", 0, 0);
      cg.fillStyle = ink;
      cg.fillText(o.w_ ? o.w_("嘎") : "嘎", 0, 0);
      cg.restore();
    }
    if (more) {
      const f = U * 0.26, x = G.dir > 0 ? G.pad + G.slot * 3 + G.plus * 0.42 : G.w - G.pad - G.slot * 3 - G.plus * 0.42, y = G.h - G.foot - U * 0.2;
      cg.save();
      cg.font = `900 ${f}px "Hiragino Sans GB","PingFang SC",sans-serif`;
      cg.textAlign = "center";
      cg.textBaseline = "middle";
      cg.lineJoin = "round";
      cg.lineWidth = f * 0.28;
      cg.strokeStyle = "#fff";
      cg.strokeText("+" + more, x, y);
      cg.fillStyle = ink;
      cg.fillText("+" + more, x, y);
      cg.restore();
    }
    const m = { x: G.x, w: G.w, h: G.h, foot: G.foot, png: cv.toDataURL().split(",")[1] };
    if (G.fresh) {
      m.fresh = 1;
      G.fresh = false;
    }
    post({ ducks: m });
    lastPost = now;
  }
  function say(d) {
    const o2 = sfx && sfx();
    if (o2) duckVoice(o2.AC, o2.OUT, d.v);
  }
  function tap(x, y, now = performance.now()) {
    if (!row) return false;
    let b = null, bd = 1e9;
    for (const d of D) {
      if (d.slot < 0 || d.gone) continue;
      const e = Math.abs(cx(d) - x);
      if (e < bd) {
        bd = e;
        b = d;
      }
    }
    if (!b || bd > row.slot * 0.6 || now - b.t0 < TOSS.length * STEP) return false;
    if (b.hop >= 0 && now - b.hop < HOP.length * STEP) return true;
    b.hop = now;
    say(b);
    if (!timer) frame();
    return true;
  }
  return { tick, tap, set(n) {
    want = n == null || n < 0 ? null : Math.min(99, n | 0);
    if (!timer) frame();
  }, quack(b) {
    quack = !!b;
  }, seed(n) {
    seed = n;
  }, get list() {
    return D;
  }, get row() {
    return row;
  }, sheet(n, sd = 0, Y = null) {
    const G0 = geom(fh()), G = { ...G0, w: Math.ceil(G0.pad * 2 + G0.slot * n * 1.05), h: Math.ceil(G0.U * 1.3) };
    stage();
    size(G);
    const L = [];
    for (let i = 0; i < n; i++) {
      const id = 1e3 + i + sd * 50, r = (k) => hs(id * 7.13 + k * 1.91);
      const w = new T.Group();
      w.add(proto.clone(true));
      w.position.set(OX + (G.pad + G.slot * 1.05 * (i + 0.5) + (r(4) - 0.5) * 0.12 * G.slot) / G.U, 0, 0);
      w.rotation.y = Y ? Y[i] : -0.85 + 1.8 * r(2);
      w.scale.setScalar(Y ? 1 : 0.85 + 0.3 * r(1));
      S.add(w);
      L.push(w);
    }
    R.setClearColor(0, 0);
    R.clear();
    look ? look.draw(S, cam, { paper: false }) : R.render(S, cam);
    const u = gl.toDataURL();
    L.forEach((w) => S.remove(w));
    if (row) size(row);
    sig = "";
    return u;
  } };
}
export {
  duckVoice,
  makeDucks,
  voiceOf
};
