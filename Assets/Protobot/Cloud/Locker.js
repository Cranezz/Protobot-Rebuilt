// V2 (Phase C/D of Docs/Arena plan.md): the player's Gears and cosmetics. Gears are earned only by playing (RecordMatch.js
// and SubmitSkillsRun.js add them: never bought, can't be traded or cashed out) and spent on cases; a case's roll
// happens here, never in the app. Kept in the player's protected data "locker" ({ gears, owned: [ids], ... }): only Cloud
// Code writes it.
//   action "get":  returns { gears, owned, cases }
//   action "open": params.box = a case id: takes its price, rolls a rarity by the case's odds, then an item of that
//                  rarity in the case; one already owned gives Gears back (DUPLICATE). Returns { item, rarity, duplicate,
//                  refund, gears, owned }.
// The item ids must match Online/Cosmetics.cs (cs/_lockercheck.cs compares them).
const { DataApi } = require("@unity-services/cloud-save-1.4");

const RARITIES = ["common", "rare", "epic", "legendary", "mythic"];
const ODDS = { common: 60, rare: 25, epic: 10, legendary: 4, mythic: 1 };   // percent
const DUPLICATE = { common: 15, rare: 30, epic: 60, legendary: 120, mythic: 250 };   // Gears back

const ITEMS = {
  common: ["hat.party.red", "hat.party.blue", "hat.beanie", "aura.white", "aura.red", "aura.blue", "trail.white", "trail.red", "trail.blue", "glow.cyan"],
  rare: ["hat.tophat", "hat.cone", "aura.green", "aura.purple", "trail.green", "glow.purple", "glow.orange"],
  epic: ["hat.propeller", "hat.wizard", "aura.gold", "trail.gold", "glow.gold"],
  legendary: ["hat.crown", "hat.halo", "aura.rainbow", "trail.rainbow", "glow.rainbow"],
  mythic: ["hat.gear", "aura.twin", "trail.comet"],
};

const CASES = {
  gear: { name: "Gear case", price: 100, kinds: null },          // everything
  hat: { name: "Hat case", price: 150, kinds: ["hat"] },
};

function poolOf(box) {
  const pool = {};
  for (const r of RARITIES) pool[r] = ITEMS[r].filter((id) => !box.kinds || box.kinds.includes(id.split(".")[0]));
  return pool;
}

module.exports = async ({ params, context, logger }) => {
  const data = new DataApi({ accessToken: context.serviceToken });
  const locker = await read(data, context.projectId, context.playerId);
  const cases = Object.keys(CASES).map((id) => ({ id, name: CASES[id].name, price: CASES[id].price, odds: ODDS }));
  const action = String(params.action || "get");
  if (action === "get") return { gears: locker.gears, owned: locker.owned, cases };
  if (action !== "open") return { error: "unknown action" };

  const id = String(params.box || "");
  const box = CASES[id];
  if (!box) return { error: "no such case", gears: locker.gears, owned: locker.owned };
  if (locker.gears < box.price) return { error: "not enough Gears", gears: locker.gears, owned: locker.owned };

  const pool = poolOf(box);
  let roll = Math.random() * 100;
  let rarity = RARITIES[RARITIES.length - 1];
  for (const r of RARITIES) {
    if (roll < ODDS[r]) { rarity = r; break; }
    roll -= ODDS[r];
  }
  // a rarity the case has nothing of: the next one down
  let at = RARITIES.indexOf(rarity);
  while (at > 0 && pool[RARITIES[at]].length === 0) at--;
  rarity = RARITIES[at];
  const items = pool[rarity];
  if (items.length === 0) return { error: "the case is empty", gears: locker.gears, owned: locker.owned };
  const item = items[Math.floor(Math.random() * items.length)];

  locker.gears -= box.price;
  const duplicate = locker.owned.includes(item);
  const refund = duplicate ? DUPLICATE[rarity] : 0;
  locker.gears += refund;
  if (!duplicate) locker.owned.push(item);
  locker.opened = (locker.opened || 0) + 1;
  try {
    await data.setProtectedItem(context.projectId, context.playerId, { key: "locker", value: locker });
  } catch (e) {
    logger.warning("Locker: couldn't save: " + e.message);
    return { error: "couldn't save it, try again" };
  }
  logger.info("Case opened", { player: context.playerId, box: id, item, rarity, duplicate });
  return { item, rarity, duplicate, refund, gears: locker.gears, owned: locker.owned };
};

async function read(data, projectId, playerId) {
  const blank = { gears: 0, owned: [], day: "", earnedToday: 0, skillsToday: 0, firstMatchDay: "", opened: 0 };
  try {
    const got = await data.getProtectedItems(projectId, playerId, ["locker"]);
    const found = got.data.results.find((r) => r.key === "locker");
    const value = Object.assign(blank, found ? found.value : {});
    if (!Array.isArray(value.owned)) value.owned = [];
    value.gears = Math.max(0, Math.round(Number(value.gears) || 0));
    return value;
  } catch (e) {
    return blank;
  }
}

module.exports.params = {
  action: { type: "STRING", required: false },
  box: { type: "STRING", required: false },
};
