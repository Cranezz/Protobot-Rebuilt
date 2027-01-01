// V2: an online match's result for the player who played it (each player records their own): matches, wins, losses,
// ties and points in their stats (protected data: only Cloud Code writes it). At most one match a minute counts.
// V2 (build 107): with the match's id (from the host's plan) and the player's alliance ("red" = "1"), the result is also
// kept as private custom data "matches" ("m<match>_<player>": { match, player, at, red, mine, theirs }) for the
// ratings DiscordStats.js works out (each player writes their own item: no two write the same one).
// V2 (Phase C): and Gears (earnGears).
// V2 (build 156): bots = "1": a match against the app's bots (to come): only Gears, BOT_SHARE of an online match's, at
// most one a minute; no stats, no rating, no rank. ranked = "1" (hidden: RANKED_OPEN is false, so nothing is ranked
// yet): the player's rank (protected "rank") moves by the result, their hidden rating against the other players' and
// their share of the alliance's points (see the ranked section below).
const axios = require("axios-1.6");
const { DataApi } = require("@unity-services/cloud-save-1.4");

module.exports = async ({ params, context, logger }) => {
  const mine = Math.round(Number(params.mine));
  const theirs = Math.round(Number(params.theirs));
  if (!(mine >= 0 && mine <= 1000) || !(theirs >= 0 && theirs <= 1000)) return { recorded: false, reason: "scores out of range" };

  const projectId = context.projectId;
  const playerId = context.playerId;
  const data = new DataApi({ accessToken: context.serviceToken });
  // V2 (build 156): against bots: Gears only
  const account = await IsAccount(context);   // V2 (build 170): guests earn no Gears
  if (params.bots === "1" || params.bots === true) {
    let gears = account ? null : { earned: 0, guest: true };
    if (account) try { gears = await earnGears(data, projectId, playerId, Math.round((25 + (mine > theirs ? 25 : mine === theirs ? 10 : 0)) * BOT_SHARE), "bots", ""); }
    catch (e) { logger.warning("Gears: " + e.message); }
    return { recorded: false, bots: true, gears };
  }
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
  // V2 (build 155): "others" = the other players' ids: the same players pay Gears REPEAT_CAP times a day at most
  let gears = null;
  const others = String(params.others || "").split(",").map((x) => x.trim()).filter((x) => /^[A-Za-z0-9]{1,64}$/.test(x) && x !== playerId).sort();
  if (!account) gears = { earned: 0, guest: true };
  else try { gears = await earnGears(data, projectId, playerId, 25 + (mine > theirs ? 25 : mine === theirs ? 10 : 0), "match", others.join(",")); }
  catch (e) { logger.warning("Gears: " + e.message); }
  // V2 (build 156): ranked (hidden until RANKED_OPEN)
  let rank = null;
  if (RANKED_OPEN && (params.ranked === "1" || params.ranked === true)) {
    try { rank = await RankMatch(data, projectId, playerId, params, mine, theirs, now); }
    catch (e) { logger.warning("Rank: " + e.message); }
  }
  logger.info("Match recorded", { "player": playerId, "mine": mine, "theirs": theirs });
  return rank ? { recorded: true, stats, gears, rank } : { recorded: true, stats, gears };
};

