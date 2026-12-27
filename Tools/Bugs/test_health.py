"""Checks what the watcher tells its owner and when, without Discord, Claude, GitHub or a notification:
python -I Tools/Bugs/test_health.py"""
import datetime
import io
import json
import os
import sys
import tempfile
import time

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import health  # noqa: E402
import watch  # noqa: E402

DAY, bad = 86400, 0
T = tempfile.mkdtemp()
health.ROOT, health.FILE, health.BUILDER = T, os.path.join(T, "health.json"), os.path.join(T, "builder.txt")
for name in ("TAKEN", "PENDING", "DEFERRED", "RUNS", "GITHUB_SEEN", "WATCH_LOG", "STATE", "ACKED"):
    setattr(watch, name, os.path.join(T, name.lower() + ".json"))
watch.ROOT, watch.log = T, lambda text: None
os.makedirs(watch.RUNS)
sent = []
health.toast = lambda title, text: sent.append(("toast", text))
health.message_owner = lambda text: sent.append(("dm", text)) or "private message"
quiet = lambda text: None


def check(name, ok, extra=""):
    global bad
    print(("ok   " if ok else "FAIL ") + name, extra)
    bad += not ok


def fresh():
    health._health = None
    for f in (health.FILE, health.BUILDER, watch.PENDING, watch.DEFERRED, watch.TAKEN):
        if os.path.exists(f):
            os.remove(f)
    for f in os.listdir(watch.RUNS):
        os.remove(os.path.join(watch.RUNS, f))
    sent.clear()
    watch.look_after.at, watch.look_after.was = 0.0, None


def ts(*a):
    return datetime.datetime(*a).timestamp()


WEEKLY = "You've hit your weekly limit \u00b7 resets Dec 10, 9am (America/Denver) \u00b7 out of usage credits"
EXPIRED = "Failed to authenticate: this login reached its time limit and cannot be renewed. Run `claude auth login` to sign in again"
now = ts(2026, 12, 9, 16, 0)

# the reason, from the answers the real runs gave
check("a weekly limit is a limit", health.why(WEEKLY, 429) == "limit")
check("an expired login is a sign-out", health.why(EXPIRED, None) == "signin")
check("anything else is a failure", health.why("overloaded", 529) == "failed" and health.why("", None) == "failed")
check("reset with a date", health.reset_time(WEEKLY, now) == ts(2026, 12, 10, 9, 2))
check("reset later today", health.reset_time("limit resets 9:30pm (America/Denver)", now) == ts(2026, 12, 9, 21, 32))
check("reset tomorrow morning", health.reset_time("resets 9am", now) == ts(2026, 12, 10, 9, 2))
check("reset over New Year", health.reset_time("resets Jan 2, 9am", ts(2026, 12, 30, 12, 0)) == ts(2027, 1, 2, 9, 2))
check("a reset that can't be read: an hour", health.reset_time("limit", now) == now + 3600)

# signed out: at once, once a day, once when it's back
fresh()
watch.signed_in = lambda: False
watch.look_after(3, now)
check("signed out: told at once, both ways, also with no run", [k for k, _ in sent] == ["toast", "dm"] and "3 reports" in sent[0][1]
      and "claude auth login" in sent[0][1])
for h in range(1, 24):
    watch.look_after(3, now + h * 3600)
check("signed out: not again the same day", len(sent) == 2)
watch.look_after(4, now + DAY + 60)
check("signed out: again the next day", len(sent) == 4)
health._health = None   # the watcher was restarted
watch.look_after(4, now + DAY + 600)
check("a restart doesn't repeat it", len(sent) == 4)
health.checked(4, now)
watch.signed_in = lambda: True
back = watch.look_after(4, now + DAY + 1000)
check("signed in again: said once, and work goes on at once", back and len(sent) == 6 and "working again" in sent[-1][1])
watch.look_after(4, now + 2 * DAY)
check("then quiet", len(sent) == 6)

# usage limit: at once, with the time, not again until the next one
fresh()
watch.look_after.at = now
health.limit(WEEKLY, 1, quiet, now)
check("limit: told at once with the time", len(sent) == 2 and "Thursday 9:02 AM" in sent[0][1] and "1 report is" in sent[0][1], sent[0][1])
health.limit(WEEKLY, 2, quiet, now + 1800)
check("limit: not again for the same one", len(sent) == 2)
check("limit: no runs until the reset", health.at_limit(now + 3600) and not health.at_limit(ts(2026, 12, 10, 9, 3)))
watch.look_after.at = ts(2026, 12, 10, 9, 3)
check("limit over: said once", watch.look_after(0, ts(2026, 12, 10, 9, 3)) and len(sent) == 4)
health.limit(WEEKLY.replace("Dec 10", "Dec 17"), 0, quiet, ts(2026, 12, 14, 9, 0))
check("the next limit is told", len(sent) == 6)

