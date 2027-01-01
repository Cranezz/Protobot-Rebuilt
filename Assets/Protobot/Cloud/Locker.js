// V2 (Phase C/D of Docs/Arena plan.md): the player's Gears and cosmetics. Gears are earned only by playing (RecordMatch.js
// and SubmitSkillsRun.js add them: never bought, can't be traded or cashed out) and spent on cases; a case's roll
// happens here, never in the app. Kept in the player's protected data "locker" ({ gears, owned: [ids], ... }): only Cloud
// Code writes it.
//   action "get":  returns { gears, owned, counts, cases }   (counts: how many of each skin)
//   action "open": params.box = a case id: takes its price, rolls a rarity by the case's odds, then an item of that
//                  rarity in the case; one already owned gives Gears back (DUPLICATE). Returns { item, rarity, duplicate,
//                  refund, gears, owned }.
// Build 155: zebra and tiger skins.
// Build 166: the Color case gives colors no paint can (metal flake, candy, pearl, color shift, brushed, glitter; the app's
// Color tool paints plain colors for free); the old plain colors are RETIRED (owned ones still count, none rolled). More
// fades and textures in the Skin case. Charms are counted too (a duplicate adds one: a robot hangs as many as you own).
// Build 177: themes ("theme.*"), profile pictures ("avatar.*") and profile backgrounds ("banner.*"); the Theme and Profile
// cases. NOT published yet: waiting for the owner's OK (it changes what live players' cases give).
// Build 182: more skins, colors, charms, themes, profile pictures and backgrounds; stat trackers: a charm rolled from a
// case is now and then (TRACKER_CHANCE) a stat tracker copy that keeps one stat, chosen at random (TRACKER_STATS); the
// app counts it while the charm hangs on the player's robot and adds it with action "track" (capped per call and per day).
//   action "track": params.adds = JSON { trackerId: amount }. Returns the usual answer with trackers.
// Build 191: more of every kind (12 skins, 4 colors, 5 hats, auras, trails, underglows, neon, 5 plates, 4 charms, 6 themes,
// 7 profile pictures, 5 backgrounds).
// Build 219: "get" also answers solo (today's goals, paid runs and time played: Solo below).
// Build 220: and together (today's quests with others: Quests below).
// The item ids must match Online/Cosmetics.cs (cs/_lockercheck.cs compares them).
const axios = require("axios-1.6");
const { DataApi } = require("@unity-services/cloud-save-1.4");

const RARITIES = ["common", "rare", "epic", "legendary", "mythic"];
const ODDS = { common: 60, rare: 25, epic: 10, legendary: 4, mythic: 1 };   // percent
const DUPLICATE = { common: 15, rare: 30, epic: 60, legendary: 120, mythic: 250 };   // Gears back