// ------------------------------------------------------------------ ranked (V2, build 156; hidden: RANKED_OPEN false)
// Like the ranked modes of team shooters: a hidden rating (mmr, Elo against the other alliance's average, K 32, 64 while
// placing) and a shown rank: 8 tiers x 3 divisions (Ranks.cs lists the names) then Champion, each division 100 Rank
// Points (rp). Points: 0 = Iron 1 at 0 RP; a division is 100; Champion from 2400. A win gives about 20 RP, a loss takes
// about 20, both pulled toward where the rating says the player belongs (up to +-10) and scaled by their share of
// their alliance's points (share x alliance size: 1 = their fair part; a win gives more and a loss costs less the more
// they scored: 0.8-1.2x). 5 placement matches, then the rank is set from the rating (at most Diamond 1). Losing at
// 0 RP drops a division (no lower than Iron 1), the first loss after a promotion only takes the RP to 0 (protection).
const RANKED_OPEN = false;
const RANK_DIVISIONS = 8 * 3, DIVISION_RP = 100, PLACEMENTS = 5, PLACEMENT_CAP = 15 * DIVISION_RP;   // Diamond 1
const START_MMR = 1000;
function TargetPoints(mmr) { return Math.max(0, (mmr - 600) * 1.8); }
function NewRank() { return { mmr: START_MMR, points: 0, placed: false, matches: 0, wins: 0, peak: 0, shield: false, lastAt: 0 }; }
function RankStep(rank, result, myTeam, theirTeam, share, teamSize) {
  // result 1 win, 0.5 tie, 0 loss; myTeam / theirTeam: the alliances' ratings
  const avg = (list) => list.reduce((a, b) => a + b, 0) / Math.max(1, list.length);
  const expected = 1 / (1 + Math.pow(10, (avg(theirTeam) - avg(myTeam)) / 400));
  const k = rank.placed ? 32 : 64;
  rank.mmr = Math.round(rank.mmr + k * (result - expected));
  rank.matches += 1;
  if (result === 1) rank.wins += 1;
  const before = rank.points;
  if (!rank.placed) {
    if (rank.matches >= PLACEMENTS) {
      rank.placed = true;
      rank.points = Math.min(PLACEMENT_CAP, Math.round(TargetPoints(rank.mmr)));
    }
  } else {
    const pull = Math.max(-10, Math.min(10, (TargetPoints(rank.mmr) - rank.points) / 40));
    const part = Math.max(0.5, Math.min(1.5, (Number.isFinite(share) ? share : 1 / teamSize) * teamSize));
    let change = 0;
    if (result === 1) change = (20 + pull) * (0.8 + 0.2 * part);
    else if (result === 0) change = -(20 - pull) * (1.2 - 0.2 * part);
    else change = pull * 0.5;
    change = Math.round(Math.max(-35, Math.min(35, change)));
    if (result === 1 && change < 5) change = 5;
    if (result === 0 && change > -5) change = -5;
    const division = Math.floor(before / DIVISION_RP);
    let points = before + change;
    if (points < division * DIVISION_RP) {
      if (rank.shield || division === 0) points = division * DIVISION_RP;   // protection, or the floor
      rank.shield = false;
    }
    if (Math.floor(points / DIVISION_RP) > division) rank.shield = true;   // promoted: one loss without dropping
    if (division >= RANK_DIVISIONS) points = Math.max(points, RANK_DIVISIONS * DIVISION_RP - 50);   // Champion keeps its RP above 2350
    rank.points = Math.max(0, points);
  }
  rank.peak = Math.max(rank.peak || 0, rank.points);
  return rank.points - before;
}
async function ReadRanks(data, projectId, ids) {
  const out = {};
  for (const id of ids) {
    try {
      const got = await data.getProtectedItems(projectId, id, ["rank"]);
      const f = got.data.results.find((r) => r.key === "rank");
      out[id] = f && f.value ? f.value : NewRank();
    } catch (e) { out[id] = NewRank(); }
  }
  return out;
}
async function RankMatch(data, projectId, playerId, params, mine, theirs, now) {
  const ids = (s) => String(s || "").split(",").map((x) => x.trim()).filter((x) => /^[A-Za-z0-9]{1,64}$/.test(x) && x !== playerId).slice(0, 3);
  const allies = ids(params.allies), opponents = ids(params.opponents);
  if (opponents.length === 0) return null;
  const got = await data.getProtectedItems(projectId, playerId, ["rank"]);
  const found = got.data.results.find((r) => r.key === "rank");
  const rank = Object.assign(NewRank(), found ? found.value : {});
  const others = await ReadRanks(data, projectId, allies.concat(opponents));
  const myTeam = [rank.mmr].concat(allies.map((id) => others[id].mmr));
  const theirTeam = opponents.map((id) => others[id].mmr);
  const result = mine > theirs ? 1 : mine < theirs ? 0 : 0.5;
  const change = RankStep(rank, result, myTeam, theirTeam, Number(params.share), myTeam.length);
  rank.lastAt = now;
  await data.setProtectedItem(projectId, playerId, found && found.writeLock ? { key: "rank", value: rank, writeLock: found.writeLock } : { key: "rank", value: rank });
  return { points: rank.points, change, placed: rank.placed, matches: rank.matches };
}
module.exports.RankStep = RankStep;   // (tests)
module.exports.NewRank = NewRank;

