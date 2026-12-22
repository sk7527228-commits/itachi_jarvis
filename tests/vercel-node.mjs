// Exercises the Vercel function (api/index.js) against its in-memory store, the same way the PC and the phone
// call it. Run: node tests/vercel-node.mjs — exits non-zero on the first failed check.
import assert from "node:assert/strict";
import { makeHandler, memoryStore } from "../api/index.js";

const hex = b => [...new Uint8Array(b)].map(x => x.toString(16).padStart(2, "0")).join("");
const hash = async t => hex(await crypto.subtle.digest("SHA-256", new TextEncoder().encode(t)));
const PC = "pc-token-" + "x".repeat(32), PHONE = "phone-token-" + "y".repeat(32);
const handler = makeHandler({ store: memoryStore(), pcHash: await hash(PC), phoneHash: await hash(PHONE) });
const capped = makeHandler({ store: memoryStore(), pcHash: await hash(PC), phoneHash: await hash(PHONE), waiting: 2 });

function mockReq(method, url, { token, body } = {}) {
  const chunks = body ? [Buffer.from(JSON.stringify(body))] : [];
  return { method, url, headers: { host: "localhost", ...(token ? { authorization: "Bearer " + token } : {}) }, [Symbol.asyncIterator]: async function* () { yield* chunks; } };
}
async function call(h, method, url, opts) {
  const res = { statusCode: 0, headers: {}, body: null, writeHead(s, hd) { this.statusCode = s; this.headers = hd; }, end(b) { this.body = b; } };
  await h(mockReq(method, url, opts), res);
  return { status: res.statusCode, json: res.body ? JSON.parse(res.body.toString()) : null };
}
const box = "QUJDREVGR0hJSktMTU5PUFFSU1RVVldYWVowMTIzNDU2Nzg5";
let n = 0; const ok = (name, cond) => { assert(cond, name); console.log("ok " + ++n + " - " + name); };

// Health: public, reveals nothing, so uptime checks need no token.
ok("health answers without a token", (await call(handler, "GET", "/v1/health")).json?.ok === true);
ok("health answers for the PC too", (await call(handler, "GET", "/v1/health", { token: PC })).status === 200);
ok("health only answers GET", (await call(handler, "POST", "/v1/health", { token: PC })).status === 404);

// Auth: nobody without a fingerprint of one of the two tokens.
ok("no token is refused", (await call(handler, "GET", "/v1/snapshot")).status === 401);
ok("a short token is refused", (await call(handler, "GET", "/v1/snapshot", { token: "nope" })).status === 401);
ok("a wrong token is refused", (await call(handler, "GET", "/v1/snapshot", { token: "z".repeat(40) })).status === 401);

// Snapshots: only the PC writes, and only forwards.
ok("phone cannot write a snapshot", (await call(handler, "PUT", "/v1/snapshot", { token: PHONE, body: { seq: 1, box } })).status === 403);
ok("first snapshot is stored", (await call(handler, "PUT", "/v1/snapshot", { token: PC, body: { seq: 2, box } })).status === 200);
ok("a stale snapshot is refused", (await call(handler, "PUT", "/v1/snapshot", { token: PC, body: { seq: 1, box } })).status === 409);
ok("the same snapshot again is refused", (await call(handler, "PUT", "/v1/snapshot", { token: PC, body: { seq: 2, box } })).status === 409);
ok("a bad sequence is refused", (await call(handler, "PUT", "/v1/snapshot", { token: PC, body: { seq: "3", box } })).status === 400);
ok("a bad box is refused", (await call(handler, "PUT", "/v1/snapshot", { token: PC, body: { seq: 3, box: "has spaces!" } })).status === 400);
const snap = await call(handler, "GET", "/v1/snapshot", { token: PHONE });
ok("the phone can read the snapshot", snap.status === 200 && snap.json.seq === 2 && snap.json.box === box);

// Inbox: only the phone sends, only the PC collects, repeats are harmless.
ok("pc cannot post to the inbox", (await call(handler, "POST", "/v1/inbox", { token: PC, body: { id: "abc12345", box } })).status === 403);
ok("phone posts an item", (await call(handler, "POST", "/v1/inbox", { token: PHONE, body: { id: "abc12345", box } })).status === 200);
ok("the same item again is harmless", (await call(handler, "POST", "/v1/inbox", { token: PHONE, body: { id: "abc12345", box } })).status === 200);
ok("a short id is refused", (await call(handler, "POST", "/v1/inbox", { token: PHONE, body: { id: "abc", box } })).status === 400);
const list = await call(handler, "GET", "/v1/inbox", { token: PC });
ok("the pc sees the item once", list.status === 200 && list.json.items.length === 1 && list.json.items[0].id === "abc12345");
ok("the phone cannot list the inbox", (await call(handler, "GET", "/v1/inbox", { token: PHONE })).status === 403);
ok("the pc deletes it", (await call(handler, "DELETE", "/v1/inbox/abc12345", { token: PC })).status === 200);
ok("the inbox is empty again", (await call(handler, "GET", "/v1/inbox", { token: PC })).json.items.length === 0);

// The cap stops a runaway phone from filling the mailbox.
await call(capped, "POST", "/v1/inbox", { token: PHONE, body: { id: "item-0001", box } });
await call(capped, "POST", "/v1/inbox", { token: PHONE, body: { id: "item-0002", box } });
ok("the cap is enforced", (await call(capped, "POST", "/v1/inbox", { token: PHONE, body: { id: "item-0003", box } })).status === 429);

// Wipe is the PC's alone, and it takes the snapshot with it.
ok("the phone cannot wipe", (await call(handler, "DELETE", "/v1/everything", { token: PHONE })).status === 403);
ok("the pc wipes", (await call(handler, "DELETE", "/v1/everything", { token: PC })).status === 200);
ok("nothing is left after a wipe", (await call(handler, "GET", "/v1/snapshot", { token: PC })).status === 404);
ok("an unknown path is a 404", (await call(handler, "GET", "/v1/nope", { token: PC })).status === 404);

console.log(`\n${n} checks passed`);
