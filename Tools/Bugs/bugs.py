"""Protobot's bug inbox: bug reports (the app's Report a bug -> #app-bug-reports, posts in the #bugs and #help forums, and
players' messages in #general)
and feature requests (the #ideas forum) become GitHub issues with a priority, and fixed issues are closed with the build
that fixed them.

Private data never goes to GitHub: reports (their text, logs, builds, screenshots, who sent them) are saved only on this
computer in C:/Dev/ProtobotRebuiltV2/Bug Reports. The public issue is a summary written for it (what goes wrong, where,
which version), never the player's name, id, own words or files.

  python -I Tools/Bugs/bugs.py fetch          new reports since the last fetch -> Bug Reports/Inbox/<folder> (prints them)
  python -I Tools/Bugs/bugs.py labels         makes sure the labels exist on GitHub
  python -I Tools/Bugs/bugs.py issue FOLDER --priority P0|P1|P2|P3 --title "..." --body-file FILE [--idea]
                                              opens the issue, links it to the report, tells the forum thread
  python -I Tools/Bugs/bugs.py same FOLDER ISSUE --body-file FILE
                                              a report of a known issue: adds a comment to it and links it
  (issue/same answer the thread once (never twice in one thread); --quiet files it without answering at all)
  python -I Tools/Bugs/bugs.py answer FOLDER --body-file FILE
                                              answers a question as Proto Bot (a #help post's thread). #general folders:
                                              issue/same file them without posting anything, and answer refuses (the
                                              owner's rule: Proto Bot only replies in the forums).
  python -I Tools/Bugs/bugs.py skip FOLDER --why "..."      not a bug (spam, a question): marked done, no issue
  python -I Tools/Bugs/bugs.py take ISSUE...  a chat fixes these: the watcher leaves them alone and releases nothing until
                                              "fixed" (their release) or "untake ISSUE..." (given back)
  python -I Tools/Bugs/bugs.py unlabeled      requests sent from the app (Help > Request a part, Suggest a feature)
  python -I Tools/Bugs/bugs.py label ISSUE --priority Pn [--idea]      puts one of those on the list (no comment)
  python -I Tools/Bugs/bugs.py list           open bugs and ideas, most urgent first (P0 oldest first)
  python -I Tools/Bugs/bugs.py fixed ISSUE --build N [--note "..."]
                                              closes it as fixed in build N and tells the forum threads that reported it

Priorities (labels):
  P0  blocking: a crash, lost or broken builds, can't open/save, can't finish a robot, can't play or go online
  P1  major: a tool or feature doesn't work right and there's no easy way round it
  P2  minor: annoying or looks wrong, with a way round it
  P3  can wait: polish, ideas and feature requests (with --idea it's labelled "idea", not "bug")
"""
import datetime
import io
import json
import os
import subprocess
import sys
import urllib.error
import urllib.request
import zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "Discord"))
import discord_api as D  # noqa: E402

REPO = "Cranezz/Protobot-Rebuilt"
ROOT = "C:/Dev/ProtobotRebuiltV2/Bug Reports"
INBOX = os.path.join(ROOT, "Inbox")
STATE = os.path.join(ROOT, "state.json")

PRIORITIES = {
    "P0": ("priority: P0 blocking", "b60205", "Crashes, lost builds, can't save/open, can't finish a robot or play: fixed first"),
    "P1": ("priority: P1 major", "d93f0b", "A tool or feature doesn't work right and there's no easy way round it"),
    "P2": ("priority: P2 minor", "fbca04", "Annoying or looks wrong, with a way round it"),
    "P3": ("priority: P3 can wait", "c2e0c6", "Polish, ideas and feature requests"),
}
OTHER_LABELS = {
    "bug": ("d73a4a", "Something doesn't work"),
    "idea": ("a2eeef", "A new feature or an improvement"),
    "from app": ("ededed", "Reported with Report a bug in the app"),
    "from Discord": ("5865f2", "Reported in the #bugs forum"),
}


