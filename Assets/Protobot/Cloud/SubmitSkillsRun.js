// V2: a Robot Skills run sent by the app. It only counts after these checks (players can't post scores themselves):
// the robot fit the 18" size limit at the start, the run took a skills run's time, every scored item is worth what
// Override's rules give it and they add up to the score, and there aren't more of them than the field holds.
// Then the score goes on the "skills-override" leaderboard (best kept) and into the player's stats (protected data:
// only Cloud Code writes it). A Programming Skills run (run.kind "programming": driven only by the robot's program) goes
// on "programming-skills-override" instead, with its own stats.
const axios = require("axios-1.6");
const { DataApi } = require("@unity-services/cloud-save-1.4");
const { LeaderboardsApi } = require("@unity-services/leaderboards-1.1");

const LEADERBOARD = "skills-override";
const PROGRAMMING_LEADERBOARD = "programming-skills-override";
const VALUES = { "Red pin halves": 5, "Blue pin halves": 5, "Yellow pin halves": 10, "Robots in the Midfield": 8, "Robot in the Midfield": 8 };
const MOST = { "Red pin halves": 60, "Blue pin halves": 60, "Yellow pin halves": 30, "Robots in the Midfield": 1, "Robot in the Midfield": 1 };

module.exports = async ({ params, context, logger }) => {
  let run = params.run || {};
  if (typeof run === "string") {
    try { run = JSON.parse(run); } catch (e) { run = {}; }
  }
  const reject = (reason) => {
    logger.warning("Skills run refused: " + reason, { "player": context.playerId });
    return { accepted: false, reason };
  };

  const size = Array.isArray(run.footprint) ? run.footprint.map(Number) : [];
  if (size.length !== 3 || size.some((v) => !(v > 0))) return reject("no robot size was sent");
  if (size.some((v) => v > 18.05)) return reject("the robot was bigger than 18\" at the start");

  const seconds = Number(run.seconds);
  if (!(seconds >= 55 && seconds <= 75)) return reject("a skills run lasts 60 seconds");

  const counts = {};
  let total = 0;
  for (const item of Array.isArray(run.items) ? run.items : []) {
    const value = VALUES[item.kind];
    if (value === undefined || Number(item.points) !== value) return reject("an item's points don't match the rules");
    counts[item.kind] = (counts[item.kind] || 0) + 1;
    if (counts[item.kind] > MOST[item.kind]) return reject("more scored items than the field holds");
    total += value;
  }
  const score = Math.round(Number(run.score));
  if (score !== total) return reject("the items don't add up to the score");

  const programming = run.kind === "programming";
  const projectId = context.projectId;
  const playerId = context.playerId;
  const leaderboards = new LeaderboardsApi({ accessToken: context.serviceToken });
  const posted = await leaderboards.addLeaderboardPlayerScore(projectId, programming ? PROGRAMMING_LEADERBOARD : LEADERBOARD, playerId, {
    score,
    metadata: { build: String(run.build || ""), robot: String(run.robot || "").slice(0, 40) },
  });

  const data = new DataApi({ accessToken: context.serviceToken });
  const stats = await readStats(data, projectId, playerId);
  if (programming) {
    stats.programmingRuns += 1;
    stats.programmingBest = Math.max(stats.programmingBest, score);
  } else {
    stats.skillsRuns += 1;
    stats.skillsBest = Math.max(stats.skillsBest, score);
  }
  await data.setProtectedItem(projectId, playerId, { key: "stats", value: stats });

  // V2 (Phase C): 15 Gears a run (the first 10 a day)
  let gears = null;
  if (!(await IsAccount(context))) gears = { earned: 0, guest: true };   // V2 (build 170)
  else try { gears = await earnGears(data, projectId, playerId, 15, "skills"); }
  catch (e) { logger.warning("Gears: " + e.message); }
  const entry = posted && posted.data ? posted.data : {};
  return { accepted: true, best: programming ? stats.programmingBest : stats.skillsBest, rank: entry.rank, stats, gears };
};

// V2 (Phase C): Gears for playing, into the player's protected "locker" (Locker.js spends them). Per day (UTC): at most
// EARN_CAP from matches and skills runs (stops farming in private rooms), the first match of the day gives FIRST_BONUS.
const EARN_CAP = 500, FIRST_BONUS = 50;
// V2 (build 156): written with the locker's write lock (a case opened or playtime paid at the same moment isn't undone;
// tried again on a clash), and a locker that can't be read is never overwritten (it wiped the player's Gears and items).
async function earnGears(data, projectId, playerId, amount, kind) {
  for (let attempt = 0; attempt < 4; attempt++) {
    try { return await earnGearsOnce(data, projectId, playerId, amount, kind); }
    catch (e) { if (!(e && e.response && (e.response.status === 409 || e.response.status === 412))) throw e; }
  }
  throw new Error("the locker was busy");
}
async function earnGearsOnce(data, projectId, playerId, amount, kind) {
  const blank = { gears: 0, owned: [], day: "", earnedToday: 0, skillsToday: 0, firstMatchDay: "", opened: 0 };
  const got = await data.getProtectedItems(projectId, playerId, ["locker"]);
  const found = got.data.results.find((r) => r.key === "locker");
  const lock = found ? found.writeLock : undefined;
  const locker = Object.assign(blank, found ? found.value : {});
  if (!Array.isArray(locker.owned)) locker.owned = [];
  const today = new Date().toISOString().slice(0, 10);
  if (locker.day !== today) { locker.day = today; locker.earnedToday = 0; locker.skillsToday = 0; }
  let give = amount;
  if (kind === "match" && locker.firstMatchDay !== today) { locker.firstMatchDay = today; give += FIRST_BONUS; }
  if (kind === "skills") { locker.skillsToday += 1; if (locker.skillsToday > 10) give = 0; }
  give = Math.max(0, Math.min(give, EARN_CAP - locker.earnedToday));
  locker.earnedToday += give;
  locker.gears = Math.max(0, Math.round(Number(locker.gears) || 0)) + give;
  await data.setProtectedItem(projectId, playerId, lock ? { key: "locker", value: locker, writeLock: lock } : { key: "locker", value: locker });
  return { earned: give, gears: locker.gears };
}

async function readStats(data, projectId, playerId) {
  const blank = { matches: 0, wins: 0, losses: 0, ties: 0, points: 0, skillsRuns: 0, skillsBest: 0, programmingRuns: 0, programmingBest: 0, lastMatch: 0 };
  try {
    const response = await data.getProtectedItems(projectId, playerId, ["stats"]);
    const found = response.data.results.find((r) => r.key === "stats");
    return Object.assign(blank, found ? found.value : {});
  } catch (e) {
    return blank;
  }
}

module.exports.params = { run: { type: "JSON", required: true } };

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
