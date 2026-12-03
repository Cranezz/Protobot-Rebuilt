// V2 (build 107, phase G of Docs/Team features plan.md): the Discord server's player stats. One message in #player-stats
// (posted by Tools/Discord/setup_server.py stats) shows three boards from online matches: Rating (a TrueSkill-style
// rating, mu - 3 sigma, from every 1v1 / 2v2 match in order), Win rate (5 matches or more; a tie counts half) and
// OPR (the points a player adds to their alliance, worked out from every match's alliance scores by least squares, with
// DPR and CCWM = OPR - DPR). Only accounts (not guests) are shown, and not players who switched it off in their Profile
// ("board" in their usage record, from Presence.js) or deleted their online data (public custom "leaderboard"/"hidden").
// Hours played aren't shown (the privacy policy keeps usage time to the developer).
// Matches come from RecordMatch.js: private custom data "matches", one item per player per match ("m<match>_<player>":
// { match, at, red, mine, theirs }); names and accounts from private custom "usage" (Presence.js). Names go through
// the same filter as in the app (NameFilter.cs: Tools/AgentTesting/lb_filter.py copies its lists in below).
// It runs with no player: a UGS Trigger on the hourly schedule ("discord-stats-hourly", the "discord-online" event).
// The bot token and the channel and message ids are private custom data "secrets" (discordBotToken,
// discordStatsChannel, discordStatsMessage), set by Tools/AgentTesting/cs/t_discord_stats.cs. Never logs the token.
// For tests, params.dry = "1" returns the boards (and the numbers) instead of posting them; it's refused for players.
const axios = require("axios-1.6");
const { DataApi } = require("@unity-services/cloud-save-1.4");

const TOP = 10;
const MIN_RATED = 3, MIN_WINRATE = 5, MIN_OPR = 3;

// ------------------------------------------------------------------ the name filter (NameFilter.cs, ROT13 lists)
const ANYWHERE_ROT = [/*ANYWHERE*/"shpx", "fuvg", "ovgpu", "phag", "avttre", "avttn", "snttbg", "zbgureshpx", "juber", "fyhg", "ergneq", "qvpxurnq", "nffubyr", "chffl", "onfgneq", "jnaxre", "gjng", "pbpxfhpx", "qvyqb", "anmv", "uvgyre", "zbyrfg", "crqbcuvy", "xxx", "puvax", "ornare", "jrgonpx", "genaal", "xlxr", "cbea", "uragnv", "pyvg", "frkl", "ahqr", "anxrq", "betnfz", "znfgheong", "rwnphyng", "cravf", "intvan", "intvan", "gvggl", "fcrez", "pbaqbz", "ohgguby", "erpghz", "fuvgr", "ovngpu", "shpxre", "sntt"];
const WORD_ROT = [/*WORDS*/"nff", "nffrf", "qvpx", "pbpx", "snt", "gvg", "gvgf", "pbba", "ubr", "ubrf", "wvmm", "phz", "frk", "encr", "encrq", "encvfg", "fcvp", "xvxr", "jnc", "cvff", "anqf", "obbo", "obbof", "nany"];
const FINE = [/*FINE*/"shiitake", "scunthorpe", "penistone", "cockburn", "dickinson", "hancock", "peacock", "shuttlecock"];
const rot13 = (s) => s.replace(/[a-z]/g, (c) => String.fromCharCode(97 + (c.charCodeAt(0) - 97 + 13) % 26));
const ANYWHERE = ANYWHERE_ROT.map(rot13);
const WORDS = new Set(WORD_ROT.map(rot13));
const LOOK = { "0": "o", "1": "i", "!": "i", "|": "i", "í": "i", "ì": "i", "3": "e", "é": "e", "è": "e", "ë": "e", "4": "a", "@": "a",
  "á": "a", "à": "a", "ä": "a", "5": "s", "$": "s", "7": "t", "+": "t", "8": "b", "9": "g", "ö": "o", "ó": "o", "ü": "u", "ú": "u" };

function letter(c) {
  c = c.toLowerCase();
  if (LOOK[c]) return LOOK[c];
  return c >= "a" && c <= "z" ? c : "";
}

const letters = (s) => [...s].map(letter).join("");

function squash(s) {
  let out = "";
  for (const raw of s) {
    const c = letter(raw);
    if (!c) continue;
    if (out.length && out[out.length - 1] === c) continue;
    out += c;
  }
  return out;
}

const doubled = (s) => { for (let i = 1; i < s.length; i++) if (s[i] === s[i - 1]) return true; return false; };

function isWord(part) {
  const l = letters(part);
  if (WORDS.has(l)) return true;
  for (const w of WORDS) if (!doubled(w) && squash(l) === w) return true;
  return false;
}

