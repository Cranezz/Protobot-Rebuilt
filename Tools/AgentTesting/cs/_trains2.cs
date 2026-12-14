// (Play, simulating) each train: byJoint, rotors' body mass + centre, motors' positions/commands/levels, sliders.
var inst = typeof(Protobot.Motion.Sandbox).GetField("instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
var trains = (System.Collections.IList)inst.GetType().GetField("trains", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(inst);
var sb = new System.Text.StringBuilder();
foreach (var t in trains) {
  var tt = t.GetType();
  var rotors = (System.Collections.IList)tt.GetField("rotors").GetValue(t);
  var motors = (System.Collections.IList)tt.GetField("motors").GetValue(t);
  var sliders = (System.Collections.IList)tt.GetField("sliders").GetValue(t);
  sb.Append("train byJoint " + tt.GetField("byJoint").GetValue(t) + " sliders " + sliders.Count + "\n  rotors:");
  foreach (var r in rotors) { var rb = (Rigidbody)r.GetType().GetField("Item1").GetValue(r); sb.Append(" " + rb.mass.ToString("F3") + rb.worldCenterOfMass.ToString("F1") + " k" + r.GetType().GetField("Item5").GetValue(r)); }
  sb.Append("\n  motors:");
  foreach (var m in motors) { var md = (Protobot.Motion.MotorDrive)m.GetType().GetField("Item1").GetValue(m); sb.Append(" " + md.transform.position.ToString("F1") + " cmd " + md.Command.ToString("F2") + " lvl " + md.Level.ToString("F2") + " k " + m.GetType().GetField("Item2").GetValue(m)); }
  sb.Append("\n");
}
return sb.ToString();
