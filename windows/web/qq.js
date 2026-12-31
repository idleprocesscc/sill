import { VOWELS } from "./vowels.js";
const mix = (a, b, t) => a + (b - a) * t, clamp = (x, a, b) => Math.max(a, Math.min(b, x)), rad = (d) => d * Math.PI / 180;
const CHOICES = { "eye.kind": ["普通", "眯眯眼", "豆豆眼", "吃惊眼"], "eye.dir": ["竖", "横"], "eye.mood": ["平", "猫", "狗"], "eye.shape": ["圆方", "方", "圆"], "eye.lash": ["矩形", "锯齿", "厚", "飞", "三根", "下睫"], "eye.extras": ["高光", "瞳孔", "眼白"], "brow.shape": ["细", "豆豆", "粗平", "剑眉", "没有"], "brow.knit": ["平", "松", "紧"], "brow.tilt": ["平", "八字", "倒八"], "mouth": ["没有", "×", "-", "^", "o", "大弧", "大坏笑"], "glasses": ["没有", "圆", "方", "半框"], "hat": ["没有", "毛线帽", "圣诞帽", "毛巾"], "hair.top": ["圆", "炸", "鲨鱼鳍", "猫耳", "栗子", "小兰角"], "hair.tie": ["没有", "双包子", "单包子", "双马尾"], "hair.length": ["短", "齐肩", "长", "光头", "头套"], "hair.long": ["直", "水滴", "披风", "两束", "搭肩", "狼尾", "齐锁骨", "齐下巴"], "hair.layers": ["一层", "两层", "三层"], "hair.edge": ["简", "碎"], "hair.shine": ["天使环", "发丝", "两片", "细环", "圆块", "没有"], "hair.dye": ["渐变", "单色", "发尾", "挑染", "内层", "双拼"], "hair.bangs": ["遮左眼", "遮右眼", "齐刘海", "露额", "中分", "盖眼", "斜分", "八字刘海"], "body.ratio": ["大头", "标准", "修长", "豆丁"], "body.shape": ["窄三角", "圆身", "光", "袋"], "head": ["人", "猫", "鸟"], "line.style": ["毛笔", "断线", "均匀"], "line.ink": ["黑", "彩"], "hatTilt": ["歪", "正"], "body.hands": ["圆", "萌袖", "尖", "大手"], "body.legs": ["V", "U", "喇叭", "脚尖", "并腿", "带鞋", "爪", "章鱼"], "outfit.bottom": ["裤子", "裙子"], "outfit.extras": ["条纹", "围巾", "外套", "围裙", "白领子", "扣子"], "beast.ears": ["没有", "狐狸", "大猫耳", "蒲扇耳", "小圆耳", "兔子", "垂耳兔", "大狗耳"], "beast.tail": ["没有", "狐狸尾", "猫尾", "松鼠尾", "狗尾", "兔尾"], "beast.lining": ["跟脸", "跟毛", "跟腮红", "白绒"], "cheek": ["淡", "大圆", "///", "没有"], "frames": ["一拍三", "一拍四", "一拍二", "一拍一", "不抽"], "look": ["原样", "黑白漫画", "老赛璐璐", "原画稿", "PC-98", "Game Boy", "孔版", "默片", "N64", "石化"] };
const DEFAULT = { head: "人", fur: { base: "#8d8a8c", shade: "#8a7f92", patch: null, nose: "#b98a86", line: "#4a3f42" }, eye: { kind: "普通", dir: "竖", mood: "平", shape: "圆方", lash: "矩形", extras: ["高光"], budget: 1, iris: "#eba63c", irisDark: "#9a5518", pupil: "#4a210f", lashColor: "#3a1c14" }, mouth: "没有", glasses: "没有", glassColor: "#4a4550", brow: { shape: "细", knit: "平", tilt: "平" }, hat: "没有", hatColor: "#6f8f7a", hatTilt: "歪", blush: true, cheek: "淡", cheekColor: null, ears: true, beast: { ears: "没有", tail: "没有", color: null, tip: "#fff6ea", lining: "跟脸", inner: null }, hair: { top: "圆", tie: "没有", length: "齐肩", long: "水滴", bangs: "遮左眼", ahoge: true, layers: "一层", edge: "碎", dye: "渐变", shine: "天使环", dyeColor: "#7fb7c9", color: "#fbb592", tip: "#e07f5a", shade: "#c98276" }, body: { ratio: "标准", shape: "窄三角", legs: "V", hands: "圆", chub: 1, limb: 1, belly: 1, long: 1, tum: 1 }, skin: { color: "#ffe9d8", shade: "#e9a88c" }, outfit: { top: "#c8823f", collar: "#dc9b60", bottom: "裤子", bottomColor: "#8d9096", socks: "#4a4038", extras: [], budget: 2, accent: "#f2e6d3", coat: "#5b6b7a", scarf: "#c8402f", ring: null }, line: { style: "毛笔", ink: "彩", width: 1.25 }, frames: "一拍三", look: "原样" };
const deep = (a, b) => {
  const o = { ...a };
  for (const k in b || {}) o[k] = b[k] && typeof b[k] === "object" && !Array.isArray(b[k]) ? deep(a[k] || {}, b[k]) : b[k];
  return o;
};
const SHINES = ["没有", "天使环", "发丝", "两片", "细环", "圆块"];
function resolve(cfg = {}) {
  const c = deep(DEFAULT, cfg), notes = [];
  for (const k in CHOICES) {
    const [a, b] = k.split("."), v = b ? c[a][b] : c[a];
    for (const x of [].concat(v)) if (!CHOICES[k].includes(x)) throw new Error(`${k} 没有「${x}」，可选：${CHOICES[k].join(" / ")}`);
  }
  c.eye.extras = [...new Set(c.eye.extras)];
  if (c.eye.extras.length > c.eye.budget) notes.push(`眼睛加了 ${c.eye.extras.join("、")}，名额只有 ${c.eye.budget} 个：再减一样，或者把 eye.budget 调大`);
  c.outfit.extras = [...new Set(c.outfit.extras)];
  if (c.outfit.extras.length > c.outfit.budget) notes.push(`衣服加了 ${c.outfit.extras.join("、")}，名额只有 ${c.outfit.budget} 个：再减一样`);
  return { cfg: c, notes };
}
function poly(g, p, q = 0) {
  const n = p.length;
  g.beginPath();
  if (!q) {
    p.forEach((v, i) => i ? g.lineTo(...v) : g.moveTo(...v));
    g.closePath();
    return;
  }
  for (let i = 0; i < n; i++) {
    const a = p[(i + n - 1) % n], b = p[i], c = p[(i + 1) % n];
    if (!i) g.moveTo((a[0] + b[0]) / 2, (a[1] + b[1]) / 2);
    const d = Math.min(q, Math.hypot(b[0] - a[0], b[1] - a[1]) / 2, Math.hypot(c[0] - b[0], c[1] - b[1]) / 2);
    g.arcTo(...b, ...c, d);
  }
  g.closePath();
}
function sup(cx, cy, rx, ry, n, tp = 0) {
  const P = [];
  for (let i = 0; i < 64; i++) {
    const a = i / 64 * Math.PI * 2, c = Math.cos(a), s = Math.sin(a), y = Math.sign(s) * Math.abs(s) ** (2 / n), x = Math.sign(c) * Math.abs(c) ** (2 / n);
    P.push([cx + x * rx * (1 - tp * (y + 1) / 2), cy + y * ry]);
  }
  return P;
}
function eyeShape(e) {
  const v = e.dir === "竖", white = e.extras.includes("眼白");
  return { W: v ? 30 : 34, H: v ? 36 : 25, n: { "圆方": 3.3, "方": 4.6, "圆": 2.2 }[e.shape], tp: { "圆方": 0.1, "方": 0.12, "圆": 0.02 }[e.shape], bow: e.shape === "圆" ? 5 : v ? 3 : 1.5, slope: { "平": 0, "猫": -8, "狗": 8 }[e.mood], ext: { "平": 0, "猫": 9, "狗": 5 }[e.mood], k: e.lash === "厚" ? [13, 16] : v ? [10, 12] : [9, 12], white, off: white ? -3 : 0 };
}
function oddEye(g, s, e) {
  const t = { "平": 0, "猫": -9, "狗": 9 }[e.mood];
  g.fillStyle = g.strokeStyle = e.lashColor;
  if (e.kind === "眯眯眼") {
    poly(g, [[-50, 5 - t * 0.5], [-20, -8 - t * 0.2], [16, -9 + t * 0.4], [60, 3 + t * 1.2], [62, 11 + t * 1.2], [16, 2 + t * 0.4], [-19, 3 - t * 0.2], [-48, 14 - t * 0.5]], 8);
    g.fill();
    return;
  }
  if (e.kind === "豆豆眼") {
    poly(g, sup(0, 6, 15, 19, 2.3));
    g.fill();
    g.fillStyle = "#fff";
    if (e.extras.includes("高光")) {
      poly(g, sup(-s * 5, -2, 4.6, 5.4, 2.4));
      g.fill();
    }
    return;
  }
  poly(g, sup(0, 0, 37, 39, 2.25));
  g.fillStyle = "#fffdf9";
  g.fill();
  g.lineWidth = 8;
  g.stroke();
  g.fillStyle = e.irisDark;
  poly(g, sup(-3, 1, 10, 12, 2.3));
  g.fill();
}
const mixH = (a, b, t) => {
  const p = (h) => [16, 8, 0].map((k) => parseInt(h.slice(1), 16) >> k & 255), A = p(a), B = p(b);
  return "rgb(" + A.map((v, i) => Math.round(v + (B[i] - v) * t)).join() + ")";
};
const darkH = (h) => {
  const n = parseInt(h.slice(1), 16);
  return ((n >> 16) * 0.299 + (n >> 8 & 255) * 0.587 + (n & 255) * 0.114) / 255 < 0.42;
};
function petEye(g, s, e, f) {
  const K = e.kind || "普通", dk = darkH(f.eyeOn || f.base);
  if (K === "眯眯眼") {
    g.fillStyle = dk ? e.iris : f.line;
    poly(g, [[-46, 18], [-24, -6], [4, -19], [34, -18], [62, -9], [59, 1], [31, -6], [6, -6], [-16, 5], [-39, 26]], 6);
    g.fill();
    return;
  }
  if (K !== "普通" && !(K === "豆豆眼" && f.cut)) {
    oddEye(g, s, { ...e, lashColor: dk ? e.iris : f.line });
    return;
  }
  if (f.look || f.cut) {
    const K0 = f.cut ?? 5, bean = K === "豆豆眼", c02 = f.lid ?? -40, sl2 = f.slant ?? 0, top2 = (x) => (c02 < -37 ? -70 : c02) + sl2 * x / 30, slit = f.look === "竖", W = bean ? 17 : slit ? K0 > 3 ? 28 : 31 : K0 > 3 ? 30 : 28, H = bean ? 21 : slit ? K0 > 3 ? 31 : 33 : K0 > 3 ? 35 : 32, ink = bean ? dk ? e.iris : f.line : dk && !slit ? "#1c1416" : mixH(e.irisDark, "#1c1416", 0.72);
    const C0 = { 1: [[-0.42, -1], [0.4, -1], [0.96, -0.46], [1, 0.34], [0.5, 1], [-0.44, 1], [-1, 0.4], [-0.96, -0.42]], 2: [[-0.5, -1], [0.56, -0.94], [1, 0.06], [0.52, 1], [-0.5, 1], [-1, 0]], 3: [[-0.62, -0.92], [0.5, -1], [1, -0.34], [0.9, 0.42], [0.22, 1], [-0.52, 0.92], [-1, 0.1]], 4: [[-0.79, -0.84], [0.48, -1], [1, -0.19], [0.67, 0.91], [-0.37, 1], [-1, 0.05]], 5: [[-0.74, -0.86], [0.5, -1], [1, 0.22], [0.64, 0.92], [-0.4, 1], [-1, 0.36]], 6: [[-0.7, -0.88], [0.52, -1], [1, -0.02], [0.62, 0.92], [-0.42, 1], [-1, 0.12]], 7: [[-0.8, -0.84], [0.62, -1], [0.92, 0.46], [0.6, 0.94], [-0.52, 1], [-0.88, 0.56]] }[K0], tl = K0 > 3 && !slit ? f.tilt ?? 0 : (f.tilt ?? 0) * 0.6, C = K0 > 3 ? C0.map(([x, y], i) => i === 1 ? tl > 0 ? [x + 0.42 * tl, y - 0.3 * tl] : [x + 0.5 * tl, y - 0.42 * tl] : i === 0 ? tl > 0 ? [x - 0.06 * tl, y + 0.34 * tl] : [x - 0.16 * tl, y + 0.1 * tl] : [x, y]) : C0, cut = (k, x, y) => C.map(([a2, b2]) => [x + a2 * W * k, y + b2 * H * k]), q = K0 > 3 ? (f.rd ?? 13) * (bean ? 0.6 : 1) : 0.8;
    const half = (P, g_) => P.flatMap((a2, i) => {
      const b2 = P[(i + 1) % P.length], u = g_(a2), v = g_(b2), m = u / (u - v);
      return [...u >= 0 ? [a2] : [], ...u >= 0 !== v >= 0 ? [[a2[0] + (b2[0] - a2[0]) * m, a2[1] + (b2[1] - a2[1]) * m]] : []];
    });
    g.save();
    poly(g, [[-70, top2(-70)], [70, top2(70)], [70, 60], [-70, 60]]);
    g.clip();
    poly(g, K0 > 3 && !bean ? half(C.map(([x, y]) => [x * W, y * H]), ([x, y]) => y - top2(x)) : cut(1, 0, bean ? 5 : 0), q);
    g.clip();
    g.fillStyle = bean ? ink : e.iris;
    g.fillRect(-70, -70, 140, 140);
    g.fillStyle = ink;
    if (!bean) {
      if (slit) poly(g, K0 > 4 ? [[1, -40], [10, 2], [-1, 40], [-10, -2]] : [[0, -32], [9, -7], [8, 9], [0, 32], [-9, 8], [-8, -8]], K0 > 4 ? 2 : 0);
      else if (K0 > 3) {
        g.fillStyle = mixH(e.irisDark, "#1c1416", dk ? 0.1 : f.deep ?? 0.6);
        {
          const area = (P) => Math.abs(P.reduce((t, a2, i) => {
            const b2 = P[(i + 1) % P.length];
            return t + a2[0] * b2[1] - b2[0] * a2[1];
          }, 0)) / 2, V = half(C.map(([x, y]) => [x * W, y * H]), ([x, y]) => y - top2(x)), all = area(V), sk = (f.skew ?? -0.12) * H / W;
          let lo = -H, hi = H;
          for (let i = 0; i < 14; i++) {
            const m = (lo + hi) / 2;
            area(half(V, ([x, y]) => y - m - sk * x)) > all * (f.lite ?? 0.3) ? lo = m : hi = m;
          }
          poly(g, [[-70, -70], [70, -70], [70, lo + sk * 70], [-70, lo - sk * 70]]);
        }
      } else poly(g, cut(dk ? 0.8 : 0.92, 0, dk ? -4 : -6.5), q);
      g.fill();
    }
    let hx = -s * W * 0.36;
    const a = W * (bean ? 0.3 : 0.26), b = H * (bean ? 0.27 : 0.24), rim = (x) => {
      const [A2, B2, D] = [C[0], C[1], C[2]].map(([u, v]) => [u * W, v * H]), [P, Q] = x < B2[0] ? [A2, B2] : [B2, D];
      return P[1] + (Q[1] - P[1]) * (x - P[0]) / (Q[0] - P[0] || 1);
    }, hy = (K0 > 3 && tl < 0 && !bean ? Math.max(-H * 0.4 - H * 0.1 * tl, c02 + H * 0.34) : Math.max(-H * 0.4, top2(hx) + H * 0.34)) + (bean ? 5 : 0);
    if (K0 > 3 && !bean) for (let i = 0; i < 24 && Math.max(rim(hx - a), rim(hx + a)) + b * 1.15 > hy && hx > -W * 0.5; i++) hx -= 1.5;
    g.fillStyle = "#fff";
    poly(g, (K0 === 4 && !bean ? [[-0.95, -0.85], [0.45, -1], [1, 0.15], [0, 1], [-1, 0.7]] : [[-0.7, -1], [1, -0.7], [0.75, 1], [-1, 0.6]]).map(([x, y]) => [hx + s * x * a, hy + y * b]), K0 > 3 ? q * 0.4 : q);
    g.fill();
    g.restore();
    return;
  }
  const wide = e.dir === "横", w = wide ? 40 : 35, h = wide ? 33 : e.shape === "圆" ? 37 : 40, nn = { "圆": 2.15, "圆方": 3.4, "方": 5.2 }[e.shape] || 3.4, c0 = f.lid ?? -20, sl = f.slant ?? 0, px = (n) => [16, 8, 0].map((b) => parseInt(e[n].slice(1), 16) >> b & 255), A = px("iris"), B = px("irisDark"), top = (x) => c0 + sl * x / w, band = (q) => [[-60, -60], [60, -60], [60, top(60) + q], [-60, top(-60) + q]];
  g.save();
  poly(g, [[-60, top(-60)], [60, top(60)], [60, 60], [-60, 60]]);
  g.clip();
  poly(g, sup(0, 0, w, h, nn));
  g.clip();
  g.fillStyle = e.iris;
  g.fillRect(-60, -60, 120, 120);
  g.fillStyle = "rgb(" + A.map((a, i) => Math.round(a + (B[i] - a) * 0.46)).join() + ")";
  poly(g, band(c0 < -36 ? 30 : (40 - c0) * 0.3));
  g.fill();
  const pw = w * 0.4, y0 = Math.max(-20, c0 + 6);
  g.fillStyle = e.irisDark;
  if (e.shape === "圆") poly(g, sup(0, (y0 + 20) / 2, pw * 1.02, (20 - y0) / 2, 2.4));
  else poly(g, [[-pw, y0], [pw, y0], [pw, 20], [-pw, 20]], 5);
  g.fill();
  g.fillStyle = "#fff";
  poly(g, sup(-s * w * 0.42, Math.max(-17, top(-s * w * 0.42) + 11), w * 0.2, h * 0.17, 3.2));
  g.fill();
  g.restore();
}
function drawEye(g, s, e) {
  if (e.kind && e.kind !== "普通") return oddEye(g, s, e);
  const o = eyeShape(e), has = (x) => e.extras.includes(x), sl = o.slope, X = o.white ? 1.36 : 1.13;
  const top = (t) => [mix(-o.W, o.W, t) * X, -o.H + 4 * o.bow * (t - 0.5) ** 2 + sl * (t - 0.5)], up = [], dn = [];
  for (let i = 0; i <= 16; i++) {
    const t = i / 16, [x, y] = top(t);
    up.push([x, y - mix(o.k[0], o.k[1], t)]);
    dn.push([x, y + 1]);
  }
  g.save();
  poly(g, [...dn, [90, 80], [-90, 80]]);
  g.clip();
  if (o.white) {
    g.fillStyle = "#fffaf5";
    poly(g, [...dn, [o.W * 1.28, o.H * 0.2], [o.W * 0.92, o.H * 0.98], [-o.W * 0.92, o.H * 0.98], [-o.W * 1.28, o.H * 0.2]], 8);
    g.fill();
  }
  const k = o.white ? 0.86 : 1, ih = o.H * 1.12, iy = o.H * (o.white ? 0.9 : 1) - ih + 2;
  poly(g, sup(o.off, iy, o.W * k, ih, o.n, o.tp));
  g.fillStyle = e.iris;
  g.fill();
  g.save();
  g.clip();
  g.fillStyle = e.irisDark;
  poly(g, [[-90, -90], [90, -90], [90, sl * 0.4], [-90, -sl * 0.4]]);
  g.fill();
  if (has("瞳孔")) {
    g.fillStyle = e.pupil;
    poly(g, sup(o.off, -o.H * 0.08, o.W * 0.36, o.H * 0.46, 3.2));
    g.fill();
  }
  if (has("高光")) {
    g.fillStyle = "#fff";
    poly(g, sup(o.off - s * o.W * 0.42, -o.H * 0.4, o.W * 0.24, o.H * 0.22, 3.2));
    g.fill();
  }
  g.restore();
  g.restore();
  const [ex, ey] = dn.at(-1), h = o.k[1], P = [...up];
  g.fillStyle = g.strokeStyle = e.lashColor;
  if (e.lash === "锯齿") P.push([ex + 11, ey - h - 3], [ex + 3, ey - h * 0.45], [ex + 11, ey], [ex + 1, ey + 3]);
  else if (e.lash === "飞") P.push([ex + 30, ey - h - 20], [ex + 7, ey + 4]);
  else if (e.lash === "三根") P.push([ex + 15, ey - h - 22], [ex + 9, ey - h - 1], [ex + 31, ey - h - 9], [ex + 9, ey - 1], [ex + 25, ey + 7], [ex - 2, ey + 4]);
  else if (e.mood === "猫") P.push([ex + o.ext, ey - h - 6], [ex + 2, ey + 2]);
  else if (e.mood === "狗") P.push([ex + o.ext, ey - h + 5], [ex + o.ext, ey + 6], [ex, ey + 3]);
  P.push(...dn.reverse());
  poly(g, P);
  g.fill();
  g.lineJoin = "round";
  g.lineWidth = 2.5;
  g.stroke();
  if (e.lash === "下睫") {
    poly(g, [[o.W * 0.8, o.H - 12], [o.W * 0.98, o.H - 19], [o.W * 1.5, o.H - 7]]);
    g.fill();
    poly(g, [[o.W * 0.52, o.H - 3], [o.W * 0.8, o.H - 9], [o.W * 1.16, o.H + 9]]);
    g.fill();
  }
}
const TALK = { "啊": { o: [[-24, -20], [24, -20], [19, 4], [9, 15], [-9, 15], [-19, 4]], tongue: [0, 16, 16, 11] }, "小": { o: [[-10, -9], [10, -9], [8, 2], [0, 6], [-8, 2]] }, "哦": { o: sup(0, -2, 13, 16, 2.3), q: 0, tongue: [0, 15, 10, 8] }, "呜": { o: sup(0, 0, 7, 8, 2.3), q: 0 }, "咦": { o: [[-25, -10], [25, -10], [18, 7], [-18, 7]], teeth: -2 }, "诶": { o: [[-19, -12], [19, -12], [12, 8], [-12, 8]], tongue: [0, 11, 12, 8] }, "嗯": { dy: 4, l: [[-10, 0], [10, 0]] }, "猫": { dy: 3, l: [[-25, -8], [-13, 6], [0, -7], [13, 6], [25, -8]] }, "波浪": { dy: 7, l: [[-27, 2], [-18, -5], [-9, 3], [0, -5], [9, 3], [18, -5], [27, 2]] }, "虎牙": { o: [[-24, -18], [24, -18], [17, 6], [0, 14], [-17, 6]], fang: [[8, -18], [18, -18], [13, -5]] }, "吐舌": { l: [[-22, -8], [22, -8]], lick: [[-2, -8], [17, -8], [17, 9], [12, 15], [3, 15], [-2, 9]] }, "嘟": { l: [[-8, -15], [9, -8], [-3, 0], [9, 8], [-8, 15]] }, "大嘟": { l: [[-14, -24], [16, -13], [-5, 0], [16, 13], [-14, 24]] }, "坏笑": { l: [[-22, 0], [-5, 7], [11, 3], [25, -12]] } };
const SAY = {}, OWN = { "喵": "猫", "嗷": "虎牙", "略": "吐舌", "啾": "嘟", "亲": "嘟", "呜": "波浪", "哼": "坏笑" }, NUM = "零一二三四五六七八九";
for (const k in VOWELS) for (const ch of VOWELS[k]) SAY[ch] = k;
function mouths(ch) {
  if (OWN[ch]) return [[3, OWN[ch]]];
  if (/[0-9]/.test(ch)) ch = NUM[+ch];
  const k = [...SAY[ch] || "啊小"], lip = k.length === 3 ? [[1, k.shift()]] : [];
  return [...lip, [2, k[0]], ...lip.length && k[1] === "小" ? [] : [[1, k[1]]]];
}
const EN = [[/^(igh|i(?=[^aeiou]e$))/, "啊咦"], [/^(oo|ew|ue|ou(?=$|r|th))/, "呜小"], [/^(ee|ea|ie|ey$)/, "咦小"], [/^(ai|ay|ei|a(?=[^aeiou]e$))/, "诶咦"], [/^(ow|ou)/, "啊哦"], [/^(oa|o$|o(?=[^aeiouv]e$))/, "哦呜"], [/^(au|aw|a|u(?!se$))/, "啊小"], [/^(o(?=ve))/, "啊小"], [/^(oi|oy)/, "哦咦"], [/^o/, "哦小"], [/^u/, "呜小"], [/^e/, "诶小"], [/^[iy]/, "咦小"]];
function mouthsEN(word) {
  const w = word.toLowerCase(), A = [], own = { i: "啊咦", "i'm": "啊咦嗯", my: "嗯啊咦", you: "呜小", the: "诶小", me: "嗯咦小", hi: "啊咦", we: "呜咦", be: "嗯咦小", he: "咦小", she: "咦小" }[w];
  if (own) {
    [...own].forEach((k, i) => A.push([i && k !== "嗯" ? 2 : 1, k, Math.min(w.length, i + 1)]));
    A.at(-1)[2] = w.length;
    return A;
  }
  for (let i = 0; i < w.length; ) {
    const r = w.slice(i);
    if (r === "e" && A.length) break;
    if (/^[mbp]/.test(r)) {
      A.push([1, "嗯", ++i]);
      continue;
    }
    if (/^[fv]/.test(r)) {
      A.push([1, "咦", ++i]);
      continue;
    }
    if (/^w/.test(r)) {
      A.push([1, "呜", ++i]);
      continue;
    }
    const e = /^y(?=[aeiou])/.test(r) ? null : r === "y" && !A.some((q) => q[0] > 1) ? [/^y/, "啊咦"] : EN.find(([x]) => x.test(r));
    if (!e) {
      i++;
      continue;
    }
    i += r.match(e[0])[0].length;
    A.push([2, e[1][0], i], [1, e[1][1], i]);
  }
  if (!A.length) A.push([2, "小", w.length]);
  A.at(-1)[2] = w.length;
  return A;
}
function drawTalk(g, k) {
  const M = TALK[k];
  if (!M) throw new Error("口型可选：" + Object.keys(TALK).join(" / "));
  g.lineWidth = 5;
  g.translate(0, M.dy || 0);
  const pink = "#ef8a76";
  if (M.lick) {
    poly(g, M.lick, 5);
    g.fillStyle = pink;
    g.fill();
    g.stroke();
  }
  if (M.l) {
    g.lineWidth = 6;
    g.beginPath();
    M.l.forEach((p, i) => i ? g.lineTo(...p) : g.moveTo(...p));
    g.stroke();
    return;
  }
  const q = M.q ?? 5;
  poly(g, M.o, q);
  g.fillStyle = "#8e3327";
  g.fill();
  g.save();
  g.clip();
  if (M.tongue) {
    g.fillStyle = pink;
    poly(g, sup(...M.tongue, 2.4));
    g.fill();
  }
  g.fillStyle = "#fffaf5";
  if (M.teeth !== void 0) g.fillRect(-60, -60, 120, 60 + M.teeth);
  if (M.fang) {
    poly(g, M.fang);
    g.fill();
  }
  g.restore();
  poly(g, M.o, q);
  g.stroke();
}
const inInk = (f, x, y, z) => {
  let best = 1, k = 0;
  (f.drops || []).slice(0, 8).forEach((d, i) => {
    if (!d?.[4]) return;
    let [px, py, pz] = [x - d[0], y - d[1], z - d[2]];
    const s = i + d[3] * 7, a = s * 2.4;
    let c = Math.cos(a), w = Math.sin(a);
    [px, pz] = [px * c - pz * w, px * w + pz * c];
    c = Math.cos(s);
    w = Math.sin(s);
    [px, py] = [px * c - py * w, px * w + py * c];
    [px, py, pz] = [px, py, pz].map(Math.abs);
    const q = Math.max(px * 0.526 + py * 0.851, py * 0.526 + pz * 0.851, px * 0.851 + pz * 0.526) / d[3];
    if (q < best) {
      best = q;
      k = d[4];
    }
  });
  return k === 1 && darkH(f.mark || "#4a3c3c");
};
const NOSE = { "倒三角": [[-20, -7], [20, -7], [0, 13]], "圆": sup(0, 0, 15, 12, 2.2), "心形": (() => {
  const P = [];
  for (let i = 0; i < 48; i++) {
    const t = i / 48 * Math.PI * 2;
    P.push([16 * Math.sin(t) ** 3 * 1.05, -(13 * Math.cos(t) - 5 * Math.cos(2 * t) - 2 * Math.cos(3 * t) - Math.cos(4 * t)) * 0.85 - 2]);
  }
  return P;
})(), "宽扁": [[-24, -6], [24, -6], [19, 6], [-19, 6]], "亮豆": sup(0, 1, 17, 13, 2.6), "Y鼻": [[-18, -8], [18, -8], [4, 8], [-4, 8]] };
const shadeH = (h, k) => "#" + [1, 3, 5].map((i) => Math.min(255, Math.round(parseInt(h.slice(i, i + 2), 16) * k)).toString(16).padStart(2, "0")).join("");
function drawNose(g, kind, col, x, y, k = 1) {
  const P = NOSE[kind];
  if (!P) throw new Error("鼻头可选：" + Object.keys(NOSE).join(" / "));
  const q = kind === "倒三角" || kind === "Y鼻" || kind === "宽扁" ? 6 : 0, dk = darkH(col);
  g.save();
  g.translate(x, y);
  g.scale(k, k);
  poly(g, P, q);
  g.fillStyle = col;
  g.fill();
  g.save();
  g.clip();
  g.fillStyle = shadeH(col, dk ? 0.62 : 0.8);
  g.beginPath();
  g.rect(-40, kind === "宽扁" ? 1 : 3, 80, 40);
  g.fill();
  g.fillStyle = dk ? "#8c7c7e" : shadeH(col, 1.25);
  g.globalAlpha = dk ? 0.75 : 0.9;
  if (kind === "亮豆") {
    poly(g, sup(-4, -5, 8, 3.4, 2.2));
    g.fill();
    g.globalAlpha = 1;
    g.fillStyle = "#fffaf5";
    poly(g, sup(7, -6, 2.6, 2.6, 2));
    g.fill();
  } else {
    poly(g, sup(kind === "宽扁" ? -9 : -5, kind === "心形" ? -6 : -3, kind === "宽扁" ? 5 : 4.2, 2.6, 2));
    g.fill();
  }
  g.restore();
  g.globalAlpha = 1;
  g.save();
  g.beginPath();
  g.moveTo(-60, -60);
  g.lineTo(2, -60);
  g.lineTo(2, -1);
  g.lineTo(60, -1);
  g.lineTo(60, 60);
  g.lineTo(-60, 60);
  g.closePath();
  g.clip();
  g.strokeStyle = shadeH(col, dk ? 0.45 : 0.5);
  g.lineWidth = 3.2;
  poly(g, P, q);
  g.stroke();
  g.restore();
  if (kind === "Y鼻") {
    g.strokeStyle = shadeH(col, dk ? 0.45 : 0.5);
    g.lineWidth = 3.2;
    g.beginPath();
    g.moveTo(0, 8);
    g.lineTo(0, 19);
    g.stroke();
  }
  g.restore();
}
const patchPoly = (fu) => {
  const mir = (P) => [...P, ...P.slice().reverse().map(([x, y]) => [-x, y])];
  return [mir(fu.mask === "腮" ? [[0, -0.5], [0.1, -0.46], [0.22, -0.4], [0.4, -0.4], [0.58, -0.33], [0.74, -0.18], [0.855, -0.17], [0.885, -0.3], [0.8, -0.52], [0.62, -0.95]].map(([x, y]) => [x, y + ((fu.eyeY ?? -0.06) + 0.06) * 0.6]) : fu.mask === "嘴套" ? [[0, -0.22], [0.13, -0.24], [0.27, -0.36], [0.46, -0.4], [0.66, -0.34], [0.8, -0.27], [0.86, -0.36], [0.78, -0.55], [0.62, -0.95]] : fu.mask === "嘴" ? [[0, -0.3], [0.22, -0.32], [0.34, -0.46], [0.34, -0.95]] : [[0, 0.13], [0.12, -0.16], [0.4, -0.4], [0.4, -0.95]]), fu.mask === "鼻梁" || !fu.mask ? 8 : 16];
};
function muzzleLayer(c) {
  const cv = document.createElement("canvas"), px = c.facePx || 1024, fu = c.fur;
  cv.width = cv.height = px;
  const g = cv.getContext("2d");
  g.scale(px / 512, px / 512);
  g.translate(256, 256);
  g.scale(1 / 1.85, 1 / 1.85);
  g.translate(-256, -256);
  if (fu.patch) {
    const [P, q] = patchPoly(fu);
    poly(g, P.map(([x, y]) => [256 + x * 256, 256 - y * 256]), q);
    g.fillStyle = fu.patch;
    g.fill();
  }
  return cv;
}
function noseLayer(c) {
  const cv = document.createElement("canvas"), px = c.facePx || 1024, fu = c.fur;
  cv.width = cv.height = px;
  const g = cv.getContext("2d");
  g.scale(px / 512, px / 512);
  g.translate(256, 256);
  g.scale(1 / 1.85, 1 / 1.85);
  g.translate(-256, -256);
  g.lineCap = g.lineJoin = "round";
  drawNose(g, fu.noseKind, fu.nose || "#2e2426", 256, 256 - (fu.noseY ?? -0.29) * 256, (fu.noseK || 1) * 2.1);
  return cv;
}
const COAT = { "八字": (ex, ey, t, k, n) => {
  const p = [[0, 0.37], [ex - 0.17, ey + 0.13], [ex - 0.05, ey - 0.14], [ex + 0.2, ey - 0.2], [k[0] + 0.1, ey - 0.13], [1.4, ey - 0.1], [1.4, 1.9], [0, 1.9]];
  return [p, p];
}, "小八字": (ex, ey, t, k, n) => {
  const p = [[0, 0.42], [ex - 0.09, ey + 0.2], [ex + 0.17, ey + 0.13], [k[0] + 0.1, ey + 0.02], [1.4, ey], [1.4, 1.9], [0, 1.9]];
  return [p, p];
}, "眼罩": (ex, ey, t, k, n) => {
  const p = [[n[0] - 0.13, n[1] + 0.3], [n[0] - 0.13, n[1] - 0.16], [ex - 0.21, ey + 0.1], [ex - 0.15, ey - 0.15], [ex + 0.08, ey - 0.23], [ex + 0.29, ey - 0.12], [k[0] + 0.1, ey + 0.1], [1.4, 0.2], [1.4, 1.9], [n[0], 1.9]], e = [[n[0] + 0.02, n[1] + 0.3], [n[0] + 0.02, n[1] - 0.04], [n[0] + 0.24, n[1] - 0.22], [k[0] + 0.1, n[1] - 0.3], [1.4, 0.2], [1.4, 1.9], [n[0], 1.9]];
  return [e, p];
}, "半脸": (ex, ey, t, k, n) => {
  const p = [[-0.04, 1.9], [-0.04, ey + 0.16], [0.07, ey - 0.16], [0.06, -0.34], [0.24, -0.43], [0.52, -1.1], [1.4, -1.1], [1.4, 1.9]], e = [[n[0] + 0.02, n[1] + 0.3], [n[0] + 0.02, n[1] - 0.04], [n[0] + 0.24, n[1] - 0.22], [k[0] + 0.1, n[1] - 0.3], [1.4, 0.2], [1.4, 1.9], [n[0], 1.9]];
  return [e, p];
}, "耳朵": (ex, ey, t, k, n) => {
  const e = [[n[0] + 0.02, n[1] + 0.3], [n[0] + 0.02, n[1] - 0.04], [n[0] + 0.24, n[1] - 0.22], [k[0] + 0.1, n[1] - 0.3], [1.4, 0.2], [1.4, 1.9], [n[0], 1.9]];
  return [e, e];
}, "一只耳": (ex, ey, t, k, n) => [null, [[n[0] - 0.1, n[1] + 0.3], [n[0] - 0.1, n[1] - 0.1], [n[0] + 0.16, n[1] - 0.31], [k[0] - 0.18, n[1] - 0.36], [k[0] + 0.1, n[1] - 0.52], [1.4, 0], [1.4, 1.9], [n[0], 1.9]]], "刘海": (ex, ey, t, k, n) => {
  const p = [[0, 0.2], [0.13, 0.27], [0.27, 0.15], [0.45, 0.25], [0.62, 0.13], [k[0] + 0.1, 0.2], [1.4, 0.2], [1.4, 1.9], [0, 1.9]];
  return [p, p];
}, "偏分": (ex, ey, t, k, n) => {
  const p = [[-0.16, 1.9], [-0.16, 0.4], [0.06, 0.27], [ex - 0.12, ey + 0.12], [ex + 0.02, ey - 0.17], [ex + 0.26, ey - 0.22], [k[0] + 0.1, ey - 0.15], [1.4, -0.2], [1.4, 1.9]], e = [[0.15, 1.9], [0.15, 0.42], [0.32, 0.25], [0.55, 0.2], [k[0] + 0.1, 0.05], [1.4, 0], [1.4, 1.9]];
  return [e, p];
} };
function drawCoat(c) {
  const cv = document.createElement("canvas"), px = 512, fu = c.fur, e = c.eye;
  cv.width = cv.height = px;
  const g = cv.getContext("2d");
  g.translate(256, 256);
  g.scale(1 / 1.85, 1 / 1.85);
  g.translate(-256, -256);
  const V = fu.poly || CATS["原稿"], [A, B] = COAT[fu.coat.f](e.gap ?? 0.42, fu.eyeY ?? -0.16, V[3], V[2], V[4]), S = fu.coat.s || 1, C = [0, fu.mark || "#4a3c3c", fu.mark2 || "#dd8f4e"], fill = (P, col) => {
    poly(g, P.map(([x, y]) => [256 + x * 256, 256 - y * 256]), 9);
    g.fillStyle = col;
    g.fill();
  };
  if (A) fill(A.map(([x, y]) => [-S * x, y]), C[fu.coat.a || 1]);
  if (B) fill(B.map(([x, y]) => [S * x, y]), C[fu.coat.b || 1]);
  return cv;
}
function drawMarks(c) {
  const fu = c.fur, e = c.eye, M = fu.marks || [];
  if (!M.length) return null;
  const cv = document.createElement("canvas"), px = 1024;
  cv.width = cv.height = px;
  const g = cv.getContext("2d");
  g.scale(px / 512, px / 512);
  g.translate(256, 256);
  g.scale(1 / 1.85, 1 / 1.85);
  g.translate(-256, -256);
  g.lineCap = g.lineJoin = "round";
  const at = (P) => P.map(([x, y]) => [256 + x * 256, 256 - y * 256]), fill = (P, col, q = 6) => {
    poly(g, at(P), q);
    g.fillStyle = col;
    g.fill();
  }, mir = (P) => [...P, ...P.slice().reverse().map(([x, y]) => [-x, y])], m1 = fu.mark || "#4a3c3c", m2 = fu.mark2 || "#dd8f4e";
  if (M.includes("三花") && !fu.drops) {
    fill([[0.08, 1], [1.3, 1.8], [1.3, 0.12], [0.72, -0.02], [0.4, 0.1], [0.16, 0.3]], m2, 10);
    fill([[-0.1, 0.9], [-1.3, 1.8], [-1.3, 0.3], [-0.7, 0.2], [-0.36, 0.34]], m1, 10);
  }
  if (M.includes("奶牛") && !fu.drops) fill([[-0.06, 1], [-1.3, 1.8], [-1.3, -0.12], [-0.8, -0.26], [-0.36, -0.24], [-0.13, -0.02], [-0.1, 0.34]], m1, 10);
  if (M.includes("半脸")) fill([[0, 2], [1.4, 2], [1.4, -1.2], [0, -1.2]], m1, 0);
  if (M.includes("暹罗")) fill(mir({ 1: [[0, 0.12], [0.12, -0.14], [0.3, -0.32], [0.36, -0.52], [0.3, -0.95]], 2: [[0, 0.02], [0.13, -0.1], [0.24, -0.28], [0.28, -0.44], [0.16, -0.58], [0, -0.6]], 3: [[0, -0.14], [0.16, -0.18], [0.3, -0.32], [0.32, -0.5], [0.26, -0.95]] }[fu.sia || 1]), m1, 16);
  if (M.includes("眼圈")) for (const q of [-1, 1]) {
    const X = q * (e.gap ?? 0.34), Y = fu.eyeY ?? -0.16;
    fill([[X - q * 0.11, Y + 0.15], [X + q * 0.05, Y + 0.17], [X + q * 0.17, Y + 0.07], [X + q * 0.25, Y - 0.1], [X + q * 0.23, Y - 0.23], [X + q * 0.1, Y - 0.27], [X - q * 0.05, Y - 0.2], [X - q * 0.14, Y - 0.03]], m1, 18);
  }
  if (M.includes("虎斑")) {
    fill([[-0.045, 0.62], [0.045, 0.62], [0.022, 0.2], [-0.022, 0.2]], m1, 2);
    for (const q of [-1, 1]) {
      fill([[q * 0.13, 0.6], [q * 0.21, 0.6], [q * 0.165, 0.28], [q * 0.135, 0.27]], m1, 2);
      fill([[q * 1.2, 0.06], [q * 0.66, -0.015], [q * 1.2, -0.05]], m1, 2);
      fill([[q * 1.2, -0.13], [q * 0.7, -0.165], [q * 1.2, -0.24]], m1, 2);
    }
  }
  if (M.includes("额心")) fill([[0, 0.4], [0.065, 0.24], [0, 0.06], [-0.065, 0.24]], fu.patch || "#fbf6f0", 2);
  return cv;
}
function drawFace(c, kind) {
  if (kind[0] === "糊") {
    const a = drawFace(c, "n"), o2 = document.createElement("canvas"), w = o2.width = o2.height = a.width, g2 = o2.getContext("2d");
    const K = Array.from({ length: 19 }, (_, i) => (i - 9) * 0.03);
    K.forEach((r, i) => {
      g2.globalAlpha = 1 / (i + 1);
      g2.save();
      g2.translate(w / 2, w * 1.15);
      g2.rotate(r + (kind[1] === "2" ? 0.1 : -0.1));
      g2.translate(-w / 2, -w * 1.15);
      g2.drawImage(a, 0, 0);
      g2.restore();
    });
    return o2;
  }
  let mk = "", ex_ = 0, ey_ = 0;
  if (kind[0] === "瞟") {
    [ex_, ey_] = kind.slice(1).split(",").map(Number);
    kind = "n";
  }
  if (/^[MXH]:/.test(kind)) {
    mk = kind.slice(2);
    kind = { M: "blink", X: "x", H: "happy" }[kind[0]];
  }
  const cv = document.createElement("canvas");
  const px = c.facePx || 1024;
  cv.width = cv.height = px;
  const g = cv.getContext("2d");
  g.scale(px / 512, px / 512);
  if (c.head !== "人") {
    g.translate(256, 256);
    g.scale(1 / 1.85, 1 / 1.85);
    g.translate(-256, -256);
  }
  g.lineCap = g.lineJoin = "round";
  const e = c.eye, o = eyeShape(e), R = c.head !== "人" ? { ...RATIO[c.body.ratio], hx: 0.99, hy: 0.99 } : RATIO[c.body.ratio];
  const pet = c.head !== "人", cat = c.head === "猫", fu = c.fur, eyeY = cat ? fu.eyeY ?? -0.16 : pet ? -0.2 : -0.255, eyeX = e.gap ?? 0.42, mouthY = cat ? -0.5 : -0.585;
  if (pet) {
    const at = (P) => P.map(([x, y]) => [256 + x * 256, 256 - y * 256]), fill = (P, col, q = 6) => {
      poly(g, at(P), q);
      g.fillStyle = col;
      g.fill();
    }, mir = (P) => [...P, ...P.slice().reverse().map(([x, y]) => [-x, y])];
    if (cat) {
      const [, , k, t, n] = fu.poly || CATS["原稿"], L = (a2, b2, u) => [a2[0] + (b2[0] - a2[0]) * u, a2[1] + (b2[1] - a2[1]) * u], [e1, e2] = earBow(fu.poly || CATS["原稿"], fu.bow ?? 0.06), m2 = L(k, n, 0.5), ct = L(L(t, k, 0.42), L(t, n, 0.42), 0.5), IN = (p) => L(p, ct, 0.2), iw = fu.inw ?? 0, a = L(t, k, 0.72 + 0.12 * iw), b = L(t, n, 0.88 + 0.1 * iw), I = [IN(L(t, ct, 0.06 + 0.3 * iw)), IN(L(e1, k, 0.22 * iw)), IN(a), IN(b), IN(L(e2, ct, 0.1 * iw))];
      if (!fu.flop) for (const q of [-1, 1]) fill(I.map(([x, y]) => [q * x, y]), fu.inner || "#c4a3a0", 5);
      if (fu.patch && !fu.noseKind) {
        const [P, q] = patchPoly(fu);
        fill(P, fu.patch, q);
      }
      if (fu.noseKind) {
      } else if (fu.nose) fill([[-0.07, -0.325], [0.07, -0.325], [0, -0.395]], fu.nose, 2);
    } else {
      fill(mir([[0, -0.24], [0.13, -0.2], [0.16, -0.02], [0.3, 0.1], [0.5, 0.09], [0.64, -0.04], [0.74, -0.24], [0.98, -0.34], [0.98, -0.75], [0, -0.75]]), fu.patch || "#ece7d3", 10);
      fill(mir([[0, 1.02], [0.17, 1.02], [0.15, 0.6], [0.09, 0.38], [0, 0.3]]), fu.crown || "#f5c531", 4);
      for (const q of [-1, 1]) fill([[q * 0.17, 1.02], [q * 0.36, 1.02], [q * 0.31, 0.6], [q * 0.2, 0.34], [q * 0.07, 0.25], [q * 0.095, 0.38], [q * 0.155, 0.6]], "#26221f", 4);
    }
  }
  const m1_ = fu?.mark || "#4a3c3c";
  for (const s of [-1, 1]) {
    const ink_ = cat && fu.coat ? (() => {
      const V = fu.poly || CATS["原稿"], Q = COAT[fu.coat.f]?.(eyeX, eyeY, V[3], V[2], V[4]), S = fu.coat.s || 1, P = Q && (s * S > 0 ? Q[1] : Q[0]);
      if (!P || (s * S > 0 ? fu.coat.b : fu.coat.a) === 2) return false;
      let hit = false;
      for (let i = 0, j = P.length - 1; i < P.length; j = i++) {
        const [x1, y1] = P[i], [x2, y2] = P[j];
        if (y1 > eyeY !== y2 > eyeY && eyeX < (x2 - x1) * (eyeY - y1) / (y2 - y1) + x1) hit = !hit;
      }
      return hit && darkH(m1_);
    })() : cat && fu.drops && inInk(fu, s * eyeX * 0.95, 1.3 + eyeY * 0.95, 0.58), fE = ink_ ? { ...fu, eyeOn: fu.mark || "#4a3c3c" } : fu;
    g.save();
    g.translate(256 + (s * eyeX + ex_) * 256, 256 - (eyeY + ey_) * 256);
    g.scale(s * 1.36 / R.hx, 1.36 / R.hy);
    const dx = (eyeX - 0.42) * 256 * R.hx / 1.36 * 0.75;
    g.translate(-dx, 0);
    if (pet && kind[0] !== "空") {
    } else if (kind[0] === "空") {
      const n = parseInt(c.skin.color.slice(1), 16), dk = ((n >> 16) * 0.299 + (n >> 8 & 255) * 0.587 + (n & 255) * 0.114) / 255 < 0.56;
      g.strokeStyle = dk ? "#fff" : "#14100f";
      g.lineWidth = 5;
      for (const k of [-1, 0, 1]) {
        g.beginPath();
        g.moveTo(38 + k * 12 + 5, o.H + 1);
        g.lineTo(38 + k * 12 - 5, o.H + 18);
        g.stroke();
      }
    } else if (c.blush && c.cheek === "大圆") {
      g.globalAlpha = 0.92;
      g.fillStyle = c.cheekColor || (kind === "happy" || kind === "x" ? "#ff8f9e" : "#ffa6b0");
      poly(g, sup(64, o.H + 18, 47, 45, 2.15));
      g.fill();
      g.globalAlpha = 1;
    } else if (c.blush && c.cheek === "///") {
      g.strokeStyle = c.cheekColor || (kind === "happy" || kind === "x" ? "#e85442" : "#ee705a");
      g.lineWidth = 5;
      for (const k of [-1, 0, 1]) {
        g.beginPath();
        g.moveTo(31 + k * 14 + 5, o.H + 7);
        g.lineTo(31 + k * 14 - 5, o.H + 25);
        g.stroke();
      }
    } else if (c.blush && c.cheek === "淡") {
      g.fillStyle = c.cheekColor ? c.cheekColor + "8c" : kind === "happy" || kind === "x" ? "rgba(246,120,98,.62)" : "rgba(247,150,124,.42)";
      poly(g, sup(34, o.H + 13, 20, 8, 2.6));
      g.fill();
    }
    g.translate(dx, 0);
    const Z = e.size ?? 1;
    g.translate(0, o.H * 0.55 * (1 - Z));
    g.scale(Z, Z);
    g.fillStyle = g.strokeStyle = pet ? darkH(fE.eyeOn || fE.base) ? "#f3e4d2" : fu.line : e.lashColor;
    g.lineWidth = 11;
    if (pet && e.kind === "普通" && /^(blink|happy|x)$/.test(kind)) {
      const k = 0.8;
      g.translate(0, 4 * (1 - k) * 5);
      g.scale(k, k);
      g.lineWidth = 11 / k * 0.9;
    }
    let cap = 99;
    if (pet && /^(blink|happy|x|@)$/.test(kind)) {
      if (e.kind === "普通") {
        const K0 = fu.cut ?? 5, sl = fu.look === "竖", Wo = fu.look || fu.cut ? sl ? K0 > 3 ? 28 : 31 : K0 > 3 ? 30 : 28 : o.W;
        g.scale(Wo / 30, 1);
      }
      if (c._lw) {
        const t = g.getTransform(), u = Math.min(Math.hypot(t.a, t.b), Math.hypot(t.c, t.d)) / (px / 512);
        cap = c._lw / (u * 3.7 / 512 * 0.99 * (fu.size ?? 0.88));
      }
      g.lineWidth = Math.min(g.lineWidth, cap);
    }
    if (e.kind === "豆豆眼" && /^(blink|happy|x)$/.test(kind)) {
      g.lineWidth = Math.min(8.5, cap);
      g.beginPath();
      ({ blink: [[-15, 8], [0, 10], [15, 8]], happy: [[-15, 14], [1, -2], [17, 14]], x: [[15, -7], [-13, 6], [15, 19]] })[kind].forEach((p, i) => i ? g.lineTo(...p) : g.moveTo(...p));
      g.stroke();
    } else if (kind === "blink") {
      const f = Math.min(1, cap / 10), M = [[-34, 11], [0, 19], [39, 11.5]], h = [3, 5, 4.5].map((v) => v * f);
      poly(g, [...M.map(([x, y], i) => [x, y - h[i]]), ...M.slice().reverse().map(([x, y], i) => [x, y + h[2 - i]])], 5);
      g.fill();
    } else if (kind === "happy") {
      g.beginPath();
      g.moveTo(-30, 20);
      g.lineTo(2, -12);
      g.lineTo(34, 20);
      g.stroke();
    } else if (kind[0] === "空") {
      const own = { "豆豆眼": "豆", "眯眯眼": "眯", "吃惊眼": "2" }[e.kind], v = own || kind[1] || "1", W = "#fff", K = "#14100f", line = (P, q, w) => {
        poly(g, P, q);
        g.fillStyle = W;
        g.fill();
        g.strokeStyle = K;
        g.lineWidth = w;
        g.stroke();
      }, bar = (P) => {
        poly(g, P, 2);
        g.fillStyle = K;
        g.fill();
      };
      if (v !== "2" && c.brow.shape !== "没有") {
        const y = v === "豆" ? -30 : v === "眯" ? -38 : -52;
        poly(g, [[-24, y - 9], [-4, y - 5], [17, y + 8], [15, y + 13], [-6, y + 3], [-24, y - 2]], 2);
        const n = parseInt(c.skin.color.slice(1), 16);
        g.fillStyle = ((n >> 16) * 0.299 + (n >> 8 & 255) * 0.587 + (n & 255) * 0.114) / 255 < 0.56 ? W : K;
        g.fill();
      }
      if (v === "豆") {
        line(sup(0, 6, 16, 19, 2.3), 0, 6.6);
        if (s > 0) {
          line([[-6, 21], [-5, 37], [0, 44], [6, 37], [6, 21]], 4, 5.6);
          poly(g, [[-4.5, 15], [4.5, 15], [3.5, 31], [-2.5, 31]]);
          g.fillStyle = W;
          g.fill();
        }
      }
      if (v === "眯") {
        if (s > 0) line([[-6, 0], [-6, 30], [2, 41], [10, 31], [10, 4]], 5, 5.8);
        poly(g, [[-46, -16], [-16, -12], [18, 2], [52, 30], [49, 40], [13, 14], [-18, -1], [-46, -5]], 8);
        g.fillStyle = K;
        g.fill();
      }
      if (v === "1") {
        line(s < 0 ? [[-27, -20], [29, -12], [32, 12], [22, 26], [-16, 24], [-27, 12]] : [[-27, -20], [29, -12], [33, 13], [24, 25], [9, 26], [8, 45], [1, 53], [-6, 45], [-6, 25], [-18, 23], [-27, 12]], 6, 6.6);
        bar([[-37, -35], [-6, -31], [34, -18], [45, -6], [38, 1], [30, -6], [-6, -18], [-37, -21]]);
      }
      if (v === "2") {
        line(s < 0 ? sup(0, 2, 27, 29, 2.2) : [...sup(0, 0, 34, 36, 2.2)], 0, 7);
        if (s > 0) {
          line([[-9, 31], [-7, 47], [0, 55], [7, 47], [9, 31]], 4, 6);
          poly(g, [[-10, 27], [10, 27], [6, 41], [-6, 41]]);
          g.fillStyle = W;
          g.fill();
        }
      }
      if (v === "3") {
        line(s < 0 ? [[-30, -8], [32, -4], [34, 10], [20, 24], [-10, 26], [-28, 14]] : [[-30, -8], [32, -4], [34, 11], [22, 23], [9, 25], [8, 43], [1, 51], [-6, 43], [-6, 25], [-14, 24], [-28, 14]], 7, 5.5);
        bar([[-38, -18], [-6, -20], [38, -10], [44, 2], [34, 4], [-4, -6], [-37, -6]]);
      }
    } else if (kind === "oo") {
      poly(g, sup(0, 4, 31, 33, 2.1));
      g.fillStyle = "#fffdf8";
      g.fill();
      g.strokeStyle = "#3a2320";
      g.lineWidth = 8.5;
      g.stroke();
      g.fillStyle = "#3a2320";
      poly(g, sup(0, 4, 5.5, 6, 2.1));
      g.fill();
    } else if (kind === "x") {
      g.beginPath();
      g.moveTo(32, -24);
      g.lineTo(-26, 2);
      g.lineTo(32, 28);
      g.stroke();
    } else if (kind === "@") {
      const bean = e.kind === "豆豆眼", R2 = bean ? 21 : 30;
      g.lineWidth = Math.min(R2 * 0.27, cap * 1.4);
      g.lineJoin = g.lineCap = "round";
      g.beginPath();
      for (let i = 0; i <= 160; i++) {
        const u = i / 160, a = u * 4 * Math.PI, r = R2 * (0.15 + 0.85 * u), C = Math.cos(a), S = Math.sin(a), k = Math.max(Math.abs(C), Math.abs(S));
        g[i ? "lineTo" : "moveTo"](s * r * (C / k * 0.85 + C * 0.15), 4 + s * r * (S / k * 0.85 + S * 0.15));
      }
      g.stroke();
    } else {
      g.save();
      if (kind === "低") {
        g.translate(0, o.H * 0.4);
        g.scale(1, 0.6);
      }
      if (pet) petEye(g, s, e, fE);
      else drawEye(g, s, e);
      g.restore();
    }
    if (!pet && c.brow.shape !== "没有" && kind !== "x" && kind[0] !== "空") {
      const B = c.brow, near = { "平": 0, "松": 5, "紧": -9 }[B.knit], down = { "平": 0, "松": -6, "紧": 5 }[B.knit];
      g.save();
      g.translate(3 + near, -o.H - (e.lash === "厚" ? 28 : 24) + down + Math.max(0, o.slope) * 0.3 - (B.tilt === "平" ? 0 : 3));
      g.rotate({ "平": 0, "八字": 0.3, "倒八": -0.3 }[B.tilt] + (B.knit === "紧" ? -0.08 : 0));
      g.scale(1.28, 1.28);
      g.fillStyle = c.hair.tip;
      poly(g, { "细": [[-18, -2], [3, -6], [22, 0], [22, 2], [3, 0], [-17, 4]], "豆豆": sup(0, -1, 9, 6, 2.3), "粗平": [[-19, -5], [18, -6], [21, 2], [-18, 5]], "剑眉": [[-19, 1], [14, -9], [27, -6], [14, 0], [-17, 8]] }[B.shape], B.shape === "豆豆" ? 0 : 2);
      g.fill();
      g.restore();
    }
    g.restore();
  }
  if (!pet && c.glasses && c.glasses !== "没有") {
    const k = c.glasses, gx = eyeX * 256, gy = 256 - eyeY * 256 + 4, kx = 1.36 / R.hx, ky = 1.36 / R.hy, w = (k === "圆" ? 50 : 54) * kx, h = (k === "圆" ? 50 : k === "方" ? 42 : 40) * ky, n = k === "圆" ? 2.2 : 3.6;
    g.save();
    g.strokeStyle = c.glassColor;
    g.lineWidth = 5.5;
    g.lineJoin = "round";
    for (const s of [-1, 1]) {
      const X = 256 + s * gx, P = sup(0, 0, w, h, n).map(([x, y]) => [x + X, y + gy]);
      poly(g, P);
      if (k === "半框") {
        g.save();
        g.beginPath();
        g.rect(X - w - 9, gy - h - 9, w * 2 + 18, h * 1.02 + 9);
        g.clip();
        poly(g, P);
        g.stroke();
        g.restore();
      } else {
        poly(g, P);
        g.stroke();
      }
      g.beginPath();
      g.moveTo(X + s * w, gy - h * 0.42);
      g.lineTo(X + s * (w + 90), gy - h * 0.62);
      g.stroke();
    }
    g.beginPath();
    g.moveTo(256 - gx + w, gy - h * 0.22);
    g.quadraticCurveTo(256, gy - h * 0.44, 256 + gx - w, gy - h * 0.22);
    g.stroke();
    g.restore();
  }
  const mouthKey = mk || (kind.startsWith("m:") ? kind.slice(2) : ""), talk = !!mouthKey, m = talk ? "" : kind === "x" && c.mouth !== "没有" ? "×" : kind[0] === "空" && /大/.test(c.mouth) ? "-" : c.mouth;
  g.save();
  g.translate(256, 256 - mouthY * 256);
  g.scale(1 / R.hx, 1 / R.hy);
  g.strokeStyle = pet ? fu.line : "#7d3524";
  g.lineWidth = 7;
  g.beginPath();
  if (pet && (!cat || !talk)) {
    g.restore();
    return cv;
  }
  if (m === "×") {
    g.moveTo(-9, -8);
    g.lineTo(9, 8);
    g.moveTo(9, -8);
    g.lineTo(-9, 8);
  }
  if (m === "-") {
    g.moveTo(-11, 0);
    g.lineTo(11, 0);
  }
  if (m === "^") {
    g.moveTo(-12, 6);
    g.lineTo(0, -6);
    g.lineTo(12, 6);
  }
  if (m === "大弧") {
    const V = c.vee ?? 1, E = [[80, -16, 8], [76, -24, 12], [70, -30, 16]][V - 1];
    g.moveTo(-E[0], E[1]);
    g.lineTo(0, E[2]);
    g.lineTo(E[0], E[1]);
  }
  if (m === "o") g.ellipse(0, 0, 7, 9, 0, 0, 7);
  if (m !== "大坏笑") g.stroke();
  else {
    const O = [[-62, -12], [-30, 2], [8, 1], [44, -14], [70, -36], [62, -8], [36, 14], [2, 22], [-34, 14]], Z = [[-62, -12], [-40, 9], [-27, 3], [-13, 14], [1, 5], [15, 13], [28, 0], [42, 3], [52, -14], [70, -36]];
    g.translate(6, -13);
    g.scale(1.55, 1.45);
    g.lineWidth = 4.6;
    poly(g, O, 6);
    g.fillStyle = "#fffaf5";
    g.fill();
    g.save();
    g.clip();
    g.lineWidth = 3.4;
    g.beginPath();
    Z.forEach((p, i) => i ? g.lineTo(...p) : g.moveTo(...p));
    g.stroke();
    g.restore();
    poly(g, O, 6);
    g.stroke();
  }
  if (talk) drawTalk(g, mouthKey);
  g.restore();
  return cv;
}
const RATIO = { "豆丁": { hx: 0.97, hy: 1.06, by: 0.98, bx: 1.22 }, "大头": { hx: 0.94, hy: 1.05, by: 1.22, bx: 1.34 }, "标准": { hx: 0.9, hy: 1.04, by: 1.4, bx: 1.46 }, "修长": { hx: 0.88, hy: 1.04, by: 1.52, bx: 1.44, leg: 0.33 } };
const LEG0 = 0.42;
const SIDE = [[66, -0.72], [75, -0.14], [83, -0.16], [91, -0.8], [101, -0.66], [114, -0.94], [130, -0.72], [147, -0.93], [163, -0.7]];
const FRONT = { "遮左眼": [[-56, -0.26], [-46, -0.5], [-35, -0.17], [-25, -0.36], [-14, 0.05], [-5, -0.08], [5, 0.3], [14, 0.47], [23, 0.27], [32, 0], [41, 0.25], [50, 0.1], [58, -0.24]], "齐刘海": [[-56, -0.2], [-46, 0.04], [-36, -0.06], [-27, 0.1], [-18, -0.03], [-9, 0.12], [0, 0], [9, 0.12], [18, -0.03], [27, 0.1], [36, -0.06], [46, 0.04], [56, -0.2]], "露额": [[-56, -0.24], [-46, 0.1], [-36, 0.24], [-27, 0.38], [-18, 0.48], [-9, 0.56], [0, 0.6], [9, 0.5], [18, 0.36], [27, 0.22], [36, 0.3], [46, 0.08], [56, -0.24]] };
FRONT["遮右眼"] = FRONT["遮左眼"].map(([d, b]) => [-d, b]).reverse();
const CATS = { "原稿": [[0.24, -0.675], [0.63, -0.54], [0.86, 0], [0.56, 1.18], [0.1, 0.51]], "鸟": [[0.3, -0.7], [0.7, -0.52], [0.94, -0.02], [0.66, 0.62], [0.22, 0.88]] };
const earBow = (V, bow) => {
  const [, , k, t, n] = V, at = (a, b, u, w) => {
    const dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy) || 1;
    return [a[0] + dx * u + dy / l * w, a[1] + dy * u - dx / l * w];
  };
  return [at(k, t, 0.58, bow), at(t, n, 0.36, bow * 1.05)];
};
function polyHead(V, D = 0.62, rd = 1, bird = false, tip = 0.06, bow = 0) {
  const [c, j, k, t, n] = V, [e1, e2] = earBow(V, bow), W = [c, j, k, e1, t, e2, n], mid = (a, b, u) => a.map((v, i) => v + (b[i] - v) * u), bx = n[0] + (k[0] * 0.8 - n[0]) * 0.8, K = (bird ? [0.32, 0.36, 0.34, 0.3, 0.55, 0.3, 0.4] : [0.32, 0.36, 0.3, 0.28, tip / rd, 0.28, 0.12]).map((x) => x * rd), F = (z) => {
    const kf = [k[0] * 0.78, k[1] - 0.02, z * 1.05], tf = [bx, n[1] * 0.86, z * 0.8], nf = [n[0] * 0.9, n[1] * 0.93, z * 0.8];
    return [[c[0] * 0.86, c[1] * 0.86, z * 0.92], [j[0] * 0.8, j[1] * 0.8, z], kf, mid(kf, tf, 0.6), tf, mid(tf, nf, 0.4), nf];
  }, M = (z) => F(z).map((p, i) => {
    const o = W[i], ear = i > 2 && i < 6, u = ear ? 0.5 : 0.6, b = ear ? 0 : 0.055 * rd;
    return [(p[0] * (1 - u) + o[0] * u) * (1 + b), (p[1] * (1 - u) + o[1] * u) * (1 + (i === 6 ? 0.02 : b)), p[2] * (ear ? 0.5 : 0.6)];
  }), ring = (P) => {
    const R = [...P, ...P.slice().reverse().map(([x, y, z]) => [-x, y, z])], N2 = R.length, a = [...K, ...K.slice().reverse()], mv = (p, q, u) => p.map((v, i) => v + (q[i] - v) * u);
    return R.flatMap((p, i) => [mv(p, R[(i + N2 - 1) % N2], a[i]), mv(p, R[(i + 1) % N2], a[i])]);
  }, L = [ring(F(-D)), ring(M(-D)), ring(W.map(([x, y]) => [x, y, 0])), ring(M(D)), ring(F(D))], N = L[0].length, T = [];
  for (let r = 0; r < 4; r++) for (let i = 0; i < N; i++) {
    const m = (i + 1) % N, a = L[r], b = L[r + 1];
    T.push([a[i], a[m], b[m]], [a[i], b[m], b[i]]);
  }
  for (let i = 0; i < N; i++) {
    const m = (i + 1) % N;
    T.push([L[4][i], L[4][m], [0, -0.1, D * 1.24]], [L[0][m], L[0][i], [0, 0, -D * 1.16]]);
  }
  return T;
}
const SHELL = [[-1.6, 0.7], [-1, 0.8], [-0.72, 0.93], [-0.42, 1.07], [-0.05, 1.13], [0.3, 1.12], [0.62, 1.02], [0.88, 0.79], [1.08, 0.4]];
const FACE = [[-0.68, 0.5], [-0.63, 0.72], [-0.46, 0.92], [-0.18, 0.985], [0.2, 0.94], [0.55, 0.76], [0.8, 0.42]];
const shell = (y) => {
  for (let i = 1; i < SHELL.length; i++) if (y <= SHELL[i][0]) {
    const [a, b] = [SHELL[i - 1], SHELL[i]];
    return mix(a[1], b[1], clamp((y - a[0]) / (b[0] - a[0]), 0, 1));
  }
  return 0.34;
};
const SIDE2 = [[66, -0.74], [74, -0.16], [83, -0.18], [91, -0.84], [98, -0.6], [105, -0.76], [114, -0.52], [124, -0.98], [133, -0.68], [142, -0.84], [152, -0.56], [165, -0.96]];
const FRONT2 = { "遮左眼": [[-60, -0.24], [-50, -0.56], [-42, -0.3], [-35, -0.42], [-24, -0.02], [-15, 0.1], [-5, -0.04], [7, 0.46], [16, 0.24], [28, 0], [36, 0.22], [43, 0.1], [52, 0.24], [60, -0.22]], "齐刘海": [[-60, -0.24], [-50, 0.06], [-39, -0.1], [-31, 0.06], [-24, -0.03], [-14, 0.16], [-3, -0.08], [6, 0.08], [13, -0.02], [23, 0.16], [34, -0.09], [42, 0.06], [49, -0.02], [60, -0.24]], "露额": [[-60, -0.28], [-48, 0.04], [-40, -0.04], [-30, 0.34], [-18, 0.5], [-4, 0.6], [12, 0.46], [22, 0.22], [29, 0.34], [38, 0.12], [49, 0.18], [60, -0.26]] };
for (const F of [FRONT, FRONT2]) {
  const E = F === FRONT ? 56 : 60;
  F["中分"] = [[-E, -0.3], [-49, -0.44], [-42, -0.12], [-32, 0.12], [-21, 0.38], [-10, 0.58], [0, 0.7], [10, 0.58], [21, 0.38], [32, 0.12], [42, -0.12], [49, -0.44], [E, -0.3]];
  F["斜分"] = [[-E, -0.34], [-50, -0.44], [-42, -0.24], [-33, -0.02], [-24, 0.2], [-14, 0.44], [-7, 0.58], [2, 0.4], [12, 0.18], [22, 0.02], [31, -0.02], [40, -0.14], [49, -0.4], [E, -0.34]];
  F["八字刘海"] = [[-E, -0.32], [-49, -0.42], [-41, -0.14], [-31, 0.04], [-21, 0.14], [-12, 0.12], [-4, 0.3], [3, 0.12], [13, 0.14], [23, 0.06], [33, -0.02], [42, -0.16], [49, -0.42], [E, -0.32]];
  F["盖眼"] = [[-E, -0.38], [-49, -0.5], [-40, -0.41], [-30, -0.52], [-20, -0.42], [-10, -0.51], [1, -0.41], [11, -0.52], [20, -0.43], [30, -0.51], [40, -0.41], [49, -0.5], [E, -0.38]];
}
FRONT2["遮右眼"] = FRONT2["遮左眼"].map(([d, b]) => [-d, b]).reverse();
const LONG = { "齐锁骨": { side: [[64, -0.4], [68, -0.92], [84, -1], [89, -0.94], [112, -1.05], [117, -0.99], [140, -1.06], [165, -1.02]], back: -1.04, prof: [[-1.2, 0.8], [-0.95, 0.94], [-0.66, 1.02], [-0.42, 1.08]] }, "齐下巴": { side: [[64, -0.36], [68, -0.74], [86, -0.82], [91, -0.76], [114, -0.86], [119, -0.8], [142, -0.87], [165, -0.84]], back: -0.85, prof: [[-1, 0.86], [-0.72, 1], [-0.42, 1.09]] }, "直": { side: [[64, -0.3], [67, -0.84], [80, -0.8], [84, -0.42], [89, -1.16], [118, -1.24], [122, -1], [126, -1.27], [162, -1.21]], back: -1.24, prof: [[-1.4, 0.86], [-0.9, 0.92], [-0.42, 1.06]] }, "水滴": { side: [[64, -0.34], [73, -0.94], [82, -0.62], [85, -0.42], [92, -0.98], [106, -1.17], [111, -0.94], [130, -1.36], [139, -1.08], [162, -1.32]], back: -1.4, prof: [[-1.4, 0.42], [-1.1, 0.78], [-0.75, 1.04], [-0.42, 1.1]] }, "披风": { side: [[64, -0.32], [74, -0.82], [82, -0.6], [85, -0.4], [91, -1.02], [108, -1.12], [112, -0.92], [131, -1.18], [139, -0.97], [165, -1.13]], back: -1.04, prof: [[-1.2, 1.34], [-0.95, 1.12], [-0.66, 0.98], [-0.42, 1.05]] }, "两束": { side: [[64, -0.34], [72, -0.7], [80, -0.44], [87, -1.04], [102, -1.36], [120, -1.24], [135, -0.56], [160, -0.44]], back: -0.46, prof: [[-1.35, 0.74], [-1.05, 0.95], [-0.76, 0.92], [-0.42, 1.06]] }, "搭肩": { side: [[64, -0.4], [70, -1.1], [86, -1.3], [93, -0.98], [112, -1.2], [118, -0.92], [162, -1.02]], left: [[64, -0.32], [73, -0.8], [82, -0.5], [92, -0.84], [110, -0.92], [116, -0.72], [162, -0.94]], back: -0.98, prof: [[-1.35, 0.62], [-1, 0.9], [-0.42, 1.06]] }, "狼尾": { side: [[64, -0.3], [72, -0.76], [82, -0.3], [92, -0.82], [104, -0.6], [116, -0.88], [125, -0.64], [138, -1.34], [150, -1.02], [165, -1.38]], back: -1.12, prof: [[-1.4, 0.62], [-1, 0.84], [-0.72, 0.92], [-0.42, 1.06]] } };
const DENT = `uniform vec4 dn[2];vec3 squish(vec3 w,inout vec3 n){for(int i=0;i<2;i++){vec3 d=w-dn[i].xyz;d.z*=.7;float a=dn[i].w,r=.46,e=dot(d,d)/(r*r),f=exp(-e);w.z-=a*f;w.xy+=d.xy/r*a*.75*exp(-e*.8);n.xy-=d.xy/r*a*3.*f;}n=normalize(n);return w;}
uniform vec4 zz,zw,zp;uniform vec2 zr;float zgW(float y,vec4 Z,float al){float v=exp(-pow((y-Z.x)/zw.x,2.)),a=al>.5?.75:max(v,y<Z.x?.3:0.);return(abs(fract((y+Z.w)/zz.z)*4.-2.)-1.)*Z.y*a;}float zgD(float y){float E=zw.z,m=smoothstep(E-.15,E+.15,y);return mix(zgW(y,zz,zw.y),zgW(E,zz,zw.y)+zgW(y,zp,zp.z),m)+m*(y-E)*zw.w;}vec3 zig(vec3 w,inout vec3 n){if(zz.y==0.&&zw.w==0.&&zp.y==0.)return w;if(zr.x>.5){w.x+=zgW(zr.y,zz,zw.y);return w;}float d=zgD(w.y),dp=(zgD(w.y+.003)-zgD(w.y-.003))/.006;w.x+=d;n.y-=dp*n.x;n=normalize(n);return w;}`;
function zSplit(T, g0, M, L) {
  if (g0.groups?.length || Object.keys(g0.morphAttributes || {}).length) return null;
  const g = g0.index ? g0.toNonIndexed() : g0, A = g.attributes, K = Object.keys(A), P = A.position, n = P.count, e = M.elements, G = ["getX", "getY", "getZ", "getW"], sz = K.map((k) => A[k].itemSize), V = new Array(n);
  for (let i = 0; i < n; i++) {
    const v = [];
    K.forEach((k, j) => {
      for (let c = 0; c < sz[j]; c++) v.push(A[k][G[c]](i));
    });
    v.y = e[1] * P.getX(i) + e[5] * P.getY(i) + e[9] * P.getZ(i) + e[13];
    V[i] = v;
  }
  const mid = (a, b) => {
    const v = a.map((x, i) => (x + b[i]) / 2);
    v.y = (a.y + b.y) / 2;
    return v;
  };
  let F = [];
  for (let i = 0; i + 2 < n; i += 3) F.push([V[i], V[i + 1], V[i + 2]]);
  let hit = false;
  for (let pass = 0; pass < 6; pass++) {
    const N = [];
    let any = false;
    for (const t of F) {
      let f = [0, 1, 2].map((i) => Math.abs(t[i].y - t[(i + 1) % 3].y) > L), ns = f[0] + f[1] + f[2];
      if (!ns || N.length > 6e4) {
        N.push(t);
        continue;
      }
      any = true;
      let r = 0;
      while (ns === 1 ? !f[0] : ns === 2 ? f[2] : false) {
        t.push(t.shift());
        f.push(f.shift());
        r++;
      }
      const [a, b, c] = t, ab = f[0] && mid(a, b), bc = f[1] && mid(b, c), ca = f[2] && mid(c, a);
      if (ns === 3) N.push([a, ab, ca], [ab, b, bc], [ca, bc, c], [ab, bc, ca]);
      else if (ns === 2) N.push([ab, b, bc], [a, ab, bc], [a, bc, c]);
      else N.push([a, ab, c], [ab, b, c]);
    }
    F = N;
    if (!any) break;
    hit = true;
  }
  if (!hit) {
    if (g !== g0) g.dispose();
    return null;
  }
  const O = new T.BufferGeometry(), m = F.length * 3;
  let off = 0;
  K.forEach((k, j) => {
    const z = sz[j], arr = new Float32Array(m * z);
    let w = 0;
    for (const t of F) for (const v of t) for (let c = 0; c < z; c++) arr[w++] = v[off + c];
    off += z;
    O.setAttribute(k, new T.BufferAttribute(arr, z));
  });
  if (g !== g0) g.dispose();
  O.computeBoundingSphere();
  return O;
}
function makeQQ(T, input) {
  const group = new T.Group();
  group.rotation.order = "YXZ";
  const dents = { value: [new T.Vector4(), new T.Vector4()] }, ZU = { zz: { value: new T.Vector4() }, zw: { value: new T.Vector4(1, 0, 99, 0) }, zp: { value: new T.Vector4() }, zr: { value: new T.Vector2() } }, ZG = { u: ZU, tail: null }, lineU = { w: { value: 4e-3 }, asp: { value: 1 }, dn: dents, sty: { value: 0 }, ...ZU }, lk = { value: 0 };
  let peeking = 0, SP = null, c, parts, faces = {}, notes = [], eyeLW = 0;
  const hex = (h) => new T.Color(h);
  const paint = (base, shade, o = {}) => new T.ShaderMaterial({ side: o.side ?? T.FrontSide, defines: { ...o.vc && { VC: 1 }, ...o.map && { MAP: 1 }, ...o.nmap && { NMAP: 1 }, ...o.mmap && { MMAP: 1 }, ...o.dye && { DYE: 1 }, ...o.sp && SP && { SPOT: 1 }, ...o.coat && { COAT: 1 }, ...o.mk && { MK: 1 } }, uniforms: { ...o.coat && { coat: { value: o.coat } }, ...o.mk && { mk: { value: o.mk } }, ...o.sp && SP && { toC: { value: new T.Matrix4() }, dr: SP.dr, dk: SP.dk, ed: SP.ed, m1: SP.m1, m2: SP.m2 }, base: { value: hex(base) }, dark: { value: hex(shade) }, cut: { value: o.cut ?? 0.5 }, shine: { value: o.shine || 0 }, dye: { value: o.dye || 0 }, dyeC: { value: hex(o.dyeC || "#fff") }, tipY: { value: o.tipY ?? -0.5 }, map: { value: o.map || null }, ...o.nmap && { nmap: { value: o.nmap }, noff: { value: new T.Vector2() } }, ...o.mmap && { mmap: { value: o.mmap }, ncam: { value: new T.Vector3(0, 0, 30) }, nball: { value: new T.Vector2(0, 1) } }, dn: dents, lk, ...ZU }, vertexShader: `varying vec3 n,c,lp;varying vec2 u;${DENT}
#ifdef SPOT
uniform mat4 toC;varying vec3 cp;
#endif
#ifdef VC
attribute vec3 color;
#endif
void main(){vec3 wn=normalize(mat3(modelMatrix)*normal);vec3 w=zig(squish((modelMatrix*vec4(position,1.)).xyz,wn),wn);n=mat3(viewMatrix)*wn;u=uv;lp=position;c=vec3(1.);
#ifdef SPOT
cp=(toC*vec4(position,1.)).xyz;
#endif

#ifdef VC
c=color;
#endif
gl_Position=projectionMatrix*viewMatrix*vec4(w,1.);}`, fragmentShader: `varying vec3 n,c,lp;varying vec2 u;uniform vec3 base,dark,dyeC;uniform float cut,shine,dye,tipY,lk;uniform sampler2D map;
#ifdef NMAP
uniform sampler2D nmap;uniform vec2 noff;
#endif
#ifdef MMAP
uniform sampler2D mmap;uniform vec3 ncam;uniform vec2 nball;
#endif
#ifdef COAT
uniform sampler2D coat;
#endif
#ifdef MK
uniform sampler2D mk;
#endif
#ifdef SPOT

varying vec3 cp;uniform vec4 dr[8];uniform float dk[8];uniform vec3 m1,m2;uniform float ed;
float gem(vec3 p,float s,float w0){if(ed>1.5){vec3 z=p/w0;if(ed>2.5)p+=w0*(ed>3.5?.10:.13)*sin(z.yzx*(ed>3.5?5.5:3.2)+s*3.);if(ed>3.5)p+=w0*.035*sin(z.zxy*17.+s);if(ed<2.5||ed>2.5)return ed<2.5?mix(length(p),max(max(dot(abs(p),vec3(.526,.851,0.)),dot(abs(p),vec3(0.,.526,.851))),dot(abs(p),vec3(.851,0.,.526))),.35)*.98:length(p)*.96;}float a=s*2.4,q=cos(a),w=sin(a);p.xz=mat2(q,-w,w,q)*p.xz;p.xy=mat2(cos(s),-sin(s),sin(s),cos(s))*p.xy;p=abs(p);return max(max(dot(p,vec3(.526,.851,0.)),dot(p,vec3(0.,.526,.851))),dot(p,vec3(.851,0.,.526)));}
#endif
float hs(float x){return fract(sin(x*91.7)*437.58);}

float gleam(vec3 N){if(shine<.5)return 0.;if(shine>4.5)return smoothstep(.62,.65,pow(max(dot(N,normalize(vec3(-.14,.56,.80))),0.),30.));
float a=atan(lp.x,lp.z),q=(N.x+.06)/.74,y=lp.y-.66+.30*q*q,s=max(0.,1.-q*q)*step(.05,N.z);   
if(shine<1.5){float k=a*2.9+.35,i=floor(k),f=abs(fract(k)-.5)*2.,r=hs(i+2.);return step(-(.045+(.10+.12*r)*(1.-f))*sqrt(s),y)*step(y,(.075-.045*f)*sqrt(s))*step(.10,s)*step(.10,abs(q+.42));}
if(shine<2.5){float k=a*6.2,i=floor(k),r=hs(i+3.),f=abs(fract(k)-.5)*2.,l=(.10+.17*r)*sqrt(s);return step(.08,s)*step(f,.74*(1.-abs(y+.05*hs(i))/max(l,.01)))*step(.12,hs(i+11.));}
if(shine<3.5){float x=q+y*.55;return step(abs(y),.125-.05*abs(x+.35))*(step(-.66,x)*step(x,-.20)+step(-.11,x)*step(x,.01));}
return step(abs(y),.030*sqrt(s))*step(.10,abs(q+.42));}
void main(){vec3 N=normalize(n);if(!gl_FrontFacing)N=-N;vec3 b=base*c;
#ifdef COAT

vec4 q0=texture2D(coat,vec2(.5+lp.x/3.7,.5+(lp.y+.52*smoothstep(0.,.55,-lp.z))/3.7));if(q0.a>.5)b=q0.rgb/q0.a;
#elif defined(SPOT)
float best=1.;for(int i=0;i<8;i++){if(dk[i]<.5)continue;float q=gem(cp-dr[i].xyz,float(i)+dr[i].w*7.,dr[i].w)/dr[i].w;if(q<best){best=q;b=dk[i]<1.5?m1:m2;}}
#endif
#ifdef MK

{float r=length(lp.xz),x=lp.z<0.?sign(lp.x)*min(max(abs(lp.x),r),1.25):lp.x;vec4 k4=texture2D(mk,vec2(.5+x/3.7,.5+lp.y/3.7));b=mix(b,k4.rgb,k4.a);}
#endif
#ifdef DYE
float a=atan(lp.x,lp.z),k=0.,z=abs(fract(a*2.6)-.5);           
if(dye>4.5)k=step(u.y,tipY+z*.34);                              
else if(dye<1.5)k=step(lp.y,tipY+z*.34);                              
else if(dye<2.5)k=max(step(.60,a)*step(a,.60+.17*(1.05-lp.y*.55)),step(-1.22,a)*step(a,-1.22+.10*(1.05-lp.y*.55))); 
else if(dye<3.5)k=step(.5,u.x);                                  
else k=step(lp.x,0.);                                            
b=mix(b,dyeC,k);
#endif
float d=dot(N,normalize(vec3(.35,.62,.70)))*.5+.5,lit=smoothstep(cut,cut+.015,d),shn=gl_FrontFacing?gleam(N):0.;vec3 o=mix(b*mix(dark,sqrt(dark),.45),b,lit);
o=mix(o,shine>4.5?vec3(1.,.945,.90):mix(min(b*1.9+.07,1.),b+(vec3(1.,.98,.95)-b)*.58,smoothstep(.25,.75,max(b.r,max(b.g,b.b)))),shn*(shine>4.5?.75:1.));
#ifdef MMAP

{vec3 dv=normalize(lp-ncam),oc=ncam-vec3(0.,nball.x,0.);float bq=dot(oc,dv),hq=bq*bq-dot(oc,oc)+nball.y*nball.y;vec3 P=hq>0.?ncam+dv*(-bq-sqrt(hq)):lp;vec4 k3=texture2D(mmap,.5+P.xy/3.7)*step(-.05,lp.z);o=mix(o,k3.rgb,k3.a);b=mix(b,k3.rgb,k3.a);}
#endif
#ifdef MAP
vec4 m=texture2D(map,u);o=mix(o,m.rgb,m.a);b=mix(b,m.rgb,m.a);
#endif
#ifdef NMAP
vec4 k2=texture2D(nmap,u-noff);o=mix(o,k2.rgb,k2.a);b=mix(b,k2.rgb,k2.a);
#endif
if(lk>.5){gl_FragColor=vec4(max(dot(b,vec3(.299,.587,.114)),shn),lit,0.,1.);return;}   
gl_FragColor=vec4(o,1.);}` });
  const pens = /* @__PURE__ */ new Map(), pen = (ink) => {
    if (!pens.has(ink)) pens.set(ink, new T.ShaderMaterial({ side: T.BackSide, uniforms: { ...lineU, lk, ink: { value: hex(ink) } }, vertexShader: `uniform float w,asp,sty;${DENT}void main(){vec3 wn=normalize(mat3(modelMatrix)*normal),n0=wn;vec3 p=zig(squish((modelMatrix*vec4(position,1.)).xyz,wn),n0);vec4 q=projectionMatrix*viewMatrix*vec4(p,1.);vec3 v=mat3(viewMatrix)*n0;vec2 d=normalize(v.xy+1e-5);
float l=dot(d,normalize(vec2(.45,.9)))*.5+.5;float k=1.;if(sty>.5&&sty<1.5)k=mix(2.3,.35,smoothstep(.05,.95,l));if(sty>1.5&&sty<2.5)k=mix(1.5,0.,smoothstep(.62,.86,l));
q.xy+=d*vec2(1./asp,1.)*w*k*q.w;q.z+=.008*q.w;gl_Position=q;}`, fragmentShader: "uniform vec3 ink;uniform float lk;void main(){gl_FragColor=lk>.5?vec4(0.,1.,1.,1.):vec4(ink,1.);}" }));
    return pens.get(ink);
  };
  function skin(rings) {
    const t2 = [];
    for (let j = 0; j < rings.length - 1; j++) {
      const a = rings[j], b = rings[j + 1], n = a.length;
      for (let i = 0; i < n; i++) {
        const k = (i + 1) % n;
        t2.push([a[i], a[k], b[k]], [a[i], b[k], b[i]]);
      }
    }
    const cap = (r, up) => {
      const m = [0, 1, 2].map((k) => r.reduce((s, v) => s + v[k], 0) / r.length);
      r.forEach((v, i) => {
        const k = r[(i + 1) % r.length];
        t2.push(up ? [m, v, k] : [m, k, v]);
      });
    };
    cap(rings[0], false);
    cap(rings.at(-1), true);
    return t2;
  }
  const loft = (rs, n = 8, off = 0.5) => skin(rs.map(([y, rx, rz, cz = 0, cx = 0]) => Array.from({ length: n }, (_, i) => {
    const a = (i + off) / n * Math.PI * 2;
    return [Math.sin(a) * rx + cx, y, Math.cos(a) * rz + cz];
  })));
  function geo(tri, col, uvf, lv = 0) {
    const K = /* @__PURE__ */ new Map(), P = [], C = [], V = [], I = [];
    const id = (v) => {
      const k = v.map((x) => Math.round(x * 2e4)).join();
      if (!K.has(k)) {
        K.set(k, P.length / 3);
        P.push(...v);
        const q = col ? col(v) : null;
        if (q) C.push(q.r, q.g, q.b);
        V.push(...uvf ? uvf(v) : [0, 0]);
      }
      return K.get(k);
    };
    for (const t2 of tri) {
      const [a, b, d] = t2.map(id);
      if (a !== b && b !== d && a !== d) I.push(a, b, d);
    }
    let g = new T.BufferGeometry();
    g.setAttribute("position", new T.Float32BufferAttribute(P, 3));
    g.setAttribute("uv", new T.Float32BufferAttribute(V, 2));
    if (col) g.setAttribute("color", new T.Float32BufferAttribute(C, 3));
    g.setIndex(I);
    g.computeVertexNormals();
    if (!lv) return g;
    const A = ["position", "normal", "uv", ...col ? ["color"] : []];
    let F = [];
    for (let i = 0; i < I.length; i += 3) F.push([0, 1, 2].map((j) => A.map((k) => {
      const a = g.attributes[k], n = a.itemSize;
      return Array.from(a.array.slice(I[i + j] * n, I[i + j] * n + n));
    })));
    const md = (a, b) => a.map((v, k) => v.map((x, i) => (x + b[k][i]) / 2));
    while (lv--) F = F.flatMap(([a, b, d]) => {
      const e = md(a, b), f = md(b, d), h = md(d, a);
      return [[a, e, h], [e, b, f], [h, f, d], [e, f, h]];
    });
    const o = new T.BufferGeometry();
    A.forEach((k, ki) => o.setAttribute(k, new T.Float32BufferAttribute(F.flat().flatMap((v) => v[ki]), g.attributes[k].itemSize)));
    o.normalizeNormals();
    g.dispose();
    return o;
  }
  const inkOf = (m) => {
    if (c.line.ink === "黑") return "#1a0f0e";
    const b = m.uniforms.base.value, k = m.defines.VC ? hex(c.hair.tip) : b;
    return "#" + k.clone().multiplyScalar(0.42).lerp(hex("#4a1f1a"), 0.35).getHexString();
  };
  const put = (par, g, m, name) => {
    if (m.defines?.SPOT) {
      const u = m.uniforms;
      m = m.clone();
      for (const k in u) if (k !== "toC") m.uniforms[k] = u[k];
      m.uniforms.toC = { value: new T.Matrix4() };
    }
    const o = new T.Mesh(g, m);
    o.name = name;
    o.castShadow = true;
    par.add(o);
    const l = new T.Mesh(g, pen(inkOf(m)));
    l.raycast = () => {
    };
    l.userData.of = name;
    par.add(l);
    return o;
  };
  const tex = (k) => faces[k] ??= (() => {
    const t2 = new T.CanvasTexture(drawFace(eyeLW ? { ...c, _lw: eyeLW } : c, k));
    t2.anisotropy = 4;
    return t2;
  })();
  function clear() {
    group.traverse((o) => {
      o.geometry?.dispose();
      o.material?.dispose();
    });
    group.clear();
    pens.clear();
    for (const k in faces) faces[k].dispose();
    faces = {};
  }
  function build(next) {
    ({ cfg: c, notes } = resolve(next));
    if (c.head !== "人") {
      const V = c.fur.poly || CATS[c.head] || CATS["原稿"];
      c.fur = { ...c.fur, poly0: V, poly: c.hat === "没有" ? V : [...V.slice(0, 3), [Math.min(V[3][0], 0.62), Math.min(V[3][1], 0.72)], V[4]] };
    }
    clear();
    {
      const D = c.head !== "人" && c.fur.drops;
      SP = D ? { ed: { value: c.fur.edge || 1 }, dr: { value: Array.from({ length: 8 }, (_, i) => new T.Vector4(...(D[i] || [0, 0, 0, 1]).slice(0, 4))) }, dk: { value: Array.from({ length: 8 }, (_, i) => D[i]?.[4] || 0) }, m1: { value: hex(c.fur.mark || "#4a3c3c") }, m2: { value: hex(c.fur.mark2 || "#dd8f4e") } } : null;
    }
    lineU.sty.value = { "均匀": 0, "毛笔": 1, "断线": 2 }[c.line.style];
    const R00 = RATIO[c.body.ratio], R0 = { ...R00, by: R00.by * (c.body.long || 1) }, pet_ = c.head !== "人", kh = !pet_ ? 1 : c.fur.size ?? 0.88, R = pet_ ? { ...R0, hx: 0.99 * kh, hy: 0.99 * kh } : { ...R0, hx: R0.hx * kh, hy: R0.hy * kh }, head = new T.Group(), low = new T.Group();
    group.add(low, head);
    low.scale.set(R.bx, R.by, R.bx);
    head.scale.set(R.hx, R.hy, (R.hx + 1) / 2);
    const lg = R.leg || 0.26, sit = lg - LEG0, HY = (0.79 + sit) * R.by + (pet_ ? 0.645 : 0.7) * R.hy, torso = new T.Group();
    torso.position.y = sit;
    low.add(torso);
    head.position.y = HY;
    const K0 = (h) => paint(h, "#9a6a62"), sk2 = paint(c.head !== "人" ? c.fur.paw || c.fur.base : c.skin.color, c.head !== "人" ? c.fur.shade : c.skin.shade, { sp: 1 }), pet = c.head !== "人", bald = pet || c.hair.length === "光头", fm = paint(pet ? c.fur.base : c.skin.color, pet ? c.fur.shade : c.skin.shade, { cut: 0.3, map: tex("n"), sp: pet, mk: pet && c.head === "猫" ? (() => {
      const m = drawMarks(c);
      if (!m) return null;
      const t2 = new T.CanvasTexture(m);
      t2.anisotropy = 4;
      return t2;
    })() : null, coat: pet && c.fur.coat && COAT[c.fur.coat.f] ? (() => {
      const t2 = new T.CanvasTexture(drawCoat(c));
      t2.anisotropy = 4;
      return t2;
    })() : null, shine: bald && !pet ? 5 : 0, mmap: pet && c.fur.noseKind ? (() => {
      const t2 = new T.CanvasTexture(muzzleLayer(c));
      t2.anisotropy = 4;
      return t2;
    })() : null, nmap: pet && c.fur.noseKind && c.fur.noseKind !== "没有" ? (() => {
      const t2 = new T.CanvasTexture(noseLayer(c));
      t2.anisotropy = 4;
      return t2;
    })() : null });
    const PH = pet ? c.fur.poly || CATS[c.head] || CATS["原稿"] : null, faceO = put(head, geo(PH ? polyHead(PH, 0.62, c.fur.round ?? 0.8, c.head === "鸟", c.fur.tip ?? 0.06, c.fur.bow ?? 0.06) : loft((bald ? [...FACE.slice(0, 4), [0.14, 0.965], [0.46, 0.87], [0.72, 0.68], [0.9, 0.42], [0.985, 0.18]] : FACE).map(([y, r]) => [y, r, r * 0.9]), 10, 0), null, (v) => v[2] > -0.05 ? [0.5 + v[0] / (PH ? 3.7 : 2), 0.5 + v[1] / (PH ? 3.7 : 2)] : [v[0] > 0 ? 0.999 : 1e-3, 0.999], 3), fm, "face");
    if (fm.uniforms.nmap || fm.uniforms.mmap) {
      const fu = c.fur, yN = fu.noseY ?? -0.29, xs = PH.map((p) => p[0]), ys = PH.map((p) => p[1]), [cy, Rb] = fu.ball || [(Math.min(...ys) + Math.max(...ys)) / 2, Math.max(...xs)], Zs = Math.sqrt(Math.max(Rb * Rb - (yN - cy) ** 2, 0.01)), G = faceO.geometry, P = G.attributes.position, ix = G.index, ray = new T.Ray(new T.Vector3(0, yN, 9), new T.Vector3(0, 0, -1)), A = new T.Vector3(), B = new T.Vector3(), C = new T.Vector3(), hit = new T.Vector3();
      let z0 = -9;
      for (let i = 0, n = ix ? ix.count : P.count; i < n; i += 3) {
        const f = (j) => ix ? ix.getX(j) : j;
        A.fromBufferAttribute(P, f(i));
        B.fromBufferAttribute(P, f(i + 1));
        C.fromBufferAttribute(P, f(i + 2));
        if (ray.intersectTriangle(A, B, C, false, hit)) z0 = Math.max(z0, hit.z);
      }
      const Pn = new T.Vector3(0, yN, Zs), cl2 = new T.Vector3(), dv = new T.Vector3(), M4 = new T.Matrix4(), no = fm.uniforms.noff?.value;
      faceO.userData.nose = { yN, cy, R: Rb, Zs, z0 };
      const mu = fm.uniforms.mmap ? fm.uniforms : null;
      if (mu) mu.nball.value.set(cy, Rb);
      faceO.onBeforeRender = (r_, s_, cam) => {
        cl2.setFromMatrixPosition(cam.matrixWorld).applyMatrix4(M4.copy(faceO.matrixWorld).invert());
        if (mu) mu.ncam.value.copy(cl2);
        if (!no) return;
        dv.subVectors(Pn, cl2).normalize();
        const t2 = dv.z < -0.05 ? (z0 - Zs) / dv.z : 0;
        no.set(t2 * dv.x / 3.7, t2 * dv.y / 3.7);
      };
    }
    if (!pet && c.ears && c.beast.ears === "没有") for (const s of [-1, 1]) {
      const e = new T.Group();
      e.position.set(s * (bald ? 1 : 1.07), -0.3, 0.18);
      e.rotation.set(0, s * 0.45, -s * 0.24);
      head.add(e);
      put(e, geo(loft([[-0.19, 0.05, 0.04], [-0.08, 0.12, 0.07], [0.08, 0.16, 0.08], [0.2, 0.07, 0.05]], 6)), sk2, "ear");
    }
    const hood = c.hair.length === "头套", L = { "头套": 0.72, "光头": 0.72, "短": 0.72, "齐肩": 1, "长": 1.62 }[c.hair.length], ch = c.hair.edge === "碎", LG = c.hair.length === "长" ? LONG[c.hair.long] : null, side = (k) => LG ? (k < 0 && LG.left || LG.side).map(([d, b]) => [d * k, b]) : (ch ? SIDE2 : SIDE).map(([d, b]) => [d * k, b < -0.4 || ch && d > 88 ? b * (d < 78 ? mix(1, L, 0.6) : L) : b]);
    const HOOD = [[0, 0.4], [14, 0.38], [27, 0.29], [37, 0.13], [44, -0.08], [49, -0.32], [53, -0.56], [58, -0.7]], col = hood ? [[-180, -0.72], [-150, -0.73], [-120, -0.74], [-90, -0.74], [-72, -0.74], ...HOOD.slice(1).map(([d, b]) => [-d, b]).reverse(), ...HOOD, [72, -0.74], [90, -0.74], [120, -0.74], [150, -0.73]] : [[-180, LG ? LG.back : (ch ? -0.66 : -0.88) * L], ...side(-1).reverse(), ...(ch ? FRONT2 : FRONT)[c.hair.bangs], ...side(1)], flip = (d, b) => !hood && !LG && Math.abs(d) > 88 && b < -(ch ? 0.78 : 0.85) * L ? ch ? 0.11 : 0.07 : 0;
    const h0 = hex(c.hair.color), h1 = hex(c.hair.dye === "单色" ? c.hair.color : c.hair.tip), DY = { "发尾": 1, "挑染": 2, "内层": 3, "双拼": 4 }[c.hair.dye] || 0, hm = paint("#ffffff", c.hair.shade, { vc: 1, side: T.DoubleSide, shine: SHINES.indexOf(c.hair.shine), dye: DY, dyeC: c.hair.dyeColor, tipY: -0.62 * L });
    const sh2 = (y) => {
      const P = LG?.prof;
      if (!P || y >= P.at(-1)[0]) return shell(y);
      for (let i = 1; i < P.length; i++) if (y <= P[i][0]) return mix(P[i - 1][1], P[i][1], clamp((y - P[i - 1][0]) / (P[i][0] - P[i - 1][0]), 0, 1));
    };
    const capd = c.hat !== "没有";
    const bowl = (cols, grow, TOP2, thick, lining) => {
      if (capd) TOP2 = Math.min(TOP2, 0.86);
      const hp = (d, y, o) => {
        const a = rad(d), w = capd ? 1 - 0.26 * clamp((y - 0.26) / 0.4, 0, 1) : 1, q = sh2(y) * 1.075 * grow * w + o;
        return [Math.sin(a) * q, y, Math.cos(a) * (sh2(y) * 0.9675 * grow * w + o)];
      }, rows = LG ? [0, 0.13, 0.31, 0.52, 0.7, 0.86, 1] : [0, 0.16, 0.38, 0.68, 1], inside = /* @__PURE__ */ new Set(), key = (v) => v.map((x) => x.toFixed(4)).join();
      const out = rows.map((t2) => cols.map(([d, b]) => hp(d, mix(TOP2, b, t2), flip(d, b) * t2 * t2 * t2))), inn = rows.slice(1).reverse().map((t2, j) => cols.map(([d, b]) => {
        const p = hp(d, mix(TOP2, b, t2) + (j ? 0 : 0.045), flip(d, b) * t2 * t2 * t2 - (j ? thick : thick * 0.7));
        inside.add(key(p));
        return p;
      }));
      const rings = [...out, ...inn].reverse(), tri = [];
      for (let j = 0; j < rings.length - 1; j++) rings[j].forEach((v, i, a) => {
        const k = (i + 1) % a.length, b = rings[j + 1];
        tri.push([v, a[k], b[k]], [v, b[k], b[i]]);
      });
      out[0].forEach((v, i, a) => tri.push([[0, TOP2 + 0.03, 0], v, a[(i + 1) % a.length]]));
      put(head, geo(tri, (v) => h1.clone().lerp(h0, clamp((v[1] + 0.8 * L) / (1.2 * L), 0, 1)), (v) => [lining || inside.has(key(v)) ? 1 : 0, 0], 1), hm, "hair");
    };
    const N = bald ? -1 : ["一层", "两层", "三层"].indexOf(c.hair.layers);
    if (!bald) bowl(col, 1, 1.08, 0.16, 0);
    const low_ = -(HY - 0.1) / R.hy, IN = [[98, -1.2], [110, -0.82], [123, -1.08], [136, -0.76], [150, -1.16], [165, -0.8]];
    if (N >= 1) bowl([[-180, -1], ...IN.map(([d, b]) => [-d, b]).reverse(), [-88, 0.62], [-55, 0.62], [-20, 0.62], [20, 0.62], [55, 0.62], [88, 0.62], ...IN].map(([d, b]) => [d, b < 0 ? Math.max(b * L, low_ + (b + 1.2) * 0.45) : b]), 0.86, 0.98, 0.1, 1);
    if (N >= 2) bowl(col.map(([d, b], i) => Math.abs(d) < 62 ? [d, 1.06] : Math.abs(d) < 78 ? [d, i % 2 ? 0.42 : 0.18] : [d, i % 2 ? 0.02 : -0.3]), 1.055, 1.13, 0.07, 0);
    const horn = (P, flat = 0.55, to = [head, hm, () => h0]) => {
      const cut_ = P.at(-1)[3] > 0, rg = (cut_ ? P : P.slice(0, -1)).map(([x, y, z, w, ws], i) => {
        const [a, b] = [P[Math.max(0, i - 1)], P[Math.min(P.length - 1, i + 1)]], dx = b[0] - a[0], dy = b[1] - a[1], m = Math.hypot(dx, dy) || 1, ux = dy / m, uy = -dx / m;
        return (ws ? [[-w, 0], [-ws * 0.74, 0.7], [0, 1], [ws * 0.74, 0.7], [w, 0], [ws * 0.74, -0.7], [0, -1], [-ws * 0.74, -0.7]].map(([a2, b2]) => [ux * a2, uy * a2, b2 * ws * flat]) : [[-ux * w, -uy * w, 0], [0, 0, w * flat], [ux * w, uy * w, 0], [0, 0, -w * flat]]).map((q) => [x + q[0], y + q[1], z + q[2]]);
      }), t2 = P.at(-1).slice(0, 3);
      if (!cut_) rg.push(rg[0].map(() => t2));
      put(to[0], geo(skin(rg), to[2]), to[1], "horn");
    };
    if (c.hat === "没有" && !bald) ({ "炸": () => {
      horn([[-0.66, 0.62, 0.05, 0.26], [-1.02, 0.86, 0.02, 0.13], [-1.26, 0.8, 0]]);
      horn([[-0.4, 0.84, 0, 0.34], [-0.62, 1.2, 0, 0.19], [-0.98, 1.32, 0]]);
      horn([[0.1, 0.88, 0.05, 0.42], [0.26, 1.34, 0.02, 0.24], [0.12, 1.66, 0]]);
      horn([[0.62, 0.72, 0, 0.3], [0.96, 1, 0, 0.15], [1.22, 1.02, 0]]);
    }, "小兰角": () => horn([[0.02, 0.8, 0.34, 0.36], [0.2, 1.06, 0.44, 0.27], [0.44, 1.3, 0.5, 0.14], [0.72, 1.44, 0.52]], 0.55), "鲨鱼鳍": () => horn([[-0.16, 0.86, 0.1, 0.4], [-0.02, 1.2, 0.08, 0.29], [0.24, 1.48, 0.05, 0.15], [0.66, 1.56, 0.02]], 0.5), "猫耳": () => {
      for (const q of [-1, 1]) horn([[q * 0.58, 0.72, 0.08, 0.38], [q * 0.72, 1.04, 0.06, 0.23], [q * 0.8, 1.36, 0.04]], 0.6);
    }, "栗子": () => horn([[0, 0.9, 0, 0.62], [0.02, 1.2, 0, 0.36], [0.1, 1.42, 0, 0.15], [0.34, 1.56, 0]], 0.9) }[c.hair.top] || (() => {
    }))();
    const aho = new T.Group();
    head.add(aho);
    if (!pet && !c.carry && c.hair.ahoge && c.hair.top === "圆" && c.hat === "没有" && c.hair.tie !== "单包子") {
      const A = [[0, 1.03, 0.05, 0.04], [0, 1.18, 0.06, 0.04], [0.12, 1.34, 0.07, 0.06], [0.34, 1.35, 0.08, 0.057]], tip = [0.54, 1.15, 0.09], rg = A.map(([x, y, z, w], i) => {
        const k = [0, 0.45, 1.15, 2][i];
        return [[-Math.cos(k) * w, Math.sin(k) * w, 0], [0, 0, w * 0.6], [Math.cos(k) * w, -Math.sin(k) * w, 0], [0, 0, -w * 0.6]].map((q) => [x + q[0], y + q[1], z + q[2]]);
      });
      rg.push([tip, tip, tip, tip]);
      put(aho, geo(skin(rg), () => h0), hm, "ahoge");
    }
    const EARS = { "狐狸": { at: [0.5, 0.66], p: [[-0.02, -0.1, 0, 0.4], [0.02, 0.16, 0, 0.47], [0.08, 0.44, 0, 0.45], [0.15, 0.7, 0, 0.35], [0.21, 0.9, 0, 0.2], [0.25, 1.02, 0]] }, "大猫耳": { at: [0.56, 0.64], p: [[0, -0.08, 0, 0.4], [0.06, 0.22, 0, 0.38], [0.14, 0.48, 0, 0.24], [0.2, 0.68, 0]] }, "蒲扇耳": { at: [0.62, 0.5], p: [[-0.06, -0.22, 0, 0.17], [0, 0.06, 0, 0.29], [0.1, 0.34, 0, 0.36], [0.22, 0.62, 0, 0.31], [0.32, 0.86, 0, 0.18], [0.4, 1.04, 0]] }, "小圆耳": { at: [0.66, 0.74], p: [[0, -0.08, 0, 0.17], [0.03, 0.06, 0, 0.25], [0.07, 0.22, 0, 0.26], [0.1, 0.34, 0, 0.17], [0.11, 0.4, 0]] }, "兔子": { at: [0.4, 0.84], p: [[0, -0.14, 0, 0.17], [0.01, 0.14, 0, 0.25], [0.04, 0.48, 0, 0.33], [0.08, 0.84, 0, 0.34], [0.12, 1.12, 0, 0.25], [0.15, 1.3, 0, 0.12], [0.16, 1.38, 0]] }, "垂耳兔": { hang: 1, at: [0.5, 0.8], p: [[-0.1, -0.06, 0.02, 0.15], [0.16, 0.08, 0.08, 0.19], [0.4, 0.06, 0.15, 0.23], [0.57, -0.16, 0.22, 0.28], [0.64, -0.62, 0.25, 0.32], [0.62, -1.14, 0.25, 0.31], [0.57, -1.52, 0.24, 0.2], [0.55, -1.68, 0.24]] }, "大狗耳": { hang: 1, at: [0.5, 0.82], p: [[0, 0, 0, 0.24], [0.4, 0.16, 0.05, 0.29], [0.7, -0.06, 0.09, 0.28], [0.8, -0.42, 0.12, 0.21], [0.8, -0.7, 0.12]] } }[c.beast.ears], bc = c.beast.color || c.hair.color, ears = [];
    const innerC = () => {
      const L2 = c.beast.lining, sk_ = hex(c.skin.color), bl3 = hex(c.cheekColor || "#f58a80"), fur = hex(bc);
      return L2 === "白绒" ? hex("#fff3e4") : L2 === "跟腮红" ? bl3 : L2 === "跟毛" ? ((h) => {
        fur.getHSL(h);
        return fur.setHSL(h.h, h.s * (h.l < 0.35 ? 1.1 : 0.95), h.l < 0.35 ? h.l + 0.27 : h.l + (0.93 - h.l) * 0.55);
      })({}) : sk_.lerp(bl3, 0.34);
    }, inner2 = paint(c.beast.inner || "#" + innerC().getHexString(), c.beast.lining === "跟毛" || c.beast.lining === "白绒" ? c.hair.shade : c.skin.shade);
    const FL = PH && EARS?.hang ? c.fur.flop : null;
    if (EARS && (!PH || FL)) for (const s of [-1, 1]) {
      const g = new T.Group();
      g.position.set(s * EARS.at[0], EARS.at[1], 0.02);
      head.add(g);
      if (FL) {
        g.position.set(s * FL.x, FL.y, FL.z);
        g.userData.lean = s * (FL.rz || 0);
        g.userData.py = FL.py ?? 0.25;
        g.scale.setScalar(FL.k || 1);
      } else if (pet) {
        const k = c.fur.ear || 1;
        g.scale.setScalar(k);
        g.rotation.z = 0;
        g.userData.lean = -s * (c.fur.splay || 0);
        g.position.y = (c.beast.ears === "蒲扇耳" ? 0.46 : 0.4) * (c.fur.top ?? 0.84);
        g.position.x = s * (c.beast.ears === "蒲扇耳" ? 0.6 : 0.44) * (c.fur.wide || 1);
      }
      const m = paint(bc, pet ? c.fur.shade : c.hair.shade), F = 0.42;
      horn(EARS.p.map(([x, y, z, w]) => [s * x * (FL?.sx ?? 1), y * (FL?.sy ?? 1), z + (FL?.dz ?? 0), w]), F, [g, m, null]);
      if (!EARS.hang) horn(EARS.p.map(([x, y, z, w], i, A) => w ? [s * (x + 0.01), y + 0.05, z + w * F * 0.55 + 0.02, w * 0.6] : [s * (A.at(-2)[0] * 0.35 + x * 0.65), A.at(-2)[1] * 0.35 + y * 0.65, 0.03]), F, [g, inner2, null]);
      g.userData.s = s;
      ears.push(g);
    }
    if (!bald && c.hair.tie !== "没有") {
      const tie = c.hair.tie, band2 = paint(c.outfit.accent, "#9a6a62"), ball = (x, y, z, R_) => {
        const g = new T.Group();
        g.position.set(x, y, z);
        head.add(g);
        put(g, geo(loft([[-0.98, 0.28], [-0.7, 0.74], [-0.2, 1], [0.3, 0.96], [0.72, 0.68], [0.98, 0.24]].map(([a, b]) => [a * R_ * 0.92, b * R_, b * R_ * 0.95]), 8), () => h0), hm, "horn");
        return g;
      };
      if (tie === "双包子" && !capd) for (const s of [-1, 1]) {
        const g = ball(s * 0.7, 0.88, -0.02, 0.37);
        g.userData.s = s;
        put(g, geo(loft([[-0.4, 0.2, 0.2], [-0.36, 0.27, 0.27], [-0.28, 0.27, 0.27], [-0.24, 0.2, 0.2]], 8)), band2, "horn");
      }
      if (tie === "单包子" && !capd) {
        const g = ball(0.04, 1.26, -0.05, 0.4);
        put(g, geo(loft([[-0.4, 0.22, 0.22], [-0.36, 0.3, 0.3], [-0.27, 0.3, 0.3], [-0.23, 0.22, 0.22]], 8)), band2, "horn");
      }
      if (tie === "双马尾") for (const s of [-1, 1]) {
        const g = new T.Group();
        g.position.set(s * 0.9, 0.44, -0.04);
        head.add(g);
        horn([[-0.04, -0.02, 0, 0.1], [0.16, 0.1, 0, 0.17], [0.36, 0.04, 0, 0.24], [0.5, -0.3, 0.02, 0.29], [0.54, -0.78, 0.03, 0.28], [0.46, -1.18, 0.03, 0.19], [0.56, -1.46, 0.03]].map(([x, y, z, w]) => [s * x, y, z, w]), 0.62, [g, hm, (v) => h0.clone().lerp(h1, clamp((0.2 - v[1]) / 1.3, 0, 1))]);
        const b = new T.Group();
        b.position.set(s * 0.19, 0.09, 0);
        b.rotation.z = -s * 1.25;
        b.scale.set(1.25, 1.3, 1.35);
        g.add(b);
        put(b, geo(loft([[-0.07, 0.12, 0.12], [-0.045, 0.19, 0.17], [0.045, 0.19, 0.17], [0.07, 0.12, 0.12]], 7)), band2, "horn");
        g.userData.s = s;
        g.userData.swing = 1;
        ears.push(g);
      }
    }
    if (bald) aho.position.y = -0.07;
    if (c.head === "鸟") {
      const m = paint(c.fur.beak || "#2f2a28", "#8a7a80"), rg = [[0.125, 0.86], [0.088, 1.02], [0.045, 1.18]].map(([q, z], i) => [[-q, 0], [0, q * 0.78], [q, 0], [0, -q * 0.78]].map(([x, y]) => [x, -0.27 - i * 0.022 + y, z]));
      rg.push(Array(4).fill([0, -0.35, 1.36]));
      put(head, geo(skin(rg)), m, "horn");
      const cr = paint(c.fur.crown || "#f5c531", "#d58a4a"), or = paint("#ef7f2e", "#c0603a");
      horn([[0, 0.6, 0.6, 0.13], [0, 0.9, 0.34, 0.18], [0, 1.06, -0.04, 0.16], [0.02, 1.13, -0.4]], 0.8, [head, cr, null]);
      horn([[0, 0.88, 0.38, 0.07], [0, 1.07, 0.12, 0.1], [0.02, 1.2, -0.22]], 0.8, [head, or, null]);
    }
    if (EARS && !EARS.hang) {
      const k = c.beast.ears === "兔子" ? 0.62 : c.beast.ears === "小圆耳" ? 1 : 0.72;
      aho.scale.setScalar(k);
      aho.position.set(0, 1.03 * (1 - k), k < 1 ? 0.16 : 0);
    }
    if (c.carry && c.hat === "没有" && c.hair.tie !== "单包子") {
      const g = new T.Group(), Q = (par, rs, n, m, off) => put(par, geo(loft(rs, n, off)), m, "hat"), sub = (x, y, z, rx = 0, ry = 0, rz = 0) => {
        const q = new T.Group();
        q.position.set(x, y, z);
        q.rotation.set(rx, ry, rz);
        g.add(q);
        return q;
      }, cl2 = (h, d = "#9a7a72") => paint(h, d);
      head.add(g);
      g.position.set(0, pet ? PH[4][1] * 0.94 : c.hair.top === "圆" ? 1.02 : 1.1, pet ? 0.02 : 0.04);
      const slim = pet && PH[4][0] < 0.3, fly = /菱形|感叹号/.test(c.carry);
      g.scale.setScalar(slim ? 0.74 : pet ? 0.92 : 1);
      if (slim) g.position.y += 0.06;
      if (fly) g.position.y += pet ? 0.62 : 0.3;
      g.rotation.z = fly ? 0 : -0.05;
      const k = c.carry;
      if (!slim && (k === "马桶塞" || k === "山葵")) {
        const M = k === "马桶塞";
        g.position.x = M ? pet ? -0.1 : -0.36 : pet ? 0.1 : 0.27;
        g.position.y -= pet ? 0 : M ? -5e-3 : 0.055;
        if (M && !pet) {
          g.position.z = 0.16;
          g.rotation.x = 0.12;
        }
        g.rotation.z = M ? pet ? 0.24 : 0.34 : pet ? -0.2 : -0.3;
      }
      if (k === "茶杯") {
        const w = cl2("#f7f3ec", "#a9b6c4"), b = cl2("#7fa3c0", "#54748f");
        Q(g, [[-0.02, 0.22, 0.22], [0.01, 0.44, 0.44], [0.05, 0.46, 0.46], [0.06, 0.4, 0.4]], 10, w);
        Q(g, [[0.04, 0.19, 0.19], [0.09, 0.25, 0.25], [0.27, 0.35, 0.35]], 9, w);
        Q(g, [[0.268, 0.355, 0.355], [0.35, 0.38, 0.38], [0.37, 0.37, 0.37]], 9, b);
        Q(g, [[0.362, 0.33, 0.33], [0.376, 0.32, 0.32]], 9, cl2("#b5703f", "#8a4f2c"));
        horn([[0.3, 0.31, 0, 0.035], [0.46, 0.33, 0, 0.04], [0.52, 0.23, 0, 0.04], [0.42, 0.13, 0, 0.038], [0.27, 0.12, 0, 0.03]], 1, [g, w, null]);
      }
      if (k === "橘子") {
        Q(g, [[-0.02, 0.16, 0.16], [0.03, 0.3, 0.3], [0.18, 0.37, 0.37], [0.33, 0.3, 0.3], [0.4, 0.13, 0.13]], 8, cl2("#f0912f", "#c05a2a"));
        const q = sub(0.02, 0.39, 0.02, 0, 0.5, -0.5);
        horn([[0, 0, 0, 0.03], [0.1, 0.05, 0, 0.085], [0.24, 0.05, 0]], 0.35, [q, cl2("#6f9a55", "#4d6f4a"), null]);
        Q(g, [[0.38, 0.035, 0.035], [0.47, 0.028, 0.028]], 5, cl2("#7a5a3c"));
      }
      if (k === "煎蛋") {
        const e = [[0.46, 0.02], [0.36, 0.3], [0.08, 0.4], [-0.24, 0.36], [-0.5, 0.14], [-0.42, -0.2], [-0.12, -0.38], [0.24, -0.34]], rg = (o) => e.map(([x, z]) => [x * 1.25 * (o ? 1 : 0.92), o ? 0.17 - (x * x + z * z) * 0.3 : 0.09 - (x * x + z * z) * 0.34, z * 1.2 * (o ? 1 : 0.92)]).reverse();
        put(g, geo(skin([rg(0), rg(1)])), cl2("#fffaf0", "#cdb9b0"), "hat");
        Q(g, [[0.15, 0.21, 0.21], [0.24, 0.19, 0.19], [0.3, 0.1, 0.1]], 8, cl2("#f5b52e", "#d98a28"));
      }
      if (k === "书") [[0, "#b8483c", 0.12, 0.44, 0.32], [0.125, "#5a7a8c", -0.22, 0.4, 0.3], [0.25, "#e0b04c", 0.34, 0.33, 0.25]].forEach(([y, h, a, x, z]) => {
        const q = sub(0, y, 0, 0, a, 0), bx = (X2, Y0, Y1, Z, m, dx = 0) => put(q, geo(skin([Y0, Y1].map((u) => [[X2 + dx, u, Z], [X2 + dx, u, -Z], [-X2 + dx, u, -Z], [-X2 + dx, u, Z]]))), m, "hat");
        bx(x, 0, 0.022, z, cl2(h));
        bx(x - 0.03, 0.022, 0.1, z - 0.02, cl2("#f6efe0", "#b9a79c"), 0);
        bx(x, 0.1, 0.122, z, cl2(h));
      });
      if (k === "鸭子") {
        const y = cl2("#f7cb45", "#d9952e"), dot = (par, x, yy, z, r, col2) => {
          const q2 = new T.Group();
          q2.position.set(x, yy, z);
          par.add(q2);
          const o = new T.Mesh(geo(loft([[-r, r * 0.45, r * 0.3], [-r * 0.5, r * 0.9, r * 0.4], [r * 0.5, r * 0.9, r * 0.4], [r, r * 0.45, r * 0.3]], 8)), cl2(col2, col2));
          o.name = "button";
          q2.add(o);
        }, q = sub(0, 0, -0.03, 0, 0.35, 0);
        Q(q, [[-0.02, 0.22, 0.27], [0.05, 0.32, 0.38], [0.15, 0.32, 0.37], [0.24, 0.22, 0.26, 0.02]], 10, y);
        horn([[0, 0.14, -0.3, 0.1], [0, 0.27, -0.44, 0.05], [0, 0.33, -0.5]], 1, [q, y, null]);
        const hd = sub(0.03, 0.4, 0.1, 0, 0.35, 0);
        Q(hd, [[-0.21, 0.13, 0.13], [-0.15, 0.225, 0.22], [-0.02, 0.255, 0.245], [0.11, 0.215, 0.205], [0.19, 0.11, 0.1]], 10, y);
        Q(hd, [[-0.075, 0.075, 0.05, 0.24], [-0.05, 0.105, 0.075, 0.255], [-0.015, 0.095, 0.065, 0.25], [5e-3, 0.05, 0.03, 0.24]], 8, cl2("#ee8538", "#b85a28"));
        for (const s of [-1, 1]) dot(hd, s * 0.115, 0.035, 0.215, 0.034, "#2b1d1a");
      }
      if (k === "菱形") {
        const m = cl2("#5fd06a", "#2f8f55");
        Q(g, [[-0.02, 0.012, 0.012], [0.32, 0.2, 0.2], [0.58, 0.012, 0.012]], 6, m);
      }
      if (k === "感叹号") {
        const m = cl2("#f2c230", "#c98a1e");
        Q(g, [[0.17, 0.055, 0.05], [0.2, 0.062, 0.055], [0.58, 0.115, 0.075], [0.62, 0.095, 0.06]], 6, m);
        Q(g, [[-0.02, 0.055, 0.05], [0.03, 0.078, 0.065], [0.09, 0.055, 0.05]], 6, m);
      }
      if (k === "篝火") {
        const a_ = cl2("#8d8580", "#5a5058");
        Q(g, [[-0.03, 0.42, 0.42], [0.05, 0.34, 0.34], [0.1, 0.16, 0.16]], 8, a_);
        const w = sub(0.02, 0.06, 0, 0, 0.3, 0.1), i_ = cl2("#6d6470", "#3a3440");
        Q(w, [[0, 0.022, 0.012], [0.52, 0.03, 0.012]], 4, i_);
        Q(w, [[0.52, 0.13, 0.03], [0.56, 0.13, 0.03]], 4, i_);
        Q(w, [[0.56, 0.02, 0.02], [0.72, 0.018, 0.018]], 5, i_);
        Q(w, [[0.72, 0.034, 0.034], [0.77, 0.03, 0.03]], 6, i_);
        const f1 = cl2("#f08a35", "#d0502a"), f2 = cl2("#f7cf55", "#f0a040");
        horn([[-0.1, 0.06, 0.06, 0.11], [-0.15, 0.2, 0.06, 0.1], [-0.08, 0.42, 0.06]], 0.8, [g, f1, null]);
        horn([[0.14, 0.05, 0.1, 0.1], [0.17, 0.18, 0.1, 0.085], [0.1, 0.34, 0.1]], 0.8, [g, f1, null]);
        horn([[0, 0.05, 0.17, 0.075], [0, 0.14, 0.17, 0.06], [0.03, 0.25, 0.17]], 0.7, [g, f2, null]);
      }
      if (k === "草药") {
        Q(g, [[-0.02, 0.17, 0.17], [0.18, 0.23, 0.23]], 8, cl2("#b9673f", "#7f4030"));
        Q(g, [[0.18, 0.27, 0.27], [0.25, 0.27, 0.27]], 8, cl2("#c8764a", "#8a4a35"));
        const m = cl2("#5f9a4e", "#3b6b45");
        for (const [x, y, r, z] of [[-0.3, 0.52, 0.1, 0], [0.3, 0.5, 0.1, 0.02], [0, 0.72, 0.11, 0], [-0.16, 0.4, 0.09, 0.14], [0.17, 0.42, 0.09, 0.14]]) horn([[x * 0.12, 0.22, z * 0.4, 0.03], [x * 0.55, mix(0.22, y, 0.55), z, r], [x, y, z]], 0.45, [g, m, null]);
      }
      if (k === "史莱姆") {
        const m = cl2("#5aa0e0", "#3a6cb8");
        Q(g, [[-0.02, 0.3, 0.3], [0.04, 0.38, 0.36], [0.16, 0.37, 0.35], [0.3, 0.22, 0.21], [0.4, 0.07, 0.07], [0.52, 0.01, 0.01]], 9, m);
        for (const s of [-1, 1]) {
          const e = sub(s * 0.12, 0.2, 0.325, -0.25);
          Q(e, [[-0.055, 0.03, 0.012], [0, 0.055, 0.022], [0.055, 0.03, 0.012]], 6, cl2("#fffdf9", "#cbd6e6"));
          const u = sub(s * 0.115, 0.2, 0.352, -0.25);
          Q(u, [[-0.026, 0.012, 0.01], [0, 0.024, 0.014], [0.026, 0.012, 0.01]], 6, cl2("#1f2430", "#1f2430"));
        }
        const mo = sub(0, 0.105, 0.355, -0.05);
        put(mo, geo(skin([[[-0.1, 0.02, -0.02], [0, -0.028, -0.02], [0.1, 0.02, -0.02], [0, 4e-3, -0.02]], [[-0.1, 0.02, 0.012], [0, -0.028, 0.018], [0.1, 0.02, 0.012], [0, 4e-3, 0.018]]])), cl2("#c8402f", "#c8402f"), "hat");
      }
      if (k === "葱") {
        const q = sub(0.02, 0.21, 0.06, 0, 0, -1.32);
        Q(q, [[-0.62, 0.055, 0.055], [-0.56, 0.075, 0.075], [-0.1, 0.062, 0.062]], 7, cl2("#faf6ec", "#c9c2a8"));
        Q(q, [[-0.1, 0.063, 0.063], [0.16, 0.07, 0.06]], 7, cl2("#b9d58a", "#86a860"));
        const m = cl2("#5f9a55", "#3f6f4a");
        for (const [a, x] of [[-0.16, -0.1], [0.02, 0.02], [0.2, 0.13]]) horn([[x * 0.2, 0.14, 0, 0.045], [x * 1.2, 0.42, 0, 0.065], [x * 2.4, 0.78, 0]], 0.4, [q, m, null]);
      }
      if (k === "山葵") put(g, geo(loft([[0.01, 0.28, 0.26], [0.05, 0.35, 0.33], [0.17, 0.335, 0.31], [0.27, 0.21, 0.2, 0, 0.01], [0.34, 0.085, 0.08, 0, 0.04], [0.45, 0.01, 0.01, 0, 0.1]], 8)), cl2("#b4cf6c", "#7f9c4e"), "hat");
      if (k === "马桶塞") {
        const y = cl2("#f6cc2e", "#c98f1c");
        Q(g, [[-0.03, 0.33, 0.33], [0.02, 0.385, 0.385], [0.055, 0.37, 0.37], [0.1, 0.2, 0.2], [0.17, 0.115, 0.115], [0.23, 0.1, 0.1]], 10, y);
        Q(g, [[0.21, 0.066, 0.066], [0.8, 0.066, 0.066]], 6, y);
        Q(g, [[0.79, 0.045, 0.045], [0.83, 0.045, 0.045]], 6, y);
        Q(g, [[0.82, 0.085, 0.085], [0.85, 0.092, 0.092], [0.97, 0.092, 0.092], [1, 0.075, 0.075]], 6, y);
      }
      if (k === "小芽") {
        const m = cl2("#86b05e", "#567a4a");
        Q(g, [[-0.04, 0.035, 0.035], [0.18, 0.028, 0.028]], 5, m);
        for (const s of [-1, 1]) horn([[0, 0.17, 0, 0.03], [s * 0.13, 0.25, 0, 0.1], [s * 0.28, 0.27, 0, 0.08], [s * 0.38, 0.21, 0]], 0.4, [g, m, null]);
      }
    }
    if (c.hat !== "没有") {
      const xm = c.hat === "圣诞帽", tw_ = c.hat === "毛巾", main = K0(xm ? "#c8402f" : c.hatColor), trim = paint(xm ? "#fbf6ee" : c.hatColor, xm ? "#cbb9b6" : "#8a7a80"), ring = (l) => l.map(([y, r, cx = 0]) => [y, r, r * 0.92, 0, cx]), hg = new T.Group();
      const sd = c.hair.bangs === "遮右眼" ? 1 : -1, hx = new T.Group(), AX = 0.54;
      head.add(hx);
      hx.scale.set(1.07, 1.1, 1.09);
      hx.position.y = 0.284;
      if (c.hatTilt === "歪") hx.rotation.set(-0.04, 0, -sd * 0.15);
      hx.add(hg);
      hg.position.y = -AX;
      put(hg, geo(loft(ring([[0.62, 1.14], [0.41, 1.17], [0.43, 1.245], [0.65, 1.25], [0.7, 1.19]]), 12), null, null, 1), trim, "hat");
      const SP2 = [[0, 0.6, 1.215, 0], [0, 0.92, 1.12, 0.02], [0.04, 1.2, 0.91, 0.12], [0.15, 1.45, 0.63, 0.36], [0.35, 1.63, 0.38, 0.85], [0.61, 1.63, 0.24, 1.55], [0.79, 1.49, 0.13, 2.1]];
      const bend = SP2.map(([x, y, q, f]) => Array.from({ length: 12 }, (_, i) => {
        const a = (i + 0.5) / 12 * Math.PI * 2, u = Math.sin(a) * q;
        return [x * sd + u * Math.cos(f), y - sd * u * Math.sin(f), Math.cos(a) * q * 0.92];
      }));
      put(hg, geo(xm ? skin(bend) : loft(ring(tw_ ? [[0.6, 1.215], [0.88, 1.2], [1.14, 1.03], [1.32, 0.74], [1.4, 0.4]] : [[0.6, 1.215], [0.92, 1.14], [1.2, 0.9], [1.4, 0.58], [1.5, 0.26]]), 12), null, null, 1), main, "hat");
      if (tw_) {
        const p = new T.Group();
        hg.add(p);
        p.position.set(0.1 * sd, 1.46, 0.06);
        p.rotation.z = -sd * 0.22;
        put(p, geo(loft([[-0.2, 0.34, 0.32], [-0.12, 0.6, 0.56], [0.06, 0.62, 0.58], [0.2, 0.44, 0.4], [0.26, 0.2, 0.18]], 7)), trim, "hat");
      } else {
        const p = new T.Group();
        hg.add(p);
        if (xm) p.scale.setScalar(1.22);
        p.position.set(...xm ? [0.86 * sd, 1.39, 0] : [0, 1.58, 0]);
        put(p, geo(loft([[-0.17, 0.08, 0.08], [-0.1, 0.17, 0.17], [0.05, 0.18, 0.18], [0.16, 0.09, 0.09]], 8)), xm ? trim : paint("#fbf6ee", "#cbb9b6"), "hat");
      }
    }
    const O = c.outfit, K = K0, nk_ = c.body.shape === "光" && c.head !== "人", top = nk_ ? paint(O.top, "#9a6a62", { sp: 1 }) : K(O.top), bot = nk_ ? paint(O.bottomColor, "#9a6a62", { sp: 1 }) : K(O.bottomColor), sock = K0(O.socks);
    const nk = c.body.shape === "光", cb = c.body.chub || 1, cl = cb * (c.body.limb || 1), bl2 = c.body.belly || 1, tri_ = nk || c.body.shape === "窄三角" || c.body.shape === "袋";
    const X = (k) => O.extras.includes(k), BR = (y) => mix(0.214, 0.058, clamp((y - 0.4) / 0.56, -0.2, 1)), BZ = (y) => mix(0.187, 0.058, clamp((y - 0.4) / 0.56, -0.2, 1));
    const band = (rs, n, k) => {
      const rows = [], A = hex(O.top), B = hex(O.accent), y0 = rs[0][0], y1 = rs.at(-1)[0], at = (y) => {
        for (let i = 1; i < rs.length; i++) if (y <= rs[i][0]) {
          const [a, b] = [rs[i - 1], rs[i]], t2 = (y - a[0]) / (b[0] - a[0]);
          return [mix(a[1], b[1], t2), mix(a[2], b[2], t2)];
        }
        return rs.at(-1).slice(1);
      }, cs = /* @__PURE__ */ new Map();
      for (let i = 0; i <= k; i++) {
        const y = mix(y0, y1, i / k);
        if (i) {
          const e = y - 12e-4;
          rows.push([e, ...at(e)]);
          cs.set(e.toFixed(4), i % 2 ? A : B);
        }
        if (i < k) {
          rows.push([y, ...at(y)]);
          cs.set(y.toFixed(4), i % 2 ? B : A);
        }
      }
      return geo(loft(rows, n), (v) => cs.get(v[1].toFixed(4)) || A);
    };
    const wrap = (a0, a1, ys, off, n) => {
      const col2 = Array.from({ length: n + 1 }, (_, i) => {
        const at = (y, w, o) => {
          const m = a0 + a1 > 200 ? 0 : (a0 + a1) / 2, a = rad(m + (mix(a0, a1, i / n) - m) * w);
          return [Math.sin(a) * (BR(y) + o), y, Math.cos(a) * (BZ(y) + o)];
        };
        return [...ys.map(([y, w = 1]) => at(y, w, off)), ...[...ys].reverse().map(([y, w = 1]) => at(y, w, off - 0.016))];
      });
      const t2 = skin(col2), v = t2.reduce((q, [a, b, d]) => q + a[0] * (b[1] * d[2] - b[2] * d[1]) - a[1] * (b[0] * d[2] - b[2] * d[0]) + a[2] * (b[0] * d[1] - b[1] * d[0]), 0);
      return v < 0 ? t2.map(([a, b, d]) => [a, d, b]) : t2;
    };
    const sleeve = X("外套") ? K(O.coat) : X("条纹") ? paint("#ffffff", "#9a6a62", { vc: 1 }) : top;
    const BAG = c.body.shape === "袋" ? { "面口袋": { r: [[0.185, 0.165, 0.15], [0.215, 0.235, 0.208], [0.36, 0.272, 0.24], [0.58, 0.216, 0.192], [0.92, 0.076, 0.074]] }, "小斗篷": { r: [[0.235, 0.318, 0.288], [0.262, 0.322, 0.292], [0.92, 0.062, 0.062]], hem: 0.33, rest: 0.4 }, "床单鬼": { r: [[0.176, 0.316, 0.286], [0.21, 0.29, 0.262], [0.42, 0.214, 0.194], [0.92, 0.074, 0.074]], rest: 0.36 }, "短一截": { r: [[0.33, 0.262, 0.234], [0.36, 0.268, 0.24], [0.64, 0.184, 0.164], [0.92, 0.07, 0.07]], hem: 0.415 }, "裹浴巾": { r: [[0.215, 0.206, 0.186], [0.25, 0.216, 0.194], [0.48, 0.212, 0.19], [0.665, 0.19, 0.168]], bare: 1 }, "睡袋": { r: [[0.176, 0.085, 0.08], [0.215, 0.165, 0.15], [0.36, 0.238, 0.212], [0.56, 0.228, 0.204], [0.92, 0.092, 0.088]], arm: 0 }, "高领子": { r: [[0.215, 0.206, 0.186], [0.25, 0.236, 0.21], [0.46, 0.222, 0.198], [0.92, 0.086, 0.084]], neck: 1 }, "长袖子": { r: [[0.205, 0.196, 0.176], [0.24, 0.222, 0.198], [0.46, 0.204, 0.182], [0.92, 0.068, 0.068]], sl: 1 }, "直筒": { r: [[0.355, 0.202, 0.176], [0.92, 0.078, 0.076]], lg: [0.094, 0.09], in: 1 }, "长衫直裤": { r: [[0.285, 0.216, 0.196], [0.92, 0.072, 0.07]], lg: [0.1, 0.098], in: 1 }, "背带": { r: [[0.375, 0.206, 0.176], [0.92, 0.08, 0.078]], lg: [0.098, 0.096], in: 1, bib: 1 }, "阔腿": { r: [[0.375, 0.196, 0.178], [0.92, 0.08, 0.078]], lg: [0.112, 0.086], in: 1 }, "连体衣": { r: [[0.335, 0.176, 0.12], [0.37, 0.204, 0.176], [0.5, 0.2, 0.174], [0.72, 0.14, 0.126], [0.92, 0.08, 0.078]], cr: 1 }, "尖尖裤": { r: [[0.4, 0.204, 0.176], [0.5, 0.2, 0.174], [0.72, 0.14, 0.126], [0.92, 0.08, 0.078]], cr: 2 } }[O.bag || "面口袋"] : null;
    if (BAG) {
      const cut = (R2, a, b) => {
        const at = (y) => {
          for (let i = 1; i < R2.length; i++) if (y <= R2[i][0]) {
            const [p, q] = [R2[i - 1], R2[i]], t2 = (y - p[0]) / (q[0] - p[0]);
            return [y, mix(p[1], q[1], t2), mix(p[2], q[2], t2)];
          }
          return R2.at(-1);
        };
        return [at(a), ...R2.filter(([y]) => y > a + 4e-3 && y < b - 4e-3), at(b)];
      };
      if (BAG.bare) {
        put(torso, geo(loft([[0.6, 0.15, 0.134], [0.7, 0.142, 0.126], [0.92, 0.06, 0.058]], 8)), sk2, "body");
        put(torso, geo(loft(BAG.r, 8)), top, "body");
        put(torso, geo(loft([[0.6, 0.196, 0.174], [0.612, 0.204, 0.182], [0.672, 0.2, 0.178], [0.682, 0.184, 0.162]], 8)), K(O.accent), "body");
      } else if (BAG.hem) {
        put(torso, geo(loft(cut(BAG.r, BAG.hem, BAG.r.at(-1)[0]), 8)), top, "body");
        put(torso, geo(loft(cut(BAG.r, BAG.r[0][0], BAG.hem), 8)), K(O.accent), "body");
      } else put(torso, geo(loft(BAG.r, 8)), top, "body");
      if (BAG.bib) {
        put(torso, geo(wrap(-40, 40, [[0.37, 1], [0.6, 1.05]], 6e-3, 4)), bot, "apron");
      }
      if (BAG.neck) put(torso, geo(loft([[0.74, 0.12, 0.11], [0.84, 0.4, 0.38], [0.93, 0.6, 0.6], [1.13, 0.69, 0.69], [1.15, 0.65, 0.65]], 10)), top, "body");
      const C8 = Math.cos(Math.PI / 8), rr = (y) => {
        const R2 = BAG.r;
        if (y <= R2[0][0]) return R2[0].slice(1);
        for (let i = 1; i < R2.length; i++) if (y <= R2[i][0]) {
          const [p, q] = [R2[i - 1], R2[i]], t2 = (y - p[0]) / (q[0] - p[0]);
          return [mix(p[1], q[1], t2), mix(p[2], q[2], t2)];
        }
        return R2.at(-1).slice(1);
      }, pos = (a, y, off) => {
        const [x, z] = rr(y), q = Math.PI / 4, d = C8 / Math.cos(a - Math.round(a / q) * q);
        return [Math.sin(a) * (x * d + off), y, Math.cos(a) * (z * d + off)];
      }, stick = (P, a0, y0, off, m, line, k = 1) => {
        const f = (o) => P.map(([dx, dy]) => {
          const y = y0 + dy * k;
          return pos(a0 + dx * k / ((rr(y0)[0] + rr(y0)[1]) / 2 + off), y, o);
        }), g = geo(skin([f(off - 0.03), f(off)]));
        if (line) put(torso, g, m, "collar");
        else {
          const o = new T.Mesh(g, m);
          o.name = "button";
          torso.add(o);
        }
      }, flip2 = (P) => P.map(([x, y]) => [-x, y]).reverse(), hexa = (r, e = 0.35) => Array.from({ length: 6 }, (_, i) => {
        const a = (i + e) / 6 * Math.PI * 2;
        return [Math.cos(a) * r, Math.sin(a) * r];
      }), dk_ = (h, k) => "#" + hex(h).multiplyScalar(k).getHexString();
      if (O.neck === "钝领") {
        const P = [[2e-3, 0.04], [0.06, -0.052], [0.078, -0.052], [0.15, 0.045]], m = paint(O.accent, "#cbb9b6");
        stick(P, 0, 0.765, 0.022, m, 1);
        stick(flip2(P), 0, 0.765, 0.022, m, 1);
      }
      if (O.neck === "堆堆领") {
        const m = K(O.accent);
        put(torso, geo(loft([[0.69, 0.15, 0.142], [0.712, 0.186, 0.176], [0.758, 0.18, 0.17], [0.775, 0.15, 0.142]], 9)), m, "scarf");
        put(torso, geo(loft([[0.768, 0.14, 0.132], [0.786, 0.17, 0.162], [0.835, 0.16, 0.152], [0.86, 0.12, 0.114]], 9, 0.1)), m, "scarf");
      }
      if (O.neck === "西装") {
        stick([[0, -0.15], [0.075, 0.11], [-0.075, 0.11]], 0, 0.7, 6e-3, paint("#fbf7f0", "#cbb9b6"), 0);
        const P = [[0, -0.175], [0.088, -0.01], [0.105, 0.105], [0.05, 0.105]], m = K(dk_(O.top, 0.8));
        stick(P, 0, 0.7, 0.016, m, 1);
        stick(flip2(P), 0, 0.7, 0.016, m, 1);
        stick([[0, -0.075], [0.017, -0.035], [0.01, 0.075], [-0.01, 0.075], [-0.017, -0.035]], 0, 0.72, 0.014, K(O.accent), 0);
      }
      if (O.btn) {
        for (const y of O.neck === "西装" ? [0.47] : [0.44, 0.54, 0.64]) if (y > BAG.r[0][0] + 0.05) stick(hexa(0.013), 0, y, 8e-3, paint(O.neck === "西装" ? O.accent : dk_(O.top, 0.62), "#1c1412"), 0);
      }
      if (O.print === "绞花") {
        const y0 = BAG.r[0][0], L2 = [[2e-3, 0], [0.04, 0.034], [0.04, 0.074], [2e-3, 0.04]], hi = K("#" + hex(O.top).lerp(hex("#b98f62"), 0.3).getHexString()), R2 = [[-65e-4, 0], [65e-4, 0], [65e-4, 1], [-65e-4, 1]];
        put(torso, geo(loft([[y0 - 4e-3, rr(y0)[0] * 0.97, rr(y0)[1] * 0.97], [y0, rr(y0)[0] + 7e-3, rr(y0)[1] + 7e-3], [y0 + 0.05, rr(y0 + 0.05)[0] + 7e-3, rr(y0 + 0.05)[1] + 7e-3], [y0 + 0.054, rr(y0 + 0.05)[0] * 0.97, rr(y0 + 0.05)[1] * 0.97]], 8)), K("#" + hex(O.top).lerp(hex("#b98f62"), 0.16).getHexString()), "body");
        for (let y = y0 + 0.066; y < 0.735; y += 0.05) for (const a of [0, Math.PI]) {
          stick(L2, a, y, 7e-3, hi, 0, 1.02);
          stick(flip2(L2), a, y, 7e-3, hi, 0, 1.02);
        }
        for (const w of [-0.6, 0.6, Math.PI - 0.6, Math.PI + 0.6]) for (let y = y0 + 0.066; y < 0.72; y += 0.0535) stick(R2.map(([x, q]) => [x, q * 0.054]), w * (y > 0.6 ? 1.1 : 1), y, 5e-3, hi, 0);
      } else if (O.print === "大黄鸭" && !BAG.bib && !BAG.bare) {
        const yb = BAG.r[0][0], Y = yb + (BAG.in || BAG.cr === 2 ? 0.165 : 0.215), k = (BAG.in || BAG.cr ? 1.45 : 1.8) * (O.neck ? 0.86 : 1), pat = (P, x0, y0, off, m) => {
          const f = (o2) => P.map(([x, y]) => {
            const Q = y0 * k + y * k, X2 = x0 * k + x * k + 0.018 * k, [rx, rz] = rr(Y + Q), e = Math.max(0, Math.abs(X2) - rx * 0.36);
            return [X2, Y + Q, rz * C8 + o2 - e * 0.45];
          });
          const o = new T.Mesh(geo(skin([f(off - 0.02), f(off)])), m);
          o.name = "button";
          torso.add(o);
        }, y_ = K0("#f7cb45"), b_ = K0("#ee8538"), e_ = K0("#2b1d1a"), w_ = K0("#e8b23a");
        const rd2 = (P, n = 1) => {
          while (n--) P = P.flatMap((a, i) => {
            const b = P[(i + 1) % P.length], m = (u) => [a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u];
            return [m(0.25), m(0.75)];
          });
          return P;
        };
        pat(rd2([[-0.072, 2e-3], [-0.056, -0.052], [0, -0.066], [0.054, -0.052], [0.072, -4e-3], [0.094, 0.048], [0.04, 0.022], [-0.01, 0.034]], 2), 0, 0, 0.014, y_);
        pat(rd2([[-0.02, 4e-3], [-8e-3, -0.034], [0.036, -0.036], [0.056, 6e-3]], 2), 0, 0, 0.018, w_);
        pat(rd2(hexa(0.046, 0.2), 1), -0.032, 0.044, 0.018, y_);
        pat(rd2([[-0.026, 0.018], [-0.068, 0.01], [-0.068, -8e-3], [-0.026, -0.014]], 1), -0.032, 0.038, 0.022, b_);
        pat(rd2(hexa(95e-4), 1), -0.041, 0.054, 0.024, e_);
      } else if (O.print && !BAG.bib && !BAG.bare) {
        const y0 = (BAG.hem || BAG.r[0][0]) + 0.075, y1 = O.neck ? 0.62 : 0.72, duck = O.print === "小黄鸭", dy = duck ? 0.15 : 0.095, Y_ = K0("#f7cb45"), B_ = K0("#ee8538"), E_ = K0("#2b1d1a"), D_ = K0(O.accent);
        let n = 0;
        for (let y = y0; y < y1; y += dy, n++) {
          const r = (rr(y)[0] + rr(y)[1]) / 2, m = Math.max(3, Math.round(r * Math.PI * 2 / (duck ? 0.185 : 0.12)));
          for (let i = 0; i < m; i++) {
            const a = (i + (n % 2 ? 0.5 : 0)) / m * Math.PI * 2 + (duck && !BAG.in ? 0.12 : 0), w_ = Math.atan2(Math.sin(a), Math.cos(a));
            if (BAG.in && Math.abs(w_) > (duck ? 0.62 : 0.8) && Math.abs(w_) < 2.3) continue;
            if (!duck) stick(hexa(0.021), a, y, 5e-3, D_, 0);
            else {
              stick([[-0.05, -4e-3], [-0.03, -0.04], [0.034, -0.04], [0.056, -0.01], [0.066, 0.026], [0.02, 8e-3]], a, y, 6e-3, Y_, 0, 0.95);
              stick(hexa(0.03), a - 0.027 / r, y + 0.028, 8e-3, Y_, 0, 0.95);
              stick([[-0.024, 0.012], [-0.054, 0], [-0.024, -0.012]], a - 0.027 / r, y + 0.026, 0.01, B_, 0, 0.95);
              stick(hexa(62e-4), a - 0.034 / r, y + 0.036, 0.012, E_, 0, 1);
            }
          }
        }
      }
    } else if (nk) {
      put(torso, geo(loft([[0.21, 0.095, 0.09, 4e-3], [0.25, 0.14, 0.128, 0.018], [0.31, 0.166, 0.148, 0.04], [0.37, 0.177, 0.156, 0.058], [0.45, 0.179, 0.16, 0.066], [0.53, 0.168, 0.152, 0.056], [0.62, 0.146, 0.134, 0.032], [0.74, 0.112, 0.104, 2e-3], [0.96, 0.062, 0.06, 0]].map(([y, x, z, f]) => {
        const w = 1 + (bl2 - 1) * Math.max(0, 1 - Math.abs(y - 0.44) / 0.3);
        const p = (f * (c.body.tum ?? 1) * 1.15 + z * (w - 1) * 0.6) / 2;
        return [y, x * cb * w, (z + p) * cb, p * cb];
      }), 9)), top, "body");
      if (X("围巾")) {
        put(torso, geo(loft([[0.7, 0.146, 0.138], [0.722, 0.196, 0.186], [0.8, 0.18, 0.17], [0.85, 0.12, 0.114]], 9)), K(O.scarf), "scarf");
        const t2 = new T.Group();
        t2.position.set(0.078, 0.735, 0.165);
        t2.rotation.set(-0.06, 0, 0.12);
        torso.add(t2);
        put(t2, geo(loft([[-0.25, 0.052, 0.02], [-0.23, 0.056, 0.024], [0, 0.04, 0.022], [0.02, 0.03, 0.018]], 4, 0.5)), K(O.scarf), "scarf");
      }
    } else if (tri_) {
      const rs = [[0.35, 0.205, 0.18], [0.4, 0.214, 0.187], [0.96, 0.058, 0.058]];
      put(torso, X("条纹") ? band(rs, 8, 9) : geo(loft(rs, 8)), X("条纹") ? paint("#ffffff", "#9a6a62", { vc: 1 }) : top, "body");
      if (X("外套")) put(torso, geo(wrap(24, 336, [[0.31], [0.42], [0.785]], 0.034, 12)), K(O.coat), "coat");
      if (X("围裙")) {
        put(torso, geo(wrap(-62, 62, [[0.285, 0.98], [0.46, 1]], 0.026, 6)), K(O.accent), "apron");
        put(torso, geo(wrap(-34, 34, [[0.42, 1], [0.69, 1.05]], 0.03, 4)), K(O.accent), "apron");
      }
      if (X("扣子")) for (const y of [0.45, 0.54, 0.63]) {
        const b = new T.Group();
        b.position.set(0, y, BZ(y) + (X("围裙") ? 0.03 : 4e-3));
        torso.add(b);
        put(b, geo(loft([[-0.018, 0.012, 8e-3], [0, 0.02, 0.014], [0.018, 0.012, 8e-3]], 6)), paint(O.accent === O.top ? "#fff" : "#3a2a26", "#1c1412"), "button");
      }
      if (X("围巾")) {
        put(torso, geo(loft([[0.69, 0.15, 0.142], [0.712, 0.192, 0.182], [0.79, 0.176, 0.166], [0.84, 0.118, 0.112]], 9)), K(O.scarf), "scarf");
        const t2 = new T.Group();
        t2.position.set(0.078, 0.725, 0.158);
        t2.rotation.set(-0.16, 0, 0.12);
        torso.add(t2);
        put(t2, geo(loft([[-0.27, 0.052, 0.02], [-0.25, 0.056, 0.024], [0, 0.04, 0.022], [0.02, 0.03, 0.018]], 4, 0.5)), K(O.scarf), "scarf");
      }
      if (X("白领子")) for (const s of [-1, 1]) {
        const z = X("外套") || X("围裙") ? 0.018 : 0, f = [[s * 6e-3, 0.8, 0.112 + z], [s * 0.128, 0.79, 0.075 + z], [s * 0.088, 0.655, 0.148 + z]], b = f.map(([x, y, q]) => [x * 0.9, y + 0.01, q - 0.03]);
        put(torso, geo(skin(s > 0 ? [b, f] : [f, b])), paint("#fbf7f0", "#cbb9b6", { side: T.DoubleSide }), "collar");
      }
      if (!X("围巾") && !X("白领子")) put(torso, geo(loft([[0.8, 0.104, 0.1], [0.855, 0.116, 0.11], [0.93, 0.082, 0.08]], 8)), X("条纹") ? K(O.accent) : K(O.collar), "body");
    } else {
      put(torso, geo(loft([[0.36, 0.225, 0.185], [0.42, 0.262, 0.215], [0.6, 0.235, 0.2], [0.8, 0.185, 0.165], [0.9, 0.14, 0.13]], 9)), top, "body");
      put(torso, geo(loft([[0.77, 0.175, 0.16], [0.84, 0.215, 0.195], [0.93, 0.2, 0.18]], 9)), K(O.collar), "body");
    }
    const HD = c.body.hands;
    const arms = [], legs = [];
    if (c.body.legs === "章鱼") for (let i = 0; i < 6; i++) {
      const l = new T.Group();
      l.rotation.y = (i + 0.5) / 6 * Math.PI * 2;
      l.position.y = lg;
      const u = i % 2 ? 0.05 : 0;
      horn([[0.04, 0.06, 0, 0.1], [0.13, -0.06, 0, 0.085], [0.24, -0.17, 0, 0.066], [0.36, -0.215, 0, 0.046], [0.46, -0.17 + u, 0, 0.028], [0.5, -0.08 + u, 0]], 0.9, [l, bot, null]);
      legs.push(l);
      low.add(l);
    }
    for (const s of [-1, 1]) {
      const a = new T.Group();
      a.position.set(s * (tri_ ? 0.07 : 0.17), tri_ ? 0.735 : 0.75, tri_ ? 0.055 : 0.03);
      const dense = (R2) => [...R2.slice(0, -1), ...[-0.32, -0.278, -0.238, -0.198, -0.15].filter((y) => y > R2.at(-2)[0] + 0.02).map((y) => {
        const [p, q] = [R2.at(-2), R2.at(-1)], t2 = (y - p[0]) / (q[0] - p[0]);
        return [y, mix(p[1], q[1], t2), mix(p[2], q[2], t2)];
      }), R2.at(-1)];
      put(a, nk ? geo(loft([[-0.385, 0.05, 0.053], [-0.24, 0.052, 0.056], [-0.1, 0.044, 0.048], [0.02, 0.03, 0.032]].map(([y, x, z]) => [y, x * cl, z * cl]), 7)) : X("条纹") && tri_ && !X("外套") ? band([[-0.4, 0.062, 0.066], [-0.375, 0.068, 0.072], [0, 0.026, 0.03]], 6, 6) : geo(loft(tri_ ? dense(BAG?.sl ? [[-0.6, 0.092, 0.086], [-0.56, 0.106, 0.098], [0, 0.026, 0.03]] : HD === "萌袖" ? [[-0.52, 0.112, 0.104], [-0.48, 0.12, 0.112], [0, 0.026, 0.03]] : HD === "尖" ? [[-0.42, 0.074, 0.078], [-0.39, 0.08, 0.084], [0, 0.024, 0.028]] : [[-0.4, 0.062, 0.066], [-0.375, 0.068, 0.072], [0, 0.026, 0.03]]) : [[-0.4, 0.082, 0.082], [-0.36, 0.104, 0.104], [-0.2, 0.088, 0.092], [0, 0.066, 0.072], [0.04, 0.04, 0.045]], tri_ ? 6 : 7)), tri_ ? sleeve : top, "arm");
      put(a, nk ? geo(loft([[-0.478, 0.028, 0.03], [-0.452, 0.05, 0.053], [-0.405, 0.056, 0.059], [-0.365, 0.049, 0.052]].map(([y, x, z]) => [y, x * cl, z * cl]), 7)) : geo(loft(tri_ ? { "萌袖": [[-0.555, 0.034, 0.036], [-0.54, 0.056, 0.058], [-0.47, 0.06, 0.062]], "尖": [[-0.58, 8e-3, 0.01], [-0.46, 0.05, 0.054], [-0.4, 0.056, 0.06]], "大手": [[-0.6, 0.05, 0.052], [-0.565, 0.098, 0.09], [-0.47, 0.108, 0.098], [-0.4, 0.07, 0.07], [-0.37, 0.044, 0.048]] }[HD] || [[-0.482, 0.028, 0.03], [-0.455, 0.051, 0.054], [-0.405, 0.055, 0.058], [-0.37, 0.042, 0.045]] : [[-0.5, 0.036, 0.036], [-0.465, 0.068, 0.07], [-0.41, 0.078, 0.08], [-0.36, 0.062, 0.062]], tri_ ? 6 : 7)), sk2, "hand");
      if (HD === "大手") {
        const t2 = new T.Group();
        t2.position.set(-s * 0.085, -0.44, 0.05);
        t2.rotation.z = -s * 1.9;
        a.add(t2);
        put(t2, geo(loft([[-0.1, 0.018, 0.02], [-0.07, 0.04, 0.04], [0.02, 0.04, 0.042]], 6)), sk2, "hand");
      }
      if (O.ring && s > 0 && HD === "圆") {
        const zf = tri_ ? 0.06 * cl : 0.083, W = tri_ ? 0.026 : 0.034, H = 0.0135, D = 0.012, c_ = Math.cos(0.5), n_ = Math.sin(0.5), V = (x, y, z) => [x * c_ - y * n_ + (tri_ ? 0.012 : 0.02), x * n_ + y * c_ - (tri_ ? 0.424 : 0.428), zf - Math.abs(x) * 0.35 + z], F = [[-W, -H], [W, -H], [W, H], [-W, H]], f = F.map(([x, y]) => V(x, y, D)), b = F.map(([x, y]) => V(x, y, -0.03)), t2 = [[f[0], f[1], f[2]], [f[0], f[2], f[3]]];
        for (let i = 0; i < 4; i++) {
          const k2 = (i + 1) % 4;
          t2.push([b[i], b[k2], f[k2]], [b[i], f[k2], f[i]]);
        }
        put(a, geo(t2), paint(O.ring, "#8d95a5"), "ring");
      }
      if (BAG?.arm === 0) a.traverse((o) => {
        if (o !== a) o.visible = false;
      });
      if (BAG?.sl) a.children.forEach((o) => {
        if ((o.name || o.userData.of) === "hand") o.visible = false;
      });
      if (BAG?.bare) a.children.forEach((o) => {
        if ((o.name || o.userData.of) === "arm" && o.material === sleeve) o.material = sk2;
      });
      arms.push(a);
      torso.add(a);
      if (c.body.legs === "章鱼") continue;
      const l = new T.Group(), pants = O.bottom === "裤子" && !BAG || !!BAG?.lg || !!BAG?.cr, G = c.body.legs, pm = BAG?.cr === 1 ? top : pants ? bot : sk2;
      l.position.set(s * ({ "喇叭": 0.092, "V": 0.08, "脚尖": 0.076, "并腿": 0.074 }[G] || 0.086) * (pants ? 1 : 0.92), lg, 0);
      l.scale.y = lg / LEG0;
      if (BAG?.lg) l.position.x = s * BAG.lg[1] * 1;
      if (BAG?.cr) l.position.x = s * 0.103;
      const k = pants ? 1 : 0.8;
      const LEG = { "V": [[-0.42, 0.016, 0.022, 0.012], [-0.22, 0.062, 0.078], [-0.02, 0.092, 0.116], [0.04, 0.06, 0.09]], "U": [[-0.42, 0.044, 0.05], [-0.39, 0.072, 0.08], [-0.32, 0.084, 0.092], [-0.1, 0.084, 0.094], [0.02, 0.088, 0.112], [0.05, 0.06, 0.09]], "喇叭": [[-0.42, 0.092, 0.104, 0.01], [-0.36, 0.089, 0.1, 0.01], [-0.02, 0.078, 0.1], [0.04, 0.05, 0.08]], "脚尖": [[-0.42, 0.07, 0.104, 0.04, 0.016], [-0.35, 0.062, 0.092, 0.03, 6e-3], [-0.2, 0.06, 0.076, 0.01, -4e-3], [-0.02, 0.086, 0.112], [0.04, 0.06, 0.09]], "并腿": [[-0.42, 0.06, 0.086, 0.02, 0.012], [-0.3, 0.074, 0.092, 0.01, 4e-3], [-0.12, 0.086, 0.104], [0.03, 0.092, 0.112], [0.05, 0.06, 0.09]], "爪": [[-0.33, 0.052, 0.06, 4e-3], [-0.18, 0.064, 0.078], [-0.02, 0.09, 0.114], [0.04, 0.06, 0.09]].map(([y, x, z, f = 0]) => [y, x * cl, z * cl, f]), "带鞋": [[-0.34, 0.09, 0.098], [-0.3, 0.099, 0.108], [-0.1, 0.088, 0.108], [0.03, 0.09, 0.13], [0.06, 0.06, 0.09]] }[G];
      if (BAG?.cr) LEG.splice(0, 9, ...O.leg === "尖" ? [[-0.42, 0.022, 0.036, 0.014, 0.018], [-0.31, 0.05, 0.082, 0.01, 0.016], [-0.16, 0.088, 0.126, 2e-3, 0]] : [[-0.42, 0.044, 0.056, 0.012, 0.012], [-0.34, 0.062, 0.086, 0.01, 0.012], [-0.18, 0.088, 0.124, 2e-3, 0]], [-0.02, 0.082, 0.12, 0, -6e-3], [0.05, 0.05, 0.07, 0, -0.02]);
      if (BAG?.lg) {
        const [a2, b] = BAG.lg;
        LEG.splice(0, 9, [-0.42, a2 - 6e-3, 0.112, 6e-3], [-0.4, a2, 0.118, 6e-3], [-0.1, b, 0.122], [-0.02, b * 0.7, 0.09], [0.02, b * 0.4, 0.05]);
      }
      const n = BAG?.lg ? 4 : BAG?.cr ? 6 : G === "U" ? 8 : 6;
      put(l, geo(loft(LEG.map(([y, x, z, f = 0, o = 0]) => [y, x * k, z * k, f, o * s]), n)), pm, "leg");
      if (G === "带鞋") put(l, geo(loft([[-0.42, 0.06, 0.1, 0.04], [-0.38, 0.08, 0.128, 0.045], [-0.31, 0.064, 0.076, 0.01]], 7)), sock, "foot");
      if (G === "爪") put(l, geo(loft([[-0.42, 0.04, 0.062, 0.026], [-0.395, 0.06, 0.09, 0.028], [-0.345, 0.06, 0.074, 0.012], [-0.31, 0.05, 0.058, 4e-3]].map(([y, x, z, f]) => [y, x * cl, z * cl, f]), 7)), sock, "foot");
      if (G === "爪") {
        const pad = paint(c.fur.pad || "#e79a96", "#c0707c");
        put(l, geo(loft([[-0.43, 0.02, 0.03, 0.01], [-0.426, 0.034, 0.04, 0.012], [-0.415, 0.03, 0.036, 0.012]].map(([y, x, z, f]) => [y, x * cl, z * cl, f]), 7)), pad, "foot");
      }
      legs.push(l);
      low.add(l);
    }
    if (O.bottom === "裙子" && !BAG) put(torso, geo(loft(tri_ ? [[0.255, 0.262, 0.23], [0.29, 0.272, 0.24], [0.38, 0.21, 0.184], [0.46, 0.16, 0.14]] : [[0.19, 0.3, 0.26], [0.24, 0.315, 0.275], [0.36, 0.245, 0.205], [0.46, 0.2, 0.17]], 9)), bot, "body");
    const tail = new T.Group();
    tail.position.set(0, lg + 0.1, -0.12);
    low.add(tail);
    {
      const b = c.beast.tail, m = (y) => SP ? paint(bc, c.hair.shade, { sp: 1 }) : y === void 0 ? paint(bc, c.hair.shade) : paint(c.beast.tip, c.hair.shade, { dye: 5, dyeC: bc, tipY: y }), P = { "狐狸尾": [[0, 0, 0, 0.05], [0.3, -0.07, -0.1, 0.14], [0.62, 0.02, -0.18, 0.27], [0.82, 0.3, -0.2, 0.38], [0.86, 0.64, -0.2, 0.4], [0.8, 0.96, -0.2, 0.27], [0.68, 1.24, -0.18]], "猫尾": [[0, 0, 0, 0.045], [0.28, -0.1, -0.08, 0.05], [0.62, -0.08, -0.12, 0.058], [0.88, 0.12, -0.14, 0.06], [0.91, 0.4, -0.14, 0.062], [0.96, 0.66, -0.14, 0.062], [1.05, 0.88, -0.14, 0.06]], "松鼠尾": [[0, 0, 0, 0.05], [0.28, -0.06, -0.12, 0.14], [0.62, 0.06, -0.2, 0.3], [0.84, 0.4, -0.24, 0.42], [0.88, 0.84, -0.24, 0.44], [0.9, 1.2, -0.24, 0.36], [1.02, 1.46, -0.24, 0.24], [1.24, 1.62, -0.24]], "狗尾": [[0, 0, 0, 0.05], [0.2, -0.03, -0.08, 0.085], [0.4, 0.08, -0.12, 0.11], [0.49, 0.28, -0.12, 0.1], [0.4, 0.45, -0.12]] }[b], FL2 = b === "狐狸尾" ? 5 : b === "松鼠尾" ? 6 : 0;
      const fluff = (P2, n) => {
        const at = (t2) => {
          const L2 = P2.length - 1, x = clamp(t2, 0, 0.9999) * L2, i = Math.floor(x), f = x - i, q = (k) => P2[clamp(k, 0, L2)];
          return [0, 1, 2, 3].map((j) => {
            const [a, b2, d, e2] = [q(i - 1), q(i), q(i + 1), q(i + 2)].map((v) => v[j] ?? 0);
            return 0.5 * (2 * b2 + (d - a) * f + (2 * a - 5 * b2 + 4 * d - e2) * f * f + (3 * b2 - a - 3 * d + e2) * f * f * f);
          });
        }, R2 = [at(0), at(0.1)].map((p) => [...p, p[3]]);
        for (let i = 0; i < n; i++) {
          const u = mix(0.17, 0.86, i / n), v = mix(0.17, 0.86, (i + 1) / n);
          for (const [t2, k] of [[u + 0.012, 0.84], [mix(u, v, 0.55), 1], [v - 6e-3, 1.2]]) {
            const p = at(t2);
            p[4] = p[3] * (1 + (k - 1) * 0.4) * 0.97;
            p[3] = Math.max(0.03, p[3] * k);
            R2.push(p);
          }
        }
        const e = at(0.9);
        e[4] = e[3] * 0.6;
        e[3] *= 0.62;
        R2.push(e, P2.at(-1));
        return R2;
      };
      if (P) {
        const M = m(b === "狐狸尾" ? 0.74 : b === "猫尾" ? 0.5 : void 0), qk = b === "猫尾" ? 0.9 : 1;
        horn(FL2 ? fluff(P, FL2) : P, qk, [tail, M, null]);
        let acc = 0;
        const Z = P.map((p, i) => {
          if (i) acc += Math.hypot(p[0] - P[i - 1][0], p[1] - P[i - 1][1]);
          const k = acc * (b === "猫尾" ? 0.98 : 0.86);
          return [k * 0.84, k * 0.54, p[2] * 0.6 - 0.02, ...p.slice(3)];
        }), geos = (g) => {
          const L2 = [];
          g.traverse((o) => o.geometry && !L2.includes(o.geometry) && L2.push(o.geometry));
          return L2;
        }, t2 = new T.Group(), t3 = new T.Group();
        horn(FL2 ? fluff(Z, FL2) : Z, qk, [t2, M, null]);
        const len = acc, TH = 3.75, sc = 1, RR = FL2 ? 0.54 : 0.44, kk = TH * RR / len;
        let ac = 0;
        const Y = P.map((p, i) => {
          if (i) ac += Math.hypot(p[0] - P[i - 1][0], p[1] - P[i - 1][1]);
          return [ac * kk, 0, 0, ...p.slice(3).map((w) => w * (FL2 ? 0.62 : 0.95))];
        });
        horn(FL2 ? fluff(Y, FL2) : Y, FL2 ? 0.8 : 1, [t3, M, null]);
        const C = geos(t3), dip = (t5) => {
          const u = clamp((t5 - 1.45) / 1.15, 0, 1), v = clamp((t5 - 3.2) / 0.7, 0, 1);
          return u * u * (3 - 2 * u) - 0.02 * v;
        };
        for (const g of C) {
          const q = g.attributes.position, nn = Object.keys(g.attributes).filter((k) => /norm|smooth|out/i.test(k));
          for (let i = 0; i < q.count; i++) {
            const x = q.getX(i), z = q.getZ(i), t5 = x / RR, r = RR - z, c0 = Math.cos(t5), s0 = Math.sin(t5);
            q.setXYZ(i, r * s0, q.getY(i) * (FL2 ? 0.8 : 1) + (FL2 ? 0.135 + 0.085 * Math.min(1, t5 / 1.6) : 0.095) - (FL2 ? 0.105 : 0.115) * dip(t5), RR - 0.02 - r * c0);
            for (const k of nn) {
              const a = g.attributes[k], nx = a.getX(i), nz = a.getZ(i);
              if (a.itemSize >= 3) a.setXYZ(i, nx * c0 - nz * s0, a.getY(i), nx * s0 + nz * c0);
            }
          }
        }
        const t4 = new T.Group();
        if (FL2) {
          const G = P.map((p, i) => {
            const u = i / (P.length - 1);
            return [1.46 * u, 0.02 + 0.24 * u + 0.5 * u ** 4, -0.02 - 0.1 * u, ...p.slice(3)];
          });
          horn(fluff(G, FL2), qk, [t4, M, null]);
        }
        const E4 = geos(t4), A = geos(tail), B = geos(t2), ok = (g, h) => h && h.attributes.position.count === g.attributes.position.count, ks = (g) => Object.keys(g.attributes).filter((k) => /pos|norm|smooth|out/i.test(k));
        tail.userData.st = !FL2;
        tail.userData.mo = A.map((g, i) => {
          const n = g.attributes.position, uv = new Float32Array(n.count * 2);
          for (let v = 0; v < n.count; v++) uv[v * 2 + 1] = n.getY(v);
          g.setAttribute("uv", new T.BufferAttribute(uv, 2));
          return { g, L: ks(g).map((k) => [k, g.attributes[k].array.slice(), !FL2 && ok(g, B[i]) ? B[i].attributes[k].array : null, ok(g, C[i]) ? C[i].attributes[k].array : null, FL2 && ok(g, E4[i]) ? E4[i].attributes[k].array : null]) };
        });
      }
      if (b === "兔尾") {
        tail.position.x = 0.2;
        put(tail, geo(loft([[-0.13, 0.05, 0.05], [-0.08, 0.12, 0.12], [0.04, 0.14, 0.14], [0.13, 0.06, 0.06]], 7)), paint(c.beast.tip, "#cbb9b6"), "horn");
      }
      tail.traverse((o) => {
        if (o.name) o.name = "tail";
        if (o.userData.of) o.userData.of = "tail";
      });
    }
    if (SP) {
      group.updateWorldMatrix(true, true);
      const gi = group.matrixWorld.clone().invert(), dy = new T.Matrix4().makeTranslation(0, 1.3 - HY, 0);
      group.traverse((o) => {
        if (o.material?.uniforms?.toC) {
          const h = (() => {
            let q = o;
            while (q && q !== head) q = q.parent;
            return q;
          })();
          o.material.uniforms.toC.value.multiplyMatrices(gi, o.matrixWorld);
          if (h) o.material.uniforms.toC.value.premultiply(dy);
        }
      });
    }
    ZG.tail = tail;
    ZG.dense = (on, L2) => group.traverse((o) => {
      if (!o.isMesh || o.userData.of) return;
      let t2 = o;
      while (t2 && t2 !== tail) t2 = t2.parent;
      if (t2) return;
      const ud = o.userData, sib = (from, to) => {
        for (const l of o.parent.children) if (l !== o && l.userData.of === o.name && l.geometry === from) l.geometry = to;
      };
      if (on) {
        if (!ud.zg0) {
          ud.zg0 = o.geometry;
          ud.zgd = Array.isArray(o.material) || o.geometry.attributes.position.count > 2e4 ? null : zSplit(T, o.geometry, o.matrixWorld, L2);
        }
        const g = ud.zgd;
        if (g && o.geometry !== g) {
          sib(ud.zg0, g);
          o.geometry = g;
        }
      } else if (ud.zg0) {
        if (ud.zgd) {
          sib(ud.zgd, ud.zg0);
          o.geometry = ud.zg0;
          ud.zgd.dispose();
        }
        delete ud.zg0;
        delete ud.zgd;
      }
    });
    tail.traverse((o) => {
      if (!o.isMesh) return;
      const m = o.material, v = new T.Vector3();
      o.onBeforeRender = () => {
        if (!ZU.zz.value.y && !ZU.zw.value.w && !ZU.zp.value.y) return;
        ZU.zr.value.set(1, tail.getWorldPosition(v).y);
        m.uniformsNeedUpdate = true;
      };
      o.onAfterRender = () => {
        if (ZU.zr.value.x) {
          ZU.zr.value.x = 0;
          m.uniformsNeedUpdate = true;
        }
      };
    });
    peeking = 0;
    parts = { torso, ears, tail, sit, head, low, arms, legs, aho, fm, HY, neck: HY - 0.68 * R.hy, rest: (BAG ? BAG.rest || (BAG.in ? 0.13 : 0.24) : tri_ ? 0.37 : 0.46) + ({ "萌袖": 0.1, "大手": 0.34 }[HD] || 0) };
  }
  build(input);
  const SH = 0.112;
  const ELB = -0.238, bendArm = (a, s, side, fwd, len, fat) => {
    const key = [side, fwd, len, fat].map((v) => v.toFixed(2)).join(), E = ELB * len;
    if (a.userData.k === key) return;
    a.userData.k = key;
    a.traverse((o) => {
      const g = o.geometry;
      if (!g || g.userData.k === key) return;
      g.userData.k = key;
      const P = g.attributes.position, B = g.userData.rest ??= P.array.slice(), off = o.parent === a ? null : o.parent;
      if (off) return;
      for (let i = 0; i < P.count; i++) {
        let x = B[i * 3] * fat, y = B[i * 3 + 1], z = B[i * 3 + 2] * fat;
        y = y > -0.37 ? y * len : y - 0.37 * (len - 1);
        const t2 = clamp((E + 0.035 - y) / 0.07, 0, 1), A = side * s * t2, F = -fwd * t2;
        if (t2 > 0) {
          let v = y - E;
          const x1 = x * Math.cos(A) - v * Math.sin(A), v1 = x * Math.sin(A) + v * Math.cos(A);
          x = x1;
          v = v1 * Math.cos(F) - z * Math.sin(F);
          z = v1 * Math.sin(F) + z * Math.cos(F);
          y = v + E;
        }
        P.setXYZ(i, x, y, z);
      }
      P.needsUpdate = true;
      g.computeVertexNormals();
    });
  };
  const UP = { r: 0.52, er: 0.8, tilt: -0.1, face: "happy" }, DOWN = { r: 0.52, er: 0.05, tilt: -0.05, lag: -0.14, face: "happy" };
  const LOOK = { nod: -0.27, yaw: 0.26 }, RUB = (tilt, x) => ({ nod: 0.24, yaw: 0.26, tilt, x, l: 0.12, r: 0.12, sq: -0.06, lag: tilt * 1.6, face: "blink" });
  const HIP = { l: 0.74, r: 0.74, el: -1.52, er: -1.52, nod: -0.06 }, TUM = { l: 0.1, r: 0.1, el: -1, er: -1, sl: 0.55, sr: 0.55, nod: 0.01, sq: -0.05 }, OPEN = { ...LOOK, len: 1.1, lenl: 1.1, nod: -0.34, l: 1.34, r: 1.34, al: 1.04, ar: 0.52, lean: 0.1, sq: 0.07, n: 3 }, GO = (k, o = {}) => ({ ...OPEN, l: 1.34 + k * 0.26, r: 1.34 - k * 0.26, al: 1.04 + k * 0.1, ar: 0.52 - k * 0.1, tilt: -k * 0.08, lag: k * 0.14, x: k * 0.04, ...o });
  const RUN = (k, o = {}) => ({ spin: 0.13, yaw: -0.42, lean: 0.05, y: 0.07, ll: k * 0.66, lr: -k * 0.66, l: 0.3, r: 0.3, al: -k * 1.2, ar: k * 1.2, el: 0.2, er: 0.2, tilt: k * 0.04, lag: 0.22, face: "happy", ...o }), SIT = (k, o = {}) => ({ y: -0.155, nod: -0.14, yaw: 0.18, ll: 1.45 + k * 0.28, lr: 1.45 - k * 0.28, ol: 0.1, or: 0.1, l: 0.16, r: 0.16, tilt: k * 0.05, lag: -k * 0.08, ...o });
  const LEAN = 1.46, HD_ = -1.34, reach = (s, [x, y, z]) => {
    const n = Math.hypot(x, y, z), cH = Math.cos(-HD_), sH = Math.sin(-HD_), X = (x * cH + z * sH) / n, Z0 = (-x * sH + z * cH) / n, cL = Math.cos(-LEAN), sL = Math.sin(-LEAN), Y = y / n * cL - Z0 * sL, Z = y / n * sL + Z0 * cL;
    return [Math.acos(clamp(-Y, -1, 1)), Math.atan2(Z, s * X)];
  };
  const PR = ({ hl = 0, hr = 0, ...o } = {}) => {
    const [a, b] = reach(-1, [-0.9, -0.12 + hl, 0.42]), [d, e] = reach(1, [0.25, -0.1 + hr, 0.95]);
    return { lean: LEAN, nod: -LEAN + 0.04, spin: (HD_ + Math.PI / 12) / Math.PI / 2, yaw: -HD_ + 0.04, x: 0.55, y: 0.13, l: a - 0.37, al: b, r: d - 0.37, ar: e, len: 0.95, lenl: 0.95, ll: -0.35, lr: -0.7, ...o };
  };
  const PK = (o = {}) => ({ peek: 1, spin: 1 / 24, y: -0.8, hl: 0, hr: 0, ...o });
  const LINES = { "抱抱": "抱抱！" };
  const ACTS = { "挥手": [[4, {}], [2, { sq: -0.08, tilt: 0.05 }], [3, UP], [3, DOWN], [3, UP], [3, DOWN], [4, UP], [2, { sq: -0.05, r: 0.2 }], [4, {}]], "叉腰": [[4, {}], [2, { sq: -0.1, l: 0.3, r: 0.3 }], [9, HIP], [1, { ...HIP, face: "blink" }], [5, { ...HIP, tilt: -0.1, lag: -0.12 }], [5, { ...HIP, tilt: 0.1, lag: 0.12 }], [2, { sq: -0.05 }], [4, {}]], "捂肚子": [[4, {}], [2, { sq: -0.06, nod: 0.08, face: "blink" }], [6, TUM], [4, { ...TUM, tilt: 0.1, face: "m:波浪" }], [4, { ...TUM, tilt: -0.06, face: "m:波浪" }], [2, { ...TUM, face: "blink" }], [4, {}]], "趴": [[6, PR()], [3, PR({ ll: -0.1, lr: -1.2 })], [3, PR({ ll: -1.2, lr: -0.1 })], [3, PR({ ll: -0.1, lr: -1.2 })], [3, PR({ ll: -1.2, lr: -0.1 })], [1, PR({ face: "blink" })], [8, PR({ tilt: 0.1, lag: 0.1 })], [1, PR({ tilt: 0.1, face: "blink" })], [4, PR({ tilt: 0.1 })]], "扒": [[44, PK()], [1, PK({ face: "blink" })], [58, PK()], [1, PK({ face: "blink" })], [1, PK()], [1, PK({ face: "blink" })], [50, PK()], [1, PK({ face: "blink" })], [70, PK({ tilt: 0.05 })], [1, PK({ tilt: 0.05, face: "blink" })], [40, PK({ tilt: 0.05 })], [14, PK({ face: "blink" })]], "扒左": [[1, PK({ hl: 0.34 })], [1, PK({ hl: -0.05, tilt: 0.05, lag: 0.2, y: -0.85 })], [1, PK()]], "扒右": [[1, PK({ hr: 0.34 })], [1, PK({ hr: -0.05, tilt: -0.05, lag: -0.2, y: -0.85 })], [1, PK()]], "啪左": [[1, PR({ hl: 1, face: "n" })], [1, PR({ hl: -0.16, sq: -0.05, tilt: 0.05, lag: 0.2 })], [1, PR({ hl: 0.02 })]], "啪右": [[1, PR({ hr: 1.1, face: "n" })], [1, PR({ hr: -0.16, sq: -0.05, tilt: -0.05, lag: -0.2 })], [1, PR({ hr: 0.02 })]], "跑": [[3, {}], [1, { sq: -0.1 }], ...[1, -1, 1, -1, 1, -1].flatMap((k) => [[2, RUN(k)], [1, RUN(k * 0.25, { y: 0, sq: -0.06 })]]), [2, { sq: -0.08, face: "happy" }], [4, {}]], "坐": [[4, {}], [2, { sq: -0.14, face: "blink" }], [1, { y: 0.1, sq: 0.08, ll: 0.7, lr: 0.7, l: 0.5, r: 0.5, lag: 0.2 }], [2, SIT(0, { sq: -0.12, lag: -0.3, face: "blink" })], [4, SIT(0)], ...[1, -1, 1, -1, 1, -1].map((k) => [3, SIT(k)]), [1, SIT(0, { face: "blink" })], [8, SIT(0, { tilt: 0.14, lag: 0.1 })], [2, { sq: -0.1 }], [3, {}]], "抱抱": [[5, LOOK], [2, { ...LOOK, sq: -0.12, face: "blink" }], [2, GO(1, { n: 1, face: "m:啊" })], [1, GO(1, { n: 1, face: "m:哦", sq: 0.02 })], [2, GO(-1, { n: 2, face: "m:啊" })], [1, GO(-1, { n: 2, face: "m:哦", sq: 0.02 })], [2, GO(1, { face: "happy" })], [2, GO(-1, { face: "happy" })], [2, GO(1, { face: "happy" })], [2, GO(-1, { face: "happy" })], [3, { ...OPEN, sq: 0 }], [1, { ...OPEN, sq: 0, face: "blink" }], [8, { ...OPEN, sq: 0, tilt: 0.16, lag: 0.12 }], [3, LOOK]], "蹦": [[4, {}], [3, { sq: -0.18, nod: 0.08, l: 0.1, r: 0.1, face: "blink" }], [1, { sq: 0.16, y: 0.22, l: 0.7, r: 0.7, lag: 0.35, face: "happy" }], [4, { y: 0.46, l: 1.05, r: 1.05, lag: -0.15, face: "happy" }], [1, { sq: 0.1, y: 0.14, l: 0.6, r: 0.6, lag: -0.45, face: "happy" }], [3, { sq: -0.2, lag: 0.4, l: 0.25, r: 0.25, nod: 0.07, face: "happy" }], [2, { sq: 0.05, lag: -0.15, face: "happy" }], [4, {}]], "转圈": [[4, {}], [2, { sq: -0.1, spin: -0.06 }], [2, { spin: 0.25, l: 0.6, r: 0.6, y: 0.04, face: "happy" }], [2, { spin: 0.5, l: 0.7, r: 0.7, y: 0.06 }], [2, { spin: 0.75, l: 0.6, r: 0.6, y: 0.04, face: "happy" }], [2, { sq: -0.12, l: 0.3, r: 0.3, lag: -0.35, face: "happy" }], [3, { sq: 0.03, lag: 0.12, face: "happy" }], [4, {}]], "歪头": [[5, {}], [2, { face: "blink" }], [7, { tilt: 0.24, lag: 0.12 }], [2, { tilt: 0.24, face: "blink" }], [5, { tilt: 0.24 }], [2, { tilt: -0.04, lag: -0.12, face: "blink" }], [4, {}]], "蹭蹭": [[5, { yaw: -0.3 }], [2, { yaw: -0.05, face: "blink" }], [7, LOOK], [1, { ...LOOK, face: "blink" }], [2, LOOK], [1, { ...LOOK, face: "blink" }], [4, LOOK], [7, { ...LOOK, tilt: 0.24, lag: 0.14 }], [1, { ...LOOK, tilt: 0.24, face: "blink" }], [4, { ...LOOK, tilt: 0.24 }], [2, { yaw: 0.2, nod: 0.05, face: "blink", sq: -0.03 }], [3, RUB(0, 0)], [2, RUB(0.17, -0.03)], [2, RUB(-0.13, 0.03)], [2, RUB(0.17, -0.03)], [2, RUB(-0.13, 0.03)], [4, RUB(0.12, -0.02)], [2, { yaw: 0.2, nod: 0.04, face: "blink", sq: 0.03, lag: -0.2 }], [7, { ...LOOK, tilt: 0.1, face: "happy" }], [2, { yaw: 0.05, face: "blink" }]] };
  const script = (text, look, base) => {
    const B = base || (look ? LOOK : {}), A = [[4, B]];
    let n = 0;
    for (const ch of text.match(/[a-z][a-z'’]*|./giu) || []) {
      if (/^[a-z]/i.test(ch)) {
        for (const [t2, k, m] of mouthsEN(ch.replace("’", "'"))) A.push([t2, { ...B, n: n + m, face: "m:" + k, ...t2 > 1 && { sq: 0.025, lag: n % 2 ? 0.1 : -0.1, tilt: (n + m) % 2 ? 0.03 : -0.03 } }]);
        n += ch.length;
        continue;
      }
      n++;
      if (ch === " ") {
        A.push([1, { ...B, n }]);
        continue;
      }
      if (/[，。！？、…～,.!?~]/.test(ch)) A.push([3, { ...B, n }]);
      else for (const [t2, k] of mouths(ch)) A.push([t2, { ...B, n, face: "m:" + k, ...t2 > 1 && { sq: 0.025, lag: n % 2 ? 0.1 : -0.1, tilt: n % 2 ? 0.03 : -0.03 } }]);
    }
    A.push([9, { ...B, n }], [1, { ...B, n, face: "blink" }], [5, { ...B, n }], [3, { ...B }]);
    return A;
  };
  let said = "", act = null, at_ = 0, inner = 0, loopAct = false;
  ACTS["说话"] = script("你好", false);
  const BELLY = 0.18;
  let flatK = 0, flatP = null;
  const BUTT = 0.05;
  const cur = {}, vel = {}, OM = 17, ZE = 0.66;
  let raw = null;
  function smooth(p, dt) {
    raw = p;
    const o = { ...p };
    for (const k in p) {
      if (k === "n" || k === "peek" || typeof p[k] !== "number") continue;
      if (cur[k] === void 0) {
        cur[k] = p[k];
        vel[k] = 0;
      }
      if (k === "spin") cur[k] += Math.round(p[k] - cur[k]);
      vel[k] += ((p[k] - cur[k]) * OM * OM - 2 * ZE * OM * vel[k]) * dt;
      cur[k] += vel[k] * dt;
      o[k] = cur[k];
    }
    hold = o.sq;
    return o;
  }
  const pose = (dt) => {
    const p = pose0(dt);
    if (c.frames !== "不抽") {
      raw = p;
      for (const k in cur) delete cur[k];
      return p;
    }
    return smooth({ sq: 0, hl: 0, hr: 0, ...p }, dt);
  };
  const sitDown = (p) => seat && !edge ? Object.assign(p, { y: seat.y + Math.min(0.05, (p.y || 0) * 0.25), ll: seat.ll, lr: seat.lr, ol: seat.ol, or: seat.or, x: (seat.x || 0) + (p.x || 0) * 0.4, tilt: (seat.tilt || 0) * 0.55 + (p.tilt || 0) * 0.8, lean: 0 }) : p;
  function pose0(dt) {
    const z = { ll: 0, lr: 0, ol: 0, or: 0, al: 0, ar: 0, lean: 0, fat: 1, el: 0, er: 0, fl: 0, fr: 0, sl: 0, sr: 0, lenl: 0.88, x: 0, yaw: 0, y: 0, l: 0, r: 0, len: 0.88, tilt: 0, nod: 0, spin: 0, lag: 0 };
    hold = 0;
    if (!act) return sitDown(z);
    const A = ACTS[act], sum = A.reduce((s, q) => s + q[0], 0);
    at_ += dt * 12;
    if (at_ >= sum - 1e-6) {
      if (loopAct) at_ -= sum;
      else {
        act = null;
        return sitDown(z);
      }
    }
    let f = at_ + 1e-4, K = A[0];
    for (const q of A) {
      K = q;
      if (f < q[0]) break;
      f -= q[0];
    }
    const p = { ...z, ...K[1] };
    if (!(K[1].ll > 1)) sitDown(p);
    hold = p.sq || 0;
    mood = p.face || "n";
    mt = 0.05;
    shown = p.n || 0;
    return p;
  }
  let edge = false, roll = 0, sh = 0, sk = 0, TOP = { peek: 1, y: -0.8, rest: -0.97, sp: 0.72 }, LEDGE = { peek: 2, roll: 0.5, hx: 0, hy: 0.66, cx: 0.1, sp: 0.66 };
  const under = (p) => {
    if (!edge) return p;
    const act_ = !p.peek, by = act_ ? p.y * 0.7 : p.y + 0.8, hl = act_ ? clamp((p.l - 0.3) * 0.4, 0, 0.4) : p.hl, hr = act_ ? clamp((p.r - 0.3) * 0.4, 0, 0.4) : p.hr, q = { ...p, lean: 0, hl, hr };
    if (!roll) {
      Object.assign(q, { peek: TOP.peek, y: act_ ? TOP.y + by : TOP.rest + by * 0.5 });
      if (!q.yaw && !q.spin) q.spin = 1 / 24;
      if (TOP.pose) Object.assign(q, TOP.pose, { l: TOP.pose.l + hl * 1.5, r: TOP.pose.r + hr * 1.5 });
      return q;
    }
    const a = LEDGE.roll, H = 1.61;
    Object.assign(q, { peek: LEDGE.peek, yaw: act_ ? p.yaw * 0.3 : 0, spin: 1 / 24, y: LEDGE.hy - H * Math.cos(a) + by * 0.5, x: roll * (H * Math.sin(a) + LEDGE.hx) });
    if (LEDGE.peek === 3) {
      q[roll > 0 ? "l" : "r"] = 1.86;
      q[roll > 0 ? "al" : "ar"] = 0.35;
      q[roll > 0 ? "el" : "er"] = 0;
      if (!act_) {
        q[roll > 0 ? "r" : "l"] = 0.06 + (roll > 0 ? hr : hl) * 2;
        q.nod = 0;
      }
    }
    return q;
  };
  let seat = null, hold = 0, shown = 0, gy = 0, gn = 0, free = true;
  const S = [0, 1].map(() => ({ on: 0, d: 0, p: new T.Vector3(), q: new T.Vector3() }));
  let noArms = false, oneArm = -1, trayOn = false, TR = [1.05, 1.15];
  const arms_ = (i) => parts.arms[i];
  let t = 0, wag = 0, sq = 0, sv = 0, mood = "n", mt = 0, bl = 2;
  return { group, lineU, zig: ZG, armless(b, one = -1) {
    noArms = !!b;
    oneArm = one;
  }, tray(b, t2) {
    trayOn = !!b;
    if (t2) TR = t2;
  }, handAt(v, i = 0) {
    group.updateMatrixWorld(true);
    return arms_(i).localToWorld(v.set(0, -0.46, 0));
  }, data(on) {
    lk.value = on ? 1 : 0;
  }, get doing() {
    return act;
  }, get cfg() {
    return c;
  }, get notes() {
    return notes;
  }, set(next) {
    if (next?.eye?.kind && next.head !== void 0 && !("carry" in next)) next = { ...next, carry: null };
    if (next?.fur?.poly) next = { ...next, fur: { look: null, cut: null, tilt: 0, inw: 0, lite: null, skew: null, rd: null, flop: null, noseKind: null, noseY: null, noseK: null, nose: null, ...next.fur } };
    if (next?.outfit?.top) next = { ...next, outfit: { bag: null, neck: null, btn: 0, print: null, leg: null, ...next.outfit } };
    build(deep(c.fur.poly0 ? { ...c, fur: { ...c.fur, poly: c.fur.poly0 } } : c, next));
  }, outline(px, h, asp, view = 4.28) {
    lineU.w.value = px * 2 / h * c.line.width;
    lineU.asp.value = asp;
    const lw = lineU.w.value * 1.2 * view / 2;
    if (Math.abs(lw - eyeLW) > eyeLW * 0.02) {
      eyeLW = lw;
      for (const k in faces) if (/^(blink|happy|x|@|[MXH]:)/.test(k)) {
        faces[k].dispose();
        delete faces[k];
      }
    }
  }, feel(k, s = 1.5) {
    mood = k;
    mt = s;
  }, poke() {
    sv -= 3;
  }, press(i, p) {
    S[i].on ? S[i].q.copy(p) : (S[i].p.copy(p), S[i].q.copy(p), S[i].on = 1);
  }, release(i) {
    if (S[i].on) {
      S[i].on = 0;
      mood = "happy";
      mt = 1.4;
    }
  }, gaze(yaw, nod) {
    gy = yaw;
    gn = nod;
  }, ledge(top, side) {
    TOP = { ...TOP, ...top };
    LEDGE = { ...LEDGE, ...side };
  }, only(h) {
    group.traverse((o) => {
      if (o.isMesh) {
        if (h) {
          o.userData.v = o.visible;
          const n = o.name || o.userData.of;
          o.visible = o.visible && (n === "hand" || n === "ring");
        } else o.visible = o.userData.v;
      }
    });
  }, seat(o) {
    seat = o || null;
  }, boing(v = 1) {
    sv += v;
  }, peek(b, side = 0) {
    edge = !!b;
    roll = b ? side : 0;
  }, sink(head, hand = head) {
    sh = head;
    sk = hand;
  }, get free() {
    return free;
  }, get mood() {
    return mt > 0 ? mood : "n";
  }, define(name, rows) {
    ACTS[name] = rows;
  }, act(name, loop = false) {
    if (!ACTS[name]) throw new Error("动作可选：" + Object.keys(ACTS).join(" / "));
    act = name;
    at_ = 0;
    loopAct = loop;
    hold = 0;
  }, say(text, { look = false, loop = false, base = null } = {}) {
    said = text;
    ACTS["说话"] = script(text, look, base);
    act = "说话";
    at_ = 0;
    loopAct = loop;
    hold = 0;
    shown = 0;
  }, get line() {
    return LINES[act] ?? said;
  }, get said() {
    return act ? [...LINES[act] ?? (act === "说话" ? said : "")].slice(0, shown).join("") : "";
  }, stop() {
    act = null;
  }, acts: Object.keys(ACTS), keys: (n) => ACTS[n].map((q) => q[0]), get spin() {
    return act || c.frames === "不抽" ? inner * Math.PI * 2 : 0;
  }, snap(r) {
    return c.frames === "不抽" ? r : Math.round(r / (Math.PI / 12)) * Math.PI / 12;
  }, step: { "不抽": 1 / 60, "一拍一": 1 / 24, "一拍二": 1 / 12, "一拍三": 1 / 8, "一拍四": 1 / 6 }, tick(dt) {
    t += dt;
    let press = 0;
    S.forEach((x, i) => {
      x.d += ((x.on ? 0.62 : 0) - x.d) * (1 - Math.exp(-dt * (x.on ? 11 : x.d > 0.12 ? 1.5 : 3.2)));
      x.p.lerp(x.q, 1 - Math.exp(-dt * 12));
      dents.value[i].set(x.p.x, x.p.y, x.p.z, x.d);
      press += x.d;
      if (x.on) {
        mood = "x";
        mt = 0.15;
      }
    });
    sv += ((-press * 0.24 - sq) * 60 - sq * 170 - sv * 9) * dt;
    sq += sv * dt;
    mt -= dt;
    bl -= dt;
    if (bl < -0.13) bl = 1.8 + Math.random() * 3;
    const { head, arms, aho, fm, HY } = parts, p = under(pose(dt)), SM = c.frames === "不抽", b = act ? 0 : SM ? Math.sin(t * 2.1) * 0.9 : Math.sin(t * 2.1) > 0 ? 0.7 : -0.7, sway = act ? 0 : SM ? 0.035 * Math.sin(t * 0.86) : [0, 0.035, 0, -0.035][Math.floor(t * 0.55) % 4], k = 1 + clamp(sq, -0.3, 0.3) + (act || SM ? hold : 0);
    fm.uniforms.map.value = tex(mt > 0 ? mood : bl < 0 && !act ? "blink" : "n");
    group.scale.set(1 / Math.sqrt(k), k, 1 / Math.sqrt(k));
    const z = sway + p.tilt, D = HY - parts.neck;
    free = !act || raw.yaw === 0 && !raw.spin || p.lean > 1 || !!p.peek || edge;
    head.rotation.set(0.03 + p.nod + (free ? gn : 0), p.yaw + (free ? gy : 0), z);
    if (p.lean > 1) {
      const Q = (x, y, w) => new T.Quaternion().setFromEuler(new T.Euler(x, y, w));
      head.quaternion.copy(Q(-p.lean, 0, 0)).multiply(Q(0, p.yaw + gy, 0)).multiply(Q(gn + 0.02, 0, 0)).multiply(Q(0, 0, z));
    }
    head.position.set(0, D, 0).applyEuler(head.rotation);
    head.position.y += parts.neck + b * 0.012;
    aho.rotation.z = -sq * 1.2 + b * 0.03 - p.lag;
    {
      const happy = (mt > 0 ? mood : "n") === "happy", tw = t % 5.3 < 0.1 || t % 5.3 > 0.22 && t % 5.3 < 0.32;
      parts.ears.forEach((g, i) => {
        const s = g.userData.s;
        g.rotation.z = (g.userData.lean || 0) - p.lag * 0.9 - s * (sq * 1.6 + p.y * 0.5 * (g.userData.py ?? 1)) * (g.userData.swing ? -1.2 : 1) + (tw && i === 1 && !g.userData.swing ? -s * 0.16 : 0);
      });
      {
        const fe = p.fe || 0;
        if (fe || parts.fe) {
          const V = c.head !== "人" && (c.fur.poly || CATS[c.head] || CATS["原稿"]), F = parts.face ??= (() => {
            let f = null;
            head.traverse((o) => {
              if (!f && o.isMesh && o.name === "face") f = o;
            });
            return f;
          })();
          if (V && F && parts.fe !== fe) {
            parts.fe = fe;
            const P = F.geometry.attributes.position, r = F.geometry.userData.r0 ??= P.array.slice(), [, , k2, T_, n] = V, y0 = Math.min(k2[1], n[1]), px = k2[0] * 0.72;
            for (let i = 0; i < P.count; i++) {
              let x = r[i * 3], y = r[i * 3 + 1];
              const w = clamp((y - y0) / (T_[1] - y0), 0, 1), e = x < 0 ? -1 : 1;
              if (w > 0) {
                const a = -fe * w * 0.95, X = Math.abs(x) - px, Y = y - y0;
                x = e * (px + X * Math.cos(a) - Y * Math.sin(a));
                y = y0 + X * Math.sin(a) + Y * Math.cos(a);
              }
              P.setXYZ(i, x, y, r[i * 3 + 2]);
            }
            P.needsUpdate = true;
          }
        }
      }
      wag += ((happy ? 1 : 0) - wag) * Math.min(1, dt * 9);
      {
        const U = parts.tail.userData, k2 = p.ts || 0, c1 = p.tc || 0, g1 = p.tg || 0, tt = p.tp && t * 1.45 % 1 < 0.3 ? p.tp : 0, K = k2 + "|" + c1 + (g1 || tt ? "|" + g1 + "|" + tt : "");
        if ((U.k || "0|0") !== K && U.mo) {
          U.k = K;
          for (const { g, L } of U.mo) for (const [n, a, b2, d, e] of L) {
            const t2 = g.attributes[n].array;
            for (let i = 0; i < a.length; i++) t2[i] = a[i] + (b2 ? (b2[i] - a[i]) * k2 : 0) + (d ? (d[i] - a[i]) * c1 : 0) + (e ? (e[i] - a[i]) * g1 : 0);
            if (tt && n === "position" && b2) {
              let L2 = 0;
              for (let i = 0; i < b2.length; i += 3) L2 = Math.max(L2, b2[i] * 0.84 + b2[i + 1] * 0.54);
              for (let i = 0; i < t2.length; i += 3) {
                const w = Math.max(0, ((b2[i] * 0.84 + b2[i + 1] * 0.54) / L2 - 0.62) / 0.38) ** 1.4;
                t2[i] -= 0.54 * tt * w;
                t2[i + 1] += 0.84 * tt * w;
              }
            }
            g.attributes[n].needsUpdate = true;
          }
        }
      }
      {
        const g = parts.tail, y0 = g.userData.y0 ??= g.position.y;
        g.position.y = y0 - (p.tly || 0);
        g.position.z = (g.userData.z0 ??= g.position.z) - (p.tz || 0);
        g.scale.setScalar(p.tlk || 1);
      }
      parts.tail.rotation.y = (p.try || 0) - (p.spin || 0) * Math.PI * 2 * (p.ts || 0) * 0.4;
      parts.tail.rotation.z = (p.tl || 0) - (parts.tail.userData.st ? 0 : (p.ts || 0) * 0.22) - p.lag * 0.8 + b * 0.035 + p.y * -0.5 + wag * 0.2 * Math.sin(t * 13);
    }
    [[0, -1, p.l, p.al, p.sl], [1, 1, p.r, p.ar, p.sr]].forEach(([i, s, up, az, fw]) => {
      if (trayOn && !peeking && p.lean <= 1) {
        up = TR[0] - parts.rest;
        az = TR[1];
        fw = 0;
      }
      const a = arms[i], Y0 = a.userData.y ??= a.position.y;
      const lie = p.lean > 1 || edge && roll;
      az = lie ? az : clamp(az, -1.2, 1.35);
      const out = clamp(parts.rest + b * 0.03 + up, 0.05, lie ? 2.9 : 1.95), F = lie ? 0.5 : 0.5 + clamp(az * 0.5, -0.75, 0.32);
      a.rotation.order = "YZX";
      a.rotation.set(-fw, -s * az, s * out);
      a.position.set(s * SH * Math.cos(F), Y0 - 0.045 * clamp((out - 0.6) / 0.8, 0, 1), SH * 0.95 * Math.sin(F) + fw * 0.05 - (c.body.back ?? 0.055));
    });
    if (parts.legs.length === 2) [[0, -1, p.ll, p.ol], [1, 1, p.lr, p.or]].forEach(([i, s, f, o]) => {
      const g = parts.legs[i], X0 = g.userData.x ??= Math.abs(g.position.x);
      const nk_ = c.body.shape === "光" && f > 1;
      g.rotation.set(-f + (f > 1 ? 0 : c.body.heel ?? 0.1), 0, s * (o + (nk_ ? 0.2 : 0)));
      g.children.forEach((m) => {
        if ((m.name || m.userData.of) === "leg" && c.body.legs === "爪" && !peeking) m.visible = f <= 1;
      });
      g.position.x = s * X0 * (1 - 0.25 * Math.abs(Math.sin(f)));
      const L0 = g.userData.y ??= g.position.y;
      f = clamp(f, p.lean > 1 ? -2 : -0.8, 1.75);
      const sit_ = f > 1;
      const jio = sit_ && c.body.legs === "爪";
      g.scale.x = g.scale.z = jio ? 1.28 : sit_ ? 0.86 : 1;
      g.position.z = (sit_ ? jio ? 0.02 : 0.1 : 0.035 * Math.sin(f)) + (sit_ ? 0 : c.body.hip ?? 0.03);
      g.position.y = L0 - (jio ? 0.045 : sit_ ? 0.115 : 0.035 * Math.abs(Math.sin(f)));
    });
    {
      const F = c.body.legs === "爪" && p.ll > 1 && !p.peek ? BUTT : 0, tall = p.tall || 0, arch = p.arch || 0, K = [F, tall.toFixed(3), arch.toFixed(3)].join();
      if (K !== flatK || parts !== flatP) {
        flatK = K;
        flatP = parts;
        const B = parts.torso, G = /* @__PURE__ */ new Set();
        B.traverse((o) => {
          if (o.geometry && (o.parent === B || o.parent?.parent === B && o.userData.of)) G.add(o.geometry);
        });
        let lo = 1e9;
        for (const g of G) g.userData.r0 ??= g.attributes.position.array.slice();
        B.traverse((o) => {
          if (G.has(o.geometry) && (o.name || o.userData.of) === "body") for (let r = o.geometry.userData.r0, i = 1; i < r.length; i += 3) lo = Math.min(lo, r[i]);
        });
        let pr = [];
        if (tall || arch) {
          const M = /* @__PURE__ */ new Map();
          for (const g of G) {
            if (g.attributes.position.count < 60) continue;
            const r = g.userData.r0;
            for (let i = 0; i < r.length; i += 3) {
              const k2 = r[i + 1].toFixed(2);
              M.set(k2, Math.max(M.get(k2) || 0, Math.abs(r[i + 2])));
            }
          }
          pr = [...M].map(([a, b2]) => [+a, b2]).sort((a, b2) => a[0] - b2[0]);
        }
        const rz = (y) => {
          if (y <= pr[0][0]) return pr[0][1] || 0.01;
          for (let i = 1; i < pr.length; i++) if (y <= pr[i][0]) {
            const [a, b2] = [pr[i - 1], pr[i]];
            return Math.max(0.01, a[1] + (b2[1] - a[1]) * (y - a[0]) / (b2[0] - a[0]));
          }
          return pr.at(-1)[1] || 0.01;
        };
        for (const g of G) {
          const P = g.attributes.position, r = g.userData.r0;
          for (let i = 0; i < P.count; i++) {
            let x = r[i * 3], y = r[i * 3 + 1], z2 = r[i * 3 + 2];
            if (F) y = Math.max(y, lo + F);
            if (tall || arch) {
              const v = clamp((y - 0.36) / 0.5, 0, 1), w = Math.sin(Math.PI * v);
              x *= 1 + 0.06 * w;
              {
                const R = rz(y), hip = rz(0.36), nk = rz(0.86), q = (z2 / R + 1) / 2, zb = -hip + v * (hip - arch - nk), zf = R * 1.02 - arch * v * v + BELLY * arch * w;
                z2 = v > 0 ? zb + (zf - zb) * q : z2;
              }
              y += tall * v * v * (3 - 2 * v);
            }
            P.setXYZ(i, x, y, z2);
          }
          P.needsUpdate = true;
        }
      }
      if (tall || arch) {
        head.position.y += tall * parts.low.scale.y;
        head.position.z -= arch * parts.low.scale.z;
      }
    }
    {
      const m = p.peek === 3 ? 0 : p.peek || 0;
      if (m !== peeking) {
        peeking = m;
        parts.low.traverse((o) => {
          if (!o.isMesh) return;
          const n = o.name || o.userData.of;
          o.visible = !m || n === "hand" || n === "ring" || m === 2 && !/^(arm|leg|foot|horn)$/.test(n);
        });
        parts.tail.visible = !m;
      }
    }
    const th = edge ? roll * LEDGE.roll : 0;
    group.rotation.z = th;
    if (peeking) [[0, -1, p.hl || 0], [1, 1, p.hr || 0]].forEach(([i, s, h]) => {
      const a = arms[i], RR = RATIO[c.body.ratio], R = { ...RR, by: RR.by * (c.body.long || 1) }, sp = roll ? LEDGE.sp : TOP.sp, fx = (roll ? roll * LEDGE.cx : 0) + s * (sp - h * 0.35) - p.x, fy = 0.04 + h * 0.75 + (roll ? 0 : TOP.lift || 0) - sk * 0.9 - p.y + sh * 3 - (p.peek === 1 ? 0.06 : 0), C = Math.cos(th), D2 = Math.sin(th), lx = fx * C + fy * D2, ly = -fx * D2 + fy * C;
      a.rotation.set(0, 0, s * h * 1.1 - th);
      a.scale.setScalar(1.6);
      const oy = 0.655;
      a.position.set((lx - oy * Math.sin(th) * -1 * R.by) / R.bx, ly / R.by - parts.sit + oy * Math.cos(th), 1 / R.bx);
    });
    else if (arms[0].scale.x !== 1) arms.forEach((a) => a.scale.setScalar(1));
    arms.forEach((a, i) => a.visible = !noArms && i !== oneArm);
    bendArm(arms[0], -1, p.el, p.fl, p.lenl, p.lenl > 1 ? p.fat : 1);
    bendArm(arms[1], 1, p.er, p.fr, p.len, p.len > 1 ? p.fat : 1);
    group.position.y = p.y + (p.peek === 1 ? 0.06 : 0) - sh * 3;
    group.position.x = p.x;
    group.rotation.x = p.lean;
    inner = p.spin;
  }, dispose() {
    clear();
  } };
}
export {
  CATS,
  CHOICES,
  DEFAULT,
  TALK,
  drawEye,
  eyeShape,
  makeQQ,
  mouths,
  mouthsEN,
  resolve
};