const ITEMS = {
  common: ["hat.party.red", "hat.party.blue", "hat.beanie", "aura.white", "aura.red", "aura.blue", "trail.white", "trail.red", "trail.blue", "glow.cyan",
    "neon.cyan", "neon.red", "neon.white", "finish.stripes", "finish.ocean", "plate.classic", "plate.red", "plate.blue",
    "color.flake.red", "color.flake.blue", "color.flake.green", "color.flake.purple", "color.flake.gunmetal", "color.candy.red", "color.candy.blue",
    "color.pearl.white", "color.brushed.gold", "color.brushed.titanium", "finish.fire", "finish.mint", "finish.wood",
    "charm.dice", "charm.gear", "charm.cone",
    "theme.slate", "theme.forest", "theme.crimson", "theme.sand", "avatar.gear", "avatar.wrench", "avatar.leaf", "avatar.heart", "avatar.cat", "avatar.dog", "banner.steel", "banner.dusk", "banner.stripes", "banner.field",
    "finish.checker", "finish.dots", "finish.digicamo", "color.flake.orange", "color.candy.purple", "color.brushed.copper", "color.candy.green",
    "charm.donut", "charm.battery", "theme.charcoal", "theme.olive", "theme.cobalt", "theme.blossom",
    "avatar.fish", "avatar.mountain", "avatar.anchor", "banner.mint", "banner.blueprint",
    // build 191
    "hat.chef", "hat.santa", "aura.cyan", "trail.purple", "glow.red", "glow.green", "neon.blue", "finish.plaid", "finish.lowpoly", "finish.chevron", "finish.pinkcamo", "color.flake.gold", "color.candy.orange", "plate.junkyard", "charm.mushroom", "charm.wrench", "theme.midnight", "theme.peach", "avatar.star", "avatar.sun", "avatar.bug", "banner.forest", "banner.peach"],
  rare: ["hat.tophat", "hat.cone", "aura.green", "aura.purple", "trail.green", "glow.purple", "glow.orange",
    "neon.green", "neon.pink", "finish.camo", "finish.carbon", "finish.sunset", "finish.tiger", "plate.carbon", "plate.neon",
    "color.chameleon.violet", "color.chameleon.teal", "color.pearl.pink", "color.glitter.black", "color.glitter.pink", "color.brushed.rose",
    "finish.diamond", "finish.split", "charm.wheel", "charm.pin",
    "theme.ocean", "theme.grape", "theme.red", "theme.blue", "theme.mint", "avatar.target", "avatar.gamepad", "avatar.cpu", "avatar.bird", "avatar.music", "banner.dots", "banner.waves", "banner.hex", "banner.red", "banner.blue",
    "finish.topo", "finish.snake", "finish.tiedye", "color.chameleon.fire", "color.glitter.blue", "color.pearl.mint",
    "charm.cup", "charm.bulb", "theme.sunset", "theme.coffee", "theme.lime", "theme.glacier",
    "avatar.bot", "avatar.puzzle", "banner.candy", "banner.ocean",
    // build 191
    "hat.cowboy", "aura.pink", "aura.orange", "trail.pink", "trail.cyan", "glow.blue", "neon.orange", "neon.purple", "finish.rust", "finish.leopard", "finish.scales", "finish.redcarbon", "color.chameleon.ocean", "color.glitter.gold", "plate.plaid", "charm.ghost", "theme.rose", "theme.lagoon", "avatar.shield", "avatar.hammer", "banner.circuit"],
  epic: ["hat.propeller", "hat.wizard", "aura.gold", "trail.gold", "glow.gold",
    "neon.gold", "neon.pulse", "finish.hex", "finish.marble", "finish.zebra", "plate.flames", "plate.gold", "charm.duck",
    "theme.aurora", "theme.synthwave", "theme.circuit", "avatar.rocket", "avatar.zap", "avatar.ghost", "avatar.skull", "banner.stars", "banner.sunset",
    "finish.circuit", "finish.damascus", "charm.rocket", "theme.matrix", "theme.citylights", "theme.winter",
    "avatar.snowflake", "avatar.swords", "banner.honey",
    // build 191
    "hat.viking", "aura.ice", "trail.fire", "glow.pink", "neon.heartbeat", "finish.ripple", "finish.ice", "plate.ice", "charm.planet", "theme.cyberpunk", "avatar.magnet", "banner.ember"],
  legendary: ["hat.crown", "hat.halo", "aura.rainbow", "trail.rainbow", "glow.rainbow",
    "neon.rainbow", "finish.holo", "finish.galaxy", "plate.holo", "plate.rainbow", "charm.trophy",
    "theme.nebula", "theme.molten", "avatar.flame", "avatar.atom", "avatar.crown", "banner.aurora", "banner.lava",
    "finish.electric", "charm.star", "theme.plasma", "theme.deepspace", "avatar.moon", "banner.galaxy",
    // build 191
    "hat.ufo", "finish.neongrid", "plate.grid", "theme.borealis", "avatar.infinity", "banner.nebula"],
  mythic: ["hat.gear", "aura.twin", "trail.comet", "neon.plasma", "finish.lava", "plate.galaxy", "charm.crystal",
    "theme.prism", "avatar.gem", "avatar.trophy", "banner.prism",
    "finish.aurora", "theme.gilded",
    // build 191
    "finish.inferno", "plate.inferno"],
};

