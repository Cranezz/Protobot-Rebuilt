// (Play, simulating) the sim chains: rotor/frame bodies and positions; and each rotor's hinge partners.
var inst = typeof(Protobot.Motion.Sandbox).GetField("instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
var chains = (System.Collections.IList)inst.GetType().GetField("chains", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(inst);
var sb = new System.Text.StringBuilder();
foreach (var c in chains) {
  var t = c.GetType();
  var rotor = (Rigidbody)t.GetField("rotor").GetValue(c); var frame = (Rigidbody)t.GetField("frame").GetValue(c);
  sb.Append("chain rotor " + (rotor ? rotor.mass.ToString("F3") + " at " + rotor.worldCenterOfMass.ToString("F1") : "none") + " frame " + (frame ? frame.mass.ToString("F3") : "none") + " ipr " + t.GetField("inchesPerRadian").GetValue(c) + "\n");
  if (rotor) foreach (var j in rotor.GetComponents<ConfigurableJoint>()) sb.Append("   joint to " + (j.connectedBody ? j.connectedBody.mass.ToString("F3") : "world") + " angX " + j.angularXMotion + " xMotion " + j.xMotion + "\n");
  if (rotor) foreach (var j in UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None)) if (j.connectedBody == rotor) sb.Append("   from " + j.GetComponent<Rigidbody>().mass.ToString("F3") + " angX " + j.angularXMotion + " xMotion " + j.xMotion + "\n");
}
return sb.ToString();
