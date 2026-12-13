const Module = require("module");
const store = {};   // custom id -> key -> {value, lock}
const prot = {};    // player -> key -> value
let lockN = 0;
const accounts = new Set(["A", "B", "C"]);
class DataApi {
  async getPrivateCustomItems(p, id, keys, after) {
    const m = store[id] || {};
    const ks = keys ? keys : Object.keys(m).sort();
    return { data: { results: ks.filter((k) => m[k]).map((k) => ({ key: k, value: JSON.parse(JSON.stringify(m[k].value)), writeLock: m[k].lock })), links: {} } };
  }
  async setPrivateCustomItem(p, id, item) {
    const m = store[id] = store[id] || {};
    if (item.writeLock && m[item.key] && m[item.key].lock !== item.writeLock) { const e = new Error("conflict"); e.response = { status: 409, data: {} }; throw e; }
    m[item.key] = { value: JSON.parse(JSON.stringify(item.value)), lock: "L" + (++lockN) };
  }
  async deletePrivateCustomItem(key, p, id) { if (store[id]) delete store[id][key]; }
  async getProtectedItems(p, player, keys) { const m = prot[player] || {}; return { data: { results: keys.filter((k) => m[k]).map((k) => ({ key: k, value: m[k] })) } }; }
}
const axios = { get: async (url, opt) => { const id = url.split("/").pop(); return { data: accounts.has(id) ? { usernamepassword: { username: id.toLowerCase() } } : {} }; } };
const orig = Module._load;
Module._load = function (req, ...a) { if (req === "axios-1.6") return axios; if (req === "@unity-services/cloud-save-1.4") return { DataApi }; return orig.call(this, req, ...a); };
const run = require(process.argv[2]);
const pack = (q) => { const me = {}; for (const k of ["name","avatar","banner","room","waiting","mode","hide","kid"]) if (q[k] !== undefined) { me[k] = q[k]; delete q[k]; } if (q.user && q.action === "me") { me.user = q.user; delete q.user; } if (Object.keys(me).length) q.me = JSON.stringify(me); return q; };
const call = (who, params) => run({ params: pack(params), context: { projectId: "p", playerId: who, serviceToken: "t", accessToken: "a" }, logger: { warning: console.log } });
let fails = 0;
const ok = (c, m) => { if (!c) { fails++; console.log("FAIL " + m); } else console.log("ok   " + m); };
(async () => {
  prot.B = { stats: { matches: 12, wins: 7, losses: 4, ties: 1, points: 300, lastMatch: 5 }, badges: ["beta"] };
  for (const [p, n] of [["A", "Ann"], ["B", "Bob"], ["C", "Cat"], ["G", "Guest"]]) await call(p, { action: "me", name: n, user: n, avatar: "avatar.x" });
  let r = await call("A", { action: "request", user: "bob" });
  ok(r.outgoing.length === 1 && r.outgoing[0].name === "Bob", "A asks Bob by username");
  r = await call("B", { action: "me", name: "Bob" });
  ok(r.incoming.length === 1 && r.incoming[0].name === "Ann", "Bob sees Ann's request");
  r = await call("B", { action: "accept", to: "A" });
  ok(r.friends.length === 1 && r.friends[0].id === "A" && r.friends[0].online, "Bob accepts: friends, Ann online");
  r = await call("A", { action: "me", name: "Ann" });
  ok(r.friends.length === 1 && r.outgoing.length === 0, "Ann has Bob as a friend");
  r = await call("G", { action: "request", to: "A" });
  ok(r.said.includes("account"), "a guest can't add friends: " + r.said);
  r = await call("A", { action: "request", to: "G" });
  ok(r.said.includes("guest"), "can't add a guest: " + r.said);
  // invites
  r = await call("A", { action: "invite", to: "B", code: "ABC123", roomname: "Ann's room" });
  ok(r.said === "", "Ann invites Bob");
  r = await call("B", { action: "me", name: "Bob" });
  ok(r.inbox.length === 1 && r.inbox[0].code === "ABC123" && r.inbox[0].name === "Ann", "Bob gets the invite");
  r = await call("B", { action: "me", name: "Bob" });
  ok(r.inbox.length === 0, "an invite is handed over once");
  r = await call("A", { action: "invite", to: "C", code: "X" });
  ok(r.said.includes("friends"), "can't invite a stranger");
  // rooms shown to friends
  await call("A", { action: "me", name: "Ann", room: "ROOM42", roomname: "Ann's room" });
  r = await call("B", { action: "me", name: "Bob" });
  ok(r.friends[0].room === "ROOM42", "Bob sees Ann's room code");
  // waiting list
  await call("C", { action: "me", name: "Cat", waiting: "1", mode: "2v2" });
  r = await call("A", { action: "me", name: "Ann", waiting: "1" });
  ok(r.waiting.length === 1 && r.waiting[0].name === "Cat" && !r.waiting[0].friend, "Ann sees Cat waiting (not herself)");
  r = await call("B", { action: "me", name: "Bob" });
  ok(r.waiting.length === 2 && r.friends[0].waiting, "Bob sees both waiting and that his friend Ann is");
  await call("C", { action: "me", name: "Cat", waiting: "0" });
  r = await call("B", { action: "me", name: "Bob" });
  ok(r.waiting.length === 1, "Cat left the list");
  // tell friends
  r = await call("A", { action: "play" });
  r = await call("B", { action: "me", name: "Bob" });
  ok(r.inbox.length === 1 && r.inbox[0].kind === "play", "Bob hears Ann wants to play");
  r = await call("A", { action: "play" });
  ok(r.said.includes("moment"), "not again so soon");
  // profiles
  r = await call("A", { action: "profile", to: "B" });
  ok(r.profile.name === "Bob" && r.profile.stats.wins === 7 && r.profile.relation === "friend" && r.profile.badges[0] === "beta" && r.profile.stats.lastMatch === undefined, "Ann views Bob's profile with stats");
  await call("B", { action: "me", name: "Bob", hide: "1" });
  r = await call("C", { action: "profile", to: "B" });
  ok(r.profile.stats === null && r.profile.hidden && r.profile.relation === "none", "Bob hid his stats");
  // block and remove
  r = await call("C", { action: "request", to: "B" });
  r = await call("B", { action: "block", to: "C" });
  ok(r.incoming.length === 0 && r.blocked.length === 1, "Bob blocks Cat (request gone)");
  r = await call("C", { action: "request", to: "B" });
  ok(r.outgoing.length === 1, "Cat's new request looks sent");
  r = await call("B", { action: "me", name: "Bob" });
  ok(r.incoming.length === 0, "but Bob never sees it");
  r = await call("B", { action: "remove", to: "A" });
  ok(r.friends.length === 0, "Bob removes Ann");
  r = await call("A", { action: "me", name: "Ann" });
  ok(r.friends.length === 0, "and she no longer has him");
  // both ask: friends at once
  await call("A", { action: "request", to: "C" });
  r = await call("C", { action: "request", to: "A" });
  ok(r.friends.length === 1 && r.friends[0].id === "A", "asking someone who asked you makes you friends");
  console.log(fails ? fails + " FAILED" : "all passed");
})();
