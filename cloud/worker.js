// Cloudflare entry point for the node. The API itself lives in core.js; this file only adapts D1 to it and
// serves the phone page from the shared `public/` folder.
import { handleApi } from "./core.js";

const json = (o, status = 200) => new Response(JSON.stringify(o), { status, headers: { "content-type": "application/json", "cache-control": "no-store" } });

function d1Store(db) {
  return {
    async getSnapshot() { return await db.prepare("SELECT seq, box, at FROM snapshot WHERE id=1").first(); },
    async putSnapshot(seq, box) {
      const r = await db.prepare("INSERT INTO snapshot(id,seq,box,at) VALUES(1,?,?,?) ON CONFLICT(id) DO UPDATE SET seq=excluded.seq, box=excluded.box, at=excluded.at WHERE excluded.seq>snapshot.seq").bind(seq, box, Date.now()).run();
      return r.meta.changes > 0;
    },
    async countInbox() { return (await db.prepare("SELECT COUNT(*) n FROM inbox").first()).n; },
    async addInbox(id, box) { await db.prepare("INSERT INTO inbox(id,box,at) VALUES(?,?,?) ON CONFLICT(id) DO NOTHING").bind(id, box, Date.now()).run(); },
    async listInbox(limit) { return (await db.prepare("SELECT id, box, at FROM inbox ORDER BY at, id LIMIT ?").bind(limit).all()).results; },
    async deleteInbox(id) { await db.prepare("DELETE FROM inbox WHERE id=?").bind(id).run(); },
    async wipe() { await db.batch([db.prepare("DELETE FROM inbox"), db.prepare("DELETE FROM snapshot")]); },
  };
}

export default {
  async fetch(request, env) {
    const path = new URL(request.url).pathname;
    if (path.startsWith("/v1/")) { try { return await handleApi(request, { store: d1Store(env.DB), pcHash: env.PC_HASH, phoneHash: env.PHONE_HASH }); } catch (e) { console.error(e); return json({ error: "Something went wrong." }, 500); } }
    const page = await env.ASSETS.fetch(request), h = new Headers(page.headers);
    h.set("content-security-policy", "default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self'; font-src 'self'; connect-src 'self'; manifest-src 'self'; worker-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'");
    h.set("referrer-policy", "no-referrer"); h.set("x-content-type-options", "nosniff"); h.set("permissions-policy", "camera=(), microphone=(), geolocation=()");
    return new Response(page.body, { status: page.status, headers: h });
  },
};
