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

Claude Code (the `claude` command) must be signed in once in a terminal: `claude`, then /login.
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
import discord_api as D  # noqa: E402

ROOT = "C:/Dev/ProtobotRebuiltV2/Bug Reports"
STATE = os.path.join(ROOT, "state.json")
RUNS = os.path.join(ROOT, "runs")
WATCH_LOG = os.path.join(ROOT, "watch.log")
LOCK = os.path.join(ROOT, "watch.lock")
PENDING = os.path.join(ROOT, "pending_release.json")   # fixes committed but not released yet
DEFERRED = os.path.join(ROOT, "deferred_fixes.json")   # bugs filed while fixing had to wait: fixed once it can
RELEASE_TRIES = 3
CLAUDE = os.path.expanduser("~/.local/bin/claude.exe")
POLL = 60            # seconds between checks
WAIT = 120           # after a new report, before starting (more may come)
MAX_FIX_RUNS_PER_DAY = 6   # runs that fix bugs (the expensive part)
TRIAGE_PER_DAY = 24       # runs that only file and answer (haiku)
ACK_AFTER = 2 * 3600      # a new post with no answer after this gets a holding reply
ACKED = os.path.join(ROOT, "acked.json")
RUN_LIMIT = 4 * 3600  # a run that takes longer is stopped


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
    kinds = {s["channels"][k]: k for k in ("bugs", "help", "ideas") if s["channels"].get(k)}   # (as bugs.py FORUMS)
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
    return found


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
        if fixing:
            try:
                text = open(os.path.join(RUNS, f), encoding="utf-8", errors="replace").read()
            except OSError:
                continue
            if NL + "## fix" not in text and NL + "## release" not in text:
                continue
        n += 1
    return n


HOLD_TEXT = {
    "ideas": "Thanks for the idea! It's been passed on to the developer, who'll follow up here.",
    "bugs": "Thanks for the report! It's been passed on to the developer, who'll follow up here.",
    "help": "Thanks for posting! It's been passed on to the developer, who'll follow up here.",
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
        out = subprocess.run([CLAUDE, "auth", "status"], capture_output=True, text=True, timeout=60)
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
            "required": ["issue", "model", "effort"]}},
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
    """One Claude Code run in the project folder; its structured answer (a dict) or None."""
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
        return None
    answer = None
    try:
        whole = json.loads(p.stdout)
        answer = whole.get("structured_output")
        if answer is None and isinstance(whole.get("result"), str):
            r = whole["result"]
            answer = json.loads(r[r.index("{"):r.rindex("}") + 1])
        out.write(f"cost ${whole.get('total_cost_usd', 0):.2f}, {whole.get('num_turns', '?')} turns" + NL)
    except Exception:
        out.write("couldn't read the answer: " + (p.stdout or "")[-1500:] + (p.stderr or "")[-800:] + NL)
    out.write(json.dumps(answer, indent=1) + NL)
    out.flush()
    return answer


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
        plan = claude("triage", prompt("triage"), *TRIAGE, out)
        if plan is None:
            log("triage failed")
            return False
        for line in plan.get("filed", []):
            log("filed: " + line)
        if fixing and plan.get("plan") and owner_working():
            fixing = False
            log("the project has uncommitted changes (the owner's work): filed and answered only; the fixes run once it's committed")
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


def deferred():
    try:
        return json.load(open(DEFERRED, encoding="utf-8")) if os.path.exists(DEFERRED) else []
    except Exception:
        return []


def defer(items):
    """Bugs filed while fixing had to wait (the owner's changes, the day's fix limit): kept so they're fixed later."""
    have = deferred()
    known = [d["issue"] for d in have]
    json.dump(have + [i for i in items if i.get("issue") not in known], open(DEFERRED, "w", encoding="utf-8"), indent=1)


def retry_deferred():
    """Fixes that had to wait run as soon as they can (nothing uncommitted, fix runs left today)."""
    items = deferred()
    if not items or runs_today(fixing=True) >= MAX_FIX_RUNS_PER_DAY or owner_working() or not signed_in():
        return None
    os.makedirs(RUNS, exist_ok=True)
    name = datetime.datetime.now().strftime("%Y-%m-%d %H%M%S") + ".log"
    log("fixing what waited (" + ", ".join("#%s" % i["issue"] for i in items) + f") -> runs/{name}")
    with open(os.path.join(RUNS, name), "w", encoding="utf-8") as out:
        out.write("# Bug run, fixes that waited" + NL + "## fix" + NL)   # "fix" marks it as a fixing run for runs_today
        os.remove(DEFERRED)
        fix_items(items[:5], out)
        if items[5:]:
            defer(items[5:])
    log("run finished")
    return True


