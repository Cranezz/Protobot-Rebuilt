"""How the bug watcher tells the owner that it can't work (Quality director's order, 2026-12-26: it was signed out from
December 24 to 26, and stopped by the weekly limit on December 9, and nobody knew).

A notice is a Windows notification (it never takes the focus) and a private message from Proto Bot to the server's owner;
when Discord refuses that, a line in the staff's #mod-log. Never #general, never a forum. It says what stopped, how many reports
wait and the one thing to do; nothing about players. Everything is kept in Bug Reports/health.json, which also tells the
Coordinator when the watcher last checked (a watcher that died can't send a notice).

    python -I Tools/Bugs/health.py            what it knows now
    python -I Tools/Bugs/health.py --test     sends one test notice to the owner
"""
import base64
import datetime
import json
import os
import re
import subprocess
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "Discord"))
import discord_api as D  # noqa: E402

ROOT = "C:/Dev/ProtobotRebuiltV2/Bug Reports"
FILE = os.path.join(ROOT, "health.json")
BUILDER = os.path.join(ROOT, "builder at work.txt")   # a chat working on the app makes it, and removes it when it's done
BUILDER_MAX = 12 * 3600   # an older one was forgotten
DAY = 86400
SIGN_IN = "To fix it, open a terminal and type: claude auth login"
_health = None


def load():
    global _health
    if _health is None:
        try:
            _health = json.load(open(FILE, encoding="utf-8"))
        except Exception:
            _health = {}
        for k, v in (("state", "ok"), ("notified", {}), ("fails", 0), ("waiting", 0), ("limit_until", 0)):
            _health.setdefault(k, v)
    return _health


def save():
    h = load()
    os.makedirs(ROOT, exist_ok=True)
    tmp = FILE + ".tmp"
    json.dump(h, open(tmp, "w", encoding="utf-8"), indent=1)
    os.replace(tmp, FILE)


# ------------------------------------------------------------------ telling the owner

TOAST = r"""
$null = [Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime]
$x = [Windows.UI.Notifications.ToastNotificationManager]::GetTemplateContent([Windows.UI.Notifications.ToastTemplateType]::ToastText02)
$t = $x.GetElementsByTagName('text')
$null = $t.Item(0).AppendChild($x.CreateTextNode($env:PB_TITLE))
$null = $t.Item(1).AppendChild($x.CreateTextNode($env:PB_TEXT))
$id = '{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}\WindowsPowerShell\v1.0\powershell.exe'
[Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier($id).Show([Windows.UI.Notifications.ToastNotification]::new($x))
"""


def toast(title, text):
    code = base64.b64encode(TOAST.encode("utf-16-le")).decode()
    r = subprocess.run(["powershell", "-NoProfile", "-NonInteractive", "-EncodedCommand", code], capture_output=True, text=True,
                       timeout=60, env=dict(os.environ, PB_TITLE=title, PB_TEXT=text),
                       creationflags=subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0)
    if r.returncode != 0:
        raise RuntimeError("the notification failed: " + r.stderr[-200:])


def message_owner(text):
    """A private message to the server's owner; in #mod-log (staff only) when Discord refuses it. Says which."""
    s = json.load(open(D.STATE_FILE, encoding="utf-8"))
    body = {"content": text, "allowed_mentions": {"parse": []}}
    try:
        owner = D.call("GET", f"/guilds/{s['guild']}")["owner_id"]
        dm = D.call("POST", "/users/@me/channels", {"recipient_id": owner})
        D.call("POST", f"/channels/{dm['id']}/messages", body)
        return "private message"
    except Exception:
        D.call("POST", f"/channels/{s['channels']['mod_log']}/messages", body)
        return "#mod-log"


def tell(text, log=print, discord=True):
    sent = []
    for name, send in (("notification", lambda: toast("Protobot bug watcher", text)),
                       ("discord", (lambda: message_owner("**Protobot bug watcher:** " + text)) if discord else None)):
        if send is None:
            continue
        try:
            sent.append(send() or name)
        except Exception as e:
            log(f"couldn't tell the owner ({name}): " + str(e)[:200])
    log("told the owner (" + (", ".join(sent) or "nothing got through") + "): " + text)
    return bool(sent)


# ------------------------------------------------------------------ what went wrong

def why(result, status=None):
    """The reason a run failed, from its own answer: "limit", "signin" or "failed"."""
    t = (result or "").lower()
    if re.search(r"hit your .{0,30}limit|usage limit|out of usage credits", t):
        return "limit"
    if status == 401 or re.search(r"failed to authenticate|auth login|/login|not logged in|invalid api key", t):
        return "signin"
    return "failed"


MONTHS = "jan feb mar apr may jun jul aug sep oct nov dec".split()


