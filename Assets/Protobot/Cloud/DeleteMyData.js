// V2: a player's "Delete my online data" (GDPR / CCPA erasure). Deletes everything Cloud Save keeps for the player:
// stats and report counts (protected), replays (public), any other items, and their files (reports not sent). Their
// leaderboard scores can't be deleted from a script (the Leaderboards API here has no delete), so the player goes on
// a public "hidden" list the app leaves out of the leaderboard at once, and on the moderators' private list of
// deletions to finish: Tools > Protobot > Skills Leaderboard Moderation > Finish deletions removes the scores (admin
// API) and takes them off both lists. The app then deletes the player itself (Authentication).
const { DataApi, FilesApi } = require("@unity-services/cloud-save-1.4");

// V2 (build 135): the "after" token of a page's next link (Cloud Code's JavaScript has no URL class: `new URL` threw
// as soon as a list ran past one page of 20).
function AfterOf(next) {
  if (!next) return undefined;
  const m = /[?&]after=([^&#]+)/.exec(String(next));
  return m ? decodeURIComponent(m[1]) : undefined;
}

module.exports = async ({ context, logger }) => {
  const projectId = context.projectId;
  const playerId = context.playerId;
  const data = new DataApi({ accessToken: context.serviceToken });
  const files = new FilesApi({ accessToken: context.serviceToken });
  const failed = [];
  const attempt = async (what, fn) => {
    try { await fn(); } catch (e) {
      if (!(e.response && e.response.status === 404)) failed.push(what + ": " + (e.response ? e.response.status : e.message));
    }
  };

  await attempt("protected", () => data.deleteProtectedItems(projectId, playerId));
  // V2 (build 75): their usage time and last-seen (private custom data "usage" / "presence", key = player id); if the
  // delete call isn't there, the entries are emptied instead.
  for (const id of ["usage", "presence"])
    await attempt(id, async () => {
      try { await data.deletePrivateCustomItem(playerId, projectId, id); }
      catch (e) {
        if (e.response && e.response.status === 404) return;
        await data.setPrivateCustomItem(projectId, id, { key: playerId, value: { deleted: true } });
      }
    });
  // V2 (build 107): their match records (private custom "matches", keys ending in "_<player id>").
  await attempt("matches", async () => {
    let after;
    const mine = [];
    for (let page = 0; page < 200; page++) {
      const got = await data.getPrivateCustomItems(projectId, "matches", undefined, after);
      for (const r of got.data.results) if (r.key.endsWith("_" + playerId)) mine.push(r.key);
      const next = got.data.links && got.data.links.next;
      after = AfterOf(next);
      if (!after) break;
    }
    for (const key of mine) await data.deletePrivateCustomItem(key, projectId, "matches");
  });
  // V2 (build 183): friends (Friends.js): their record, their place on the waiting list and their username in the
  // index. Their friends' lists drop them by themselves (a player with no record isn't shown).
  await attempt("friends", async () => {
    let userKey = "";
    try {
      const got = await data.getPrivateCustomItems(projectId, "friends", [playerId]);
      const found = (got.data.results || []).find((r) => r.key === playerId);
      userKey = found && found.value && typeof found.value.userKey === "string" ? found.value.userKey : "";
    } catch (e) { /* none */ }
    for (const [id, key] of [["friends", playerId], ["waiting", playerId], ["usernames", userKey]]) {
      if (!key) continue;
      try { await data.deletePrivateCustomItem(key, projectId, id); }
      catch (e) { if (!(e.response && e.response.status === 404)) throw e; }
    }
  });
  await attempt("public", () => data.deletePublicItems(projectId, playerId));
  await attempt("default", () => data.deleteItems(projectId, playerId));
  await attempt("files", async () => {
    let after;
    for (let page = 0; page < 20; page++) {
      const list = await files.listPlayerFiles(projectId, playerId, after);
      const results = (list.data && list.data.results) || [];
      for (const f of results) await files.deleteFile(projectId, playerId, f.key);
      after = list.data && list.data.links && list.data.links.next ? results.length && results[results.length - 1].key : undefined;
      if (!after) break;
    }
  });

  // The leaderboard: hidden now, deleted by the moderators' tool.
  const add = async (read, write, customId, key) => {
    let list = [];
    try {
      const got = await read(projectId, customId, [key]);
      const found = got.data.results.find((r) => r.key === key);
      if (found && Array.isArray(found.value)) list = found.value;
    } catch (e) { list = []; }
    if (!list.includes(playerId)) list.push(playerId);
    await write(projectId, customId, { key, value: list });
  };
  await attempt("hidden", () => add(data.getCustomItems.bind(data), data.setCustomItem.bind(data), "leaderboard", "hidden"));
  await attempt("queue", () => add(data.getPrivateCustomItems.bind(data), data.setPrivateCustomItem.bind(data), "moderation", "deletions"));

  if (failed.length) logger.warning("DeleteMyData: " + failed.join("; "), { player: playerId });
  return { deleted: failed.length === 0, failed };
};
