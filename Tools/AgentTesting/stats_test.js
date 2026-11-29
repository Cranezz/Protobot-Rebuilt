// Runs Assets/Protobot/Cloud/DiscordStats.js's numbers on made-up matches with Node (no Unity, no network):
//   node Tools/AgentTesting/stats_test.js
// Four players of known strength (A strongest .. D weakest) play random 2v2 matches whose score is the sum of the
// players' strengths plus noise; a guest and a player who switched the boards off play too. Checks: OPR comes back near
// each player's strength, the rating orders them A > B > C > D, guests and opted-out players aren't shown, ties count half.
const Module = require("module");
const realLoad = Module._load;
Module._load = function (request, parent, isMain) {
  if (request === "axios-1.6") return {};
  if (request === "@unity-services/cloud-save-1.4") return { DataApi: function () {} };
  return realLoad.apply(this, arguments);
};
const path = require("path");
const stats = require(path.join(__dirname, "../../Assets/Protobot/Cloud/DiscordStats.js"));

let seed = 7;
const rand = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
const strength = { A: 40, B: 30, C: 20, D: 10, G: 25, H: 25 };
const items = [];
const players = Object.keys(strength);
for (let i = 0; i < 200; i++) {
  const shuffled = players.slice().sort(() => rand() - 0.5).slice(0, 4);
  const red = shuffled.slice(0, 2), blue = shuffled.slice(2);
  const score = (team) => Math.max(0, Math.round(team.reduce((s, p) => s + strength[p], 0) + (rand() - 0.5) * 20));
  const rs = score(red), bs = score(blue);
  const id = "match" + String(i).padStart(4, "0");
  for (const p of red) items.push({ key: "m" + id + "_" + p, value: { match: id, player: p, at: i * 1000, red: true, mine: rs, theirs: bs } });
  for (const p of blue) items.push({ key: "m" + id + "_" + p, value: { match: id, player: p, at: i * 1000, red: false, mine: bs, theirs: rs } });
}
// a 1v1 tie, to check ties count half
items.push({ key: "mtie00001_A", value: { match: "tie00001", player: "A", at: 999999, red: true, mine: 30, theirs: 30 } });
items.push({ key: "mtie00001_D", value: { match: "tie00001", player: "D", at: 999999, red: false, mine: 30, theirs: 30 } });
const usage = [
  { key: "A", value: { name: "Alpha", account: true } },
  { key: "B", value: { name: "Bravo", account: true } },
  { key: "C", value: { name: "Charlie", account: true } },
  { key: "D", value: { name: "Delta", account: true } },
  { key: "G", value: { name: "Guest Gary", account: false } },
  { key: "H", value: { name: "Hidden Hank", account: true, board: false } },
];
const work = stats.Work(items, usage, new Set());
const by = Object.fromEntries(work.rows.map((r) => [r.player, r]));
let failed = 0;
const check = (ok, text) => { console.log((ok ? "ok   " : "FAIL ") + text); if (!ok) failed++; };
console.log("matches", work.matches.length);
for (const p of players) {
  const r = by[p];
  console.log(p, r.name.padEnd(12), "shown", String(r.shown).padEnd(5), "matches", r.matches, "W-L-T", r.wins + "-" + r.losses + "-" + r.ties,
    "rating", r.rating.toFixed(1), "OPR", r.opr.toFixed(1), "DPR", r.dpr.toFixed(1), "CCWM", r.ccwm.toFixed(1), "win", (r.winRate * 100).toFixed(0) + "%");
}
check(work.matches.length === 201, "201 matches read");
for (const p of ["A", "B", "C", "D"]) check(Math.abs(by[p].opr - strength[p]) < 4, p + "'s OPR near its strength " + strength[p]);
check(by.A.rating > by.B.rating && by.B.rating > by.C.rating && by.C.rating > by.D.rating, "rating orders A > B > C > D");
check(by.G.shown === false, "a guest isn't shown");
check(by.H.shown === false, "an opted-out player isn't shown");
const tiesOf = (p) => work.matches.filter((m) => m.redScore === m.blueScore && (m.red.includes(p) || m.blue.includes(p))).length;
check(by.A.ties === tiesOf("A") && by.D.ties === tiesOf("D") && work.matches.some((m) => m.id === "tie00001"), "ties counted (the 1v1 tie too)");
check(Math.abs(by.A.winRate - (by.A.wins + by.A.ties / 2) / by.A.matches) < 1e-9, "a tie counts half in the win rate");
console.log(failed ? failed + " FAILED" : "all ok");
process.exit(failed ? 1 : 0);