// Build 146: four tiered cases that can give anything (the dearer, the rarer), then one per theme. Odds are percent by
// rarity (common, rare, epic, legendary, mythic). Build 148: skins ("finish.*" patterns and "color.*" plain colors) are
// counted, not owned once: one skin colors one area of one part, so a case gives several (plain colors many) and a
// skin already owned adds to its count instead of giving Gears back. Crates ("slots") give several items at once.
const CASES = {
  bronze: { name: "Bronze case", price: 100, kinds: null, odds: [60, 25, 10, 4, 1] },
  silver: { name: "Silver case", price: 250, kinds: null, odds: [30, 40, 20, 8, 2] },
  gold: { name: "Gold case", price: 600, kinds: null, odds: [0, 30, 45, 20, 5] },
  diamond: { name: "Diamond case", price: 1500, kinds: null, odds: [0, 0, 40, 45, 15] },
  hat: { name: "Hat case", price: 150, kinds: ["hat"], odds: [60, 25, 10, 4, 1] },
  neon: { name: "Neon case", price: 150, kinds: ["neon"], odds: [60, 25, 10, 4, 1] },
  finish: { name: "Skin case", price: 150, kinds: ["finish"], odds: [60, 25, 10, 4, 1] },
  color: { name: "Color case", price: 60, kinds: ["color"], odds: [80, 20, 0, 0, 0] },
  charm: { name: "Charm case", price: 150, kinds: ["charm"], odds: [60, 25, 10, 4, 1] },   // build 150
  plate: { name: "Name plate case", price: 150, kinds: ["plate"], odds: [60, 25, 10, 4, 1] },
  // build 177: themes for the whole app (the rarer ones animated) and profile pictures with backgrounds
  theme: { name: "Theme case", price: 200, kinds: ["theme"], odds: [60, 25, 10, 4, 1] },
  profile: { name: "Profile case", price: 120, kinds: ["avatar", "banner"], odds: [60, 25, 10, 4, 1] },
  // build 157: a cheap crate so players who only build get crates too (a day's playtime Gears opens one)
  workbench: { name: "Workbench crate", price: 120, slots: [
    { kinds: ["color"], odds: [80, 20, 0, 0, 0] }, { kinds: ["color"], odds: [80, 20, 0, 0, 0] },
    { kinds: ["finish"], odds: [60, 25, 10, 4, 1] }] },
  pit: { name: "Pit crate", price: 350, slots: [
    { kinds: ["color"], odds: [80, 20, 0, 0, 0] }, { kinds: ["color"], odds: [80, 20, 0, 0, 0] },
    { kinds: ["finish"], odds: [60, 25, 10, 4, 1] }, { kinds: null, odds: [60, 25, 10, 4, 1] }] },
  champion: { name: "Champion crate", price: 1100, slots: [
    { kinds: ["color"], odds: [60, 40, 0, 0, 0] }, { kinds: ["color"], odds: [60, 40, 0, 0, 0] },
    { kinds: ["finish"], odds: [30, 40, 20, 8, 2] }, { kinds: ["finish"], odds: [30, 40, 20, 8, 2] },
    { kinds: null, odds: [30, 40, 20, 8, 2] }, { kinds: null, odds: [0, 30, 45, 20, 5] }] },
};

// build 166: retired (never rolled; players who own some keep them)
const RETIRED = ["color.red", "color.blue", "color.green", "color.yellow", "color.orange", "color.purple", "color.white", "color.black", "color.gray", "color.pink",
  "color.teal", "color.lime", "color.navy", "color.maroon", "color.sky", "color.gold"];

// build 182: stat trackers
const TRACKER_CHANCE = 0.1;
const TRACKER_STATS = ["points", "matches", "wins", "runs", "inches", "parts"];
const TRACK_CALL = { points: 800, matches: 3, wins: 3, runs: 6, inches: 30000, parts: 500 };   // most one call adds
const TRACK_DAY = { points: 10000, matches: 100, wins: 100, runs: 200, inches: 500000, parts: 6000 };   // most a day adds
function newTracker(charm) {
  return { id: "t" + Date.now().toString(36) + Math.floor(Math.random() * 1679616).toString(36), charm,
    stat: TRACKER_STATS[Math.floor(Math.random() * TRACKER_STATS.length)], n: 0, at: Date.now() };
}

