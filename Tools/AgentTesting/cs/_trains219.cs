// (Play, simulating) each train with motors: drive, its rotors' speeds and frames, hinges' holds, motors' commands and speeds
var inst = typeof(Protobot.Motion.Sandbox).GetField("instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
var trains = (System.Collections.IList)typeof(Protobot.Motion.Sandbox).GetField("trains", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(inst);
var sb = new System.Text.StringBuilder();
foreach (var t in trains) { var T = t.GetType(); var ms = (System.Collections.IList)T.GetField("motors").GetValue(t); if (ms.Count == 0) continue;
  sb.Append("train drive " + T.GetField("drive").GetValue(t) + " holding " + T.GetField("holding").GetValue(t) + " byJoint " + T.GetField("byJoint").GetValue(t) + " motors");
  foreach (var m in ms) { var md = (Protobot.Motion.MotorDrive)m.GetType().GetField("Item1").GetValue(m); sb.Append(" " + md.Command.ToString("F2") + "@" + m.GetType().GetField("Item2").GetValue(m)); }
  foreach (var r in (System.Collections.IList)T.GetField("rotors").GetValue(t)) { var rb = (Rigidbody)r.GetType().GetField("Item1").GetValue(r); sb.Append(" | rotor m" + rb.mass.ToString("F3") + " w " + rb.angularVelocity.ToString("F1") + " k " + r.GetType().GetField("Item5").GetValue(r)); }
  sb.Append("\n"); }
return sb.ToString();
