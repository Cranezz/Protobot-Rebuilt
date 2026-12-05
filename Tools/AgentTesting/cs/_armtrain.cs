var t = typeof(Protobot.Motion.Sandbox);
var inst = t.GetField("instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
var trains = (System.Collections.IList)t.GetField("trains", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(inst);
var s = "";
foreach (var tr in trains) {
    var tt = tr.GetType();
    if (!(bool)tt.GetField("byJoint").GetValue(tr)) continue;
    var rotors = (System.Collections.IList)tt.GetField("rotors").GetValue(tr);
    foreach (var r in rotors) {
        var rt = r.GetType();
        var rb = (Rigidbody)rt.GetField("Item1").GetValue(r); var fr = (Rigidbody)rt.GetField("Item2").GetValue(r);
        s += "rotor " + string.Join(",", rb.GetComponentsInChildren<MeshRenderer>().Take(3).Select(x => x.name.Replace("(Clone)", ""))) + " frame " + (fr == null ? "-" : string.Join(",", fr.GetComponentsInChildren<MeshRenderer>().Take(2).Select(x => x.name.Replace("(Clone)", "")))) + " k " + rt.GetField("Item5").GetValue(r) + " w " + rb.angularVelocity.magnitude.ToString("F2") + "\n";
    }
    var hinges = (System.Collections.IList)tt.GetField("hinges").GetValue(tr);
    foreach (var h in hinges) {
        var ht = h.GetType(); var j = (ConfigurableJoint)ht.GetField("Item1").GetValue(h);
        s += "hinge on " + j.name + " connected " + (j.connectedBody == null ? "-" : j.connectedBody.name) + " k " + ht.GetField("Item2").GetValue(h) + " max " + j.angularXDrive.maximumForce.ToString("F0") + " angX " + j.angularXMotion + "\n";
    }
}
return s;
