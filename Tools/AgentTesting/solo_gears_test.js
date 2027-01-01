// Runs SubmitSkillsRun.js, Locker.js and RecordMatch.js against a fake Cloud Save (no Unity, no network, no
// real players), for the Gears someone earns alone (build 219, issue #62):
//   node Tools/AgentTesting/solo_gears_test.js
// Checks: each daily goal pays once a day, 10 runs a day pay, runs sent faster than they can be played don't, the 500 a
// day cap with matches, a write clash (409 / 412) is tried again without paying twice, a locker or stats that can't be
// read are never written over, guests get none, a refused run gets none, and what Locker.js shows is what was paid.
const Module = require("module");
const path = require("path");
const assert = require("assert");

const CLOUD = path.join(__dirname, "../../Assets/Protobot/Cloud/");
const RealDate = Date;
let now = RealDate.UTC(2027, 0, 10, 12, 0, 0);
global.Date = class extends RealDate {
  constructor(...a) { if (a.length) super(...a); else super(now); }
  static now() { return now; }
};

let store, version, account, onRead, onWrite, writes;
function reset() { store = {}; version = 1; account = true; onRead = () => {}; onWrite = () => {}; writes = []; }
const fail = (status) => Object.assign(new Error("status " + status), { response: { status } });
class DataApi {
  async getProtectedItems(project, player, keys) {
    onRead(keys);
    return { data: { results: keys.filter((k) => store[k]).map((k) => ({ key: k, value: JSON.parse(JSON.stringify(store[k].value)), writeLock: store[k].lock })) } };
  }
  async setProtectedItem(project, player, item) {
    onWrite(item);
    if (item.writeLock && store[item.key] && store[item.key].lock !== item.writeLock) throw fail(409);
    store[item.key] = { value: JSON.parse(JSON.stringify(item.value)), lock: "v" + version++ };
    writes.push(item.key);
  }
  async getPrivateCustomItems() { return { data: { results: [] } }; }
  async setPrivateCustomItem() {}
  async getCustomItems() { return { data: { results: [] } }; }
}
const realLoad = Module._load;
Module._load = function (request) {
  if (request === "axios-1.6") return { get: async () => ({ data: account ? { usernamepassword: { username: "x" } } : {} }) };
  if (request === "@unity-services/cloud-save-1.4") return { DataApi };
  if (request === "@unity-services/leaderboards-1.1") return { LeaderboardsApi: class { async addLeaderboardPlayerScore() { return { data: { rank: 4 } }; } } };
  return realLoad.apply(this, arguments);
};
const submit = require(CLOUD + "SubmitSkillsRun.js"), locker = require(CLOUD + "Locker.js"), match = require(CLOUD + "RecordMatch.js");
const context = { projectId: "p", playerId: "tester", serviceToken: "s", accessToken: "a" };
const logger = { info() {}, warning() {}, error() {} };

const run = (score, kind = "driving", more = {}) => submit({ params: { run: Object.assign({
  score, items: Array.from({ length: score / 5 }, () => ({ kind: "Red pin halves", points: 5 })), footprint: [15, 15, 15], seconds: 60, kind }, more) }, context, logger });
const get = () => locker({ params: { action: "get" }, context, logger });
const play = (mine, theirs, others) => match({ params: { mine, theirs, red: "1", others }, context, logger });
const later = (seconds = 90) => { now += seconds * 1000; };
const done = (solo) => solo.goals.filter((g) => g.done).map((g) => g.id).join();

