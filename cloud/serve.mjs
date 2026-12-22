// Runs the node on this PC with the same core code, for tests and for trying the phone page.
// node serve.mjs <port> <pcHash> <phoneHash>. D1 is stood in for by Node's own SQLite, and the page by ../public.
// It proves the code, not Cloudflare or Vercel.
import { createServer } from "node:http"; import { DatabaseSync } from "node:sqlite"; import { readFileSync, existsSync } from "node:fs"; import { join, extname, normalize } from "node:path"; import { fileURLToPath } from "node:url"; import { handleApi } from "./core.js";
const here = fileURLToPath(new URL(".", import.meta.url)), [port, PC_HASH, PHONE_HASH] = process.argv.slice(2), sql = new DatabaseSync(":memory:");
sql.exec(readFileSync(join(here, "schema.sql"), "utf8"));
const first = (q, ...a) => sql.prepare(q).get(...a) ?? null, all = (q, ...a) => sql.prepare(q).all(...a), run = (q, ...a) => Number(sql.prepare(q).run(...a).changes);
const store = {
  async getSnapshot() { return first("SELECT seq, box, at FROM snapshot WHERE id=1"); },
  async putSnapshot(seq, box) { return run("INSERT INTO snapshot(id,seq,box,at) VALUES(1,?,?,?) ON CONFLICT(id) DO UPDATE SET seq=excluded.seq, box=excluded.box, at=excluded.at WHERE excluded.seq>snapshot.seq", seq, box, Date.now()) > 0; },
  async countInbox() { return first("SELECT COUNT(*) n FROM inbox").n; },
  async addInbox(id, box) { run("INSERT INTO inbox(id,box,at) VALUES(?,?,?) ON CONFLICT(id) DO NOTHING", id, box, Date.now()); },
  async listInbox(limit) { return all("SELECT id, box, at FROM inbox ORDER BY at, id LIMIT ?", limit); },
  async deleteInbox(id) { run("DELETE FROM inbox WHERE id=?", id); },
  async wipe() { sql.exec("DELETE FROM inbox; DELETE FROM snapshot;"); },
};
const TYPES = { ".html": "text/html; charset=utf-8", ".js": "text/javascript", ".css": "text/css", ".svg": "image/svg+xml", ".ttf": "font/ttf", ".webmanifest": "application/manifest+json" };
const CSP = "default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self'; font-src 'self'; connect-src 'self'; manifest-src 'self'; worker-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
const server = createServer(async (q, s) => {
  const parts = []; for await (const c of q) parts.push(c);
  const path = new URL(q.url, "http://localhost").pathname;
  let r;
  if (path.startsWith("/v1/")) {
    try { r = await handleApi(new Request(`http://localhost:${port}${q.url}`, { method: q.method, headers: q.headers, body: parts.length ? Buffer.concat(parts) : undefined }), { store, pcHash: PC_HASH, phoneHash: PHONE_HASH }); }
    catch (e) { console.error(e); r = new Response(JSON.stringify({ error: "Something went wrong." }), { status: 500, headers: { "content-type": "application/json", "cache-control": "no-store" } }); }
  } else {
    const f = join(here, "..", "public", normalize(path === "/" ? "index.html" : path));
    if (!f.startsWith(join(here, "..", "public")) || !existsSync(f)) r = new Response("Not found", { status: 404 });
    else { const h = new Headers({ "content-type": TYPES[extname(f)] ?? "application/octet-stream" }); h.set("content-security-policy", CSP); h.set("referrer-policy", "no-referrer"); h.set("x-content-type-options", "nosniff"); h.set("permissions-policy", "camera=(), microphone=(), geolocation=()"); r = new Response(readFileSync(f), { headers: h }); }
  }
  s.writeHead(r.status, Object.fromEntries(r.headers)); s.end(Buffer.from(await r.arrayBuffer()));
}).listen(Number(port), "127.0.0.1", () => console.log("ready " + server.address().port)); process.stdin.on("end", () => process.exit()); process.stdin.resume();
