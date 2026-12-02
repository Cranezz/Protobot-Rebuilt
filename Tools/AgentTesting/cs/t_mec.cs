// (Play) Mecanum drive (build 128). Temp/mec.txt: "rig [swap]" (MotionTestRig.MecanumDrive at the origin after a clear),
// "step N", "finish", "lean" (each wheel's roller lean), "sim", "sticks LX LY RX RY" (Sandbox.TestSticks), "signs"
// (each drive motor's strafe sign), "read" (the plate's middle and heading in the sim), "stop".
var cmd = System.IO.File.ReadAllText("Temp/mec.txt").Trim();
var rig = System.Type.GetType("Protobot.EditorTools.MotionTestRig, Assembly-CSharp-Editor");
var pt = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor");
var parts = (System.Collections.Generic.Dictionary<string, GameObject>)rig.GetField("MecanumParts").GetValue(null);
var inv = System.Globalization.CultureInfo.InvariantCulture;
var f = cmd.Split(' ');
var sb = new System.Text.StringBuilder();
if (f[0] == "rig") {
  Protobot.Motion.Sandbox.Stop();
  rig.GetMethod("Clear").Invoke(null, null);
  Protobot.PartsManager.DestroyLoadedObjects();
  pt.GetMethod("Frames").Invoke(null, new object[] { 2 });
  var made = (System.Collections.Generic.List<GameObject>)rig.GetMethod("MecanumDrive").Invoke(null, new object[] { Vector3.zero, f.Length > 1 && f[1] == "swap", f.Length > 1 && f[1] == "omni" ? "OMNI-V2-4.00in" : f.Length > 1 && f[1] == "trac" ? "TWHL-V2-4.00in" : null });
  return "made " + made.Count;
}
if (f[0] == "step") { var n = int.Parse(f[1]); for (var i = 0; i < n; i += 10) pt.GetMethod("Frames").Invoke(null, new object[] { 10 }); return "stepped " + n; }
if (f[0] == "finish") return (string)rig.GetMethod("FinishMecanumDrive").Invoke(null, null);
if (f[0] == "lean") {
  foreach (var kv in parts) {
    if (!kv.Key.StartsWith("wheel")) continue;
    var mf = kv.Value.GetComponent<MeshFilter>();
    var axle = kv.Value.transform.InverseTransformDirection(Vector3.right);
    var a = new Vector3(Mathf.Abs(axle.x), Mathf.Abs(axle.y), Mathf.Abs(axle.z));
    var local = a.x >= a.y && a.x >= a.z ? Vector3.right : a.y >= a.z ? Vector3.up : Vector3.forward;
    sb.AppendLine(kv.Key + " " + kv.Value.GetComponent<Protobot.SavedObject>().id + " lean " + Protobot.Motion.Sandbox.RollerLean(mf.sharedMesh, local) + " about " + local);
  }
  var sys = Protobot.Motion.GearTrain.SystemOf(parts["motor front left"].GetComponent<Protobot.Motion.MotorDrive>());
  sb.AppendLine("front left system: " + (sys == null ? "none" : sys.rotors.Count + " rotors, parts " + string.Join(",", sys.rotors[0].parts.ConvertAll(p => p.name).ToArray())));
  return sb.ToString();
}
if (f[0] == "sim") { Protobot.Motion.Sandbox.TestSticks = () => (Vector2.zero, Vector2.zero); Protobot.Motion.Sandbox.Begin(); return "sim " + Protobot.Motion.Sandbox.Running; }
if (f[0] == "stop") { Protobot.Motion.Sandbox.TestSticks = null; Protobot.Motion.Sandbox.Stop(); return "stopped"; }
if (f[0] == "sticks") {
  var l = new Vector2(float.Parse(f[1], inv), float.Parse(f[2], inv));
  var r = new Vector2(float.Parse(f[3], inv), float.Parse(f[4], inv));
  Protobot.Motion.Sandbox.TestSticks = () => (l, r);
  return "sticks " + l + " " + r;
}
if (f[0] == "signs") {
  foreach (var ms in Protobot.Motion.Sandbox.StrafeSigns()) { var m = ms.Item1; sb.AppendLine(m.name + " " + Protobot.Motion.Controls.GivenName(m.gameObject) + " " + ms.Item2 + " cmd " + m.Command.ToString("F2") + " level " + m.Level.ToString("F2")); }
  sb.AppendLine("strafes " + Protobot.Motion.Sandbox.Strafes + " mecanum " + Protobot.Motion.Controls.HasMecanum());
  return sb.ToString();
}
if (f[0] == "set") {
  var fld = typeof(Protobot.Motion.Sandbox).GetField(f[1], System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
  if (fld.FieldType == typeof(bool)) fld.SetValue(null, f[2] == "1"); else fld.SetValue(null, float.Parse(f[2], inv));
  return f[1] + " = " + fld.GetValue(null);
}
if (f[0] == "read") {
  var plate = parts["plate"];
  var c = plate.GetComponent<Renderer>().bounds.center;
  var p = Protobot.Motion.Sandbox.SimPoint(plate, c);
  var fw = Protobot.Motion.Sandbox.SimDirection(plate, Vector3.forward);
  return "at " + (p - c).ToString("F2") + " heading " + (Mathf.Atan2(fw.x, fw.z) * Mathf.Rad2Deg).ToString("F1", inv);
}
return "?";
