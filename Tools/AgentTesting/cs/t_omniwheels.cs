// (Play, simulating) every omni wheel in the sandbox: driven?, made heavy (free roller)?, spin in its frame, height of
// its bottom over the floor, the main body's tilt rate. Counters rollingSteps/nearSteps/freeSteps.
var sb = Protobot.Motion.Sandbox.Instance;
if (sb == null) return "not simulating";
var T = typeof(Protobot.Motion.Sandbox); var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
var omnis = ((System.Collections.IEnumerable)T.GetField("omnis", BF).GetValue(sb)).Cast<object>().ToList();
var heavy = (System.Collections.Generic.HashSet<Rigidbody>)T.GetField("heavy", BF).GetValue(sb);
var driven = (System.Collections.Generic.HashSet<Rigidbody>)T.GetField("driven", BF).GetValue(sb);
var o = new System.Text.StringBuilder("t " + Time.time.ToString("0.00") + " rolling " + T.GetField("rollingSteps", BF).GetValue(null) + " near " + T.GetField("nearSteps", BF).GetValue(null) + " free " + T.GetField("freeSteps", BF).GetValue(null) + "\n");
var floor = float.MaxValue;
foreach (var c in sb.Root.GetComponentsInChildren<BoxCollider>()) if (c.gameObject.name == "Ground") floor = c.bounds.max.y;
foreach (var w in omnis) {
    var rb = (Rigidbody)w.GetType().GetField("rb").GetValue(w); var col = (Collider)w.GetType().GetField("collider").GetValue(w);
    if (rb == null) continue;
    o.Append(rb.name + " m " + rb.mass.ToString("0.000") + " driven " + driven.Contains(rb) + " heavy " + heavy.Contains(rb) + " w " + (rb.angularVelocity.magnitude * Mathf.Rad2Deg).ToString("0") + " bottom " + (col.bounds.min.y - floor).ToString("0.00") + " inertia " + rb.inertiaTensor.ToString("F4") + "\n");
}
return o.ToString();
