"""The bug watcher: runs in the background on this computer and starts a Claude Code fix run as soon as a bug report
arrives, so nobody has to.

Every minute it asks Discord (through Proto Bot, a few cheap REST calls, no Claude usage) whether #app-bug-reports or the
#bugs forum has something newer than what bugs.py has filed. When it does, it waits WAIT seconds (reports often come
in twos and threes), then runs

three kinds of Claude Code run in the project folder (prompts in Tools/Bugs/prompts, each with rules.md first):
  1. triage (haiku, medium): files the new reports (bugs.py) and plans the fixes: for each open P0-P2 bug the cheapest
     model and effort that will fix it (haiku/low for a one-line fix ... opus/xhigh for an unclear crash);
  2. a fix run per bug with that model and effort (one more try on opus/high when a cheaper model couldn't);
  3. release (sonnet, low) when anything was fixed: the bug-fix build, GitHub, the one-line #releases post, closing.
One run at a time; what each did (and cost) goes to C:/Dev/ProtobotRebuiltV2/Bug Reports/runs/<time>.log.

Release rhythm (the owner's rule since 2026-12-21: about one update a week): a fix of a P0 or P1 bug is released the
same day, together with whatever other fixes are waiting; a fix of a P2 bug is committed and waits in
pending_release.json until a P0/P1 release takes it along or its oldest waiting fix is RELEASE_MAX_WAIT old (6 days),
whichever comes first. Players are answered at once when their report is filed ("tracked as #N, you'll hear here when
it's fixed"), but the "Fixed in build N" note and the closing of the issue come only from the release (`bugs.py fixed`),
so nobody is told a fix is out before it is.
A release that fails (the fixes stay committed) is kept in pending_release.json and tried again every 30 minutes,
up to RELEASE_TRIES times.

Limits so it can't run away: at most MAX_FIX_RUNS_PER_DAY runs a day fix bugs, and after a failed run it waits 30
minutes. Filing and answering (the cheap triage) has its own allowance, TRIAGE_PER_DAY, so a busy day never leaves a
post unanswered; past the fix limit, or while the project has uncommitted changes (the owner's work, which a fix run
would commit and release with its fix), a run only files and answers; the fixes it had to hold back are kept in
deferred_fixes.json and run as soon as they can.
Nobody waits in silence: a new post that still has no answer after ACK_AFTER (Claude Code signed out, limits, a failed
run) gets a short holding reply from Proto Bot (bugs.py's real answer, the issue link, still follows it).

    pythonw -I Tools/Bugs/watch.py            in the background (no window)
    python  -I Tools/Bugs/watch.py --once     one check (and a run if something is new), then stop
    python  -I Tools/Bugs/watch.py --status   what it would do now, without running anything

Claude Code (the `claude` command) must be signed in in a terminal: `claude auth login`. When it isn't, when the usage limit
is reached or when runs keep failing, the owner is told (health.py: a Windows notification and a private message).
While "Bug Reports/builder at work.txt" exists a chat is working on the app: a run only files and answers.
"""
import datetime
import json
import os
import subprocess
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.abspath(os.path.join(HERE, "..", ".."))
sys.path.insert(0, os.path.join(HERE, "..", "Discord"))
sys.path.insert(0, HERE)
import discord_api as D  # noqa: E402
import health  # noqa: E402

