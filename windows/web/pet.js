import * as T from "three";
import { makeQQ, DEFAULT } from "./qq.js";
import { makeLook, facets } from "./look.js";
import { critter } from "./random.js";
import { makeDucks } from "./ducks.js";
import FACE from "./base.json";
import HEAD from "./heads.json";
import WORDS from "./words.json";
import VOX from "./voices.json";
let lang = "zh";
const w_ = (t) => WORDS[lang]?.[t] ?? t;
const post = (m) => window.webkit?.messageHandlers.pet.postMessage(m);
const WARD = {};
const MAN = { head: "人", eye: { kind: "普通", gap: 0.42, size: 1, mood: "平", extras: ["高光"], iris: "#eba63c", irisDark: "#9a5518", pupil: "#4a210f", lashColor: "#3a1c14" }, beast: { color: null, tip: "#fff6ea", inner: null } };
let skull = "狐狸", worn = "光着";
const tod = () => {
  const d = new Date(), m = d.getMonth() + 1, k = d.getDate();
  return m === 12 && k >= 20 && k <= 26 ? "圣诞" : ["开衫", "围裙", "条纹", "绞花毛衣"][k % 4];
};
const KEYS = ["head", "fur", "eye", "mouth", "brow", "hat", "hatColor", "hatTilt", "cheek", "cheekColor", "beast", "hair", "body", "skin", "outfit", "line", "carry"], clean = (v, d = 0) => v === null || typeof v === "boolean" ? v : typeof v === "number" ? isFinite(v) && Math.abs(v) <= 20 ? Math.round(v * 1e3) / 1e3 : 0 : typeof v === "string" ? v.length <= 12 ? v : null : Array.isArray(v) ? d < 4 ? v.slice(0, 8).map((x) => clean(x, d + 1)) : null : v && typeof v === "object" && d < 4 ? Object.fromEntries(Object.entries(v).filter(([k]) => /^[a-zA-Z0-9]{1,12}$/.test(k) && k !== "poly0").slice(0, 40).map(([k, x]) => [k, clean(x, d + 1)])) : null;
async function unpack(t) {
  const b = Uint8Array.from(atob(t.replace(/-/g, "+").replace(/_/g, "/")), (c) => c.charCodeAt(0)), x = new Response(new Blob([b]).stream().pipeThrough(new DecompressionStream("deflate-raw")));
  const j = await x.text();
  if (j.length > 9e3) throw new Error("太长");
  const o = JSON.parse(j);
  return Object.fromEntries(KEYS.filter((k) => k in o).map((k) => [k, clean(o[k])]));
}
const mg = (a, ...L) => {
  const o = structuredClone(a);
  for (const b of L) for (const k in b || {}) o[k] = b[k] && typeof b[k] === "object" && !Array.isArray(b[k]) ? mg(o[k] && typeof o[k] === "object" && !Array.isArray(o[k]) ? o[k] : {}, b[k]) : structuredClone(b[k]);
  return o;
};
const FULL = mg(DEFAULT, FACE, { fur: { poly: null, patch: null, mask: null, marks: [], mark: null, mark2: null, eyeOn: null, inner: null, paw: null, pad: null, tip: 0.06, bow: 0.06, eyeY: -0.16, slant: 0, lid: -18, size: 0.95, round: 0.8, sia: 1 }, eye: { gap: 0.42, size: 1, shape: "圆方", dir: "竖" } });
let acc = null;
const SCF = () => worn === "围巾", bare = () => HEAD[skull] && (worn === "光着" || SCF()), dress = () => {
  const own = skull === "客人" && (worn === "光着" || SCF()), w = bare() ? {} : { ...BASE, ...WARD[worn] || WARD[tod()] }, { bare: B, bareBody: BB, ...h } = HEAD[skull] || {};
  if (!own && skull === "客人" && h.head === "人") {
    delete h.outfit;
    delete h.hat;
  }
  q.set(mg(FULL, { outfit: { extras: [] } }, w, h, skull === "客人" && !own && h.head !== "人" ? { body: { shape: "窄三角" }, outfit: w.outfit } : {}, bare() && BB ? { body: BB, outfit: B, hat: "没有" } : {}, SCF() && (own || bare()) ? { outfit: { extras: ["围巾"], scarf: "#c8402f" } } : {}, acc ? { carry: acc, hat: "没有" } : {}, { look: q.cfg.look, frames: q.cfg.frames, facePx: 512 }));
  size();
  sig = "";
  handSig = "-";
};
const BUILT = new Set([1000000003, 1000072066, 1001828082, 1000810702]);
const fromSeed = (n) => {
  const c = critter(n, void 0, { dog: 1 }), o = c.outfit;
  return { head: c.head, fur: c.fur, eye: c.eye, mouth: c.mouth, hat: "没有", beast: c.beast, cheek: c.cheek, body: { ...c.body, shape: "窄三角" }, outfit: { socks: o.socks }, bare: { top: o.top, bottomColor: o.bottomColor, collar: o.collar, accent: o.accent, extras: [] }, bareBody: { shape: "光", tum: c.body.tum, belly: c.body.belly } };
};
const rolled = (k) => {
  if (!HEAD[k] && /^摇:\d+$/.test(k)) HEAD[k] = fromSeed(+k.slice(2));
  return !!HEAD[k];
};
let rollN = 0, rollPh = 0, rollAt = -1e9, dizzy = false;
function roll(quick) {
  const t0 = performance.now();
  if (rollPh || t0 - rollAt < 700 || mode === "held" || hug || dn?.drag || alarm) return;
  rollAt = t0;
  const me = ++rollN;
  let n;
  do
    n = 1e9 + Math.random() * 1e9 | 0;
  while (BUILT.has(n));
  const k = "摇:" + n;
  rolled(k);
  const pf = () => {
    if (me !== rollN) return;
    const hold = mode === "act" && (q.doing === "缩" || q.doing === "回神");
    if (hold) {
      if (q.doing === "回神") q.act("回神住", true);
      busy = 1e9;
    }
    rollPh = 2;
    window.pet.poof();
    setTimeout(() => {
      if (hold && mode === "act") {
        q.stop();
        busy = 0;
        rest();
      }
      skull = k;
      worn = "光着";
      dress();
      if (pfL.length) popDraw(gb, fh(), pfL);
    }, 120);
    setTimeout(() => {
      q.group.visible = true;
    }, 250);
    setTimeout(() => {
      rollPh = 0;
      post({ rolled: n });
    }, 360);
  };
  if (!quick && !perched && !work && !alarm && !zz && (mode === "idle" || mode === "prone" || mode === "act")) {
    rollPh = 1;
    act("缩");
    setTimeout(pf, (7 / 12 - 0.17) * 1e3);
  } else pf();
}
async function guest(code, quiet) {
  try {
    const c = await unpack(code);
    HEAD["客人"] = c;
    if (quiet) return;
    const old = skull, ow = worn;
    try {
      skull = "客人";
      worn = "光着";
      dress();
    } catch (e) {
      skull = old;
      worn = ow;
      dress();
      throw e;
    }
    skull = old;
    worn = ow;
    dress();
    say("换成他？");
    setAlarm("换成他？", 1);
    if (alarm) {
      alarm.guest = code;
      setTimeout(() => {
        if (alarm?.guest === code) {
          setAlarm(null);
          say("那先不换");
        }
      }, 6e5);
    }
  } catch (e) {
    post({ err: "客人没认出来 " + e });
    if (!quiet) say("这个我没认出来");
  }
}
const BASE = { cheek: "淡", beast: { ears: "没有", tail: "没有" }, hair: { top: "圆" }, body: { hands: "圆", legs: "V" } };
T.ColorManagement.enabled = false;
const cv = document.getElementById("c"), R = new T.WebGLRenderer({ canvas: cv, antialias: true, alpha: true });
R.outputColorSpace = T.LinearSRGBColorSpace;
R.setClearColor(0, 0);
R.shadowMap.enabled = true;
R.autoClear = false;
const S = new T.Scene(), cam = new T.PerspectiveCamera(5, 1, 10, 120), sun = new T.DirectionalLight("#fff", 3);
sun.position.set(2, 6.6, 3.6);
sun.castShadow = true;
sun.shadow.mapSize.set(256, 256);
Object.assign(sun.shadow.camera, { left: -3, right: 3, top: 3.6, bottom: -3, near: 0.5, far: 14 });
S.add(sun);
const gd = new T.Mesh(new T.PlaneGeometry(20, 20), new T.ShadowMaterial({ opacity: 0.22 }));
gd.rotation.x = -Math.PI / 2;
gd.receiveShadow = true;
S.add(gd);
const q = makeQQ(T, { ...FACE, facePx: 512 });
S.add(q.group);
const look = makeLook(T, R, q), paint = () => look.draw(S, cam, { paper: false });
const V = 4.28, PITCH = 0.1;
let side = 0;
const fw = () => side ? innerHeight : innerWidth, fh = () => side ? innerWidth : innerHeight;
const frame = (x, y) => {
  const a = x - innerWidth / 2, b = y - innerHeight / 2, [u, v] = side === 1 ? [b, -a] : side === -1 ? [-b, a] : [a, b];
  return new T.Vector2(u / (fw() / 2), -v / (fh() / 2));
};
function size() {
  const w = fw(), h = fh(), d = Math.min(devicePixelRatio || 1, 2);
  R.setPixelRatio(d);
  R.setSize(w, h, false);
  cam.aspect = w / h;
  const D = V / 2 / Math.tan(2.5 * Math.PI / 180);
  cam.position.set(0, V * 0.5 - 0.27 + D * Math.sin(PITCH), D * Math.cos(PITCH));
  cam.lookAt(0, V * 0.5 - 0.27, 0);
  cam.near = D - 8;
  cam.far = D + 14;
  cam.updateProjectionMatrix();
  q.outline(1.35, h, cam.aspect, V);
  Object.assign(cv.style, { width: w + "px", height: h + "px", left: (innerWidth - w) / 2 + "px", top: (innerHeight - h) / 2 + "px", right: "auto", bottom: "auto", transform: side ? `rotate(${side * 90}deg)` : "" });
  const b = document.getElementById("b");
  b.width = innerWidth * d;
  b.height = innerHeight * d;
  gb = b.getContext("2d");
  gb.scale(d, d);
  const a = document.getElementById("a");
  a.width = w * d;
  a.height = h * d;
  ga = a.getContext("2d");
  ga.scale(d, d);
}
let gb, ga;
let handSig = "";
function hands() {
  const on = perched && !seq.length && (!work || alarm || edgeFm());
  const s = on ? [q.group.children[0].children[0].children.filter((o2) => o2.type === "Group").map((o2) => [o2.position.x, o2.position.y, o2.rotation.z, o2.scale.x].map((v) => v.toFixed(3)).join()).join("|"), side, innerWidth, innerHeight, lv, alarm && mode === "alarm" ? 1 : 0, q.group.position.y.toFixed(3)].join() : "";
  if (s === handSig) return;
  handSig = s;
  if (!on) {
    post({ hands: "" });
    return;
  }
  R.setScissorTest(false);
  R.clear();
  q.only(true);
  const gv = gd.visible;
  gd.visible = false;
  paint();
  gd.visible = gv;
  q.only(false);
  const b = document.getElementById("b"), o = document.createElement("canvas");
  o.width = b.width;
  o.height = b.height;
  const g = o.getContext("2d");
  g.translate(o.width / 2, o.height / 2);
  g.rotate(side * Math.PI / 2);
  g.drawImage(cv, -cv.width / 2, -cv.height / 2);
  post({ hands: o.toDataURL().split(",")[1] });
}
function paintQ() {
  look.next();
  hands();
  R.setScissorTest(false);
  R.clear();
  if (!edged) {
    paint();
    return;
  }
  const w = fw(), h = fh(), e = h * 0.063 - 2;
  R.setScissorTest(true);
  R.setScissor(0, e, w, h - e);
  paint();
  if (perched) {
    q.only(true);
    R.setScissor(0, 0, w, e);
    paint();
    q.only(false);
  }
  R.setScissorTest(false);
}
size();
addEventListener("resize", size);
const tmp = document.createElement("canvas"), tg = tmp.getContext("2d", { willReadFrequently: true }), BY = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5], GBC = [[15, 56, 15], [48, 98, 48], [139, 172, 15], [166, 194, 41]], P98 = [[18, 18, 33], [255, 255, 255], [255, 222, 204], [237, 153, 135], [255, 186, 135], [222, 120, 84], [153, 69, 69], [84, 33, 51], [222, 51, 51], [237, 171, 51], [69, 120, 102], [33, 69, 84], [135, 153, 186], [84, 84, 135], [204, 204, 222], [186, 135, 171]];
const half = document.createElement("canvas");
function paper(b, G = gb, flat = false) {
  const c = Math.max(1, (flat || b.height) / 190 * (side && !flat ? b.height / b.width : 1)), w = Math.ceil(b.width / c), h = Math.ceil(b.height / c), X = b.width / w, Y = b.height / h;
  half.width = Math.ceil(b.width / 2);
  half.height = Math.ceil(b.height / 2);
  const hg = half.getContext("2d");
  hg.imageSmoothingQuality = "high";
  hg.drawImage(b, 0, 0, half.width, half.height);
  tmp.width = w;
  tmp.height = h;
  tg.imageSmoothingQuality = "high";
  tg.drawImage(half, 0, 0, w, h);
  const F = facets(tg.getImageData(0, 0, w, h).data, w, h, 3.2);
  G.save();
  G.setTransform(1, 0, 0, 1, 0, 0);
  G.clearRect(0, 0, b.width, b.height);
  if (F.length) {
    const P = new Path2D();
    for (const f of F) {
      f.forEach(([x, y], i) => P[i ? "lineTo" : "moveTo"]((x + 0.5) * X, (y + 0.5) * Y));
      P.closePath();
    }
    G.clip(P);
    G.imageSmoothingEnabled = true;
    G.imageSmoothingQuality = "high";
    for (const r of [5, 3, 1.5]) for (let i = 0; i < 8; i++) G.drawImage(tmp, Math.cos(i * 0.785) * r * X, Math.sin(i * 0.785) * r * Y, b.width, b.height);
    G.drawImage(tmp, 0, 0, b.width, b.height);
    G.lineJoin = "round";
    G.strokeStyle = "rgba(40,26,26,.06)";
    for (const f of F) {
      let A = 0;
      const p = new Path2D();
      f.forEach(([x, y], i) => {
        const n = f[(i + 1) % f.length];
        A += x * n[1] - n[0] * y;
        p[i ? "lineTo" : "moveTo"]((x + 0.5) * X, (y + 0.5) * Y);
      });
      p.closePath();
      const L = Math.min(13, Math.sqrt(Math.abs(A) / 2) * 0.26);
      for (let i = 1; i <= 7; i++) {
        G.lineWidth = L * i / 7 * X;
        G.stroke(p);
      }
    }
  }
  G.restore();
}
function photo(I, w, h, k, n) {
  k = Math.max(k, 0.85);
  const D = I.data, N = w * h, L = new Float32Array(N), H = new Uint32Array(4096), hs2 = new Uint32Array(256);
  let m = 0;
  for (let i = 0, p = 0; p < N; i += 4, p++) {
    if (D[i + 3] < 128) continue;
    m++;
    H[D[i] >> 4 << 8 | D[i + 1] >> 4 << 4 | D[i + 2] >> 4]++;
    const l = D[i] * 0.299 + D[i + 1] * 0.587 + D[i + 2] * 0.114;
    L[p] = l;
    hs2[l | 0]++;
  }
  if (!m || [...H].sort((a2, b2) => b2 - a2).slice(0, 7).reduce((a2, b2) => a2 + b2, 0) / m > 0.62) return false;
  let a = 0, b = 255, c = 0;
  for (let t = 0; a < 255; a++) if ((t += hs2[a]) > m * 0.03) break;
  for (let t = 0; b > 0; b--) if ((t += hs2[b]) > m * 0.03) break;
  const R2 = Math.max(40, b - a), q2 = (x) => Math.max(0, Math.min(1, (x - a) / R2));
  const st = Math.max(1, Math.round(1.1 * k)), at = (x, y) => L[Math.min(h - 1, Math.max(0, y)) * w + Math.min(w - 1, Math.max(0, x))], bl = (x, y) => (at(x - st, y - st) + at(x + st, y - st) + at(x - st, y + st) + at(x + st, y + st) + at(x, y)) / 5, B_ = new Float32Array(N);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) B_[y * w + x] = bl(x, y);
  const bt = (x, y) => B_[Math.min(h - 1, Math.max(0, y)) * w + Math.min(w - 1, Math.max(0, x))];
  const dt = (x, y, s, g) => (Math.cos((x + y) * s) + Math.cos((x - y) * s)) / 4 + 0.5, hatch = (x, y, g, d) => {
    const v = ((x * g + y * (1 - Math.abs(g))) / (d * k) % 1 + 1) % 1;
    return v;
  };
  for (let p = 0, i = 0; p < N; p++, i += 4) {
    if (D[i + 3] < 128) continue;
    const x = p % w, y = p / w | 0, l = q2(B_[p]), gx = bt(x + st, y) - bt(x - st, y), gy = bt(x, y + st) - bt(x, y - st), e = Math.min(1, Math.max(0, (Math.hypot(gx, gy) - R2 * 0.1) / (R2 * 0.16)));
    let o;
    if (n === "原画稿") {
      const h1 = hatch(x, y, 0.6, 5.2), h2 = hatch(x, y, -0.6, 4.6), g = 0.85 + Math.random() * 0.3, wash = 0.38, P = [249, 245, 236], lay = (l < 0.62 && h1 < 0.18 + (0.62 - l) * 0.75 ? 0.34 : 0) + (l < 0.34 && h2 < 0.18 + (0.34 - l) * 1.2 ? 0.3 : 0), ink = Math.min(1, lay * g + e * 0.8 * g + (l < 0.14 ? 0.35 : 0));
      o = P.map((v, j) => {
        const t = v * (1 - wash) + Math.min(255, D[i + j] * 0.75 + 72) * wash;
        return t + ([58, 54, 66][j] - t) * ink;
      });
    } else if (n === "黑白漫画") {
      const t = dt(x / k, y / k, 1.05);
      o = l < 0.2 || e > 0.55 ? [19, 18, 20] : l < 0.8 && t > 0.22 + l * 0.92 ? [19, 18, 20] : [255, 254, 251];
    } else if (n === "孔版") {
      const t = dt(x / k, y / k, 1.05), u = dt((x + 3 * k) / k * 0.9, (y - 2 * k) / k * 0.9, 1.05);
      o = l < 0.5 && u > 0.18 + l * 1.35 || e > 0.6 ? [25, 92, 128] : t > 0.1 + l * 0.98 ? [246, 112, 98] : [246, 241, 230];
    } else if (n === "石化") {
      const v = l > 0.3 + 0.42 * ((BY[(y & 3) * 4 + (x & 3)] + 0.5) / 16) && e < 0.6 ? 255 : 0;
      o = [v, v, v];
    } else return false;
    D[i] = o[0];
    D[i + 1] = o[1];
    D[i + 2] = o[2];
  }
  return true;
}
function machine(b = document.getElementById("b"), G = gb, H = fh(), W = innerWidth, flat = 0) {
  const n = q.cfg.look;
  if (!n || n === "原样") return;
  if (n === "N64") {
    paper(b, G, flat);
    return;
  }
  const px = n === "Game Boy" ? flat ? 270 : 144 : n === "PC-98" ? 232 : 0, c = px ? Math.max(2, Math.round(H * (b.width / W) / px)) : 1, w = Math.ceil(b.width / c), h = Math.ceil(b.height / c);
  tmp.width = w;
  tmp.height = h;
  tg.drawImage(b, 0, 0, w, h);
  const I = tg.getImageData(0, 0, w, h), D = I.data, isPic = flat && (() => {
    const H2 = {};
    let m = 0;
    for (let i = 0; i < D.length; i += 16) {
      if (D[i + 3] < 128) continue;
      m++;
      const q2 = D[i] >> 4 << 8 | D[i + 1] >> 4 << 4 | D[i + 2] >> 4;
      H2[q2] = (H2[q2] || 0) + 1;
    }
    return m && Object.values(H2).sort((a, b2) => b2 - a).slice(0, 7).reduce((a, b2) => a + b2, 0) / m <= 0.62;
  })(), dot = (x, y) => Math.cos((x + y) * 1.05) + Math.cos((x - y) * 1.05) > 0.35, k = h / 500;
  if (!(flat && !px && photo(I, w, h, k, n))) for (let i = 0, p = 0; i < D.length; i += 4, p++) {
    if (!D[i + 3]) continue;
    const x = p % w, y = p / w | 0, R_ = D[i], G2 = D[i + 1], B = D[i + 2], L = (R_ * 0.299 + G2 * 0.587 + B * 0.114) / 255, red = R_ - G2 > 95, shade = !red && L > 0.4 && (L < 0.75 || R_ - G2 > 40 && L < 0.85);
    let o;
    if (px) {
      if (D[i + 3] < 128) {
        D[i + 3] = 0;
        continue;
      }
      D[i + 3] = 255;
      const by = (BY[(y & 3) * 4 + (x & 3)] + 0.5) / 16;
      if (n === "Game Boy" && flat && GBC.length > 3 && isPic) o = GBC[Math.max(0, Math.min(3, Math.floor(L * 3.6 + (by - 0.5) * 0.9)))];
      else if (n === "Game Boy") o = GBC[red ? 1 : shade ? by > 0.5 ? 2 : 1 : L < 0.55 ? 0 : 3];
      else {
        let bd = 1e9;
        for (const P of P98) {
          const e = (R_ + (by - 0.5) * 30 - P[0]) ** 2 * 0.3 + (G2 + (by - 0.5) * 30 - P[1]) ** 2 * 0.55 + (B + (by - 0.5) * 30 - P[2]) ** 2 * 0.15;
          if (e < bd) {
            bd = e;
            o = P;
          }
        }
      }
    } else if (n === "黑白漫画") o = L < 0.4 ? [19, 18, 20] : (red || shade) && dot(x / k, y / k) ? [19, 18, 20] : [255, 254, 251];
    else if (n === "原画稿") {
      const ht = (x * 0.8 + y * 0.6) / (5.2 * k) % 1 < 0.45, gr = 0.75 + Math.random() * 0.25;
      o = L < 0.4 ? [46 + 40 * (1 - gr) * 4, 42 + 40 * (1 - gr) * 4, 46 + 40 * (1 - gr) * 4] : red ? ht ? [222, 92, 76] : [250, 225, 215] : shade ? ht ? [150, 182, 226] : [214, 226, 238] : [249, 245, 236];
    } else if (n === "孔版") o = L < 0.4 ? [25, 92, 128] : red || shade ? dot(x / k, y / k) ? [246, 112, 98] : [246, 241, 230] : [246, 241, 230];
    else if (n === "默片") {
      const v = Math.max(0, Math.min(1, L * 1.05 - (red ? 0.28 : 0) + (Math.random() - 0.5) * 0.08));
      o = [14 + 231 * v, 12 + 225 * v, 11 + 211 * v];
    } else if (n === "石化") {
      const v = L < 0.55 ? 0 : 255;
      o = [v, v, v];
    } else o = [R_ * 0.96 + 10, G2 * 0.91 + 9, B * 0.79 + 12];
    D[i] = o[0];
    D[i + 1] = o[1];
    D[i + 2] = o[2];
  }
  tg.putImageData(I, 0, 0);
  G.save();
  G.setTransform(1, 0, 0, 1, 0, 0);
  G.clearRect(0, 0, b.width, b.height);
  G.imageSmoothingEnabled = false;
  G.drawImage(tmp, 0, 0, w * c, h * c);
  G.restore();
}
function card(g, w, h, all) {
  const f = fh() * 0.062;
  g.save();
  g.font = `600 ${f}px "Songti SC","STSong",serif`;
  const L = [""];
  for (const k of all.match(/[a-z'’]+|./giu)) {
    const c = L.at(-1);
    if (c && !/^[，。！？、…～,.!?~ ]/.test(k) && (/[，。！？!?]$/.test(c) || g.measureText(c + k).width > f * 5.6)) L.push(k);
    else L[L.length - 1] += k;
  }
  const v = L.slice(0, 3), bw = Math.max(...v.map((l) => g.measureText(l).width)) + f * 2.2, bh = v.length * f * 1.4 + f * 1.5, x = side ? side > 0 ? w - bw - 3 : 3 : Math.max(3, w - bw - 3), y = Math.max(3, h * (side ? 0.13 : perched ? 0.2 : 0.8) - bh / 2), R2 = (d, lw) => {
    g.lineWidth = lw;
    g.strokeRect(x + d, y + d, bw - 2 * d, bh - 2 * d);
  };
  g.fillStyle = "#0c0a0a";
  g.fillRect(x, y, bw, bh);
  g.strokeStyle = "#fff";
  R2(f * 0.24, f * 0.09);
  R2(f * 0.42, f * 0.035);
  for (const [a, b] of [[0, 0], [1, 0], [0, 1], [1, 1]]) {
    const X = x + f * 0.33 + a * (bw - f * 0.66), Y = y + f * 0.33 + b * (bh - f * 0.66), z = f * 0.21;
    g.beginPath();
    g.moveTo(X, Y - z);
    g.lineTo(X + z, Y);
    g.lineTo(X, Y + z);
    g.lineTo(X - z, Y);
    g.closePath();
    g.fillStyle = "#fff";
    g.fill();
  }
  g.textAlign = "center";
  g.textBaseline = "middle";
  v.forEach((l, i) => g.fillText(l, x + bw / 2, y + f * 0.75 + f * 1.4 * (i + 0.5)));
  g.restore();
}
function bubble(g, w, h, t, all, pin, keep) {
  if (!keep) g.clearRect(0, 0, w, h);
  if (!t) return;
  if (q.cfg.look === "默片") {
    card(g, w, h, all);
    return;
  }
  const f = fh() * (q.cfg.look === "Game Boy" ? 0.074 : 0.056);
  g.save();
  if (pin) {
    const u = (performance.now() - pinBob) / 380;
    if (u < 1) g.translate(0, -f * 0.28 * Math.sin(Math.PI * u));
  }
  g.font = `700 ${f}px "Hiragino Sans GB","PingFang SC",sans-serif`;
  const L = [""];
  if (pin === 2) L[0] = all;
  else for (const k2 of all.match(/[a-z'’]+|./giu)) {
    const c = L.at(-1);
    if (c && !/^[，。！？、…～,.!?~ ]/.test(k2) && (/[，。！？!?]$/.test(c) || g.measureText(c + k2).width > f * (lang === "en" ? 7.6 : lang === "ja" ? 6.6 : all.startsWith("这是来自世界") ? 6.3 : 5.3))) L.push(k2);
    else L[L.length - 1] += k2;
  }
  let n = [...t].length;
  let v0 = L.map((l) => {
    const o = [...l].slice(0, Math.max(0, n)).join("");
    n -= [...l].length;
    return o.trimStart();
  }).filter(Boolean), v = pin ? v0.slice(0, 3) : v0.slice(-2), bw = Math.max(...v.map((l) => g.measureText(l).width)) + f * 1.3, bh = v.length * f * 1.3 + f * 0.9, k = fh(), [e0, e1] = [eyes(0), eyes(2)], cx = (e0[0] + e1[0]) / 2, cy = (e0[1] + e1[1]) / 2, O = side || 1, cl = (v2, a, b) => Math.max(a, Math.min(b, v2)), fg = work && kind === "fm" && !perched, P = fg ? [cx - k * 0.13, cy - k * 0.36] : side ? [cx + O * k * 0.1, cy - k * 0.33] : perched ? [cx + k * 0.255, cy - k * 0.275] : [cx + k * 0.295, cy + k * 0.03], x = fg ? 4 : side ? cl(P[0] + O * k * 0.1 - bw / 2, 4, w - bw - 4) : Math.min(P[0] + k * (perched ? 0.02 : 0.06), w - bw - 4), y = Math.max(4, fg ? P[1] - bh - k * 0.02 : perched ? P[1] - bh - k * 0.045 : P[1] - bh * 0.3);
  if (pin === 2) {
    const F = [...oxB ? [oxB.是, oxB.否] : [], signB].filter(Boolean).map(([a, b, r2]) => [a, b, r2 * 1.35]), ov = (a, b, c) => Math.max(0, Math.min(a + bw, c[0] + c[2]) - Math.max(a, c[0] - c[2])) * Math.max(0, Math.min(b + bh, c[1] + c[2]) - Math.max(b, c[1] - c[2])), M = [cx, cy + k * 0.1];
    let best = null;
    for (const [i, [a0, b0]] of [[x, y], [cx - k * 0.3 - bw, cy - bh * 0.6], [cx - bw / 2, cy - k * 0.58 - bh], [cx + k * 0.3, cy - bh * 0.6], [cx - bw / 2, cy + k * 0.3], [cx - k * 0.3 - bw, cy + k * 0.12], [cx + k * 0.14, cy + k * 0.1]].entries()) {
      const a = cl(a0, 4, w - bw - 4), b = cl(b0, 4, h - bh - 4), sc = F.reduce((z, c) => z + ov(a, b, c) * 12, 0) + ov(a, b, [cx, cy, k * 0.17]) * 3 + Math.hypot(a + bw / 2 - M[0], b + bh / 2 - M[1]) * 0.5 + i * 3;
      if (!best || sc < best[2]) best = [a, b, sc];
    }
    x = best[0];
    y = best[1];
  }
  const dn_ = P[1] > y + bh, bx = cl(P[0] + f * 0.5, x + f * 0.8, x + bw - f * 1.2), by = cl(P[1], y + f * 0.7, y + bh - f * 0.7), B0 = dn_ ? [bx, y + bh] : [x, by], dx = P[0] - B0[0], dy = P[1] - B0[1], dl = Math.hypot(dx, dy) || 1, tl = Math.min(dl, f * 1.5), tip2 = [B0[0] + dx / dl * tl, B0[1] + dy / dl * tl], r = f * 0.34;
  g.lineJoin = "round";
  g.beginPath();
  [[x + 6, y], [x + bw - 5, y + 3], [x + bw, y + bh - 6], [x + bw - 9, y + bh], ...dn_ ? [[bx + r, y + bh - 1], tip2, [bx - r, y + bh - 2]] : [], [x + 4, y + bh - 2], ...dn_ ? [] : [[x + 0.5, by + r], tip2, [x + 1, by - r]]].forEach((p, i) => i ? g.lineTo(...p) : g.moveTo(...p));
  g.closePath();
  g.fillStyle = "#fff";
  g.fill();
  g.strokeStyle = "#4a2a22";
  g.lineWidth = f * 0.13;
  g.stroke();
  g.fillStyle = "#4a2a22";
  g.textBaseline = "middle";
  v.forEach((l, i) => g.fillText(l, x + f * 0.65, y + f * 0.5 + f * 1.3 * (i + 0.5)));
  g.restore();
}
const AC = new (window.AudioContext || window.webkitAudioContext)(), BUF = {}, OUT = AC.createGain(), MSD = AC.createMediaStreamDestination();
OUT.connect(AC.destination);
OUT.connect(MSD);
let mute = false;
let acT = performance.now();
const wakeAC = () => {
  acT = performance.now();
  if (AC.state !== "running") {
    if (AC.state !== "suspended") post({ log: "voice " + AC.state });
    AC.resume();
  }
};
setInterval(() => {
  if (AC.state === "running" && !film && performance.now() - acT > 6e3) AC.suspend();
}, 3e3);
const VOICES = { "清脆": [VOX["尖"], 0.92, 1900], "少年": [VOX["少年"], 0.8, 2100], "慵懒": [VOX["懒"], 0.78, 2100], "低沉": [VOX["闷"], 0.58, 2100] };
let vr = 1;
const LP = AC.createBiquadFilter(), LS = AC.createBiquadFilter(), MK = AC.createGain();
LP.type = "lowpass";
LP.Q.value = -3;
LS.type = "lowshelf";
LS.frequency.value = 260;
LP.connect(LS).connect(MK).connect(OUT);
let muf = 0;
const MUF = { "清脆": 1.1, "少年": 1, "慵懒": 1.04, "低沉": 0.95 };
function setVoice(n) {
  const [V2, r, f] = VOICES[n] || VOICES["清脆"];
  vr = r;
  muf = f || 0;
  LP.frequency.value = f || 2e4;
  LS.gain.value = f ? 2.8 : 0;
  MK.gain.value = f ? MUF[n] : 1;
  for (const k in V2) BUF[k] = V2[k].map(() => null), V2[k].forEach((b, i) => AC.decodeAudioData(Uint8Array.from(atob(b), (c) => c.charCodeAt(0)).buffer, (a) => BUF[k][i] = a));
}
setVoice("清脆");
const AS = { "小": "诶", "猫": "喵", "虎牙": "啊", "波浪": "呜", "嘟": "呜", "坏笑": "嗯", "吐舌": "诶" };
const beep = (hz, at, len2, vol2, to = hz) => {
  const o = AC.createOscillator(), g = AC.createGain(), t = AC.currentTime + at;
  o.type = "square";
  o.frequency.setValueAtTime(hz, t);
  if (to !== hz) for (let i = 1; i <= 6; i++) o.frequency.setValueAtTime(hz + (to - hz) * i / 6, t + len2 * i / 7);
  for (let i = 0; i < 8; i++) g.gain.setValueAtTime(vol2 * (1 - i / 8), t + len2 * i / 8);
  g.gain.setValueAtTime(0, t + len2);
  o.connect(g).connect(OUT);
  o.start(t);
  o.stop(t + len2 + 0.02);
};
const ding = () => {
  const H = (new Date()).getHours();
  if (mute || H < 8 || q.cfg.look === "默片") return;
  wakeAC();
  beep(1048, 0, 0.09, 0.05);
  beep(2096, 0.09, 0.55, 0.05);
};
function chirp(k, seed = 0, rate = 1.72, vol2 = 0.34, slide = 0) {
  const H = (new Date()).getHours();
  if (mute || H < 8 || q.cfg.look === "默片") return;
  wakeAC();
  if (q.cfg.look === "Game Boy") {
    const n = [0, 2, 4, 7, 9][seed % 5] + (seed % 3 ? 0 : 12), hz = 392 * rate / 1.72 * 2 ** (n / 12);
    beep(hz, 0, 0.085 + (slide ? 0.05 : 0), vol2 * 0.13, hz * (1 + slide));
    return;
  }
  k = AS[k] || k;
  const b = BUF[k]?.[seed % BUF[k].length];
  if (!b) return;
  const s = AC.createBufferSource(), g = AC.createGain(), t = AC.currentTime;
  s.buffer = b;
  const r = rate * vr * (1 + (seed * 7 % 9 - 4) * 0.016);
  s.playbackRate.setValueAtTime(r, t);
  if (slide) s.playbackRate.linearRampToValueAtTime(r * (1 + slide), t + b.duration / r);
  if (muf) {
    g.gain.setValueAtTime(0, t);
    g.gain.linearRampToValueAtTime(vol2, t + 0.012);
  } else g.gain.value = vol2;
  s.connect(g).connect(muf ? LP : OUT);
  s.start();
}
function talk(said2, line) {
  const c = [...said2], ch = c.at(-1);
  if (!ch || /[，。！？、…～,.!?~ ]/.test(ch)) return;
  const rest2 = [...line].slice(c.length), end = !rest2.filter((x) => !/[，。！？、…～,.!?~ ]/.test(x)).length, ask = /[？?]/.test(rest2.join(""));
  const m = q.mood.startsWith("m:") ? q.mood.slice(2) : "诶";
  chirp(m, ch.codePointAt(0), (end ? ask ? 1.95 : 1.58 : 1.72) * (ch === "喵" ? 0.9 : 1), 0.34, end ? ask ? 0.22 : -0.1 : 0);
}
const run = (dir) => [1, -1].flatMap((k) => {
  const p = (k2, o = {}) => ({ spin: dir > 0 ? 0.13 : -0.047, yaw: -dir * 0.42, lean: 0.05, y: 0.07, ll: k2 * 0.66, lr: -k2 * 0.66, l: 0.3, r: 0.3, al: -k2 * 1.2, ar: k2 * 1.2, el: 0.2, er: 0.2, tilt: k2 * 0.04, lag: dir * 0.22, ...o });
  return [[1.5, p(k)], [1.5, p(k * 0.25, { y: 0, sq: -0.06 })]];
});
q.define("右", run(1));
q.define("左", run(-1));
q.define("拎", [[2, { y: 0.05, sq: 0.07, l: 0.75, r: 0.75, el: 0.4, er: 0.4, ll: 0.3, lr: -0.3, face: "x", lag: 0.2 }], [2, { y: 0.05, sq: 0.07, l: 0.95, r: 0.95, el: 0.4, er: 0.4, ll: -0.3, lr: 0.3, face: "x", lag: -0.2 }]]);
q.define("缩", [[1, { sq: 0.05, nod: -0.03 }], [2, { sq: -0.13, nod: 0.05, y: -0.015, l: 0.25, r: 0.25, lag: 0.12 }], [4, { sq: -0.24, nod: 0.09, y: -0.03, l: 0.4, r: 0.4, lag: -0.08, face: "blink" }], [24, { sq: -0.24, nod: 0.09, y: -0.03, l: 0.4, r: 0.4, lag: -0.08, face: "blink" }]]);
q.define("回神住", [[4, { sq: 0.02, face: "blink" }]]);
q.define("晕拎", [[2, { y: 0.05, sq: 0.07, l: 0.8, r: 0.7, el: 0.4, er: 0.45, ll: 0.35, lr: -0.25, tilt: 0.06, face: "@", lag: 0.3 }], [2, { y: 0.05, sq: 0.06, l: 0.95, r: 1, el: 0.45, er: 0.4, ll: -0.3, lr: 0.35, tilt: -0.05, face: "@", lag: -0.3 }]]);
q.define("回神", [[1, { sq: -0.12, face: "@" }], [1, { x: 0.035, tilt: 0.07, yaw: 0.1, sq: 0.03, face: "@", lag: 0.25 }], [1, { x: -0.03, tilt: -0.06, yaw: -0.09, face: "@", lag: -0.25 }], [1, { x: 0.02, tilt: 0.035, yaw: 0.05, face: "@", lag: 0.15 }], [1, { x: -0.012, tilt: -0.02, yaw: -0.03, face: "@" }], [2, { sq: 0.02, face: "blink" }], [2, {}]]);
q.define("摔", [[2, { sq: -0.26, l: 0.6, r: 0.6, lag: 0.5, face: "x" }], [2, { sq: 0.07, face: "x" }], [6, { y: -0.155, ll: 1.45, lr: 1.45, ol: 0.1, or: 0.1, nod: 0.08, face: "m:波浪" }], [2, { y: -0.155, ll: 1.45, lr: 1.45, face: "blink" }], [2, { sq: -0.1 }]]);
const len = (n) => q.keys(n).reduce((a, b) => a + b, 0) / 12, pick = (a) => a[Math.random() * a.length | 0];
let twinkle = -1e9, edged = false, seq = [], seqEnd = null, perched = false, proneT = 0, hand = 0, busy = 0, wait = 2, mode = "idle", dist = 0, rot = 0, want = 0, wantN = 0, gN = 0, gY = 0, seen = 0, hug = 0, rock = 0, rk = 0, squeeze = 0, last = performance.now();
const LINES = ["喵", "抱抱！", "哼", "在看什么？", "我也要看", "嘿嘿", "啾", "略略略", "坐一会儿", "今天也在呀"];
const sink = (a, b) => {
  sH = tH = a;
  sK = tK = b;
  q.sink(a, b);
};
const act = (n) => {
  if (window.sillWin && (n === "抖毛" || n === "融化")) return;
  if (zz && perched) sink(0, 0);
  if (n === "热可可") brew();
  q.act(n);
  busy = len(n);
  mode = "act";
}, say = (t) => {
  t = w_(t);
  if (zz && perched) sink(0, 0);
  q.say(t, { look: false });
  busy = len("说话") + 0.3;
  mode = "act";
};
const go = (d) => {
  mode = "run";
  dist = Math.abs(d);
  dirn = Math.sign(d);
  q.act(dirn > 0 ? "右" : "左", true);
};
let dirn = 1;
const lie = () => {
  mode = "prone";
  q.act(perched ? "扒" : "趴", true);
}, rest = () => {
  if (alarm) {
    mode = "alarm";
    alarm.c = -1;
    return;
  }
  if (zz) {
    doze();
    return;
  }
  if (work) {
    mode = "work";
    q.act(pose(), true);
    return;
  }
  if (perched) {
    lie();
    wait = 240 + Math.random() * 300;
  } else if (proneT > 0) lie();
  else {
    mode = "idle";
    wait = 60 + Math.random() * 120;
  }
};
function thump(v = 1) {
  const H = (new Date()).getHours();
  if (mute || H < 8 || q.cfg.look === "默片") return;
  wakeAC();
  const n = AC.sampleRate * 0.05 | 0, b = AC.createBuffer(1, n, AC.sampleRate), d = b.getChannelData(0);
  for (let i = 0; i < n; i++) d[i] = (Math.random() * 2 - 1) * Math.exp(-i / n * 7);
  const s = AC.createBufferSource(), f = AC.createBiquadFilter(), g = AC.createGain();
  s.buffer = b;
  f.type = "bandpass";
  f.frequency.value = hand ? 620 : 520;
  f.Q.value = 1.1;
  g.gain.value = 0.3 * v;
  s.connect(f).connect(g).connect(OUT);
  s.start();
}
function think() {
  if (SC.length && SC[SC.length - 1].now && !alarm && Math.random() < 0.3) {
    knit();
    return;
  }
  if (perched) {
    wait = 240 + Math.random() * 420;
    if (Math.random() < 0.5) say(pick(["喵", "在看什么？", "我也要看", "哼", "嘿嘿"]));
    return;
  }
  if (!may("小动作")) {
    wait = 45;
    return;
  }
  const r = Math.random();
  if (r < 0.15) say(pick(LINES));
  else act(pick(["歪头", "坐", "坐", "叉腰", "挥手", "蹦", "转圈", "蹭蹭", "懒腰", "懒腰", "喷嚏"]));
}
let film = null;
function shoot(now) {
  if (!film) return;
  const { g, w, h, k } = film, K = k.getContext("2d");
  if (now === 1) {
    K.clearRect(0, 0, w, h);
    K.save();
    K.translate(w / 2, h / 2);
    K.rotate(side * Math.PI / 2);
    K.drawImage(cv, -cv.width / 2, -cv.height / 2);
    K.restore();
  }
  g.fillStyle = (film.n ^= 1) ? "#fbf3e8" : "#fbf3e9";
  g.fillRect(0, 0, w, h);
  g.drawImage(k, 0, 0);
  g.drawImage(document.getElementById("b"), 0, 0, w, h);
}
function rec(sec, path) {
  if (film) return;
  AC.resume();
  const o = document.createElement("canvas"), bb = document.getElementById("b");
  o.width = Math.round(bb.width / 2) * 2;
  o.height = Math.round(bb.height / 2) * 2;
  const hum = AC.createOscillator(), hg = AC.createGain();
  hg.gain.value = 4e-5;
  hum.connect(hg).connect(OUT);
  hum.start();
  film = { g: o.getContext("2d"), w: o.width, h: o.height, n: 0, k: Object.assign(document.createElement("canvas"), { width: o.width, height: o.height }) };
  const st = o.captureStream(24);
  MSD.stream.getAudioTracks().forEach((t) => st.addTrack(t));
  const fl = setInterval(shoot, 42);
  const m = new MediaRecorder(st, { mimeType: "video/mp4", videoBitsPerSecond: 4e6 }), P = [];
  m.ondataavailable = (e) => e.data.size && P.push(e.data);
  m.onstop = () => {
    film = null;
    hum.stop();
    clearInterval(fl);
    const f = new FileReader();
    f.onload = () => post({ film: f.result.split(",")[1], path });
    f.readAsDataURL(new Blob(P, { type: "video/mp4" }));
  };
  m.start();
  setTimeout(() => m.stop(), sec * 1e3);
}
let cx_ = 0, cw_ = 0, ct_ = 0;
const calmX = () => {
  if (want !== cw_) {
    cw_ = want;
    ct_ = performance.now();
  } else if (performance.now() - ct_ > 1200) cx_ = want;
  return cx_;
};
const arms3 = () => {
  let r = "";
  q.group.traverse((o) => {
    if (o.userData.x !== void 0 || o.name === "ahoge" || o.type === "Group") r += o.rotation.x.toFixed(2) + o.rotation.z.toFixed(2) + (o.userData.k || "") + (o.visible ? "" : "h");
  });
  return r;
};
function skin(id, src) {
  const im = new Image();
  im.onload = () => {
    const b = document.createElement("canvas");
    b.width = im.width;
    b.height = im.height;
    const g = b.getContext("2d", { willReadFrequently: true });
    g.drawImage(im, 0, 0);
    const d = Math.min(devicePixelRatio || 1, 2);
    machine(b, g, fh(), im.width / d, Math.round(fh() * d));
    post({ skin: id, png: b.toDataURL().split(",")[1] });
    window.lastSkin = b;
  };
  im.src = "data:image/png;base64," + src;
}
const smile = () => {
  if (!perched || mode !== "prone" || alarm || hug || dn || zz || seq.length) return;
  act("眯一下");
  chirp("嗯", 3, 1.9, 0.14, 0.2);
};
window.pet = { secs: len, ducks: (n) => ducks.set(n), duckQuack: (b) => ducks.quack(b), duckTap: (x, y) => ducks.tap(x, y), duckSheet: (n, s, Y) => ducks.sheet(n, s, Y), duckPeek: () => ({ n: ducks.list.length, row: ducks.row && { x: ducks.row.x, dir: ducks.row.dir } }), java(b) {
  coJf = b === void 0 ? true : b;
}, sky(t) {
  sky = typeof t === "number" && isFinite(t) ? { t, at: Date.now() } : null;
}, smile, guest, done, pops, rec, skin, slips(L, fresh) {
  SL = L;
  slKey = "";
  if (fresh) {
    slT = performance.now();
    chirp("哦", L.length, 2.1, 0.16, 0.2);
    if ((mode === "prone" || mode === "idle") && !zz && !dn) window.pet.look(-0.8, 0.1);
  }
}, slipOut(i) {
  slOut = i;
}, slipBack() {
  slOut = 0;
  slKey = "";
}, slipGive(i) {
  slGave = i;
  slGaveT = performance.now();
  chirp("诶", 2, 2.1, 0.24, 0.15);
}, open(b) {
  openM(b);
}, dealt(b) {
  dealt = b;
  slKey = "";
  if (b) chirp("诶", 1, 2, 0.2, 0.2);
}, nodProbe() {
  return { mode, side, alarm: alarm ? { kind: alarm.kind, x: alarm.x, pick: alarm.pick ? alarm.pick.k : "" } : null, oxB: oxB ? { 是: oxB.是, 否: oxB.否 } : null, said: !!said, w: innerWidth, h: innerHeight };
}, state() {
  return { hid: slipHid(), box: slipBox().map(Math.round), slips: SL.length, said: !!said, dealt, side, perched, w: innerWidth, h: innerHeight, dpr: devicePixelRatio };
}, zone(z) {
  openM(z === 1);
  if (slot !== (z === 2)) {
    slot = z === 2;
    slKey = "";
    if (slot && zz) setSleep(false);
  }
}, eat() {
  eat();
}, refuse(t) {
  mouth = false;
  act("不吃");
  setTimeout(() => say(t), 900);
}, knock(t, lv2, h, k, x) {
  const me = ++knockN;
  knockP = 0;
  knockQ = null;
  knockX = x;
  if (!t) {
    if (palmTalk()) q.stop();
    setAlarm(null);
    return;
  }
  if (!may("举牌")) {
    knockQ = [t, lv2, h, k, x];
    return;
  }
  t = w_(t);
  knockT = t;
  knockK = k || "";
  knockS = performance.now();
  if (zz) setSleep(false);
  if (k === "批准") {
    setAlarm(t, lv2, h, k, x);
    chirp("诶", 1, 2, 0.26, 0.2);
    setTimeout(() => me === knockN && chirp("嗯", 2, 1.8, 0.22, 0.15), 150);
    return;
  }
  if (k === "点头") {
    setAlarm(t, lv2, h, k, x);
    palmS = first1(t);
    q.say(palmS, { base: UPP });
    return;
  }
  knockP = performance.now() + len0(t) + 80;
  say(t);
  setTimeout(() => {
    if (me === knockN) setAlarm(t, lv2, h, k, x);
  }, len0(t));
}, nodMark(x, on) {
  const i = MKS.indexOf(x);
  if (on && i < 0) {
    MKS.push(x);
    MKT[x] = performance.now();
  }
  if (!on && i >= 0) {
    MKS.splice(i, 1);
    mkGone = 1;
  }
}, nodOff(x) {
  if (knockX === x) {
    knockN++;
    knockX = null;
    knockP = 0;
  }
  if (knockQ && knockQ[4] === x) knockQ = null;
  if (alarm && alarm.kind === "批准" && alarm.x === x && !alarm.pick) {
    alarm.pick = { k: "", t: performance.now() };
    const A = alarm;
    setTimeout(() => {
      if (alarm === A) setAlarm(null);
    }, 600);
  }
}, sleep(b) {
  zzW = !!b;
  if (b && may("睡觉")) knitEnd();
  setSleep(b);
}, scarf(L) {
  SC = L;
}, knit() {
  knit();
}, tip() {
  tip();
}, busy(b) {
  busyK = !b ? "" : KIND[b] ? b : "run";
  if (busyK) finCut();
  refresh();
}, fm(o) {
  if (o && o.lost) {
    lose();
    return;
  }
  lostN++;
  lostOn = false;
  if (!(o && o.on) && fm && (kind === "fm" || perched)) {
    if (!foldT) {
      foldT = performance.now();
      chirp("诶", 1, 2.2, 0.2, -0.3);
      const me = lostN;
      setTimeout(() => {
        if (me === lostN) {
          foldT = 0;
          fm = null;
          refresh();
          fmPoof();
        }
      }, 290);
    }
    return;
  }
  foldT = 0;
  if (!fm) {
    openT = performance.now() + (perched ? 380 : 60);
    chirp("诶", 2, 2.2, 0.22, 0.35);
    fmPoof();
  }
  const was = fm;
  fm = o && o.on ? o : null;
  if (fm && !was) mastT = performance.now();
  if (fm && (!was || was.id !== fm.id || was.tuning !== fm.tuning)) {
    fmT = performance.now();
    if (!fm.tuning && (!was || was.tuning || was.id !== fm.id)) {
      litT = performance.now();
      const w = fm.from?.[lang] || fm.from?.zh;
      if (w) setTimeout(() => {
        if (fm && !fm.tuning && !alarm && !hug && !dn && !show() && performance.now() > hush) say(lang === "en" ? "From " + w + "…" : lang === "ja" ? w + "から…" : "来自" + w + "…");
      }, 900);
    }
    if (work && kind === "fm" && mode === "work") q.act(pose(), true);
  }
  refresh();
}, fmBox() {
  return fmBox;
}, vol(v, q2) {
  vol = v;
  if (!q2) volT = performance.now();
}, tell(t) {
  hush = performance.now() + len0(t);
  refresh();
  if (zz) setSleep(false);
  setTimeout(() => say(t), 120);
  setTimeout(() => refresh(), len0(t) + 60);
}, lang(l) {
  lang = l;
}, voice(n, hi) {
  setVoice(n);
  if (hi) setTimeout(() => say("你好呀"), 250);
}, poke() {
  if (!fm && !pokeT) pokeT = performance.now();
}, hello(t, ms) {
  hush = performance.now() + ms;
  if (zz) setSleep(false);
  refresh();
  setTimeout(() => say(t), 350);
  setTimeout(() => refresh(), ms + 60);
}, style(n) {
  const o = q.cfg.look;
  q.set({ look: n });
  if (n === "Game Boy" && o !== n && performance.now() > 4e3) ding();
  said = "\0";
  size();
  sig = "";
  handSig = "-";
}, frames(n) {
  q.set({ frames: n });
  sig = "";
}, ledge(a, b) {
  q.ledge(a, b);
}, awake(b) {
  awake = b;
}, poof() {
  const h = fh(), [ex, ey] = eyes(1), ax = side ? [side, 0] : [0, -1], px = [-ax[1], ax[0]], n = performance.now();
  pfL = [[0, -0.05, 0.21], [-0.17, 0.08, 0.15], [0.18, 0.11, 0.14]].map(([a, b, z], i) => ({ x: ex + (px[0] * a + ax[0] * -b) * h, y: ey + (px[1] * a + ax[1] * -b) * h, t: 0, t0: n, s: z, n: ++puN }));
  setTimeout(() => {
    if (pfL.length) q.group.visible = false;
  }, 83);
}, unpoof() {
  pfL = [];
  q.group.visible = true;
}, poofIn(sd = 0) {
  window.pet.perch(true, sd, false, true);
  q.group.visible = true;
  const h = fh(), [ex, ey] = eyes(1), ax = side ? [side, 0] : [0, -1], px = [-ax[1], ax[0]], n = performance.now();
  pfL = [[0, -0.05, 0.21], [-0.17, 0.08, 0.15], [0.18, 0.11, 0.14]].map(([a, b, z]) => ({ x: ex + (px[0] * a + ax[0] * -b) * h, y: ey + (px[1] * a + ax[1] * -b) * h, t: 0, t0: n, s: z, n: ++puN }));
}, perch(b, sd = 0, star = false, still2 = false) {
  perched = b;
  side = b ? sd : 0;
  size();
  q.peek(b, side);
  gd.visible = !b;
  edged = b;
  proneT = 0;
  if (!hug && !dn) {
    busy = 0;
    if (b) wait = 200 + Math.random() * 300;
    b ? lie() : (q.stop(), mode = "idle", wait = 2);
  }
  if (b && still2) {
    zz = 0;
    hush = performance.now() + 1500;
    refresh();
    puffs = [];
    bits = [];
    setTimeout(() => refresh(), 1560);
    twinkle = -1e9;
    seen = 0;
    want = wantN = gY = gN = 0;
    mode = "prone";
    q.act("扒", true);
    sink(0, 0);
    seq = [];
    seqEnd = null;
    lv = "";
    onN = 1;
  } else if (b) {
    sink(1, 1);
    seq = [[1, 0.34, 0], [1, -0.035, 0], [1, 0, 0]];
    seqEnd = null;
    if (star) twinkle = performance.now() + 120;
  }
}, duck() {
  proneT = 0;
  if (mode === "run") {
    q.stop();
    mode = "idle";
  }
  edged = true;
  seq = [[1, 0.18, 0], [1, 0.45, 0], [1, 1, 0], [1, 1, 1]];
  seqEnd = () => post({ ducked: 1 });
}, hop() {
  side = 0;
  size();
  seq = [];
  sink(0, 0);
  q.peek(false);
  perched = false;
  gd.visible = true;
  edged = false;
  mode = "held";
  q.act("拎", true);
  chirp("哦", 1, 2, 0.22, 0.3);
}, slap(x, y) {
  if (hug || dn || mode === "held" || mode === "run" || mode === "act" && q.said) return;
  window.pet.look(x, y);
  proneT = 8;
  hand ^= 1;
  q.act(perched ? hand ? "扒右" : "扒左" : hand ? "啪右" : "啪左");
  busy = 0.36;
  mode = "slap";
  thump();
}, say, act, go, wear(n) {
  if (WARD[n] || (n === "光着" || n === "围巾") && HEAD[skull]) worn = n;
  dress();
}, carry(n, quiet) {
  acc = typeof n === "string" && n ? n : null;
  dress();
  if (quiet || !q.group.visible) return;
  q.boing(-2.6);
}, head(n) {
  rolled(n);
  skull = n;
  worn = HEAD[n] ? "光着" : tod();
  dress();
}, roll() {
  roll(false);
}, dizzy(b) {
  dizzy = !!b;
  if (mode === "held") q.act(dizzy ? "晕拎" : "拎", true);
}, soon(m, w) {
  soonF = { m: +m, w: !!w, t: performance.now() };
}, idle(s) {
  const n = performance.now();
  idF = { s, t: n };
  if (gm && !gm.z_ && n - s * 1e3 > mvT + 1200) {
    const c = gbC();
    if (c && c.k < 0.7 && gm.s !== "藏") gbHide("藏掌机");
  }
}, look(x, y) {
  gbLook(x, y);
  if (side) [x, y] = side > 0 ? [-y, x] : [y, -x];
  const c = (v, a, b) => Math.max(a, Math.min(b, v));
  want = c(x, -1, 1);
  wantN = c(-y * 0.34, -0.36, 0.16);
  seen = performance.now();
}, wall() {
  if (mode === "run") dist = 0;
}, hit(x, y) {
  if (mkAt(x, y)) return true;
  if (alarm && alarm.kind === "批准" && mode === "alarm") {
    oxHov = oxAt(x, y);
    oxHovT = performance.now();
    if (oxHov) return true;
  }
  if (alarm && mode === "alarm" && alarm.kind !== "批准" && !seq.length && !hug && signB && Math.hypot(x - signB[0], y - signB[1]) < signB[2]) return true;
  if (onFm(x, y) || onSc(x, y) >= 0) return true;
  ray.setFromCamera(frame(x, y), cam);
  return ray.intersectObject(q.group, true).length > 0;
}, kiss() {
  act("亲你");
  setTimeout(() => {
    kiss = performance.now();
    chirp("呜", 1, 2.3, 0.32, 0.5);
  }, 620);
}, tap() {
  demo = 1;
  dn = { x: 0, y: 0, t: performance.now() };
  up();
}, hug(on) {
  demo = 1;
  if (on) {
    dn = { x: 0, t: performance.now() };
    embrace();
  } else up();
}, mute(b) {
  mute = !!b;
}, held() {
  if (rollPh === 1) {
    rollN++;
    rollPh = 0;
  }
  if (side) {
    side = 0;
  }
  if (!show()) size();
  seq = [];
  sink(0, 0);
  q.peek(false);
  perched = false;
  gd.visible = true;
  edged = false;
  chirp("咦", 0, 2.1, 0.32, 0.25);
  mode = "held";
  q.act(dizzy ? "晕拎" : "拎", true);
}, ground() {
  dizzy = false;
  perched = false;
  side = 0;
  size();
  q.peek(false);
  edged = false;
  gd.visible = true;
  seq = [[1, 0.3, 0], [1, -0.03, 0], [1, 0, 0]];
  seqEnd = null;
  q.stop();
  mode = "idle";
  wait = 3;
}, landed(h) {
  perched = false;
  q.peek(false);
  gd.visible = true;
  proneT = 0;
  chirp("哦", 2, 1.5, 0.32, -0.25);
  if (dizzy) {
    dizzy = false;
    act("回神");
    setTimeout(() => roll(true), (len("回神") - 0.34) * 1e3);
    return;
  }
  h > 60 ? act("摔") : act("坐");
} };
const ray = new T.Raycaster();
const pt = (e) => {
  ray.setFromCamera(frame(e.clientX, e.clientY), cam);
  return ray.intersectObject(q.group, true)[0]?.point;
};
q.define("捣鼓", [[2, { nod: 0.16, yaw: 0.1, tilt: 0.07, x: 0.03, sq: -0.05, l: 0.5, r: 0.2, lag: 0.14, face: "n" }], [1, { nod: 0.2, yaw: 0.14, tilt: 0.02, sq: 0.03, l: 0.2, r: 0.5 }], [2, { nod: 0.15, yaw: 0.02, tilt: -0.07, x: -0.03, sq: -0.05, l: 0.2, r: 0.5, lag: -0.14, face: "n" }], [1, { nod: 0.2, yaw: 0.06, tilt: -0.02, sq: 0.04, l: 0.5, r: 0.2 }], [2, { nod: 0.18, yaw: 0.12, tilt: 0.05, x: 0.02, sq: -0.04, face: "n" }], [1, { nod: 0.1, yaw: 0.08, sq: 0.06, y: 0.02, face: "x" }], [2, { nod: 0.19, yaw: 0.04, tilt: -0.05, x: -0.02, sq: -0.05, face: "n" }]]);
q.define("看书", [[5, { nod: 0.2, yaw: 0.16, tilt: 0.03 }], [5, { nod: 0.2, yaw: 0.05, tilt: 0.03 }], [5, { nod: 0.21, yaw: -0.06 }], [5, { nod: 0.21, yaw: -0.16, sq: -0.02 }], [1, { nod: 0.17, yaw: -0.04, face: "blink" }], [4, { nod: 0.2, yaw: 0.16, tilt: -0.03 }], [5, { nod: 0.2, yaw: 0.05, tilt: -0.03 }], [5, { nod: 0.21, yaw: -0.06 }], [5, { nod: 0.21, yaw: -0.16, sq: -0.02 }], [1, { nod: 0.17, yaw: -0.04, face: "blink" }]]);
q.define("坐着看书", [[0.16, 0.03], [0.05, 0.03], [-0.06, 0], [-0.16, 0], [0.16, -0.03], [0.05, -0.03], [-0.06, 0], [-0.16, 0]].flatMap(([yaw, tilt], i) => {
  const a = { y: -0.155, ll: 1.45, lr: 1.45, ol: 0.1, or: 0.1, nod: 0.14, yaw, tilt };
  return i % 4 === 3 ? [[5, a], [1, { ...a, yaw: -0.04, face: "blink" }]] : [[i === 4 ? 4 : 5, a]];
}));
q.define("写字", [...[0, 1, 2, 3, 4, 5, 6].map((i) => [4, { nod: 0.2, yaw: 0.08 - i * 0.027, tilt: -0.02 + i * 7e-3, face: i === 4 ? "x" : "n" }]), [1, { nod: 0.1, sq: 0.03, face: "blink" }], [2, { nod: 0.09, yaw: 0.06, tilt: -0.02 }]]);
let jit = 0;
let SC = [], knitN = 9e4, knitOn = 0, scBox = null;
const SCN = 12, YARN = { k: ["#f4a9b8", "#dd8398"], h: ["#f0a263", "#d27f42"], f: ["#8db4d8", "#6590ba"], g: ["#c3bdbb", "#a09997"] };
const strand = (r) => {
  const W = [["k", r.k], ["h", r.h], ["f", r.f ? 4 : 0]].filter((e) => e[1]).map(([c2, n]) => [c2, 1 + Math.sqrt(n)]);
  if (!W.length) return Array(SCN).fill("g");
  const T_ = W.reduce((a, e) => a + e[1], 0), c = W.map(() => 0);
  return Array.from({ length: SCN }, () => {
    W.forEach((e, i2) => c[i2] += e[1] / T_);
    const i = c.indexOf(Math.max(...c));
    c[i]--;
    return W[i][0];
  });
};
function rowSay(r) {
  const [m, d] = r.d.split("-").map(Number), B = [];
  if (lang === "en") {
    const D2 = r.d === "12-25" ? "Christmas night" : ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"][m - 1] + " " + d, p = (n, a, b) => n + " " + (n > 1 ? b : a);
    if (r.k) B.push(p(r.k, "kiss", "kisses"));
    if (r.h) B.push(p(r.h, "hug", "hugs"));
    if (r.f) B.push("the radio");
    return D2 + ": " + (B.length ? B.join(", ") : "you came by");
  }
  if (lang === "ja") {
    const D2 = r.d === "12-25" ? "クリスマスの夜" : m + "月" + d + "日";
    if (r.k) B.push("ちゅー" + r.k + "回");
    if (r.h) B.push("ぎゅー" + r.h + "回");
    if (r.f) B.push("一緒にラジオ");
    return D2 + "、" + (B.length ? B.join("、") : "来てくれた");
  }
  const D = r.d === "12-25" ? "圣诞夜" : r.d === "12-31" ? "跨年那天" : m + "月" + d + "号";
  if (r.k) B.push("亲了" + r.k + "口");
  if (r.h) B.push("抱了" + r.h + "回");
  if (r.f) B.push("一起听了收音机");
  return D + "，" + (B.length ? B.join("，") : "你来看过我");
}
const knit = () => {
  if (!SC.length || knitOn || busyK) return;
  knitOn = 1;
  refresh();
}, knitEnd = () => {
  if (!knitOn) return;
  knitOn = 0;
  refresh();
};
{
  const K = (o, y = 0) => ({ nod: 0.21 + y, yaw: 0.07, tilt: 0.03, ...o }), S_ = (o) => ({ y: -0.155, ll: 1.45, lr: 1.45, ol: 0.1, or: 0.1, ...K(o, -0.05) }), F = (G) => [[4, G({})], [4, G({ tilt: -0.01, yaw: 0.03 })], [4, G({ tilt: 0.03, yaw: 0.08 })], [4, G({ tilt: -0.01, yaw: 0.04, sq: -0.015 })], [1, G({ face: "blink" })], [5, G({ tilt: 0.05, yaw: 0.02 })], [4, G({ tilt: 0.01, yaw: 0.07 })]];
  q.define("织", F(K));
  q.define("坐着织", F(S_));
}
q.define("找东西", [[10, { nod: 0.1, yaw: -0.18, tilt: -0.07, x: -0.03 }], [1, { nod: 0.14, yaw: 0, sq: -0.05 }], [10, { nod: 0.1, yaw: 0.18, tilt: 0.07, x: 0.03 }], [1, { nod: 0.14, yaw: 0, sq: -0.05 }]]);
{
  const L = (o) => ({ y: -0.155, ll: 1.45, lr: 1.45, ol: 0.1, or: 0.1, x: -0.36, nod: 0.06, yaw: 0.1, tilt: -0.24, ...o });
  q.define("听歌", [[7, L({ face: "blink" })], [5, L({ tilt: -0.215, sq: -0.02, face: "blink" })], [7, L({ tilt: -0.25, lag: -0.05, face: "happy" })], [5, L({ tilt: -0.22, sq: -0.02, face: "blink" })]]);
  q.define("拧台", [[4, L({ nod: 0.12, yaw: 0.34, tilt: -0.12, face: "n" })], [3, L({ nod: 0.14, yaw: 0.36, tilt: -0.14, sq: -0.02, face: "n" })], [1, L({ nod: 0.12, yaw: 0.34, tilt: -0.12, face: "blink" })]]);
}
{
  const P = (o) => ({ peek: 1, spin: 1 / 24, y: -0.8, hl: 0, hr: 0, ...o });
  q.define("扒着听", [[7, P({ tilt: 0.07, face: "blink" })], [5, P({ tilt: 0.02, nod: 0.05, face: "blink" })], [7, P({ tilt: -0.06, face: "happy" })], [5, P({ tilt: -0.01, nod: 0.05, face: "blink" })]]);
  q.define("眯一下", [[1, P({ sq: -0.1, y: -0.86, face: "blink" })], [1, P({ sq: 0.1, y: -0.7, lag: 0.25, face: "happy" })], [2, P({ tilt: 0.12, y: -0.77, lag: 0.08, face: "happy" })], [12, P({ tilt: -0.09, y: -0.79, face: "happy" })], [1, P({ y: -0.82, face: "blink" })]]);
  q.define("扒着拧", [[4, P({ tilt: 0.12, yaw: -0.22, x: -0.03 })], [3, P({ tilt: 0.14, yaw: -0.24, x: -0.03, nod: 0.05 })], [1, P({ tilt: 0.12, yaw: -0.22, x: -0.03, face: "blink" })]]);
}
let fm = null, fmT = 0, busyK = "", fmBox = null, fmX = null;
const fmUp = () => !!(fm && fm.on), refresh = () => setWork(performance.now() < hush ? "" : busyK || (knitOn ? "knit" : "") || (fmUp() ? "fm" : ""));
let hush = 0;
const len0 = (t) => 2600 + [...t].length * 330;
const KIND = { knit: "织", run: "捣鼓", agent: "捣鼓", read: "看书", write: "写字", find: "找东西", fm: "听歌" };
const edgeFm = () => !!(work && kind === "fm" && perched);
const pose = () => kind === "fm" && perched ? fm?.tuning ? "扒着拧" : "扒着听" : kind === "fm" && fm?.tuning ? "拧台" : kind === "read" && !perched ? "坐着看书" : kind === "knit" && !perched ? "坐着织" : KIND[kind];
let kind = "run", next = "run", kindT = 0, atop = null, sheet = -1;
let work = 0, workT = 0, workEnd = 0, lastDone = 0, bits = [], bitT = 0, bitN = 0;
const hs = (n) => {
  const v = Math.sin(n * 127.1 + 3.7) * 43758.5453;
  return v - Math.floor(v);
};
let puffs = [], puffT = 0, puffN = 0;
function drawPuffs(g, now, P0, w0) {
  let F = (P0 || puffs).filter((p) => now - p.t < p.life);
  if (P0) P0.splice(0, P0.length, ...F);
  else puffs = F;
  const L = F.map((p) => {
    const u = (now - p.t) / p.life, s = u < 0.16 ? 0.45 + u / 0.16 * 0.7 : u < 0.3 ? 1.15 - (u - 0.16) / 0.14 * 0.15 : u < 0.62 ? 1 : Math.max(0, 1 - ((u - 0.62) / 0.38) ** 1.5), o = 1 - (1 - u) ** 2;
    return { x: p.x + p.vx * o, y: p.y + p.vy * o, r: p.r * s, u, p };
  }).filter((q2) => q2.r > 0.6);
  if (!L.length) return;
  const w = w0 || fh() * 0.0105;
  const lobes = (q2) => [0, 1, 2, 3, 4].map((i) => {
    const a = q2.p.a + i * 1.2566;
    return [q2.x + Math.cos(a) * q2.r * 0.46, q2.y + Math.sin(a) * q2.r * 0.38, q2.r * (0.56 + 0.1 * hs(q2.p.n + i))];
  }), B = L.map(lobes);
  const all = (f, c) => {
    g.fillStyle = c;
    B.forEach((b) => b.forEach(([x, y, r]) => {
      g.beginPath();
      g.arc(x, y, r + f, 0, 7);
      g.fill();
    }));
  };
  all(w, "#4a2a22");
  all(0, "#fff");
  B.forEach((b, i) => {
    const q2 = L[i];
    g.save();
    g.beginPath();
    b.forEach(([x, y, r]) => {
      g.moveTo(x + r, y);
      g.arc(x, y, r, 0, 7);
    });
    g.clip();
    g.fillStyle = "#e9dccf";
    g.beginPath();
    g.ellipse(q2.x + q2.r * 0.12, q2.y + q2.r * 0.78, q2.r * 0.95, q2.r * 0.42, 0, 0, 7);
    g.fill();
    g.restore();
    if (q2.p.n % 3 === 0 && q2.u > 0.12 && q2.u < 0.75) {
      g.strokeStyle = "#4a2a22";
      g.lineWidth = w * 0.95;
      g.lineCap = "round";
      g.beginPath();
      for (let j = 0; j <= 14; j++) {
        const v = j / 14, z = q2.p.a + (q2.p.n % 2 ? 1 : -1) * v * 7.6 + Math.floor(q2.u * 6) * 0.6, e = q2.r * 0.36 * (0.12 + 0.88 * v);
        g[j ? "lineTo" : "moveTo"](q2.x + Math.cos(z) * e, q2.y - q2.r * 0.08 + Math.sin(z) * e);
      }
      g.stroke();
    }
  });
}
const ducks = makeDucks(T, { makeQQ, makeLook, cfg: () => q.cfg, post, puff: drawPuffs, hs, fh, lineW: 1.35, w_, sfx: () => {
  const H = (new Date()).getHours();
  if (mute || H < 8 || q.cfg.look === "默片") return null;
  wakeAC();
  return { AC, OUT };
} });
const TOOLS = [(g, u) => {
  g.beginPath();
  for (let i = 0; i < 6; i++) {
    const a = i * Math.PI / 3;
    g[i ? "lineTo" : "moveTo"](Math.cos(a) * u * 0.62, Math.sin(a) * u * 0.62);
  }
  g.closePath();
  g.fillStyle = "#b9bfc9";
  g.fill();
  g.stroke();
  g.beginPath();
  g.arc(0, 0, u * 0.24, 0, 7);
  g.fillStyle = "#fff";
  g.fill();
  g.stroke();
}, (g, u) => {
  g.beginPath();
  g.moveTo(-u * 0.16, u * 0.9);
  g.lineTo(u * 0.16, u * 0.9);
  g.lineTo(u * 0.16, -u * 0.2);
  g.lineTo(u * 0.48, -u * 0.45);
  g.lineTo(u * 0.48, -u * 0.95);
  g.lineTo(u * 0.18, -u * 0.68);
  g.lineTo(-u * 0.18, -u * 0.68);
  g.lineTo(-u * 0.48, -u * 0.95);
  g.lineTo(-u * 0.48, -u * 0.45);
  g.lineTo(-u * 0.16, -u * 0.2);
  g.closePath();
  g.fillStyle = "#8fa3b5";
  g.fill();
  g.stroke();
}, (g, u) => {
  g.beginPath();
  for (let i = 0; i < 10; i++) {
    const a = i * Math.PI / 5 - Math.PI / 2, q2 = i % 2 ? u * 0.36 : u * 0.85;
    g[i ? "lineTo" : "moveTo"](Math.cos(a) * q2, Math.sin(a) * q2);
  }
  g.closePath();
  g.fillStyle = "#ffd873";
  g.fill();
  g.stroke();
}, (g, u) => {
  g.beginPath();
  g.rect(-u * 0.55, -u * 0.7, u * 1.1, u * 1.4);
  g.fillStyle = "#fffaf0";
  g.fill();
  g.stroke();
  g.beginPath();
  for (const y of [-0.3, 0, 0.3]) {
    g.moveTo(-u * 0.3, y * u);
    g.lineTo(u * 0.3, y * u);
  }
  g.stroke();
}, (g, u) => {
  g.beginPath();
  g.moveTo(-u * 0.5, -u * 0.8);
  g.lineTo(u * 0.5, -u * 0.8);
  g.lineTo(u * 0.5, -u * 0.5);
  g.lineTo(u * 0.18, -u * 0.45);
  g.lineTo(u * 0.12, u * 0.75);
  g.lineTo(0, u);
  g.lineTo(-u * 0.12, u * 0.75);
  g.lineTo(-u * 0.18, -u * 0.45);
  g.lineTo(-u * 0.5, -u * 0.5);
  g.closePath();
  g.fillStyle = "#d9a05a";
  g.fill();
  g.stroke();
}];
const BALL = (g, u) => {
  g.beginPath();
  [[-0.8, -0.1], [-0.4, -0.7], [0.2, -0.55], [0.7, -0.65], [0.85, 0.1], [0.5, 0.7], [-0.1, 0.55], [-0.6, 0.7]].forEach(([x, y], i) => g[i ? "lineTo" : "moveTo"](x * u, y * u));
  g.closePath();
  g.fillStyle = "#fffaf0";
  g.fill();
  g.stroke();
  g.beginPath();
  g.moveTo(-0.4 * u, -0.1 * u);
  g.lineTo(0.05 * u, 0.1 * u);
  g.lineTo(0.3 * u, -0.25 * u);
  g.stroke();
};
const SFX = ["叮", "咣", "哐", "嘭", "咚", "嗞"];
const PAW = () => {
  const c = q.cfg, h = c.head !== "人" ? c.fur.paw || c.fur.base : c.skin.color, d = "#" + [1, 3, 5].map((i) => Math.round(parseInt(h.slice(i, i + 2), 16) * [0.94, 0.8, 0.74][(i - 1) / 2]).toString(16).padStart(2, "0")).join("");
  return [h, d];
}, q0ring = () => false;
const calmer = (now) => now - workT > 25e3, INK = "#4a2a22", smoky = () => kind === "run" || kind === "agent";
function paw(g, a, b, r, h, k) {
  g.save();
  g.translate(a, b);
  g.rotate(r);
  const q2 = h * 0.043, poly = (z, f) => {
    g.beginPath();
    for (let e = 0; e < 8; e++) {
      const v = (e + 0.5) * Math.PI / 4;
      g[e ? "lineTo" : "moveTo"](Math.cos(v) * z, Math.sin(v) * z * 1.04);
    }
    g.closePath();
    g.fillStyle = f;
    g.fill();
  };
  poly(q2 + h * 0.0105, INK);
  poly(q2, PAW()[0]);
  g.save();
  poly(q2, PAW()[0]);
  g.clip();
  g.fillStyle = PAW()[1];
  g.fillRect(-q2, q2 * 0.42, q2 * 2, q2);
  g.restore();
  if (k && q0ring()) ringBit(g, q2 * 0.36, q2 * 0.3, q2);
  g.restore();
}
const pg = (g, P, f) => {
  g.beginPath();
  P.forEach(([x, y], i) => g[i ? "lineTo" : "moveTo"](x, y));
  g.closePath();
  if (f) {
    g.fillStyle = f;
    g.fill();
  }
};
function rim(g, P, w, lo = 0) {
  const n = P.length;
  let A = 0;
  P.forEach(([x, y], i) => {
    const q2 = P[(i + 1) % n];
    A += x * q2[1] - q2[0] * y;
  });
  const sg = A > 0 ? 1 : -1, W = P.map(([x, y], i) => {
    const q2 = P[(i + 1) % n], ex = q2[0] - x, ey = q2[1] - y, l = Math.hypot(ex, ey) || 1, nx = ey / l * sg, ny = -ex / l * sg;
    return { nx, ny, v: Math.max(lo, Math.min(1, 0.42 - (nx * 0.62 - ny * 0.78) * 0.85)) };
  });
  g.fillStyle = INK;
  P.forEach((a, i) => {
    const e = W[i];
    if (e.v < 0.06) return;
    const b = P[(i + 1) % n], p = W[(i + n - 1) % n], m = W[(i + 1) % n], wa = w * (p.v < 0.06 ? 0 : (p.v + e.v) / 2), wb = w * (m.v < 0.06 ? 0 : (m.v + e.v) / 2), J = (k, o, z) => {
      if (!z) return k;
      const x = o.nx + e.nx, y = o.ny + e.ny, l = Math.max(0.6, Math.hypot(x, y));
      return [k[0] + x / l * z * 1.1, k[1] + y / l * z * 1.1];
    }, mid = w * e.v, M = (t) => [a[0] + (b[0] - a[0]) * t + e.nx * mid, a[1] + (b[1] - a[1]) * t + e.ny * mid];
    g.beginPath();
    [a, J(a, p, wa), M(wa ? 0.3 : 0.55), M(wb ? 0.7 : 0.45), J(b, m, wb), b].forEach(([x, y], j) => g[j ? "lineTo" : "moveTo"](x, y));
    g.closePath();
    g.fill();
  });
}
const cutout = (g, P, f, w) => {
  pg(g, P, f);
  rim(g, P, w);
};
function ringBit(g, x, y, r) {
  const P = (w, h_2) => [[-w, -h_2], [w, -h_2], [w, h_2], [-w, h_2]].map(([a, b]) => [a * r, b * r]);
  g.save();
  g.translate(x, y);
  g.rotate(-0.5);
  pg(g, P(0.36, 0.2), INK);
  pg(g, P(0.29, 0.13), "#eef2f8");
  pg(g, [[0.07 * r, -0.13 * r], [0.29 * r, -0.13 * r], [0.29 * r, 0.13 * r], [-0.03 * r, 0.13 * r]], "#9fa9ba");
  g.restore();
  const t = performance.now() % 6700 / 420;
  if (t < 1) {
    const q2 = r * 0.52 * Math.sin(t * Math.PI), X = x + r * 0.42, Y = y - r * 0.52, c = q2 * 0.2;
    pg(g, [[X, Y - q2], [X + c, Y - c], [X + q2, Y], [X + c, Y + c], [X, Y + q2], [X - c, Y + c], [X - q2, Y], [X - c, Y - c]], "#fff");
  }
}
function mitt(g, a, b, h, k) {
  const r = h * 0.045, o = [];
  for (let e = 0; e < 8; e++) {
    const v = (e + 0.5) * Math.PI / 4;
    o.push([a + Math.cos(v) * r, b + Math.sin(v) * r * 1.04]);
  }
  cutout(g, o, PAW()[0], h * 0.013);
  g.save();
  pg(g, o);
  g.clip();
  g.fillStyle = PAW()[1];
  g.beginPath();
  g.moveTo(a - r, b - r * 0.1);
  g.lineTo(a + r, b + r * 0.75);
  g.lineTo(a + r, b + r * 1.1);
  g.lineTo(a - r, b + r * 1.1);
  g.fill();
  g.restore();
  if (k && q0ring()) ringBit(g, a + r * 0.38, b + r * 0.32, r);
}
const drop = (g, x, y, z, r, w) => {
  const c = Math.cos(r), s_ = Math.sin(r), P = [[0, -1.25], [0.42, -0.35], [0.6, 0.28], [0.3, 0.8], [-0.3, 0.8], [-0.6, 0.28], [-0.42, -0.35]].map(([a, b]) => [x + (a * c - b * s_) * z, y + (a * s_ + b * c) * z]);
  pg(g, P, "#fff");
  rim(g, P, w, 0.4);
};
const spotAt = (h) => perched ? side ? [side > 0 ? h * 0.2 : innerWidth - h * 0.2, innerHeight / 2 + h * 0.13] : [innerWidth / 2, innerHeight - h * 0.1] : [innerWidth / 2, innerHeight - h * 0.15];
const fmPoof = () => {
  if (perched) return;
  const h = fh();
  if (fmSide()) {
    const [x, y, k] = fmAt(h);
    poof(performance.now(), [x, y - h * 0.085 * k], 0.72 * k);
    return;
  }
  poof(performance.now(), [innerWidth / 2 + h * 0.255, innerHeight - h * 0.16], 0.72);
};
function poof(now, at, z = 1) {
  const h = fh() * z, [x, y] = at || spotAt(h);
  for (let i = 0; i < 9; i++) {
    const n = ++puffN, a = i * 0.698 + hs(n);
    puffs.push({ n, t: now - i % 3 * 30, life: 620 * (0.85 + 0.4 * hs(n * 7)), x: x + Math.cos(a) * h * 0.13, y: y + Math.sin(a) * h * 0.05, vx: Math.cos(a) * h * 0.09, vy: Math.sin(a) * h * 0.05 - h * 0.03, r: h * (0.08 + 0.03 * hs(n * 11)), a: hs(n * 13) * 6.28 });
  }
}
const snap = document.createElement("canvas");
function copy() {
  const b = document.getElementById("b");
  snap.width = b.width;
  snap.height = b.height;
  const g = snap.getContext("2d");
  g.translate(snap.width / 2, snap.height / 2);
  g.rotate(side * Math.PI / 2);
  g.drawImage(cv, -cv.width / 2, -cv.height / 2);
}
let anc = null, ancK = "";
function anchor(h, t) {
  const k = [kindT, perched, side, skull, h].join();
  if (k !== ancK || t < 300) {
    ancK = k;
    const a = eyes(0), b = eyes(2);
    anc = [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2, Math.atan2(b[1] - a[1], b[0] - a[0])];
  }
  return anc;
}
let pull = 0, rose = 0;
const LEG = [[0.32, 0.023], [0.26, 0.016], [0.22, 0.01]];
let litT = -1e9;
function bead(g, x, y, q2, w, lit, now) {
  const P = (r, o = 0.3) => [0, 1, 2, 3, 4, 5, 6, 7].map((i) => [x + Math.cos(i * 0.785 + o) * r, y + Math.sin(i * 0.785 + o) * r]);
  if (!lit) {
    cutout(g, P(q2), "#9aa0ac", w);
    return;
  }
  const t = (now - litT) / 1e3, b = Math.floor(now / 500) % 2, pop = t < 0.9 ? [2.2, 3.6, 4.6, 3.8, 3.2, 2.8, 2.5][Math.min(6, Math.floor(t / 0.13))] : b ? 2.55 : 2.15;
  g.save();
  g.globalAlpha = 0.2;
  pg(g, P(q2 * pop, 0.1), "#ffcf5a");
  g.globalAlpha = 0.34;
  pg(g, P(q2 * (1 + (pop - 1) * 0.5), 0.5), "#ffdf8a");
  g.restore();
  cutout(g, P(q2 * 1.05), "#ffd257", w);
  pg(g, P(q2 * 0.5, 0.1).map(([a, c]) => [a + q2 * 0.18, c - q2 * 0.2]), "#fffbe8");
}
function aerial(g, x, y, ang, h, len2, w, lit = 0, now = 0) {
  let a = [x, y];
  const s = Math.sin(ang), c = -Math.cos(ang);
  for (const [l, r] of LEG) {
    const L = l * len2 * h, R2 = r * h * 0.5, b = [a[0] + s * L, a[1] + c * L], n = [-c * R2, s * R2];
    cutout(g, [[a[0] - n[0], a[1] - n[1]], [a[0] + n[0], a[1] + n[1]], [b[0] + n[0], b[1] + n[1]], [b[0] - n[0], b[1] - n[1]]].reverse(), "#c3c9d3", w);
    g.fillStyle = "#8d95a4";
    g.beginPath();
    g.moveTo(a[0] - n[0], a[1] - n[1]);
    g.lineTo(a[0] - n[0] * 0.2, a[1] - n[1] * 0.2);
    g.lineTo(b[0] - n[0] * 0.2, b[1] - n[1] * 0.2);
    g.lineTo(b[0] - n[0], b[1] - n[1]);
    g.fill();
    a = b;
  }
  const q2 = h * 0.022;
  bead(g, a[0] + s * q2 * 0.7, a[1] + c * q2 * 0.7, q2, w, lit, now);
  return a;
}
let mastT = 0;
function mast(g, now, h) {
  const w = h * 0.0125, f = Math.floor(now / 250), tu = fm.tuning, t = now - mastT, sw = tu ? [0.3, -0.22, 0.12, -0.34, 0.22, -0.08][Math.floor(now / 190) % 6] : [0, 0.028, 0.045, 0.028, 0, -0.028, -0.045, -0.028][f % 8] * (fm.kind === "radio" ? 1.5 : 1);
  g.save();
  g.lineJoin = g.lineCap = "round";
  const up2 = Math.min(1, Math.floor(Math.max(0, t - 380) / 90) / 4), out = side > 0 ? Math.PI / 2 : side < 0 ? -Math.PI / 2 : 0, E = side ? [side > 0 ? 0 : innerWidth, innerHeight / 2 + h * 0.42] : [innerWidth / 2 - h * 0.44, innerHeight], fo_ = fold(now), k = 0.62 * up2 * (1 - pull) * (fo_ ? fo_[1] : 1), dx = Math.sin(out), dy = -Math.cos(out);
  if (k > 0.03) {
    const tip2 = aerial(g, E[0] - dx * h * 0.02, E[1] - dy * h * 0.02, out + sw + (side ? 0.08 : -0.08), h, k, w * 0.8, !tu, now), X0 = Math.min(E[0], tip2[0]), Y0 = Math.min(E[1], tip2[1]), m = h * 0.07;
    fmBox = [X0 - m, Y0 - m, Math.abs(E[0] - tip2[0]) + m * 2, Math.abs(E[1] - tip2[1]) + m * 2];
  }
  fmX = null;
  g.restore();
}
let vol = 0.8, volT = -1e9, fmK = null, fmV = null;
let lostN = 0, foldT = 0, lostOn = false;
function lose() {
  const me = ++lostN, go2 = (ms, f) => setTimeout(() => {
    if (me === lostN && fm) f();
  }, ms), end = () => {
    foldT = 0;
    lostOn = false;
    fm = null;
    chirp("哦", 2, 1.5, 0.26, -0.25);
    fmPoof();
    post({ fm: "off" });
    refresh();
  };
  if (!fm) return;
  lostOn = true;
  fm = { ...fm, tuning: true };
  if (work && kind === "fm" && mode === "work") q.act(pose(), true);
  go2(1700, () => say("嗯…信号不佳"));
  const T_ = 3700;
  go2(T_, () => {
    foldT = performance.now();
    chirp("诶", 1, 2.2, 0.22, 0.3);
  });
  go2(T_ + 290, end);
}
const FOLD = [[1.14, 0.8], [0.88, 1.22], [1.1, 0.86], [1.26, 0.42], [0.5, 0.16], [0, 0]], OPEN_ = [[0.45, 0.2], [0.8, 1.34], [1.2, 0.72], [0.9, 1.16], [1.07, 0.92], [0.98, 1.04]];
let openT = -1e9;
const fold = (now) => foldT ? FOLD[Math.min(5, Math.floor((now - foldT) / 55))] : now - openT < 330 ? OPEN_[Math.max(0, Math.min(5, Math.floor((now - openT) / 55)))] : null;
function fmDraw(g, now, h, X0, Y0, aside, H0) {
  const w = (H0 || h) * 0.0125, f = Math.floor(now / 250), tu = fm.tuning, t = now - kindT, sw = tu ? [0.3, -0.22, 0.12, -0.34, 0.22, -0.08][Math.floor(now / 190) % 6] : [0, 0.028, 0.045, 0.028, 0, -0.028, -0.045, -0.028][f % 8] * (fm.kind === "radio" ? 1.5 : 1);
  g.save();
  g.lineJoin = g.lineCap = "round";
  if (perched) {
    g.restore();
    mast(g, now, h);
    return;
  } else {
    const u = h * 0.1, x = X0 ?? innerWidth / 2 + 2.55 * u, y = Y0 ?? innerHeight - h * 0.075, X = 1.95 * u, T_ = -4.5 * u, dk = fm.hour < 6 || fm.hour >= 19, d = !tu && fm.kind === "radio" && f % 4 < 2 ? 1 : 0;
    const fo = fold(now);
    if (fo) {
      g.translate(x, y);
      g.scale(fo[0] || 1e-3, fo[1] || 1e-3);
      g.translate(-x, -y);
    }
    aerial(g, x + X * 0.55, y + T_ + 0.9 * u, 0.3 + sw * 0.6, h, 0.42, w, !tu, now);
    g.translate(x, y);
    g.scale(1 + d * 0.012, 1 - d * 0.014);
    const O = [[-X, 0], [-X, -2.7 * u], [-X * 0.8, -3.75 * u], [-X * 0.4, -4.35 * u], [X * 0.4, -4.35 * u], [X * 0.8, -3.75 * u], [X, -2.7 * u], [X, 0]];
    pg(g, O, "#a9623d");
    pg(g, [[-X, 0], [-X, -2.7 * u], [-X * 0.8, -3.75 * u], [-X * 0.4, -4.35 * u], [-X * 0.18, -4.35 * u], [-X * 0.62, -3.5 * u], [-X * 0.78, -2.6 * u], [-X * 0.78, 0]], "#84482f");
    const I = [[-X * 0.7, -1.75 * u], [-X * 0.7, -2.65 * u], [-X * 0.55, -3.4 * u], [-X * 0.28, -3.85 * u], [X * 0.28, -3.85 * u], [X * 0.55, -3.4 * u], [X * 0.7, -2.65 * u], [X * 0.7, -1.75 * u]];
    pg(g, I, "#e8c98f");
    g.save();
    pg(g, I);
    g.clip();
    g.fillStyle = "#d3ab6b";
    g.beginPath();
    g.moveTo(-X, -1.7 * u);
    g.lineTo(-X, -4 * u);
    g.lineTo(-X * 0.1, -4 * u);
    g.lineTo(-X * 0.5, -1.7 * u);
    g.fill();
    g.fillStyle = "#84482f";
    for (const k of [-1, 0, 1]) g.fillRect(k * X * 0.36 - 0.09 * u, -4 * u, 0.18 * u, 2.4 * u);
    g.restore();
    const D = [[-X * 0.52, -0.72 * u], [-X * 0.46, -1.16 * u], [-X * 0.24, -1.46 * u], [X * 0.24, -1.46 * u], [X * 0.46, -1.16 * u], [X * 0.52, -0.72 * u]];
    pg(g, D, dk ? "#34435f" : "#fff0c4");
    rim(g, D, w * 0.6);
    const go2 = tu ? 0.5 + 0.45 * Math.sin(now / 210) : (fm.fm - 87.5) / 20.5, an = (-1 + go2 * 2) * 1.05;
    g.strokeStyle = "#d9452f";
    g.lineWidth = h * 0.011;
    g.beginPath();
    g.moveTo(0, -0.74 * u);
    g.lineTo(Math.sin(an) * X * 0.42, -0.74 * u - Math.cos(an) * 0.58 * u);
    g.stroke();
    fmK = [x - X * 0.7, y - 0.62 * u, 0.52 * u];
    for (const k of [-1, 1]) {
      const a0 = k < 0 ? -2.3 + vol * 4.6 - 1.57 : tu ? Math.floor(now / 120) * 0.6 : 0.4;
      cutout(g, [0, 1, 2, 3, 4, 5, 6, 7].map((i) => [k * X * 0.7 + Math.cos(i * 0.785 + a0) * 0.27 * u, -0.62 * u + Math.sin(i * 0.785 + a0) * 0.27 * u]), "#f0d9ae", w * 0.7);
      if (k < 0) {
        g.strokeStyle = INK;
        g.lineWidth = h * 9e-3;
        g.beginPath();
        g.moveTo(-X * 0.7 + Math.cos(a0) * 0.06 * u, -0.62 * u + Math.sin(a0) * 0.06 * u);
        g.lineTo(-X * 0.7 + Math.cos(a0) * 0.22 * u, -0.62 * u + Math.sin(a0) * 0.22 * u);
        g.stroke();
        const on = now - volT < 1300;
        if (on || fmV) for (let i = 0; i < 9; i++) {
          const b = -2.3 + i / 8 * 4.6 - 1.57, l = i / 8 <= vol + 0.01, r0 = 0.4 * u, r1 = (l ? 0.6 : 0.52) * u;
          g.strokeStyle = l ? "#ffd257" : "#6b3a26";
          g.lineWidth = h * (l ? 0.013 : 9e-3);
          g.beginPath();
          g.moveTo(-X * 0.7 + Math.cos(b) * r0, -0.62 * u + Math.sin(b) * r0);
          g.lineTo(-X * 0.7 + Math.cos(b) * r1, -0.62 * u + Math.sin(b) * r1);
          g.stroke();
        }
      }
    }
    pg(g, [[-X * 1.08, -0.02 * u], [X * 1.08, -0.02 * u], [X * 1.08, 0.26 * u], [-X * 1.08, 0.26 * u]], "#84482f");
    rim(g, O, w);
    rim(g, [[-X * 1.08, -0.02 * u], [X * 1.08, -0.02 * u], [X * 1.08, 0.26 * u], [-X * 1.08, 0.26 * u]], w * 0.8);
    if (tu && !aside) mitt(g, -X * 0.72 - 0.3 * u, -0.54 * u, h * 0.72, 1);
    const cx = X * 0.98, cy = -3.95 * u, r = 0.32 * u;
    cutout(g, [0, 1, 2, 3, 4, 5, 6, 7].map((i) => [cx + Math.cos(i * 0.785 + 0.39) * r, cy + Math.sin(i * 0.785 + 0.39) * r]), "#fffaf0", w * 0.8);
    g.strokeStyle = INK;
    g.lineWidth = h * 8e-3;
    g.beginPath();
    for (const k of [-1, 1]) {
      g.moveTo(cx - 0.12 * u, cy - 0.12 * u * k);
      g.lineTo(cx + 0.12 * u, cy + 0.12 * u * k);
    }
    g.stroke();
    fmX = [x + cx, y + cy, r * 1.5];
    fmBox = [x - X, y - 4.4 * u, X * 2, 4.6 * u];
  }
  g.restore();
}
let fmSV = 0, gaW = false, gaD = false;
const FMSV = [{ dx: -3.3, k: 1, dy: 0.1, back: 1 }, { dx: -3.8, k: 1, dy: 0.1, back: 1 }, { dx: 3.4, k: 1, dy: 0.1, back: 1 }], fmSide = () => !!(fm && work && kind !== "fm" && !perched && !side), fmBack = () => fmSide() && !!FMSV[fmSV].back, fmAt = (h) => {
  const o = FMSV[fmSV];
  return [innerWidth / 2 + o.dx * h * 0.1, innerHeight - h * (0.075 * o.k + (o.dy || 0)), o.k];
};
function fmBeside(g, now, h) {
  const [x, y, k] = fmAt(h);
  fmDraw(g, now, h * k, x, y, 1, h);
}
if (window.__step) window.__fmsv = (n) => {
  fmSV = n;
};
let pokeT = 0, pokeOff = -1e9;
const POKE = 45e3;
function pokeDraw(g, now) {
  if (!pokeT) return;
  const t = now - pokeT;
  if (fm || t > POKE || alarm || mode === "held") {
    pokeT = 0;
    pokeOff = now;
    if (!fm) fmBox = null;
    return;
  }
  const h = fh(), e = Math.min(1, Math.floor(t / 110) / 5, Math.floor((POKE - t) / 110) / 5), k = 0.36 * Math.max(0, e), out = side > 0 ? Math.PI / 2 : side < 0 ? -Math.PI / 2 : 0, E = side ? [side > 0 ? 0 : innerWidth, innerHeight / 2 + h * 0.4] : [innerWidth / 2 + (perched ? -0.44 : 0.42) * h, innerHeight - (perched ? 0 : h * 0.07)], sw = [0, 0.06, 0.1, 0.06, 0, -0.06, -0.1, -0.06][Math.floor(now / 250) % 8] * (t % 9e3 < 2e3 ? 1.6 : 0.3);
  if (k < 0.03) {
    fmBox = null;
    return;
  }
  const tip2 = aerial(g, E[0], E[1], out + sw + (perched && !side ? -0.08 : 0.08), h, k, h * 0.01), m = h * 0.06;
  fmBox = [Math.min(E[0], tip2[0]) - m, Math.min(E[1], tip2[1]) - m, Math.abs(E[0] - tip2[0]) + m * 2, Math.abs(E[1] - tip2[1]) + m * 2];
}
function knitDraw(g, now, h) {
  const t = now - kindT, u = h * 0.1, w = h * 0.0115, E_ = anchor(h, t), ang = side && perched ? E_[2] : 0, off = (side ? 1.15 : perched ? 0.92 : 1.42) * u, sx = side && perched ? Math.sign(Math.sin(ang)) * 1.5 * u : 0, ox = (perched ? E_[0] - Math.sin(ang) * off - (side ? 0 : u * 0.3) : innerWidth / 2 - u * 0.3) + Math.cos(ang) * sx, oy = E_[1] + Math.cos(ang) * off + Math.sin(ang) * sx;
  g.save();
  g.translate(ox, oy);
  g.rotate(ang);
  g.lineJoin = g.lineCap = "round";
  const done2 = Math.min(SCN, Math.floor(Math.max(0, t - 700) / 950)), full = done2 >= SCN, b = full ? 0 : Math.floor(t / 237) % 2, X = 1.62 * u, sw = X * 2 / SCN, sh = (perched ? 0.27 : 0.21) * u, bow = (x) => 0.1 * u * (1 - (x / X) ** 2), room = perched ? 5 : Math.max(3, Math.floor((innerHeight - h * 0.05 - (E_[1] + off) - 0.42 * u) / (sh * 2))), L = [...SC].reverse().slice(0, room), more = SC.length > room;
  if (full && t > 700 + 950 * SCN + 2600 && knitOn) setTimeout(knitEnd, 0);
  const last2 = L.length * 2 * sh, edge = [[-X, 0], [X, 0], [X * 1.02, last2 * 0.5], [X * 0.99, last2], [0, last2 + 0.12 * u], [-X * 0.99, last2], [-X * 1.02, last2 * 0.5]];
  const top = SC[SC.length - 1], st = strand(top), C = YARN[[...st].sort((a, b2) => st.filter((e) => e === b2).length - st.filter((e) => e === a).length)[0]];
  if (!perched) {
    const bx = 2.95 * u, by = innerHeight - h * 0.075 - (E_[1] + off) - 0.45 * u, R2 = 0.52 * u, a0 = Math.floor(done2 * 1.7) * 0.35;
    for (const [c, z] of [[INK, 0.1 * u], [C[0], 0.055 * u]]) {
      g.strokeStyle = c;
      g.lineWidth = z;
      g.beginPath();
      g.moveTo(X * 1.05, -0.15 * u);
      g.quadraticCurveTo(X * 1.7, by * 0.35 + b * 0.1 * u, bx - 0.1 * u, by - R2 * 0.7);
      g.stroke();
    }
    const P = [0, 1, 2, 3, 4, 5, 6, 7, 8].map((i) => [bx + Math.cos(i * 0.698 + 0.2) * R2, by + Math.sin(i * 0.698 + 0.2) * R2]);
    cutout(g, P, C[0], w);
    g.save();
    pg(g, P);
    g.clip();
    g.strokeStyle = C[1];
    g.lineWidth = 0.07 * u;
    for (const k of [-2, -1, 0, 1, 2]) {
      g.beginPath();
      g.ellipse(bx, by, R2 * 0.95, R2 * (0.22 + 0.18 * Math.abs(k)), a0 + k * 0.5, 0, 7);
      g.stroke();
    }
    g.restore();
  }
  pg(g, edge.map(([x, y]) => [x, y + bow(x)]), "#e9dccf");
  scBox = { ang, ox, oy, X, row: sh * 2, n: L.length, more };
  L.forEach((r, j) => {
    const S_ = strand(r);
    for (let c = 0; c < 2; c++) for (let i = 0; i < SCN; i++) {
      const now_ = j === 0 && c === 0 && SCN - 1 - i >= done2;
      if (now_) continue;
      const x0 = -X + i * sw, y0 = (j * 2 + c) * sh + bow(x0 + sw / 2), k = S_[(i + c * 5) % SCN], m = x0 + sw / 2;
      pg(g, [[x0, y0 - 0.06 * u], [m, y0 + sh * 0.42], [m, y0 + sh * 1.3], [x0, y0 + sh * 0.85]], YARN[k][1]);
      pg(g, [[x0 + sw, y0 - 0.06 * u], [m, y0 + sh * 0.42], [m, y0 + sh * 1.3], [x0 + sw, y0 + sh * 0.85]], YARN[k][0]);
    }
  });
  rim(g, [[-X, 0], [X, 0], [X * 1.02, last2 * 0.5], [X * 0.99, last2], [0, last2 + 0.12 * u], [-X * 0.99, last2], [-X * 1.02, last2 * 0.5]].map(([x, y]) => [x, y + bow(x)]), w);
  if (more && !perched) {
    const y = last2 + 0.02 * u;
    cutout(g, [[-X * 1.15, y], [X * 1.1, y], [X * 1.2, y + 0.2 * u], [X * 1.05, y + 0.36 * u], [-X * 1.1, y + 0.36 * u], [-X * 1.22, y + 0.16 * u]], YARN[strand(L[L.length - 1])[0]][1], w);
  }
  const nd = (x, y, a, l, c) => {
    const cs = Math.cos(a), sn = Math.sin(a), n = [-sn * 0.075 * u, cs * 0.075 * u], e = [x + cs * l, y + sn * l];
    cutout(g, [[x - n[0], y - n[1]], [e[0], e[1]], [x + n[0], y + n[1]]], "#e3b878", w * 0.75);
    cutout(g, [0, 1, 2, 3, 4, 5, 6, 7].map((i) => [x + Math.cos(i * 0.785) * 0.17 * u, y + Math.sin(i * 0.785) * 0.17 * u]), c, w * 0.75);
  };
  nd(-X - 0.85 * u, 0.02 * u, 0.02, X * 2 + 1.15 * u, "#d9684a");
  const px = X + 0.75 * u, py = b ? -0.05 * u : 0.22 * u;
  nd(px, py, Math.PI + (b ? 0.2 : 0.09), 2 * u, "#d9684a");
  mitt(g, -X - 0.25 * u, 0.1 * u, h, 1);
  mitt(g, X + 0.28 * u, b ? -0.08 * u : 0.1 * u, h, 0);
  g.restore();
}
const h_ = () => fh(), onSc = (x, y) => {
  if (!work || kind !== "knit" || !scBox || alarm) return -1;
  const B = scBox, a = -B.ang, dx = x - B.ox, dy = y - B.oy, X = dx * Math.cos(a) - dy * Math.sin(a), Y = dx * Math.sin(a) + dy * Math.cos(a);
  if (Math.abs(X) > B.X || Y < 0 || Y > B.row * B.n + (B.more ? h_() * 0.04 : 0)) return -1;
  if (Y > B.row * B.n) return SC.length;
  return SC.length - 1 - Math.floor(Y / B.row);
};
function prop(g, now, h) {
  if (kind === "knit") {
    knitDraw(g, now, h);
    return;
  }
  if (kind === "fm") {
    fmDraw(g, now, h);
    return;
  }
  const t = now - kindT, u = h * 0.1, E_ = anchor(h, t), ang = kind === "find" ? 0 : side && perched ? E_[2] : 0.075, off = (kind === "read" ? side ? 2.15 : 1.75 : side ? 2.1 : 1.82) * u, [x, y] = kind === "find" ? spotAt(h) : perched ? [E_[0] - Math.sin(ang) * off - (side ? 0 : u * 0.45), E_[1] + Math.cos(ang) * off] : [innerWidth / 2 - u * 0.45, E_[1] + off], f = Math.floor(now / 250);
  g.save();
  g.translate(x, y);
  g.rotate(ang);
  g.lineJoin = g.lineCap = "round";
  g.strokeStyle = INK;
  g.lineWidth = h * 0.011;
  const w = h * 0.0125, low = perched, end = 5 * u;
  if (kind === "read") {
    const c = t / 126 % 41, turn = c > 18 && c < 22 ? c - 18 : c > 38 ? c - 38 : 0, d = f % 8 < 4 ? 0 : u * 0.05, B = low ? end : 1.75 * u, X = 2.8 * u, Z = X * (1 - 0.05 * (B / u + 1.4)), M = (v) => X + (Z - X) * (v + 1.4 * u) / (B + 1.4 * u);
    g.translate(0, d);
    pg(g, [[-X * 0.95, -1.62 * u], [-0.12 * u, -1.3 * u], [0, -1.4 * u], [0.12 * u, -1.3 * u], [X * 0.95, -1.62 * u], [X * 0.95, -1.1 * u], [-X * 0.95, -1.1 * u]], "#fffaf0");
    pg(g, [[-X * 0.95, -1.48 * u], [0, -1.2 * u], [0, -1 * u], [-X * 0.95, -1.1 * u]], "#e9dccf");
    if (turn) cutout(g, turn < 2 ? [[0, -1.2 * u], [1.3 * u, -2.35 * u], [1.7 * u, -1.3 * u]] : [[0, -1.2 * u], [-1.7 * u, -1.3 * u], [-1.3 * u, -2.35 * u]], "#fff", w * 0.8);
    const O = [[-X, -1.4 * u], [0, -1.08 * u], [X, -1.4 * u], [Z, B], [0, B + 0.32 * u], [-Z, B]];
    pg(g, O, "#d9684a");
    pg(g, [[-X, -1.4 * u], [0, -1.08 * u], [0, B + 0.32 * u], [-Z, B]], "#b8482f");
    pg(g, [[-0.14 * u, -1.1 * u], [0.14 * u, -1.1 * u], [0.11 * u, B + 0.3 * u], [-0.11 * u, B + 0.3 * u]], "#963826");
    rim(g, O, w);
    pg(g, [[0.75 * u, -0.52 * u], [2.05 * u, -0.67 * u], [1.98 * u, -0.1 * u], [0.73 * u, 0.04 * u]], "#f6e3b4");
    for (const k of [-1, 1]) mitt(g, k * M(low ? -0.35 * u : 0.45 * u), low ? -0.35 * u : 0.45 * u, h, k > 0);
  } else if (kind === "write") {
    const N = Math.floor(t / 126), n = Math.floor(t / 1300), wild = t % 5040 < 4540, b = jit;
    if (n !== sheet) {
      if (n > 0) bits.push({ t: now, x: x + (n % 2 ? 1 : -1) * 1.4 * u, y: y - 1.6 * u, vx: (n % 2 ? 1 : -1) * h * (0.24 + 0.12 * hs(n)), vy: -h * 0.66, r: (n % 2 ? 1 : -1) * 6, k: n % 3 === 2 ? "ball" : 3 });
      sheet = n;
    }
    const px = wild ? [1.35, 2.05, 1.55, 2.2, 1.3, 1.9][N % 3 * 2 + b] * u : 1.6 * u, py = wild ? (b ? -1.05 : -1.35) * u : -1.7 * u, ro = wild ? b ? 0.55 : 0.22 : 0.3, L = (a, b_) => [px + a * Math.cos(ro) - b_ * Math.sin(ro), py + a * Math.sin(ro) + b_ * Math.cos(ro)], pen2 = (a, z, c) => pg(g, [L(-0.27 * u, a), L(-0.27 * u, z), L(0.27 * u, z), L(0.27 * u, a)], c);
    pen2(0.6 * u, -1.45 * u, "#ffd873");
    pg(g, [L(-0.27 * u, 0.6 * u), L(-0.27 * u, -1.45 * u), L(-0.06 * u, -1.45 * u), L(-0.06 * u, 0.6 * u)], "#e0ac45");
    pen2(-1.45 * u, -1.62 * u, "#b9bfc9");
    pen2(-1.62 * u, -2 * u, "#e58a7a");
    rim(g, [L(-0.27 * u, 0.6 * u), L(-0.27 * u, -2 * u), L(0.27 * u, -2 * u), L(0.27 * u, 0.6 * u)], w);
    if (wild) {
      g.lineWidth = h * 8e-3;
      for (const o of [0, 1]) {
        const a = L((b ? -0.62 : 0.62) * u, -(1 + o * 0.55) * u), c = L((b ? -1.15 : 1.15) * u, -(0.95 + o * 0.5) * u);
        g.beginPath();
        g.moveTo(...a);
        g.lineTo(...c);
        g.stroke();
      }
    }
    const B = low ? end : 1.5 * u, X = 2.45 * u, Z = X * (1 - 0.05 * (B / u + 1.2));
    g.save();
    g.translate(0, wild && b ? 0.06 * u : 0);
    g.rotate(wild ? b ? 0.022 : -0.022 : 0);
    pg(g, [[-X * 0.86, -1.36 * u], [X * 0.8, -1.3 * u], [X * 0.8, -1 * u], [-X * 0.86, -1 * u]], "#fffaf0");
    const O = [[-X, -1.12 * u], [-X + 0.18 * u, -1.24 * u], [X - 0.18 * u, -1.24 * u], [X, -1.12 * u], [Z, B], [-Z, B]];
    pg(g, O, "#d9a05a");
    pg(g, [[-X, -1.12 * u], [-X + 0.18 * u, -1.24 * u], [-X + 0.9 * u, -1.24 * u], [Z * 0.1, B], [-Z, B]], "#c48a48");
    rim(g, O, w);
    pg(g, [[-0.62 * u, -1.5 * u], [0.62 * u, -1.5 * u], [0.62 * u, -0.88 * u], [-0.62 * u, -0.88 * u]], "#b9bfc9");
    pg(g, [[-0.62 * u, -1.12 * u], [0.62 * u, -1 * u], [0.62 * u, -0.88 * u], [-0.62 * u, -0.88 * u]], "#8f97a5");
    rim(g, [[-0.62 * u, -1.5 * u], [0.62 * u, -1.5 * u], [0.62 * u, -0.88 * u], [-0.62 * u, -0.88 * u]], w * 0.7);
    mitt(g, -X * 0.97, low ? -0.35 * u : 0.35 * u, h, 0);
    g.restore();
    {
      const e = Math.floor(N / 7), f_ = N % 7, gap = calmer(now) ? 3 : 1;
      if (wild && f_ < 3 && e % gap === 0 && hs(e * 3 + 1) < 0.8) {
        const m = hs(e * 5 + 2) < 0.4 ? 2 : 1, k0 = hs(e * 7) < 0.5 ? -1 : 1;
        for (let i = 0; i < m; i++) {
          const k = i ? -k0 : k0, a = -0.05 - hs(e * 11 + i) * 0.8, r = (3.55 + [0, 0.3, 0.42][f_]) * u, z = [0.4, 0.58, 0.46][f_] * (i ? 0.75 : 1) * u;
          drop(g, k * Math.cos(a) * r, -2.9 * u + Math.sin(a) * r * 1.08, z, Math.atan2(-k * Math.cos(a), Math.sin(a)), w * 0.8);
        }
      }
    }
  } else if (kind === "find") {
    const c = t / 126 % 22, at = c < 10 ? 0 : c < 11 ? 1 : c < 21 ? 2 : 1, [ex, ey] = eyes(at), r = 1.05 * u, lx = ex - x, ly = ey - y, wob = f % 2 * 0.04 * u;
    const Ro = [0.5, 0.25, -0.35][at] + (side ? E_[2] * 0.55 : 0), cs = Math.cos(Ro), sn = Math.sin(Ro), L = (a, b) => [lx + a * cs - b * sn, ly + wob + a * sn + b * cs], disc = (q2, dx, dy, c2) => {
      g.beginPath();
      g.arc(lx + dx, ly + wob + dy, q2, 0, 7);
      g.fillStyle = c2;
      g.fill();
    };
    cutout(g, [L(-0.17 * u, r), L(0.17 * u, r), L(0.17 * u, r * 2.2), L(-0.17 * u, r * 2.2)], "#d9684a", w);
    disc(r * 1.1, -w * 0.55, w * 0.6, INK);
    disc(r * 1.1, 0, 0, "#ffd873");
    disc(r * 0.93, w * 0.35, -w * 0.4, INK);
    mitt(g, ...L(0, r * 1.85), h, 1);
    atop = (G) => {
      const d = G.canvas.width / innerWidth, z = 2, R_ = r * 0.9, Y = ey + wob;
      G.save();
      G.beginPath();
      G.arc(ex, Y, R_, 0, 7);
      G.clip();
      G.fillStyle = "#fffaf0";
      G.fillRect(ex - R_, Y - R_, R_ * 2, R_ * 2);
      G.drawImage(snap, (ex - R_ / z) * d, (ey - R_ / z) * d, R_ * 2 / z * d, R_ * 2 / z * d, ex - R_, Y - R_, R_ * 2, R_ * 2);
      G.restore();
    };
  }
  g.restore();
}
function eyes(at) {
  const h = fh(), e = q.cfg.eye || {}, [ox, oy] = !perched ? [0, 0] : side ? [(side > 0 ? 0.36 * h : innerWidth - 0.36 * h) - fw() * 0.5, innerHeight * 0.5 - h * 0.55] : [0, h * 0.2], [a, b] = spot([-1, 0, 1][at] * (e.gap || 0.42), q.cfg.head !== "人" ? q.cfg.fur.eyeY ?? -0.05 : -0.15, 0.9);
  return [a + ox, b + oy];
}
function smoke(g, now) {
  atop = null;
  fmBox = null;
  fmK = null;
  scBox = null;
  if (fm && !fm.tuning && work && kind === "fm" && mode === "work" && SC.length && SC[SC.length - 1].now && now > knitN) {
    knitN = now + 3e5 + Math.random() * 3e5;
    knit();
  }
  if (fm || knitOn) refresh();
  if (work && (mode === "prone" || mode === "idle") && !seq.length && !dn && !hug && !alarm && !zz) rest();
  if (work && next !== kind && (now - kindT > 2200 || next === "fm" || kind === "fm")) {
    const was = kind;
    kind = next;
    kindT = now;
    sheet = -1;
    if (was === "fm" || kind === "fm") {
      if (fm && !perched && !side) fmPoof();
    } else poof(now);
    if (mode === "work") q.act(pose(), true);
  }
  const W = innerWidth, H = innerHeight, h = fh(), t = (now - workT) / 1e3, calm = t > 25;
  const x = perched ? side ? side > 0 ? h * 0.03 : W - h * 0.03 : W / 2 : W / 2, y = perched ? side ? H / 2 + h * 0.03 : H - h * 0.085 : H - h * 0.13, tall = !!(perched && side), out = side ? side > 0 ? 0 : Math.PI : -Math.PI / 2;
  if (work && smoky()) while (now >= puffT) {
    if (now - puffT > 600) puffT = now;
    const n = ++puffN, q2 = ((n * 0.618 + hs(n) * 0.25) % 1 - 0.5) * 2, sp = h * (perched ? 0.21 : 0.25), a = out + q2 * (tall ? 1 : 0.95) + (hs(n * 3) - 0.5) * 0.5, m = h * (0.05 + 0.07 * hs(n * 5));
    puffs.push({ n, t: puffT, life: (calm ? 1150 : 820) * (0.85 + 0.35 * hs(n * 7)), x: x + (tall ? 0 : q2 * sp), y: y + (tall ? q2 * sp : -hs(n * 9) * h * 0.02), vx: Math.cos(a) * m + (tall ? 0 : q2 * h * 0.05), vy: Math.sin(a) * m, r: h * (0.062 + 0.045 * hs(n * 11)) * (calm ? 0.85 : 1), a: hs(n * 13) * 6.28 });
    puffT += calm ? 210 : 95;
  }
  if (work && !smoky() && !(kind === "fm" && (perched || lostOn || foldT)) && !q.said && now > bitT) {
    bitT = now + 3200 * (0.7 + hs(++bitN) * 0.7);
    const [X, Y] = kind === "fm" ? [innerWidth / 2 + h * 0.05, innerHeight - h * 0.52] : spotAt(h), S_ = { fm: !fm || fm.tuning ? ["沙", "滋", "沙"] : fm.kind === "radio" ? ["♪", "♫", "♩"] : fm.kind === "sea" ? ["咕", "噜", "～"] : ["嘘", "…", "～"], read: ["哦", "唔", "翻"], write: ["唰", "唰", "嗯"], find: ["？", "咦", "！"], knit: ["～", "嗒", "嗯"] }[kind], d = bitN % 2 ? 1 : -1;
    bits.push({ t: now, x: X + d * h * (side ? 0.12 : 0.24), y: Y - h * 0.16, vx: d * h * 0.14, vy: -h * 0.3, r: d * 5, k: "sfx", s: w_(S_[bitN % 3]) });
  }
  if (work && smoky() && now > bitT) {
    bitT = now + (calm ? 2600 : 560) * (0.7 + hs(++bitN) * 0.7);
    const a = out + (hs(bitN * 3) - 0.5) * 2.3;
    bits.push({ t: now, x, y: y - h * 0.02, vx: Math.cos(a) * h * 0.62, vy: Math.sin(a) * h * 0.62 - h * 0.1, r: (hs(bitN * 7) - 0.5) * 14, k: bitN % 4 === 3 ? "sfx" : bitN * 3 % TOOLS.length, s: w_(SFX[Math.floor(hs(bitN * 11) * SFX.length)]) });
  }
  bits = bits.filter((b) => now - b.t < 950);
  g.save();
  g.lineJoin = "round";
  for (const b of bits) {
    const d = (now - b.t) / 1e3;
    g.save();
    if (b.k === "sfx") {
      g.translate(b.x + b.vx * 0.52, b.y + b.vy * 0.52);
      g.rotate(b.r * 0.03);
      const f = h * (d < 0.13 ? 0.075 : 0.1) * ([...b.s].length > 2 ? 0.72 : 1);
      g.font = `900 ${f}px "Hiragino Sans GB","PingFang SC",sans-serif`;
      g.textAlign = "center";
      g.textBaseline = "middle";
      if (d < 0.8) {
        g.lineWidth = f * 0.3;
        g.strokeStyle = "#fff";
        g.strokeText(b.s, 0, 0);
        g.fillStyle = "#4a2a22";
        g.fillText(b.s, 0, 0);
      }
    } else {
      g.translate(b.x + b.vx * d, b.y + b.vy * d + h * 0.62 * d * d);
      g.rotate(b.r * Math.floor(d * 8) / 8);
      g.strokeStyle = "#4a2a22";
      g.lineWidth = h * 0.01;
      b.k === "ball" ? BALL(g, h * 0.06) : TOOLS[b.k](g, h * 0.06);
    }
    g.restore();
  }
  if (work && smoky()) {
    const i = Math.floor(now / (calm ? 250 : 125)), P = [[0.17, -0.13], [0.24, -0.07], [0.2, -0.17], [0.13, -0.08], [0.25, -0.14], [0.18, -0.05]], at = (k, j) => {
      const [a, b] = P[((j + k * 3) % 6 + 6) % 6], s = k ? 1 : -1;
      return tall ? [x + (side > 0 ? 1 : -1) * h * (-b * 1.05 + 0.02), y + s * h * a * 1.15] : [x + s * h * a, y + h * b * (perched ? 0.92 : 1.1)];
    };
    for (const k of [0, 1]) {
      const [a, b] = at(k, i), [c, d] = at(k, i - 1);
      g.strokeStyle = "#4a2a22";
      g.lineWidth = h * 9e-3;
      g.lineCap = "round";
      if (!calm) {
        const mx = (a + c) / 2, my = (b + d) / 2, ex = c - a, ey = d - b, n = Math.hypot(ex, ey) || 1;
        for (const o of [-0.022, 0.022]) {
          g.beginPath();
          g.moveTo(mx - ey / n * h * o, my + ex / n * h * o);
          g.lineTo(mx - ey / n * h * o + ex * 0.55, my + ex / n * h * o + ey * 0.55);
          g.stroke();
        }
      }
      paw(g, a, b, (k ? 1 : -1) * (0.2 + i % 2 * 0.35), h, k);
    }
  }
  if (fm && kind !== "fm" && !fmSide()) mast(g, now, h);
  if (fmBack()) {
    ga.clearRect(0, 0, innerWidth, innerHeight);
    fmBeside(ga, now, h);
    gaW = gaD = true;
  }
  if (fmSide() && !fmBack()) fmBeside(g, now, h);
  if (work && !smoky()) prop(g, now, h);
  drawPuffs(g, now);
  g.restore();
}
const CY = 2500, UPP = { nod: -0.1, yaw: 0.14, l: 0.3, r: 1.15 };
q.define("举牌", [[14, UPP], [1, { ...UPP, face: "blink" }], [12, { ...UPP, tilt: 0.06, lag: 0.1 }], [1, { ...UPP, tilt: 0.06, face: "blink" }]]);
q.define("晃牌", [1, -1, 1, -1].map((k) => [4, { ...UPP, tilt: k * 0.07, x: k * 0.03, lag: k * 0.16, sq: k * 0.02 }]).concat([[13, UPP], [1, { ...UPP, face: "blink" }]]));
q.define("敲牌", [...[0, 1, 2].flatMap(() => [[1.5, { ...UPP, nod: -0.06, sq: -0.05, tilt: 0.06, lag: 0.1, face: "n" }], [3, { ...UPP, nod: -0.2, sq: 0.05, tilt: -0.03, lag: -0.12, face: "m:啊" }], [1.5, { ...UPP, nod: -0.14, face: "m:啊" }]]), [6, UPP], [1, { ...UPP, face: "blink" }], [5, UPP]]);
q.define("砸牌", [[3, { ...UPP, nod: -0.24, sq: -0.1, tilt: 0.1, face: "n" }], [3, { ...UPP, nod: -0.3, sq: -0.16, tilt: 0.14, lag: 0.2, face: "n" }], [4.5, { ...UPP, nod: 0.16, sq: 0.14, y: 0.12, tilt: -0.05, lag: -0.3, face: "m:虎牙" }], [3, { ...UPP, nod: 0.08, sq: -0.12, face: "x" }], [10.5, { ...UPP, nod: -0.02 }], [1, { ...UPP, face: "blink" }], [5, UPP]]);
let alarm = null, alarmEnd = 0, quake = 0, knockN = 0, knockX = null;
const LV = () => {
  if (alarm.guest || alarm.kind === "批准") return 1;
  const s = (performance.now() - alarm.t) / 1e3;
  return Math.min(3, Math.max(alarm.lv, s > 120 ? 3 : s > 30 ? 2 : 1));
};
function setAlarm(t, lv2 = 1, hushed = false, kind2 = "有事", x = null) {
  if (!t) {
    if (!alarm) return;
    alarm = null;
    alarmEnd = performance.now();
    cv.style.translate = "";
    document.getElementById("b").style.translate = "";
    if (mode === "alarm") {
      q.stop();
      rest();
    }
    return;
  }
  if (zz) setSleep(false);
  alarm = { t: performance.now(), hushed, kind: kind2, text: t, lv: lv2, c: -1, hit: -1, l: 0, c0: performance.now(), live: false, x };
  oxB = null;
  palmB = null;
  signB = null;
  if (!hug && !dn && mode !== "held") mode = "alarm";
}
function beatA() {
  const n = performance.now(), l = LV();
  if (l !== alarm.l) {
    alarm.l = l;
    alarm.c0 = n;
    alarm.c = -1;
  }
  const T2 = n - alarm.c0, c = Math.floor(T2 / CY), live2 = c < (l === 1 ? 4 : l === 2 ? 3 : 2) || c % 8 === 0;
  return { l, c, u: T2 % CY, live: live2 };
}
function alarmTick() {
  const qz = performance.now() - quake;
  if (alarm || qz < 600) {
    const a = qz < 430 ? (1 - qz / 430) * 9 : 0, v = a ? `${(Math.random() - 0.5) * a * 2}px ${(Math.random() - 0.5) * a}px` : "";
    cv.style.translate = v;
    document.getElementById("b").style.translate = v;
  }
  if (!alarm || hug || dn || mode === "held" || mode === "run" || seq.length) return;
  if (alarm.pick) return;
  if (palmTalk()) return;
  if (mode === "act" && busy > 0) return;
  const B = beatA();
  if (mode !== "alarm" || alarm.c !== B.c) {
    mode = "alarm";
    alarm.c = B.c;
    alarm.hit = -1;
    if (B.live && B.c >= 8) pinBob = performance.now();
    q.act(!B.live ? "举牌" : ["", "晃牌", "敲牌", "砸牌"][B.l], !B.live);
  }
  if (!B.live) return;
  if (B.l === 2 && B.u < 1500) {
    const k = Math.floor(B.u / 500);
    if (B.u % 500 >= 125 && alarm.hit !== k) {
      alarm.hit = k;
      hand = k % 2;
      thump(1.3);
    }
  }
  if (B.l === 3 && B.u >= 500 && alarm.hit !== 0) {
    alarm.hit = 0;
    hand = 0;
    thump(3);
    tinkle();
    quake = performance.now();
    post({ crack: 1 });
  }
}
function pops(n) {
  const H = (new Date()).getHours();
  if (mute || H < 8 || q.cfg.look === "默片") return;
  wakeAC();
  for (let i = 0; i < Math.min(n, 9); i++) {
    const t = AC.currentTime + 0.06 + i * 0.062, o = AC.createOscillator(), g = AC.createGain(), f = 360 * Math.pow(1.1, i) * (0.97 + Math.random() * 0.06);
    o.frequency.setValueAtTime(f, t);
    o.frequency.exponentialRampToValueAtTime(f * 2.9, t + 0.045);
    g.gain.setValueAtTime(1e-4, t);
    g.gain.exponentialRampToValueAtTime(0.26, t + 4e-3);
    g.gain.exponentialRampToValueAtTime(4e-4, t + 0.07);
    o.connect(g).connect(OUT);
    o.start(t);
    o.stop(t + 0.08);
    const m = AC.sampleRate * 0.018 | 0, b = AC.createBuffer(1, m, AC.sampleRate), d = b.getChannelData(0);
    for (let k = 0; k < m; k++) d[k] = (Math.random() * 2 - 1) * Math.exp(-k / m * 6);
    const s = AC.createBufferSource(), e = AC.createGain(), hp = AC.createBiquadFilter();
    s.buffer = b;
    hp.type = "highpass";
    hp.frequency.value = 1800;
    e.gain.value = 0.16;
    s.connect(hp).connect(e).connect(OUT);
    s.start(t);
  }
}
function tinkle() {
  const H = (new Date()).getHours();
  if (mute || H < 8 || q.cfg.look === "默片") return;
  for (let i = 0; i < 6; i++) {
    const t = AC.currentTime + 0.03 + i * 0.045 + Math.random() * 0.03, o = AC.createOscillator(), g = AC.createGain();
    o.type = "triangle";
    o.frequency.value = 2600 + Math.random() * 3200;
    g.gain.setValueAtTime(0.045 * (1 - i / 8), t);
    g.gain.exponentialRampToValueAtTime(4e-4, t + 0.14);
    o.connect(g).connect(OUT);
    o.start(t);
    o.stop(t + 0.16);
  }
}
function burst(g, x, y, r, t, ro) {
  const P = [];
  for (let i = 0; i < 20; i++) {
    const a = i * Math.PI / 10 + ro, e = i % 2 ? r * 0.68 : r * (1 + 0.24 * hs(i * 3.3 + ro * 10));
    P.push([x + Math.cos(a) * e * 1.1, y + Math.sin(a) * e]);
  }
  cutout(g, P, "#ffd46a", r * 0.13);
  pg(g, P.filter((_, i) => i > 3 && i < 12).concat([[x, y]]), "#f3b63f");
  g.save();
  g.translate(x, y);
  g.rotate(ro);
  g.font = `900 ${r * 0.92}px "Hiragino Sans GB",sans-serif`;
  g.textAlign = "center";
  g.textBaseline = "middle";
  g.fillStyle = "#4a2a22";
  g.fillText(t, 0, r * 0.03);
  g.restore();
}
const ngon = (n, r, a0 = 0, jit2 = 0) => Array.from({ length: n }, (_, i) => {
  const a = a0 + i / n * Math.PI * 2, k = r * (1 + jit2 * (hs(i * 5.3 + n) - 0.5));
  return [Math.cos(a) * k, Math.sin(a) * k];
});
const SIGN = { "是": ngon(12, 1.06, 0.13, 0.05), "否": ngon(12, 1.06, 0.13, 0.05), "点头": ngon(8, 1.1, Math.PI / 8), "到点": ngon(12, 1.06, 0.13, 0.05), "摔了": [[-0.16, -1.18], [0.16, -1.18], [1.18, -0.16], [1.18, 0.16], [0.16, 1.18], [-0.16, 1.18], [-1.18, 0.16], [-1.18, -0.16]], "有事": [[-0.17, -1.14], [0.17, -1.14], [1.24, 0.66], [1.1, 0.92], [-1.1, 0.92], [-1.24, 0.66]] };
const ICON = { "是": { c: [0, 0], k: 1, a: [ngon(16, 0.56, 0)], d: [ngon(16, 0.33, 0)] }, "否": { c: [0, 0], k: 1, up: 1, a: [[[-0.5, -0.36], [-0.36, -0.5], [0.5, 0.36], [0.36, 0.5]], [[0.36, -0.5], [0.5, -0.36], [-0.36, 0.5], [-0.5, 0.36]]] }, "点头": { c: [-0.03, 0.02], k: 1.14, a: [[[-0.24, 0.62], [-0.42, 0.36], [-0.47, 0.02], [-0.55, -0.22], [-0.48, -0.33], [-0.37, -0.28], [-0.27, -0.03], [-0.29, -0.45], [-0.2, -0.55], [-0.09, -0.51], [-0.055, -0.1], [-0.02, -0.55], [0.07, -0.65], [0.18, -0.59], [0.155, -0.08], [0.25, -0.42], [0.35, -0.49], [0.45, -0.4], [0.37, 0.06], [0.38, 0.2], [0.54, 0.02], [0.67, 0.05], [0.68, 0.18], [0.5, 0.44], [0.28, 0.62]]], b: [[[-0.24, 0.62], [-0.42, 0.36], [-0.47, 0.02], [-0.2, 0.1], [-0.02, 0.36], [0.28, 0.62]], [[-0.47, 0.02], [-0.55, -0.22], [-0.48, -0.33], [-0.4, -0.05]], [[-0.27, -0.03], [-0.29, -0.45], [-0.2, -0.55], [-0.17, -0.05]], [[-0.055, -0.1], [-0.02, -0.55], [0.07, -0.65], [0.05, -0.09]], [[0.155, -0.08], [0.25, -0.42], [0.35, -0.49], [0.27, -0.02]]] }, "到点": { c: [0, 0], k: 1, a: [[[0.048, 0.108], [0.02, 0.115], [-0.275, -0.085], [-0.375, -0.177], [-0.384, -0.254], [-0.315, -0.285], [-0.145, -0.198], [0.121, -2e-3]], [[-0.115, 0.058], [-0.108, 0.027], [0.221, -0.334], [0.376, -0.482], [0.442, -0.49], [0.449, -0.43], [0.267, -0.204], [-0.043, 0.122]], ngon(7, 0.115, 0.3)] }, "摔了": { c: [0, 0], k: 1, a: [[[-0.52, -0.36], [-0.36, -0.52], [0, -0.19], [0.36, -0.53], [0.53, -0.36], [0.19, 0], [0.53, 0.36], [0.36, 0.53], [0, 0.19], [-0.36, 0.52], [-0.53, 0.36], [-0.19, 0]]], b: [[[-0.52, -0.36], [-0.19, 0], [-0.53, 0.36], [-0.36, 0.52], [-0.4, 0.34], [-0.08, 0], [-0.4, -0.34]], [[0, 0.19], [0.36, 0.53], [0.53, 0.36], [0.36, 0.38], [0.06, 0.08]]] }, "有事": { c: [0, 0.2], k: 1.04, a: [[[-0.17, -0.62], [0.02, -0.7], [0.18, -0.6], [0.1, 0.1], [-0.08, 0.12]], [[-0.15, 0.3], [0.02, 0.22], [0.17, 0.32], [0.13, 0.5], [-0.09, 0.52]]], b: [[[-0.17, -0.62], [0.02, -0.7], [-0.01, -0.5], [0, 0.11], [-0.08, 0.12]], [[-0.15, 0.3], [0.02, 0.22], [-0.02, 0.38], [-0.09, 0.52]]] } };
const TONE = [["#fff3df", "#d6533e"], ["#ffcb3c", "#4a2a22"], ["#e4513e", "#fff3df"]], OX = [{ 是: ["#fff3df", "#4f9a52"], 否: ["#fff3df", "#d6533e"] }, { 是: ["#5fa75c", "#fff3df"], 否: ["#e4513e", "#fff3df"] }];
let oxS = 1, stickV = 1, SIGNK = 0.65, STICKK = 0.72, ARCW = [32e-4, 8e-4, 0.8];
function sign(g, now) {
  if (alarm.kind === "批准" && side) {
    const w2 = fw(), h2 = fh(), T2 = side > 0 ? [h2, (innerHeight - w2) / 2, Math.PI / 2] : [innerWidth - h2, (innerHeight + w2) / 2, -Math.PI / 2], up2 = -side * Math.PI / 2;
    g.save();
    g.translate(T2[0], T2[1]);
    g.rotate(T2[2]);
    oxOn = 1;
    const b = signUp(g, now, 0, w2, h2, up2, "否"), a = signUp(g, now, 0, w2, h2, up2, "是", 1);
    oxOn = 0;
    g.restore();
    const M = ([x, y, r2]) => side > 0 ? [T2[0] - y, T2[1] + x, r2] : [T2[0] + y, T2[1] - x, r2];
    oxB = { 是: M(a), 否: M(b) };
    return;
  }
  if (alarm.kind === "批准" && !side) {
    const W = innerWidth, b = signUp(g, now, 0, W, innerHeight, 0, "否"), a = signUp(g, now, 0, W, innerHeight, 0, "是", 1);
    oxB = { 是: a, 否: b };
    return;
  }
  oxB = null;
  const pk = alarm.kind === "点头" && (LV() === 1 || !palmB);
  if (!side) {
    const r2 = signUp(g, now, 0, innerWidth, innerHeight, 0);
    signB = r2;
    if (pk) palmB = r2;
    return;
  }
  const w = fw(), h = fh();
  g.save();
  if (side > 0) {
    g.translate(h, (innerHeight - w) / 2);
    g.rotate(Math.PI / 2);
  } else {
    g.translate(innerWidth - h, (innerHeight + w) / 2);
    g.rotate(-Math.PI / 2);
  }
  const r = signUp(g, now, 0, w, h, -side * Math.PI / 2);
  g.restore();
  {
    const [x, y, z] = r;
    signB = side > 0 ? [h - y, (innerHeight - w) / 2 + x, z] : [innerWidth - h + y, (innerHeight + w) / 2 - x, z];
    if (pk) palmB = signB;
  }
}
function signUp(g, now, side2, W, H, up2, kk, mir) {
  const h = fh(), B = alarm.pick ? { l: 1, c: 0, u: 9e9, live: false } : beatA(), K = kk || (SIGN[alarm.kind] ? alarm.kind : "有事"), R2 = h * 0.18 * SIGNK;
  g.save();
  g.lineJoin = "round";
  const bw = R2 * 2.2, bh = R2 * 2.2;
  let gx = W * 0.5 + (mir ? -1 : 1) * h * (perched ? 0.175 : 0.145), gy = H - h * (perched ? 0.115 : 0.285);
  let y0 = R2 * 1.16 + h * 0.012, x0 = mir ? Math.max(bw / 2 + 3, W * 0.5 - h * 0.322) : Math.min(W - bw / 2 - 3, W * 0.5 + h * 0.345);
  let LN = Math.atan2(x0 - gx, gy - y0), LL = Math.hypot(x0 - gx, gy - y0);
  if (kk && oxOn && oxSV) {
    ({ x0, y0 } = OXSV[oxSV](x0, y0, W, H, h, mir, bw));
    LN = Math.atan2(x0 - gx, gy - y0);
    LL = Math.hypot(x0 - gx, gy - y0);
  }
  if (STICKK !== 1) {
    x0 = gx + (x0 - gx) * STICKK;
    y0 = gy + (y0 - gy) * STICKK;
    LN = Math.atan2(x0 - gx, gy - y0);
    LL = Math.hypot(x0 - gx, gy - y0);
  }
  let cx = x0, cy = y0, sc = 1, ro = LN * 0.7 + (mir ? 0.06 : 0), boom = "", arcs = 0;
  if (B.live && B.l === 1 && B.u < 1333) {
    const k = Math.floor(B.u / 333) % 2 ? -1 : 1;
    ro = LN * 0.7 + k * 0.13;
    gy -= (k + 1) * h * 0.012;
    const a = LN + k * 0.09;
    cx = gx + Math.sin(a) * LL;
    cy = gy - Math.cos(a) * LL;
    arcs = 1;
  }
  if (B.live && B.l === 2 && B.u < 1500) {
    const v = B.u % 500, k = Math.floor(B.u / 500);
    const m_ = mir ? -1 : 1;
    if (v < 125) {
      sc = 0.84;
      ro = 0.22 * m_;
      cx += m_ * h * 0.05;
      cy -= h * 0;
    } else if (v < 375) {
      sc = 1.62;
      ro = [-0.05, 0.04, -0.02][k] * m_;
      cx = mixv(x0, W * 0.5, 0.35) + [0.02, -0.03, 0.03][k] * h * m_;
      cy = 0;
      boom = "哐";
    } else {
      sc = 1.08;
      ro = 0.05 * m_;
    }
  }
  if (B.live && B.l === 3) {
    if (B.u < 500) {
      sc = B.u < 250 ? 0.86 : 0.7;
      ro = B.u < 250 ? 0.25 : 0.42;
      cx += h * 0.06;
      cy += B.u < 250 ? 0 : h * 0.03;
    } else if (B.u < 875) {
      sc = 1.95;
      ro = -0.06;
      cx = W * 0.5;
      cy = H * 0.44;
      boom = "砸";
    } else if (B.u < 1125) {
      sc = 1.25;
      ro = 0.04;
      cx = mixv(x0, W * 0.5, 0.4);
      cy = mixv(y0, H * 0.44, 0.4);
    }
  }
  if (kk) {
    const v = oxLift(kk, now, H, h);
    cy += v[0];
    gy += v[0];
    sc *= v[1];
  }
  sc = Math.min(sc, (W - 22) / bw);
  cx = Math.max(bw * sc / 2 + 3, Math.min(W - bw * sc / 2 - 3, cx));
  cy = Math.max(bh * sc / 2 + 3, cy);
  if (boom) {
    gx += (cx - gx) * 0.3;
    gy += (cy - gy) * 0.16;
  }
  const wedge = (x, y, a, l, w) => {
    const c = Math.cos(a), d = Math.sin(a);
    pg(g, [[x - d * w, y + c * w], [x + c * l * 0.35 - d * w * 0.8, y + d * l * 0.35 + c * w * 0.8], [x + c * l, y + d * l], [x + d * w * 0.6, y - c * w * 0.6]], INK);
  };
  if (boom) for (let n = 0; n < 14; n++) {
    const a = n / 14 * Math.PI * 2 + 0.2, q0 = 1.16 + 0.08 * hs(n), x = cx + Math.cos(a) * bw * sc * 0.55 * q0, y = cy + Math.sin(a) * bh * sc * 0.6 * q0;
    wedge(x, y, a, bw * sc * (0.14 + 0.13 * hs(n * 7)), h * 9e-3);
  }
  if (arcs) for (const d of [-1, 1]) for (const m of [0, 1]) {
    const r0 = R2 * 1.3 + h * 0.042 * m, sp = (0.3 - 0.05 * m) * ARCW[2], A = [], b = [];
    for (let n = 0; n <= 4; n++) {
      const t = n / 4 * 2 - 1, a = LN + (d > 0 ? 0 : Math.PI) + t * sp, z = (ARCW[0] * (1 - t * t) + ARCW[1]) * h;
      A.push([cx + Math.cos(a) * (r0 + z), cy + Math.sin(a) * (r0 + z)]);
      b.unshift([cx + Math.cos(a) * (r0 - z), cy + Math.sin(a) * (r0 - z)]);
    }
    pg(g, [...A, ...b], INK);
  }
  if (boom === "哐") {
    const n = Math.floor(B.u / 500);
    burst(g, Math.max(h * 0.1, Math.min(W - h * 0.1, cx + (n % 2 ? 1 : -1) * bw * sc * 0.5)), cy + bh * sc * (n === 1 ? -0.44 : 0.54), h * 0.085, "哐", up2 + (n % 2 ? 0.16 : -0.16));
  }
  if (boom === "砸") burst(g, Math.max(h * 0.13, cx - bw * sc * 0.46), Math.min(H - h * 0.14, cy + bh * sc * 0.6), h * 0.125, "砰", up2 - 0.14);
  {
    const dx = cx - gx, dy = cy - gy, l = Math.hypot(dx, dy) || 1, ux = dx / l, uy = dy / l, t = h * 0.0135 * Math.min(1.3, Math.sqrt(sc)), b = h * 0.085, at = (d, o) => [gx + ux * d - uy * o, gy + uy * d + ux * o];
    cutout(g, [at(-b, -t * 0.9), at(-b - t * 0.7, 0), at(-b, t * 0.9), at(l * 0.55, t), at(l, t * 0.9), at(l, -t * 0.9), at(l * 0.4, -t * 1.05)], "#dfa65f", h * 0.013);
    {
      const c = l * (mir ? 0.32 : 0.13), e = l * 0.035;
      pg(g, [at(-b - t * 0.7, 0), at(-b, -t * 0.9), at(c + e, -t * 1.05), at(c - e, t * 1), at(-b, t * 0.9)], "#b97f3f");
      pg(g, [at(c, -t * 1.05), at(l, -t * 0.9), at(l, -t * 0.42), at(c, -t * 0.38)], "#b97f3f");
    }
  }
  mitt(g, gx, gy, h, kk !== "是");
  const co = Math.cos(ro), si = Math.sin(ro), X = (P2, q2 = 1) => P2.map(([x, y]) => {
    const a = x * q2 * R2 * 0.94 * sc, b = y * q2 * R2 * 0.94 * sc;
    return [cx + a * co - b * si, cy + a * si + b * co];
  }), C = OX[oxS][K] ? OX[oxS][K] : TONE[K === "到点" ? 0 : B.l - 1], P = SIGN[K], O = X(P);
  pg(g, X(P, 1.012), INK);
  rim(g, O, h * 0.021 * Math.min(1.35, Math.sqrt(sc)), 0.3);
  pg(g, X(P, 0.985), C[0]);
  const N = P.map(([x, y]) => [x * 0.84, y * 0.84]);
  N.forEach((a, n) => {
    const b = N[(n + 1) % N.length], ex = b[0] - a[0], ey = b[1] - a[1], l = Math.hypot(ex, ey);
    if (l < 0.2) return;
    const m = Math.max(1, Math.round(l / 0.205)), u = ex / l, v = ey / l;
    for (let t = 0; t < m; t++) {
      const c0 = l * (t + 0.5) / m, z = 0.062 * (0.92 + 0.2 * hs(n * 9 + t)), t0 = c0 - z, t1 = c0 + z, k = 0.021, o = 6e-3 * (hs(n * 5 + t * 3) - 0.5);
      pg(g, X([[t0, -k * 0.6], [t0 + 0.02, -k], [t1 - 0.02, -k * 0.9], [t1, -k * 0.3], [t1 - 0.012, k], [t0 + 0.012, k * 0.9]].map(([d, e]) => [a[0] + u * d - v * (e + o), a[1] + v * d + u * (e + o)])), C[1]);
    }
  });
  const M = ICON[K], Y = (Q) => {
    const P2 = Q.map(([x, y]) => [(x * M.k + M.c[0]) * 0.9, (y * M.k + M.c[1]) * 0.9]);
    return M.up ? P2.map(([x, y]) => [cx + x * R2 * 0.94 * sc, cy + y * R2 * 0.94 * sc]) : X(P2);
  };
  M.a.forEach((Q) => pg(g, Y(Q), C[1]));
  (M.d || []).forEach((Q) => pg(g, Y(Q), C[0]));
  (M.e || []).forEach((Q) => pg(g, Y(Q), C[1]));
  g.restore();
  return [cx, cy, bw * sc * 0.55];
}
const mixv = (a, b, t) => a + (b - a) * t;
let MKS = [], mkGone = 0;
const MKT = {}, mkR = () => Math.max(7, fh() * 0.046), mkPos = (i) => {
  const h = fh(), r = mkR(), [ex, ey] = eyes(1), d = r * 3 * i, cl = (v, a, b) => Math.min(b, Math.max(a, v)), m = r * 1.4;
  let x, y;
  if (side) {
    x = ex + side * (h * 0.6 + d);
    y = ey;
  } else if (perched) {
    x = ex;
    y = ey - h * 0.6 - d;
  } else {
    x = ex + h * 0.5 + d;
    y = ey - h * 0.34;
  }
  return [cl(x, m, innerWidth - m), cl(y, m, innerHeight - m)];
};
const mkAt = (x, y) => {
  for (let i = 0; i < MKS.length; i++) {
    const [a, b] = mkPos(i);
    if (Math.abs(x - a) < mkR() * 1.3 + 6 && Math.abs(y - b) < mkR() * 1.4 + 6) return MKS[i];
  }
  return 0;
};
function pauseMark(g, a, b, r, w, sc) {
  g.save();
  g.translate(a, b);
  g.scale(sc, sc);
  g.lineJoin = "round";
  const B = [{ c: [-0.64, 0.08], w: 0.66, h: 1.78, ro: -0.055, sh: 0.74, hi: 0.16 }, { c: [0.62, -0.03], w: 0.7, h: 2, ro: 0.022, sh: 0.52, hi: 0.24 }];
  for (const o of B) {
    const bw = o.w * r, bh = o.h * r, c = Math.cos(o.ro), si = Math.sin(o.ro), M = (P) => P.map(([x, y]) => [o.c[0] * r + x * c - y * si, o.c[1] * r + x * si + y * c]), k = bw * 0.28;
    const O = M([[-bw / 2 + k, -bh / 2], [bw / 2 - k * 0.7, -bh / 2], [bw / 2, -bh / 2 + k * 0.7], [bw / 2, bh / 2 - k], [bw / 2 - k, bh / 2], [-bw / 2 + k, bh / 2], [-bw / 2, bh / 2 - k], [-bw / 2, -bh / 2 + k]]);
    g.lineWidth = w * 0.42;
    g.strokeStyle = INK;
    pg(g, O);
    g.stroke();
    rim(g, O, w, 0.3);
    pg(g, O, "#ffcb3c");
    const t = bh / 2 - o.sh * bh;
    pg(g, M([[-bw / 2, t + k * 0.5], [-bw / 2 + bw * 0.4, t], [-bw / 2 + bw * 0.4, bh / 2], [-bw / 2 + k, bh / 2], [-bw / 2, bh / 2 - k]]), "#e3922c");
    pg(g, M([[bw / 2 - bw * 0.34, -bh / 2 + bh * 0.07], [bw / 2 - bw * 0.16, -bh / 2 + bh * 0.07], [bw / 2 - bw * 0.16, -bh / 2 + bh * (0.07 + o.hi)], [bw / 2 - bw * 0.3, -bh / 2 + bh * (0.07 + o.hi * 0.8)]]), "#fff3df");
  }
  g.restore();
}
function mkDraw(g) {
  mkGone = 0;
  if (!MKS.length) return;
  const r = mkR(), w = Math.max(1.8, fh() * 0.016), now = performance.now();
  MKS.forEach((x, i) => {
    const [a, b] = mkPos(i), u = Math.floor((now - (MKT[x] ?? 0)) / 83);
    pauseMark(g, a, b, r, w, [0.45, 1.16, 0.94, 1][Math.min(3, u)] ?? 1);
  });
}
let oxB = null, oxHov = "", oxHovT = 0, oxSV = 2, oxOn = 0;
const OXSV = [null, (x0, y0, W, H, h, mir) => ({ x0: W * 0.5 + (mir ? -1 : 1) * h * 0.25, y0 }), (x0, y0, W, H, h, mir) => mir ? { x0: W * 0.5 - h * 0.27, y0: y0 + h * 0.06 } : { x0: W * 0.5 + h * 0.3, y0: y0 + h * 0.13 }];
const oxL = { 是: 0, 否: 0 };
const oxAt = (x, y) => {
  if (!oxB || !alarm || alarm.kind !== "批准" || alarm.pick) return "";
  for (const k of ["是", "否"]) {
    const b = oxB[k];
    if (b && Math.hypot(x - b[0], y - b[1]) < b[2]) return k;
  }
  return "";
};
function oxLift(k, now, H, h) {
  const P = alarm.pick;
  if (P) {
    const t = Math.min(1, (now - P.t) / 520);
    return k === P.k ? [-h * 0.02, 1.06] : [t * t * (H + h * 0.4), 1 - 0.25 * t];
  }
  const on = now - oxHovT < 450 ? oxHov : "", w = on === k ? 1 : on ? -1 : 0;
  oxL[k] += (w - oxL[k]) * 0.35;
  const v = oxL[k];
  return [v > 0 ? -h * 0.022 * v : -h * 0.03 * v, 1 + 0.07 * Math.max(0, v) - 0.03 * Math.max(0, -v)];
}
function oxTap(k) {
  if (!alarm || alarm.kind !== "批准" || alarm.pick) return;
  alarm.pick = { k, t: performance.now() };
  thump(0.5);
  post({ nod: k, id: alarm.x });
  q.act(k === "是" ? "点头答" : "摇头答");
  busy = 0;
  mode = "alarm";
  setTimeout(() => {
    if (alarm && alarm.pick) {
      setAlarm(null);
      if (k === "是") smile();
    }
  }, 1150);
}
q.define("点头答", [[2, { ...UPP, nod: -0.04 }], [3, { ...UPP, nod: 0.2, sq: 0.05, face: "happy" }], [3, { ...UPP, nod: -0.06, face: "happy" }], [3, { ...UPP, nod: 0.18, sq: 0.04, face: "happy" }], [3, { ...UPP, face: "happy" }]]);
q.define("摇头答", [[2, UPP], [3, { ...UPP, yaw: -0.2, tilt: -0.05, face: "x" }], [3, { ...UPP, yaw: 0.44, tilt: 0.05, face: "x" }], [3, { ...UPP, yaw: -0.14, face: "x" }], [3, { ...UPP, yaw: 0.36, face: "n" }], [2, UPP]]);
q.define("打瞌睡", [[4, { nod: 0.04, yaw: 0.1, face: "blink" }], [2, { nod: 0.14, yaw: 0.1, tilt: 0.05, face: "blink" }], [1, { nod: 0.02, yaw: 0.1, face: "n" }], [3, { nod: 0.04, yaw: 0.1, face: "n" }], [3, { nod: 0.1, yaw: 0.1, tilt: 0.04, face: "blink" }], [200, { nod: 0.18, yaw: 0.1, tilt: 0.08, face: "blink" }]]);
q.define("睡着", [[16, { nod: 0.16, yaw: 0.1, tilt: 0.08, face: "blink" }], [16, { nod: 0.18, yaw: 0.1, tilt: 0.08, y: -0.035, sq: -0.015, face: "blink" }]]);
q.define("坐着睡", [[16, { y: -0.155, ll: 1.45, lr: 1.45, ol: 0.12, or: 0.12, l: 0.12, r: 0.12, nod: 0.2, yaw: 0.1, tilt: 0.1, face: "blink" }], [16, { y: -0.155, ll: 1.45, lr: 1.45, ol: 0.12, or: 0.12, l: 0.15, r: 0.15, nod: 0.24, yaw: 0.1, tilt: 0.1, sq: -0.03, face: "blink" }]]);
q.define("醒", [[3, { nod: 0.1, yaw: 0.1, tilt: 0.06, face: "blink" }], [2, { yaw: 0.1, tilt: -0.05, sq: 0.04, face: "n" }], [1, { yaw: 0.1, face: "blink" }], [2, { yaw: 0.1, face: "n" }], [2, { yaw: 0.1, nod: -0.12, sq: 0.06, l: 0.6, r: 0.6, face: "blink" }], [4, { yaw: 0.14, nod: -0.1, tilt: 0.08 }]]);
let zz = 0, zzT = 0, zzEnd = 0;
const SUNK = 0.36, doze = () => {
  mode = "sleep";
  if (!perched) {
    q.act("坐着睡", true);
    return;
  }
  q.act("睡着", true);
  sink(SUNK, 0);
};
let onN = 0;
function tip() {
  if (zz) setSleep(false);
  seq = [];
  sink(0, 0);
  q.act(perched ? "扒" : "坐", true);
  q.seat(null);
  for (let i = 0; i < 8; i++) q.tick(0.05);
  const e = edged;
  edged = perched;
  paintQ();
  post({ tip: cv.toDataURL().split(",")[1], w: fw(), eye: eyeY(), p: perched ? 1 : 0 });
  edged = e;
  rest();
}
const eyeY = () => {
  const s = side, p = perched;
  side = 0;
  perched = false;
  const y = spot(0, q.cfg.head !== "人" ? q.cfg.fur.eyeY ?? -0.05 : -0.15, 0.9)[1] - (innerHeight - fh()) / 2;
  side = s;
  perched = p;
  return y;
};
function setSleep(b) {
  b = !!b;
  if (b === !!zz || b && (!may("睡觉") || work || dn || mode === "run" || seq.length)) return;
  if (b) {
    zz = 1;
    zzT = performance.now();
    mode = "sleep";
    if (gm && gm.s === "玩") {
      zzT += 2500;
      gbNod();
      return;
    }
    q.act("打瞌睡");
    setTimeout(() => {
      if (!zz || mode !== "sleep") return;
      if (!perched) {
        doze();
        return;
      }
      q.act("睡着", true);
      const n = 14;
      seq = Array.from({ length: n }, (_, i) => [2, SUNK * ((i + 1) / n) ** 1.4, 0]);
      seqEnd = null;
    }, 1500);
  } else {
    zz = 0;
    if (mode !== "sleep") return;
    if (perched) {
      seq = [[2, 0.29, 0], [2, 0.2, 0], [1, 0.1, 0], [1, -0.02, 0], [1, 0, 0]];
      seqEnd = null;
    }
    act("醒");
  }
}
const PF = { nod: -0.19, yaw: 0.14, tilt: -0.05, y: 0.05, l: 0.42, r: 0.42, face: "happy" };
q.define("得意", [[2, { nod: 0.1, yaw: 0.14, sq: -0.12, face: "blink" }], [2, { ...PF, nod: -0.26, sq: 0.1, y: 0.12 }], [6, PF], [2, { ...PF, nod: -0.12, sq: -0.04 }], [5, PF], [2, { ...PF, nod: -0.12, sq: -0.04 }], [7, { ...PF, tilt: 0.05 }], [2, { sq: -0.03 }]]);
const DN = { nod: 0.14, yaw: 0.14, tilt: -0.12, lean: 0.1, sq: -0.07, y: 0.04, l: -0.04, r: -0.04, al: 0.75, ar: 0.75, lag: -0.12, face: "空" };
function blank(v) {
  DN.face = "空" + v;
  q.define("愣住", [[2, { nod: -0.1, yaw: 0.1, sq: 0.1, l: 0.3, r: 0.3, face: "m:啊" }], [1, { nod: -0.06, yaw: 0.1, sq: 0.04, face: "x" }], [1, DN]]);
  q.define("石头", [[60, DN]]);
  q.define("抖掉", [[1, { ...DN, tilt: -0.15 }], [1, { ...DN, tilt: -0.06 }], [1, { ...DN, tilt: -0.15 }], [1, { ...DN, tilt: -0.06 }], [2, { nod: -0.04, yaw: 0.1, sq: 0.1, face: "blink" }], [3, { nod: 0.02, yaw: 0.1 }]]);
}
blank(1);
let fin = null, stoneWas = "", doneQ = null, finN = 0;
const bell = (at, v = 1) => {
  const t = AC.currentTime + at;
  for (const [r, a, d] of [[1, 0.16, 0.9], [2, 0.07, 0.6], [2.76, 0.09, 0.45], [5.4, 0.04, 0.18]]) {
    const o = AC.createOscillator(), g = AC.createGain();
    o.type = "sine";
    o.frequency.value = 1244 * r;
    g.gain.setValueAtTime(1e-4, t);
    g.gain.exponentialRampToValueAtTime(a * v, t + 4e-3);
    g.gain.exponentialRampToValueAtTime(4e-4, t + d);
    o.connect(g).connect(OUT);
    o.start(t);
    o.stop(t + d + 0.02);
  }
};
function done(ok = true, hold = 4600) {
  if (alarm || hug || dn || mode === "held") {
    doneQ = [ok, hold, performance.now()];
    return;
  }
  if (fin || seq.length) return;
  doneQ = null;
  const me = ++finN;
  if (zz) setSleep(false);
  const N = (n) => {
    q.act(n);
    mode = "act";
    busy = len(n);
  };
  const quiet = mute || (new Date()).getHours() < 8 || q.cfg.look === "默片";
  fin = { t: performance.now(), ok, hold };
  if (ok) {
    N("得意");
    if (!quiet) {
      wakeAC();
      bell(0.24, 0.8);
      bell(0.46, 1);
    }
    setTimeout(() => {
      fin = null;
    }, 1700);
    return;
  }
  blank(1 + Math.floor(Math.random() * 3));
  N("愣住");
  stoneWas = q.cfg.look;
  setTimeout(() => {
    if (me !== finN) return;
    window.pet.style("石化");
    q.act("石头", true);
    mode = "act";
    busy = 1e5;
    thump(2.2);
  }, len("愣住") * 1e3);
  setTimeout(() => {
    if (me !== finN) return;
    N("抖掉");
    thump(0.8);
    setTimeout(() => thump(0.6), 160);
  }, hold);
  setTimeout(() => {
    if (me !== finN) return;
    window.pet.style(stoneWas);
    fin = null;
    chirp("呜", 1, 1.7, 0.24, -0.2);
  }, hold + (hold < 4600 ? 330 : 520));
}
const finCut = () => {
  doneQ = null;
  if (!fin || fin.ok) return;
  finN++;
  if (q.cfg.look === "石化") window.pet.style(stoneWas);
  fin = null;
};
function clang(g, h, cx, cy, t, A) {
  for (const [t0, z] of [[0.24, 0.85], [0.46, 1.12]]) {
    const u = (t - t0) / 0.4;
    if (u < 0 || u > 1) continue;
    const e = 1 - (1 - u) ** 3;
    A.forEach((a, i) => {
      const m = i % 3 === 1 ? 1.25 : 1, r0 = h * (0.36 + 0.07 * e * z + 0.05 * u * u), r1 = r0 + h * 0.085 * z * m * (1 - u * u), w = h * 0.017 * z * (1 - u * 0.7), c = Math.cos(a), s = Math.sin(a), P = [[cx + c * r0, cy + s * r0], [cx + c * r1 - s * w, cy + s * r1 + c * w], [cx + c * (r1 + w * 0.7), cy + s * (r1 + w * 0.7)], [cx + c * r1 + s * w, cy + s * r1 - c * w]];
      pth(g, P);
      g.fillStyle = "#ffd05a";
      g.fill();
      pen(g, P, h, "#6b4a2c", 58e-4);
    });
  }
}
function finDraw(g, now) {
  if (!fin) return;
  const t = (now - fin.t) / 1e3, h = fh(), W = innerWidth;
  let cx = W / 2, cy = perched ? h * 0.62 : h * 0.4;
  if (side) {
    cx = side > 0 ? h * 0.3 : W - h * 0.3;
    cy = innerHeight / 2;
  }
  if (fin.ok) {
    clang(g, h, cx, cy, t, side ? side > 0 ? [-1.15, -0.8, -0.45, 0.45, 0.8, 1.15] : [Math.PI - 1.15, Math.PI - 0.8, Math.PI - 0.45, Math.PI + 0.45, Math.PI + 0.8, Math.PI + 1.15] : [-2.72, -2.4, -2.08, -1.06, -0.74, -0.42]);
    return;
  }
  if (q.cfg.look === "石化" && q.cfg.hat !== "没有") {
    const k = Math.min(1, (t - 0.62) / 0.22);
    if (k > 0) {
      g.save();
      g.translate(cx, cy);
      if (side) g.rotate(side * 0.98);
      g.scale(h, h);
      g.translate(-0.045, (perched ? 0.05 : 0.1) + (q.cfg.hat === "没有" ? 0.115 : 0));
      const Z = [[0.045, -0.285], [4e-3, -0.235], [0.05, -0.205], [0.012, -0.15], [0.04, -0.12], [0.022, -0.092]], Y = [[0.05, -0.205], [0.092, -0.182], [0.088, -0.15], [0.12, -0.128]], crk = (P, w) => {
        const m = Math.max(2, Math.ceil(P.length * k)), V2 = P.slice(0, m), n = V2.length;
        g.beginPath();
        V2.forEach(([x2, y2], i) => {
          const e = w * (1 - i / (P.length - 0.6));
          i ? g.lineTo(x2 - e, y2) : g.moveTo(x2 - e, y2);
        });
        for (let i = n - 1; i >= 0; i--) {
          const e = w * (1 - i / (P.length - 0.6));
          g.lineTo(V2[i][0] + e, V2[i][1] + e * 0.6);
        }
        g.closePath();
        g.fill();
      };
      g.fillStyle = "#fff";
      crk(Z, 0.01);
      if (k >= 1) crk(Y, 7e-3);
      g.restore();
    }
  }
  const u = fin.hold < 4600 ? (t - 0.55) / 1.45 : (t - 1.3) / 2.7;
  if (u < 0 || u > 1) return;
  const x = -h * 0.05 + u * (W + h * 0.1), y = cy + h * 0.1 + Math.sin(u * 9) * h * 0.055 - h * 0.05 * u, a = u * 11, L = [[-1, 0], [-0.45, -0.42], [0.25, -0.46], [0.95, -0.05], [1.35, 0.02], [0.95, 0.1], [0.2, 0.44], [-0.5, 0.36]].map(([p, q2]) => {
    const X = p * h * 0.04, Y = q2 * h * 0.04 * (0.55 + 0.45 * Math.cos(u * 17));
    return [x + X * Math.cos(a) - Y * Math.sin(a), y + X * Math.sin(a) + Y * Math.cos(a)];
  });
  pth(g, L);
  g.fillStyle = "#fff";
  g.fill();
  pen(g, L, h, "#000", 85e-4);
}
function zzz(g, now) {
  const t = (now - zzT) / 1e3 - 4;
  if (t < 0) return;
  const h = fh(), x0 = perched ? side ? side > 0 ? h * 0.36 : innerWidth - h * 0.36 : innerWidth * 0.6 : innerWidth * 0.62, y0 = perched ? side ? innerHeight * 0.36 : innerHeight * 0.66 : innerHeight * 0.34;
  g.save();
  g.textAlign = "center";
  g.textBaseline = "middle";
  g.lineJoin = "round";
  for (let i = 0; i < 3; i++) {
    const u = (t / 4.2 + i / 3) % 1, f = h * (0.045 + 0.05 * u), a = u < 0.12 ? u / 0.12 : u > 0.8 ? (1 - u) / 0.2 : 1, k = Math.floor(u * 10) / 10;
    g.globalAlpha = Math.max(0, a);
    g.font = `900 ${f}px "Hiragino Sans GB",sans-serif`;
    g.save();
    g.translate(x0 + k * h * 0.16 + (Math.floor(u * 10) % 2 ? 8e-3 : -8e-3) * h, y0 - k * h * 0.3);
    g.rotate(-0.16);
    g.lineWidth = f * 0.32;
    g.strokeStyle = "#fff";
    g.strokeText("z", 0, 0);
    g.fillStyle = "#4a2a22";
    g.fillText("z", 0, 0);
    g.restore();
  }
  g.restore();
}
const RANK = ["抱拎", "举牌", "干活", "收音机", "睡觉", "日子", "小动作"], WAITS = ["收音机"];
const holder = (skip) => {
  const n = performance.now(), on = { "抱拎": mode === "held" || !!hug || !!dn?.drag, "举牌": !!alarm || n < knockP || n < hush, "干活": !!busyK, "收音机": fmUp(), "睡觉": !!zz, "日子": show(), "小动作": mode === "act" || mode === "slap" || !!knitOn };
  return RANK.find((k) => on[k] && k !== skip) || null;
};
const over = (a, b) => RANK.indexOf(a) < RANK.indexOf(b), may = (who) => {
  if (who === "日子" || who === "小动作") return !holder() && clear();
  const h = holder(who);
  return !h || over(who, h) && !(h === "日子" && WAITS.includes(who));
};
if (window.__step) window.__ox = (n) => {
  oxS = n;
};
if (window.__step) window.__oxsv = (n) => {
  oxSV = n;
};
if (window.__step) window.__stick = (n) => {
  stickV = n;
};
if (window.__step) window.__arcw = (a, b, c) => {
  ARCW = [a, b, c];
};
if (window.__step) window.__signk = (a, b) => {
  SIGNK = a;
  STICKK = b;
};
if (window.__step) window.__peek = () => ({ mk: MKS.map((x, i) => mkPos(i)), h: holder(), mode, work: String(work), busyK, fm: fmUp(), zz: !!zz, day: show(), perched, alarm: alarm ? alarm.kind + (alarm.pick ? ":" + alarm.pick.k : "") + (oxHov && performance.now() - oxHovT < 450 ? " 悬" + oxHov : "") : "", hug: !!hug, oxB, fmX, hang: hangK });
let signB = null;
let knockQ = null, knockP = 0, knockT = "", knockK = "", knockS = 0, pinBob = 0, zzW = false, palmS = "", palmB = null;
const first1 = (t) => {
  const i = t.search(/[。！？!?\n]/);
  return (i < 0 ? t : t.slice(0, i + 1)).trim() || t;
}, palmTalk = () => !!(alarm && alarm.kind === "点头" && q.doing === "说话" && palmS && q.line === palmS), OBK = (k) => k === "批准" || k === "点头";
const pinT = () => {
  if (seq.length || hug || mode === "held") return "";
  if (performance.now() < knockP) return knockT;
  return alarm && !alarm.pick && mode === "alarm" ? OBK(alarm.kind) ? obOne() : alarm.text : "";
};
const obOne = () => {
  if (!alarm || !OBK(alarm.kind)) return "";
  const t = alarm.text.replace(/\s*\n\s*/g, " ").trim(), f = fh() * (q.cfg.look === "Game Boy" ? 0.074 : 0.056), key = t + "|" + f + "|" + innerWidth + "|" + q.cfg.look + "|" + lang;
  if (obOne.k === key) return obOne.v;
  const g = obLay.g || (obLay.g = document.createElement("canvas").getContext("2d"));
  g.font = `700 ${f}px "Hiragino Sans GB","PingFang SC",sans-serif`;
  const w = g.measureText(t).width;
  obOne.k = key;
  obOne.v = q.cfg.look !== "默片" && w <= Math.min(f * (lang === "en" ? 13 : 10.5), innerWidth * 0.62 - f * 1.3) ? t : "";
  return obOne.v;
};
const OBF = 13;
let SCR = null, obOn = false, obK = "", obL = null, obN = 0, obY = 0;
window.pet.scr = (l, t, r, b) => {
  SCR = [l, t, r, b];
  obN = 0;
};
const obHead = (t) => {
  const i = t.indexOf("\n");
  if (i >= 0) return [t.slice(0, i), t.slice(i + 1)];
  const j = t.search(/[：:]/);
  return j > 0 ? [t.slice(0, j), t.slice(j + 1).trim()] : [t, ""];
};
function obWrap(g, s, mx, mono) {
  const L = [];
  let c = "";
  const T2 = mono ? [...s] : s.match(/[a-z0-9'’]+|./giu) || [];
  for (const k0 of T2) for (const k of g.measureText(k0).width > mx ? [...k0] : [k0]) {
    if (c && g.measureText(c + k).width > mx) {
      if (mono) {
        const b = Math.max(c.lastIndexOf(" "), c.lastIndexOf("/"));
        if (b > 0 && b > c.length - 12) {
          L.push(c.slice(0, b + 1));
          c = c.slice(b + 1) + k;
          continue;
        }
      } else if (/^[，。！？、…,.!?]$/.test(k)) {
        c += k;
        continue;
      }
      L.push(c);
      c = mono ? k : k.trimStart();
    } else c += k;
  }
  if (c) L.push(c);
  return L;
}
function obLay() {
  const [hd, bd] = alarm.kind === "点头" ? [alarm.text, ""] : obHead(alarm.text), k = fh(), f = Math.max(OBF, k * 0.056), fb = Math.max(OBF, f * 0.92), mx = Math.max(f * 20, 250), g = obLay.g || (obLay.g = document.createElement("canvas").getContext("2d")), HF = `700 ${f}px "Hiragino Sans GB","PingFang SC",sans-serif`, BF = `500 ${fb}px ui-monospace,Menlo,"Hiragino Sans GB",monospace`;
  g.font = HF;
  const H = obWrap(g, hd, !bd && g.measureText(hd).width <= mx * 1.3 ? 1e9 : mx, 0), wH = Math.max(...H.map((l) => g.measureText(l).width));
  g.font = BF;
  let B = bd ? obWrap(g, bd, mx, 1) : [];
  if (B.length > 6) {
    let t = "";
    for (const ch of [...bd].reverse()) {
      if (g.measureText(ch + t).width > mx) break;
      t = ch + t;
    }
    B = [...B.slice(0, 4), "…", t.trimStart()];
  }
  const wB = B.length ? Math.max(...B.map((l) => g.measureText(l).width)) : 0, lh = f * 1.34, lb = fb * 1.4, pd = f * 0.8, gp = B.length ? f * 0.45 : 0, bw = Math.ceil(Math.max(wH, wB) + pd * 2), bh = Math.ceil(H.length * lh + gp + B.length * lb + pd * 1.25);
  const [e0, e1] = [eyes(0), eyes(2)], cx = (e0[0] + e1[0]) / 2, cy = (e0[1] + e1[1]) / 2, dx = e1[0] - e0[0], dy = e1[1] - e0[1], dl = Math.hypot(dx, dy) || 1, M = [cx - dy / dl * k * 0.11, cy + dx / dl * k * 0.11], ux = dx / dl, uy = dy / dl, keep = [[cx, cy, k * 0.29], [cx + uy * k * 0.26, cy - ux * k * 0.26, k * 0.24]];
  if (!perched) keep.push([cx - uy * k * 0.42, cy + ux * k * 0.42, k * 0.3]);
  if (oxB || palmB) {
    for (const b of oxB ? [oxB.是, oxB.否] : [palmB]) if (b) {
      keep.push([b[0], b[1], b[2] * 1.12]);
      const l = (b[0] - cx) * ux + (b[1] - cy) * uy, F = [cx + ux * l * 0.6 - uy * k * 0.16, cy + uy * l * 0.6 + ux * k * 0.16];
      for (let j = 1; j <= 6; j++) keep.push([b[0] + (F[0] - b[0]) * j / 6, b[1] + (F[1] - b[1]) * j / 6, k * 0.05]);
    }
  }
  const host = (x, y) => !perched ? 0 : side > 0 ? Math.max(0, -x) : side < 0 ? Math.max(0, x + bw - innerWidth) : Math.max(0, y + bh - (innerHeight - k * 0.063));
  const S2 = SCR || [-1e5, -1e5, 1e5, 1e5], m = 6, Rr = k * 0.29 + f * 1.7, cl = (v, a, b) => Math.max(a, Math.min(b, v)), hit = (x, y) => keep.reduce((s, [a, b, r]) => {
    const d = Math.hypot(a - cl(a, x, x + bw), b - cl(b, y, y + bh));
    return s + Math.max(0, r - d);
  }, 0);
  let best = null;
  [0, -0.25, 1, -0.75, -0.5, 0.25, 0.75, 0.5].forEach((u, i) => {
    const a = u * Math.PI, c = Math.cos(a), s_ = Math.sin(a), A = [cx + c * Rr, cy + s_ * Rr];
    let x = c > 0.3 ? A[0] : c < -0.3 ? A[0] - bw : A[0] - bw / 2, y = s_ > 0.3 ? A[1] : s_ < -0.3 ? A[1] - bh : A[1] - bh / 2;
    x = cl(x, S2[0] + m, S2[2] - m - bw);
    y = cl(y, S2[1] + m, S2[3] - m - bh);
    const d = Math.hypot(M[0] - cl(M[0], x, x + bw), M[1] - cl(M[1], y, y + bh)), sc = hit(x, y) * 60 + Math.min(host(x, y), side ? bw : bh) * 6 + d + i * 4 + (d < f * 0.6 ? 400 : 0);
    if (!best || sc < best.sc) best = { sc, x, y, i };
  });
  return { hd, H, B, f, fb, HF, BF, lh, lb, pd, gp, bw, bh, M, ...best };
}
function obPaint(o) {
  const { x, y, bw, bh, M, f } = o, cl = (v, a, b) => Math.max(a, Math.min(b, v)), r = f * 0.36, lw = Math.max(1.6, f * 0.13), E = M[1] > y + bh ? "b" : M[1] < y ? "t" : M[0] < x ? "l" : M[0] > x + bw ? "r" : "", Q = [cl(M[0], x + f * 0.9 + r, x + bw - 14 - r), cl(M[1], y + f * 0.7 + r, y + bh - f * 0.7 - r)];
  if (E === "b" || E === "t") Q[1] = E === "b" ? y + bh : y;
  if (E === "l" || E === "r") Q[0] = E === "l" ? x : x + bw;
  const vx = M[0] - Q[0], vy = M[1] - Q[1], vl = Math.hypot(vx, vy) || 1, tl = Math.min(vl - f * 0.25, f * 1.6), tip2 = [Q[0] + vx / vl * tl, Q[1] + vy / vl * tl], X0 = Math.floor(Math.min(x, E ? tip2[0] : x) - lw - 2), Y0 = Math.floor(Math.min(y, E ? tip2[1] : y) - lw - 2), X1 = Math.ceil(Math.max(x + bw, E ? tip2[0] : 0) + lw + 2), Y1 = Math.ceil(Math.max(y + bh, E ? tip2[1] : 0) + lw + 2), dpr = Math.max(1, devicePixelRatio || 1), c = document.createElement("canvas");
  c.width = (X1 - X0) * dpr;
  c.height = (Y1 - Y0) * dpr;
  const g = c.getContext("2d");
  g.scale(dpr, dpr);
  g.translate(-X0, -Y0);
  const T2 = { t: [[Q[0] - r, y + 1], tip2, [Q[0] + r, y + 1.6]], r: [[x + bw - 1, Q[1] - r], tip2, [x + bw - 0.6, Q[1] + r]], b: [[Q[0] + r, y + bh - 1], tip2, [Q[0] - r, y + bh - 2]], l: [[x + 0.6, Q[1] + r], tip2, [x + 1, Q[1] - r]] }[E] || [];
  const P = [[x + 6, y], ...E === "t" ? T2 : [], [x + bw - 5, y + 3], ...E === "r" ? T2 : [], [x + bw, y + bh - 6], [x + bw - 9, y + bh], ...E === "b" ? T2 : [], [x + 4, y + bh - 2], ...E === "l" ? T2 : []];
  g.lineJoin = "round";
  g.beginPath();
  P.forEach((p, i) => i ? g.lineTo(...p) : g.moveTo(...p));
  g.closePath();
  g.fillStyle = "#fff";
  g.fill();
  g.strokeStyle = "#4a2a22";
  g.lineWidth = lw;
  g.stroke();
  g.fillStyle = "#4a2a22";
  g.textBaseline = "middle";
  g.font = o.HF;
  let ty = y + o.pd * 0.62;
  o.H.forEach((l) => {
    g.fillText(l, x + o.pd, ty + o.lh / 2);
    ty += o.lh;
  });
  if (o.B.length) {
    ty += o.gp;
    g.fillStyle = "#f6eee3";
    const by = ty - o.fb * 0.22;
    g.beginPath();
    g.roundRect ? g.roundRect(x + o.pd * 0.55, by, bw - o.pd * 1.1, o.B.length * o.lb + o.fb * 0.3, f * 0.3) : g.rect(x + o.pd * 0.55, by, bw - o.pd * 1.1, o.B.length * o.lb + o.fb * 0.3);
    g.fill();
    g.font = o.BF;
    o.B.forEach((l) => {
      g.fillStyle = l === "…" ? "#a5877a" : "#4a2a22";
      g.fillText(l, x + o.pd, ty + o.lb / 2);
      ty += o.lb;
    });
  }
  return { x: X0, y: Y0, w: X1 - X0, h: Y1 - Y0, png: c.toDataURL("image/png").split(",")[1] };
}
function obTick() {
  const on = !!(alarm && OBK(alarm.kind) && !obOne() && !alarm.pick && !seq.length && !hug && mode !== "held" && !dn?.drag && !pfL.length);
  if (!on) {
    if (obOn) {
      obOn = false;
      obK = "";
      obL = null;
      post({ obub: 0 });
      window.__ob = null;
    }
    return;
  }
  const n = performance.now(), u = (n - pinBob) / 380, by = u < 1 ? -Math.round(Math.max(OBF, fh() * 0.056) * 0.28 * Math.sin(Math.PI * u)) : 0;
  if (!obOn || n - obN > 120) {
    obN = n;
    const o = obLay(), p = obL, key = alarm.text + "|" + o.bw + "|" + o.bh + "|" + (devicePixelRatio || 1);
    if (!p || p.key !== key || p.i !== o.i || Math.hypot(p.x - o.x, p.y - o.y) > o.f * 0.8 || Math.hypot(p.M[0] - o.M[0], p.M[1] - o.M[1]) > o.f * 0.7) {
      o.key = key;
      obL = o;
      const r = obPaint(o);
      obK = r;
      obOn = true;
      obY = by;
      const m = { obub: { ...r, y: r.y + by } };
      post(m);
      window.__ob = { ...m.obub, lay: o.i };
      return;
    }
  }
  if (by !== obY && obK) {
    obY = by;
    post({ obub: { x: obK.x, y: obK.y + by, w: obK.w, h: obK.h } });
    if (window.__ob) window.__ob.y = obK.y + by;
  }
}
function setWork(b) {
  const k = !b ? "" : KIND[b] ? b : "run";
  b = !!k;
  if (b) next = k;
  if (b === !!work) return;
  if (b && !perched && show() && !may(k === "fm" ? "收音机" : k === "knit" ? "小动作" : "干活")) return;
  if (b && zz) setSleep(false);
  const n = performance.now();
  if (b) {
    work = 1;
    kind = next;
    kindT = n;
    sheet = -1;
    if (kind === "fm") ;
    else if (!smoky()) poof(n);
    workT = puffT = n;
    bitT = n + 200;
    sig = "";
    handSig = "-";
    if (!alarm && !hug && !dn && mode !== "held" && mode !== "run" && !(mode === "act" && q.said)) {
      mode = "work";
      q.act(pose(), true);
    }
  } else {
    const T_ = (n - workT) / 1e3;
    work = 0;
    if (kind === "fm") ;
    else if (!smoky()) poof(n);
    workEnd = n;
    handSig = "-";
    if (mode === "work") {
      q.stop();
      rest();
      if (kind !== "fm" && T_ > 20 && n - lastDone > 24e4) {
        lastDone = n;
        setTimeout(() => !work && (mode === "idle" || mode === "prone") && say(pick(["好了！", "搞定", "呼", "修好啦"])), 700);
      }
    }
  }
}
q.define("被抱", [[5, { len: 1.1, lenl: 1.1, sq: 0.07, nod: 0.02, yaw: 0.22, l: 0.9, r: 0.9, al: 1, ar: 0.55, tilt: 0.05, face: "blink" }], [4, { len: 1.1, lenl: 1.1, sq: 0.11, nod: 0.06, yaw: 0.22, l: 1, r: 1, al: 1.05, ar: 0.6, tilt: 0.02, lag: 0.1, face: "happy" }], [5, { len: 1.1, lenl: 1.1, sq: 0.07, nod: 0.02, yaw: 0.22, l: 0.9, r: 0.9, al: 1, ar: 0.55, tilt: -0.05, face: "blink" }], [4, { len: 1.1, lenl: 1.1, sq: 0.11, nod: 0.06, yaw: 0.22, l: 1, r: 1, al: 1.05, ar: 0.6, tilt: -0.02, lag: -0.1, face: "happy" }]]);
const spot = (x, y, z) => {
  const H = q.group.children[1];
  q.group.updateWorldMatrix(true, true);
  const v = H.localToWorld(new T.Vector3(x, y, z)).project(cam), U = v.x * fw() / 2, V2 = -v.y * fh() / 2, [a, b] = side === 1 ? [-V2, U] : side === -1 ? [V2, -U] : [U, V2], h0 = fh(), [ox, oy] = !perched ? [0, 0] : side ? [(side > 0 ? 0.36 * h0 : innerWidth - 0.36 * h0) - fw() * 0.5, innerHeight * 0.5 - h0 * 0.55] : [0, h0 * 0.2];
  return [a + innerWidth / 2 - ox, b + innerHeight / 2 - oy];
};
const POLY = () => q.cfg.head !== "人" && q.cfg.fur?.poly;
function arms(g, w, h, k) {
  const SK = "#ffe9d8", SD = "#efbba0", SL2 = "#ddc7a0", SS = "#b99c72", INK2 = "#4a2a22", poly = (P, f) => {
    g.beginPath();
    P.forEach((p, i) => i ? g.lineTo(...p) : g.moveTo(...p));
    g.closePath();
    if (f) {
      g.fillStyle = f;
      g.fill();
    }
  };
  for (const s of [-1, 1]) {
    g.save();
    g.translate(w * 0.5 + rk * h * 0.05, h);
    g.scale(s, 1);
    g.lineJoin = "round";
    const u = h, X = 1 - k, ox = (X * 0.3 - 0.062 - (q.acts && hug ? 0.012 * Math.sin(performance.now() / 420) : 0)) * u, oy = X * 0.42 * u;
    g.translate(ox, oy);
    {
      const P = POLY();
      if (P) {
        const [px, py] = !side ? spot(s * P[2][0] * 0.93, P[2][1] - 0.22, 0.1) : s * side < 0 ? [NaN] : [[P[3], [0, P[4][1]]]].flat().flatMap(([x, y]) => [spot(x, y * 0.9, 0.1), spot(-x, y * 0.9, 0.1)]).reduce((a, b) => b[0] * s > a[0] * s ? b : a);
        if (px === px) g.translate((px - w * 0.5 - rk * h * 0.05) * s - 0.25 * u, side ? 0 : py - h + 0.43 * u);
      }
    }
    const A = [[0.66, 0.6], [0.6, -0.2], [0.475, -0.355], [0.385, -0.315], [0.475, -0.13], [0.44, 0.6]].map(([x, y]) => [x * u, y * u]);
    const H = [[0.475, -0.355], [0.44, -0.45], [0.375, -0.505], [0.325, -0.485], [0.318, -0.42], [0.285, -0.4], [0.292, -0.355], [0.385, -0.315]].map(([x, y]) => [x * u, y * u]);
    poly(H);
    g.lineWidth = u * 0.022;
    g.strokeStyle = INK2;
    g.stroke();
    poly(H, SK);
    poly([H[7], H[6], H[5], [0.33 * u, -0.375 * u], [0.41 * u, -0.36 * u]], SD);
    poly(A);
    g.stroke();
    poly(A, SL2);
    poly([A[3], A[4], A[5], [0.5 * u, 0.6 * u], [0.52 * u, -0.14 * u]], SS);
    if (s < 0) {
      poly([[0.352 * u, -0.497 * u], [0.372 * u, -0.505 * u], [0.365 * u, -0.462 * u], [0.345 * u, -0.458 * u]], "#dfe4ec");
      g.lineWidth = u * 8e-3;
      g.stroke();
    }
    g.restore();
  }
}
q.define("被摸", [1, -1, 1, -1, 1].map((k) => [2, { sq: -0.05, nod: 0.1, yaw: 0.18, tilt: k * 0.06, lag: k * 0.18, face: "happy" }]).concat([[3, { yaw: 0.18, nod: -0.16, face: "happy" }], [4, { yaw: 0.18, nod: -0.2 }]]));
q.define("被亲", [[2, { sq: -0.12, yaw: 0.2, nod: -0.1, face: "blink" }], [4, { sq: 0.06, yaw: 0.22, nod: -0.24, lean: 0.08, face: "m:嘟" }], [2, { sq: 0.14, y: 0.12, yaw: 0.2, l: 0.6, r: 0.6, lag: 0.3, face: "happy" }], [2, { sq: -0.1, yaw: 0.2, l: 0.2, r: 0.2, face: "happy" }], [6, { yaw: 0.2, nod: -0.12, tilt: 0.1, face: "happy" }], [3, { yaw: 0.1 }]]);
q.define("亲你", [[3, { yaw: 0.18, nod: -0.22 }], [2, { yaw: 0.2, nod: -0.1, sq: -0.1, face: "blink" }], [5, { yaw: 0.24, nod: -0.3, lean: 0.12, sq: 0.06, l: 0.5, r: 0.5, al: 0.9, ar: 0.5, face: "m:嘟" }], [2, { yaw: 0.22, nod: -0.2, sq: -0.06, face: "happy" }], [8, { yaw: 0.22, nod: -0.16, tilt: 0.12, lag: 0.1, face: "happy" }], [3, { yaw: 0.1 }]]);
q.define("张嘴", [[4, { nod: -0.16, yaw: 0.16, sq: 0.05, l: 0.7, r: 0.7, al: 0.8, ar: 0.6, face: "m:啊" }], [4, { nod: -0.2, yaw: 0.16, sq: 0.09, tilt: 0.05, l: 0.8, r: 0.8, al: 0.9, ar: 0.7, face: "m:啊" }]]);
q.define("嚼", [[2, { nod: 0.1, yaw: 0.16, sq: -0.12, face: "m:嗯" }], ...[1, -1, 1, -1, 1].flatMap((k) => [[2, { nod: 0.04, yaw: 0.16, sq: 0.05, tilt: k * 0.05, face: "happy" }], [2, { nod: 0.09, yaw: 0.16, sq: -0.07, tilt: k * 0.05, face: "m:嗯" }]]), [2, { nod: -0.14, yaw: 0.16, sq: 0.12, face: "blink" }], [4, { nod: -0.1, yaw: 0.16, sq: 0.02, l: 0.5, r: 0.5, face: "happy" }]]);
q.define("不吃", [[2, { yaw: 0.4, nod: 0.04, face: "x" }], [2, { yaw: -0.12, nod: 0.04, face: "x" }], [2, { yaw: 0.4, nod: 0.04, face: "x" }], [2, { yaw: -0.12, nod: 0.04, face: "x" }], [3, { yaw: 0.16, nod: -0.05, face: "n" }]]);
{
  {
    const F = ["X:波浪", "H:啊"], A = (k, o = {}) => ({ spin: -0.055, yaw: 0.3, nod: -0.33 * k, tall: 0.21 * k, arch: 0.34 * k, tl: -0.1 * Math.min(1, k), ts: Math.min(1, k), tilt: 0.03, face: F[0], ...o });
    q.define("懒腰", [[6, { nod: 0.07, tilt: 0.06 }], [2, { nod: 0.1, tilt: 0.07, face: "blink" }], [3, { nod: 0.1, sq: -0.15, spin: -0.02, yaw: 0.08, face: "M:哦" }], [2, A(0.55)], [2, A(1.1)], ...Array.from({ length: 13 }, (_, i) => [2, A(1 + (i % 2 ? 0.035 : -0.035) + i * 0.012, { lag: i % 2 ? 0.035 : -0.035 })]), [1, { sq: -0.16, nod: 0.16, face: F[1] }], [3, { sq: -0.24, nod: 0.12, l: 0.7, r: 0.7, lag: 0.5, face: F[1] }], [2, { sq: 0.1, l: 0.4, r: 0.4, lag: -0.3, face: F[1] }], [10, { sq: -0.05, nod: 0.05, tilt: 0.05, face: "happy" }], [2, { nod: 0.03, face: "blink" }], [7, {}]]);
  }
  {
    const D = (n, o = {}) => [n, { y: -0.11, ll: 1.45, lr: 1.45, ol: 0.12, or: 0.12, l: 0.12, r: 0.12, tc: 1, tly: 0.19, ...o }];
    q.define("盘坐", [[4, {}], [2, { sq: -0.14, face: "blink" }], D(2, { sq: -0.12, face: "blink", lag: -0.2 }), D(40), D(1, { face: "blink" }), D(30, { yaw: 0.18, tilt: 0.04 }), D(1, { yaw: 0.18, tilt: 0.04, face: "blink" }), D(34, { yaw: -0.12 }), D(1, { yaw: -0.12, face: "blink" }), D(36, { nod: 0.05, face: "blink", sq: -0.015 }), D(24), [2, { sq: -0.1 }], [3, {}]]);
  }
  {
    const M = (n, o) => [n, { spin: 0.5, y: -0.155, ll: 1.45, lr: 1.45, ol: 0.12, or: 0.12, nod: -0.2, yaw: 0.1, l: 0.1, r: 0.1, tilt: -0.05, tc: 1, tly: 0.22, ...o }];
    q.define("看月亮", [M(40, {}), M(40, { nod: -0.23, tilt: -0.07, lag: 0.05, sq: -0.012 })]);
  }
  q.define("喷嚏", [[6, {}], [1, { face: "blink" }], [3, { nod: -0.06, face: "x" }], [3, { nod: -0.16, sq: 0.05, l: 0.2, r: 0.2, face: "M:哦" }], [4, { nod: -0.25, sq: 0.09, l: 0.3, r: 0.3, face: "M:啊" }], [9, { nod: -0.33, sq: 0.13, l: 0.4, r: 0.4, face: "X:啊" }], [12, { nod: -0.3, sq: 0.11, l: 0.35, r: 0.35, face: "n" }], [1, { nod: -0.12, face: "blink" }], [8, { nod: 0.02 }], [1, { face: "blink" }], [7, { tilt: 0.1, yaw: 0.16 }], [3, { tilt: 0.04, sq: 0.06, l: 0.2, r: 0.2 }], [1, { nod: -0.18, sq: 0.14, l: 0.5, r: 0.5, face: "X:啊" }], [1, { nod: 0.24, sq: -0.18, l: 0.8, r: 0.8, al: -0.8, ar: -0.8, lag: 0.5, face: "X:啊" }], [4, { nod: 0.36, sq: -0.28, l: 0.8, r: 0.8, al: -0.9, ar: -0.9, lag: 0.6, face: "X:啊" }], [3, { nod: -0.06, y: 0.2, sq: 0.12, l: 0.9, r: 0.9, lag: -0.4, face: "n" }], [2, { sq: -0.14, l: 0.4, r: 0.4, lag: 0.3 }], [5, { yaw: -0.4 }], [5, { yaw: 0.44 }], [1, { yaw: 0.1, face: "blink" }], [6, {}]]);
  q.define("抖毛", [[6, {}], [4, { nod: 0.08, sq: -0.1, l: 0.2, r: 0.2, face: "blink" }], ...Array.from({ length: 16 }, (_, i) => [1, { tilt: (i % 2 ? 1 : -1) * 0.07, yaw: (i % 2 ? 1 : -1) * 0.05, lag: (i % 2 ? -1 : 1) * 0.8, sq: -0.04, l: 0.35, r: 0.35, face: i % 2 ? "糊1" : "糊2" }]), ...[1, -1, 1, -1].map((k) => [1, { x: k * 0.04, tilt: -k * 0.05, sq: -0.03, l: 0.4 + k * 0.25, r: 0.4 - k * 0.25, lag: -k * 0.3, face: "blink" }]), [2, { sq: 0.13, l: 0.6, r: 0.6, lag: 0.4 }], [12, { sq: 0.05, l: 0.3, r: 0.3 }], [1, { face: "blink" }], [5, {}]]);
  q.define("融化", [[8, {}], [4, { nod: 0.1, tilt: 0.1, sq: -0.05, face: "M:哦" }], [5, { nod: 0.06, tilt: 0.05, sq: -0.08, face: "blink" }], [46, {}], [2, { sq: 0.16, l: 0.6, r: 0.6, lag: -0.4, face: "n" }], [2, { sq: -0.12, lag: 0.3, face: "blink" }], [8, {}]]);
}
const ZL = 1, ZE = [0, 0.3, -0.24, 0.16, -0.09, 0.04, 0], ZT = [0, 0.34, -0.28, 0.2, -0.12, 0.06, 0];
let zgD = 0;
function zigTick(now) {
  const Z = q.zig;
  if (!Z) return "";
  const { zz: zz2, zw, zp } = Z.u;
  if (!mga || mga.n !== "喷嚏") {
    if (zgD) {
      zgD = 0;
      Z.dense?.(false);
    }
    if (zz2.value.y || zw.value.w || zp.value.y) {
      zz2.value.y = 0;
      zw.value.w = 0;
      zp.value.y = 0;
    }
    return "";
  }
  const ZH = mga.zh || 1, f = (now - mga.t) / 1e3 * 12, k = Math.floor(f / ZH), pick2 = (L, f0) => f < f0 ? 0 : L[Math.min(L.length - 1, Math.floor((f - f0) / ZH) + 1)];
  if (f > 54 && !mga.zb) {
    q.group.updateMatrixWorld(true);
    const B = new T.Box3().setFromObject(q.group), y0 = q.group.getWorldPosition(new T.Vector3()).y, E = eyes(0), cv0 = new T.Vector3(E[0] / fw() * 2 - 1, 1 - E[1] / fh() * 2, 0.5).unproject(cam).sub(cam.position), ey = cam.position.y + cv0.y * (-cam.position.z / cv0.z);
    let ah = null;
    q.group.traverse((o) => {
      if (o.isMesh && o.name === "ahoge") ah = new T.Box3().setFromObject(o).min.y;
    });
    mga.zb = { y0, top: B.max.y, E: q.cfg.head === "人" ? ah ?? 99 : ey + 0.6 };
  }
  {
    const want2 = f > 48 && f < 60.5;
    if (want2 !== !!zgD) {
      zgD = want2 ? 1 : 0;
      Z.dense?.(want2, 0.052 * V / 4);
    }
  }
  const zb = mga.zb;
  if (!zb) {
    zz2.value.y = 0;
    zw.value.w = 0;
    zp.value.y = 0;
    return "";
  }
  const per = 0.052 * V, st = (k2) => {
    const fq = Math.max(54.5, k2 * ZH), fm2 = Math.min(59, k2 * ZH + ZH / 2), on = fq < 59 && (k2 + 1) * ZH > 54.5, all = fm2 > 57, sg = k2 % 2 ? 1 : -1;
    return [zb.y0 - 0.02 * V + (fm2 - 54.8) / 2.4 * (zb.top - zb.y0 + 0.1 * V), on ? V * (all ? 0.02 : 0.026) * sg : 0, all ? 1 : 0, k2 % 2 ? per * 0.5 : 0];
  }, S0 = st(k), S1 = st(k - 1);
  zz2.value.set(S0[0], S0[1], per, S0[3]);
  zp.value.set(S1[0], ZL ? S1[1] : 0, S1[2], S1[3]);
  zw.value.set(0.085 * V, S0[2], zb.E, pick2(ZE, 57) * (k % 2 ? 1 : -1));
  if (Z.tail) Z.tail.rotation.z += pick2(ZT, 56) * (k % 2 ? 1 : -1);
  return k + "z";
}
const MG = { "热可可": 1, "护杯子": 1, "看月亮": 1, "懒腰": 1, "喷嚏": 1, "抖毛": 1, "融化": 1 };
let mga = null;
const at3 = (o, x, y, z) => {
  o.updateWorldMatrix(true, false);
  const v = o.localToWorld(new T.Vector3(x, y, z)).project(cam);
  return [(v.x + 1) / 2 * fw(), (1 - v.y) / 2 * fh()];
};
function mangaTick(n) {
  const d = !perched && !side && mode === "act" && MG[q.doing] ? q.doing : null;
  if (!d) {
    if (mga) {
      mga = null;
      cv.style.opacity = "";
      return true;
    }
    return false;
  }
  if (!mga || mga.n !== d) {
    mga = { n: d, t: n, z: 0, zh: d === "喷嚏" ? window.__zh || (Math.random() < 0.5 ? 1 : 2) : 1 };
    if (d === "懒腰") setTimeout(() => mga?.n === d && chirp("啊", 2, 1.25, 0.26, 0.35), 1e3);
  }
  return true;
}
function swish(g, cx, cy, r, a, b, w) {
  for (const [k, f] of [[2.1, "#fff6e6"], [1, INK]]) {
    const P = [], n = 7, e = k > 1 ? 0.05 : 0;
    for (let i = 0; i <= n; i++) {
      const u = i / n, t = a - e + (b - a + 2 * e) * u, s = r + w * k * 0.5 * Math.sin(u * Math.PI) + (k > 1 ? w * 0.12 : 0);
      P.push([cx + Math.cos(t) * s, cy + Math.sin(t) * s * 0.94]);
    }
    for (let i = n; i >= 0; i--) {
      const u = i / n, t = a - e + (b - a + 2 * e) * u, s = r - w * k * 0.5 * Math.sin(u * Math.PI) - (k > 1 ? w * 0.12 : 0);
      P.push([cx + Math.cos(t) * s, cy + Math.sin(t) * s * 0.94]);
    }
    pg(g, P, f);
  }
}
function spike(g, x, y, a, r0, r1, w) {
  for (const [k, f] of [[2.3, "#fff6e6"], [1, INK]]) {
    const c = Math.cos(a), s = Math.sin(a), o = k > 1 ? w * 0.5 : 0, p = (r, t) => [x + c * r - s * t, y + s * r + c * t];
    pg(g, [p(r0 - o, 0), p(r0 + (r1 - r0) * 0.35, w * k * 0.5), p(r1 + o, 0), p(r0 + (r1 - r0) * 0.35, -w * k * 0.5)], f);
  }
}
function manga(g, now) {
  if (!mga || !snap.width) return;
  const h = fh(), w = fw(), d = snap.width / w, f = (now - mga.t) / 1e3 * 12, H = q.group.children[1], E = eyes(0), E2 = eyes(2), ex = (E[0] + E2[0]) / 2, ey = (E[1] + E2[1]) / 2, nk = ey + h * (q.cfg.head === "人" ? 0.108 : 0.142), ft = at3(q.group, 0, 0, 0)[1] + h * 8e-3, hd = ey - h * 0.36, cx = at3(q.group, 0, 0, 0)[0], k2 = Math.floor(now / 83) % 2, ease = (u) => u < 0 ? 0 : u > 1 ? 1 : u * u * (3 - 2 * u);
  let warp = false;
  const strip = (y0, y1, Y0, Y1, sx = 1, dx = 0, ov = 0) => {
    if (y1 - y0 > 0.2 && Y1 - Y0 > 0.05) g.drawImage(snap, 0, y0 * d, snap.width, (y1 - y0) * d, cx - cx * sx + dx, Y0, w * sx, Y1 - Y0 + ov);
  };
  if (mga.n === "抖毛" && f > 10 && f < 27) {
    const u = Math.min(1, (f - 10) / 2, (27 - f) / 2);
    for (const s of [-1, 1]) for (let i = 0; i < 3; i++) {
      const r = h * (0.315 + i * 0.052 + (k2 ? 0.012 : 0)), m = s > 0 ? 0 : Math.PI, sp = (0.5 - i * 0.1) * u, o = (k2 ? 0.1 : -0.1) * (i % 2 ? 1 : -1) - s * 0.08;
      swish(g, ex, ey - h * 0.1, r, m - sp + o, m + sp + o, h * (0.021 - i * 4e-3));
    }
  }
  if (mga.n === "喷嚏") {
    if (f >= 59 && f < 66) {
      const u = (f - 59) / 7, my = ft - h * 0.24;
      for (let i = 0; i < 9; i++) {
        const a = -Math.PI * (0.02 + i * 0.12), j = i % 2 * 0.035, c = Math.cos(a), n = Math.sin(a), x = ex + c * h * (0.35 + 0.07 * u + j), y = my + n * h * (0.27 + 0.07 * u + j);
        spike(g, x, y, a, 0, h * (0.115 - 0.09 * u), h * (0.026 - 0.012 * u));
      }
    }
    if (f >= 59 && !mga.z) {
      mga.z = 1;
      chirp("啊", 1, 2.5, 0.5, -0.45);
      thump(0.6);
    }
  }
  if (mga.n === "看月亮") {
    const pet = q.cfg.head !== "人", press = (x, y, rx, ry, r = 0) => {
      for (const [k, a] of [[1, 0.055], [0.86, 0.05]]) pg(g, Array.from({ length: 10 }, (_, i) => {
        const t = (i + 0.5) / 10 * Math.PI * 2, u = Math.cos(t) * rx * k, v = Math.sin(t) * ry * k;
        return [x + u * Math.cos(r) - v * Math.sin(r), y + u * Math.sin(r) + v * Math.cos(r)];
      }), `rgba(58,26,22,${a})`);
    };
    {
      const [x, y] = at3(H, 0, pet ? 0.16 : 0.3, -0.9);
      press(x, y, h * (pet ? 0.138 : 0.165), h * (pet ? 0.098 : 0.13), -0.05);
    }
    {
      const [x, y] = at3(q.group, 0, pet ? 0.17 : 0.2, -0.2);
      press(x, y, h * (pet ? 0.05 : 0.058), h * (pet ? 0.03 : 0.03), 0);
    }
  }
  if (mga.n === "懒腰" && f > 12 && f < 41) {
    warp = true;
    const u = ease((f - 12) / 3), J = (k2 ? 1 : -1) * h * 3e-3, M = [-1, 1].map((s) => at3(H, s * (q.cfg.head === "人" ? 0.66 : 1.02), (q.cfg.head === "人" ? 1.16 : 1.22) * (0.45 + 0.55 * u), -0.3));
    M.forEach(([x, y], i) => mitt(g, x + J, y, h, i));
    g.drawImage(snap, 0, 0, w, h);
    if (f > 15) {
      M.forEach(([x, y], i) => {
        const o = Math.atan2(y - ey, x - ex);
        for (const k of [-0.38, 0.38]) spike(g, x + J, y, o + k, h * 0.064, h * (0.104 + (k2 ? 0.012 : 0)), h * 0.013);
      });
    }
  }
  if (mga.n === "懒腰" && f > 15 && f < 47) {
    for (const [o, s] of [[E, -1], [E2, 1]]) for (const i of [-1, 0, 1]) {
      const a = o[0] + s * h * 0.022 + i * h * 0.017, b = o[1] + h * 0.052;
      pg(g, [[a + h * 6e-3, b - h * 0.012], [a + h * 0.012, b - h * 0.012], [a - h * 2e-3, b + h * 0.012], [a - h * 8e-3, b + h * 0.012]], "#ef5a4a");
    }
    if (f > 16 && f < 42) {
      const u = Math.min(1, (f - 16) / 18), r = h * (75e-4 + 6e-3 * u), x = E2[0] + h * (q.cfg.head === "人" ? 0.05 : 0.044) + (k2 ? h * 15e-4 : 0), y = E2[1] + h * 0.04;
      cutout(g, Array.from({ length: 8 }, (_, i) => {
        const a = (i + 0.5) * Math.PI / 4;
        return [x + Math.cos(a) * r, y + Math.sin(a) * r];
      }), "#d3ebf8", h * 7e-3);
      pg(g, [[x - r * 0.45, y - r * 0.45], [x, y - r * 0.6], [x - r * 0.1, y - r * 0.1], [x - r * 0.5, y]], "#fff");
    }
  }
  if (mga.n === "融化" && f > 17 && f < 63.5) {
    warp = true;
    const m = f < 34 ? ease((f - 17) / 17) : f < 57 ? 1 : 1 - ease((f - 57) / 6.5), dn2 = Math.round(m * (ft - hd + h * 0.03) * d) / d, fl = ft + h * 4e-3;
    if (!mga.c) {
      const G = snap.getContext("2d"), X = Math.round((ex - h * 0.24) * d), W = Math.round(h * 0.48 * d), D = G.getImageData(X, 0, W, Math.round(ey * d)).data;
      let y = 0;
      while (y < ey * d - 1) {
        let hit = 0;
        for (let i2 = 3 + y * W * 4, e = i2 + W * 4; i2 < e; i2 += 8) if (D[i2] > 200 && ++hit > 2) break;
        if (hit > 2) break;
        y++;
      }
      mga.top = y / d;
      let z = Math.round((ey - h * 0.24) * d);
      const at = (z2) => 4 * (z2 * W + Math.round(W / 2));
      while (z < (ey - h * 0.05) * d && D[at(z) + 3] < 250) z += 2;
      if (D[at(z) + 3] < 250 || z > (ey - h * 0.24) * d + 2) z = Math.round((ey - h * 0.07) * d);
      const i = at(z);
      mga.c = [D[i], D[i + 1], D[i + 2]];
    }
    const col = (z) => `rgb(${mga.c.map((v) => Math.max(0, Math.min(255, v * z | 0))).join()})`;
    const rx = h * (0.1 + 0.3 * m), ry = h * (0.012 + 0.07 * m), pud = (kx, ky, oy = 0) => Array.from({ length: 13 }, (_, i) => {
      const a = i / 13 * Math.PI * 2, j = 1 + 0.1 * Math.sin(i * 2.4 + 1) + 0.02 * Math.sin(now / 300 + i);
      return [cx + Math.cos(a) * rx * kx * j, fl - ry * 0.55 + oy + Math.sin(a) * ry * ky * j];
    });
    {
      const P = pud(1, 1);
      g.save();
      g.globalAlpha = Math.min(1, m * 4);
      cutout(g, P, col(0.93), h * 0.014);
      g.restore();
    }
    if (m < 0.995) {
      g.save();
      g.beginPath();
      g.rect(0, 0, w, fl - ry * 0.35);
      g.clip();
      for (let y = 0; y < h - dn2; y += 2) {
        const Y = y + dn2, v = Math.max(0, 1 - (fl - Y) / (h * 0.22));
        strip(y, y + 2, Y, Y + 2, 1 + v * v * 0.55 * m + Math.sin(Y / h * 26 + now / 140) * 0.018 * m, Math.sin(Y / h * 19 + now / 170) * h * 0.01 * m);
      }
      g.restore();
    }
    g.save();
    g.globalAlpha = Math.min(1, m * 4);
    pg(g, pud(0.92, 0.74, ry * 0.16), col(1.03));
    pg(g, [[cx - rx * 0.72, fl - ry * 1], [cx - rx * 0.3, fl - ry * 1.24], [cx - rx * 0.2, fl - ry * 1.1], [cx - rx * 0.6, fl - ry * 0.86]], "rgba(255,255,255,.42)");
    g.restore();
    if (m > 0.72) {
      const a = ease((m - 0.72) / 0.28), by = fl - ry * 0.62, bl = f > 43 && f < 44.2 || f > 47 && f < 48, hh = h * 0.058 * (bl ? 0.12 : 1), tw = Math.sin(now / 90) * (f > 50 && f < 54 ? 0.1 : 0);
      g.save();
      g.globalAlpha = a;
      {
        g.save();
        g.translate(cx, fl - ry * 1.3);
        g.rotate(tw);
        const sh = h * 0.1;
        g.drawImage(snap, 0, mga.top * d - 2, snap.width, sh * d, -ex, -sh + h * 0.022 + (1 - a) * sh, w, sh);
        g.restore();
      }
      for (const [X, Y] of [E, E2]) {
        g.save();
        g.translate(cx + (X - ex) * 1.45, by);
        g.beginPath();
        for (let i = 0; i < 8; i++) {
          const t = i * Math.PI / 4 + 0.39;
          g[i ? "lineTo" : "moveTo"](Math.cos(t) * h * 0.062, Math.sin(t) * hh);
        }
        g.closePath();
        g.clip();
        g.drawImage(snap, (X - h * 0.07) * d, (Y - h * 0.07) * d, h * 0.14 * d, h * 0.14 * d, -h * 0.07, -h * 0.07 * (bl ? 0.12 : 0.86), h * 0.14, h * 0.14 * (bl ? 0.12 : 0.86));
        g.restore();
      }
      if (q0ring()) ringBit(g, cx + rx * 0.6, fl - ry * 0.52 + Math.sin(now / 420) * h * 4e-3, h * 0.055);
      g.restore();
    }
  }
  if (mga.n === "热可可" || mga.n === "护杯子") cocoaDraw(g, h, E, E2);
  cv.style.opacity = warp ? 0 : "";
}
const LIFE = [{ n: "热可可", max: 2, gap: 120, every: 60, p: 0.12, ok: (d) => chilly(d) && here(600) }, { n: "掌机", max: 6, gap: 20, every: 2, p: 1, ok: () => away() >= 150, go: () => gbStart() }];
let sky = null;
const here = (s) => seen > 0 && performance.now() - seen < s * 1e3, chilly = (d) => {
  const h = d.getHours(), m = d.getMonth() + 1;
  return sky && d - sky.at < 108e5 ? sky.t < 12 && h >= 8 && h < 22 : (m > 10 || m < 3) && (h >= 9 && h < 12 || h >= 15 && h < 17);
};
let lifeM = {};
const lifeGet = (d) => {
  const k = [d.getFullYear(), d.getMonth() + 1, d.getDate()].join("-");
  try {
    lifeM = JSON.parse(localStorage.getItem("life")) || lifeM;
  } catch (e) {
  }
  if (lifeM.d !== k) lifeM = { d: k, n: {}, t: {} };
  return lifeM;
}, lifeT = {};
let soonF = null;
const clear = () => {
  const a = soonF ? (performance.now() - soonF.t) / 6e4 : 9;
  return a > 2 || !soonF.w && !(soonF.m - a <= 3);
};
function life(dt) {
  if (!may("日子") || perched || pokeT || dn || fin || mouth || slot || dealt || seq.length || q.said || performance.now() < hush) return false;
  const d = new Date();
  for (const e of LIFE) {
    if ((lifeT[e.n] = (lifeT[e.n] ?? e.every) - dt) > 0) continue;
    lifeT[e.n] = e.every;
    const M = lifeGet(d);
    if ((M.n[e.n] || 0) >= e.max || d - (M.t[e.n] || 0) < e.gap * 6e4 || !e.ok(d) || Math.random() >= e.p) continue;
    M.n[e.n] = (M.n[e.n] || 0) + 1;
    M.t[e.n] = +d;
    try {
      localStorage.setItem("life", JSON.stringify(M));
    } catch (x) {
    }
    lifeBy = e.n;
    e.go ? e.go() : act(e.n);
    return true;
  }
  return false;
}
let lifeBy = "";
function lifeBack(n) {
  if (lifeBy !== n) return;
  lifeBy = "";
  const d = new Date(), M = lifeGet(d), e = LIFE.find((e2) => e2.n === n);
  M.n[n] = Math.max(0, (M.n[n] || 0) - 1);
  M.t[n] = d - (e.gap - 20) * 6e4;
  try {
    localStorage.setItem("life", JSON.stringify(M));
  } catch (x) {
  }
}
let CO = [], coF = 0, coT2 = 0, coJ0 = 0, coJ = false, coJf = null;
let brS = 1;
const live = (R2) => R2.flatMap(([n, o, c]) => {
  if (n <= 6) return [[n, o, c, 0]];
  const m = Math.ceil(n / 7.5), O = [];
  for (let i = 0, a = 0; i < m; i++) {
    const b = Math.round(n * (i + 1) / m);
    brS = -brS;
    O.push([b - a, { ...o, sq: (o.sq || 0) + brS * 0.013, nod: (o.nod || 0) - (c && c.st ? 0 : brS * 0.01) }, c && { ...c, fl: brS }, a]);
    a = b;
  }
  return O;
});
function brew() {
  CO = [];
  let T_ = 0;
  const P_ = (...r) => {
    for (const e of r) {
      CO.push(e);
      T_ += e[0];
    }
  }, S_ = (n, o, c) => P_([n, { y: -0.11, ll: 1.45, lr: 1.45, ol: 0.12, or: 0.12, l: 0.12, r: 0.12, tc: 1, tly: 0.19, yaw: 0.06, nod: 0.07, ...o }, c]);
  coJ = q.cfg.head === "人" && (coJf ?? Math.random() < 0.25);
  coJf = null;
  P_([4, {}], [2, { sq: -0.14, face: "blink" }]);
  S_(2, { sq: -0.12, face: "blink", lag: -0.2 });
  S_(4, {});
  const L = [1, 0.66, 0.34, 0];
  S_(6, { nod: 0.1, sq: 0.03 }, { pop: 1, lv: 1, mm: 1 });
  {
    const c = { lv: 1, mm: 1 };
    S_(3, { nod: 0.09 }, c);
    S_(3, { nod: 0.12, face: "blink" }, { ...c, k: 0.1 });
    S_(14, { nod: 0.15, tilt: 0.04, face: "H:" }, { ...c, k: 0.18, e: [1] });
    S_(3, { nod: 0.1, face: "H:" }, { ...c, k: 0.08, e: [1] });
  }
  for (let r = 0; r < 3; r++) {
    const c = { lv: L[r], mm: r < 2 ? 1 : 0 }, d = { ...c, lv: L[r + 1], mm: r < 1 ? 1 : 0 }, big = r === 2, mu = { ...d, mu: 1 };
    for (let i = 0; i < [3, 1, 0][r]; i++) {
      if (i || r) S_(r ? coJ ? 32 : 6 : 6, { nod: 0.08 }, { ...c, e: [r ? 2 : 2] });
      S_(3, { nod: 0.02, sq: 0.045, face: "m:小" }, c);
      S_(8, { nod: 0.075, sq: -0.035, face: "m:呜" }, { ...c, b: 1 });
      S_(r ? 1 : 2, { nod: 0.1 }, c);
    }
    if (r === 1) coT2 = T_;
    if (!r) {
      for (const [k, n] of [[0.18, 0.09], [0.42, 0.06], [0.72, 0.03]]) S_(2, { nod: n, face: "blink" }, { ...c, k });
      S_(3, { nod: 0, face: "blink" }, { ...c, k: 1, t: 0.5 });
      for (let i = 0; i < 3; i++) {
        S_(3, { nod: -0.07, sq: -0.03, face: "blink" }, { ...c, k: 1, t: 0.56 });
        S_(3, { nod: -0.1, sq: 0.02, face: "blink" }, { ...c, k: 1, t: 0.62 });
      }
      S_(2, { nod: -0.03, face: "blink" }, { ...mu, k: 0.6 });
      S_(2, { nod: 0.02, face: "blink" }, { ...mu, k: 0.25 });
    } else if (!big) {
      S_(1, { nod: 0.06, sq: -0.03, face: "blink" }, { ...c, k: 0.4 });
      S_(1, { nod: -0.04, face: "blink" }, { ...c, k: 1, t: 0.5 });
      for (let i = 0; i < 2; i++) {
        S_(2, { nod: -0.08, sq: -0.035, face: "blink" }, { ...c, k: 1, t: 0.6 });
        S_(2, { nod: -0.1, sq: 0.025, face: "blink" }, { ...c, k: 1, t: 0.65 });
      }
      S_(1, { nod: 0.02, face: "blink" }, { ...mu, k: 0.4 });
    } else {
      S_(4, { nod: 0.17, sq: -0.075 }, c);
      S_(1, { nod: -0.32, sq: 0.1, lag: 0.12, face: "blink" }, { ...c, k: 1, t: 1 });
      for (let i = 0; i < 4; i++) {
        S_(2, { nod: -0.36, sq: -0.03, face: "blink" }, { ...c, k: 1, t: 1.1 });
        S_(2, { nod: -0.34, sq: 0.03, face: "blink" }, { ...c, k: 1, t: 1.05 });
      }
      for (const [k, n] of [[0.75, -0.16], [0.42, -0.04], [0.15, 0.05]]) S_(3, { nod: n, face: k > 0.5 ? "blink" : "n" }, { ...mu, k });
      S_(16, { nod: 0.1 }, mu);
    }
    if (!big) S_(r ? 6 : 11, { nod: -0.09, tilt: 0.06, face: "H:" }, mu);
    if (false) {
      S_(7, { nod: -0.06 }, mu);
      S_(3, { nod: -0.055, face: "blink" }, mu);
      S_(6, { nod: -0.06 }, mu);
    } else if (!big) S_(r ? 5 : 8, { nod: -0.06 }, mu);
    S_(1, { nod: -0.04, sq: -0.05, tilt: -0.03 }, mu);
    S_(1, { nod: -0.08, tilt: -0.06, sq: 0.02, lag: -0.06 }, { ...mu, lk: 0 });
    S_(2, { nod: -0.09, tilt: 0.07, sq: 0.03, lag: 0.08 }, { ...mu, lk: 1 });
    if (!r) coJ0 = T_;
    S_([9, 7, 7][r], { nod: -0.05 }, { ...d, e: big || r ? 0 : [1] });
    if (big) S_(7, { nod: -0.03, tilt: 0.05, face: "H:" }, d);
  }
  S_(6, { nod: 0.08 }, { pop: -1, lv: 0 });
  S_(7, { nod: -0.04, tilt: 0.05, face: "H:" });
  S_(1, { face: "blink" });
  P_([2, { sq: -0.1 }], [3, {}]);
  CO = live(CO);
  q.define("热可可", CO);
}
brew();
let obP = null, popL = [], popW = false, pfL = [];
const gone = () => {
  if (obP && !perched) for (const k of obP[2] > 0.12 ? [-1, 0, 1] : [0]) popL.push({ x: obP[0] + k * fh() * 0.115, y: obP[1] + (k ? 0.012 : -8e-3) * fh(), t: 0, s: k ? 0.066 : obP[2] > 0.12 ? 0.078 : 0.088, n: ++puN });
  obP = null;
}, popDraw = (g, h, L = popL) => {
  for (const p of L) {
    const f = Math.floor(p.t), R2 = p.s * [0.95, 1.18, 0.85, 0.45][Math.min(3, f)] * h, K = 6, B = Array.from({ length: K }, (_, i) => {
      const v = (i + (hs(p.n * 7 + i * 3) - 0.5) * 0.3) / K * Math.PI * 2;
      return [Math.cos(v) * 0.62, Math.sin(v) * 0.46, 0.5 * (0.85 + 0.3 * hs(p.n * 5 + i))];
    }), P = cloud(B).map(([a, b]) => [p.x + a * R2, p.y - f * h * 0.01 + b * R2]);
    g.save();
    g.globalAlpha = f > 2 ? 0.6 : 1;
    pg(g, P, "#dccbb8");
    g.save();
    pg(g, P);
    g.clip();
    g.translate(R2 * 0.18, -R2 * 0.24);
    pg(g, P, "#fffaf0");
    g.restore();
    rim(g, P, h * 0.0125, 0.22);
    g.restore();
  }
};
const show = () => q.doing === "热可可" || !!coG || !!gm && !gm.z_;
let coW = false;
const cupOn = () => {
  const c = coF > 0 && coAt(coF)[0];
  return c && !(c.pop < 0) ? c : null;
}, cocoaTick = (dt) => {
  if (coG && q.doing === "护杯子") {
    if ((coG.t += dt * 12) >= GUL) unguard();
  } else if (q.doing === "热可可") {
    coF += dt * 12;
    if (!cupOn() && coF > 60) lifeBy = "";
  } else if (coF) {
    coG = null;
    const c = cupOn();
    if (c) gone();
    if (c && coF < coT2) lifeBack("热可可");
    lifeBy = "";
    coF = 0;
  }
  for (const p of popL) p.t += dt * 12;
  popL = popL.filter((p) => p.t < 4);
  if (perched) {
    coP = [];
    popL = [];
    obP = null;
  }
  if (q.doing === "热可可" && coF > 0) {
    const f = Math.floor(coF);
    while (coS < f) puffStep(++coS);
    coA = 0;
  } else {
    coS = -1;
    coA += dt * 12;
    while (coA >= 1) {
      coA--;
      puffStep(-1);
    }
  }
};
const coAt = (f) => {
  for (const r of CO) {
    if (f < r[0]) return [r[2], f + (r[3] || 0)];
    f -= r[0];
  }
  return [null, 0];
};
function cup(g, x, y, h, c, sx = 1, sy = 1) {
  const W = h * 0.088, B = h * 0.066, H_ = h * 0.104, t = c.t || 0, o = t > 0.45 ? -(0.36 + (t - 0.5) * 0.36) : 0.4 * (1 - t * 1.9), w = h * 0.0125, N = 6, arc = (cx, cy, r, q2, a, b) => Array.from({ length: N + 1 }, (_, i) => {
    const v = a + (b - a) * i / N;
    return [cx + Math.cos(v) * r, cy + Math.sin(v) * r * q2];
  }), Q = (P) => P.map(([a, b]) => [x + a * sx, y + (b - H_ / 2) * sy]), PI = Math.PI, ao = Math.abs(o), e = 0.26 + t * 0.22;
  const O = Q([...arc(0, 0, W, ao, PI, PI * 2), ...arc(0, H_, B, e, 0, PI)]);
  pg(g, O, "#fbf3e4");
  rim(g, O, w, 0.34);
  g.save();
  pg(g, O);
  g.clip();
  pg(g, Q([[-W * 1.1, -W], [-W * 0.5, -W], [-B * 0.42, H_ * 1.4], [-W * 1.1, H_ * 1.4]]), "#e4d2ba");
  if (t > 0.4) pg(g, Q(arc(0, H_, B, e, 0, PI * 2)), "#d8c3a6");
  g.restore();
  if (o > 0.03) {
    const I = Q(arc(0, 0, W * 0.86, o * 0.84, 0, PI * 2)), dp = (1 - c.lv) * H_ * 0.34;
    pg(g, I, "#d8c3a6");
    g.save();
    pg(g, I);
    g.clip();
    if (c.lv > 0) {
      pg(g, Q(arc(0, dp, W * (0.86 - 0.1 * (1 - c.lv)), o * 0.84, 0, PI * 2)), "#5a3020");
      pg(g, Q([[W * 0.1, dp - W * o * 0.52], [W * 0.52, dp - W * o * 0.36], [W * 0.6, dp - W * o * 0.12], [W * 0.3, dp - W * o * 0.3]]), "#83492f");
    } else {
      pg(g, Q(arc(0, H_ * 0.1, W * 0.74, o * 0.82, 0, PI * 2)), "#c8a985");
      pg(g, Q(arc(0, H_ * 0.135, W * 0.69, o * 0.82, 0, PI * 2)), "#dcc8ab");
      pg(g, Q(arc(0, H_ * 0.22, W * 0.54, o * 0.78, 0, PI * 2)), "#f1e6d3");
    }
    ;
    g.restore();
    if (c.mm && c.lv > 0) {
      const a = -W * 0.2, b = dp - W * 0.06, z = W * 0.27;
      cutout(g, Q([[a - z, b - z * 0.55], [a - z * 0.2, b - z], [a + z, b - z * 0.62], [a + z * 0.95, b + z * 0.35], [a + z * 0.1, b + z * 0.72], [a - z * 0.92, b + z * 0.42]]), "#fff", w * 0.62);
      pg(g, Q([[a - z, b - z * 0.55], [a + z * 0.05, b - z * 0.12], [a + z * 0.1, b + z * 0.72], [a - z * 0.92, b + z * 0.42]]), "#eadfd6");
    }
  }
}
const GU = live([[1, { nod: 0.08, sq: -0.08 }, { h: 0 }], [1, { spin: 0.08, yaw: -0.2, sq: 0.07, x: 0.05, lag: 0.2 }, { h: 1 }], [9, { spin: 0.15, yaw: -0.72, tilt: 0.1, nod: 0.03, x: 0.11 }, { h: 1 }], [1, { spin: 0.15, yaw: -0.72, tilt: 0.1, nod: 0.03, x: 0.11, face: "blink" }, { h: 1 }], [9, { spin: 0.15, yaw: -0.72, tilt: 0.1, nod: 0.03, x: 0.11 }, { h: 1 }], [3, { spin: 0.1, yaw: -0.46, tilt: 0.06, nod: 0.04, x: 0.07 }, { h: 1 }], [3, { spin: 0.05, yaw: -0.2, tilt: 0.03, nod: 0.06, x: 0.03 }, { h: 0.5 }], [2, { yaw: 0.06, nod: 0.07 }, { h: 0 }]].map(([n, o, c]) => [n, { y: -0.11, ll: 1.45, lr: 1.45, ol: 0.12, or: 0.12, tc: 1, tly: 0.19, ...o }, c])), GUL = GU.reduce((t, r) => t + r[0], 0);
q.define("护杯子", GU);
let coG = null;
const guard = () => {
  if (coG) return;
  coG = { t: 0 };
  act("护杯子");
  q.act("护杯子", true);
  busy = 1e5;
}, guAt = () => {
  let f = Math.min(coG.t, GUL - 0.01);
  for (const r of GU) {
    if (f < r[0]) return r[2];
    f -= r[0];
  }
  return GU[0][2];
}, unguard = () => {
  coG = null;
  let f = coF;
  const R2 = [];
  for (const e of CO) {
    if (f >= e[0]) {
      f -= e[0];
      continue;
    }
    R2.push(f > 0 ? [e[0] - f, ...e.slice(1)] : e);
    f = 0;
  }
  q.define("热可可", R2);
  q.act("热可可");
  mode = "act";
  busy = R2.reduce((t, r) => t + r[0], 0) / 12;
  coS = Math.floor(coF);
};
let coP = [], coA = 0, coS = -1, puN = 0;
const puff = (x, y, o = {}) => {
  const n = ++puN, K = 5, B = Array.from({ length: K }, (_, i) => {
    const v = -1.35 + (i + (hs(n * 7 + i * 3) - 0.5) * 0.22) / K * Math.PI * 2;
    return [Math.cos(v) * 0.58, Math.sin(v) * 0.44, 0.56 * (0.84 + 0.34 * hs(n * 5 + i))];
  });
  coP.push({ P: cloud(B), x, y, vx: -28e-4, vy: -0.019, a: 0, s: 0.025, r: 0, w: 0, life: 9, ...o });
};
function puffStep(f) {
  const run2 = f >= 0, [c, l] = run2 ? coAt(f) : [null, 0], b = c && c.b ? l : 0, jn = f - coJ0, jv = run2 && coJ && jn >= 0 && jn < 50;
  if (run2 && coC) {
    const [x, y] = coC;
    if (jv) {
      if (jn === 1 || jn === 7) puff(x, y, { j: jn === 1 ? 0 : 1, life: 99, s: 0.026 });
    } else if (c && c.e && c.e.includes(l)) puff(-0.052, -0.012);
  }
  for (const p of [...coP]) {
    p.a++;
    if (p.j !== void 0 && !p.w) {
      if (!run2) {
        p.w = 1;
        p.life = p.a + 6;
        continue;
      }
      if (b > 2) {
        p.w = 9;
        p.a = 99;
        for (let i = 0; i < 3; i++) puff(p.x + [0.01, -0.022, 4e-3][i], p.y + (i - 1) * 0.055, { vx: -0.012 - 8e-3 * hs(puN * 3), vy: (i - 1) * 7e-3 - 4e-3, s: 0.024, a: 3, w: 5, life: 14, r: i });
        continue;
      }
      const [X, Y] = coJat(p.j), e = 0.2;
      p.x += (X - p.x) * (p.a < 5 ? 0.1 : e);
      p.y += (Y - p.y) * (p.a < 4 ? 0.04 : e);
      p.m = jn < 21 ? 0 : [0.07, 0.15, 0.25, 0.36, 0.49, 0.63, 0.78, 0.92, 1.08, 0.97, 1][Math.min(10, jn - 21)];
      continue;
    }
    if (b > 1 && !p.w) {
      p.a = 99;
      for (let i = 0; i < 3; i++) puff(p.x + [-0.03, 0, -0.026][i], p.y + [-2e-3, -0.018, 0.02][i], { vx: [-0.011, -3e-3, -0.012][i], vy: [-4e-3, -9e-3, 3e-3][i], s: [0.0145, 0.012, 0.011][i], w: 6, life: 4 });
      continue;
    }
    if (p.w === 5) {
      p.vx *= 0.78;
      p.vy = p.vy * 0.9 - 4e-4;
      p.r -= 0.12;
    } else if (!p.w) p.vy *= 0.76;
    p.x += p.vx;
    p.y += p.vy;
  }
  coP = coP.filter((p) => p.a < p.life && (!coO || coO[0] + p.x * fh() > fh() * 0.045));
}
const coJat = (j) => j ? [-0.364, -0.238] : [-0.388, -0.272], JV = [[[0.075, -0.375], [0.088, -0.3], [0.06, -0.2], [-0.02, -0.105], [-0.072, -0.03], [-0.06, 0.04], [-0.028, 0.11], [0, 0.185], [-0.062, 0.12], [-0.128, 0.035], [-0.15, -0.045], [-0.108, -0.125], [-0.02, -0.205], [0.05, -0.285]], [[0.165, -0.15], [0.06, -0.085], [0.012, -0.02], [0.03, 0.05], [0.056, 0.11], [0.04, 0.17], [-0.03, 0.225], [-4e-3, 0.16], [-0.012, 0.11], [-0.056, 0.04], [-0.06, -0.03], [-0.01, -0.095], [0.08, -0.14]]];
const ring = (P, n) => {
  let k = 0;
  P.forEach((p, i2) => {
    if (p[1] < P[k][1]) k = i2;
  });
  P = [...P.slice(k), ...P.slice(0, k)];
  const D = P.map((p, i2) => Math.hypot(P[(i2 + 1) % P.length][0] - p[0], P[(i2 + 1) % P.length][1] - p[1])), A = D.reduce((a, b) => a + b, 0), O = [];
  let i = 0, t = 0;
  for (let m = 0; m < n; m++) {
    const d = A * m / n;
    while (t + D[i] < d) t += D[i++];
    const u = (d - t) / D[i], a = P[i], b = P[(i + 1) % P.length];
    O.push([a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u]);
  }
  return O;
};
function puffDraw(g, h, x, y) {
  for (const p of coP) {
    const a = p.a, J = p.j !== void 0 && !p.w, z = p.w === 6 ? [1.1, 1.1, 0.95, 0.65][Math.max(0, Math.min(3, a - 1))] : p.w === 5 ? Math.max(0.35, 1.2 - a * 0.055) : J ? [0.4, 0.85, 1.32, 1.02, 1.1][Math.min(4, a - 1)] : [0.45, 0.95, 1.25, 1.08, 1.04, 1, 0.86, 0.62][Math.max(0, Math.min(7, a - 1))], R2 = p.s * (z ?? 0.4) * h, left = p.life - a, al = J ? 1 : p.w === 5 ? left <= 2 ? 0.25 : left <= 5 ? 0.5 : left <= 8 ? 0.75 : 1 : left <= 1 ? 0.45 : left <= 2 ? 0.75 : 1, c = Math.cos(p.r), d = Math.sin(p.r);
    let P = p.P.map(([u, v]) => [(u * c - v * d) * R2, (u * d + v * c) * R2]);
    if (p.m) {
      const m = p.m, w = (1 - Math.min(1, m)) * 2.2, o = (a % 8 < 4 ? 4e-3 : -4e-3) * h * (p.j ? -1 : 1), k = 0.54 * h, A = ring(P, 22), B = ring(JV[p.j], 22);
      P = m >= 0.95 && m <= 1.05 ? JV[p.j].map(([u, v]) => [u * k + o * (v * 4), v * k * m]) : A.map(([u, v], i) => {
        const X = u + (B[i][0] * k - u) * m, Y = v + (B[i][1] * k - v) * m;
        return [X * Math.cos(w) - Y * Math.sin(w) * 0.5, X * Math.sin(w) * 0.5 + Y * Math.cos(w) * 0.6 + Y * 0.4];
      });
    }
    g.save();
    g.globalAlpha = al;
    g.translate(x + p.x * h, y + p.y * h);
    {
      const w = Math.min(h * 0.0105, R2 * 0.26);
      g.save();
      pg(g, P, "#dccbb8");
      pg(g, P);
      g.clip();
      g.translate(p.m ? h * 5e-3 : R2 * 0.22, p.m ? -h * 5e-3 : -R2 * 0.3);
      pg(g, P, "#fffaf0");
      g.restore();
      rim(g, P, w, 0.22);
    }
    g.restore();
  }
}
let coC = null, coO = null;
const bk = document.createElement("canvas");
function cocoaDraw(g, h, E, E2) {
  let [c, l] = coAt(coF);
  if (!c) return;
  const hg = coG ? guAt().h : 0;
  if (coG) {
    c = { ...c, k: 0, b: 0, pop: 0, lk: void 0, fl: 0 };
    l = 0;
  }
  const H = q.group.children[1], M = at3(H, 0, q.cfg.head === "猫" ? -0.5 : -0.585, 0.92), ro = Math.atan2(E2[1] - E[1], E2[0] - E[0]), k = c.k || 0, B = at3(q.group, 0, 0.46, 0.35), x = B[0] + (M[0] - B[0]) * k, y = B[1] + (M[1] + h * 0.045 - B[1]) * k - (c.fl || 0) * h * 35e-4, p = c.pop ? (c.pop > 0 ? OPEN_ : FOLD)[Math.min(5, Math.floor(l))] : [1, 1];
  if (k < 0.3) coC = [-0.08, -6e-3], coO = [x, y - h * 0.05];
  if (c.mu) {
    const lk = c.lk !== void 0, F = lk ? (Math.floor(c.lk + l) + 0.5) / 3 : 0, L = (a, b) => {
      const X = a * h, Y = b * h;
      return [M[0] + X * Math.cos(ro) - Y * Math.sin(ro), M[1] + X * Math.sin(ro) + Y * Math.cos(ro)];
    }, P = [[-0.062, 4e-3], [-0.058, -0.018], [-0.038, -0.032], [-0.016, -0.03], [0, -0.02], [0.016, -0.03], [0.038, -0.032], [0.058, -0.018], [0.062, 4e-3], [0.046, 0.014], [0.024, 4e-3], [0, 0.01], [-0.024, 4e-3], [-0.046, 0.014]].map(([a, b]) => L(a, b));
    g.save();
    if (F) {
      g.beginPath();
      [L(-0.074 + 0.148 * F, -0.06), L(0.09, -0.06), L(0.09, 0.05), L(-0.074 + 0.148 * F, 0.05)].forEach((v, i) => g[i ? "lineTo" : "moveTo"](...v));
      g.clip();
    }
    pg(g, P, "#fffdf8");
    g.save();
    pg(g, P);
    g.clip();
    pg(g, [[-0.07, 4e-3], [-0.044, 4e-3], [-0.024, -7e-3], [0, -1e-3], [0.024, -7e-3], [0.044, 4e-3], [0.07, 4e-3], [0.07, 0.03], [-0.07, 0.03]].map(([a, b]) => L(a, b)), "#d9a57c");
    g.restore();
    rim(g, P, h * 0.0105, 0.3);
    g.restore();
    if (lk) {
      const a = -0.054 + 0.108 * F, u = 4e-3, T2 = [[a * 0.4 - 0.017, 0.022], [a - 0.018, -2e-3], [a - 0.013, -0.019 - u], [a + 1e-3, -0.026 - u], [a + 0.015, -0.018 - u], [a + 0.019, 0], [a * 0.4 + 0.017, 0.022]].map(([a2, b]) => L(a2, b));
      cutout(g, T2, "#ef8a76", h * 95e-4);
      pg(g, [T2[0], T2[1], T2[2], L(a - 4e-3, -0.01), L(a * 0.4 - 4e-3, 0.022)], "#d86f5e");
    }
  }
  obP = [x, y, 0.09];
  cup(g, x, y, h, c, p[0] || 1e-3, p[1] || 1e-3);
  if (p[0]) for (const s of [-1, 1]) mitt(g, x + s * h * (0.1 - 0.04 * hg) * p[0], y + h * (4e-3 - 0.018 * k + (s > 0 ? 0.016 : -6e-3) * hg), h * (0.86 + 0.06 * hg), s > 0);
}
let gm = null, gbW = false, gl = null, mvT = performance.now(), idF = null;
const away = () => {
  const n = performance.now(), m = (n - mvT) / 1e3;
  return idF && n - idF.t < 5e3 ? Math.min(m, idF.s + (n - idF.t) / 1e3) : m;
};
let gbOO = 0;
const GBA = {}, tailK = () => {
  const b = q.cfg.beast?.tail;
  return /狐狸尾|松鼠尾/.test(b) ? "大" : /猫尾|狗尾/.test(b) ? "细" : b === "兔尾" ? "坨" : "";
};
function gbMake() {
  const K = tailK(), CV = { "大": { tl: -0.17, tly: -0.02, tlk: 1.15, tz: 0.17 }, "细": { ts: 1, tl: -0.575, tly: 0.27, tz: 0.13, tlk: 0.94 }, "坨": { tlk: 1.4, x: 0.07, tilt: -0.05 } }[K] || {}, cv2 = K ? 1 : 0, mixT = (u) => Object.fromEntries(Object.entries(CV).map(([k, v]) => [k, k === "tlk" ? 1 + (v - 1) * u : v * u])), TN = K === "大" || K === "细" ? 0.11 : 0, V2 = (o) => ({ ...CV, ...o, ...o.tilt !== void 0 && CV.tilt ? { tilt: o.tilt + CV.tilt } : {}, ...TN ? ((y) => ({ spin: y * TN, yaw: y * (1 - TN * Math.PI * 2), ...K === "细" ? { try: 0.62 + y * TN * Math.PI * 0.8 } : {} }))(o.yaw ?? 0.04) : {} }), SX = { "大": [0.05, 0.11], "细": [0.05, 0.1], "坨": [0.06, 0.125] }[K] || [0.03, 0.045], FX = SX.at(-1), SC2 = (x) => K === "大" ? 1 - 1.3 * x : 1, HV2 = { k: 1, cv: cv2, sx: FX, sc: SC2(FX) }, H0 = { k: 1, cv: cv2 };
  const SW = K === "大" ? [[1, { tl: 0.3, tlk: 1.05 }], [1, V2({ tl: -0.27, tly: -0.09, tlk: 1.18 })], [1, V2({ tl: -0.07, tly: 0.02, tlk: 1.11 })], [1, V2({ tl: -0.2, tly: -0.04, tlk: 1.16 })], [4, V2({})]] : K === "细" ? [[1, { tl: 0.25 }], [1, V2({ tl: -0.7 })], ...[0, 1, 0, 1, 0, 1].map((i) => [1, V2({ tl: -0.575 + (i ? 0.03 : -0.03) })])] : K === "坨" ? [[1, { x: -0.03 }], ...[1, 0, 1, 0, 1].flatMap((i) => [[i ? 2 : 1, { tlk: i ? 1.55 : 1.25, x: i ? 0.12 : 0.03, tilt: i ? -0.1 : -0.02 }]])] : [[7, {}]];
  const D = (n, o, c) => [n, { y: -0.155, ll: 1.45, lr: 1.45, ol: 0.1, or: 0.1, l: 0.12, r: 0.12, yaw: 0.04, ...o }, c], F = { k: 0, L: 1 }, H = { k: 1 }, LR = [D(6, V2({ yaw: -0.44, nod: -0.02 }), HV2), D(1, V2({ yaw: 0, face: "blink" }), HV2), D(6, V2({ yaw: 0.8, nod: -0.02 }), HV2)], OUT2 = [D(1, { nod: 0.1, sq: -0.04 }, { k: 0.75, sx: FX * 0.4 }), D(1, { nod: 0.12 }, { k: 0.4 }), D(3, { nod: 0.22, sq: 0.03, face: "低" }, { k: 0 })], PUSH = SX.flatMap((x, i) => {
    const a = { ...H0, sx: SX[i - 1] || 0, sc: SC2(SX[i - 1] || 0) }, b = { ...H0, sx: x, sc: SC2(x) }, n = i ? 4 : 7;
    return [D(n, V2({ yaw: -0.52, nod: 0.13 }), a), D(1, V2({ yaw: -0.4, nod: 0.12, sq: -0.07, x: -0.03 + (CV.x || 0) }), a), D(1, V2({ yaw: -0.22, nod: 0.05, sq: 0.05, x: 0.1 + (CV.x || 0), tilt: -0.1 }), b), D(1, V2({ yaw: 0, nod: 0.02, x: 0.04 + (CV.x || 0), tilt: -0.03 }), b), D(i === SX.length - 1 ? 7 : 6, V2({ yaw: 0.26, nod: 0 }), b)];
  }), AFTER = [...SW.map(([n, o], i) => D(n, { nod: -0.07, sq: 0.03, ...o }, i ? H0 : H)), ...PUSH, ...K ? [] : [D(5, { nod: 0.12, sq: -0.05, yaw: 0.1, face: "blink" }, HV2)]];
  GBA["掏掌机"] = [[3, {}], [6, { yaw: -0.36 }], [6, { yaw: 0.76 }], [2, { sq: -0.14, face: "blink" }], D(2, { sq: -0.12, face: "blink", lag: -0.2 }), D(4, { nod: 0.04 }), ...OUT2];
  GBA["玩掌机"] = [D(38, { nod: 0.28, face: "低" }, F), D(1, { nod: 0.28, face: "blink" }, F), D(24, { nod: 0.29, face: "低" }, F), D(2, { nod: 0.27, tilt: 0.06, x: 0.02, face: "低" }, F), D(5, { nod: 0.27, tilt: 0.13, x: 0.05, face: "低" }, F), D(2, { nod: 0.28, tilt: 0.04, face: "低" }, F), D(30, { nod: 0.29, face: "低" }, F), D(1, { nod: 0.29, face: "blink" }, F), D(16, { nod: 0.29, face: "低" }, F), D(2, { nod: 0.27, sq: -0.07, face: "低" }, F), D(2, { nod: 0.08, sq: 0.09, face: "H:" }, { k: 0, L: 1, dy: -0.034 }), D(6, { nod: 0.13, sq: 0.02, face: "H:" }, { k: 0, L: 1, dy: -0.022 }), D(22, { nod: 0.28, face: "低" }, F)];
  GBA["困掌机"] = [D(8, { nod: 0.27, face: "低" }, F), D(7, { nod: 0.3, face: "blink" }, F), D(5, { nod: 0.36, tilt: 0.05, face: "blink" }, { k: 0, L: 1, dy: 0.01, r: 0.03 }), D(1, { nod: 0.18, sq: 0.03, face: "n" }, F), D(5, { nod: 0.24, face: "低" }, F), D(8, { nod: 0.31, tilt: 0.04, face: "blink" }, { k: 0, L: 1, dy: 8e-3, r: 0.03 }), D(6, { nod: 0.39, tilt: 0.08, face: "blink" }, { k: 0, L: 1, dy: 0.018, r: 0.06 }), D(2, { nod: 0.4, tilt: 0.09, sq: -0.03, face: "blink" }, { k: 0, dy: 0.026, r: 0.09, o: 1 })];
  GBA["抱着睡"] = [D(16, { nod: 0.38, tilt: 0.1, face: "blink" }, { k: 0, dy: 0.024, r: 0.085, o: 1 }), D(16, { nod: 0.41, tilt: 0.1, sq: -0.02, face: "blink" }, { k: 0, dy: 0.026, r: 0.085, o: 1 })];
  GBA["藏掌机"] = [D(1, { nod: 0.16, sq: -0.08 }, { k: 0 }), D(1, { nod: -0.12, sq: 0.12, lag: 0.2 }, { k: 0.6 }), D(1, { nod: -0.07, sq: -0.05, lag: -0.15 }, H), ...AFTER];
  GBA["惊"] = [D(2, { y: 0.12, sq: 0.17, nod: -0.1, lag: 0.2, face: "x" }, { k: 0.15, z: 1 }), D(2, { y: 0.2, sq: 0.08, nod: -0.08, lag: 0.2, face: "x" }, { k: 0.5, z: 1 }), D(2, { sq: -0.17, lag: -0.2, face: "blink" }, { k: 0.8 }), ...AFTER];
  const JT = (o) => K === "大" ? [0.05, -0.01, 0.04, 0].map((d) => D(1, V2({ ...o, tl: CV.tl + d, tlk: CV.tlk + Math.abs(d) * 0.3 }), HV2)) : K === "坨" ? [D(1, V2({ ...o, x: 0.03 }), HV2), D(2, V2({ ...o, x: 0.13, tlk: 1.55 }), HV2)] : [D(4, V2(o), HV2)];
  const SKY = { nod: -0.34, yaw: 0.46, tilt: 0.07 }, SK2 = { nod: -0.3, yaw: -0.16, tilt: -0.05 };
  if (K === "大") {
    GBA["看天"] = [D(14, V2(SKY), HV2), ...JT(SKY), D(16, V2(SKY), HV2), D(1, V2({ ...SKY, face: "blink" }), HV2), D(13, V2(SKY), HV2), D(1, V2({ ...SKY, sq: -0.025 }), HV2), D(4, V2({ ...SKY, sq: 0.02, face: "m:大嘟" }), HV2), D(10, V2(SKY), HV2)];
    GBA["看天续"] = [D(24, V2(SKY), HV2), ...JT(SKY), D(20, V2(SKY), HV2), D(1, V2({ ...SKY, face: "blink" }), HV2)];
  } else if (K === "细") {
    const ST = { ...HV2, st: 1 }, G_ = (n, x, y, o) => D(n, V2({ nod: -0.36, yaw: 0.46, tilt: 0.05, tp: 0.16, tl: -0.655, face: "瞟" + x + "," + y, ...o }), ST), UP = [0.05, 0.07];
    GBA["看天"] = [G_(1, ...UP, { nod: -0.42, sq: 0.05 }), G_(10, ...UP), G_(3, 0.03, 0.05), G_(3, 0, 0.03), G_(3, -0.03, 5e-3), G_(7, -0.055, -0.015), G_(1, 0.06, 0.085, { sq: 0.05 }), G_(12, ...UP), G_(2, 0.02, 0.04), G_(1, -0.02, 0.01), G_(3, -0.05, -0.01), G_(1, 0.06, 0.085, { sq: 0.05 }), G_(7, ...UP)];
    const DN2 = V2({ nod: 0.25, yaw: 0.66 }), OO = V2({ nod: -0.05, yaw: 0.26 }), R0 = [D(1, V2({ nod: -0.18, yaw: 0.5, sq: 0.03 }), HV2), D(8, { ...DN2, face: "低" }, HV2), D(1, { ...DN2, sq: -0.07 }, HV2)];
    GBA["露馅"] = [...R0, D(2, { ...OO, nod: -0.12, sq: 0.13, face: "oo" }, HV2), D(1, { ...OO, sq: 0.02, face: "oo" }, HV2), D(1, { ...OO, sq: -0.06, face: "oo" }, HV2), D(16, { ...OO, sq: 0.02, face: "oo" }, HV2), D(1, { sq: -0.07, yaw: 0.1 }), D(9, { yaw: 0.05 }), [2, { sq: -0.1 }], [3, {}]];
    gbOO = R0.reduce((t, r) => t + r[0], 0);
  } else {
    GBA["看天"] = [D(14, V2({ nod: -0.34, yaw: 0.46, tilt: 0.07 }), HV2), ...JT({ nod: -0.34, yaw: 0.46, tilt: 0.07 }), D(16, V2({ nod: -0.34, yaw: 0.46, tilt: 0.07 }), HV2), D(1, V2({ nod: -0.34, yaw: 0.46, tilt: 0.07, face: "blink" }), HV2), D(26, V2({ nod: -0.34, yaw: 0.46, tilt: 0.07 }), HV2), D(20, V2({ nod: -0.3, yaw: -0.16, tilt: -0.05 }), HV2), D(1, V2({ nod: -0.3, yaw: -0.16, tilt: -0.05, face: "blink" }), HV2)];
  }
  GBA["再掏"] = [...LR, D(3, { nod: 0.03, ...mixT(0.6) }, HV2), D(3, { nod: 0.05, ...mixT(0.25) }, HV2), D(2, { nod: 0.05 }, { k: 1, sx: FX }), ...OUT2];
  GBA["收好"] = [D(4, V2({ nod: -0.04 }), HV2), D(3, { nod: -0.03, ...mixT(0.4) }, HV2), D(2, { nod: 0.02, sq: -0.07 }, { k: 1.4, sx: FX * 0.5 }), D(8, { nod: -0.02 }), [2, { sq: -0.1 }], [3, {}]];
  GBA["没事"] = [D(1, { nod: 0.02, sq: -0.09 }, { k: 0.8 }), D(1, { nod: 0, yaw: 0.26, sq: 0.07 }, { k: 1.38 }), D(7, { nod: 0, yaw: 0.26 }), D(3, { nod: 0, yaw: 0.26, tl: K && K !== "坨" ? 0.13 : 0 }), D(3, { nod: 0, yaw: 0.26, tl: K && K !== "坨" ? -0.06 : 0 }), D(3, { nod: 0, yaw: 0.26 }), D(4, { nod: 0, yaw: 0.26, face: "blink" }), D(12, { nod: 0, yaw: 0.26 }), [2, { sq: -0.1 }], [3, {}]];
  for (const n in GBA) {
    GBA[n] = live(GBA[n]);
    q.define(n, GBA[n]);
  }
}
gbMake();
const gbLen = (a) => GBA[a].reduce((t, r) => t + r[0], 0), gbAt = () => {
  if (!gm) return null;
  let f = gm.f % gbLen(gm.a);
  for (const r of GBA[gm.a]) {
    if (f < r[0]) return [r[2], r[1], f];
    f -= r[0];
  }
  return null;
}, gbC = () => gbAt()?.[0], gbGo = (s_, a) => {
  gm.s = s_;
  gm.a = a;
  gm.f = 0;
  gm.z = 0;
  gm.t = performance.now();
  act(a);
  q.act(a, true);
  busy = 1e5;
}, gbLuck = () => {
  const r = Math.random(), u = Math.random(), L = 60 * (r < 0.55 ? 2 + u * 3 : r < 0.85 ? 6 + u * 4 : 12 + u * 4), nod = Math.random() < 0.35;
  return { L: nod ? 1e9 : L, cap: Math.round(away() + L + (nod ? 0 : 60)) };
}, gbStart = () => {
  gbMake();
  gm = { n: 1, c: 0, ...gbLuck() };
  gbGo("掏", "掏掌机");
}, gbHide = (a) => gbGo("藏", a), gbNone = () => {
  if (gm.s !== "没事") gbGo("没事", "没事");
}, gbNod = () => {
  gm.z_ = 1;
  gm.s = "睡";
  gm.a = "困掌机";
  gm.f = 0;
  q.act("困掌机", true);
};
function gbLook(x, y) {
  const n = performance.now(), X = x * 520, Y = y * 420, h = fh();
  let v = 0, dt = 0.133;
  if (gl) {
    dt = Math.max(0.05, Math.min(0.14, (n - gl.t) / 1e3));
    v = Math.hypot(X - gl.X, Y - gl.Y) / dt;
  }
  const gap = gl ? (n - gl.t) / 1e3 : 9;
  gl = { X, Y, t: n };
  mvT = n;
  if (!gm) return;
  gm.z = Math.max(0, gm.z - gap * 12) + Math.max(0, v - 60) * dt;
  const near = Math.abs(X) < h * 0.36 && Math.abs(Y) < h * 0.42, c = gbC();
  gm.near = near;
  if (!c || c.k > 0.7) {
    if (gm.s === "再掏") gbGo("装", "看天");
    return;
  }
  if (gm.s === "藏") return;
  if (near) gbHide("惊");
  else if (gm.z > 14) gbHide("藏掌机");
}
let gbP = null;
function gbTick(dt) {
  if (gbP !== !!gm) {
    gbP = !!gm;
    post({ play: gbP, cap: gm ? gm.cap : 0 });
  }
  if (!gm) return;
  if (q.doing !== gm.a || perched || mode !== (gm.z_ ? "sleep" : "act")) {
    if (gbC()) gone();
    gm = null;
    return;
  }
  const c0 = !!gbC();
  gm.f += dt * 12;
  gm.c += dt * 12;
  if (c0 && gm.a === "露馅" && !gbC()) gone();
  if (q.cfg.head === "人" && gbC()?.L) q.group.children[1].rotation.x -= 0.13;
  const end = gm.f + dt * 12 >= gbLen(gm.a), T_ = (performance.now() - gm.t) / 1e3;
  if (gm.z_) {
    if (end && gm.a === "困掌机") {
      gm.a = "抱着睡";
      gm.f = 0;
      q.act("抱着睡", true);
    }
    return;
  }
  if (gm.s === "掏" || gm.s === "再掏") {
    if (end) gbGo("玩", "玩掌机");
  } else if (gm.s === "藏") {
    if (end) gbGo("装", "看天");
  } else if (gm.s === "玩") {
    if (T_ > gm.L) gbGo("收", "收好");
  } else if (gm.s === "装") {
    if (end && GBA["露馅"] && tailK() === "细") {
      gbGo("露", "露馅");
      return;
    }
    if (end && gm.a === "看天" && tailK() === "大") {
      const t = gm.t;
      gbGo("装", "看天续");
      gm.t = t;
    }
    if (tailK() === "大" && gm.a === "看天") return;
    if (gm.n >= 3 ? T_ > 4 : T_ > 90) gbGo("收", "收好");
    else if (gm.n < 3 && away() >= 10 && !gm.near) {
      gm.n++;
      gbGo("再掏", "再掏");
    }
  } else if (end) {
    gm = null;
    q.stop();
    rest();
  }
}
const GLOW = [["#a9ddff", "#6fc0f5"], ["#b6f2dc", "#6fdcb4"], ["#a9ddff", "#6fc0f5"], ["#ffe0b0", "#f7b45c"], ["#c9d4ff", "#93a5f5"]], gbLit = () => {
  const i = Math.floor((gm ? gm.c : 0) / 4.5);
  return [GLOW[Math.floor(hs(i * 3 + 1) * 5)], 0.55 + 0.45 * hs(i * 7 + 2)];
};
const HW = 0.184;
function handy(g, x, y, h, r, z = 1, lit) {
  const W = h * HW * z, H_ = h * 0.084 * z, c = Math.cos(r), d = Math.sin(r), Q = (P) => P.map(([a, b]) => [x + a * W * c - b * H_ * d, y + a * W * d + b * H_ * c]), w = h * 0.0135 * z;
  for (const s_ of [-1, 1]) cutout(g, Q([[s_ * 0.52, -1.2], [s_ * 0.84, -1.2], [s_ * 0.9, -0.8], [s_ * 0.48, -0.8]].reverse()), "#6d7d87", w * 0.8);
  const O = Q([[-0.88, -1], [0.88, -1], [1, -0.7], [1, 0.62], [0.86, 1], [-0.86, 1], [-1, 0.62], [-1, -0.7]]);
  pg(g, O, "#8fa8b7");
  g.save();
  pg(g, O);
  g.clip();
  pg(g, Q([[-1.1, -1.2], [-0.5, -1.2], [-0.5, 1.2], [-1.1, 1.2]]), "#d97757");
  pg(g, Q([[0.5, -1.2], [1.1, -1.2], [1.1, 1.2], [0.5, 1.2]]), "#f5ecdb");
  pg(g, Q([[-1.1, 0.5], [1.1, 0.66], [1.1, 1.2], [-1.1, 1.2]]), "rgba(70,40,40,.16)");
  pg(g, Q(ngon(8, 1, 0.39).map(([a, b]) => [a * 0.062, 0.02 + b * 0.135])), "#6f8a9b");
  if (lit) pg(g, Q([[-0.48, -1.05], [0.48, -1.05], [0.44, -0.8], [-0.44, -0.8]]), lit);
  g.restore();
  rim(g, O, w, 0.32);
}
const bodyM = document.createElement("canvas");
function maskBody(keep) {
  const L = [];
  q.group.traverse((o) => {
    if (!keep && (o.name === "tail" || o.userData.of === "tail") && o.visible) {
      o.visible = false;
      L.push(o);
    }
  });
  const v = gd.visible;
  gd.visible = false;
  R.setScissorTest(false);
  R.clear();
  paint();
  gd.visible = v;
  for (const o of L) o.visible = true;
  bodyM.width = cv.width;
  bodyM.height = cv.height;
  bodyM.getContext("2d").drawImage(cv, 0, 0);
}
const layer = (g, op, f, M = snap) => {
  const b = g.canvas, d = b.width / innerWidth;
  bk.width = b.width;
  bk.height = b.height;
  const G = bk.getContext("2d");
  G.save();
  G.scale(d, d);
  f(G);
  G.restore();
  G.globalCompositeOperation = op;
  if (M.width) G.drawImage(M, 0, 0, b.width, b.height);
  g.drawImage(bk, 0, 0, innerWidth, innerHeight);
};
function gbDraw(g, h, E, E2) {
  const A = gbAt(), c = A && A[0];
  if (!c) {
    obP = null;
    return;
  }
  const p = A ? A[1] : {}, k = c.k, B = at3(q.group, 0, 0.54, 0.35), C = at3(q.group, 0, 0.5, -0.2), [[col, deep], on] = gbLit();
  if (c.L) {
    const H = q.group.children[1], M = at3(H, 0, q.cfg.head === "猫" ? -0.5 : -0.585, 0.92), ro = Math.atan2(E2[1] - E[1], E2[0] - E[0]), T2 = (X, Y, o) => [[-1, -0.25], [-0.72, -0.85], [-0.25, -1], [0.25, -1], [0.72, -0.85], [1, -0.25], [0.9, 0.6], [-0.9, 0.6]].map(([a, b]) => {
      a *= X;
      b = b * Y + o;
      return [M[0] + (a * Math.cos(ro) - b * Math.sin(ro)) * h, M[1] + (a * Math.sin(ro) + b * Math.cos(ro)) * h];
    }), pet = q.cfg.head !== "人";
    layer(g, "destination-in", (G) => {
      G.globalAlpha = 0.05 + 0.06 * on;
      pg(G, T2(0.205, 0.13, 0.02), col);
      G.globalAlpha = pet ? 0.26 + 0.24 * on : 0.18 + 0.2 * on;
      pg(G, T2(0.165, 0.062, 0.03), pet ? deep : col);
    });
  }
  obP = [k <= 0.5 ? B[0] - k * 2 * h * 0.15 : C[0] + (c.sx || 0) * h, B[1], 0.18];
  if (k <= 0.5) {
    const u = k / 0.5, x = B[0] + (p.x || 0) * h * 0.1 - u * h * 0.15, y = B[1] - u * h * 0.01 + ((c.dy || 0) + (q.cfg.head === "人" && !c.dy ? 0.014 : 0)) * h, r = (c.r ?? (p.tilt || 0) * 1.2) - u * 0.32;
    handy(g, x, y, h, r, 1, c.o ? null : col);
    for (const s_ of [-1, 1]) mitt(g, x + Math.cos(r) * s_ * h * HW * 1.01, y + Math.sin(r) * s_ * h * HW * 1.01 + h * 0.01, h, s_ > 0);
  } else {
    if (c.cv && tailK() === "大" && on > 0.6) layer(g, "destination-out", (G) => {
      const d = bodyM.width / innerWidth;
      G.setTransform(1, 0, 0, 1, 0, 0);
      for (let i = 0; i < 10; i++) G.drawImage(bodyM, Math.cos(i * 0.628) * h * 0.024 * d, Math.sin(i * 0.628) * h * (Math.sin(i * 0.628) > 0 ? 0.01 : 0.024) * d);
      G.globalCompositeOperation = "source-in";
      G.globalAlpha = on > 0.8 ? 0.85 : 0.5;
      pg(G, ngon(11, h * 0.215 * d, 0.2, 0.1).map(([a, b]) => [(C[0] + h * 0.24) * d + a, (C[1] - h * 0.03) * d + b]), deep);
    }, bodyM);
    layer(g, "destination-out", (G) => {
      const u = Math.min(1, (k - 0.5) / 0.5), m = Math.max(0, k - 1) / 0.4, x = C[0] - h * 0.15 * (1 - u) + (c.sx || 0) * h, y = C[1] - h * 0.012 * (1 - u) + m * h * 0.02 + (1 - (c.sc || 1)) * h * 0.05, r = -0.32 + 0.25 * u;
      if (k === 1 && on > 0.6) for (const s_ of (c.sx || 0) > 0.09 ? [1] : [-1, 1]) for (const [R2, a] of [[0.105, 0.22], [0.072, 0.36]]) {
        G.globalAlpha = a * (on > 0.8 ? 1 : 0.6);
        pg(G, ngon(9, h * R2, 0.2, 0.16).map(([a2, b]) => [x + s_ * h * 0.165 + a2, y + s_ * Math.sin(r) * h * 0.16 - h * 0.012 + b * 0.9]), deep);
        G.globalAlpha = 1;
      }
      handy(G, x, y, h, c.sc < 0.9 ? 0 : r, (c.sc || 1) - 0.68 * m, col);
      if (k < 1) mitt(G, x + h * 0.06, y + h * 0.05, h * 0.9, 0);
    }, bodyM);
  }
  if (gm.a === "露馅") clang(g, h, (E[0] + E2[0]) / 2, (E[1] + E2[1]) / 2 - h * 0.09, (gm.f - gbOO) / 12 + 0.22, [-2.98, -2.7, -2.42, -0.72, -0.44, -0.16]);
  if (c.z) {
    const cx = (E[0] + E2[0]) / 2, cy = (E[1] + E2[1]) / 2 - h * 0.06;
    for (const a of [-2.8, -2.5, -0.64, -0.34]) spike(g, cx, cy, a, h * 0.275, h * 0.345, h * 0.015);
  }
}
let SL = [], slT = -1e9, slKey = "", slOut = 0, slGave = 0, slGaveT = -1e9;
const IM = {};
const SU = () => Math.max(fh(), 228);
let slot = false, dealt = false;
const slipHid = () => !SL.length || !!alarm || !!said || !!fin || seq.length > 0 || mode === "held" || mode === "run";
const TH = 0.03, layers = () => SL.slice(0, 4), HV = new T.Vector3();
function trayAt() {
  const h = fh(), W = innerWidth, H = innerHeight, g = h * 0.063;
  if (perched && !side) return { x: W / 2 + h * 6e-3, y: H - g, w: 0.345, k: 1 };
  if (perched) return { x: side > 0 ? g : W - g, y: h * 0.835, sd: side, k: 1 };
  if (mode === "prone" || mode === "slap") return { x: h * 0.17, y: H - h * 0.052, w: 0.25, k: 1 };
  q.handAt(HV, 0).project(cam);
  const x = HV.x, y = HV.y;
  q.handAt(HV, 1).project(cam);
  return { x: ((x + HV.x) / 2 + 1) / 2 * W, y: (1 - (y + HV.y) / 2) / 2 * H - h * 6e-3, w: 0.25, k: 0.66 };
}
function pen(g, P, h, ink = "#5a443c", w = 66e-4) {
  const n = P.length;
  let A = 0;
  P.forEach(([x, y], i) => {
    const [a, b] = P[(i + 1) % n];
    A += x * b - a * y;
  });
  const sg = A > 0 ? 1 : -1, N = P.map(([x, y], i) => {
    const [a, b] = P[(i + 1) % n], l = Math.hypot(a - x, b - y) || 1;
    return [sg * (b - y) / l, -sg * (a - x) / l];
  }), K = ([x, y]) => {
    const l = Math.hypot(x, y) || 1, v = (x * 0.447 - y * 0.894) / l * 0.5 + 0.5, t = Math.max(0, Math.min(1, (v - 0.6) / 0.28));
    return 1.5 * (1 - t * t * (3 - 2 * t));
  }, V2 = N.map((m, i) => {
    const q2 = N[(i + n - 1) % n];
    return K([m[0] + q2[0], m[1] + q2[1]]);
  });
  g.fillStyle = ink;
  P.forEach(([x, y], i) => {
    const [a, b] = P[(i + 1) % n], L = Math.hypot(a - x, b - y), m = Math.max(2, L / 0.6 | 0), k0 = V2[i], k1 = V2[(i + 1) % n], km = K(N[i]);
    for (let j = 0; j < m; j++) {
      const u = j / m, k = u < 0.5 ? k0 + (km - k0) * u * 2 : km + (k1 - km) * (u * 2 - 1), z = h * w * k / 2;
      if (z < 0.1) continue;
      g.beginPath();
      g.arc(x + (a - x) * u + N[i][0] * z * 0.6, y + (b - y) * u + N[i][1] * z * 0.6, z, 0, 7);
      g.fill();
    }
  });
}
const pth = (g, P) => {
  g.beginPath();
  P.forEach((p, i) => g[i ? "lineTo" : "moveTo"](...p));
  g.closePath();
};
function lump(g, P, h, sx = 0.011, sy = 0.017, w = 62e-4) {
  g.save();
  pth(g, P);
  g.clip();
  pth(g, P);
  g.fillStyle = "#d6c8c2";
  g.fill();
  g.translate(h * sx, -h * sy);
  pth(g, P);
  g.fillStyle = "#fbf6ee";
  g.fill();
  g.restore();
  pen(g, P, h, void 0, w);
}
function cloud(B) {
  const env = (f) => {
    const c = Math.cos(f), d = Math.sin(f);
    let m = 0;
    for (const [x, y, R2] of B) {
      const p = x * c + y * d, q2 = R2 * R2 - (x * x + y * y - p * p);
      if (q2 > 0) m = Math.max(m, p + Math.sqrt(q2));
    }
    return m;
  }, T_ = Math.PI * 2, A = B.map(([x, y]) => Math.atan2(y, x)).sort((a, b) => a - b), nk = A.map((a, i) => {
    const b = i + 1 < A.length ? A[i + 1] : A[0] + T_;
    let best = 9, at = a;
    for (let j = 1; j < 32; j++) {
      const f = a + (b - a) * j / 32, e = env(f);
      if (e < best) {
        best = e;
        at = f;
      }
    }
    return at;
  }), P = [];
  nk.forEach((a, i) => {
    const b = i + 1 < nk.length ? nk[i + 1] : nk[0] + T_;
    for (const u of [0, 0.2, 0.52, 0.82]) {
      const f = a + (b - a) * u, e = u ? env(f) : Math.max(env(f), (A.length < 5 ? 0.58 : 0.74) * Math.min(env(A[i]), env(A[(i + 1) % A.length])));
      P.push([Math.cos(f) * e, Math.sin(f) * e]);
    }
  });
  return P;
}
const cloudAt = () => {
  const h = fh(), W = innerWidth, g = h * 0.063;
  return perched && side ? { x: side > 0 ? g + h * 0.555 : W - g - h * 0.555, y: h * 0.176, d: side } : perched ? { x: W / 2 + h * 0.328, y: h * (work ? 0.295 : 0.408), d: 1 } : { x: W / 2 + h * 0.34, y: h * 0.215, d: 1 };
};
const slipBox = () => {
  const h = fh(), a = cloudAt();
  return [a.x - h * 0.15, a.y - h * 0.1, h * 0.3, h * 0.22];
};
function slipDraw(g, now) {
  if (slipHid() || dealt || said || fin) return;
  const h = fh(), { x, y, d } = cloudAt(), t = (now - slT) / 1e3, N = Math.min(7, SL.length), K = N + 2, rx = 0.04 + 85e-4 * N, ry = 0.031 + 28e-4 * N, R0 = [0, 0, 0, 0.045, 0.042, 0.041, 0.04, 0.038, 0.037, 0.036][K], z = t < 0.5 && N === 1 ? Math.min(1, 0.3 + t * 1.8) : 1 + (t < 0.4 ? 0.1 * Math.sin(t / 0.4 * Math.PI) : 0), B = Array.from({ length: K }, (_, i) => {
    const v = -Math.PI / 2 + (K > 3 && K % 2 ? 0.3 : 0) + (i + (hs(i * 7 + 3) - 0.5) * 0.16) / K * Math.PI * 2;
    return [Math.cos(v) * rx, Math.sin(v) * ry, R0 * (0.92 + 0.18 * hs(i * 5 + 1))];
  }), dot = (x2, y2, R2, a) => lump(g, Array.from({ length: 6 }, (_, i) => [x2 + Math.cos(a + i * Math.PI / 3) * R2, y2 + Math.sin(a + i * Math.PI / 3) * R2]), h, 4e-3, 6e-3, 46e-4);
  g.save();
  dot(x - d * h * 0.092, y + h * 0.114, h * 0.011, 0.3);
  dot(x - d * h * 0.062, y + h * 0.092, h * 0.017, 0.1);
  g.translate(x, y);
  g.scale(z, z);
  lump(g, cloud(B).map(([x2, y2]) => [x2 * h, y2 * h]), h);
  g.restore();
}
function slotDraw(g) {
  if (!slot || alarm || seq.length) return;
  const h = SU(), W = innerWidth, H = innerHeight, w = h * 0.35, e = h * 0.088, x = side ? side > 0 ? fh() * 0.063 : W - fh() * 0.063 - w : h * 0.02, y = Math.max(2, (perched && side ? H - h * 0.03 : perched ? H - fh() * 0.063 : H - fh() * 0.052) - e - h * 0.012);
  g.save();
  g.setLineDash([h * 0.022, h * 0.016]);
  g.lineWidth = h * 0.01;
  g.strokeStyle = "#4a2a22";
  g.fillStyle = "rgba(255,250,240,.75)";
  g.beginPath();
  g.roundRect(x, y, w, e * 0.9, h * 0.014);
  g.fill();
  g.stroke();
  g.setLineDash([]);
  g.font = `700 ${h * 0.046}px "Hiragino Sans GB",sans-serif`;
  g.fillStyle = "#4a2a22";
  g.textAlign = "center";
  g.textBaseline = "middle";
  g.fillText("记着", x + w / 2, y + e * 0.46);
  g.restore();
}
function slipSync() {
  const hid = slipHid(), B = hid ? null : slipBox().map(Math.round), k = hid ? "-" + slot : [side, perched, innerWidth, innerHeight, slOut, slot, dealt, !!said, cv.width, B, ...SL.map((s) => s.id)].join();
  if (k === slKey) return false;
  slKey = k;
  post({ slipRects: hid ? [] : [[SL[0].id, ...B]] });
  return true;
}
let gulp = -1e9, mouth = false;
function openM(b) {
  if (b === mouth || b && (dn || hug || mode === "held" || mode === "run")) return;
  mouth = b;
  if (b) {
    if (zz) setSleep(false);
    if (perched) sink(0, 0);
    mode = "act";
    busy = 1e9;
    q.act("张嘴", true);
    chirp("啊", 1, 1.9, 0.26, 0.15);
  } else if (busy > 1e6) {
    q.stop();
    rest();
    if (mode === "idle") wait = 1.5;
  }
}
function eat() {
  mouth = false;
  gulp = performance.now();
  q.act("嚼");
  mode = "act";
  busy = len("嚼");
  for (let i = 0; i < 5; i++) setTimeout(() => {
    thump(0.55);
    if (i % 2 === 0) chirp("嗯", i, 1.6, 0.18);
  }, 260 + i * 330);
  setTimeout(() => say(pick(["吃到了！", "咕咚。", "唔，好吃", "递过去啦"])), len("嚼") * 1e3 + 80);
}
function bite(g, w, h, t) {
  const k = t < 0.14 ? 0 : t < 0.3 ? 1 : t < 0.46 ? 2 : 3;
  if (k > 2) return;
  const u = h * 0.15, x = w * 0.5 - h * (side ? side * 0.29 : 0.02), y = h * (0.75 - 0.04 * (2 - k));
  g.save();
  g.translate(x, y);
  g.rotate(0.12 - k * 0.1);
  g.lineJoin = "round";
  const H = u * (1 - k * 0.3);
  g.beginPath();
  g.moveTo(-u * 0.5, -u * 0.6);
  g.lineTo(u * 0.5, -u * 0.6);
  g.lineTo(u * 0.5, -u * 0.6 + H * 1.2);
  if (k) {
    for (let i = 0; i < 5; i++) g.lineTo(u * (0.5 - (i + 0.5) * 0.2), -u * 0.6 + H * 1.2 - (i % 2 ? 0 : u * 0.13));
  }
  g.lineTo(-u * 0.5, -u * 0.6 + H * 1.2);
  g.closePath();
  g.fillStyle = "#fffaf0";
  g.fill();
  g.strokeStyle = "#4a2a22";
  g.lineWidth = h * 0.013;
  g.stroke();
  g.lineWidth = h * 9e-3;
  for (const e of [-0.36, -0.14]) {
    g.beginPath();
    g.moveTo(-u * 0.28, e * u);
    g.lineTo(u * 0.28, e * u);
    g.stroke();
  }
  g.restore();
  for (let i = 0; i < 4; i++) {
    const a = i * 1.7 + k * 2, d = h * (0.1 + 0.05 * hs(i + k * 5));
    g.fillStyle = "#fffaf0";
    g.strokeStyle = "#4a2a22";
    g.lineWidth = h * 7e-3;
    g.beginPath();
    g.rect(x + Math.cos(a) * d, y + Math.sin(a) * d * 0.7, h * 0.018, h * 0.018);
    g.fill();
    g.stroke();
  }
}
let pat = -1e9, kiss = -1e9, patT = 0, hangK = false;
let demo = 0;
const log = (...a) => demo ? demo = 0 : post({ log: a.join(" ") });
function patHand(g, w, h, t) {
  const k = t < 0.12 ? 0.5 : t > 1.05 ? 0.45 : 1, u = h, sw = Math.floor(t * 6) % 2 ? 0.045 : -0.045;
  g.save();
  const P = POLY(), [px, py] = P ? spot(0, P[4][1], 0.15) : [w * 0.47, h * 0.3];
  g.translate(px + (k < 1 ? (1 - k) * 0.5 * u : sw * u * (P ? 0.6 : 1)), py - (P ? 0.045 * u : 0) - (k < 1 ? (1 - k) * 0.35 * u : 0));
  g.lineJoin = "round";
  const poly = (P2, f) => {
    g.beginPath();
    P2.forEach(([x, y], i) => i ? g.lineTo(x * u, y * u) : g.moveTo(x * u, y * u));
    g.closePath();
    if (f) {
      g.fillStyle = f;
      g.fill();
    }
  }, ink = () => {
    g.lineWidth = u * 0.022;
    g.strokeStyle = "#4a2a22";
    g.stroke();
  };
  const H = [[-0.135, 0.035], [-0.12, -0.03], [-0.05, -0.075], [0.05, -0.085], [0.13, -0.06], [0.155, 0.02], [0.09, 0.055], [0.03, 0.05], [0, 0.075], [-0.045, 0.055], [-0.09, 0.07]], A = [[0.115, -0.085], [0.18, 0.045], [0.42, -0.06], [1.32, -0.496], [1.25, -0.778], [0.33, -0.2]];
  poly(H);
  ink();
  poly(H, "#ffe9d8");
  poly([H[0], [-0.07, 0.025], [0.06, 0.02], H[5], H[6], H[7], H[8], H[9], H[10]], "#efbba0");
  poly(A);
  ink();
  poly(A, "#ddc7a0");
  poly([A[1], A[2], A[3], [1.29, -0.6], [0.4, -0.115], [0.155, -5e-3]], "#b99c72");
  g.restore();
}
function stars(g, w, h, t) {
  [[0.27, 0.4, 0, 1], [0.72, 0.34, 0.12, 0.75], [0.63, 0.16, 0.26, 0.55]].forEach(([x, y, d, z]) => {
    const k = t - d;
    if (k < 0 || k > 0.5) return;
    const r = h * 0.05 * z * (k < 0.13 ? 0.6 : k < 0.36 ? 1 : 0.5);
    g.save();
    g.translate(w * x, h * y);
    g.beginPath();
    for (let i = 0; i < 8; i++) {
      const a = i * Math.PI / 4 - Math.PI / 2, q2 = i % 2 ? r * 0.34 : r;
      i ? g.lineTo(Math.cos(a) * q2, Math.sin(a) * q2) : g.moveTo(Math.cos(a) * q2, Math.sin(a) * q2);
    }
    g.closePath();
    g.fillStyle = "#ffd873";
    g.fill();
    g.lineJoin = "round";
    g.lineWidth = h * 9e-3;
    g.strokeStyle = "#4a2a22";
    g.stroke();
    g.restore();
  });
}
function hearts(g, w, h, t) {
  [[0.3, 0.42, 0], [0.68, 0.36, 0.25], [0.6, 0.22, 0.5], [0.37, 0.24, 0.65]].forEach(([x, y, d], i) => {
    const k = t - d;
    if (k < 0 || k > 1) return;
    const z = h * (k < 0.12 ? 0.022 : 0.036 + 6e-3 * (i % 2)), X = w * x + (i % 2 ? 1 : -1) * h * 0.02 * Math.floor(k * 4), Y = h * y - h * 0.05 * Math.floor(k * 5);
    g.save();
    g.translate(X, Y);
    g.rotate(i % 2 ? 0.2 : -0.2);
    g.beginPath();
    [[0, 1.1], [-1.05, 0.05], [-1, -0.6], [-0.45, -0.9], [0, -0.45], [0.45, -0.9], [1, -0.6], [1.05, 0.05]].forEach(([a, b], j) => j ? g.lineTo(a * z, b * z) : g.moveTo(a * z, b * z));
    g.closePath();
    g.fillStyle = "#e8604f";
    g.fill();
    g.lineJoin = "round";
    g.lineWidth = h * 0.01;
    g.strokeStyle = "#4a2a22";
    g.stroke();
    g.restore();
  });
}
const embrace = () => {
  chirp("嗯", 0, 1.35, 0.3, 0.12);
  pat = -1e9;
  hug = 1;
  mode = "hug";
  q.release(0);
  q.act("被抱", true);
  dn.x0 = dn.x;
};
const onBody = (x, y) => {
  ray.setFromCamera(frame(x, y), cam);
  return ray.intersectObject(q.group, true).length > 0;
}, onX = (x, y) => !!(fmBox && fmX && Math.hypot(x - fmX[0], y - fmX[1]) < fmX[2]), onFm = (x, y) => !alarm && !!(fm || pokeT) && !(fmBack() && onBody(x, y)) && (onX(x, y) || !!(fmBox && x >= fmBox[0] && x <= fmBox[0] + fmBox[2] && y >= fmBox[1] && y <= fmBox[1] + fmBox[3]));
let dn = null;
cv.addEventListener("pointermove", (e) => {
  if (alarm && alarm.kind === "批准") {
    oxHov = oxAt(e.clientX, e.clientY);
    oxHovT = performance.now();
  }
});
cv.addEventListener("pointerdown", (e) => {
  if (e.button) return;
  {
    const m = mkAt(e.clientX, e.clientY);
    if (m) {
      thump(0.3);
      post({ nodMark: m });
      return;
    }
  }
  {
    const k = oxAt(e.clientX, e.clientY);
    if (k) {
      oxTap(k);
      return;
    }
  }
  {
    const i = onSc(e.clientX, e.clientY);
    if (i >= 0) {
      thump(0.4);
      say(SC[i] ? rowSay(SC[i]) : lang === "en" ? SC.length + " rows already" : lang === "ja" ? "もう" + SC.length + "段だよ" : "已经" + SC.length + "行啦");
      return;
    }
  }
  if (onFm(e.clientX, e.clientY)) {
    thump(0.4);
    if (fm && fmK && Math.hypot(e.clientX - fmK[0], e.clientY - fmK[1]) < fmK[2]) {
      fmV = [e.screenY, vol];
      volT = performance.now();
      cv.setPointerCapture(e.pointerId);
      return;
    }
    if (onX(e.clientX, e.clientY)) {
      fmOff();
      return;
    }
    fmG = [e.screenX, e.screenY];
    cv.setPointerCapture(e.pointerId);
    return;
  }
  cv.setPointerCapture(e.pointerId);
  dn = { x: e.screenX, y: e.screenY, drag: false, t: performance.now() };
  dn.timer = setTimeout(() => dn && !dn.drag && !(perched && side) && !show() && embrace(), 220);
  if (mode === "run") {
    q.stop();
    mode = "idle";
  }
});
const fmOff = () => post({ fm: "off" });
let fmG = null;
const pushed = (e) => (side > 0 ? fmG[0] - e.screenX : side < 0 ? e.screenX - fmG[0] : e.screenY - fmG[1]) / (fh() * 0.3);
cv.addEventListener("pointermove", (e) => {
  if (fmV) {
    vol = Math.max(0, Math.min(1, fmV[1] + (fmV[0] - e.screenY) / (fh() * 0.45)));
    volT = performance.now();
    post({ vol });
    return;
  }
  if (fmG) {
    if (perched) pull = Math.max(0, Math.min(1, pushed(e)));
    return;
  }
  if (!dn) return;
  if (hug) {
    if (Math.hypot(e.screenX - dn.x, e.screenY - dn.y) > 26) {
      hug = 0;
      rock = 0;
      dn.drag = true;
      clearTimeout(dn.timer);
      q.release(0);
      window.pet.held();
      post({ drag: 1 });
      return;
    }
    rock = Math.max(-1, Math.min(1, (e.screenX - dn.x) / 90));
    return;
  }
  if (!dn.drag && Math.hypot(e.screenX - dn.x, e.screenY - dn.y) > 26) {
    dn.drag = true;
    clearTimeout(dn.timer);
    q.release(0);
    window.pet.held();
    post({ drag: 1 });
  }
});
addEventListener("pointerup", () => {
  if (fmV) {
    fmV = null;
    return;
  }
  if (!fmG) return;
  fmG = null;
  if (pull > 0.45) fmOff();
  else if (pull < 0.12) {
    if (pokeT) {
      pokeT = 0;
      pokeOff = performance.now();
      fmBox = null;
    }
    post({ fm: "spin" });
    if (fm) {
      fm = { ...fm, tuning: true };
      if (mode === "work") q.act(pose(), true);
    }
  }
  pull = 0;
});
const up = () => {
  if (!dn) return;
  clearTimeout(dn.timer);
  q.release(0);
  if (hug) {
    log("hug", ((performance.now() - dn.t) / 1e3).toFixed(1));
    hug = 0;
    rock = 0;
    q.stop();
    rest();
    if (mode === "idle") wait = 1;
    const long = performance.now() - dn.t > 4e3;
    dn = null;
    setTimeout(() => (mode === "idle" || mode === "prone") && say(pick(long ? ["抱好久哦，喜欢", "不许松", "再一会儿嘛"] : ["抱到了！", "再抱一下", "暖暖的", "嘿嘿"])), 500);
    return;
  }
  if (dn.drag) {
    post({ drop: 1 });
    log("lift");
  } else if (alarm && alarm.kind === "批准") {
    dn = null;
    if (alarm.pick) return;
    pinBob = performance.now();
    chirp("诶", 2, 2, 0.24, 0.2);
    return;
  } else if (alarm) {
    const t = alarm.hushed ? "便利贴" : alarm.text, G = alarm.guest;
    dn = null;
    setAlarm(null);
    if (G) {
      post({ guest: G });
      skull = "客人";
      worn = "光着";
      dress();
      pops(1);
      twinkle = performance.now();
      setTimeout(() => say("你好呀"), 700);
      return;
    }
    log("ack", t);
    say("收到！");
    return;
  } else {
    const n = performance.now(), dm = demo;
    demo = 0;
    const sip = !!cupOn() && (q.doing === "热可可" || !!coG), tk = !!gm && !gm.z_, two = !!patT;
    if (sip && !two) guard();
    if (tk && !two) gbNone();
    mode = "act";
    busy = (sip || tk) && !two ? 1e5 : 1;
    if (patT) {
      clearTimeout(patT);
      patT = 0;
      kiss = n;
      if (!dm) post({ deal: 0 });
      setTimeout(() => chirp("呜", 1, 2.3, 0.3, 0.5), 420);
      setTimeout(() => chirp("咦", 1, 2, 0.26, 0.2), 760);
      q.act("被亲");
      busy = len("被亲");
      if (!dm) log("kiss");
    } else {
      if (!dm) post({ deal: 1 });
      if (!SL.length) chirp("嗯", 1, 1.6, 0.28, 0.18);
      patT = setTimeout(() => {
        patT = 0;
        if (dn || hug) return;
        if (sip || tk) {
          if (!dm) log("pat");
          return;
        }
        pat = performance.now();
        q.act("被摸");
        busy = len("被摸");
        mode = "act";
        if (!dm) log("pat");
      }, 280);
    }
  }
  dn = null;
};
cv.addEventListener("pointerup", up);
cv.addEventListener("pointercancel", up);
window.pet.wear(tod());
let lv = "", said = "", awake = true, sig = "", still = 0, beat = 0, sH = 0, sK = 0, tH = 0, tK = 0;
const SMO = () => q.cfg.frames === "不抽";
function loop() {
  if (!awake && !film) {
    last = performance.now();
    return;
  }
  const n = performance.now(), dt = Math.min(0.25, (n - last) / 1e3), sm = SMO(), E = (a) => sm ? 1 - Math.pow(1 - a, dt / 0.125) : a;
  last = n;
  beat += dt;
  {
    const W = innerWidth, h = fh();
    ducks.tick(n, { work, kind, perched, scr: SCR, x: perched && side ? side > 0 ? h * 0.03 : W - h * 0.03 : W / 2 });
  }
  if (seq.length && (!sm || beat >= 0.12)) {
    beat = 0;
    const k = seq[0];
    [tH, tK] = [k[1], k[2]];
    if (!sm) q.sink(k[1], k[2]);
    if (--k[0] <= 0) {
      seq.shift();
      if (!seq.length && seqEnd) {
        const f = seqEnd;
        seqEnd = null;
        f();
      }
    }
  }
  if (sm && (Math.abs(tH - sH) > 2e-3 || Math.abs(tK - sK) > 2e-3)) {
    sH += (tH - sH) * E(0.93);
    sK += (tK - sK) * E(0.93);
    q.sink(sH, sK);
  } else if (!sm) {
    sH = tH;
    sK = tK;
  }
  for (let i = 0; i < 8; i++) q.tick(dt / 8);
  obTick();
  if (!!alarm !== hangK) {
    hangK = !!alarm;
    post({ hang: hangK });
  }
  cocoaTick(dt);
  gbTick(dt);
  if (knockQ && may("举牌")) window.pet.knock(...knockQ);
  if (doneQ && !alarm && !hug && !dn && mode !== "held" && !busyK && !knockQ) {
    const d = doneQ;
    doneQ = null;
    if (performance.now() - d[2] < 9e4) done(d[0], d[1]);
  }
  jit ^= 1;
  if (work && kind === "write" && mode === "work" && !alarm && !hug && (n - kindT) % 5040 < 4540) {
    const H = q.group.children[1];
    H.rotation.x += jit ? 0.045 : -0.03;
    H.position.y -= jit ? 0.022 : 0;
  }
  q.seat(work && !perched && !hug && !alarm && (!fin || lostOn) && mode !== "held" && mode !== "run" && (kind === "fm" || kind === "read" || kind === "knit") ? { y: -0.155, ll: 1.45, lr: 1.45, ol: 0.1, or: 0.1, x: kind === "fm" ? -0.36 : 0, tilt: kind === "fm" ? -0.24 : 0 } : null);
  q.armless(alarm?.kind === "批准" && mode === "alarm" || !!gbC() || (q.doing === "热可可" || coG) && !!coAt(coF)[0] || mga?.n === "懒腰" && (performance.now() - mga.t) / 1e3 * 12 > 11.5 && (performance.now() - mga.t) / 1e3 * 12 < 41 || !!work && !alarm && !hug && (mode === "work" && (kind !== "fm" || !fm) || mode === "act" && kind === "knit") && !edgeFm(), alarm && mode === "alarm" || work && kind === "fm" && fm?.tuning && mode === "work" && !hug && !edgeFm() ? 1 : -1);
  {
    const y = alarm ? -0.86 : work && !edgeFm() ? perched && (kind === "read" || kind === "write") ? -0.66 : kind === "find" ? -0.58 : kind === "knit" ? side ? -0.4 : -0.3 : -0.46 : -0.8;
    if (y !== lv) {
      lv = y;
      q.ledge({ y });
    }
  }
  alarmTick();
  if (mode === "run") {
    const s = Math.min(dist, dt * 105);
    dist -= s;
    post({ move: s * dirn });
    if (dist <= 0) {
      q.stop();
      mode = "idle";
      wait = 2 + Math.random() * 5;
    }
  } else if (mode === "act") {
    busy -= dt;
    if (busy <= 0) {
      rest();
    }
  } else if (mode === "slap") {
    busy -= dt;
    if (busy <= 0) lie();
  } else if (mode === "prone" && !dn) {
    if (perched) {
      wait -= dt;
      if (wait <= 0) think();
    } else if ((proneT -= dt) <= 0) {
      q.stop();
      act("坐");
    }
  } else if (mode === "idle" && !dn) {
    if (!work && (busyK || knitOn || fmUp()) && performance.now() > hush) refresh();
    if (zzW && !zz) setSleep(true);
    wait -= dt;
    if (!life(dt) && wait <= 0) think();
  }
  const idle = q.free && !hug && mode !== "run" && mode !== "held", lost = performance.now() - seen > 25e3, tx = idle && !lost ? perched && mode === "prone" ? calmX() : want : 0, st = (v) => sm ? v : Math.round(v / 0.07) * 0.07;
  const flat = !perched && (mode === "prone" || mode === "slap");
  if (flat || perched) rot = -0.26;
  else rot += (-0.26 + tx * 0.3 - rot) * E(0.5);
  gY += ((idle ? flat ? tx * 0.42 : perched ? tx * 0.26 : 0.16 + tx * 0.52 : 0) - gY) * E(0.55);
  gN += ((idle && !lost ? flat ? wantN * 0.5 : perched && mode === "prone" ? 0 : wantN : 0) - gN) * E(0.55);
  q.gaze(st(gY), st(gN));
  q.group.rotation.y = q.snap(rot) + q.spin;
  rk += (rock - rk) * E(0.5);
  if (!side) q.group.rotation.z = -rk * 0.1;
  const mgOn = mangaTick(performance.now()), zgK = zigTick(performance.now());
  {
    const s = zgK + (S.children.length && [q.group, q.group.children[0], q.group.children[1], ...q.group.children[0].children].map((o) => [o.position.x, o.position.y, o.position.z, o.quaternion.x, o.quaternion.y, o.quaternion.z, o.scale.y].map((v) => v.toFixed(3)).join()).join("|") + q.mood + edged + side + cv.width + lv + (alarm && mode === "alarm" ? "a" : "") + arms3());
    if (s !== sig || film || onN || gm && gm.p !== gm.a + Math.floor(gm.f / (gbAt()?.[1].tp ? 1 : 3)) && (gm.p = gm.a + Math.floor(gm.f / (gbAt()?.[1].tp ? 1 : 3))) || (still += dt) > 2) {
      sig = s;
      still = 0;
      if (gm && gbC()?.k > 0.5) maskBody(gbC().cv);
      paintQ();
      if (onN && ++onN > 3) {
        onN = 0;
        requestAnimationFrame(() => post({ on: 1 }));
      }
      if (work && (kind === "find" || kind === "agent") || next === "find" || next === "agent" || mga || gm) copy();
    }
  }
  const sq0 = squeeze;
  squeeze += ((hug ? 1 : 0) - squeeze) * E(hug ? 0.6 : 0.75);
  if (squeeze < 0.03) squeeze = 0;
  const tp = (performance.now() - pat) / 1e3, tk = (performance.now() - kiss) / 1e3, ts = (performance.now() - twinkle) / 1e3, te = (performance.now() - gulp) / 1e3, fx = slipSync() || mgOn || coP.length || coW || gm || gbW || popL.length || popW || pokeT || performance.now() - pokeOff < 400 || performance.now() - slT < 1900 || performance.now() - slGaveT < 500 || te < 1 || tp < 1.5 || tk < 2 || ts > -0.2 && ts < 1.1 || work || alarm || performance.now() - alarmEnd < 400 || MKS.length || mkGone || pfL.length || zz || zzEnd || fin || performance.now() - workEnd < 1500;
  zzEnd = zz;
  if (q.said !== said && q.said.length > said.length) talk(q.said, q.line);
  if (q.said !== said || squeeze || sq0 || fx) {
    said = q.said;
    const ps = palmTalk() ? "" : said, pn = ps ? "" : pinT();
    bubble(gb, innerWidth, innerHeight, pn && pn === obOne() && alarm && !seq.length && !hug && mode === "alarm" ? "" : pn || ps, pn || q.line, pn ? pn === obOne() ? 2 : 1 : 0);
    gb.save();
    if (perched) {
      const h0 = fh();
      side ? gb.translate((side > 0 ? 0.36 * h0 : innerWidth - 0.36 * h0) - fw() * 0.5, innerHeight * 0.5 - h0 * 0.55) : gb.translate(0, h0 * 0.2);
    }
    if (squeeze) arms(gb, fw(), fh(), squeeze);
    if (tp < 1.18 && tk > 1.5) patHand(gb, fw(), fh(), tp);
    if (te < 0.6) bite(gb, fw(), fh(), te);
    if (tk < 1.7) hearts(gb, fw(), fh(), tk);
    if (ts > 0 && ts < 1) stars(gb, fw(), fh(), ts);
    gb.restore();
    if (alarm && !seq.length && !hug && mode === "alarm") {
      sign(gb, performance.now());
      if (pn && pn === obOne()) bubble(gb, innerWidth, innerHeight, pn, pn, 2, 1);
    } else {
      if ((work || performance.now() - workEnd < 1500 && workEnd) && !seq.length) smoke(gb, performance.now());
    }
    if (zz && mode === "sleep") zzz(gb, performance.now());
    slipDraw(gb, performance.now());
    finDraw(gb, performance.now());
    pokeDraw(gb, performance.now());
    mkDraw(gb);
    manga(gb, performance.now());
    if (coP.length && coO) puffDraw(gb, fh(), ...coO);
    coW = !!coP.length;
    if (gm && !perched) gbDraw(gb, fh(), eyes(0), eyes(2));
    gbW = !!gm;
    if (popL.length) popDraw(gb, fh());
    popW = !!popL.length;
    if (pfL.length) {
      const n2 = performance.now();
      for (const p of pfL) p.t = (n2 - p.t0) / 83;
      pfL = pfL.filter((p) => p.t < 4);
      popDraw(gb, fh(), pfL);
    }
    if (fm && !work && show() && !perched) mast(gb, performance.now(), fh());
    if (gaW && !gaD) {
      ga.clearRect(0, 0, innerWidth, innerHeight);
      gaW = false;
    }
    gaD = false;
    machine();
    if (atop && work && !alarm && !seq.length) atop(gb);
    if (perched && edged && (work || pokeT || performance.now() - workEnd < 1500) && !alarm) {
      const e = fh() * 0.063 - 2;
      gb.clearRect(...side > 0 ? [0, 0, e, innerHeight] : side < 0 ? [innerWidth - e, 0, e, innerHeight] : [0, innerHeight - e, innerWidth, e]);
    }
    slotDraw(gb);
  }
  shoot(1);
}
let errN = 0, beats = 0;
window.addEventListener("error", (e) => oops(e.error || e.message));
const oops = (e) => {
  if (errN++ < 12) post({ err: String(e && e.stack || e).slice(0, 600) + " | mode " + mode + " alarm " + (alarm ? "有" : "-") + " work " + work + " zz " + zz + " perched " + perched + " side " + side + " dn " + !!dn });
};
(function again() {
  try {
    loop();
  } catch (e) {
    oops(e);
  }
  if (++beats % 8 === 0) post({ alive: 1 });
  setTimeout(again, zz && mode === "sleep" && !seq.length && performance.now() - zzT > 9e3 ? 250 : q.cfg.frames === "不抽" ? 33 : work && kind === "write" ? 80 : Math.max(42, q.step[q.cfg.frames] * 1e3));
})();
post({ ready: 1 });
