// V2: an online match's result for the player who played it (each player records their own): matches, wins, losses,
// ties and points in their stats (protected data: only Cloud Code writes it). At most one match a minute counts.
// V2 (build 107): with the match's id (from the host's plan) and the player's alliance ("red" = "1"), the result is also
// kept as private custom data "matches" ("m<match>_<player>": { match, player, at, red, mine, theirs }) for the
// ratings DiscordStats.js works out (each player writes their own item: no two write the same one).
// V2 (Phase C): and Gears (earnGears).
const { DataApi } = require("@unity-services/cloud-save-1.4");

module.exports = async ({ params, context, logger }) => {
  const mine = Math.round(Number(params.mine));
  const theirs = Math.round(Number(params.theirs));
  if (!(mine >= 0 && mine <= 1000) || !(theirs >= 0 && theirs <= 1000)) return { recorded: false, reason: "scores out of range" };

  const projectId = context.projectId;
  const playerId = context.playerId;
  const data = new DataApi({ accessToken: context.serviceToken });
  const stats = await readStats(data, projectId, playerId);
  const now = Date.now();
  if (now - stats.lastMatch < 60000) return { recorded: false, reason: "a match was recorded less than a minute ago", stats };

  stats.matches += 1;
  if (mine > theirs) stats.wins += 1;
  else if (mine < theirs) stats.losses += 1;
  else stats.ties += 1;
  stats.points += mine;
  stats.lastMatch = now;
  await data.setProtectedItem(projectId, playerId, { key: "stats", value: stats });
  const match = String(params.match || "");
  if (/^[A-Za-z0-9]{8,40}$/.test(match) && /^[A-Za-z0-9]{1,64}$/.test(playerId)) {
    try {
      await data.setPrivateCustomItem(projectId, "matches", {
        key: "m" + match + "_" + playerId,
        value: { match, player: playerId, at: now, red: params.red === "1", mine, theirs },
      });
    } catch (e) { logger.warning("Match record: " + e.message); }
  }
  // V2 (Phase C): Gears: 25 for playing, 25 more for a win (10 for a tie)
  let gears = null;
  try { gears = await earnGears(data, projectId, playerId, 25 + (mine > theirs ? 25 : mine === theirs ? 10 : 0), "match"); }
  catch (e) { logger.warning("Gears: " + e.message); }
  logger.info("Match recorded", { "player": playerId, "mine": mine, "theirs": theirs });
  return { recorded: true, stats, gears };
};

// V2 (Phase C): Gears for playing, into the player's protected "locker" (Locker.js spends them). Per day (UTC): at most
// EARN_CAP from matches and skills runs (stops farming in private rooms), the first match of the day gives FIRST_BONUS.
const EARN_CAP = 500, FIRST_BONUS = 50;
async function earnGears(data, projectId, playerId, amount, kind) {
  const blank = { gears: 0, owned: [], day: "", earnedToday: 0, skillsToday: 0, firstMatchDay: "", opened: 0 };
  let locker = blank;
  try {
    const got = await data.getProtectedItems(projectId, playerId, ["locker"]);
    const found = got.data.results.find((r) => r.key === "locker");
    locker = Object.assign(blank, found ? found.value : {});
  } catch (e) { locker = blank; }
  if (!Array.isArray(locker.owned)) locker.owned = [];
  const today = new Date().toISOString().slice(0, 10);
  if (locker.day !== today) { locker.day = today; locker.earnedToday = 0; locker.skillsToday = 0; }
  let give = amount;
  if (kind === "match" && locker.firstMatchDay !== today) { locker.firstMatchDay = today; give += FIRST_BONUS; }
  if (kind === "skills") { locker.skillsToday += 1; if (locker.skillsToday > 10) give = 0; }
  give = Math.max(0, Math.min(give, EARN_CAP - locker.earnedToday));
  locker.earnedToday += give;
  locker.gears = Math.max(0, Math.round(Number(locker.gears) || 0)) + give;
  await data.setProtectedItem(projectId, playerId, { key: "locker", value: locker });
  return { earned: give, gears: locker.gears };
}

async function readStats(data, projectId, playerId) {
  const blank = { matches: 0, wins: 0, losses: 0, ties: 0, points: 0, skillsRuns: 0, skillsBest: 0, lastMatch: 0 };
  try {
    const response = await data.getProtectedItems(projectId, playerId, ["stats"]);
    const found = response.data.results.find((r) => r.key === "stats");
    return Object.assign(blank, found ? found.value : {});
  } catch (e) {
    return blank;
  }
}

module.exports.params = {
  mine: { type: "NUMERIC", required: true },
  theirs: { type: "NUMERIC", required: true },
  match: { type: "STRING", required: false },
  red: { type: "STRING", required: false },
};