# other failures: after two in a row
fresh()
health.failed(1, quiet, now)
check("one failed run: nothing", sent == [])
health.failed(1, quiet, now + 1800)
check("two in a row: told", len(sent) == 2)
health.failed(1, quiet, now + 3600)
check("a third the same day: nothing more", len(sent) == 2)
health.working(quiet)
health.failed(1, quiet, now + 7200)
check("a run that worked starts the count again", len(sent) == 4 and health.load()["fails"] == 1)

# Discord away for an hour: a notification only
fresh()
health.discord_down(quiet, now)
health.discord_down(quiet, now + 3000)
check("Discord away under an hour: nothing", sent == [])
health.discord_down(quiet, now + 3700)
check("Discord away for an hour: notification only", [k for k, _ in sent] == ["toast"])

# fixes held a day; the builder's file
fresh()
health.held(2, True, quiet, now)
health.held(2, True, quiet, now + DAY - 60)
check("fixes held under a day: nothing", sent == [])
health.held(2, True, quiet, now + DAY + 60)
check("fixes held a day: told", len(sent) == 2 and "2 bug fixes have" in sent[0][1])
fresh()
check("no builder file", not health.builder_working(quiet))
open(health.BUILDER, "w").write("x")
check("a builder at work", health.builder_working(quiet) and sent == [])
check("a forgotten builder file is ignored and told", not health.builder_working(quiet, time.time() + 13 * 3600) and len(sent) == 2)

# the runs, with a fake Claude
answers = []


def fake_run(cmd, **k):
    a = answers.pop(0)
    return type("P", (), {"stdout": json.dumps(a), "stderr": "", "returncode": 0})


watch.subprocess = type("S", (), {"run": staticmethod(fake_run), "CREATE_NO_WINDOW": 0, "DEVNULL": None, "TimeoutExpired": TimeoutError})
watch.owner_working = lambda: False
limit_answer = {"is_error": True, "api_error_status": 429, "result": WEEKLY}
plan = {"structured_output": {"plan": [{"issue": 1, "priority": "P2", "model": "sonnet", "effort": "low"},
                                       {"issue": 2, "priority": "P2", "model": "sonnet", "effort": "low"}], "filed": []}}
fixed = {"structured_output": {"fixed": True, "summary": "s"}}
fresh()
answers[:] = [limit_answer]
check("a run stopped by the limit fails and tells", watch.fix_run("t") is False and len(sent) == 2)
check("and doesn't count for the day", watch.runs_today() == 0)
fresh()
answers[:] = [plan, fixed, limit_answer]
watch.fix_run("t")
check("a limit in the middle: what's done is kept, the rest waits (no second try on a bigger model)",
      [f[0] for f in watch.pending_release()["fixes"]] == [1] and [d["issue"] for d in watch.deferred()] == [2] and answers == [])
time.sleep(1.1)
fresh()
open(health.BUILDER, "w").write("x")
answers[:] = [plan]
watch.fix_run("t")
check("a builder at work: filed and answered, nothing fixed", [d["issue"] for d in watch.deferred()] == [1, 2] and answers == [])
watch.signed_in = lambda: True
check("and the waiting fixes don't start", watch.retry_deferred() is None and answers == [])
json.dump({"fixes": [[1, "a", "P1"]], "tries": 0, "since": 0}, open(watch.PENDING, "w"))
check("nor a release", watch.retry_release() is None)
fresh()
json.dump({"fixes": [[1, "a", "P1"]], "tries": 2, "since": 0}, open(watch.PENDING, "w"))
answers[:] = [{"is_error": True, "result": EXPIRED}]
check("a release stopped by a sign-out keeps its tries", watch.release(io.StringIO()) is False and watch.pending_release()["tries"] == 2)
sent.clear()
answers[:] = [{"structured_output": {"released": False, "note": "n"}}]
watch.release(io.StringIO())
check("a release given up is told", not watch.pending_release() and any("given up" in t for _, t in sent))
# issues a chat has taken
time.sleep(1.1)
fresh()
json.dump([1], open(watch.TAKEN, "w"))
p1 = {"structured_output": {"plan": [{"issue": 1, "priority": "P1", "model": "opus", "effort": "low"},
                                     {"issue": 2, "priority": "P1", "model": "opus", "effort": "low"}], "filed": []}}
answers[:] = [p1, fixed]
watch.fix_run("t")
check("a taken issue isn't fixed again, another one is, and nothing is released",
      [f[0] for f in watch.pending_release()["fixes"]] == [2] and answers == [] and watch.retry_release() is None)
check("triage is told to leave it out", "#1" in watch.waiting_text() and "#2" in watch.waiting_text())
json.dump([{"issue": 1}], open(watch.DEFERRED, "w"))
check("nor from the list of fixes that waited", watch.deferred() == [] and watch.retry_deferred() is None)
os.remove(watch.TAKEN)
answers[:] = [{"structured_output": {"released": True, "build": 9}}]
check("once it's released, the rest goes out", watch.retry_release() is True and not watch.pending_release())
check("no notice names a channel players read", not any("#general" in t for _, t in sent))
print("PASS" if not bad else f"{bad} FAILED")
sys.exit(1 if bad else 0)