ROOT = "C:/Dev/ProtobotRebuiltV2/Bug Reports"
STATE = os.path.join(ROOT, "state.json")
RUNS = os.path.join(ROOT, "runs")
WATCH_LOG = os.path.join(ROOT, "watch.log")
LOCK = os.path.join(ROOT, "watch.lock")
PENDING = os.path.join(ROOT, "pending_release.json")   # fixes committed but not released yet
DEFERRED = os.path.join(ROOT, "deferred_fixes.json")   # bugs filed while fixing had to wait: fixed once it can
TAKEN = os.path.join(ROOT, "taken_by_chats.json")      # issues a chat fixes and the owner releases (bugs.py take / untake / fixed)
RELEASE_TRIES = 3
URGENT = ("P0", "P1")            # fixed bugs of these priorities are released the same day
RELEASE_MAX_WAIT = 6 * 86400     # the longest a committed P2 fix waits for a release (seconds)
CLAUDE = os.path.expanduser("~/.local/bin/claude.exe")
POLL = 60            # seconds between checks
WAIT = 120           # after a new report, before starting (more may come)
MAX_FIX_RUNS_PER_DAY = 6   # runs that fix bugs (the expensive part)
TRIAGE_PER_DAY = 24       # runs that only file and answer (haiku)
ACK_AFTER = 2 * 3600      # a new post with no answer after this gets a holding reply
ACKED = os.path.join(ROOT, "acked.json")
RUN_LIMIT = 4 * 3600  # a run that takes longer is stopped
SIGNIN_EVERY = 3600       # how often the sign-in is checked when no report waits
GITHUB_EVERY = 1800       # how often GitHub is asked for new requests from the app (they open an issue without a label)
GITHUB_SEEN = os.path.join(ROOT, "github_seen.json")   # the ones a run has already looked at
NOT_STARTED = "## not started"   # in the log of a run that a limit or a sign-out stopped: it doesn't count for the day


def log(text):
    os.makedirs(ROOT, exist_ok=True)
    line = datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S") + "  " + text
    with open(WATCH_LOG, "a", encoding="utf-8") as f:
        f.write(line + "\n")
    if sys.stdout is not None:
        try:
            print(line, flush=True)
        except Exception:
            pass


def state():
    return json.load(open(STATE, encoding="utf-8")) if os.path.exists(STATE) else {"app_after": None, "threads": {}}


def pending():
    """What's in Discord that bugs.py hasn't filed yet (a short description per item), without changing anything."""
    st, s = state(), json.load(open(D.STATE_FILE, encoding="utf-8"))
    me = D.call("GET", "/users/@me")["id"]
    found = []
    after = st.get("app_after")
    page = D.call("GET", f"/channels/{s['channels']['app_bugs']}/messages?limit=50" + (f"&after={after}" if after else ""))
    found += [f"app report {m['id']}" for m in page if m["author"].get("id") != me]
    kinds = {s["channels"][k]: k for k in ("bugs", "help", "ideas", "parts") if s["channels"].get(k)}   # (as bugs.py FORUMS)
    forums = set(kinds)
    threads = [t for t in D.call("GET", f"/guilds/{s['guild']}/threads/active")["threads"] if t.get("parent_id") in forums]
    pending.unfiled = []
    for t in threads:
        if t.get("owner_id") == me:
            continue
        seen = st.get("threads", {}).get(t["id"])
        last = t.get("last_message_id")
        if seen is None or (last and int(last) > int(seen)):
            # (the bot's own reply is the newest message after it answers: not new)
            # (and a deleted message stays the thread's last_message_id: compare the newest message there really is,
            # as bugs.py fetch does, or a thread whose last message was deleted starts a run every hour)
            newest = D.call("GET", f"/channels/{t['id']}/messages?limit=1")
            # a post bugs.py never filed is new whatever its last message is (the holding reply may be it)
            if seen is None or (newest and newest[0]["author"].get("id") != me and int(newest[0]["id"]) > int(seen)):
                found.append(f"forum post {t['id']} ({t.get('name', '')[:40]})")
                if seen is None:
                    pending.unfiled.append((t["id"], kinds[t["parent_id"]]))
    # #general: a player's message since the last fetch (not the bot's or the server owner's)
    general, gafter = s["channels"].get("general"), st.get("general_after")
    if general:
        if gafter is not None:   # (bugs.py fetch sets where it starts)
            owner = D.call("GET", f"/guilds/{s['guild']}").get("owner_id")
            msgs = D.call("GET", f"/channels/{general}/messages?limit=100&after={gafter}")
            players = [m for m in msgs if m["author"].get("id") not in (me, owner) and not m["author"].get("bot")]
            if players:
                found.append(f"#general: {len(players)} new message{'s' if len(players) != 1 else ''}")
    return found + [f"request from the app (GitHub #{n})" for n in github_new()]


def github_seen():
    try:
        return json.load(open(GITHUB_SEEN, encoding="utf-8")) if os.path.exists(GITHUB_SEEN) else []
    except Exception:
        return []


