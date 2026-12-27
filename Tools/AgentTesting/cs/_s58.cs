// (Play, a build open) #58 probe. Temp/s58.txt: "sim" / "read" (each string's run: frame, moving points, slack, pull; the
// bodies its points are on: speed, how far they moved since sim) / "stop".
var cmd = System.IO.File.ReadAllText("Temp/s58.txt").Trim().Split(' ');
var sb = new System.Text.StringBuilder();
var sandbox = typeof(Protobot.Motion.Sandbox);
sandbox.GetField("DebugStrings", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, true);
if (cmd[0] == "sim") { if (!Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "simulating " + Protobot.Motion.Sandbox.Running; }
if (cmd[0] == "stop") { if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "stopped"; }
sb.Append("t " + Time.time.ToString("0.00") + "\n");
foreach (var s in Protobot.Motion.Sandbox.Strings()) sb.Append(s.line.name + " slack " + s.slack.ToString("F3") + " pull " + s.tension.ToString("F1") + " peak " + s.peak.ToString("F1") + " broken " + s.broken + " moving " + s.moving + "\n");
sb.Append(Protobot.Motion.Sandbox.StringDebug());
float fast = 0f; string fastName = "";
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) {
    if (rb.isKinematic) continue;
    var v = rb.linearVelocity.magnitude + rb.angularVelocity.magnitude * 3f;
    if (v > fast) { fast = v; fastName = rb.name + " v " + rb.linearVelocity.magnitude.ToString("F1") + " w " + rb.angularVelocity.magnitude.ToString("F1") + " m " + rb.mass.ToString("F3"); }
}
sb.Append("fastest " + fastName + "\n");
return sb.ToString();
