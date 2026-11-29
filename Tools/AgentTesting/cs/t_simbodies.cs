// (Play, simulating) the sandbox's bodies, fastest first: Temp/simbodies.txt = "N" (how many to list, default 15).
// Each: speed, spin, how far it moved from where it began (relative to the heaviest body), mass, parts and the first names.
var n = 15;
try { n = int.Parse(System.IO.File.ReadAllText("Temp/simbodies.txt").Trim()); } catch {}
var sb = Protobot.Motion.Sandbox.Instance;
if (sb == null) return "not simulating";
var f = typeof(Protobot.Motion.Sandbox).GetField("bodies", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var list = ((System.Collections.IEnumerable)f.GetValue(sb)).Cast<object>().ToList();
var t = list.Count > 0 ? list[0].GetType() : null;
var rbF = t.GetField("rb"); var nodesF = t.GetField("nodes"); var massF = t.GetField("mass"); var startF = t.GetField("startInverse");
var rows = new System.Collections.Generic.List<(float v, float w, float moved, float mass, int count, string names, Rigidbody rb)>();
Rigidbody heavy = null; float hm = 0f; Matrix4x4 hs = Matrix4x4.identity;
foreach (var b in list) { var rb = (Rigidbody)rbF.GetValue(b); if (rb != null && rb.mass > hm) { hm = rb.mass; heavy = rb; hs = (Matrix4x4)startF.GetValue(b); } }
foreach (var b in list) {
    var rb = (Rigidbody)rbF.GetValue(b);
    if (rb == null) continue;
    var nodes = (System.Collections.Generic.List<GameObject>)nodesF.GetValue(b);
    var start = (Matrix4x4)startF.GetValue(b);
    // where it is relative to the heavy body now vs at the start
    var startPose = start.inverse; var heavyStart = hs.inverse;
    var relNow = heavy.transform.InverseTransformPoint(rb.worldCenterOfMass);
    var startWorld = startPose.MultiplyPoint3x4(rb.transform.InverseTransformPoint(rb.worldCenterOfMass));
    var relStart = heavyStart.inverse.MultiplyPoint3x4(startWorld);
    var moved = (relNow - relStart).magnitude;
    var names = string.Join(", ", nodes.Where(x => x != null).Take(3).Select(x => x.name));
    rows.Add((rb.linearVelocity.magnitude, rb.angularVelocity.magnitude * Mathf.Rad2Deg, moved, rb.mass, nodes.Count, names, rb));
}
var o = new System.Text.StringBuilder();
o.Append("t " + Time.time.ToString("0.00") + " bodies " + rows.Count + " heavy " + heavy.name + " " + hm.ToString("0.00") + "kg at " + heavy.position.ToString("F1") + " v " + heavy.linearVelocity.magnitude.ToString("0.0") + "\n");
o.Append("moved > 0.5\": " + rows.Count(r => r.moved > 0.5f) + "  > 3\": " + rows.Count(r => r.moved > 3f) + "\n");
foreach (var r in rows.OrderByDescending(r => r.moved).Take(n))
    o.Append("moved " + r.moved.ToString("0.00") + " v " + r.v.ToString("0.0") + " w " + r.w.ToString("0") + " m " + r.mass.ToString("0.000") + " n " + r.count + " kin " + r.rb.isKinematic + " | " + r.names + "\n");
return o.ToString();