def github_new():
    """Issues without a label that no run has looked at: Help > Request a part and Suggest a feature open them. GitHub
    being away never stops the watcher: the last answer stands."""
    if time.time() - github_new.at >= GITHUB_EVERY:
        github_new.at = time.time()
        try:
            import bugs
            github_new.found = [i["number"] for i in bugs.unlabeled()]
        except (Exception, SystemExit) as e:
            log("couldn't check GitHub: " + str(e)[:200])
    seen = github_seen()
    return [n for n in github_new.found if n not in seen]


github_new.at, github_new.found = 0.0, []


pending.unfiled = []   # (thread id, forum) of posts bugs.py hasn't filed yet, from the last check


def runs_today(fixing=False):
    """Runs started today; fixing=True: only those that fixed (or tried to fix) a bug."""
    if not os.path.isdir(RUNS):
        return 0
    today = datetime.date.today().strftime("%Y-%m-%d")
    n = 0
    for f in os.listdir(RUNS):
        if not f.startswith(today):
            continue
        try:
            text = open(os.path.join(RUNS, f), encoding="utf-8", errors="replace").read()
        except OSError:
            continue
        if NL + NOT_STARTED in text or (fixing and NL + "## fix" not in text and NL + "## release" not in text):
            continue
        n += 1
    return n


HOLD_TEXT = {
    "ideas": "Thanks for the idea! It's been passed on to the developer, who'll follow up here.",
    "bugs": "Thanks for the report! It's been passed on to the developer, who'll follow up here.",
    "help": "Thanks for posting! It's been passed on to the developer, who'll follow up here.",
    "parts": "Thanks for the request! It's been passed on to the developer, who'll follow up here.",
}


def acknowledge():
    """A holding reply in every new forum post that's had no answer for ACK_AFTER (whatever kept the runs from it)."""
    try:
        acked = json.load(open(ACKED, encoding="utf-8")) if os.path.exists(ACKED) else []
    except Exception:
        acked = []
    me = None
    for tid, kind in pending.unfiled:
        if tid in acked:
            continue
        created = ((int(tid) >> 22) + 1420070400000) / 1000.0   # a Discord id holds its time
        if time.time() - created < ACK_AFTER:
            continue
        try:
            me = me or D.call("GET", "/users/@me")["id"]
            if not any(m["author"].get("id") == me for m in D.call("GET", f"/channels/{tid}/messages?limit=100")):
                D.call("POST", f"/channels/{tid}/messages", {"content": HOLD_TEXT.get(kind, HOLD_TEXT["help"]),
                                                             "allowed_mentions": {"parse": []}})
                log(f"no answer after {ACK_AFTER // 3600} h: holding reply in {kind} post {tid}")
        except Exception as e:
            log(f"couldn't answer post {tid}: " + str(e)[:200])
            continue
        acked.append(tid)
        json.dump(acked[-500:], open(ACKED, "w", encoding="utf-8"))


def signed_in():
    try:
        out = subprocess.run([CLAUDE, "auth", "status"], capture_output=True, text=True, timeout=60,
                             creationflags=subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0)
        return '"loggedIn": true' in out.stdout
    except Exception:
        return False


# ------------------------------------------------------------------ the runs: triage, fixes, release

SCHEMAS = {
    "triage": {"type": "object", "properties": {
        "plan": {"type": "array", "items": {"type": "object", "properties": {
            "issue": {"type": "integer"}, "title": {"type": "string"}, "priority": {"type": "string"},
            "model": {"type": "string", "enum": ["haiku", "sonnet", "opus"]},
            "effort": {"type": "string", "enum": ["low", "medium", "high", "xhigh"]}, "why": {"type": "string"}},
            "required": ["issue", "priority", "model", "effort"]}},
        "filed": {"type": "array", "items": {"type": "string"}}, "note": {"type": "string"}}, "required": ["plan"]},
    "fix": {"type": "object", "properties": {"fixed": {"type": "boolean"}, "summary": {"type": "string"},
                                             "note": {"type": "string"}}, "required": ["fixed"]},
    "release": {"type": "object", "properties": {"released": {"type": "boolean"}, "build": {"type": "integer"},
                                                 "note": {"type": "string"}}, "required": ["released"]},
}
TRIAGE = ("sonnet", "medium")   # reading, filing and answering (it answers players' questions now: haiku was too weak)    # reading and filing reports: the cheapest model
RELEASE = ("sonnet", "low")     # building and publishing: steps written down
ESCALATE = ("opus", "high")     # a fix a cheaper model couldn't do gets one more try
NL = chr(10)