# ------------------------------------------------------------------ state

def load_state():
    if os.path.exists(STATE):
        return json.load(open(STATE, encoding="utf-8"))
    return {"app_after": None, "threads": {}, "reports": {}, "issues": {}}


def save_state(s):
    os.makedirs(ROOT, exist_ok=True)
    tmp = STATE + ".tmp"
    json.dump(s, open(tmp, "w", encoding="utf-8"), indent=1)
    os.replace(tmp, STATE)


def server():
    return json.load(open(D.STATE_FILE, encoding="utf-8"))


# ------------------------------------------------------------------ GitHub

def gh_token():
    out = subprocess.run(["git", "credential", "fill"], input="protocol=https\nhost=github.com\n\n", capture_output=True, text=True,
                         creationflags=subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0)
    for line in out.stdout.splitlines():
        if line.startswith("password="):
            return line[len("password="):]
    sys.exit("No GitHub sign-in in git's credential manager (the token is never printed).")


def gh(method, path, body=None):
    req = urllib.request.Request("https://api.github.com" + path, method=method,
                                 data=json.dumps(body).encode() if body is not None else None,
                                 headers={"Authorization": "Bearer " + gh_token(), "Accept": "application/vnd.github+json",
                                          "User-Agent": "protobot-bugs", "Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=60) as r:
            data = r.read()
            return json.loads(data) if data else None
    except urllib.error.HTTPError as e:
        raise RuntimeError(f"GitHub {method} {path}: {e.code} {e.read().decode(errors='replace')[:300]}")


def ensure_labels():
    have = {l["name"] for l in gh("GET", f"/repos/{REPO}/labels?per_page=100")}
    wanted = {name: (color, about) for name, color, about in PRIORITIES.values()}
    wanted.update(OTHER_LABELS)
    for name, (color, about) in wanted.items():
        if name not in have:
            gh("POST", f"/repos/{REPO}/labels", {"name": name, "color": color, "description": about})
            print("label made:", name)


# ------------------------------------------------------------------ Discord -> Inbox

def stamp(iso):
    return datetime.datetime.fromisoformat(iso.replace("Z", "+00:00")).astimezone().strftime("%Y-%m-%d %H%M")


def download(url):
    req = urllib.request.Request(url, headers={"User-Agent": "DiscordBot (protobot-bugs, 1.0)"})
    with urllib.request.urlopen(req) as r:
        return r.read()


def save_report(source, key, when, text, attachments, extra):
    folder = os.path.join(INBOX, f"{stamp(when)} {source} {key}")
    os.makedirs(folder, exist_ok=True)
    files = []
    for a in attachments:
        name = os.path.basename(a["filename"])
        data = download(a["url"])
        open(os.path.join(folder, name), "wb").write(data)
        files.append(name)
        if name.lower().endswith(".zip"):
            try:
                zipfile.ZipFile(io.BytesIO(data)).extractall(os.path.join(folder, os.path.splitext(name)[0]))
            except zipfile.BadZipFile:
                pass
    meta = {"source": source, "key": key, "when": when, "files": files, "status": "new", **extra}
    open(os.path.join(folder, "message.txt"), "w", encoding="utf-8").write(text)
    json.dump(meta, open(os.path.join(folder, "meta.json"), "w", encoding="utf-8"), indent=1)
    return folder


# The Discord forums read for reports, by kind: "bugs" (#bugs), "help" (#help: questions, and bugs found asking), "ideas"
# (#ideas: feature requests, filed as ideas and never fixed by the watcher).
# "parts" (#part-requests, since 2026-12-26): filed as ideas too.
FORUM_NAMES = {"bugs": "bugs", "help": "help", "ideas": "ideas", "parts": "parts"}


def FORUMS(s):
    return [(kind, s["channels"][kind]) for kind in FORUM_NAMES if s["channels"].get(kind)]


def fetch():
    st, s = load_state(), server()
    me = D.call("GET", "/users/@me")["id"]
    new, updated = [], []
    # The app's reports (one message each, with the report zip).
    channel = s["channels"]["app_bugs"]
    after = st.get("app_after")
    while True:
        page = D.call("GET", f"/channels/{channel}/messages?limit=100" + (f"&after={after}" if after else ""))
        if not page:
            break
        for m in sorted(page, key=lambda x: int(x["id"])):
            after = m["id"]
            if m["author"].get("id") == me:
                continue
            folder = save_report("app", m["id"], m["timestamp"], m.get("content") or "", m.get("attachments", []),
                                 {"channel": channel, "message": m["id"]})
            st["reports"][m["id"]] = folder
            new.append(folder)
        if len(page) < 100:
            break
    st["app_after"] = after
    # #general (the owner's ask, 2026-12-19: players report bugs and ask for help in the chat too): the new messages since
    # the last fetch, from players (not the bot, not the server's owner), as one folder with the chat just before them for
    # context. Bugs and ideas in it are filed, but nothing is posted there.
    general = s["channels"].get("general")
    if general:
        owner = D.call("GET", f"/guilds/{s['guild']}").get("owner_id")
        gafter = st.get("general_after")
        if gafter is None:   # the first fetch only starts here: old chat isn't answered
            last = D.call("GET", f"/channels/{general}/messages?limit=1")
            st["general_after"] = last[0]["id"] if last else "0"
        else:
            msgs = sorted(D.call("GET", f"/channels/{general}/messages?limit=100&after={gafter}"), key=lambda x: int(x["id"]))
            players = [m for m in msgs if m["author"].get("id") not in (me, owner) and not m["author"].get("bot")]
            if players:
                before = sorted(D.call("GET", f"/channels/{general}/messages?limit=15&before={msgs[0]['id']}"), key=lambda x: int(x["id"]))
                def line(m, mark=""):
                    who = "OWNER" if m["author"].get("id") == owner else "Proto Bot" if m["author"].get("id") == me else m["author"].get("username", "?")
                    ref = (m.get("message_reference") or {}).get("message_id")
                    files = " ".join("[file: " + a["filename"] + "]" for a in m.get("attachments", []))
                    return f"{mark}[{m['timestamp'][:16]}] id {m['id']}{' (reply to ' + ref + ')' if ref else ''} {who}: {m.get('content') or ''} {files}".rstrip()
                text = ("Channel: #general (chat). Lines marked > are new; the rest is the chat just before, for context.\n\n"
                        + "\n".join(line(m) for m in before) + "\n" + "\n".join(line(m, "> ") for m in msgs))
                folder = save_report("general", msgs[-1]["id"], msgs[-1]["timestamp"], text,
                                     [a for m in players for a in m.get("attachments", [])],
                                     {"channel": general, "messages": [m["id"] for m in players], "forum": "general"})
                st["reports"]["general " + msgs[-1]["id"]] = folder
                new.append(folder)
            if msgs:
                st["general_after"] = msgs[-1]["id"]
    # The forums: #bugs, #help and #ideas (feature requests). A post is a report; later messages in it are added to it.
    active = D.call("GET", f"/guilds/{s['guild']}/threads/active")["threads"]
    threads = []
    for kind, forum in FORUMS(s):
        found = [t for t in active if t.get("parent_id") == forum]
        found += D.call("GET", f"/channels/{forum}/threads/archived/public?limit=50").get("threads", [])
        threads += [(kind, t) for t in found]
    for kind, t in threads:
        if t.get("owner_id") == me:
            continue   # the bot's own pinned guide
        tid = t["id"]
        seen = st["threads"].get(tid)
        messages = D.call("GET", f"/channels/{tid}/messages?limit=100" + (f"&after={seen}" if seen else ""))
        messages = sorted([m for m in messages if m["author"].get("id") != me], key=lambda x: int(x["id"]))
        if not messages:
            continue
        text = "\n\n".join(f"[{m['timestamp'][:16]}] {m.get('content') or ''}" for m in messages)
        attachments = [a for m in messages for a in m.get("attachments", [])]
        if seen is None:
            folder = save_report("discord", tid, t.get("thread_metadata", {}).get("create_timestamp") or messages[0]["timestamp"],
                                 f"Forum: #{FORUM_NAMES[kind]}\nTitle: {t.get('name', '')}\n\n{text}", attachments,
                                 {"thread": tid, "title": t.get("name", ""), "forum": kind})
            st["reports"][tid] = folder
            new.append(folder)
        else:
            folder = st["reports"].get(tid)
            if folder and os.path.isdir(folder):
                with open(os.path.join(folder, "message.txt"), "a", encoding="utf-8") as f:
                    f.write("\n\n--- later ---\n" + text)
                for a in attachments:
                    open(os.path.join(folder, os.path.basename(a["filename"])), "wb").write(download(a["url"]))
                updated.append(folder)
        st["threads"][tid] = messages[-1]["id"]
    save_state(st)
    for f in new:
        print("NEW", f)
    for f in updated:
        print("UPDATED", f)
    if not new and not updated:
        print("no new reports")


# ------------------------------------------------------------------ issues

def meta_of(folder):
    m = json.load(open(os.path.join(folder, "meta.json"), encoding="utf-8"))
    m["_folder"] = folder
    return m


def set_meta(folder, **changes):
    m = meta_of(folder)
    m.pop("_folder", None)
    m.update(changes)
    json.dump(m, open(os.path.join(folder, "meta.json"), "w", encoding="utf-8"), indent=1)


QUIET = False   # --quiet: file it without answering the thread (set by main)
REPLY = None    # --reply MESSAGE_ID: a #general folder's answer goes as a reply to that message (set by main)


HOLDING = "passed on to the developer"   # watch.py's holding reply (a post nobody had answered after 2 hours): not an answer


def bot_already_answered(thread):
    """Whether Proto Bot has already posted in this thread (it answers a thread once; the fixed note is the exception).
    The watcher's holding reply doesn't count: the real answer (the issue link) still goes out after it."""
    try:
        me = D.call("GET", "/users/@me")["id"]
        return any(m["author"].get("id") == me and HOLDING not in (m.get("content") or "")
                   for m in D.call("GET", f"/channels/{thread}/messages?limit=100"))
    except Exception:
        return False


def tell_thread(meta, text, final=False):
    # a post in #ideas always asks for something: it's answered even when triage passed --quiet (haiku did once, and a
    # feature request went unanswered)
    if QUIET and not final and meta.get("forum") not in ("ideas", "parts"):
        print("(quiet: no answer in the thread)")
        return
    if meta.get("source") == "general":
        # the owner's rule since 2026-12-26: Proto Bot only replies in the forums. What's said in #general is still filed.
        print("(#general: filed, nothing posted: Proto Bot only replies in the forums)")
        return
    if meta.get("source") == "discord" and meta.get("thread"):
        if not final and bot_already_answered(meta["thread"]):
            print("(already answered in that thread: no second answer)")
            return
        try:
            D.call("POST", f"/channels/{meta['thread']}/messages", {"content": text, "allowed_mentions": {"parse": []}})
        except Exception as e:  # a closed/locked thread: the issue still stands
            print("couldn't post in the thread:", str(e)[:150])
    elif meta.get("source") == "app" and meta.get("message"):
        try:
            D.call("PUT", f"/channels/{meta['channel']}/messages/{meta['message']}/reactions/%E2%9C%85/@me")
        except Exception as e:
            print("couldn't react to the report:", str(e)[:150])


def link(st, number, folder):
    st["issues"].setdefault(str(number), [])
    if folder not in st["issues"][str(number)]:
        st["issues"][str(number)].append(folder)


def issue(folder, priority, title, body_file, idea):
    if priority not in PRIORITIES:
        sys.exit("priority must be P0, P1, P2 or P3")
    meta = meta_of(folder)
    body = open(body_file, encoding="utf-8").read().strip()
    body += f"\n\n---\nPriority **{priority}**. Reported {'in the app' if meta['source'] == 'app' else 'on Discord'} on {meta['when'][:10]}" \
            " (the report itself is kept privately)."
    labels = [PRIORITIES[priority][0], "idea" if idea else "bug", "from app" if meta["source"] == "app" else "from Discord"]
    ensure_labels()
    made = gh("POST", f"/repos/{REPO}/issues", {"title": title, "body": body, "labels": labels})
    st = load_state()
    link(st, made["number"], folder)
    save_state(st)
    set_meta(folder, status="issue", issue=made["number"], priority=priority, **({"issue_reply": REPLY} if REPLY else {}))
    if meta.get("forum") == "parts":
        tell_thread(meta, f"Thanks! It's on the list of parts to add: {made['html_url']}. You'll hear here when it's in Protobot.")
    elif idea:
        tell_thread(meta, f"Thanks for the idea! It's been added to the list of features to add: {made['html_url']}. "
                          "You'll hear here when it's in Protobot.")
    else:
        tell_thread(meta, f"Thanks! This bug is tracked as {made['html_url']} (priority {priority}: {PRIORITIES[priority][0].split(' ', 2)[2]}). "
                          "You'll hear here when it's fixed.")
    print("issue", made["number"], made["html_url"])


def same(folder, number, body_file):
    meta = meta_of(folder)
    body = open(body_file, encoding="utf-8").read().strip()
    gh("POST", f"/repos/{REPO}/issues/{number}/comments", {"body": f"Reported again ({meta['when'][:10]}, {'app' if meta['source'] == 'app' else 'Discord'}): {body}"})
    st = load_state()
    link(st, number, folder)
    save_state(st)
    found = gh("GET", f"/repos/{REPO}/issues/{number}")
    set_meta(folder, status="issue", issue=int(number), **({"issue_reply": REPLY} if REPLY else {}))
    if found.get("state") == "closed":
        tell_thread(meta, f"Thanks! This was {found['html_url']}, already fixed: update Protobot (Help > Check for updates) and try again.")
    elif any(l["name"] == "idea" for l in found.get("labels", [])):
        tell_thread(meta, f"Thanks for the idea! It's already on the list of features to add: {found['html_url']}. "
                          "You'll hear here when it's in Protobot.")
    else:
        tell_thread(meta, f"Thanks! This is already tracked as {found['html_url']}. You'll hear here when it's fixed.")
    print("linked to issue", number)


def answer(folder, body_file):
    """Answers a question in a #help post: the text in body_file, as Proto Bot. Never in #general (the owner's rule since
    2026-12-23: people answer each other there), whatever triage asks for."""
    meta = meta_of(folder)
    if meta.get("source") == "general":
        print("(#general: Proto Bot doesn't answer questions there, the owner's rule: nothing posted)")
        return
    text = open(body_file, encoding="utf-8").read().strip()
    if not text:
        sys.exit("empty answer")
    global QUIET
    QUIET = False
    tell_thread(meta, text[:1900])
    set_meta(folder, status="answered")
    print("answered", folder)


def skip(folder, why):
    set_meta(folder, status="skipped", why=why)
    print("skipped", folder)


def unlabeled():
    """Open issues without a label: Help > Request a part and Suggest a feature in the app open them, and triage labels them."""
    return [i for i in gh("GET", f"/repos/{REPO}/issues?state=open&per_page=100") if "pull_request" not in i and not i["labels"]]


def label(number, priority, idea):
    """Puts such an issue on the list (no comment: GitHub tells its author when it's closed with "Added in build N")."""
    if priority not in PRIORITIES:
        sys.exit("priority must be P0, P1, P2 or P3")
    ensure_labels()
    gh("POST", f"/repos/{REPO}/issues/{number}/labels", {"labels": [PRIORITIES[priority][0], "idea" if idea else "bug", "from app"]})
    print("labelled", number)


def rank(i):
    names = [l["name"] for l in i.get("labels", [])]
    for p, (name, _, _) in PRIORITIES.items():
        if name in names:
            return p
    return "P?"


def list_open():
    issues = []
    page = 1
    while True:
        got = gh("GET", f"/repos/{REPO}/issues?state=open&per_page=100&page={page}")
        issues += [i for i in got if "pull_request" not in i]
        if len(got) < 100:
            break
        page += 1
    issues = [i for i in issues if any(l["name"] in ("bug", "idea") for l in i["labels"])]
    issues.sort(key=lambda i: (rank(i), i["created_at"]))
    for i in issues:
        kind = "idea" if any(l["name"] == "idea" for l in i["labels"]) else "bug"
        print(f"#{i['number']:<4} {rank(i)} {kind:4} {i['created_at'][:10]}  {i['title']}")
    if not issues:
        print("no open bugs or ideas")


def take(numbers, on=True):
    """Issues a chat fixes itself: the watcher leaves them alone and releases nothing until they're released ("fixed") or
    given back ("untake")."""
    path = os.path.join(ROOT, "taken_by_chats.json")
    have = json.load(open(path, encoding="utf-8")) if os.path.exists(path) else []
    numbers = [int(n) for n in numbers]
    have = sorted(set(have) | set(numbers)) if on else [n for n in have if n not in numbers]
    json.dump(have, open(path, "w", encoding="utf-8"))
    return have


UPDATES = " Protobot updates itself on Windows (Help > Check for updates); on a Mac it does too from build 218 on (download that one by hand once)."


def fixed(number, build, note):
    idea = any(l["name"] == "idea" for l in gh("GET", f"/repos/{REPO}/issues/{number}").get("labels", []))
    text = f"{'Added' if idea else 'Fixed'} in build {build}." + (f" {note}" if note else "") + UPDATES
    gh("POST", f"/repos/{REPO}/issues/{number}/comments", {"body": text})
    gh("PATCH", f"/repos/{REPO}/issues/{number}", {"state": "closed", "state_reason": "completed"})
    st = load_state()
    for folder in st["issues"].get(str(number), []):
        if os.path.isdir(folder):
            meta = meta_of(folder)
            set_meta(folder, status="fixed", fixed_in=build)
            global REPLY
            REPLY = meta.get("issue_reply")
            if meta.get("source") in ("discord", "general"):
                tell_thread(meta, f"Added in build {build}!{UPDATES} Thanks for the idea."
                            if idea else f"Fixed in build {build}!{UPDATES} Thanks for reporting it.",
                            final=True)
    take([number], False)
    print("closed", number)


def main():
    a = sys.argv[1:]
    if not a:
        sys.exit(__doc__)
    opt = lambda name, default=None: a[a.index(name) + 1] if name in a else default
    cmd = a[0]
    global QUIET
    QUIET = "--quiet" in a
    global REPLY
    REPLY = opt("--reply")
    if cmd == "fetch":
        fetch()
    elif cmd == "labels":
        ensure_labels()
    elif cmd == "issue":
        issue(a[1], opt("--priority"), opt("--title"), opt("--body-file"), "--idea" in a)
    elif cmd == "same":
        same(a[1], a[2], opt("--body-file"))
    elif cmd == "answer":
        answer(a[1], opt("--body-file"))
    elif cmd == "skip":
        skip(a[1], opt("--why", ""))
    elif cmd in ("take", "untake"):
        print("taken by chats:", take(a[1:], cmd == "take") or "nothing")
    elif cmd == "unlabeled":
        for i in unlabeled():
            print(f"#{i['number']}  {i['title']}\n{(i['body'] or '')[:1500]}\n")
    elif cmd == "label":
        label(a[1], opt("--priority"), "--idea" in a)
    elif cmd == "list":
        list_open()
    elif cmd == "fixed":
        fixed(a[1], opt("--build"), opt("--note", ""))
    else:
        sys.exit(__doc__)


if __name__ == "__main__":
    main()
