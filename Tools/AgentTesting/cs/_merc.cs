// (Play) Temp/merc.txt: "sim" | "stick LX LY" (left stick, arcade) | "stop" | "read": the heaviest body's pose and speed,
// the fastest bodies (speed, spin) and the robot's bodies count.
var cmd = System.IO.File.ReadAllText("Temp/merc.txt").Trim().Split(' ');
var S = typeof(Protobot.Motion.Sandbox);
if (cmd[0] == "sim") { if (!Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "simulating " + Protobot.Motion.Sandbox.Running; }
if (cmd[0] == "stop") { Protobot.Motion.Sandbox.TestSticks = null; if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "stopped"; }
if (cmd[0] == "stick") {
    var lx = float.Parse(cmd[1], System.Globalization.CultureInfo.InvariantCulture); var ly = float.Parse(cmd[2], System.Globalization.CultureInfo.InvariantCulture);
    if (lx == 0 && ly == 0) Protobot.Motion.Sandbox.TestSticks = null;
    else Protobot.Motion.Sandbox.TestSticks = () => (new Vector2(lx, ly), Vector2.zero);
    return "stick " + lx + "," + ly;
}
var bodies = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 16).ToList();
if (bodies.Count == 0) return "no bodies";
var main = bodies.OrderByDescending(b => b.mass).First();
var sb = new System.Text.StringBuilder();
sb.Append("t " + Time.time.ToString("0.00") + " bodies " + bodies.Count + " main m " + main.mass.ToString("0.00") + " at " + main.worldCenterOfMass.ToString("F2") + " v " + main.linearVelocity.ToString("F1") + " w " + main.angularVelocity.ToString("F1") + " tilt " + Vector3.Angle(main.transform.up, Vector3.up).ToString("0.0") + "\n");
foreach (var rb in bodies.OrderByDescending(r => r.angularVelocity.magnitude).Take(6)) {
    var src = string.Join(",", rb.GetComponentsInChildren<Renderer>().Take(4).Select(r => r.name.Replace("(Clone)", "")));
    sb.Append("  " + rb.name + " m " + rb.mass.ToString("0.000") + " v " + rb.linearVelocity.magnitude.ToString("0") + " w " + rb.angularVelocity.magnitude.ToString("0") + " rel " + (rb.linearVelocity - main.GetPointVelocity(rb.worldCenterOfMass)).magnitude.ToString("0.0") + " [" + src + "]\n");
}
return sb.ToString();
