// (Play, simulating) each gear train: rotors (body, frame, k), motors, sliders, byJoint (reflection).
var inst = typeof(Protobot.Motion.Sandbox).GetField("instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
var trains = (System.Collections.IList)inst.GetType().GetField("trains", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(inst);
var sb = new System.Text.StringBuilder();
foreach (var t in trains) {
  var tt = t.GetType();
  var rotors = (System.Collections.IList)tt.GetField("rotors").GetValue(t);
  var motors = (System.Collections.IList)tt.GetField("motors").GetValue(t);
  var sliders = (System.Collections.IList)tt.GetField("sliders").GetValue(t);
  sb.Append("train rotors " + rotors.Count + " motors " + motors.Count + " sliders " + sliders.Count + " byJoint " + tt.GetField("byJoint").GetValue(t) + "\n");
  foreach (var r in rotors) sb.Append("   rotor " + r + "\n");
  foreach (var s in sliders) sb.Append("   slider " + s + "\n");
  foreach (var m in motors) sb.Append("   motor " + m + "\n");
}
return sb.ToString();
