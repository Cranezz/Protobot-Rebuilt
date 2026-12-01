// (sandbox) each gear train: motors, rotors (body masses), hinges, byJoint, blocked, and the hinges' drive state
var sb = Protobot.Motion.Sandbox.Instance;
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var trains = (System.Collections.IEnumerable)typeof(Protobot.Motion.Sandbox).GetField("trains", bf).GetValue(sb);
var o = new System.Text.StringBuilder();
foreach (var t in trains) {
    var T = t.GetType();
    var motors = (System.Collections.IEnumerable)T.GetField("motors").GetValue(t);
    var rotors = (System.Collections.IList)T.GetField("rotors").GetValue(t);
    var hinges = (System.Collections.IList)T.GetField("hinges").GetValue(t);
    var names = new System.Collections.Generic.List<string>();
    foreach (var m in motors) { var md = (Protobot.Motion.MotorDrive)m.GetType().GetField("Item1").GetValue(m); names.Add(md != null ? md.Label : "null"); }
    o.Append("train [" + string.Join(",", names) + "] rotors " + rotors.Count + " hinges " + hinges.Count + " byJoint " + T.GetField("byJoint").GetValue(t) + " blocked " + T.GetField("blocked").GetValue(t) + " holding " + T.GetField("holding").GetValue(t) + "\n");
    foreach (var r in rotors) { var rb = (Rigidbody)r.GetType().GetField("Item1").GetValue(r); var fr = (Rigidbody)r.GetType().GetField("Item2").GetValue(r); o.Append("   rotor m " + (rb ? rb.mass.ToString("F3") : "-") + " kin " + (rb ? rb.isKinematic.ToString() : "") + " w " + (rb ? (rb.angularVelocity*Mathf.Rad2Deg).ToString("F1") : "") + " frame m " + (fr ? fr.mass.ToString("F3") : "-") + "\n"); }
    foreach (var h in hinges) { var j = (ConfigurableJoint)h.GetType().GetField("Item1").GetValue(h); if (j == null) continue; var d = j.angularXDrive; o.Append("   hinge " + j.name + " target " + (j.targetAngularVelocity*Mathf.Rad2Deg).ToString("F1") + " damper " + d.positionDamper.ToString("G3") + " max " + d.maximumForce.ToString("G3") + " xMotion " + j.angularXMotion + " lowlim " + j.lowAngularXLimit.limit + " hi " + j.highAngularXLimit.limit + "\n"); }
}
return o.ToString();
