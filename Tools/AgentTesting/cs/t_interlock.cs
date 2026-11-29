// (Play, a build open) railless lift test. Temp/interlock.txt: "sim" starts Simulate; "read": the interlocks made and
// where each of the given parts' bodies are now (uids after "read", e.g. "read 566 178 116": a channel of each stage);
// "stop" stops it.
var cmd = System.IO.File.ReadAllText("Temp/interlock.txt").Trim().Split(' ');
var sb = new System.Text.StringBuilder();
if (cmd[0] == "sim") { if (!Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "simulating " + Protobot.Motion.Sandbox.Running; }
if (cmd[0] == "stop") { if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "stopped"; }
sb.Append("interlocks " + Protobot.Motion.Sandbox.Interlocks.Count + "\n");
foreach (var il in Protobot.Motion.Sandbox.Interlocks)
    sb.Append("  " + il.a.GetComponent<Protobot.SavedObject>().uid + " on " + il.b.GetComponent<Protobot.SavedObject>().uid + " down " + il.down.ToString("0.00") + " up " + il.up.ToString("0.00") + "\n");
for (var k = 1; k < cmd.Length; k++) {
    var part = Protobot.Builds.Timeline.Find(int.Parse(cmd[k]));
    if (part == null) { sb.Append(cmd[k] + " not found\n"); continue; }
    var now = Protobot.Motion.Sandbox.SimPoint(part, part.GetComponentInChildren<MeshRenderer>().bounds.center);
    sb.Append(cmd[k] + " built at " + part.GetComponentInChildren<MeshRenderer>().bounds.center.ToString("F2") + " now " + now.ToString("F2") + "\n");
}
return sb.ToString();
