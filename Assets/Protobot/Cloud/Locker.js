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
    "charm.dice", "charm.gear", "charm.cone"],
  rare: ["hat.tophat", "hat.cone", "aura.green", "aura.purple", "trail.green", "glow.purple", "glow.orange",
    "neon.green", "neon.pink", "finish.camo", "finish.carbon", "finish.sunset", "finish.tiger", "plate.carbon", "plate.neon",
    "color.chameleon.violet", "color.chameleon.teal", "color.pearl.pink", "color.glitter.black", "color.glitter.pink", "color.brushed.rose",
    "finish.diamond", "finish.split", "charm.wheel", "charm.pin"],
  epic: ["hat.propeller", "hat.wizard", "aura.gold", "trail.gold", "glow.gold",
    "neon.gold", "neon.pulse", "finish.hex", "finish.marble", "finish.zebra", "plate.flames", "plate.gold", "charm.duck"],
  legendary: ["hat.crown", "hat.halo", "aura.rainbow", "trail.rainbow", "glow.rainbow",
    "neon.rainbow", "finish.holo", "finish.galaxy", "plate.holo", "plate.rainbow", "charm.trophy"],
  mythic: ["hat.gear", "aura.twin", "trail.comet", "neon.plasma", "finish.lava", "plate.galaxy", "charm.crystal"],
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
  const answer = (extra) => Object.assign({ gears: locker.gears, owned: locker.owned, counts: locker.counts }, extra);
  if (action === "get") return answer({ cases });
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
      got.push({ item: r.item, rarity: r.rarity, duplicate: false, refund: 0, count, total: locker.counts[r.item] });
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
  return answer({ item: first.item, rarity: first.rarity, duplicate: first.duplicate, refund: first.refund, count: first.count, items: got });
};

async function read(data, projectId, playerId) {
  const blank = { gears: 0, owned: [], counts: {}, day: "", earnedToday: 0, skillsToday: 0, firstMatchDay: "", opened: 0 };
  try {
    const got = await data.getProtectedItems(projectId, playerId, ["locker"]);
    const found = got.data.results.find((r) => r.key === "locker");
    const value = Object.assign(blank, found ? found.value : {});
    Object.defineProperty(value, "lock", { value: found ? found.writeLock : undefined, enumerable: false });   // build 156
    if (!Array.isArray(value.owned)) value.owned = [];
    if (!value.counts || typeof value.counts !== "object") value.counts = {};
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
