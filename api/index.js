// Vercel entry point for the node. Same API as the Cloudflare worker (cloud/core.js), stored in Redis:
// set UPSTASH_REDIS_REST_URL and UPSTASH_REDIS_REST_TOKEN (or KV_REST_API_URL / KV_REST_API_TOKEN) and
// PC_HASH / PHONE_HASH. The phone page itself is served from `public/` by Vercel; this function answers /v1/*.
// With ITACHI_DEV_STORE=1 it keeps everything in memory instead, for local testing only.
import { handleApi } from "../cloud/core.js";

const SNAP = "itachi:snapshot", INBOX = "itachi:inbox", BOXES = "itachi:inbox:box";

function upstash(url, token) {
  const call = async cmd => {
    const r = await fetch(url, { method: "POST", headers: { authorization: "Bearer " + token, "content-type": "application/json" }, body: JSON.stringify(cmd) });
    const d = await r.json().catch(() => ({})); if (d.error) throw new Error(String(d.error)); return d.result;
  };
  return {
    async getSnapshot() { const v = await call(["GET", SNAP]); return v ? JSON.parse(v) : null; },
    // A newer snapshot wins atomically: the check and the write happen as one Lua script, not two round trips.
    async putSnapshot(seq, box) {
      const script = "local cur = redis.call('GET', KEYS[1]); if cur == false then redis.call('SET', KEYS[1], ARGV[2]); return 1 end; local ok, old = pcall(cjson.decode, cur); if not ok or not old or tonumber(ARGV[1]) > tonumber(old.seq) then redis.call('SET', KEYS[1], ARGV[2]); return 1 end; return 0";
      return (await call(["EVAL", script, 1, SNAP, String(seq), JSON.stringify({ seq, box, at: Date.now() })])) === 1;
    },
    async countInbox() { return Number(await call(["ZCARD", INBOX])); },
    async addInbox(id, box) { if (await call(["ZADD", INBOX, Date.now(), id, "NX"])) await call(["HSET", BOXES, id, box]); },
    async listInbox(limit) {
      const rows = await call(["ZRANGE", INBOX, 0, limit - 1, "WITHSCORES"]); const items = [];
      for (let i = 0; i + 1 < rows.length; i += 2) { const box = await call(["HGET", BOXES, rows[i]]); if (box != null) items.push({ id: rows[i], box, at: Number(rows[i + 1]) }); }
      return items;
    },
    async deleteInbox(id) { await call(["ZREM", INBOX, id]); await call(["HDEL", BOXES, id]); },
    async wipe() { await call(["DEL", SNAP, INBOX, BOXES]); },
  };
}

/** In-memory store for tests and local development. Nothing here survives a restart, which is the point. */
export function memoryStore() {
  let snap = null; const inbox = new Map();
  return {
    async getSnapshot() { return snap; },
    async putSnapshot(seq, box) { if (snap && seq <= snap.seq) return false; snap = { seq, box, at: Date.now() }; return true; },
    async countInbox() { return inbox.size; },
    async addInbox(id, box) { if (!inbox.has(id)) inbox.set(id, { id, box, at: Date.now() }); },
    async listInbox(limit) { return [...inbox.values()].sort((a, b) => a.at - b.at || (a.id < b.id ? -1 : 1)).slice(0, limit); },
    async deleteInbox(id) { inbox.delete(id); },
    async wipe() { snap = null; inbox.clear(); },
  };
}

let dev;
function resolveStore() {
  const url = process.env.UPSTASH_REDIS_REST_URL || process.env.KV_REST_API_URL;
  const token = process.env.UPSTASH_REDIS_REST_TOKEN || process.env.KV_REST_API_TOKEN;
  if (url && token) return upstash(url, token);
  if (process.env.ITACHI_DEV_STORE === "1") return dev ??= memoryStore();
  return null;
}

async function toRequest(req) {
  const chunks = []; for await (const c of req) chunks.push(c);
  return new Request(new URL(req.url, `https://${req.headers.host || "localhost"}`), {
    method: req.method, headers: req.headers,
    body: req.method === "GET" || req.method === "HEAD" ? undefined : Buffer.concat(chunks),
  });
}

/** deps lets tests inject a store and hashes; Vercel calls the default export with no deps. */
export function makeHandler(deps = {}) {
  return async (req, res) => {
    const store = deps.store ?? resolveStore();
    if (!store) { res.writeHead(503, { "content-type": "application/json", "cache-control": "no-store" }); return res.end(JSON.stringify({ error: "Storage is not configured. Set UPSTASH_REDIS_REST_URL and UPSTASH_REDIS_REST_TOKEN." })); }
    try {
      const r = await handleApi(await toRequest(req), { store, pcHash: deps.pcHash ?? process.env.PC_HASH, phoneHash: deps.phoneHash ?? process.env.PHONE_HASH, waiting: deps.waiting });
      res.writeHead(r.status, Object.fromEntries(r.headers)); res.end(Buffer.from(await r.arrayBuffer()));
    } catch (e) {
      console.error(e); res.writeHead(500, { "content-type": "application/json", "cache-control": "no-store" }); res.end(JSON.stringify({ error: "Something went wrong." }));
    }
  };
}

export default makeHandler();
