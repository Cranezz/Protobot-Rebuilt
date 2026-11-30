// (sandbox) each omni wheel: driven?, its body mass, frame mass, held values; and the trains' motors and hold state.
var sb = Protobot.Motion.Sandbox.Instance;
var t = typeof(Protobot.Motion.Sandbox);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var omnis = (System.Collections.IEnumerable)t.GetField("omnis", bf).GetValue(sb);
var driven = (System.Collections.Generic.HashSet<Rigidbody>)t.GetField("driven", bf).GetValue(sb);
var o = new System.Text.StringBuilder();
foreach (var w in omnis) {
    var rb = (Rigidbody)w.GetType().GetField("rb").GetValue(w);
    o.Append((rb != null ? rb.name + "#" + rb.GetInstanceID() : "null") + " driven " + (rb != null && driven.Contains(rb)) + " v " + (rb != null ? rb.linearVelocity.ToString("F3") : "") + " w " + (rb != null ? (rb.angularVelocity * Mathf.Rad2Deg).ToString("F1") : "") + "\n");
}
var still = t.GetField("stillFor", bf).GetValue(sb);
o.Append("stillFor " + still + " driven count " + driven.Count);
return o.ToString();
