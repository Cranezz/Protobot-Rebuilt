// (Play, a build open) Temp/sp57.txt: "sim", "read", "stop". Every simulated body with 2+ parts or a channel: where it moved to and its turn since the start; the spacers' touching pairs.
var cmd = System.IO.File.ReadAllText("Temp/sp57.txt").Trim();
var sb = new System.Text.StringBuilder();
var S = typeof(Protobot.Motion.Sandbox);
if (cmd == "stop") { if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "stopped"; }
if (cmd == "sim") { if (!Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); }
foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) {
  if (o.id == null || !o.id.StartsWith("CCHL")) continue;
  var p = Protobot.Motion.Sandbox.SimPoint(o.gameObject, o.transform.position); var d = Protobot.Motion.Sandbox.SimDirection(o.gameObject, o.transform.forward);
  sb.Append(o.id + " built " + o.transform.position.ToString("F1") + " moved " + (p - o.transform.position).ToString("F2") + " turned " + Vector3.Angle(d, o.transform.forward).ToString("F1") + "\n");
}
return sb.ToString();
