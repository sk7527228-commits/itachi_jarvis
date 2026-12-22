// ITACHI's cloud node: a mailbox between the PC and the phone.
// Everything it stores is encrypted before it arrives. It has no key, so it cannot read, search or act on any of it.
// This file is the whole API. The Cloudflare worker (worker.js) and the Vercel function (../api/index.js) both call
// it; only the storage underneath differs. A store is any object with these seven methods:
//
//   getSnapshot()            -> { seq, box, at } | null
//   putSnapshot(seq, box)    -> true when stored, false when a newer one is already there
//   countInbox()             -> number of waiting items
//   addInbox(id, box)        -> stores unless the id is already waiting (a repeat is harmless)
//   listInbox(limit)         -> [{ id, box, at }], oldest first
//   deleteInbox(id)
//   wipe()                   -> clears the snapshot and the inbox

const LIMIT = 256 * 1024, WAITING = 200;
export const WAITING_LIMIT = WAITING;

const json = (o, status = 200) => new Response(JSON.stringify(o), { status, headers: { "content-type": "application/json", "cache-control": "no-store" } });
const hex = b => [...new Uint8Array(b)].map(x => x.toString(16).padStart(2, "0")).join("");
const same = (a, b) => { if (!a || !b || a.length !== b.length) return false; let d = 0; for (let i = 0; i < a.length; i++) d |= a.charCodeAt(i) ^ b.charCodeAt(i); return d === 0; };

/** Only fingerprints of the two access tokens are stored here, so a leak of the settings doesn't let anyone in. */
export async function who(request, { pcHash, phoneHash }) {
  const t = (request.headers.get("authorization") || "").replace(/^Bearer /, ""); if (t.length < 32) return null;
  const h = hex(await crypto.subtle.digest("SHA-256", new TextEncoder().encode(t)));
  return same(h, pcHash) ? "pc" : same(h, phoneHash) ? "phone" : null;
}

async function body(request) {
  if (Number(request.headers.get("content-length") || 0) > LIMIT) return null;
  const s = await request.text(); if (s.length > LIMIT) return null;
  try { const o = JSON.parse(s); return typeof o.box === "string" && /^[A-Za-z0-9_-]+$/.test(o.box) ? o : null; } catch { return null; }
}

/** Answers one /v1/* request. Throws only when the store itself fails; callers turn that into a 500. */
export async function handleApi(request, { store, pcHash, phoneHash, waiting = WAITING }) {
  const path = new URL(request.url).pathname, m = request.method;
  if (path === "/v1/health" && m === "GET") return json({ ok: true }); // reveals nothing, so no token needed
  const me = await who(request, { pcHash, phoneHash }); if (!me) return json({ error: "Not allowed." }, 401);
  if (path === "/v1/snapshot" && m === "GET") {
    const r = await store.getSnapshot(); return r ? json(r) : json({ error: "Nothing yet." }, 404);
  }
  if (path === "/v1/snapshot" && m === "PUT") {
    if (me !== "pc") return json({ error: "Not allowed." }, 403); const b = await body(request); if (!b || !Number.isSafeInteger(b.seq)) return json({ error: "Bad request." }, 400);
    // An older snapshot can never replace a newer one, whatever order the requests arrive in.
    return (await store.putSnapshot(b.seq, b.box)) ? json({ ok: true }) : json({ error: "A newer one is already here." }, 409);
  }
  if (path === "/v1/inbox" && m === "POST") {
    if (me !== "phone") return json({ error: "Not allowed." }, 403); const b = await body(request); if (!b || !/^[a-z0-9-]{8,64}$/.test(b.id || "")) return json({ error: "Bad request." }, 400);
    if ((await store.countInbox()) >= waiting) return json({ error: "The PC has too much waiting already." }, 429);
    await store.addInbox(b.id, b.box); return json({ ok: true });
  }
  if (path === "/v1/inbox" && m === "GET") {
    if (me !== "pc") return json({ error: "Not allowed." }, 403); return json({ items: await store.listInbox(50) });
  }
  if (path.startsWith("/v1/inbox/") && m === "DELETE") {
    if (me !== "pc") return json({ error: "Not allowed." }, 403); await store.deleteInbox(decodeURIComponent(path.slice(10))); return json({ ok: true });
  }
  if (path === "/v1/everything" && m === "DELETE") {
    if (me !== "pc") return json({ error: "Not allowed." }, 403); await store.wipe(); return json({ ok: true });
  }
  return json({ error: "Not found." }, 404);
}
