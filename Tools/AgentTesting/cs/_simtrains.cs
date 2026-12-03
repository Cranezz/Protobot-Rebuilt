// (Play, simulating) the sandbox's gear trains (rotors: body parts, k, axis, frame) and its omni wheels.
var sb = new System.Text.StringBuilder();
var inst = Protobot.Motion.Sandbox.Instance;
if (inst == null) return "not simulating";
var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
var T = typeof(Protobot.Motion.Sandbox);
var bodyOf = (System.Collections.IDictionary)T.GetField("bodyOf", F).GetValue(inst);
System.Func<Rigidbody, string> Name = rb => {
    if (rb == null) return "null";
    var names = new System.Collections.Generic.List<string>();
    foreach (System.Collections.DictionaryEntry e in bodyOf) {
        var b = e.Value; var r = (Rigidbody)b.GetType().GetField("rb").GetValue(b);
        if (r == rb) names.Add(((GameObject)e.Key).name.Replace("(Clone)", ""));
    }
    return rb.GetInstanceID() % 10000 + "{" + string.Join(",", names.Take(7)) + (names.Count > 7 ? ",+" + (names.Count - 7) : "") + "} m" + rb.mass.ToString("0.000");
};
var trains = (System.Collections.IList)T.GetField("trains", F).GetValue(inst);
var ti = 0;
foreach (var t in trains) {
    var tt = t.GetType();
    sb.Append("train " + ti++ + " byJoint " + tt.GetField("byJoint").GetValue(t) + "\n");
    foreach (var r in (System.Collections.IEnumerable)tt.GetField("rotors").GetValue(t)) {
        var rt = r.GetType();
        var rb = (Rigidbody)rt.GetField("Item1").GetValue(r); var fr = (Rigidbody)rt.GetField("Item2").GetValue(r);
        var ax = (Vector3)rt.GetField("Item3").GetValue(r); var k = (float)rt.GetField("Item5").GetValue(r);
        var w = rb != null && fr != null ? Vector3.Dot(rb.angularVelocity - fr.angularVelocity, rb.rotation * ax) : 0f;
        sb.Append("  k " + k.ToString("0.00") + " w " + w.ToString("0.0") + " axis " + (rb != null ? (rb.rotation * ax).ToString("F2") : "") + " " + Name(rb) + " ON " + Name(fr) + "\n");
    }
    foreach (var m in (System.Collections.IEnumerable)tt.GetField("motors").GetValue(t)) {
        var mt = m.GetType(); var md = (Protobot.Motion.MotorDrive)mt.GetField("Item1").GetValue(m);
        sb.Append("  motor k " + ((float)mt.GetField("Item2").GetValue(m)).ToString("0.00") + " level " + md.Level.ToString("0.00") + " cmd " + md.Command.ToString("0.00") + "\n");
    }
}
var omnis = (System.Collections.IList)T.GetField("omnis", F).GetValue(inst);
sb.Append("omnis " + omnis.Count + "\n");
foreach (var o in omnis) {
    var ot = o.GetType(); var rb = (Rigidbody)ot.GetField("rb").GetValue(o);
    sb.Append("  r " + ((float)ot.GetField("radius").GetValue(o)).ToString("0.00") + " " + Name(rb) + " w " + rb.angularVelocity.magnitude.ToString("0") + "\n");
}
var driven = (System.Collections.Generic.HashSet<Rigidbody>)T.GetField("driven", F).GetValue(inst);
sb.Append("driven " + driven.Count + "\n");
return sb.ToString();
