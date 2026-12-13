# Live test of Cloud Code Friends.js with throwaway accounts (made here, deleted at the end).
import json, random, string, sys, urllib.request, urllib.error
P = "d7019489-b051-499c-90f2-e94fc6c4f271"
AUTH = "https://player-auth.services.api.unity.com/v1"
def req(method, url, body=None, token=None):
    h = {"Content-Type": "application/json", "ProjectId": P, "UnityEnvironment": "production"}
    if token: h["Authorization"] = "Bearer " + token
    r = urllib.request.Request(url, data=json.dumps(body).encode() if body is not None else None, method=method, headers=h)
    try:
        with urllib.request.urlopen(r, timeout=40) as f:
            t = f.read().decode(); return json.loads(t) if t else {}
    except urllib.error.HTTPError as e:
        return {"_error": e.code, "_body": e.read().decode()[:300]}
def pw(): return "Tt1!" + "".join(random.choice(string.ascii_letters + string.digits) for _ in range(12))
def account(prefix):
    user = prefix + "".join(random.choice(string.ascii_lowercase) for _ in range(6))
    a = req("POST", AUTH + "/authentication/usernamepassword/sign-up", {"username": user, "password": pw()})
    return {"user": user, "token": a["idToken"], "id": a["userId"]} if "idToken" in a else sys.exit("sign-up failed " + str(a))
def guest():
    a = req("POST", AUTH + "/authentication/anonymous", {})
    return {"user": "", "token": a["idToken"], "id": a["userId"]}
def F(who, params):
    r = req("POST", "https://cloud-code.services.api.unity.com/v1/projects/%s/scripts/Friends" % P, {"params": params}, who["token"])
    return r.get("output", r)
def me(who, name, **kw):
    d = {"name": name}; d.update(kw)
    if who["user"] and "user" not in d: d["user"] = who["user"]
    return F(who, {"action": "me", "me": json.dumps(d)})
fails = 0
def ok(c, m):
    global fails
    print(("ok   " if c else "FAIL ") + m)
    if not c: fails += 1
A, B, G = account("pbtesta"), account("pbtestb"), guest()
try:
    me(A, "Test Ann"); me(B, "Test Bob"); me(G, "Test Guest")
    r = F(A, {"action": "request", "user": B["user"]})
    ok(r.get("said") == "" and len(r["outgoing"]) == 1, "request by username " + str(r.get("said")))
    r = me(B, "Test Bob"); ok(len(r["incoming"]) == 1 and r["incoming"][0]["name"] == "Test Ann", "Bob sees the request")
    r = F(B, {"action": "accept", "to": A["id"]}); ok(len(r["friends"]) == 1 and r["friends"][0]["online"], "accepted, Ann online")
    me(A, "Test Ann", room="ZZTEST", roomname="Ann's test room")
    r = me(B, "Test Bob"); ok(r["friends"][0]["room"] == "ZZTEST", "room code shown to a friend")
    r = F(A, {"action": "invite", "to": B["id"], "code": "ZZTEST", "roomname": "Ann's test room"}); ok(r.get("said") == "", "invite sent")
    r = me(B, "Test Bob"); ok(len(r["inbox"]) == 1 and r["inbox"][0]["code"] == "ZZTEST", "invite received")
    r = me(G, "Test Guest", waiting="1"); 
    r = me(A, "Test Ann", waiting="1"); ok(any(w["id"] == G["id"] for w in r["waiting"]), "waiting list sees the guest")
    r = F(G, {"action": "request", "to": A["id"]}); ok("account" in r.get("said", ""), "guest refused: " + r.get("said", ""))
    r = F(B, {"action": "profile", "to": A["id"]}); p = r.get("profile", {})
    ok(p.get("name") == "Test Ann" and p.get("relation") == "friend" and p.get("stats") is not None, "profile " + json.dumps(p)[:160])
    r = F(B, {"action": "remove", "to": A["id"]}); ok(len(r["friends"]) == 0, "removed")
finally:
    for w in (A, B, G):
        me(w, "x", waiting="0")
        d = req("POST", "https://cloud-code.services.api.unity.com/v1/projects/%s/scripts/DeleteMyData" % P, {"params": {}}, w["token"])
        x = req("DELETE", AUTH + "/users/" + w["id"], None, w["token"])
        print("cleanup", w["id"][:8], "data", "ok" if "_error" not in d else d, "account", "ok" if "_error" not in x else x)
print("all passed" if fails == 0 else str(fails) + " FAILED")