def prompt(name, **fill):
    text = open(os.path.join(HERE, "prompts", "rules.md"), encoding="utf-8").read() + NL + NL
    text += open(os.path.join(HERE, "prompts", name + ".md"), encoding="utf-8").read()
    for k, v in fill.items():
        text = text.replace("{" + k + "}", str(v))
    return text


def claude(stage, text, model, effort, out):
    """One Claude Code run in the project folder; its structured answer (a dict) or None (claude.why: "limit", "signin"
    or "failed", claude.said: what it answered)."""
    claude.why = claude.said = None
    out.write(NL + f"## {stage}: {model}, effort {effort}" + NL)
    out.flush()
    flags = subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0
    try:
        p = subprocess.run([CLAUDE, "-p", text, "--model", model, "--effort", effort, "--permission-mode", "bypassPermissions",
                            "--output-format", "json", "--json-schema", json.dumps(SCHEMAS[stage.split()[0]])],
                           cwd=PROJECT, capture_output=True, text=True, encoding="utf-8", errors="replace",
                           stdin=subprocess.DEVNULL, timeout=RUN_LIMIT, creationflags=flags)
    except subprocess.TimeoutExpired:
        out.write("timed out" + NL)
        claude.why, claude.said = "failed", "timed out"
        return None
    answer = whole = None
    try:
        whole = json.loads(p.stdout)
        answer = whole.get("structured_output")
        if answer is None and isinstance(whole.get("result"), str):
            r = whole["result"]
            answer = json.loads(r[r.index("{"):r.rindex("}") + 1])
        out.write(f"cost ${whole.get('total_cost_usd', 0):.2f}, {whole.get('num_turns', '?')} turns" + NL)
    except Exception:
        out.write("couldn't read the answer: " + (p.stdout or "")[-1500:] + (p.stderr or "")[-800:] + NL)
    if answer is None:
        whole = whole if isinstance(whole, dict) else {}
        claude.said = str(whole.get("result") or p.stderr or p.stdout or "")[-1000:]
        claude.why = health.why(claude.said, whole.get("api_error_status"))
    out.write(json.dumps(answer, indent=1) + NL)
    out.flush()
    return answer


claude.why = claude.said = None


def stopped():
    """Whether the last Claude run was stopped by the usage limit or a sign-out (nothing wrong with the work itself)."""
    return claude.why in ("limit", "signin")


def report_failure():
    """Tells the owner about the run that just failed, when it's time to."""
    n = health.load()["waiting"]
    if claude.why == "limit":
        health.limit(claude.said, n, log)
    elif claude.why == "signin":
        health.signed_out(n, log)
    else:
        health.failed(n, log)


def busy():
    """Whether fixing has to wait: a builder chat is on the app, or the owner has uncommitted changes."""
    return health.builder_working(log) or owner_working()


def owner_working():
    """Changes the owner hasn't committed (code, scenes, settings): a fix run would commit and release them with its fix,
    so the watcher only files and answers until they're committed."""
    try:
        out = subprocess.run(["git", "status", "--porcelain", "--untracked-files=no"], cwd=PROJECT, capture_output=True,
                             text=True, timeout=60, creationflags=subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0).stdout
    except Exception:
        return True
    # Files Unity rewrites by itself (TMP font atlases, the field materials it re-saves on import): not the owner's work.
    ignore = ("Fonts/", "Fonts & Materials/", "Resources/Version/build.txt", "Field/Materials/")
    return any(line.strip() and not any(i in line for i in ignore) for line in out.splitlines())


