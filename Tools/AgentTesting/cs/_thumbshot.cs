// Play: a see-through picture of the build. Temp/thumb.txt: "fx fy fz OUT.png [motorDegrees]" (from = direction to the
// camera; motorDegrees: runs the first motor's system that far in build mode first, and back after).
var a = System.IO.File.ReadAllText("Temp/thumb.txt").Trim().Split('|');
var f = a[0].Split(' '); var from = new UnityEngine.Vector3(float.Parse(f[0]), float.Parse(f[1]), float.Parse(f[2]));
var outPath = a[1]; var deg = a.Length > 2 ? float.Parse(a[2]) : 0f;
Protobot.Motion.MotorRunner.Run run = null;
if (deg != 0f) {
  var rotors = Protobot.Motion.GearTrain.Rotors();
  foreach (var m in Protobot.Motion.MotorDrive.All) {
    if (m == null) continue; var sys = Protobot.Motion.GearTrain.SystemOf(m, rotors); if (sys == null) continue;
    string why; run = Protobot.Motion.MotorRunner.Begin(sys, m, out why); if (run != null) break;
  }
  if (run != null) Protobot.Motion.MotorRunner.Apply(run, deg);
}
var pic = new Protobot.Interface.RobotPicture();
int w = 1800, h = 1800;
pic.Fit(from, (float)w / h);
var rt = pic.Render(new UnityEngine.Color(0, 0, 0, 0), w, h);
var prev = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt;
var tex = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.RGBA32, false);
tex.ReadPixels(new UnityEngine.Rect(0, 0, w, h), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = prev;
System.IO.File.WriteAllBytes(outPath, tex.EncodeToPNG());
if (run != null) { Protobot.Motion.MotorRunner.Apply(run, -deg); Protobot.Motion.MotorRunner.End(run); }
return "saved " + outPath + (deg != 0 ? (run != null ? " (ran " + deg + ")" : " (no run)") : "");
