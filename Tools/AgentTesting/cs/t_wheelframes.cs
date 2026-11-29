// (Play, simulating) each unpowered omni: its hinge frame (mass, parts) and that frame's own free hinges.
var sb = Protobot.Motion.Sandbox.Instance;
if (sb == null) return "not simulating";
var T = typeof(Protobot.Motion.Sandbox); var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var omnis = ((System.Collections.IEnumerable)T.GetField("omnis", BF).GetValue(sb)).Cast<object>().ToList();
var driven = (System.Collections.Generic.HashSet<Rigidbody>)T.GetField("driven", BF).GetValue(sb);
var bodies = ((System.Collections.IEnumerable)T.GetField("bodies", BF).GetValue(sb)).Cast<object>().ToList();
var rbF = bodies[0].GetType().GetField("rb"); var nodesF = bodies[0].GetType().GetField("nodes");
System.Func<Rigidbody, string> Name = r => { foreach (var b in bodies) if ((Rigidbody)rbF.GetValue(b) == r) return r.mass.ToString("0.000") + "kg [" + string.Join(", ", ((System.Collections.Generic.List<GameObject>)nodesF.GetValue(b)).Where(x => x != null).Select(x => x.name + "#" + Protobot.Builds.Timeline.IdOf(x.GetComponent<Protobot.SavedObject>())).Take(5)) + "]"; return r.name; };
var o = new System.Text.StringBuilder();
foreach (var w in omnis) {
    var rb = (Rigidbody)w.GetType().GetField("rb").GetValue(w);
    if (driven.Contains(rb)) continue;
    o.Append("wheel " + Name(rb) + "\n");
    foreach (var j in UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None)) {
        var a = j.GetComponent<Rigidbody>(); var b = j.connectedBody;
        if (a != rb && b != rb) continue;
        var other = a == rb ? b : a;
        o.Append("   joint (free " + j.angularXMotion + ", axis " + j.transform.TransformDirection(j.axis).normalized.ToString("F2") + ") to " + (other == null ? "world" : Name(other)) + "\n");
    }
}
return o.ToString();
