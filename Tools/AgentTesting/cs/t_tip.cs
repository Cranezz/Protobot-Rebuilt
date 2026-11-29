// (Play) does a fast robot tip when it speeds up or stops hard? Temp/tip.txt: "open FILE" (a sample build, frames for
// its screws), "run" (Simulate, full forward from rest for 60 stepped frames, then full reverse for 60, then stop):
// the chassis' pitch (degrees, + nose up) and speed every 5 frames, and the most it pitched each way.
var file = System.IO.Path.Combine(Application.dataPath, "../Temp/tip.txt");
var cmd = System.IO.File.Exists(file) ? System.IO.File.ReadAllText(file).Trim() : "run";
var inv = System.Globalization.CultureInfo.InvariantCulture;
var pt = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor");
if (cmd.StartsWith("open ")) {
  var close = GameObject.Find("Close Button"); if (close != null) close.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
  if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Stop();
  Protobot.PartsManager.DestroyLoadedObjects();
  var data = Protobot.Builds.BuildFile.Read(@"C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Sample Builds/" + cmd.Substring(5) + ".pbb");
  Protobot.Builds.SceneBuild.GenerateBuild(data);
  for (var i = 0; i < 30; i++) pt.GetMethod("Frames").Invoke(null, new object[] { 10 });
  return "parts " + data.parts.Length;
}
var parts = Protobot.PartsManager.FindLoadedObjects().Where(o => o != null).ToList();
// the chassis: the heaviest body's part (a drive channel); forward = the build's +z
var chassis = parts.Where(o => o.GetComponent<Protobot.SavedObject>().id.StartsWith("CCHL")).OrderBy(o => o.transform.position.y).First();
var sb = new System.Text.StringBuilder();
if (!Protobot.Motion.Sandbox.Running) { Protobot.Motion.Sandbox.Begin(); pt.GetMethod("Frames").Invoke(null, new object[] { 20 }); }
float maxUp = 0f, maxDown = 0f; var last = Protobot.Motion.Sandbox.SimPoint(chassis, chassis.transform.position); var lastT = Time.time;
System.Action<string, float, int> Phase = (name, power, frames) => {
  Protobot.Motion.Sandbox.TestSticks = () => (new Vector2(0f, power), new Vector2(0f, power));
  for (var f = 0; f < frames; f += 5) {
    pt.GetMethod("Frames").Invoke(null, new object[] { 5 });
    var fwd = Protobot.Motion.Sandbox.SimDirection(chassis, Vector3.forward);
    var pitch = Mathf.Asin(Mathf.Clamp(fwd.y, -1f, 1f)) * Mathf.Rad2Deg;
    maxUp = Mathf.Max(maxUp, pitch); maxDown = Mathf.Min(maxDown, pitch);
    var p = Protobot.Motion.Sandbox.SimPoint(chassis, chassis.transform.position);
    var dt = Mathf.Max(1e-4f, Time.time - lastT); var v = Vector3.Dot(p - last, Vector3.forward) / dt; last = p; lastT = Time.time;
    if (f % 15 == 0) sb.AppendLine(name + " f" + f + " pitch " + pitch.ToString("F2", inv) + " speed " + v.ToString("F1", inv) + " in/s");
  }
};
Phase("forward", 1f, 60);
Phase("reverse", -1f, 60);
Phase("stop", 0f, 30);
Protobot.Motion.Sandbox.TestSticks = null;
sb.AppendLine("most nose up " + maxUp.ToString("F2", inv) + " deg, most nose down " + maxDown.ToString("F2", inv) + " deg");
return sb.ToString();
