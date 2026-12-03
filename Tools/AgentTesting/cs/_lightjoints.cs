// (Play, simulating) joints touching bodies under 0.02 kg: their nodes, the other body, and how they're held.
var sb = new System.Text.StringBuilder();
var inst = Protobot.Motion.Sandbox.Instance;
var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var T = typeof(Protobot.Motion.Sandbox);
var bodyOf = (System.Collections.IDictionary)T.GetField("bodyOf", F).GetValue(inst);
System.Func<Rigidbody, string> Name = rb => {
    if (rb == null) return "world";
    var names = new System.Collections.Generic.List<string>();
    foreach (System.Collections.DictionaryEntry e in bodyOf) {
        var b = e.Value; var r = (Rigidbody)b.GetType().GetField("rb").GetValue(b);
        if (r == rb) names.Add(((GameObject)e.Key).name.Replace("(Clone)", "") + "#" + ((GameObject)e.Key).GetComponent<Protobot.SavedObject>()?.uid);
    }
    return rb.GetInstanceID() % 10000 + "{" + string.Join(",", names.Take(5)) + (names.Count > 5 ? ",+" + (names.Count - 5) : "") + "}";
};
var light = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 16 && r.mass < 0.02f).ToList();
sb.Append("light bodies " + light.Count + "\n");
foreach (var rb in light) {
    sb.Append(Name(rb) + " m " + rb.mass.ToString("0.000") + " w " + rb.angularVelocity.magnitude.ToString("0") + "\n");
    foreach (var j in UnityEngine.Object.FindObjectsByType<Joint>(FindObjectsSortMode.None).Where(j => j.GetComponent<Rigidbody>() == rb || j.connectedBody == rb)) {
        var cj = j as ConfigurableJoint;
        var other = j.GetComponent<Rigidbody>() == rb ? j.connectedBody : j.GetComponent<Rigidbody>();
        sb.Append("   " + j.GetType().Name + (cj != null ? " ang " + cj.angularXMotion + "/" + cj.angularYMotion + "/" + cj.angularZMotion + " lin " + cj.xMotion : "") + " axis " + (j.transform.rotation * j.axis).ToString("F2") + " to " + Name(other) + "\n");
    }
}
return sb.ToString();
