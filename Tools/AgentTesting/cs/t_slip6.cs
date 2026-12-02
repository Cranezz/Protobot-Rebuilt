// (Play) Slip gear on the 6-motor drive (build 128). Temp/slip6.txt: "load" (the sample, not tied to its file), "prep N"
// (N teeth off the front-left wheel's 60T, the left inner channel grounded, the floor 30" down), "sim", "drive P" (left
// motors), "read" (the front-left wheel and the middle-left wheel, turned to the grounded channel), "stop".
var cmd = System.IO.File.ReadAllText("Temp/slip6.txt").Trim();
var inv = System.Globalization.CultureInfo.InvariantCulture;
var f = cmd.Split(' ');
var all = new System.Collections.Generic.List<Protobot.SavedObject>(UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None));
System.Func<string, float, float, GameObject> Pick = (prefix, side, z) => { GameObject best = null; var bd = 1e9f; foreach (var s in all) { if (s.id == null || !s.id.StartsWith(prefix)) continue; var c = s.GetComponent<Renderer>() != null ? s.GetComponent<Renderer>().bounds.center : s.transform.position; if (Mathf.Sign(c.x) != side) continue; var d = Mathf.Abs(c.z - z); if (d < bd) { bd = d; best = s.gameObject; } } return best; };
if (f[0] == "load") {
  var close = GameObject.Find("Close Button"); if (close != null) close.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
  Protobot.Motion.Sandbox.Stop();
  Protobot.PartsManager.DestroyLoadedObjects();
  var data = Protobot.Builds.BuildFile.Read(@"C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Sample Builds/6 Motor Drive (3.25 omni, 360 rpm).pbb");
  Protobot.Builds.SceneBuild.GenerateBuild(data);
  return "parts " + data.parts.Length;
}
var gear = Pick("GEAR-High Strength-60T", -1f, -5f);
var wheel = Pick("OMNI", -1f, -5f);
var mid = Pick("OMNI", -1f, -1f);
GameObject channel = null; var near = 1e9f;
foreach (var s in all) if (s.id != null && s.id.StartsWith("CCHL") && s.transform.position.x < 0 && Mathf.Abs(s.transform.position.x + 5.75f) < near) { near = Mathf.Abs(s.transform.position.x + 5.75f); channel = s.gameObject; }
if (f[0] == "prep") {
  Protobot.Tools.GearTeeth.Gear g;
  if (!Protobot.Tools.GearTeeth.Measure(gear, out g)) return "can't measure";
  var teeth = new System.Collections.Generic.List<int>(); for (var i = 0; i < int.Parse(f[1]); i++) teeth.Add(i);
  var res = Protobot.Tools.GearTeeth.Apply(gear, g, teeth);
  Protobot.Motion.Dynamics.SetToken(channel, "ground", "1");
  typeof(Protobot.Motion.Sandbox).GetField("FloorHeight", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).SetValue(null, -30f);
  return res.Item1 + " " + res.Item2 + "; grounded " + channel.name + " at x " + channel.transform.position.x.ToString("F2");
}
if (f[0] == "sim") { Protobot.Motion.Sandbox.Begin(); return "sim " + Protobot.Motion.Sandbox.Running; }
if (f[0] == "stop") {
  Protobot.Motion.Sandbox.Stop();
  typeof(Protobot.Motion.Sandbox).GetField("FloorHeight", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).SetValue(null, null);
  return "stopped";
}
if (f[0] == "drive") {
  var n = 0;
  foreach (var m in UnityEngine.Object.FindObjectsByType<Protobot.Motion.MotorDrive>(FindObjectsSortMode.None)) if (m.transform.position.x < 0) { m.Manual = float.Parse(f[1], inv); n++; }
  return "drive " + f[1] + " on " + n;
}
if (f[0] == "read") {
  System.Func<GameObject, float> Turn = p => { var a = Protobot.Motion.Sandbox.SimDirection(p, p.transform.up); var c = Protobot.Motion.Sandbox.SimDirection(channel, Vector3.up); var cf = Protobot.Motion.Sandbox.SimDirection(channel, Vector3.forward); return Mathf.Atan2(Vector3.Dot(a, cf), Vector3.Dot(a, c)) * Mathf.Rad2Deg; };
  return "front wheel " + Turn(wheel).ToString("F1", inv) + " middle wheel " + Turn(mid).ToString("F1", inv) + " | " + Protobot.Motion.Sandbox.CouplingsText();
}
return "?";
