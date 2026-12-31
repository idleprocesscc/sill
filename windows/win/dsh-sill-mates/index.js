import fs from "node:fs";
import path from "node:path";
import os from "node:os";
import http from "node:http";
const name = "sill-mates";
const inject = ["agents", "sessions", "sessionTitle"];
function sillDataDir() {
  const explicit = (process.env.SILL_DATA || "").trim();
  if (explicit) return explicit;
  if (process.platform === "win32" && process.env.APPDATA) return path.join(process.env.APPDATA, "Sill");
  if (process.platform === "darwin") return path.join(os.homedir(), "Library", "Application Support", "Sill");
  return path.join(process.env.XDG_CONFIG_HOME || path.join(os.homedir(), ".config"), "sill");
}
function toolKind(name2) {
  const n = String(name2 || "").toLowerCase();
  if (/subagent|delegate|agent/.test(n)) return "agent";
  if (/write|edit|patch|replace|apply/.test(n)) return "write";
  if (/read|view|open|cat/.test(n)) return "read";
  if (/search|grep|glob|find|list|fetch|web|http/.test(n)) return "find";
  return "run";
}
function askNod(req) {
  let info;
  try {
    info = JSON.parse(fs.readFileSync(path.join(sillDataDir(), "nod.json"), "utf8"));
  } catch {
    return Promise.resolve(null);
  }
  if (!info || !Number.isInteger(info.port) || typeof info.key !== "string" || !info.key) return Promise.resolve(null);
  return new Promise((resolve) => {
    let settled = false, r = null;
    const finish = (v) => {
      if (settled) return;
      settled = true;
      try {
        req.signal?.removeEventListener?.("abort", onAbort);
      } catch {
      }
      resolve(v);
    };
    const onAbort = () => {
      try {
        r?.destroy();
      } catch {
      }
      finish(null);
    };
    try {
      r = http.request({ host: "127.0.0.1", port: info.port, path: `/nod?from=dsh&pid=${process.pid}`, method: "POST", headers: { "X-Sill-Key": info.key, "Content-Type": "application/json" }, timeout: 95e3 }, (res) => {
        const chunks = [];
        let size = 0;
        res.on("data", (c) => {
          size += c.length;
          if (size <= 65536) chunks.push(c);
        });
        res.on("end", () => {
          if (res.statusCode !== 200) {
            finish(null);
            return;
          }
          try {
            const o = JSON.parse(Buffer.concat(chunks).toString("utf8"));
            finish(o && (o.decision === "allow" || o.decision === "deny") ? o.decision : null);
          } catch {
            finish(null);
          }
        });
        res.on("error", () => finish(null));
      });
      r.on("timeout", () => {
        try {
          r.destroy();
        } catch {
        }
        finish(null);
      });
      r.on("error", () => finish(null));
      if (req.signal) {
        if (req.signal.aborted) {
          finish(null);
          return;
        }
        req.signal.addEventListener("abort", onAbort, { once: true });
      }
      r.end(JSON.stringify({ tool_name: req.toolName, reason: req.reason, display_reason: req.displayReason, call_id: req.callId }));
    } catch {
      finish(null);
    }
  });
}
function apply(ctx) {
  const file = path.join(sillDataDir(), "deepseek-agents.json");
  const tracked = new Map();
  let pending = null;
  let disposed = false;
  const sessionOf = (id) => {
    try {
      return ctx.sessions.get(id);
    } catch {
      return void 0;
    }
  };
  const titleOf = (session) => {
    if (!session) return "";
    try {
      return ctx.sessionTitle.get(session)?.title || "";
    } catch {
      return "";
    }
  };
  const isRoot = (session) => {
    const origin = session?.header?.origin;
    return origin !== "subagent" && origin !== "side";
  };
  const ensure = (id) => {
    let a = tracked.get(id);
    if (!a) {
      a = { id, state: "idle", kind: "run", since: 0, pauses: new Set() };
      tracked.set(id, a);
    }
    return a;
  };
  function agentsSnapshot() {
    const out = [];
    for (const a of tracked.values()) {
      const session = sessionOf(a.id);
      if (session && !isRoot(session)) continue;
      const cwd = session?.header?.cwd || "";
      const title = titleOf(session);
      const label = title || (cwd ? path.basename(cwd.replace(/[\\/]+$/, "")) : "") || "DeepSeek session";
      out.push({ id: a.id, name: label, title, cwd, state: a.state, kind: a.kind, since: a.since });
    }
    return out;
  }
  function writeNow() {
    if (disposed) return;
    pending = null;
    const payload = { version: 1, updated: Date.now(), agents: agentsSnapshot() };
    const text = JSON.stringify(payload);
    let tmp = null;
    try {
      fs.mkdirSync(path.dirname(file), { recursive: true });
      tmp = file + ".tmp-" + process.pid;
      fs.writeFileSync(tmp, text, "utf8");
      try {
        fs.renameSync(tmp, file);
      } catch {
        fs.writeFileSync(file, text, "utf8");
        try {
          fs.rmSync(tmp, { force: true });
        } catch {
        }
      }
    } catch {
      try {
        if (tmp) fs.rmSync(tmp, { force: true });
      } catch {
      }
    }
  }
  function kick() {
    if (disposed || pending) return;
    pending = setTimeout(writeNow, 80);
    if (pending.unref) pending.unref();
  }
  const safe = (fn) => (...args) => {
    try {
      fn(...args);
    } catch {
    }
  };
  try {
    for (const agent of ctx.agents.list()) ensure(agent.id);
  } catch {
  }
  ctx.on("agent/created", safe(({ agent }) => {
    ensure(agent.id);
    kick();
  }));
  ctx.on("agent/disposed", safe(({ agent }) => {
    tracked.delete(agent.id);
    kick();
  }));
  ctx.on("agent/status", safe(({ agent, status }) => {
    const a = ensure(agent.id);
    if (status === "idle") {
      a.state = "idle";
      a.kind = "run";
      a.since = 0;
      a.pauses.clear();
    } else if (status === "running") {
      if (a.pauses.size === 0) {
        if (a.state !== "running" && a.state !== "waiting") a.since = Date.now();
        a.state = "running";
      }
      if (!a.since) a.since = Date.now();
    }
    kick();
  }));
  ctx.on("agent/paused", safe(({ agent, id }) => {
    const a = ensure(agent.id);
    if (a.state === "idle" || a.state === "error") a.since = Date.now();
    a.pauses.add(id);
    a.state = "waiting";
    kick();
  }));
  ctx.on("agent/resumed", safe(({ agent, id }) => {
    const a = ensure(agent.id);
    a.pauses.delete(id);
    if (a.pauses.size === 0) {
      if (a.state !== "running") {
        if (a.state === "idle" || a.state === "error" || !a.since) a.since = Date.now();
        a.state = "running";
      }
    } else a.state = "waiting";
    kick();
  }));
  ctx.on("agent/error", safe(({ agent }) => {
    const a = ensure(agent.id);
    a.state = "error";
    a.kind = "run";
    a.since = 0;
    a.pauses.clear();
    kick();
  }));
  ctx.on("tools/result", safe((exec) => {
    const id = exec?.agent?.id;
    if (!id) return;
    const a = ensure(id);
    if (a.pauses.size === 0 && a.state !== "running") {
      if (a.state === "idle" || a.state === "error" || a.state === "waiting" || !a.since) a.since = Date.now();
      a.state = "running";
    }
    a.kind = toolKind(exec.name);
    kick();
  }));
  ctx.on("approval/request", async (req, next) => {
    const answer = await askNod(req);
    if (req.signal?.aborted) return "cancelled";
    if (answer === "allow") return "allowed-once";
    if (answer === "deny") return "rejected";
    return next();
  }, { prepend: true });
  ctx.effect(() => {
    writeNow();
    const timer = setInterval(writeNow, 1500);
    if (timer.unref) timer.unref();
    return () => {
      disposed = true;
      if (pending) clearTimeout(pending);
      clearInterval(timer);
      try {
        fs.rmSync(file, { force: true });
      } catch {
      }
    };
  });
}
export {
  apply,
  inject,
  name
};