def reset_time(text, now=None):
    """When a usage limit ends ("resets 9am", "resets Dec 10, 9:30pm": this computer's time). An hour from now when it can't be read."""
    now = time.time() if now is None else now
    m = re.search(r"resets\s+(?:at\s+)?(?:([a-z]{3})[a-z]*\s+(\d{1,2}),?\s+(?:at\s+)?)?(\d{1,2})(?::(\d\d))?\s*(am|pm)", (text or "").lower())
    if not m or (m.group(1) and m.group(1) not in MONTHS):
        return now + 3600
    d = datetime.datetime.fromtimestamp(now)
    hour = int(m.group(3)) % 12 + (12 if m.group(5) == "pm" else 0)
    try:
        at = d.replace(hour=hour, minute=int(m.group(4) or 0), second=0, microsecond=0)
        if m.group(1):
            at = at.replace(month=MONTHS.index(m.group(1)) + 1, day=int(m.group(2)))
            if at < d - datetime.timedelta(days=30):
                at = at.replace(year=at.year + 1)
        elif at <= d:
            at += datetime.timedelta(days=1)
    except ValueError:
        return now + 3600
    t = at.timestamp() + 120   # (two minutes after, so the first try isn't too early)
    return t if now < t < now + 9 * DAY else now + 3600


def reports(n):
    return "No reports are waiting." if not n else "1 report is waiting." if n == 1 else f"{n} reports are waiting."


def trouble(kind, text, log=print, now=None, again=DAY, discord=True, key=None):
    """Tells the owner once, and again after `again` seconds while it lasts (key: once for this one, e.g. one limit)."""
    h, now = load(), time.time() if now is None else now
    last = h["notified"].get(kind)
    if kind in ("signin", "limit", "failed"):
        h["state"] = kind
        h.setdefault("since", now)
    due = last is None or (last.get("key") != key if key is not None else now - last["at"] >= again)
    if due and tell(text, log, discord):
        h["notified"][kind] = {"at": now, "key": key}
    save()
    return due


def limit(result, waiting, log=print, now=None):
    h = load()
    until = reset_time(result, now)
    if h["state"] == "limit" and abs(h["limit_until"] - until) < 7200:
        until = max(until, h["limit_until"])
    h["limit_until"] = until
    at = datetime.datetime.fromtimestamp(until).strftime("%A %I:%M %p").replace(" 0", " ")
    trouble("limit", f"the Claude usage limit is reached, so it can't work until {at}. {reports(waiting)} "
                     "It goes on by itself then.", log, now, key=round(until / 7200))


def signed_out(waiting, log=print, now=None):
    trouble("signin", f"Claude Code is signed out, so it can't work on reports. {reports(waiting)} {SIGN_IN}", log, now)


def failed(waiting, log=print, now=None):
    h = load()
    h["fails"] += 1
    if h["fails"] >= 2:
        trouble("failed", f"its last {h['fails']} runs failed. {reports(waiting)} Ask the Coordinator chat to look at it.", log, now)
    save()


def working(log=print):
    """A run worked, or the sign-in is back: say so once if the owner was told it had stopped."""
    h = load()
    told = h["state"] != "ok" and h["state"] in h["notified"]
    waited = h["waiting"]
    h.update(state="ok", fails=0, limit_until=0)
    h.pop("since", None)
    for k in ("signin", "limit", "failed"):
        h["notified"].pop(k, None)
    save()
    if told:
        tell("it's working again." + (f" {reports(waited)[:-1].replace('is waiting', 'was waiting').replace('are waiting', 'were waiting')}: it starts on "
                                      + ("it" if waited == 1 else "them") + " now." if waited else ""), log)
    return told


def at_limit(now=None):
    return (time.time() if now is None else now) < load()["limit_until"]


def builder_working(log=print, now=None):
    """Whether a chat is working on the app (its file is there): the watcher then files and answers, but fixes and releases nothing."""
    try:
        age = (time.time() if now is None else now) - os.path.getmtime(BUILDER)
    except OSError:
        return False
    if age <= BUILDER_MAX:
        return True
    trouble("builder", "a chat marked itself as working on the app over 12 hours ago and never finished. Bug fixes go on "
                       "now. Ask the Coordinator chat to check it.", log, now)
    return False


def checked(waiting, now=None):
    h = load()
    h.update(checked=time.time() if now is None else now, waiting=waiting)
    h["checked_at"] = datetime.datetime.fromtimestamp(h["checked"]).strftime("%Y-%m-%d %H:%M:%S")
    h.pop("discord_down", None)
    h["notified"].pop("discord", None)
    save()


def discord_down(log=print, now=None):
    h, now = load(), time.time() if now is None else now
    since = h.setdefault("discord_down", now)
    if now - since >= 3600:
        trouble("discord", "Discord can't be reached for over an hour, so new reports aren't seen. Check the internet connection.",
                log, now, discord=False)
    save()


def held(waiting_fixes, blocked, log=print, now=None):
    """Fixes that waited a day because the project has uncommitted changes (or a builder is on it)."""
    h, now = load(), time.time() if now is None else now
    if not waiting_fixes or not blocked:
        h.pop("held_since", None)
        h["notified"].pop("held", None)
    elif now - h.setdefault("held_since", now) >= DAY:
        trouble("held", f"{waiting_fixes} bug fix{'es have' if waiting_fixes != 1 else ' has'} waited a day because a chat's "
                        "work on the app isn't finished or released yet. Ask the Coordinator chat about it.", log, now)
    save()


if __name__ == "__main__":
    if "--test" in sys.argv:
        tell("this is a test. You'll get a message like this when it can't work on reports.")
    else:
        print(json.dumps(load(), indent=1))
