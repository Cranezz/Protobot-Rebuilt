// Play, simulating: each gear's / motor's / shaft's whole turn in the simulation from its build pose (degrees,
// unsigned) and its middle's height now. Temp/simturns.txt: "KEY P" sets every motor whose forward key is KEY to P
// (reversed ones flipped) first; "read" only.
var cmd = System.IO.File.ReadAllText("Temp/simturns.txt").Trim().Split(' ');
var sb = new System.Text.StringBuilder();
if (cmd[0] != "read") {
  var p = float.Parse(cmd[1], System.Globalization.CultureInfo.InvariantCulture);
  foreach (var m in UnityEngine.Object.FindObjectsByType<Protobot.Motion.MotorDrive>(UnityEngine.FindObjectsSortMode.None))
    if (Protobot.Motion.Controls.ForwardKey(m.gameObject).ToString() == cmd[0]) { m.Manual = p * (Protobot.Motion.Controls.Reversed(m.gameObject) ? -1f : 1f); sb.AppendLine("motor " + m.name + " manual " + m.Manual); }
  return sb.ToString();
}
foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
  if (o.id == null || !o.gameObject.activeInHierarchy) continue;
  if (!(o.id.Contains("GEAR") || o.id.Contains("Gear") || o.id.StartsWith("MOTR") || o.id.Contains("Arm") || o.id.Contains("Claw"))) continue;
  var t = o.transform;
  var q = UnityEngine.Quaternion.LookRotation(Protobot.Motion.Sandbox.SimDirection(o.gameObject, t.forward), Protobot.Motion.Sandbox.SimDirection(o.gameObject, t.up));
  var q0 = UnityEngine.Quaternion.LookRotation(t.forward, t.up);
  var mid = o.GetComponentInChildren<UnityEngine.Renderer>().bounds.center;
  sb.AppendLine(o.id + " at " + t.position.ToString("F1") + " turned " + UnityEngine.Quaternion.Angle(q0, q).ToString("F1") + " middle y " + Protobot.Motion.Sandbox.SimPoint(o.gameObject, mid).y.ToString("F2"));
}
return sb.ToString();
