(() => {
  let audio = null, cur = -1, gain = 1, vol = 0.8;
  let hissAudio = null, hissLevel = 0, hissTimer = 0;
  const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
  const post = (m) => {
    try {
      window.chrome?.webview?.postMessage(m);
    } catch (_) {
    }
  };
  function audioEl() {
    if (audio) return audio;
    const a = new Audio();
    a.preload = "auto";
    a.addEventListener("timeupdate", () => post({ radio: { ev: "time", id: cur, t: +a.currentTime.toFixed(2) } }));
    a.addEventListener("playing", () => post({ radio: { ev: "playing", id: cur } }));
    a.addEventListener("ended", () => post({ radio: { ev: "ended", id: cur } }));
    a.addEventListener("error", () => post({ radio: { ev: "error", id: cur, code: a.error ? a.error.code : 0 } }));
    audio = a;
    return a;
  }
  function stopAudio() {
    if (audio) {
      try {
        audio.pause();
      } catch (_) {
      }
      try {
        audio.removeAttribute("src");
        audio.load();
      } catch (_) {
      }
    }
    cur = -1;
  }
  function levelAudio(a) {
    const muted = vol <= 1e-4;
    a.muted = muted;
    a.volume = muted ? 1 : clamp(vol * gain, 0, 1);
  }
  function play(id, url, g, v) {
    stopAudio();
    cur = id;
    gain = +g > 0 ? +g : 1;
    vol = clamp(+v, 0, 1);
    const a = audioEl();
    levelAudio(a);
    a.src = url;
    a.play().catch(() => post({ radio: { ev: "error", id: cur, code: -1 } }));
  }
  function setVolume(v) {
    vol = clamp(+v, 0, 1);
    if (audio) levelAudio(audio);
    hissApply();
  }
  function hissEl() {
    if (hissAudio) return hissAudio;
    const sr = 22050, n = sr * 2, b = new ArrayBuffer(44 + n * 2), d = new DataView(b);
    const w = (o, s) => {
      for (let i = 0; i < s.length; i++) d.setUint8(o + i, s.charCodeAt(i));
    };
    w(0, "RIFF");
    d.setUint32(4, 36 + n * 2, true);
    w(8, "WAVEfmt ");
    d.setUint32(16, 16, true);
    d.setUint16(20, 1, true);
    d.setUint16(22, 1, true);
    d.setUint32(24, sr, true);
    d.setUint32(28, sr * 2, true);
    d.setUint16(32, 2, true);
    d.setUint16(34, 16, true);
    w(36, "data");
    d.setUint32(40, n * 2, true);
    let b0 = 0, b1 = 0, b2 = 0;
    for (let i = 0; i < n; i++) {
      const x = Math.random() * 2 - 1;
      b0 = 0.99765 * b0 + x * 0.099046;
      b1 = 0.963 * b1 + x * 0.2965164;
      b2 = 0.57 * b2 + x * 1.0526913;
      const y = (b0 + b1 + b2 + x * 0.1848) * 0.4;
      d.setInt16(44 + i * 2, Math.max(-1, Math.min(1, y)) * 32767, true);
    }
    const a = new Audio(URL.createObjectURL(new Blob([b], { type: "audio/wav" })));
    a.loop = true;
    a.preload = "auto";
    a.volume = 0;
    hissAudio = a;
    return a;
  }
  function hissApply() {
    if (!hissAudio) return;
    const target = clamp(hissLevel * 0.02 * vol, 0, 1);
    try {
      if (hissLevel > 0 && vol > 1e-4) {
        hissAudio.volume = target;
        if (hissAudio.paused) hissAudio.play().catch(() => {
        });
      } else {
        hissAudio.volume = 0;
      }
    } catch (_) {
    }
  }
  function hiss(level) {
    hissEl();
    hissLevel = clamp(+level || 0, 0, 2);
    if (hissTimer) clearTimeout(hissTimer);
    hissApply();
    hissTimer = setTimeout(() => {
      hissLevel *= 0.2;
      hissApply();
    }, 1500);
  }
  function hush() {
    hissLevel = 0;
    hissApply();
    if (hissTimer) {
      clearTimeout(hissTimer);
      hissTimer = 0;
    }
  }
  window.sillRadio = { play, stop() {
    stopAudio();
    hush();
  }, volume: setVolume, hiss, hush, state() {
    return { id: cur, src: audio ? audio.src : "", t: audio ? +audio.currentTime.toFixed(2) : 0, paused: audio ? audio.paused : true, muted: audio ? audio.muted : false, ready: audio ? audio.readyState : 0, err: audio && audio.error ? audio.error.code : 0, vol, hiss: hissLevel };
  } };
})();
