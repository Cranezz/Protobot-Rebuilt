// V2 (build 183): friends, invites, "looking to play" and other players' profiles (the user: friend requests, ways to
// invite friends, no messaging; a waiting list that tells everyone in it when someone else wants to play; viewing
// people's profiles with their match stats).
//
// Kept in private custom data (only Cloud Code reads it):
// - "friends", key = player id: { name, avatar, banner, account, kid, hideStats, at (last seen here), room { code, name,
//   at }, friends [ids], incoming [{ id, at }], outgoing [ids], blocked [ids], inbox [{ id, kind "invite"|"play", from,
//   code, room, at }], pinged (when they last told their friends they want to play) };
// - "waiting", key = player id: { name, at, mode }: players on the waiting list (refreshed by their app every 20 s while
//   they wait; older than WAIT_WINDOW: gone);
// - "usernames", key = "u_" + the lowercase username (other characters as _XX): the player id, so a friend can be added
//   by username. Only accounts of players 13 or older (a child's username is private).
// Friends, requests and invites need an account (a guest's player is tied to its computer). Profiles and the waiting
// list work for everyone. Names are the ones the players play under (a child's is made up); the app filters them.
//
// Params (build 183): action, to, user, code, roomname, and me = a JSON string with the player's own details below.
// action = me | request | accept | decline | cancel | remove | block | unblock | invite | play | profile;
//   me: name, user (username, when signed in and 13+), avatar, banner, room (a room's join code, "" when not in one),
//       roomname, waiting "1"/"0", mode, hide "1" (stats hidden on the profile), kid "1";
//   request: to (player id) or user (username); accept/decline/cancel/remove/block/unblock: to;
//   invite: to, code, roomname; play: (tells every friend online that this player wants to play);
//   profile: to.
// Returns, for every action, the player's own state: { account, friends [{ id, name, avatar, online, room, roomname,
// waiting }], incoming [{ id, name, avatar, at }], outgoing [{ id, name }], blocked [{ id, name }], inbox [...] (handed
// over once), waiting [{ id, name, at, mode, friend }], said (a refusal or "" ) }; profile adds profile { ... }.
const axios = require("axios-1.6");
const { DataApi } = require("@unity-services/cloud-save-1.4");

const FRIENDS = "friends", WAITING = "waiting", USERNAMES = "usernames";
const MAX_FRIENDS = 200, MAX_INCOMING = 50, MAX_INBOX = 20, MAX_BLOCKED = 200;
const ONLINE_WINDOW = 150 * 1000;    // seen this recently (the Presence heartbeat or this script): online
const WAIT_WINDOW = 120 * 1000;      // on the waiting list this long after their last refresh
const ROOM_WINDOW = 150 * 1000;      // a room code is shown to friends this long after it was last sent
const INBOX_LIFE = 10 * 60 * 1000;   // an invite not seen in 10 minutes is dropped
const PING_GAP = 5 * 60 * 1000;      // "tell my friends" at most this often
const INVITE_GAP = 20 * 1000;        // the same friend invited at most this often

function Blank() {
  return { name: "", avatar: "", banner: "", account: false, kid: false, hideStats: false, at: 0, room: null,
           friends: [], incoming: [], outgoing: [], blocked: [], inbox: [], pinged: 0 };
}

function Clean(record) {
  const r = Object.assign(Blank(), record || {});
  for (const k of ["friends", "outgoing", "blocked"]) r[k] = Array.isArray(r[k]) ? r[k].filter((x) => typeof x === "string") : [];
  r.incoming = Array.isArray(r.incoming) ? r.incoming.filter((x) => x && typeof x.id === "string") : [];
  r.inbox = Array.isArray(r.inbox) ? r.inbox.filter((x) => x && typeof x.from === "string") : [];
  return r;
}

function Short(text, n) { return String(text || "").replace(/[\u0000-\u001f]/g, " ").trim().slice(0, n); }

function UserKey(user) {
  let key = "u_";
  for (const c of String(user || "").toLowerCase()) key += /[a-z0-9-]/.test(c) ? c : "_" + c.charCodeAt(0).toString(16).padStart(2, "0");
  return key;
}

