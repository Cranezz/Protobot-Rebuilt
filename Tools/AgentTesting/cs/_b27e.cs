// (Play) Temp/b27.txt: "start", "power P" (the two chain motors, Manual), "read" (tied stage heights + ties), "stop".
var cmd = System.IO.File.ReadAllText("Temp/b27.txt").Trim().Split(' ');
var sb = new System.Text.StringBuilder();
var chainMotors = Protobot.Motion.MotorDrive.All.Where(m => m != null && Mathf.Abs(m.transform.position.x + 10.2f) < 0.3f && m.transform.position.y > 7.5f).ToList();
if (cmd[0] == "start") { Protobot.Motion.Sandbox.Begin(); sb.Append("running " + Protobot.Motion.Sandbox.Running + " ties " + Protobot.Motion.Sandbox.ChainTies.Count + "\n"); foreach (var t in Protobot.Motion.Sandbox.ChainTies) sb.Append("  tie " + t.part.name + " k " + t.k + "\n"); }
if (cmd[0] == "power") foreach (var m in chainMotors) m.Manual = float.Parse(cmd[1]) * (m.transform.position.z < -31f ? 1f : -1f);
if (cmd[0] == "stop") { if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); }
foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) {
  if (o.id == null || !(o.id.StartsWith("CCHL-1x2-30") || o.id.StartsWith("CCHL-1x2-6"))) continue;
  var p = Protobot.Motion.Sandbox.SimPoint(o.gameObject, o.transform.position);
  sb.Append(o.id + " built " + o.transform.position.ToString("F1") + " now dy " + (p.y - o.transform.position.y).ToString("F2") + "\n");
}
foreach (var m in chainMotors) sb.Append("motor cmd " + m.Command.ToString("F2") + " level " + m.Level.ToString("F2") + "\n");
foreach (var t in UnityEngine.Object.FindObjectsByType<Protobot.Motion.ZipTie>(FindObjectsSortMode.None)) sb.Append("zip valid " + (t.Shape != null && t.Shape.Valid) + " " + t.Shape?.problem + "\n");
return sb.ToString();