const SKIN_KINDS = ["finish", "color", "charm"];   // counted kinds (build 166: charms too)
function isSkin(id) { return SKIN_KINDS.includes(id.split(".")[0]); }
// how many of a skin one roll gives: plain colors in bulk, rarer patterns fewer
function skinCount(id, rarity) {
  if (id.startsWith("charm.")) return 1;
  const color = id.startsWith("color.");
  const range = color ? { common: [6, 10], rare: [4, 6] }[rarity] || [3, 4]
    : { common: [3, 4], rare: [2, 3], epic: [1, 2] }[rarity] || [1, 1];
  return range[0] + Math.floor(Math.random() * (range[1] - range[0] + 1));
}

function poolOf(kinds) {
  const pool = {};
  for (const r of RARITIES) pool[r] = ITEMS[r].filter((id) => !kinds || kinds.includes(id.split(".")[0]));
  return pool;
}

// one roll: a rarity by the odds (one the pool has nothing of: the next one down, else up), then an item of it
function roll(slot) {
  const pool = poolOf(slot.kinds);
  let r = Math.random() * 100;
  let at = RARITIES.length - 1;
  for (let i = 0; i < RARITIES.length; i++) {
    if (r < slot.odds[i]) { at = i; break; }
    r -= slot.odds[i];
  }
  let down = at;
  while (down > 0 && pool[RARITIES[down]].length === 0) down--;
  if (pool[RARITIES[down]].length === 0) { down = at; while (down < RARITIES.length - 1 && pool[RARITIES[down]].length === 0) down++; }
  const rarity = RARITIES[down];
  const items = pool[rarity];
  if (items.length === 0) return null;
  return { item: items[Math.floor(Math.random() * items.length)], rarity };
}

// build 158: the developer's accounts (Cloud Save private custom "secrets"/"devAccounts": player ids, commas) have
// unlimited Gears: their count is topped up to DEV_GEARS whenever the Locker is read or a case is opened.
const DEV_GEARS = 1000000;
async function isDev(data, projectId, playerId) {
  try {
    const s = await data.getPrivateCustomItems(projectId, "secrets", ["devAccounts"]);
    const found = s.data.results.find((r) => r.key === "devAccounts");
    return String(found ? found.value : "").split(",").map((x) => x.trim()).includes(playerId);
  } catch (e) { return false; }
}

