"""Checks the release rhythm of watch.py without Discord, Claude or a release: python -I Tools/Bugs/test_rhythm.py"""
import os
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import watch  # noqa: E402

DAY = 86400
now = time.time()
cases = [
    ("nothing waiting", {}, False),
    ("one P2, just now", {"fixes": [[1, "a", "P2"]], "tries": 0, "since": now}, False),
    ("one P2, 5 days", {"fixes": [[1, "a", "P2"]], "tries": 0, "since": now - 5 * DAY}, False),
    ("one P2, 6 days", {"fixes": [[1, "a", "P2"]], "tries": 0, "since": now - 6 * DAY - 5}, True),
    ("P1 now", {"fixes": [[1, "a", "P1"]], "tries": 0, "since": now}, True),
    ("P0 now", {"fixes": [[2, "b", "P0"]], "tries": 0, "since": now}, True),
    ("P2 waiting plus a new P1", {"fixes": [[1, "a", "P2"], [3, "c", "P1"]], "tries": 0, "since": now - DAY}, True),
    ("P2 whose release failed once", {"fixes": [[1, "a", "P2"]], "tries": 1, "since": now}, True),
    ("old entry without priority", {"fixes": [[1, "a"]], "tries": 0, "since": now}, True),
    ("no start time", {"fixes": [[1, "a", "P2"]], "tries": 0}, True),
]
bad = 0
for name, p, want in cases:
    got = watch.release_due(p)
    print(("ok   " if got == want else "FAIL ") + name, "->", got)
    bad += got != want

# fix_items with a fake Claude and a fake release (temp files only)
import io
import tempfile
watch.PENDING = os.path.join(tempfile.mkdtemp(), "pending.json")
watch.log = lambda text: print("     log:", text)
watch.claude = lambda stage, text, model, effort, out: {"fixed": True, "summary": "fixed " + stage}
released = []
watch.release = lambda out: released.append([f[0] for f in watch.pending_release()["fixes"]])
watch.fix_items([{"issue": 10, "priority": "P2", "title": "t"}], io.StringIO())
ok1 = released == [] and [f[0] for f in watch.pending_release()["fixes"]] == [10]
print(("ok   " if ok1 else "FAIL ") + "a P2 fix is committed and waits (no release)")
watch.fix_items([{"issue": 10, "priority": "P2"}, {"issue": 11, "priority": "P1", "title": "t"}], io.StringIO())
ok2 = released == [[10, 11]]
print(("ok   " if ok2 else "FAIL ") + "a P1 fix releases at once and takes the waiting P2 (skips #10 as already fixed)", released)
bad += (not ok1) + (not ok2)
sys.exit(1 if bad else 0)