// V2 (Phase C): Gears for playing, into the player's protected "locker" (Locker.js spends them). Per day (UTC): at most
// EARN_CAP from matches and skills runs (stops farming in private rooms), and the daily quests (QUESTS).
// V2 (build 155): matches against exactly the same players pay REPEAT_CAP times a day (locker.met: that day's counts by
// the sorted ids of the others); later ones still count in the stats.
const EARN_CAP = 500, REPEAT_CAP = 3;
// V2 (build 220): daily quests for playing with others, each paid once a day inside EARN_CAP: "match" is the first match
// of the day (the bonus there always was, now shown), "three" counts matches that paid (not repeats past REPEAT_CAP, not
// bots). Only matches with someone else in them count; the same friends are fine. No third quest (other groups, a win) on
// purpose: with few people online it would fail through no fault of the player. locker.quests: that day's { matches, done }.
// The app makes the results, so quests are limited, not trusted. QUESTS and Quests() are the same in Locker.js.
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
const BOT_SHARE = 0.4;   // V2 (build 156): a bot match pays this part of an online match
// V2 (build 156): written with the locker's write lock (a case opened or playtime paid at the same moment isn't undone;
// tried again on a clash), and a locker that can't be read is never overwritten (it wiped the player's Gears and items).
async function earnGears(data, projectId, playerId, amount, kind, group) {
  for (let attempt = 0; attempt < 4; attempt++) {
    try { return await earnGearsOnce(data, projectId, playerId, amount, kind, group); }
    catch (e) { if (!(e && e.response && (e.response.status === 409 || e.response.status === 412))) throw e; }
  }
  throw new Error("the locker was busy");
}
async function earnGearsOnce(data, projectId, playerId, amount, kind, group) {
  const blank = { gears: 0, owned: [], day: "", earnedToday: 0, skillsToday: 0, firstMatchDay: "", opened: 0 };
  const got = await data.getProtectedItems(projectId, playerId, ["locker"]);
  const found = got.data.results.find((r) => r.key === "locker");
  const lock = found ? found.writeLock : undefined;
  const locker = Object.assign(blank, found ? found.value : {});
  if (!Array.isArray(locker.owned)) locker.owned = [];
  const today = new Date().toISOString().slice(0, 10);
  if (locker.day !== today) { locker.day = today; locker.earnedToday = 0; locker.skillsToday = 0; }
  if (!locker.met || locker.met.day !== today) locker.met = { day: today, groups: {} };
  let repeat = false;
  if (kind === "match" && group) {
    const seen = locker.met.groups[group] || 0;
    if (seen >= REPEAT_CAP) repeat = true;
    else locker.met.groups[group] = seen + 1;
    const keys = Object.keys(locker.met.groups);
    if (keys.length > 60) delete locker.met.groups[keys[0]];
  }
  let give = repeat ? 0 : amount;
  if (kind === "bots") {   // V2 (build 156): one bot match a minute pays
    if (Date.now() - (Number(locker.lastBot) || 0) < 60000) give = 0;
    else locker.lastBot = Date.now();
  }
  const met = [];
  if (kind === "match" && !repeat && group) {
    const before = Quests(locker, today);   // (what's done; its counts may be one ahead)
    const was = (id) => before.find((q) => q.id === id).done;
    if (!locker.quests || locker.quests.day !== today || !Array.isArray(locker.quests.done)) locker.quests = { day: today, matches: 0, done: [] };
    locker.quests.matches += 1;
    const have = { match: 1, three: locker.quests.matches };
    for (const q of QUESTS) {
      if (was(q.id) || have[q.id] < q.need) continue;
      if (q.id === "match") locker.firstMatchDay = today;
      else locker.quests.done.push(q.id);
      met.push(q.id);
      give += q.gears;
    }
  }
  if (kind === "skills") { locker.skillsToday += 1; if (locker.skillsToday > 10) give = 0; }
  give = Math.max(0, Math.min(give, EARN_CAP - locker.earnedToday));
  locker.earnedToday += give;
  locker.gears = Math.max(0, Math.round(Number(locker.gears) || 0)) + give;
  await data.setProtectedItem(projectId, playerId, lock ? { key: "locker", value: locker, writeLock: lock } : { key: "locker", value: locker });
  const answer = { earned: give, gears: locker.gears, quests: met, together: { day: today, quests: Quests(locker, today) } };
  if (repeat) answer.repeat = true;
  return answer;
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
  others: { type: "STRING", required: false },
  bots: { type: "STRING", required: false },
  ranked: { type: "STRING", required: false },
  allies: { type: "STRING", required: false },
  opponents: { type: "STRING", required: false },
  share: { type: "NUMERIC", required: false },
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
