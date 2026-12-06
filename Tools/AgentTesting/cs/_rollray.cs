var c = System.IO.File.ReadAllText("Temp/rollrig.txt").Trim().Split(' ');
var at = new UnityEngine.Vector3(float.Parse(c[0]), float.Parse(c[1]), float.Parse(c[2]));
var m = typeof(Protobot.Motion.BandRollerTool).GetMethod("SprocketAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var s = "";
foreach (var dir in new[] { UnityEngine.Vector3.down, UnityEngine.Vector3.back, new UnityEngine.Vector3(0.3f, -1f, -0.4f).normalized }) {
  var target = at + UnityEngine.Vector3.up * 1.85f;
  if (dir == UnityEngine.Vector3.back) target = at + UnityEngine.Vector3.forward * 1.85f;
  var ray = new UnityEngine.Ray(target - dir * 20f, dir);
  var rim = (Protobot.Motion.BandRoller.Rim)m.Invoke(null, new object[] { ray });
  s += "ray " + dir + ": " + (rim == null ? "nothing" : rim.part.name + " " + rim.teeth + "T partners " + Protobot.Motion.BandRoller.Partners(rim).Count) + "\n";
}
return s;
