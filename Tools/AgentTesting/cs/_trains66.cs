// (Play, simulating) #66: each train's rotors (body, frame, k), motors and hinges; each gear joint's bodies and frames
var F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; var T = typeof(Protobot.Motion.Sandbox);
var inst = T.GetField("instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
var sb = new System.Text.StringBuilder();
System.Func<Rigidbody, string> Nm = r => r == null ? "none" : r.name + "(" + r.mass.ToString("F3") + (r.isKinematic ? " kin" : "") + ")";
foreach (var t in (System.Collections.IEnumerable)T.GetField("trains", F).GetValue(inst)) {
  sb.Append("train byJoint " + t.GetType().GetField("byJoint", F).GetValue(t) + " motors " + ((System.Collections.ICollection)t.GetType().GetField("motors", F).GetValue(t)).Count + " hinges " + ((System.Collections.ICollection)t.GetType().GetField("hinges", F).GetValue(t)).Count + ": ");
  foreach (var r in (System.Collections.IEnumerable)t.GetType().GetField("rotors", F).GetValue(t)) { var v = (System.ValueTuple<Rigidbody, Rigidbody, Vector3, Vector3, float>)r; sb.Append(Nm(v.Item1) + " in " + Nm(v.Item2) + " k " + v.Item5.ToString("F2") + "; "); }
  sb.Append("\n");
}
foreach (var g in (System.Collections.IEnumerable)T.GetField("gearLinks", F).GetValue(inst)) { var gt = g.GetType(); sb.Append("link " + Nm((Rigidbody)gt.GetField("a").GetValue(g)) + " in " + Nm((Rigidbody)gt.GetField("frameA").GetValue(g)) + " / " + Nm((Rigidbody)gt.GetField("b").GetValue(g)) + " in " + Nm((Rigidbody)gt.GetField("frameB").GetValue(g)) + "\n"); }
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) { sb.Append(Nm(rb) + " joints: "); foreach (var j in rb.GetComponents<ConfigurableJoint>()) sb.Append((j.connectedBody != null ? j.connectedBody.name : "world") + "[" + j.angularXMotion + "] "); sb.Append("\n"); }
return sb.ToString();
