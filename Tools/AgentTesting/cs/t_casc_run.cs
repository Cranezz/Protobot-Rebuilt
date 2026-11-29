// (Play, the rigged cascade open) Temp/cascrun.txt: "save" (to its file), "sim", "drive P" (the Lift motor at P, -1..1,
// as the Devices window's arrows do), "read" (stage heights now vs built, the rope, the motor), "stop".
var cmd = System.IO.File.ReadAllText("Temp/cascrun.txt").Trim().Split(' ');
var sb = new System.Text.StringBuilder();
var motorPart = Protobot.Builds.Timeline.Find(PlayerPrefs.GetInt("t_casc_motor"));
var motor = motorPart != null ? motorPart.GetComponent<Protobot.Motion.MotorDrive>() : null;
if (cmd[0] == "save") { UnityEngine.Object.FindAnyObjectByType<Protobot.Builds.BuildsManager>().SaveQuietly(); return "saved"; }
if (cmd[0] == "sim") { if (!Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "simulating " + Protobot.Motion.Sandbox.Running; }
if (cmd[0] == "stop") { if (motor != null) motor.Manual = 0f; if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "stopped"; }
if (cmd[0] == "drive") { motor.Manual = float.Parse(cmd[1], System.Globalization.CultureInfo.InvariantCulture); return "lift motor at " + motor.Manual; }
sb.Append("t " + Time.time.ToString("0.0") + " interlocks " + Protobot.Motion.Sandbox.Interlocks.Count + " motor level " + (motor != null ? motor.Level.ToString("0.00") : "-") + "\n");
var baseY = 0f;
foreach (var pair in new[] { new object[] { "base", 573 }, new object[] { "stage 1", 566 }, new object[] { "stage 2", 178 }, new object[] { "carriage", 116 } }) {
    var part = Protobot.Builds.Timeline.Find((int)pair[1]);
    var c = part.GetComponentInChildren<MeshRenderer>().bounds.center;
    var now = Protobot.Motion.Sandbox.Running ? Protobot.Motion.Sandbox.SimPoint(part, c) : c;
    var up = Protobot.Motion.Sandbox.Running ? Protobot.Motion.Sandbox.SimDirection(part, Vector3.up) : Vector3.up;
    if ((string)pair[0] == "base") baseY = now.y - c.y;
    sb.Append((string)pair[0] + ": " + (now.y - c.y - baseY).ToString("+0.00;-0.00") + "\" from built, tilt " + Vector3.Angle(up, Vector3.up).ToString("0.0") + "°\n");
}
foreach (var line in Protobot.Motion.StringLine.All) if (line != null) sb.Append("rope " + line.Describe().Replace('\n', ' ') + "\n");
return sb.ToString();
