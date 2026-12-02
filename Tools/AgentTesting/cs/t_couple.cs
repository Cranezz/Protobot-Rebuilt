// (Play) Slip gear and differential (build 128). Temp/couple.txt: "slip [MISSING]" / "diff" (the rig at the origin after a
// clear), "step N", "finish", "info" (systems: rotors, slips, differentials), "run MOTOR DEG" (turns that motor's system in
// the build in 20 steps; prints each tracked part's turn), "sim", "drive MOTOR P", "read" (the tracked gears' turns in the
// sim, the couplings), "stop".
var cmd = System.IO.File.ReadAllText("Temp/couple.txt").Trim();
var rig = System.Type.GetType("Protobot.EditorTools.MotionTestRig, Assembly-CSharp-Editor");
var pt = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor");
var parts = (System.Collections.Generic.Dictionary<string, GameObject>)rig.GetField("CoupleParts").GetValue(null);
var inv = System.Globalization.CultureInfo.InvariantCulture;
var f = cmd.Split(' ');
var sb = new System.Text.StringBuilder();
if (f[0] == "gears") {
  Protobot.Motion.Sandbox.Stop();
  rig.GetMethod("Clear").Invoke(null, null);
  Protobot.PartsManager.DestroyLoadedObjects();
  pt.GetMethod("Frames").Invoke(null, new object[] { 2 });
  var made = (System.Collections.Generic.List<GameObject>)rig.GetMethod("Gears").Invoke(null, new object[] { Vector3.zero, 2 });
  parts.Clear();
  var gi = 0; var mi = 0; var si = 0;
  foreach (var o in made) { var id = o.GetComponent<Protobot.SavedObject>().id; if (id.StartsWith("GEAR")) parts["gear " + gi++] = o; if (id.StartsWith("MOTR")) parts[mi++ == 0 ? "motor" : "motor2"] = o; if (id.StartsWith("SHFT")) parts["shaft " + si++] = o; }
  return "made " + made.Count;
}
if (f[0] == "pto") {
  Protobot.Motion.Sandbox.Stop();
  rig.GetMethod("Clear").Invoke(null, null);
  Protobot.PartsManager.DestroyLoadedObjects();
  pt.GetMethod("Frames").Invoke(null, new object[] { 2 });
  var made = (System.Collections.Generic.List<GameObject>)rig.GetMethod("PtoRig").Invoke(null, new object[] { Vector3.zero });
  return "made " + made.Count;
}
if (f[0] == "air") {
  var cyl = parts["cylinder"].GetComponent<Protobot.Motion.PneumaticCylinder>();
  if (Protobot.Motion.Sandbox.Running) { Protobot.Motion.Sandbox.Instance.SetAir(cyl, f[1] == "out"); return "air " + f[1]; }
  cyl.Set(f[1] == "out");
  return "build: set " + f[1];
}
if (f[0] == "read" && parts.ContainsKey("gear b")) {
  System.Func<GameObject, float> Spin = g => { var a = Protobot.Motion.Sandbox.SimDirection(g, g.transform.up); return Mathf.Atan2(a.z, a.y) * Mathf.Rad2Deg; };
  var gb = parts["gear b"]; var c0 = gb.GetComponent<Renderer>().bounds.center;
  sb.AppendLine("gear a " + Spin(parts["gear a"]).ToString("F1", inv) + " gear b " + Spin(gb).ToString("F1", inv) + " b moved " + (Protobot.Motion.Sandbox.SimPoint(gb, c0) - c0).ToString("F2"));
  sb.AppendLine(Protobot.Motion.Sandbox.CouplingsText());
  return sb.ToString();
}
if (f[0] == "slip" || f[0] == "diff") {
  Protobot.Motion.Sandbox.Stop();
  rig.GetMethod("Clear").Invoke(null, null);
  Protobot.PartsManager.DestroyLoadedObjects();
  pt.GetMethod("Frames").Invoke(null, new object[] { 2 });
  System.Collections.Generic.List<GameObject> made;
  if (f[0] == "slip") made = (System.Collections.Generic.List<GameObject>)rig.GetMethod("SlipRig").Invoke(null, new object[] { Vector3.zero, f.Length > 1 ? int.Parse(f[1]) : 12 });
  else made = (System.Collections.Generic.List<GameObject>)rig.GetMethod("DiffRig").Invoke(null, new object[] { Vector3.zero });
  return "made " + made.Count;
}
if (f[0] == "step") { var n = int.Parse(f[1]); for (var i = 0; i < n; i += 10) pt.GetMethod("Frames").Invoke(null, new object[] { 10 }); return "stepped " + n; }
if (f[0] == "finish") return (string)rig.GetMethod("FinishCoupleRig").Invoke(null, null);
System.Func<GameObject, float> Abs = g => { var r = Protobot.Motion.Sandbox.Running ? Protobot.Motion.Sandbox.SimDirection(g, g.transform.right) : g.transform.right; return Mathf.Atan2(r.z, r.x) * Mathf.Rad2Deg; };
System.Func<GameObject, float> Angle = g => parts.ContainsKey("plate") && Protobot.Motion.Sandbox.Running ? Mathf.DeltaAngle(Abs(parts["plate"]) - Abs(parts["plate"]) + (Abs(g) - Abs(parts["plate"])), 0f) * -1f : Abs(g);
System.Func<string> Angles = () => { var s = ""; foreach (var kv in parts) if (kv.Key.StartsWith("gear") || kv.Key == "out" || kv.Key == "ring" || kv.Key == "diff") s += kv.Key + " " + Angle(kv.Value).ToString("F1", inv) + "  "; return s; };
if (f[0] == "info") {
  var rotors = Protobot.Motion.GearTrain.Rotors();
  foreach (var r in rotors) {
    var sys = Protobot.Motion.GearTrain.SystemOf(r, rotors);
    var r0 = Vector3.Dot(r.start + r.axis * r.low, Vector3.up); var r1 = Vector3.Dot(r.start + r.axis * r.high, Vector3.up);
    sb.AppendLine("rotor " + r.shaft.name + " x " + r.start.x.ToString("F2") + " y " + Mathf.Min(r0, r1).ToString("F2") + ".." + Mathf.Max(r0, r1).ToString("F2") + " parts " + r.parts.Count + " gears " + r.gears.Count + " motors " + r.motors.Count + " bearings " + r.bearings.Count + " | system rotors " + sys.rotors.Count + " slips " + sys.slips.Count + " diffs " + sys.differentials.Count + (sys.jammed ? " JAMMED " + sys.jamReason : ""));
    foreach (var d in r.differentials) sb.AppendLine("   diff case " + d.caseRotor.shaft.name + " A " + (d.sideA != null ? d.sideA.shaft.name : "-") + " B " + (d.sideB != null ? d.sideB.shaft.name : "-") + " locked " + d.Locked);
  }
  return sb.ToString();
}
if (f[0] == "run") {
  var m = parts[f[1]].GetComponent<Protobot.Motion.MotorDrive>();
  var sys = Protobot.Motion.GearTrain.SystemOf(m, Protobot.Motion.GearTrain.Rotors());
  string why;
  var run = Protobot.Motion.MotorRunner.Begin(sys, m, out why);
  if (run == null) return "no run: " + why;
  sb.AppendLine("coupled " + run.coupled.Count + " | " + Angles());
  var deg = float.Parse(f[2], inv);
  for (var i = 0; i < 20; i++) { Protobot.Motion.MotorRunner.Apply(run, deg / 20f); if (i % 4 == 3) sb.AppendLine(Angles()); }
  Protobot.Motion.MotorRunner.End(run);
  return sb.ToString();
}
if (f[0] == "sim" && f.Length < 4) { Protobot.Motion.Sandbox.Begin(); return "sim " + Protobot.Motion.Sandbox.Running; }
if (f[0] == "sim") { Protobot.Motion.Sandbox.Begin(); f = new[] { "weld", f[2], f[3] }; }   // "sim weld A B": welded before the first step
if (f[0] == "weld") {   // weld A B: a fixed joint between two parts' simulation bodies (a frame joining two test assemblies)
  var inst = Protobot.Motion.Sandbox.Instance;
  var bodyOf = (System.Collections.IDictionary)typeof(Protobot.Motion.Sandbox).GetField("bodyOf", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(inst);
  System.Func<string, Rigidbody> Rb = k => { var b = bodyOf[parts[k]]; return (Rigidbody)b.GetType().GetField("rb").GetValue(b); };
  var a = Rb(f[1]); var b2 = Rb(f[2]);
  if (a == b2) return "same body";
  var fj = a.gameObject.AddComponent<FixedJoint>(); fj.connectedBody = b2; fj.enableCollision = false;
  return "welded " + a.mass.ToString("F3", inv) + " to " + b2.mass.ToString("F3", inv);
}
if (f[0] == "stop") { Protobot.Motion.Sandbox.Stop(); return "stopped"; }
if (f[0] == "drive") { parts[f[1]].GetComponent<Protobot.Motion.MotorDrive>().Manual = float.Parse(f[2], inv); return "drive " + f[1] + " " + f[2]; }
if (f[0] == "read" && parts.ContainsKey("diff")) {
  System.Func<GameObject, float> Rel = g => { var pl = parts["plate"]; var a = Protobot.Motion.Sandbox.SimDirection(g, g.transform.right); var x = Protobot.Motion.Sandbox.SimDirection(pl, Vector3.right); var z = Protobot.Motion.Sandbox.SimDirection(pl, Vector3.forward); return Mathf.Atan2(Vector3.Dot(a, z), Vector3.Dot(a, x)) * Mathf.Rad2Deg; };
  foreach (var k in new[] { "diff", "out", "ring", "side shaft" }) sb.Append(k + " " + Rel(parts[k]).ToString("F1", inv) + "  ");
  sb.AppendLine(); sb.AppendLine(Protobot.Motion.Sandbox.CouplingsText());
  return sb.ToString();
}
if (f[0] == "read") {
  sb.AppendLine(Angles() + " (to the plate; plate " + Abs(parts["plate"]).ToString("F1", inv) + ")");
  if (cmd.Contains("pos")) foreach (var kv in parts) if (kv.Key.StartsWith("gear") || kv.Key.StartsWith("shaft") || kv.Key == "plate" || kv.Key == "top" || kv.Key.Contains("motor")) { var g = kv.Value; var c0 = g.GetComponent<Renderer>().bounds.center; sb.AppendLine("  " + kv.Key + " moved " + (Protobot.Motion.Sandbox.SimPoint(g, c0) - c0).ToString("F2") + " up " + Protobot.Motion.Sandbox.SimDirection(g, Vector3.up).ToString("F2")); }
  sb.AppendLine(Protobot.Motion.Sandbox.CouplingsText());
  return sb.ToString();
}
return "?";
