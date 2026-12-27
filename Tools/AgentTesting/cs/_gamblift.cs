// (Play, a build open) Temp/gamblift.txt: "sim" / "drive P" (every motor with keys, not a drive side, at P) / "read"
// (ropes, fastest simulated body, highest body) / "stop".
var cmd = System.IO.File.ReadAllText("Temp/gamblift.txt").Trim().Split(' ');
var sb = new System.Text.StringBuilder();
var lifts = new System.Collections.Generic.List<Protobot.Motion.MotorDrive>();
foreach (var m in Protobot.Motion.MotorDrive.All) if (m != null && Protobot.Motion.Controls.Side(m.gameObject) == "") lifts.Add(m);
if (cmd[0] == "sim") { if (!Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "simulating " + Protobot.Motion.Sandbox.Running + ", lift motors " + lifts.Count; }
if (cmd[0] == "stop") { foreach (var m in lifts) m.Manual = 0f; if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "stopped"; }
if (cmd[0] == "drive") { var p = float.Parse(cmd[1], System.Globalization.CultureInfo.InvariantCulture); foreach (var m in lifts) m.Manual = p * (Protobot.Motion.Controls.ForwardKey(m.gameObject) == UnityEngine.InputSystem.Key.J ? -1f : 1f); return "lift motors at " + p; }
float fast = 0f, high = float.MinValue; string fastName = "";
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) {
    if (rb.gameObject.layer != 16 || rb.isKinematic) continue;
    if (rb.linearVelocity.magnitude > fast) { fast = rb.linearVelocity.magnitude; fastName = rb.name; }
    high = Mathf.Max(high, rb.worldCenterOfMass.y);
}
sb.Append("t " + Time.time.ToString("0.0") + " fastest " + fast.ToString("0.0") + " in/s (" + fastName + "), highest body " + high.ToString("0.00") + "\n");
{ var all = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(b => b.gameObject.layer == 16 && !b.isKinematic).OrderByDescending(b => b.mass).ToList();
  if (all.Count > 2) sb.Append("stage " + (all[1].worldCenterOfMass.y - all[0].worldCenterOfMass.y).ToString("0.00") + "\n"); }   // (the second heaviest body over the heaviest: a lift's first moving stage)
foreach (var line in Protobot.Motion.StringLine.All) if (line != null) sb.Append("rope " + (line.broken ? "BROKEN " : "") + line.Describe().Replace('\n', ' ') + "\n");
return sb.ToString();