async function ReadMany(data, project, id, keys) {
  const found = {};
  for (let i = 0; i < keys.length; i += 20) {
    const part = keys.slice(i, i + 20);
    if (part.length === 0) continue;
    try {
      const r = await data.getPrivateCustomItems(project, id, part);
      for (const x of r.data.results || []) found[x.key] = x;
    } catch (e) { /* missing items: nothing */ }
  }
  return found;
}

async function Read(data, project, player) {
  const got = await ReadMany(data, project, FRIENDS, [player]);
  const item = got[player];
  return { record: Clean(item ? item.value : null), lock: item ? item.writeLock : undefined, exists: !!item };
}

// Changes one player's record with its write lock (two changes at once: the later one reads again and retries).
async function Update(data, project, player, change) {
  for (let attempt = 0; attempt < 5; attempt++) {
    const { record, lock } = await Read(data, project, player);
    const result = change(record);
    if (result === false) return record;
    try {
      await data.setPrivateCustomItem(project, FRIENDS, lock ? { key: player, value: record, writeLock: lock } : { key: player, value: record });
      return record;
    } catch (e) {
      const status = e.response ? e.response.status : 0;
      if (status !== 409 && status !== 412) throw e;
    }
  }
  throw new Error("busy, try again");
}

function AfterOf(next) {
  if (!next) return undefined;
  const m = /[?&]after=([^&#]+)/.exec(String(next));
  return m ? decodeURIComponent(m[1]) : undefined;
}

async function AllItems(data, project, id, maxPages) {
  const items = [];
  let after, pages = 0;
  do {
    let page;
    try { page = (await data.getPrivateCustomItems(project, id, undefined, after)).data; }
    catch (e) { break; }
    for (const r of page.results || []) items.push(r);
    after = AfterOf(page.links && page.links.next);
    pages++;
  } while (after && pages < maxPages);
  return items;
}

async function IsAccount(context) {
  try {
    const r = await axios.get("https://player-auth.services.api.unity.com/v1/users/" + context.playerId,
      { headers: { Authorization: "Bearer " + context.accessToken, ProjectId: context.projectId } });
    const u = r.data || {};
    return !!(u.usernamepassword || (Array.isArray(u.externalIds) && u.externalIds.length > 0));
  } catch (e) { return null; }
}

function Remove(list, id) { const i = list.indexOf(id); if (i >= 0) list.splice(i, 1); }

// ------------------------------------------------------------------ the answer

async function Answer(data, project, me, record, said) {
  const now = Date.now();
  const ids = [...new Set([...record.friends, ...record.incoming.map((x) => x.id), ...record.outgoing, ...record.blocked])];
  const others = await ReadMany(data, project, FRIENDS, ids);
  const seen = await ReadMany(data, project, "presence", record.friends);
  const waitingItems = await AllItems(data, project, WAITING, 5);
  const waitingIds = new Set();
  const waiting = [];
  for (const w of waitingItems) {
    const v = w.value || {};
    if (now - Number(v.at || 0) > WAIT_WINDOW) continue;
    waitingIds.add(w.key);
    if (w.key === me || record.blocked.includes(w.key)) continue;
    waiting.push({ id: w.key, name: Short(v.name, 40), at: Number(v.at || 0), since: Number(v.since || v.at || 0), mode: Short(v.mode, 20), friend: record.friends.includes(w.key) });
  }
  const nameOf = (id) => { const o = others[id]; return o && o.value ? Short(o.value.name, 40) : ""; };
  const avatarOf = (id) => { const o = others[id]; return o && o.value ? Short(o.value.avatar, 60) : ""; };
  const friends = [];
  for (const id of record.friends) {
    const o = others[id];
    if (!o) continue;   // a deleted player
    const v = Clean(o.value);
    const lastSeen = Math.max(Number(v.at || 0), seen[id] ? Number(seen[id].value || 0) : 0);
    const room = v.room && now - Number(v.room.at || 0) < ROOM_WINDOW ? v.room : null;
    friends.push({ id, name: Short(v.name, 40), avatar: Short(v.avatar, 60), online: now - lastSeen < ONLINE_WINDOW,
                   room: room ? Short(room.code, 12) : "", roomname: room ? Short(room.name, 60) : "", waiting: waitingIds.has(id) });
  }
  friends.sort((a, b) => (b.online - a.online) || a.name.localeCompare(b.name));
  return {
    account: !!record.account,
    friends,
    incoming: record.incoming.filter((x) => others[x.id]).map((x) => ({ id: x.id, name: nameOf(x.id), avatar: avatarOf(x.id), at: x.at })),
    outgoing: record.outgoing.filter((x) => others[x]).map((x) => ({ id: x, name: nameOf(x) })),
    blocked: record.blocked.filter((x) => others[x]).map((x) => ({ id: x, name: nameOf(x) })),
    inbox: record.inbox,
    waiting,
    said: said || "",
  };
}

// ------------------------------------------------------------------ actions

async function Me(data, project, me, params, context) {
  const now = Date.now();
  const account = await IsAccount(context);
  const kid = String(params.kid || "") === "1";
  const user = !kid && account ? Short(params.user, 20) : "";
  let delivered = [];
  const record = await Update(data, project, me, (r) => {
    r.name = Short(params.name, 40) || r.name;
    r.avatar = Short(params.avatar, 60);
    r.banner = Short(params.banner, 60);
    if (account !== null) r.account = account;
    r.kid = kid;
    if (user) r.userKey = UserKey(user);   // so Delete my online data can take it out of the index
    r.hideStats = String(params.hide || "") === "1";
    r.at = now;
    const code = Short(params.room, 12);
    r.room = code ? { code, name: Short(params.roomname, 60), at: now } : null;
    r.inbox = r.inbox.filter((x) => now - Number(x.at || 0) < INBOX_LIFE);
    delivered = r.inbox;
    r.inbox = [];
  });
  record.inbox = delivered;
  if (user) {
    const key = UserKey(user);
    try {
      const got = await ReadMany(data, project, USERNAMES, [key]);
      if (!got[key] || got[key].value !== me) await data.setPrivateCustomItem(project, USERNAMES, { key, value: me });
    } catch (e) { /* the index only helps finding them */ }
  }
  // The waiting list.
  try {
    if (String(params.waiting || "") === "1") {
      const got = await ReadMany(data, project, WAITING, [me]);
      const old = got[me] && got[me].value ? got[me].value : null;
      const since = old && now - Number(old.at || 0) < WAIT_WINDOW ? Number(old.since || old.at) : now;
      await data.setPrivateCustomItem(project, WAITING, { key: me, value: { name: record.name, at: now, since, mode: Short(params.mode, 20) } });
    } else if (String(params.waiting || "") === "0") {
      try { await data.deletePrivateCustomItem(me, project, WAITING); } catch (e) { /* not on it */ }
    }
  } catch (e) { /* the list only helps */ }
  return Answer(data, project, me, record, "");
}

async function Request(data, project, me, params, context) {
  if (!(await IsAccount(context))) return Answer(data, project, me, (await Read(data, project, me)).record, "Make an account to add friends");
  let to = Short(params.to, 40);
  if (!to && params.user) {
    const key = UserKey(Short(params.user, 20));
    const got = await ReadMany(data, project, USERNAMES, [key]);
    to = got[key] ? String(got[key].value) : "";
    if (!to) return Answer(data, project, me, (await Read(data, project, me)).record, "No player has that username");
  }
  if (!to || to === me) return Answer(data, project, me, (await Read(data, project, me)).record, "That's you");
  const them = await Read(data, project, to);
  if (!them.exists) return Answer(data, project, me, (await Read(data, project, me)).record, "That player hasn't used friends yet: ask them to open Multiplayer once");
  if (!them.record.account) return Answer(data, project, me, (await Read(data, project, me)).record, "That player is a guest: they need an account for friends");
  const mine = (await Read(data, project, me)).record;
  if (mine.friends.includes(to)) return Answer(data, project, me, mine, "You're already friends");
  if (mine.friends.length >= MAX_FRIENDS) return Answer(data, project, me, mine, "You have " + MAX_FRIENDS + " friends: remove one first");
  // They asked me already: that's a yes both ways.
  if (mine.incoming.some((x) => x.id === to)) return Accept(data, project, me, { to }, context);
  const blockedMe = them.record.blocked.includes(me);
  const now = Date.now();
  if (!blockedMe)
    await Update(data, project, to, (r) => {
      if (r.incoming.some((x) => x.id === me) || r.friends.includes(me)) return false;
      if (r.incoming.length >= MAX_INCOMING) r.incoming.shift();
      r.incoming.push({ id: me, at: now });
    });
  // (a player who blocked them never hears of it: it looks sent)
  const record = await Update(data, project, me, (r) => {
    Remove(r.blocked, to);
    if (!r.outgoing.includes(to)) r.outgoing.push(to);
  });
  return Answer(data, project, me, record, "");
}

async function Accept(data, project, me, params, context) {
  const to = Short(params.to, 40);
  const mine = (await Read(data, project, me)).record;
  if (!mine.incoming.some((x) => x.id === to)) return Answer(data, project, me, mine, "That request isn't there any more");
  if (!(await IsAccount(context))) return Answer(data, project, me, mine, "Make an account to add friends");
  await Update(data, project, to, (r) => {
    Remove(r.outgoing, me);
    r.incoming = r.incoming.filter((x) => x.id !== me);
    if (!r.friends.includes(me)) r.friends.push(me);
  });
  const record = await Update(data, project, me, (r) => {
    r.incoming = r.incoming.filter((x) => x.id !== to);
    Remove(r.outgoing, to);
    if (!r.friends.includes(to)) r.friends.push(to);
  });
  return Answer(data, project, me, record, "");
}

async function Drop(data, project, me, to, block) {
  // Taken off both sides: a friendship, requests either way; blocking also keeps their requests and invites out.
  await Update(data, project, to, (r) => {
    Remove(r.friends, me);
    Remove(r.outgoing, me);
    r.incoming = r.incoming.filter((x) => x.id !== me);
    r.inbox = r.inbox.filter((x) => x.from !== me);
  });
  const record = await Update(data, project, me, (r) => {
    Remove(r.friends, to);
    Remove(r.outgoing, to);
    r.incoming = r.incoming.filter((x) => x.id !== to);
    r.inbox = r.inbox.filter((x) => x.from !== to);
    if (block && !r.blocked.includes(to)) {
      if (r.blocked.length >= MAX_BLOCKED) r.blocked.shift();
      r.blocked.push(to);
    }
  });
  return Answer(data, project, me, record, "");
}

async function Invite(data, project, me, params, kind) {
  const now = Date.now();
  const mine = (await Read(data, project, me)).record;
  const targets = kind === "play" ? mine.friends : [Short(params.to, 40)];
  if (kind === "invite" && !mine.friends.includes(targets[0])) return Answer(data, project, me, mine, "You can only invite friends");
  if (kind === "play" && now - Number(mine.pinged || 0) < PING_GAP) return Answer(data, project, me, mine, "You told your friends a moment ago");
  if (kind === "play" && targets.length === 0) return Answer(data, project, me, mine, "Add some friends first");
  let sent = 0;
  for (const to of targets) {
    try {
      await Update(data, project, to, (r) => {
        if (r.blocked.includes(me) || !r.friends.includes(me)) return false;
        const last = r.inbox.find((x) => x.from === me && x.kind === kind);
        if (last && now - Number(last.at || 0) < INVITE_GAP) return false;
        r.inbox = r.inbox.filter((x) => !(x.from === me && x.kind === kind));
        if (r.inbox.length >= MAX_INBOX) r.inbox.shift();
        r.inbox.push({ id: me.slice(0, 8) + now.toString(36), kind, from: me, name: mine.name, code: kind === "invite" ? Short(params.code, 12) : "",
                       room: kind === "invite" ? Short(params.roomname, 60) : "", at: now });
        sent++;
      });
    } catch (e) { /* one friend's record busy: the others still get it */ }
  }
  let record = mine;
  if (kind === "play") record = await Update(data, project, me, (r) => { r.pinged = now; });
  return Answer(data, project, me, record, sent === 0 && kind === "play" ? "None of your friends can be told right now" : "");
}

async function Profile(data, project, me, params) {
  const to = Short(params.to, 40);
  const mine = (await Read(data, project, me)).record;
  const them = await Read(data, project, to);
  const now = Date.now();
  let stats = null, badges = [];
  try {
    const got = await data.getProtectedItems(project, to, ["stats", "badges"]);
    const pick = (k) => { const r = (got.data.results || []).find((x) => x.key === k); return r ? r.value : null; };
    stats = pick("stats");
    const b = pick("badges");
    badges = Array.isArray(b) ? b.filter((x) => typeof x === "string") : (b && Array.isArray(b.list) ? b.list : []);
  } catch (e) { /* none */ }
  const seen = await ReadMany(data, project, "presence", [to]);
  const lastSeen = Math.max(Number(them.record.at || 0), seen[to] ? Number(seen[to].value || 0) : 0);
  const v = them.record;
  const relation = mine.friends.includes(to) ? "friend" : mine.incoming.some((x) => x.id === to) ? "incoming"
    : mine.outgoing.includes(to) ? "outgoing" : mine.blocked.includes(to) ? "blocked" : "none";
  const blank = { matches: 0, wins: 0, losses: 0, ties: 0, points: 0, skillsRuns: 0, skillsBest: 0, programmingRuns: 0, programmingBest: 0 };
  const shown = v.hideStats && to !== me ? null : Object.assign(blank, stats || {});
  if (shown) delete shown.lastMatch;
  const answer = await Answer(data, project, me, mine, "");
  answer.profile = {
    id: to, known: them.exists, name: Short(v.name, 40), avatar: Short(v.avatar, 60), banner: Short(v.banner, 60), account: !!v.account,
    online: now - lastSeen < ONLINE_WINDOW, stats: shown, hidden: !!(v.hideStats && to !== me), badges, relation,
    friends: v.friends.length,
  };
  return answer;
}

module.exports = async ({ params, context, logger }) => {
  // The player's own details come as one JSON string ("me": Cloud Code takes at most 10 parameters).
  if (params && typeof params.me === "string" && params.me.length > 0) {
    try {
      const me = JSON.parse(params.me);
      if (me && typeof me === "object")
        for (const k of ["name", "user", "avatar", "banner", "room", "roomname", "waiting", "mode", "hide", "kid"])
          if (me[k] !== undefined && params[k] === undefined) params[k] = String(me[k]);
    } catch (e) { /* ignored */ }
  }
  const data = new DataApi({ accessToken: context.serviceToken });
  const project = context.projectId, me = context.playerId;
  const action = String(params.action || "me");
  try {
    if (action === "me") return await Me(data, project, me, params, context);
    if (action === "request") return await Request(data, project, me, params, context);
    if (action === "accept") return await Accept(data, project, me, params, context);
    if (action === "decline" || action === "cancel" || action === "remove") return await Drop(data, project, me, Short(params.to, 40), false);
    if (action === "block") return await Drop(data, project, me, Short(params.to, 40), true);
    if (action === "unblock") return await Answer(data, project, me, await Update(data, project, me, (r) => { Remove(r.blocked, Short(params.to, 40)); }), "");
    if (action === "invite") return await Invite(data, project, me, params, "invite");
    if (action === "play") return await Invite(data, project, me, params, "play");
    if (action === "profile") return await Profile(data, project, me, params);
    return { said: "unknown action" };
  } catch (e) {
    logger.warning("Friends " + action + ": " + (e.response ? e.response.status + " " + JSON.stringify(e.response.data).slice(0, 200) : e.message));
    return { said: "Friends aren't available right now (" + (e.response ? e.response.status : e.message) + ")" };
  }
};

module.exports.params = {
  action: { type: "STRING", required: false },
  me: { type: "STRING", required: false },   // JSON: name, user, avatar, banner, room, roomname, waiting, mode, hide, kid
  to: { type: "STRING", required: false },
  user: { type: "STRING", required: false },
  code: { type: "STRING", required: false },
  roomname: { type: "STRING", required: false },
};
