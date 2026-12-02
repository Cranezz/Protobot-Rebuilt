// (Play) Standoff winch and screw ratchet (build 127). Temp/winch.txt: "rig SIDE [nopawl]" (MotionTestRig.WinchRig at
// the origin, after a clear), "step N" (N stepped frames: screws connect), "finish SLACK" (FinishWinchRig), "info" (the
// winch's rotor, its ring, the pawl and the way it blocks), "wind DEG" (turns the winch's system in the build like a motor
// run: the string's turns and tight length before and after), "sim", "drive P" (the motor, -1..1), "read" (in the sim:
// the gear's turn, the load arm's turn, the string's pull and slack), "ratchetoff 1|0", "stop".
var cmd = System.IO.File.ReadAllText("Temp/winch.txt").Trim();
var rig = System.Type.GetType("Protobot.EditorTools.MotionTestRig, Assembly-CSharp-Editor");
var pt = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor");
var parts = (System.Collections.Generic.Dictionary<string, GameObject>)rig.GetField("WinchParts").GetValue(null);
var inv = System.Globalization.CultureInfo.InvariantCulture;
var f = cmd.Split(' ');
var sb = new System.Text.StringBuilder();
if (f[0] == "rig") {
  rig.GetMethod("Clear").Invoke(null, null);
  Protobot.PartsManager.DestroyLoadedObjects();
  pt.GetMethod("Frames").Invoke(null, new object[] { 2 });
  var made = (System.Collections.Generic.List<GameObject>)rig.GetMethod("WinchRig").Invoke(null, new object[] { Vector3.zero, int.Parse(f[1]), !(f.Length > 2 && f[2] == "nopawl") });
  return "made " + made.Count;
}
if (f[0] == "step") { var n = int.Parse(f[1]); for (var i = 0; i < n; i += 10) pt.GetMethod("Frames").Invoke(null, new object[] { 10 }); return "stepped " + n; }
if (f[0] == "finish") return (string)rig.GetMethod("FinishWinchRig").Invoke(null, new object[] { float.Parse(f[1], inv), f.Length > 2 ? int.Parse(f[2]) : 1 });
System.Func<Protobot.Motion.Rotor> Rotor = () => {
  foreach (var r in Protobot.Motion.GearTrain.Rotors()) if (r.parts.Contains(parts["gear"])) return r;
  return null;
};
System.Func<Protobot.Motion.StringLine> Line = () => { foreach (var l in Protobot.Motion.StringLine.All) if (l != null) return l; return null; };
if (f[0] == "links") {
  foreach (var kv in parts) {
    var nb = Protobot.GroupManager.Neighbours(kv.Value);
    var names = new System.Collections.Generic.List<string>();
    foreach (var x in nb) names.Add(x != null ? x.name : "null");
    sb.AppendLine(kv.Key + ": " + string.Join(", ", names.ToArray()));
  }
  return sb.ToString();
}
if (f[0] == "info") {
  var r = Rotor();
  if (r == null) return "the gear isn't on a rotor";
  sb.AppendLine("rotor " + r.Name + " axis " + r.axis.ToString("F2") + " parts " + r.parts.Count + " gears " + r.gears.Count + " motors " + r.motors.Count);
  var so = parts["standoff 0"];
  var ring = Protobot.Motion.StandoffWinch.Find(so, so.GetComponent<Renderer>().bounds.center, 0.13f);
  sb.AppendLine(ring == null ? "no ring" : "ring of " + ring.posts.Count + " r " + ring.radius.ToString("F3") + " hub " + ring.hub.name);
  foreach (var p in Protobot.Motion.ScrewPawl.Of(r)) sb.AppendLine("pawl " + p.post.name + " on " + p.gear.name + " blocks " + p.blocked + " banded " + p.banded + " tip r " + Vector3.ProjectOnPlane(p.tip - r.start, r.axis).magnitude.ToString("F3"));
  sb.AppendLine("kit Blocked " + Protobot.Motion.GearKit.Blocked(r));
  var sys = Protobot.Motion.GearTrain.SystemOf(r, Protobot.Motion.GearTrain.Rotors());
  sb.AppendLine("system blocked " + sys.blocked + " jammed " + sys.jammed + " " + sys.jamReason);
  var line = Line();
  if (line != null) foreach (var rr in Protobot.Motion.GearTrain.Current()) if (rr.parts.Contains(line.nodes[0].post.part)) sb.AppendLine("load end's part " + line.nodes[0].post.part.name + " is on rotor " + rr.Name + " shaft " + (rr.shaft != null ? rr.shaft.name : "-") + " parts " + string.Join(",", rr.parts.ConvertAll(x => x.name).ToArray()));
  if (line != null) sb.AppendLine("string " + line.Describe().Replace('\n', ' ') + " | ends spool " + line.nodes[0].spool + "," + line.nodes[line.nodes.Count - 1].spool + " winch part " + (line.nodes[line.nodes.Count - 1].post.part != null ? line.nodes[line.nodes.Count - 1].post.part.name : "-"));
  return sb.ToString();
}
if (f[0] == "wind") {
  var line = Line();
  var r = Rotor();
  var rotors = Protobot.Motion.GearTrain.Rotors();
  var sys = Protobot.Motion.GearTrain.SystemOf(r, rotors);
  string why;
  var run = Protobot.Motion.MotorRunner.Begin(sys, null, out why);
  if (run == null) return "no run: " + why;
  var before = Protobot.Motion.StringLine.PathOf(line.nodes, line.kind, line.turns);
  sb.AppendLine("before: turns " + line.turns.ToString("F2", inv) + " tight " + before.tight.ToString("F2", inv) + " length " + line.length.ToString("F2", inv));
  var deg = float.Parse(f[1], inv);
  var done = 0f;
  for (var i = 0; i < 20; i++) done += Protobot.Motion.MotorRunner.Apply(run, deg / 20f);
  Protobot.Motion.MotorRunner.End(run);
  var after = Protobot.Motion.StringLine.PathOf(line.nodes, line.kind, line.turns);
  sb.AppendLine("turned " + done.ToString("F1", inv) + " -> turns " + line.turns.ToString("F2", inv) + " tight " + after.tight.ToString("F2", inv) + " length " + line.length.ToString("F2", inv));
  var load = parts["load"].transform.eulerAngles;
  sb.AppendLine("load arm yaw " + load.y.ToString("F1", inv));
  return sb.ToString();
}
if (f[0] == "sim") { Protobot.Motion.Sandbox.Begin(); return "sim " + Protobot.Motion.Sandbox.Running; }
if (f[0] == "stop") { Protobot.Motion.Sandbox.Stop(); return "stopped"; }
if (f[0] == "ratchetoff") {
  typeof(Protobot.Motion.Sandbox).GetField("RatchetOff", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, f[1] == "1");
  return "ratchet off " + f[1];
}
if (f[0] == "undercapoff") {
  typeof(Protobot.Motion.Sandbox).GetField("UnderCapOff", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, f[1] == "1");
  return "undercap off " + f[1];
}
if (f[0] == "pose") {
  var pl = parts["plate"]; var g = parts["gear"];
  var pc = pl.GetComponent<Renderer>().bounds.center;
  sb.AppendLine("plate " + (Protobot.Motion.Sandbox.SimPoint(pl, pc) - pc).ToString("F2") + " up " + Protobot.Motion.Sandbox.SimDirection(pl, Vector3.up).ToString("F3"));
  var gc = g.GetComponent<Renderer>().bounds.center;
  sb.AppendLine("gear " + (Protobot.Motion.Sandbox.SimPoint(g, gc) - gc).ToString("F2") + " up " + Protobot.Motion.Sandbox.SimDirection(g, Vector3.up).ToString("F3"));
  return sb.ToString();
}
if (f[0] == "set") {
  var fld = typeof(Protobot.Motion.Sandbox).GetField(f[1], System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
  if (fld.FieldType == typeof(bool)) fld.SetValue(null, f[2] == "1"); else fld.SetValue(null, float.Parse(f[2], inv));
  return f[1] + " = " + fld.GetValue(null);
}
if (f[0] == "drive") {
  var m = parts["motor"].GetComponent<Protobot.Motion.MotorDrive>();
  m.Manual = float.Parse(f[1], inv);
  return "drive " + f[1];
}
if (f[0] == "read") {
  if (!Protobot.Motion.Sandbox.Running) return "no sim";
  typeof(Protobot.Motion.Sandbox).GetField("DebugStrings", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, true);
  var gearAt = Protobot.Motion.Sandbox.SimDirection(parts["gear"], Vector3.right);
  var loadTip = Protobot.Motion.Sandbox.SimPoint(parts["load post"], parts["load post"].transform.position);
  sb.AppendLine("gear dir " + gearAt.ToString("F3") + " (angle " + Mathf.Atan2(gearAt.z, gearAt.x).ToString("F3") + " rad) load tip " + loadTip.ToString("F2"));
  var line = Line();
  if (line != null) sb.AppendLine("string turns " + line.TurnsNow.ToString("F2", inv) + " broken " + line.broken);
  var dbg = typeof(Protobot.Motion.Sandbox).GetMethod("StringDebug", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
  if (dbg != null) sb.AppendLine("" + dbg.Invoke(null, null));
  return sb.ToString();
}
return "?";
