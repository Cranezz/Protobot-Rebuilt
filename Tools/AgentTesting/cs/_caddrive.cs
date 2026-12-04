// Play: checks CadDrive's plan against a sample build whose motors are set up by hand (load it with t_loadsample.cs
// first and let its screws connect). Clears the motors' sides/keys/rev, plans, compares, puts them back.
var motors = Protobot.Motion.MotorDrive.Live();
var saved = new System.Collections.Generic.Dictionary<Protobot.Motion.MotorDrive, string[]>();
string[] keys = { "side", "rev", "fkey", "rkey", "hold" };
foreach (var m in motors) {
  var v = new string[keys.Length];
  for (var i = 0; i < keys.Length; i++) { v[i] = Protobot.Motion.Dynamics.Token(m.gameObject, keys[i]); Protobot.Motion.Dynamics.SetToken(m.gameObject, keys[i], null); }
  saved[m] = v;
}
var parts = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) if (s.gameObject.activeInHierarchy) parts.Add(s.gameObject);
var plan = Protobot.CadImport.CadDrive.Make(parts);
var sb = new System.Text.StringBuilder();
if (plan == null) sb.Append("no plan; ");
else {
  sb.Append("front " + plan.front + "; ");
  foreach (var d in plan.drive) {
    var was = saved[d.motor];
    sb.Append(d.motor.name + " plan " + d.side + (d.rev ? " rev" : "") + " was " + (was[0] ?? "-") + (was[1] == "1" ? " rev" : "") + "; ");
  }
  foreach (var x in plan.mechanisms) sb.Append(x.motor.name + " keys " + x.forward + "/" + x.reverse + (x.rev ? " rev" : "") + (x.hold ? " hold" : "") + " was " + (saved[x.motor][2] ?? "E") + "/" + (saved[x.motor][3] ?? "Q") + (saved[x.motor][1] == "1" ? " rev" : "") + "; ");
  foreach (var n in plan.notes) sb.Append("note " + n + "; ");
}
foreach (var m in motors) for (var i = 0; i < keys.Length; i++) Protobot.Motion.Dynamics.SetToken(m.gameObject, keys[i], saved[m][i]);
return sb.ToString();