def fix_items(items, out):
    fixes = []
    for item in items:
        n, title = item["issue"], item.get("title", "")
        model, effort = item.get("model", "sonnet"), item.get("effort", "medium")
        log(f"fixing #{n} with {model} ({effort}): {item.get('why', '')}")
        result = claude("fix #%d" % n, prompt("fix", issue=n, title=title), model, effort, out)
        if (result is None or not result.get("fixed")) and (model, effort) != ESCALATE and model != "opus":
            log(f"#{n} not fixed by {model}: trying {ESCALATE[0]} ({ESCALATE[1]})")
            result = claude("fix #%d" % n, prompt("fix", issue=n, title=title), *ESCALATE, out)
        if result and result.get("fixed"):
            fixes.append((n, result.get("summary") or title))
            log(f"#{n} fixed")
        else:
            log(f"#{n} left open: " + ((result or {}).get("note") or "no answer")[:200])
    if fixes:
        old = pending_release()
        fixes = old.get("fixes", []) + [[n, s] for n, s in fixes if n not in [f[0] for f in old.get("fixes", [])]]
        json.dump({"fixes": fixes, "tries": 0}, open(PENDING, "w", encoding="utf-8"))
        release(out)


def pending_release():
    try:
        return json.load(open(PENDING, encoding="utf-8")) if os.path.exists(PENDING) else {}
    except Exception:
        return {}


def release(out):
    """Releases the fixes in pending_release.json; keeps them there (for a retry) when it fails. True when released."""
    p = pending_release()
    if not p.get("fixes"):
        return True
    p["tries"] = p.get("tries", 0) + 1
    json.dump(p, open(PENDING, "w", encoding="utf-8"))
    lines = NL.join(f"- #{n}: {s}" for n, s in p["fixes"])
    done = claude("release", prompt("release", fixes=lines), *RELEASE, out)
    if done and done.get("released"):
        os.remove(PENDING)
        log(f"release: build {done.get('build')}")
        return True
    log(f"release FAILED (try {p['tries']} of {RELEASE_TRIES}): " + ((done or {}).get("note") or "no answer")[:300])
    if p["tries"] >= RELEASE_TRIES:
        log("giving up on this release: the fixes stay committed; release them by hand (Tools/Bugs/README.md step 4)")
        os.replace(PENDING, PENDING.replace(".json", " (gave up).json"))
    return False


def retry_release():
    """A release that failed before is tried again (after the quiet time), in a run of its own."""
    if not pending_release().get("fixes") or runs_today(fixing=True) >= MAX_FIX_RUNS_PER_DAY or owner_working() or not signed_in():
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
    if not found:
        return "nothing"
    log("new: " + "; ".join(found))
    if runs_today() >= TRIAGE_PER_DAY:
        log(f"already {TRIAGE_PER_DAY} runs today: waiting for tomorrow (new posts get a holding reply)")
        return "limit"
    if not signed_in():
        log("Claude Code isn't signed in (run `claude` in a terminal, then /login): can't start a run")
        return "signin"
    return "ok" if fix_run(", ".join(found), fixing=runs_today(fixing=True) < MAX_FIX_RUNS_PER_DAY) else "failed"


def main():
    if "--status" in sys.argv:
        found = pending()
        print("new:", found or "nothing", "| runs today:", runs_today(), "(fixing:", str(runs_today(fixing=True)) + ")",
              "| claude signed in:", signed_in(),
              "| waiting to release:", [f[0] for f in pending_release().get("fixes", [])] or "nothing",
              "| fixes waiting:", [d["issue"] for d in deferred()] or "nothing", "| owner's changes:", owner_working())
        return
    if "--once" in sys.argv:
        print(check_once())
        return
    # One watcher at a time (the lock holds its process id).
    if os.path.exists(LOCK):
        try:
            pid = int(open(LOCK).read().strip())
            alive = subprocess.run(["tasklist", "/FI", f"PID eq {pid}"], capture_output=True, text=True).stdout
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
            if time.time() >= quiet_until:
                try:
                    found = pending()
                except Exception as e:
                    log("couldn't check Discord: " + str(e)[:200])
                    found = []
                if found:
                    time.sleep(WAIT)   # more reports may be on their way: one run for all
                    result = check_once()
                    if result in ("failed", "signin", "error"):
                        quiet_until = time.time() + 1800
                    elif result == "limit":
                        quiet_until = time.time() + 900
                    elif pending_release().get("fixes"):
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