def fix_run(reason, fixing=True):
    os.makedirs(RUNS, exist_ok=True)
    name = datetime.datetime.now().strftime("%Y-%m-%d %H%M%S") + ".log"
    log(f"starting ({reason}) -> runs/{name}")
    with open(os.path.join(RUNS, name), "w", encoding="utf-8") as out:
        out.write(f"# Bug run, {reason}" + NL)
        plan = claude("triage", prompt("triage", waiting=waiting_text()), *TRIAGE, out)
        if plan is None:
            log("triage failed" + (f" ({claude.why})" if claude.why else ""))
            if stopped():
                out.write(NL + NOT_STARTED + ": " + claude.why + NL)
            report_failure()
            return False
        health.working(log)
        json.dump(sorted(set(github_seen() + github_new.found))[-500:], open(GITHUB_SEEN, "w", encoding="utf-8"))
        for line in plan.get("filed", []):
            log("filed: " + line)
        if fixing and plan.get("plan") and busy():
            fixing = False
            log("someone is working on the app (a builder chat or uncommitted changes): filed and answered only; the fixes run after that")
        elif not fixing and plan.get("plan"):
            log(f"{MAX_FIX_RUNS_PER_DAY} fix runs today already: filed and answered only; the fixes run tomorrow")
        if fixing:
            fix_items(plan.get("plan", [])[:5], out)
        elif plan.get("plan"):
            defer(plan["plan"])
        if plan.get("note"):
            log("note: " + plan["note"][:300])
    log("run finished")
    return True


def taken():
    """Issues a chat is fixing, or has fixed and the owner hasn't released yet: the watcher neither fixes them again nor
    releases anything while there are any (its release would carry the chat's commits out without the owner's yes)."""
    try:
        return json.load(open(TAKEN, encoding="utf-8")) if os.path.exists(TAKEN) else []
    except Exception:
        return []


def deferred():
    try:
        items = json.load(open(DEFERRED, encoding="utf-8")) if os.path.exists(DEFERRED) else []
    except Exception:
        return []
    return [i for i in items if i.get("issue") not in taken()]


def defer(items):
    """Bugs filed while fixing had to wait (the owner's changes, the day's fix limit): kept so they're fixed later."""
    have = deferred()
    known = [d["issue"] for d in have]
    json.dump(have + [i for i in items if i.get("issue") not in known], open(DEFERRED, "w", encoding="utf-8"), indent=1)


def retry_deferred():
    """Fixes that had to wait run as soon as they can (nothing uncommitted, fix runs left today)."""
    items = deferred()
    if not items or runs_today(fixing=True) >= MAX_FIX_RUNS_PER_DAY or busy() or not signed_in():
        return None
    os.makedirs(RUNS, exist_ok=True)
    name = datetime.datetime.now().strftime("%Y-%m-%d %H%M%S") + ".log"
    log("fixing what waited (" + ", ".join("#%s" % i["issue"] for i in items) + f") -> runs/{name}")
    with open(os.path.join(RUNS, name), "w", encoding="utf-8") as out:
        out.write("# Bug run, fixes that waited" + NL + "## fix" + NL)   # "fix" marks it as a fixing run for runs_today
        os.remove(DEFERRED)
        if items[5:]:
            defer(items[5:])
        fix_items(items[:5], out)
    log("run finished")
    return True