function allowed(name) {
  if (!name || !name.trim()) return true;
  for (const f of FINE) name = name.replace(new RegExp(f, "gi"), " ");
  const whole = squash(name);
  const raw = letters(name);
  for (const a of ANYWHERE) if (doubled(a) ? raw.includes(a) : whole.includes(a)) return false;
  const parts = [];
  let current = "";
  let previous = " ";
  for (const c of name) {
    const l = letter(c);
    const upper = c !== c.toLowerCase();
    const prevLower = previous !== previous.toUpperCase();
    if ((!l || (upper && prevLower)) && current.length) { parts.push(current); current = ""; }
    if (l) current += c;
    previous = c;
  }
  if (current.length) parts.push(current);
  for (const p of parts) if (isWord(p)) return false;
  if (parts.length > 1 && parts.every((p) => p.length === 1) && isWord(name)) return false;
  return true;
}

const shown = (name) => (allowed(name) ? name : "Player");

// ------------------------------------------------------------------ reading

// V2 (build 135): the "after" token of a page's next link (Cloud Code's JavaScript has no URL class: `new URL` threw
// as soon as a list ran past one page of 20).
function AfterOf(next) {
  if (!next) return undefined;
  const m = /[?&]after=([^&#]+)/.exec(String(next));
  return m ? decodeURIComponent(m[1]) : undefined;
}

async function ReadAll(data, project, id) {
  const all = [];
  let after, pages = 0;
  do {
    const page = await data.getPrivateCustomItems(project, id, undefined, after);
    for (const r of page.data.results) all.push(r);
    const next = page.data.links && page.data.links.next;
    after = AfterOf(next);
    pages++;
  } while (after && pages < 200);
  return all;
}

// The matches: { id, at, red: [players], blue: [players], redScore, blueScore }, oldest first. Each player recorded their
// own side; the scores are taken from whoever recorded first (they all see the same final score).
function Matches(items) {
  const byMatch = new Map();
  for (const r of items) {
    const v = r.value;
    if (!v || typeof v !== "object" || !v.match || !v.player) continue;
    let m = byMatch.get(v.match);
    if (!m) byMatch.set(v.match, m = { id: v.match, at: Number(v.at) || 0, red: [], blue: [], redScore: NaN, blueScore: NaN });
    m.at = Math.min(m.at || Infinity, Number(v.at) || Infinity);
    (v.red ? m.red : m.blue).push(v.player);
    if (isNaN(m.redScore)) {
      m.redScore = v.red ? Number(v.mine) : Number(v.theirs);
      m.blueScore = v.red ? Number(v.theirs) : Number(v.mine);
    }
  }
  return [...byMatch.values()].filter((m) => m.red.length && m.blue.length && !isNaN(m.redScore)).sort((a, b) => a.at - b.at);
}

// ------------------------------------------------------------------ ratings

// TrueSkill (two teams, Herbrich et al. 2006): mu 25, sigma 25/3, beta 25/6, a little dynamics (tau) each match.
const MU = 25, SIGMA = 25 / 3, BETA = 25 / 6, TAU = 25 / 300, DRAW = 0.6;
const pdf = (x) => Math.exp(-x * x / 2) / Math.sqrt(2 * Math.PI);
function cdf(x) {   // Abramowitz-Stegun 7.1.26
  const t = 1 / (1 + 0.3275911 * Math.abs(x) / Math.SQRT2);
  const y = 1 - (((((1.061405429 * t - 1.453152027) * t) + 1.421413741) * t - 0.284496736) * t + 0.254829592) * t * Math.exp(-x * x / 2);
  return x >= 0 ? (1 + y) / 2 : (1 - y) / 2;
}

function Ratings(matches) {
  const r = new Map();
  const get = (p) => { if (!r.has(p)) r.set(p, { mu: MU, sigma: SIGMA }); return r.get(p); };
  for (const m of matches) {
    const red = m.red.map(get), blue = m.blue.map(get);
    for (const p of red.concat(blue)) p.sigma = Math.sqrt(p.sigma * p.sigma + TAU * TAU);
    const n = red.length + blue.length;
    const c = Math.sqrt(red.concat(blue).reduce((s, p) => s + p.sigma * p.sigma, 0) + n * BETA * BETA);
    const redMu = red.reduce((s, p) => s + p.mu, 0), blueMu = blue.reduce((s, p) => s + p.mu, 0);
    const eps = DRAW / c;
    let v, w, winner, loser;
    if (m.redScore === m.blueScore) {
      // a tie pulls the two teams' ratings together
      const t = (redMu - blueMu) / c, a = Math.abs(t);
      const denom = Math.max(1e-9, cdf(eps - a) - cdf(-eps - a));
      v = (pdf(-eps - a) - pdf(eps - a)) / denom;
      w = v * v + ((eps - a) * pdf(eps - a) + (eps + a) * pdf(eps + a)) / denom;
      const sign = t > 0 ? 1 : -1;   // the higher team goes down, the lower up
      for (const p of red) { p.mu -= sign * p.sigma * p.sigma / c * v; p.sigma *= Math.sqrt(Math.max(1e-4, 1 - p.sigma * p.sigma / (c * c) * w)); }
      for (const p of blue) { p.mu += sign * p.sigma * p.sigma / c * v; p.sigma *= Math.sqrt(Math.max(1e-4, 1 - p.sigma * p.sigma / (c * c) * w)); }
      continue;
    }
    if (m.redScore > m.blueScore) { winner = red; loser = blue; } else { winner = blue; loser = red; }
    const t = ((m.redScore > m.blueScore ? redMu - blueMu : blueMu - redMu) - DRAW) / c;
    v = pdf(t) / Math.max(1e-9, cdf(t));
    w = v * (v + t);
    for (const p of winner) { p.mu += p.sigma * p.sigma / c * v; p.sigma *= Math.sqrt(Math.max(1e-4, 1 - p.sigma * p.sigma / (c * c) * w)); }
    for (const p of loser) { p.mu -= p.sigma * p.sigma / c * v; p.sigma *= Math.sqrt(Math.max(1e-4, 1 - p.sigma * p.sigma / (c * c) * w)); }
  }
  return r;
}

// OPR: each alliance's score = the sum of its players' OPR (least squares over every match, a little ridge so a
// player seen once doesn't swing); DPR the same with the other alliance's score.
function Opr(matches, players) {
  const index = new Map(players.map((p, i) => [p, i]));
  const n = players.length;
  if (n === 0) return { opr: new Map(), dpr: new Map() };
  const solve = (rows) => {
    const A = Array.from({ length: n }, () => new Float64Array(n));
    const b = new Float64Array(n);
    for (const [team, score] of rows) {
      const ids = team.map((p) => index.get(p)).filter((i) => i !== undefined);
      for (const i of ids) { b[i] += score; for (const j of ids) A[i][j] += 1; }
    }
    for (let i = 0; i < n; i++) A[i][i] += 0.1;
    // Gaussian elimination with partial pivoting
    for (let k = 0; k < n; k++) {
      let best = k;
      for (let i = k + 1; i < n; i++) if (Math.abs(A[i][k]) > Math.abs(A[best][k])) best = i;
      [A[k], A[best]] = [A[best], A[k]];
      [b[k], b[best]] = [b[best], b[k]];
      const pivot = A[k][k] || 1e-9;
      for (let i = k + 1; i < n; i++) {
        const f = A[i][k] / pivot;
        if (!f) continue;
        for (let j = k; j < n; j++) A[i][j] -= f * A[k][j];
        b[i] -= f * b[k];
      }
    }
    const x = new Float64Array(n);
    for (let i = n - 1; i >= 0; i--) {
      let s = b[i];
      for (let j = i + 1; j < n; j++) s -= A[i][j] * x[j];
      x[i] = s / (A[i][i] || 1e-9);
    }
    return new Map(players.map((p, i) => [p, x[i]]));
  };
  const own = [], against = [];
  for (const m of matches) {
    own.push([m.red, m.redScore], [m.blue, m.blueScore]);
    against.push([m.red, m.blueScore], [m.blue, m.redScore]);
  }
  return { opr: solve(own), dpr: solve(against) };
}

// Everything worked out: a row per player who played (whether shown or not).
function Work(matchItems, usageItems, hidden) {
  const matches = Matches(matchItems);
  const usage = new Map(usageItems.map((r) => [r.key, r.value || {}]));
  const rows = new Map();
  const row = (p) => { if (!rows.has(p)) rows.set(p, { player: p, matches: 0, wins: 0, losses: 0, ties: 0, points: 0 }); return rows.get(p); };
  for (const m of matches)
    for (const [team, mine, theirs] of [[m.red, m.redScore, m.blueScore], [m.blue, m.blueScore, m.redScore]])
      for (const p of team) {
        const s = row(p);
        s.matches++;
        s.points += mine;
        if (mine > theirs) s.wins++; else if (mine < theirs) s.losses++; else s.ties++;
      }
  const ratings = Ratings(matches);
  const players = [...rows.keys()];
  const { opr, dpr } = Opr(matches, players);
  for (const s of rows.values()) {
    const r = ratings.get(s.player);
    s.rating = r ? r.mu - 3 * r.sigma : 0;
    s.mu = r ? r.mu : MU;
    s.opr = opr.get(s.player) || 0;
    s.dpr = dpr.get(s.player) || 0;
    s.ccwm = s.opr - s.dpr;
    s.winRate = s.matches ? (s.wins + s.ties / 2) / s.matches : 0;
    const u = usage.get(s.player) || {};
    s.name = shown(String(u.name || "Player")).slice(0, 24);
    s.shown = u.account === true && u.board !== false && !u.deleted && !hidden.has(s.player);
  }
  return { matches, rows: [...rows.values()] };
}

// ------------------------------------------------------------------ the post

const escape = (s) => s.replace(/([\\*_~`|>#[\]()-])/g, "\\$1");
const MEDALS = ["🥇", "🥈", "🥉"];
const record = (s) => s.wins + "-" + s.losses + "-" + s.ties;

function Board(rows, title, min, key, value) {
  const list = rows.filter((s) => s.shown && s.matches >= min).sort((a, b) => b[key] - a[key] || b.matches - a.matches).slice(0, TOP);
  const lines = list.map((s, i) => {
    const name = escape(s.name);
    return (i < 3 ? MEDALS[i] + " **" + name + "**" : "`" + String(i + 1).padStart(2, " ") + ".` " + name) + " · " + value(s);
  });
  return { name: title, value: lines.length ? lines.join("\n") : "No one with " + min + "+ matches yet: play online!", inline: false };
}

function Embed(work) {
  const rows = work.rows;
  const now = Math.floor(Date.now() / 1000);
  return {
    title: "📊 Protobot Player Stats · online matches",
    color: 0x3FA0FF,
    description: "From every online match in Protobot (Play > Multiplayer), for players signed in to an account. " + work.matches.length
      + (work.matches.length === 1 ? " match" : " matches") + " so far. Updated <t:" + now + ":R>.",
    fields: [
      Board(rows, "⭐ Rating (" + MIN_RATED + "+ matches)", MIN_RATED, "rating", (s) => s.rating.toFixed(1) + " · " + record(s)),
      Board(rows, "🏅 Win rate (" + MIN_WINRATE + "+ matches)", MIN_WINRATE, "winRate", (s) => Math.round(s.winRate * 100) + "% · " + record(s)),
      Board(rows, "📈 OPR: points added to their alliance (" + MIN_OPR + "+ matches)", MIN_OPR, "opr",
        (s) => s.opr.toFixed(1) + " · CCWM " + (s.ccwm >= 0 ? "+" : "") + s.ccwm.toFixed(1)),
    ],
    footer: { text: "Rating: TrueSkill (skill minus 3 × uncertainty). CCWM = OPR − DPR. Switch it off: Protobot > Profile." },
  };
}

module.exports = async ({ params, context, logger }) => {
  if (context.playerId) return { updated: false };   // only the trigger (and the developer's tests) run it
  const project = context.projectId;
  const data = new DataApi({ accessToken: context.serviceToken });
  let hidden = new Set();
  try {
    const h = await data.getCustomItems(project, "leaderboard", ["hidden"]);
    const r = h.data.results.find((x) => x.key === "hidden");
    if (r && Array.isArray(r.value)) hidden = new Set(r.value);
  } catch (e) { /* none hidden */ }
  let work;
  try {
    work = Work(await ReadAll(data, project, "matches"), await ReadAll(data, project, "usage"), hidden);
  } catch (e) {
    logger.warning("Stats: reading: " + e.message);
    return { updated: false };
  }
  const embed = Embed(work);
  if (params && params.dry === "1") return { updated: false, embed, rows: work.rows.length, matches: work.matches.length };

  let token = "", channel = "", message = "";
  try {
    const s = await data.getPrivateCustomItems(project, "secrets", ["discordBotToken", "discordStatsChannel", "discordStatsMessage"]);
    const pick = (k) => { const r = s.data.results.find((x) => x.key === k); return r ? String(r.value || "") : ""; };
    token = pick("discordBotToken");
    channel = pick("discordStatsChannel");
    message = pick("discordStatsMessage");
  } catch (e) {
    logger.warning("Stats: secrets: " + e.message);
    return { updated: false };
  }
  if (!token || !/^[0-9]{5,25}$/.test(channel) || !/^[0-9]{5,25}$/.test(message)) return { updated: false };
  try {
    await axios.patch("https://discord.com/api/v10/channels/" + channel + "/messages/" + message,
      { content: "", embeds: [embed], allowed_mentions: { parse: [] } },
      { headers: { Authorization: "Bot " + token, "Content-Type": "application/json" }, timeout: 8000 });
  } catch (e) {
    logger.warning("Stats: " + (e.response ? e.response.status + " " + JSON.stringify(e.response.data).slice(0, 200) : e.message));
    return { updated: false };
  }
  return { updated: true, matches: work.matches.length };
};

module.exports.Work = Work;   // (the local test harness)

module.exports.params = {
  dry: { type: "STRING", required: false },
};