module.exports = async ({ params, context, logger }) => {
  const data = new DataApi({ accessToken: context.serviceToken });
  const locker = await read(data, context.projectId, context.playerId);
  const dev = await isDev(data, context.projectId, context.playerId);
  if (dev) locker.gears = Math.max(locker.gears, DEV_GEARS);
  const cases = Object.keys(CASES).map((id) => ({ id, name: CASES[id].name, price: CASES[id].price, odds: CASES[id].odds || null, slots: CASES[id].slots ? CASES[id].slots.length : 1 }));
  const action = String(params.action || "get");
  const answer = (extra) => Object.assign({ gears: locker.gears, owned: locker.owned, counts: locker.counts, trackers: locker.trackers }, extra);
  const today = new Date().toISOString().slice(0, 10);
  if (action === "get") return answer(locker.unread ? { cases } : { cases, solo: Solo(locker, today), together: { day: today, quests: Quests(locker, today) } });   // (builds 219, 220)
  if (action === "track") return track(data, context, locker, params, answer, logger);   // build 182
  if (action !== "open") return { error: "unknown action" };

  const id = String(params.box || "");
  const box = CASES[id];
  if (!box) return answer({ error: "no such case" });
  if (locker.unread) return answer({ error: "couldn't read your Locker, try again" });   // build 156
  if (!dev && !(await IsAccount(context))) return answer({ error: "make an account to open cases" });   // V2 (build 170)
  if (locker.gears < box.price) return answer({ error: "not enough Gears" });

  const slots = box.slots || [{ kinds: box.kinds, odds: box.odds }];
  const got = [];
  locker.gears -= box.price;
  for (const slot of slots) {
    const r = roll(slot);
    if (!r) continue;
    if (isSkin(r.item)) {
      const count = skinCount(r.item, r.rarity);
      locker.counts[r.item] = (locker.counts[r.item] || 0) + count;
      const duplicate = locker.owned.includes(r.item);
      if (!duplicate) locker.owned.push(r.item);
      const entry = { item: r.item, rarity: r.rarity, duplicate: false, refund: 0, count, total: locker.counts[r.item] };
      if (r.item.startsWith("charm.") && Math.random() < TRACKER_CHANCE) {   // build 182
        const t = newTracker(r.item);
        locker.trackers.push(t);
        entry.tracker = { id: t.id, stat: t.stat };
      }
      got.push(entry);
    } else {
      const duplicate = locker.owned.includes(r.item);
      const refund = duplicate ? DUPLICATE[r.rarity] : 0;
      locker.gears += refund;
      if (!duplicate) locker.owned.push(r.item);
      got.push({ item: r.item, rarity: r.rarity, duplicate, refund, count: 1 });
    }
  }
  if (got.length === 0) return { error: "the case is empty" };
  if (dev) locker.gears = Math.max(locker.gears, DEV_GEARS);
  locker.opened = (locker.opened || 0) + 1;
  try {
    // build 156: with the write lock: a payout landing meanwhile makes this fail instead of being undone
    await data.setProtectedItem(context.projectId, context.playerId, locker.lock ? { key: "locker", value: locker, writeLock: locker.lock } : { key: "locker", value: locker });
  } catch (e) {
    logger.warning("Locker: couldn't save: " + e.message);
    return { error: "couldn't save it, try again" };
  }
  logger.info("Case opened", { player: context.playerId, box: id, items: got.map((g) => g.item).join(",") });
  const first = got[0];
  return answer({ item: first.item, rarity: first.rarity, duplicate: first.duplicate, refund: first.refund, count: first.count, tracker: first.tracker, items: got });
};

// build 182: adds counted stats to the player's trackers, within what one call and one day may add
async function track(data, context, locker, params, answer, logger) {
  if (locker.unread) return answer({ error: "couldn't read your Locker, try again" });
  let adds;
  try { adds = JSON.parse(String(params.adds || "{}")); } catch (e) { return answer({ error: "bad adds" }); }
  const today = new Date().toISOString().slice(0, 10);
  if (!locker.trackDay || locker.trackDay.day !== today) locker.trackDay = { day: today, sums: {} };
  const sums = locker.trackDay.sums;
  let changed = false;
  for (const id of Object.keys(adds || {})) {
    const t = locker.trackers.find((x) => x.id === id);
    if (!t) continue;
    let n = Math.max(0, Math.round(Number(adds[id]) || 0));
    n = Math.min(n, TRACK_CALL[t.stat] || 0, Math.max(0, (TRACK_DAY[t.stat] || 0) - (sums[t.stat] || 0)));
    if (n <= 0) continue;
    t.n = (Number(t.n) || 0) + n;
    sums[t.stat] = (sums[t.stat] || 0) + n;
    changed = true;
  }
  if (!changed) return answer({});
  try {
    await data.setProtectedItem(context.projectId, context.playerId, locker.lock ? { key: "locker", value: locker, writeLock: locker.lock } : { key: "locker", value: locker });
  } catch (e) {
    logger.warning("Locker: couldn't save trackers: " + e.message);
    return answer({ error: "couldn't save, try again" });
  }
  return answer({});
}