def fix_items(items, out):
    fixes = []
    waiting = [f[0] for f in pending_release().get("fixes", [])]
    items = [i for i in items if i.get("issue") not in taken()]
    for at, item in enumerate(items):
        if item.get("issue") in waiting:   # (fixed and committed, released later: the issue stays open until then)
            log(f"#{item['issue']} is already fixed and waits for the next release")
            continue
        n, title = item["issue"], item.get("title", "")
        model, effort = item.get("model", "sonnet"), item.get("effort", "medium")
        log(f"fixing #{n} with {model} ({effort}): {item.get('why', '')}")
        result = claude("fix #%d" % n, prompt("fix", issue=n, title=title), model, effort, out)
        if result is None and stopped():
            # the limit or a sign-out, not a bug that's too hard: this one and the rest are done when Claude is back
            defer(items[at:])
            report_failure()
            log(f"stopped at #{n} ({claude.why}): it and what's left run later")
            break
        if (result is None or not result.get("fixed")) and (model, effort) != ESCALATE and model != "opus":
            log(f"#{n} not fixed by {model}: trying {ESCALATE[0]} ({ESCALATE[1]})")
            result = claude("fix #%d" % n, prompt("fix", issue=n, title=title), *ESCALATE, out)
        if result and result.get("fixed"):
            fixes.append((n, result.get("summary") or title, str(item.get("priority") or "P1").upper()[:2]))
            log(f"#{n} fixed ({fixes[-1][2]})" + ("" if fixes[-1][2] in URGENT else ": committed, waits for the next release"))
        else:
            log(f"#{n} left open: " + ((result or {}).get("note") or "no answer")[:200])
    if fixes:
        old = pending_release()
        fixes = old.get("fixes", []) + [list(f) for f in fixes if f[0] not in [g[0] for g in old.get("fixes", [])]]
        json.dump({"fixes": fixes, "tries": old.get("tries", 0), "since": old.get("since") or time.time()},
                  open(PENDING, "w", encoding="utf-8"))
        if taken():
            log("not released: a chat's fixes are waiting for the owner's yes, and these go out with them")
        elif release_due():
            release(out)
        else:
            log("released with the next update (P0/P1 fix or at the latest in %d days)" % (RELEASE_MAX_WAIT // 86400))


def waiting_text():
    """For the triage prompt: issues already fixed and committed that stay open until their release."""
    w = [f"#{n}" for n in [f[0] for f in pending_release().get("fixes", [])] + taken()]
    return ", ".join(w) if w else "none"


def pending_release():
    try:
        return json.load(open(PENDING, encoding="utf-8")) if os.path.exists(PENDING) else {}
    except Exception:
        return {}


def release_due(p=None, now=None):
    """Whether the committed fixes should be released now: any P0/P1 fix (an old entry without a priority counts as
    one), a release that already failed once (retry), or the oldest waiting fix is RELEASE_MAX_WAIT old."""
    p = pending_release() if p is None else p
    fixes = p.get("fixes", [])
    if not fixes:
        return False
    if p.get("tries", 0) > 0:
        return True
    if any((f[2] if len(f) > 2 else "P1") in URGENT for f in fixes):
        return True
    since = p.get("since")
    return since is None or (time.time() if now is None else now) - since >= RELEASE_MAX_WAIT


def release(out):
    """Releases the fixes in pending_release.json; keeps them there (for a retry) when it fails. True when released."""
    p = pending_release()
    if not p.get("fixes"):
        return True
    p["tries"] = p.get("tries", 0) + 1
    json.dump(p, open(PENDING, "w", encoding="utf-8"))
    lines = NL.join(f"- #{f[0]}: {f[1]}" for f in p["fixes"])
    done = claude("release", prompt("release", fixes=lines), *RELEASE, out)
    if done and done.get("released"):
        os.remove(PENDING)
        log(f"release: build {done.get('build')}")
        return True
    if done is None and stopped():
        p["tries"] = max(1, p["tries"] - 1)   # not the release's fault: it doesn't use up a try
        json.dump(p, open(PENDING, "w", encoding="utf-8"))
        report_failure()
        log(f"release stopped ({claude.why}): tried again later")
        return False
    log(f"release FAILED (try {p['tries']} of {RELEASE_TRIES}): " + ((done or {}).get("note") or "no answer")[:300])
    if p["tries"] >= RELEASE_TRIES:
        log("giving up on this release: the fixes stay committed; release them by hand (Tools/Bugs/README.md step 4)")
        os.replace(PENDING, PENDING.replace(".json", " (gave up).json"))
        health.trouble("release", "a bug-fix release failed 3 times and was given up. The fixes are saved. Ask the Coordinator "
                                  "chat to release them.", log)
    return False


def retry_release():
    """A release that failed before is tried again (after the quiet time), in a run of its own."""
    if not release_due() or taken() or runs_today(fixing=True) >= MAX_FIX_RUNS_PER_DAY or busy() or not signed_in():
        return None
    os.makedirs(RUNS, exist_ok=True)
    name = datetime.datetime.now().strftime("%Y-%m-%d %H%M%S") + ".log"
    log(f"retrying the release -> runs/{name}")
    with open(os.path.join(RUNS, name), "w", encoding="utf-8") as out:
        out.write("# Release retry" + NL)
        return release(out)


def check_once():
    try:
        found = pending()
    except Exception as e:
        log("couldn't check Discord: " + str(e)[:200])
        return "error"
    health.checked(len(found))
    if not found:
        return "nothing"
    log("new: " + "; ".join(found))
    if runs_today() >= TRIAGE_PER_DAY:
        log(f"already {TRIAGE_PER_DAY} runs today: waiting for tomorrow (new posts get a holding reply)")
        return "limit"
    if not signed_in():
        log("Claude Code isn't signed in (`claude auth login` in a terminal): can't start a run")
        health.signed_out(len(found), log)
        return "signin"
    return "ok" if fix_run(", ".join(found), fixing=runs_today(fixing=True) < MAX_FIX_RUNS_PER_DAY) else "failed"


def look_after(waiting, now=None):
    """The checks that don't need a report: the sign-in (every hour; every 5 minutes while it's out, to go on at once), the end
    of a usage limit, a forgotten builder file, fixes held for a day. True when the watcher can work again after a stop."""
    now = time.time() if now is None else now
    state, back = health.load()["state"], False
    if now - look_after.at >= (300 if state == "signin" else SIGNIN_EVERY):
        look_after.at = now
        ok = signed_in()
        if not ok:
            health.signed_out(waiting, log, now)
        elif state == "signin" and look_after.was is not True:   # (a run can say "signed out" while the status says it's fine:
            back = True                                          # then only a run that works, or signing out and in, clears it)
        look_after.was = ok
    if state == "limit" and not health.at_limit(now):
        back = True
    if back:
        health.working(log)
    health.builder_working(log, now)
    n = len(deferred()) + (len(pending_release().get("fixes", [])) if release_due() else 0)
    health.held(n, n > 0 and (bool(taken()) or busy()), log, now)
    return back


look_after.at, look_after.was = 0.0, None


def main():
    if "--status" in sys.argv:
        found = pending()
        print("new:", found or "nothing", "| runs today:", runs_today(), "(fixing:", str(runs_today(fixing=True)) + ")",
              "| claude signed in:", signed_in(),
              "| waiting to release:", [f[0] for f in pending_release().get("fixes", [])] or "nothing",
              "(due now)" if release_due() else "(not due)",
              "| fixes waiting:", [d["issue"] for d in deferred()] or "nothing", "| owner's changes:", owner_working(),
              "| builder at work:", os.path.exists(health.BUILDER), "| taken by chats:", taken() or "nothing", "| state:", health.load()["state"])
        return
    if "--once" in sys.argv:
        print(check_once())
        return
    # One watcher at a time (the lock holds its process id).
    if os.path.exists(LOCK):
        try:
            pid = int(open(LOCK).read().strip())
            alive = subprocess.run(["tasklist", "/FI", f"PID eq {pid}"], capture_output=True, text=True,
                                   creationflags=subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0).stdout
            if str(pid) in alive:
                log(f"another watcher is running (pid {pid}): this one stops")
                return
        except Exception:
            pass
    open(LOCK, "w").write(str(os.getpid()))
    log(f"watching for bug reports (every {POLL}s)")
    quiet_until = 0.0
    try:
        while True:
            # Discord is read every time, also while runs wait: new posts still get their holding reply, and the count is right.
            try:
                found = pending()
                health.checked(len(found))
            except Exception as e:
                log("couldn't check Discord: " + str(e)[:200])
                found = []
                health.discord_down(log)
            if look_after(len(found)):
                quiet_until = 0.0
            if time.time() >= quiet_until and not health.at_limit():
                if found:
                    time.sleep(WAIT)   # more reports may be on their way: one run for all
                    result = check_once()
                    if result in ("failed", "signin", "error"):
                        quiet_until = time.time() + 1800
                    elif result == "limit":
                        quiet_until = time.time() + 900
                    elif pending_release().get("tries", 0) > 0:
                        quiet_until = time.time() + 1800   # its release failed: retried after a while
                elif retry_release() is False:
                    quiet_until = time.time() + 1800
                elif retry_deferred():
                    quiet_until = time.time() + 600
            try:
                acknowledge()   # also while waiting after a failed run or at a limit
            except Exception as e:
                log("couldn't send holding replies: " + str(e)[:200])
            time.sleep(POLL)
    finally:
        try:
            os.remove(LOCK)
        except OSError:
            pass


if __name__ == "__main__":
    main()
