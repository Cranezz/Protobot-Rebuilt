// (Play, simulating) the claw's finger bodies: where they are against where their joints want them
var t = typeof(Protobot.Motion.Sandbox);
var inst = t.GetField("instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
var claws = (System.Collections.IList)t.GetField("claws", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(inst);
var s = "claws " + claws.Count;
foreach (var c in claws) {
    var ct = c.GetType();
    var body = (Rigidbody)ct.GetField("body").GetValue(c);
    s += " | body " + body.position.ToString("F2") + " v " + body.linearVelocity.magnitude.ToString("F1") + " mass " + body.mass.ToString("F3");
    var fingers = (System.Collections.IList)ct.GetField("fingers").GetValue(c);
    foreach (var f in fingers) {
        var ft = f.GetType();
        var rb = (Rigidbody)ft.GetField("Item1").GetValue(f);
        var j = (ConfigurableJoint)ft.GetField("Item2").GetValue(f);
        var want = body.transform.TransformPoint(j.connectedAnchor);
        s += " | finger " + rb.position.ToString("F2") + " want " + want.ToString("F2") + " mass " + rb.mass.ToString("F3") + " v " + rb.linearVelocity.magnitude.ToString("F1") + " w " + rb.angularVelocity.magnitude.ToString("F1") + " force " + j.currentForce.magnitude.ToString("F0");
    }
}
return s;