const tests = {
  async "a new player's day: each goal once, 10 paid runs"() {
    let g = (await run(0)).gears;
    assert.deepStrictEqual([g.earned, g.goals], [15, []], "no points: the run only");
    later(); g = (await run(10)).gears;
    assert.deepStrictEqual([g.earned, g.goals], [115, ["score", "best"]]);
    later(); g = (await run(20)).gears;
    assert.deepStrictEqual([g.earned, g.goals], [15, []], "a goal pays once a day");
    later(); g = (await run(10, "programming")).gears;
    assert.deepStrictEqual([g.earned, g.goals], [65, ["program"]]);
    for (let i = 0; i < 6; i++) { later(); assert.strictEqual((await run(5)).gears.earned, 15); }
    later(); g = (await run(100)).gears;
    assert.strictEqual(g.earned, 0, "the 11th run");
    assert.strictEqual(g.gears, 300, "10 x 15 + 3 x 50 is the most a day alone");
    const seen = await get();
    assert.strictEqual(seen.gears, 300);
    assert.deepStrictEqual([seen.solo.runs, seen.solo.earned, done(seen.solo)], [10, 300, "score,program,best"]);
    for (const k of Object.keys(g.solo)) assert.deepStrictEqual(g.solo[k], seen.solo[k], k + ": both scripts say the same");
  },
  async "a first run has no best to beat; each kind has its own"() {
    assert.deepStrictEqual((await run(50)).gears.goals, ["score"]);
    later(); assert.deepStrictEqual((await run(30, "programming")).gears.goals, ["program"], "a first programming run");
    later(); assert.deepStrictEqual((await run(50)).gears.goals, [], "the same score isn't beating it");
    later(); assert.deepStrictEqual((await run(35, "programming")).gears.goals, ["best"]);
  },
  async "the next day starts over"() {
    await run(10); later(); await run(20);
    later(24 * 3600);
    assert.deepStrictEqual([(await get()).solo.runs, done((await get()).solo), (await get()).solo.earned], [0, "", 0]);
    assert.deepStrictEqual((await run(25)).gears.goals, ["score", "best"]);
  },
  async "runs sent faster than they can be played don't pay"() {
    await run(10);
    for (let i = 0; i < 20; i++) { later(2); const g = (await run(10 + 5 * i)).gears; assert.deepStrictEqual([g.earned, g.goals.length, g.soon], [0, 0, true]); }
    assert.strictEqual(store.locker.value.gears, 65);
    assert.strictEqual(store.locker.value.skillsToday, 1);
  },
  async "the same run sent several times at once pays once"() {
    store.locker = { value: { gears: 7, owned: ["hat.crown"] }, lock: "v0" };
    const all = await Promise.all([run(10), run(10), run(10), run(10)]);
    assert.strictEqual(all.reduce((s, r) => s + r.gears.earned, 0), 65);
    assert.strictEqual(store.locker.value.gears, 72);
    assert.deepStrictEqual(store.locker.value.owned, ["hat.crown"]);
  },
  async "500 a day with matches; a match keeps the goals"() {
    store.locker = { value: { gears: 1000, owned: [], day: "2027-01-10", earnedToday: 470, skillsToday: 0 }, lock: "v0" };
    const g = (await run(10)).gears;
    assert.deepStrictEqual([g.earned, g.gears], [30, 1030]);
    later(); assert.strictEqual((await run(20)).gears.earned, 0);
    later(); assert.strictEqual((await play(10, 5, "other")).gears.earned, 0);
    assert.strictEqual(done((await get()).solo), "score,best");
    assert.strictEqual((await get()).solo.earned, 500);
    later(24 * 3600); await play(10, 5, "other");
    assert.deepStrictEqual([(await get()).solo.runs, done((await get()).solo)], [0, ""], "a match first on a new day");
    later(); assert.deepStrictEqual((await run(30)).gears.goals, ["score", "best"]);
  },
  async "a write clash (409, 412) is tried again and nothing is lost"() {
    for (const status of [409, 412]) {
      reset();
      store.locker = { value: { gears: 100, owned: ["a"], trackers: [{ id: "t" }] }, lock: "v0" };
      let clashes = 2;
      onWrite = (item) => {
        if (item.key !== "locker" || clashes-- <= 0) return;
        store.locker = { value: Object.assign({}, store.locker.value, { gears: store.locker.value.gears + 10 }), lock: "other" + clashes };   // playtime paid meanwhile
        throw fail(status);
      };
      assert.strictEqual((await run(10)).gears.earned, 65);
      assert.strictEqual(store.locker.value.gears, 100 + 20 + 65);
      assert.deepStrictEqual(store.locker.value.trackers, [{ id: "t" }]);
      later(200);
    }
  },
  async "always busy: gives up without writing"() {
    store.locker = { value: { gears: 100, owned: [] }, lock: "v0" };
    onWrite = (item) => { if (item.key === "locker") throw fail(409); };
    const r = await run(10);
    assert.deepStrictEqual([r.accepted, r.gears, store.locker.value.gears], [true, null, 100]);
  },
  async "a locker that can't be read is never written"() {
    store.locker = { value: { gears: 900, owned: ["a", "b"] }, lock: "v0" };
    onRead = (keys) => { if (keys.includes("locker")) throw fail(500); };
    const r = await run(10);
    assert.deepStrictEqual([r.accepted, r.gears], [true, null]);
    const seen = await get();
    assert.strictEqual(seen.solo, undefined, "nothing made up for the page");
    assert.deepStrictEqual(store.locker.value, { gears: 900, owned: ["a", "b"] });
    assert.ok(!writes.includes("locker"));
  },
  async "stats that can't be read are never written, and beat nothing"() {
    store.stats = { value: { skillsRuns: 9, skillsBest: 80, wins: 3 }, lock: "v0" };
    onRead = (keys) => { if (keys.includes("stats")) throw fail(500); };
    const r = await run(100);
    assert.deepStrictEqual(r.gears.goals, ["score"]);
    assert.strictEqual(r.accepted, true);
    assert.deepStrictEqual(store.stats.value, { skillsRuns: 9, skillsBest: 80, wins: 3 });
  },
  async "guests and refused runs get nothing"() {
    account = false;
    assert.deepStrictEqual((await run(10)).gears, { earned: 0, guest: true });
    account = true;
    assert.strictEqual((await run(10, "driving", { score: 500 })).accepted, false);
    assert.strictEqual((await run(10, "driving", { seconds: 5 })).accepted, false);
    assert.strictEqual((await run(10, "driving", { footprint: [30, 15, 15] })).accepted, false);
    assert.strictEqual(store.locker, undefined);
  },
  async "time played shows, today's only; opening a case keeps the day's goals"() {
    store.playtime = { value: { day: "2027-01-10", seconds: 1300, paid: 40 }, lock: "v0" };
    store.locker = { value: { gears: 500, owned: [] }, lock: "v0" };
    await run(10);
    assert.strictEqual((await get()).solo.played, 40);
    const opened = await locker({ params: { action: "open", box: "bronze" }, context, logger });
    assert.ok(opened.item);
    assert.strictEqual(done((await get()).solo), "score");
    assert.strictEqual(store.locker.value.played, undefined, "not kept in the locker");
    later(24 * 3600);
    assert.strictEqual((await get()).solo.played, 0);
  },
  // ---- the daily quests with others (build 220)
  async "quests: each pays once, the first match's bonus isn't paid twice, both scripts say the same"() {
    let g = (await play(5, 10, "a")).gears;
    assert.deepStrictEqual([g.earned, g.quests], [75, ["match"]], "a loss: 25 + 50");
    later(); g = (await play(5, 10, "a")).gears;
    assert.deepStrictEqual([g.earned, g.quests], [25, []]);
    later(); g = (await play(5, 10, "b")).gears;
    assert.deepStrictEqual([g.earned, g.quests], [100, ["three"]]);
    later(); g = (await play(10, 5, "c")).gears;
    assert.deepStrictEqual([g.earned, g.quests, g.gears], [50, [], 250]);
    assert.ok(g.together.quests.every((q) => q.done && q.have === q.need));
    assert.deepStrictEqual((await get()).together, g.together);
  },
  async "quests: progress shows; repeats and bots don't count; the next day starts over"() {
    await play(1, 0, "a"); later(); await play(1, 0, "a");
    const have = async () => (await get()).together.quests.map((q) => q.have + "/" + q.need).join();
    assert.strictEqual(await have(), "1/1,2/3");
    later(); await match({ params: { mine: 5, theirs: 0, bots: "1" }, context, logger });
    assert.strictEqual(await have(), "1/1,2/3", "a bot match");
    later(); assert.deepStrictEqual((await play(1, 0, "a")).gears.quests, ["three"]);
    later(); const g = (await play(1, 0, "a")).gears;
    assert.deepStrictEqual([g.earned, g.repeat, g.quests], [0, true, []]);
    later(24 * 3600); assert.strictEqual(await have(), "0/1,0/3");
    assert.deepStrictEqual((await play(0, 1, "a")).gears.quests, ["match"]);
  },
  async "quests: a first match played before they came isn't paid again"() {
    store.locker = { value: { gears: 75, owned: [], day: "2027-01-10", earnedToday: 75, firstMatchDay: "2027-01-10", met: { day: "2027-01-10", groups: { a: 1 } } }, lock: "v0" };
    assert.strictEqual((await get()).together.quests[0].done, true);
    const g = (await play(5, 10, "b")).gears;
    assert.deepStrictEqual([g.earned, g.quests], [25, []], "no first match again");
  },
  async "quests: a match with nobody else in it finishes none"() {
    const g = (await play(5, 10, "")).gears;
    assert.deepStrictEqual([g.earned, g.quests, store.locker.value.quests], [25, [], undefined]);
  },
  async "quests: the cap, a clash and guests"() {
    store.locker = { value: { gears: 9, owned: ["x"], day: "2027-01-10", earnedToday: 460 }, lock: "v0" };
    let clashes = 2;
    onWrite = (item) => { if (item.key === "locker" && clashes-- > 0) throw fail(409); };
    assert.deepStrictEqual([(await play(10, 5, "a")).gears.earned, store.locker.value.gears, store.locker.value.quests.matches], [40, 49, 1]);
    assert.deepStrictEqual(store.locker.value.owned, ["x"]);
    later(); account = false;
    assert.deepStrictEqual((await play(10, 5, "b")).gears, { earned: 0, guest: true });
  },
};

(async () => {
  let bad = 0;
  for (const name of Object.keys(tests)) {
    reset();
    now = RealDate.UTC(2027, 0, 10, 12, 0, 0);
    try { await tests[name](); console.log("ok    " + name); }
    catch (e) { bad++; console.log("FAIL  " + name + "\n      " + String(e.stack).split("\n").slice(0, 12).join("\n      ")); }
  }
  console.log(bad ? bad + " failed" : "all " + Object.keys(tests).length + " passed");
  process.exit(bad ? 1 : 0);
})();
