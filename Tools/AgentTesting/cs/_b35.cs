// (Play, a build open) issue #35, a geared lift. Temp/b35.txt: "motors" (each motor: keys, side, its system) / "sim" / "drive P [KEY]"
// (non-drive motors at P) / "read" (fastest bodies) / "stop".
var cmd = System.IO.File.ReadAllText("Temp/b35.txt").Trim().Split(' ');
var nl = "\n"; var sb = new System.Text.StringBuilder();
if (cmd[0] == "motors") {
    foreach (var m in Protobot.Motion.MotorDrive.All) {
        if (m == null) continue;
        sb.Append(m.name + " " + m.transform.position.ToString("F2") + " side '" + Protobot.Motion.Controls.Side(m.gameObject) + "' keys " + Protobot.Motion.Controls.ForwardKey(m.gameObject) + "/" + Protobot.Motion.Controls.ReverseKey(m.gameObject) + " state " + m.GetComponent<Protobot.SavedObject>().state + nl);
    }
    return sb.ToString();
}
var lifts = new System.Collections.Generic.List<Protobot.Motion.MotorDrive>();
foreach (var m in Protobot.Motion.MotorDrive.All) if (m != null && Protobot.Motion.Controls.Side(m.gameObject) == "") lifts.Add(m);
if (cmd[0] == "sim") { if (!Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "simulating " + Protobot.Motion.Sandbox.Running + ", lift motors " + lifts.Count; }
if (cmd[0] == "stop") { foreach (var m in lifts) m.Manual = 0f; if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "stopped"; }
if (cmd[0] == "lift") { var q = float.Parse(cmd[1], System.Globalization.CultureInfo.InvariantCulture); var c = 0; foreach (var m in lifts) if (m.transform.position.y > 2f) { m.Manual = q * (Protobot.Motion.Controls.Reversed(m.gameObject) ? -1f : 1f); c++; } return "tower motors " + c + " at " + q; }
if (cmd[0] == "drive") { var p = float.Parse(cmd[1], System.Globalization.CultureInfo.InvariantCulture); foreach (var m in lifts) m.Manual = p; return "lift motors " + lifts.Count + " at " + p; }
var all = new System.Collections.Generic.List<Rigidbody>();
Rigidbody main = null;
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) {
    if (rb.gameObject.layer != 16 || rb.isKinematic) continue;
    all.Add(rb); if (main == null || rb.mass > main.mass) main = rb;
}
all.Sort((a, b) => b.linearVelocity.magnitude.CompareTo(a.linearVelocity.magnitude));
sb.Append("t " + Time.time.ToString("0.00") + " bodies " + all.Count + " main " + main.worldCenterOfMass.ToString("F2") + " tilt " + Quaternion.Angle(main.rotation, Quaternion.identity).ToString("0.0") + nl);
sb.Append("   highest " + all.Max(r => r.worldCenterOfMass.y).ToString("0.0") + nl);
for (var i = 0; i < 2 && i < all.Count; i++) sb.Append("   " + all[i].name + " v " + all[i].linearVelocity.magnitude.ToString("0.0") + " w " + all[i].angularVelocity.magnitude.ToString("0.0") + " m " + all[i].mass.ToString("0.000") + " at " + all[i].worldCenterOfMass.ToString("F1") + nl);
return sb.ToString();