// V2 (build 219, issue #62): the day so far for someone playing alone, shown on the Shop's Earn Gears page: the daily
// goals and skills runs (paid by SubmitSkillsRun.js, which has the same SOLO_* and Solo()) and the time in Protobot
// (Presence.js "playtime", PLAY_GEARS a PLAY_SECONDS up to PLAY_DAY_CAP). Only told here: nothing is paid.
const EARN_CAP = 500, PLAY_DAY_CAP = 120;
const SOLO_RUN = 15, SOLO_RUNS = 10;
const SOLO_GOALS = [{ id: "score", gears: 50 }, { id: "program", gears: 50 }, { id: "best", gears: 50 }];
function Solo(locker, today) {
  const same = locker.day === today;
  const done = locker.goals && locker.goals.day === today && Array.isArray(locker.goals.done) ? locker.goals.done : [];
  const played = locker.played && locker.played.day === today ? Number(locker.played.paid) || 0 : 0;
  return {
    day: today,
    goals: SOLO_GOALS.map((g) => ({ id: g.id, gears: g.gears, done: done.includes(g.id) })),
    runs: Math.min(SOLO_RUNS, same ? Number(locker.skillsToday) || 0 : 0), runsMost: SOLO_RUNS, runGears: SOLO_RUN,
    earned: same ? Number(locker.earnedToday) || 0 : 0, cap: EARN_CAP,
    played, playedMost: PLAY_DAY_CAP,
  };
}

// V2 (build 220): the day's quests with others, paid by RecordMatch.js, which has the same QUESTS and Quests().
const QUESTS = [{ id: "match", gears: 50, need: 1 }, { id: "three", gears: 75, need: 3 }];
function Quests(locker, today) {
  const q = locker.quests && locker.quests.day === today ? locker.quests : {};
  const done = Array.isArray(q.done) ? q.done : [];
  const first = locker.firstMatchDay === today;
  const have = { match: first ? 1 : 0, three: Number(q.matches) || 0 };
  return QUESTS.map((x) => {
    const paid = x.id === "match" ? first : done.includes(x.id);
    return { id: x.id, gears: x.gears, need: x.need, have: paid ? x.need : Math.min(x.need, have[x.id] || 0), done: paid };
  });
}

async function read(data, projectId, playerId) {
  const blank = { gears: 0, owned: [], counts: {}, trackers: [], day: "", earnedToday: 0, skillsToday: 0, firstMatchDay: "", opened: 0 };
  try {
    const got = await data.getProtectedItems(projectId, playerId, ["locker", "playtime"]);
    const found = got.data.results.find((r) => r.key === "locker");
    const value = Object.assign(blank, found ? found.value : {});
    Object.defineProperty(value, "lock", { value: found ? found.writeLock : undefined, enumerable: false });   // build 156
    const played = got.data.results.find((r) => r.key === "playtime");
    Object.defineProperty(value, "played", { value: played ? played.value : null, enumerable: false });   // build 219
    if (!Array.isArray(value.owned)) value.owned = [];
    if (!value.counts || typeof value.counts !== "object") value.counts = {};
    if (!Array.isArray(value.trackers)) value.trackers = [];   // build 182
    // skins owned before build 148 count as one each
    for (const id of value.owned) if (isSkin(id) && !(value.counts[id] > 0)) value.counts[id] = 1;
    value.gears = Math.max(0, Math.round(Number(value.gears) || 0));
    return value;
  } catch (e) {
    Object.defineProperty(blank, "unread", { value: true, enumerable: false });   // build 156: never saved over
    return blank;
  }
}

module.exports.params = {
  action: { type: "STRING", required: false },
  box: { type: "STRING", required: false },
  adds: { type: "STRING", required: false },   // build 182
};

// V2 (build 170): Gears only for accounts (a guest's are lost with its computer and made farming easy). Asked of Unity's
// player sign-in service with the player's own token: an account has a username and password (or another sign-in).
// null when it couldn't be checked (no Gears then either).
async function IsAccount(context) {
  try {
    const r = await axios.get("https://player-auth.services.api.unity.com/v1/users/" + context.playerId,
      { headers: { Authorization: "Bearer " + context.accessToken, ProjectId: context.projectId } });
    const u = r.data || {};
    return !!(u.usernamepassword || (Array.isArray(u.externalIds) && u.externalIds.length > 0));
  } catch (e) { return null; }
}
