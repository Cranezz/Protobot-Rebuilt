"""How much each robot body in a replay (.pbr) moves relative to the robot's biggest body (the chassis), frame to frame:
python -I Tools/AgentTesting/replay_jitter.py Temp/top.pbr [scale]. A rigid part should stay put in the chassis' frame;
a wheel turns about its axle (its middle stays put). Prints, per body: the parts on it, how far its middle wanders in the
chassis' frame (spread and the largest frame-to-frame jump), and its turn relative to the chassis per frame."""
import base64, gzip, io, json, math, struct, sys

path = sys.argv[1]
scale = float(sys.argv[2]) if len(sys.argv) > 2 else 100.0
raw = open(path, "rb").read()
try: d = json.loads(gzip.decompress(raw))
except Exception: d = json.loads(raw)
objs, frames = d["objects"], d["frames"]
r = io.BytesIO(gzip.decompress(base64.b64decode(d["data"])))
n = len(objs)
cur = [None] * n; exists = [False] * n; out = []
for f in range(frames):
    for i in range(n):
        if not exists[i] and objs[i]["spawn"] != f: continue
        b = r.read(1)
        flag = b[0] if b else 0
        if flag == 1:
            q = struct.unpack("<7h", r.read(14))
            p = [q[0] / scale, q[1] / scale, q[2] / scale]
            rot = [q[3] / 32767, q[4] / 32767, q[5] / 32767, q[6] / 32767]
            m = math.sqrt(sum(x * x for x in rot)) or 1
            cur[i] = (p, [x / m for x in rot]); exists[i] = True
        elif flag == 2:
            cur[i] = None; exists[i] = False
    out.append(list(cur))

def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return [aw*bx + ax*bw + ay*bz - az*by, aw*by - ax*bz + ay*bw + az*bx, aw*bz + ax*by - ay*bx + az*bw, aw*bw - ax*bx - ay*by - az*bz]
def qinv(a): return [-a[0], -a[1], -a[2], a[3]]
def rot(q, v):
    p = qmul(qmul(q, [v[0], v[1], v[2], 0]), qinv(q)); return p[:3]
def angle(q): return 2 * math.degrees(math.acos(min(1, abs(q[3]))))

robot = [i for i, o in enumerate(objs) if o.get("robot")]
chassis = max(robot, key=lambda i: len(objs[i]["proxies"]))
print("frames", frames, "bodies", n, "robot bodies", len(robot), "chassis", chassis, len(objs[chassis]["proxies"]), "pieces")
rows = []
for i in robot:
    if i == chassis: continue
    rel = []
    for f in range(frames):
        a, b = out[f][chassis], out[f][i]
        if a is None or b is None: rel.append(None); continue
        inv = qinv(a[1])
        p = rot(inv, [b[0][k] - a[0][k] for k in range(3)])
        q = qmul(inv, b[1])
        rel.append((p, q))
    pts = [x for x in rel if x]
    if len(pts) < 3: continue
    mean = [sum(x[0][k] for x in pts) / len(pts) for k in range(3)]
    spread = max(math.dist(x[0], mean) for x in pts)
    jump = max((math.dist(rel[f][0], rel[f - 1][0]) for f in range(1, frames) if rel[f] and rel[f - 1]), default=0)
    turns = [angle(qmul(qinv(rel[f - 1][1]), rel[f][1])) for f in range(1, frames) if rel[f] and rel[f - 1]]
    meshes = sorted(set(p["mesh"] for p in objs[i]["proxies"]))
    rows.append((spread, jump, max(turns) if turns else 0, sum(turns) / len(turns) if turns else 0, i, len(objs[i]["proxies"]), ", ".join(meshes)[:90]))
rows.sort(reverse=True)
print("spread(in) jump(in) maxturn/frame(deg) meanturn  body pieces  parts")
for s, j, mt, at, i, c, m in rows[:40]:
    print("%7.3f %7.3f %8.1f %8.1f   %3d %4d  %s" % (s, j, mt, at, i, c, m))

# The wobble: how far each body's turn on the chassis strays from one spin about a fixed axle (degrees).
def axis_angle(q):
    w = max(-1, min(1, q[3])); ang = 2 * math.degrees(math.acos(w)); s = math.sqrt(max(1e-12, 1 - w * w))
    return ang, [q[0] / s, q[1] / s, q[2] / s]
if len(sys.argv) > 3:
    for i in [int(x) for x in sys.argv[3].split(",")]:
        rels = []
        for f in range(frames):
            a, b = out[f][chassis], out[f][i]
            rels.append(qmul(qinv(a[1]), b[1]))
        axle = [0, 0, 0]
        for f in range(1, frames):
            d = qmul(rels[f], qinv(rels[f - 1]))
            if d[3] < 0: d = [-x for x in d]
            ang, ax = axis_angle(d)
            if ang < 1: continue
            if sum(axle[k] * ax[k] for k in range(3)) < 0: ax = [-x for x in ax]
            axle = [axle[k] + ax[k] * ang for k in range(3)]
        m = math.sqrt(sum(x * x for x in axle)); axle = [x / m for x in axle]
        # tilt: the angle between the body's own axle direction (as at frame 0) and where it points at frame f
        start_local = rot(qinv(rels[0]), axle)
        tilts = [math.degrees(math.acos(max(-1, min(1, sum(rot(rels[f], start_local)[k] * axle[k] for k in range(3)))))) for f in range(frames)]
        tilts.sort()
        print("body", i, "tilt off its axle: median %.1f  90%% %.1f  max %.1f deg" % (tilts[len(tilts) // 2], tilts[int(len(tilts) * 0.9)], tilts[-1]))
