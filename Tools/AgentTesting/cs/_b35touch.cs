// (Simulating) robot-layer colliders of different bodies touching (within 0.03") now (not ignored pairs), deepest first.
var inst = Protobot.Motion.Sandbox.Instance; if (inst == null) return "not simulating";
var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
var root = (Transform)typeof(Protobot.Motion.Sandbox).GetField("root", F).GetValue(inst);
var all = root.GetComponentsInChildren<Collider>().Where(c => c.enabled && c.gameObject.layer == 16).ToArray(); Physics.SyncTransforms();
System.Func<Collider, string> Near = c => { var best = ""; var d = 9e9f; foreach (Transform t in c.transform.parent) { if (t == c.transform || t.GetComponent<MeshRenderer>() == null) continue; var e = (t.position - c.transform.position).magnitude; if (e < d) { d = e; best = t.name; } } return best.Replace("(Clone)", ""); };
var rows = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, string>>();
for (var i = 0; i < all.Length; i++) for (var k = i + 1; k < all.Length; k++) {
    var a = all[i]; var b = all[k]; if (a.attachedRigidbody == b.attachedRigidbody || Physics.GetIgnoreCollision(a, b)) continue;
    var ba = a.bounds; ba.Expand(0.05f); if (!ba.Intersects(b.bounds)) continue;
    Vector3 dir = Vector3.zero; float depth = 0f; var hit = Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out dir, out depth);
    if (!hit) foreach (var w in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back }) { Vector3 d2; float e2; if (Physics.ComputePenetration(a, a.transform.position + w * 0.03f, a.transform.rotation, b, b.transform.position, b.transform.rotation, out d2, out e2)) { hit = true; dir = -w; depth = 0f; break; } }
    if (!hit) continue;
    rows.Add(new System.Collections.Generic.KeyValuePair<float, string>(depth, depth.ToString("0.000") + " " + dir.ToString("F2") + " " + Near(a) + (a is BoxCollider ? " box " : " hull ") + a.bounds.center.ToString("F1") + a.bounds.size.ToString("F1") + " | " + Near(b) + (b is BoxCollider ? " box " : " hull ") + b.bounds.center.ToString("F1") + b.bounds.size.ToString("F1")));
}
return rows.Count + "\n" + string.Join("\n", rows.OrderByDescending(r => r.Key).Take(12).Select(r => r.Value));
