// (Play, a build open) issue #33: a cascade lift strung with one string over a post. Temp/b33.txt: "sim" / "drive P"
// (motors with keys at P, the J key's way = down) / "read" (string, stage slides, fastest body, the main body) / "stop".
var cmd = System.IO.File.ReadAllText("Temp/b33.txt").Trim().Split(' ');
var lifts = new System.Collections.Generic.List<Protobot.Motion.MotorDrive>();
foreach (var m in Protobot.Motion.MotorDrive.All)
    if (m != null && Protobot.Motion.Controls.Side(m.gameObject) == "" && (Protobot.Motion.Controls.ForwardKey(m.gameObject) == UnityEngine.InputSystem.Key.J || Protobot.Motion.Controls.ForwardKey(m.gameObject) == UnityEngine.InputSystem.Key.K)) lifts.Add(m);
if (cmd[0] == "sim") { typeof(Protobot.Motion.Sandbox).GetField("DebugStrings", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).SetValue(null, true); if (!Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "simulating " + Protobot.Motion.Sandbox.Running + ", lift motors " + lifts.Count; }
if (cmd[0] == "stop") { foreach (var m in lifts) m.Manual = 0f; if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "stopped"; }
if (cmd[0] == "drive") {
    var p = float.Parse(cmd[1], System.Globalization.CultureInfo.InvariantCulture);
    foreach (var m in lifts) m.Manual = p * (Protobot.Motion.Controls.ForwardKey(m.gameObject) == UnityEngine.InputSystem.Key.J ? -1f : 1f);
    return "lift motors at " + p;
}
var nl = System.Environment.NewLine;
var sb = new System.Text.StringBuilder();
Rigidbody main = null; float fast = 0f; string fastName = "";
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) {
    if (rb.gameObject.layer != 16 || rb.isKinematic) continue;
    if (main == null || rb.mass > main.mass) main = rb;
    if (rb.linearVelocity.magnitude > fast) { fast = rb.linearVelocity.magnitude; fastName = rb.name; }
}
sb.Append("t " + Time.time.ToString("0.00") + " main " + (main ? main.worldCenterOfMass.ToString("F2") : "-") + " fastest " + fast.ToString("0.0") + " (" + fastName + ")" + nl);
sb.Append("slides");
foreach (var j in UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None)) {
    if (j.xMotion != ConfigurableJointMotion.Limited || j.yMotion != ConfigurableJointMotion.Locked || j.angularXMotion != ConfigurableJointMotion.Locked || j.connectedBody == null) continue;
    var a = j.GetComponent<Rigidbody>(); var b = j.connectedBody;
    var axis = a.transform.TransformDirection(j.axis).normalized;
    var t = Vector3.Dot(a.transform.TransformPoint(j.anchor) - b.transform.TransformPoint(j.connectedAnchor), axis);
    sb.Append(" " + a.name + "~" + b.name + " " + t.ToString("0.00") + "/" + j.linearLimit.limit.ToString("0.00") + " v" + Vector3.Dot(a.linearVelocity - b.linearVelocity, axis).ToString("0.0") + ";");
}
sb.Append(nl);
foreach (var line in Protobot.Motion.StringLine.All) if (line != null) sb.Append("string " + (line.broken ? "BROKEN " : "") + line.Describe().Replace('\n', ' ') + nl);
try { sb.Append("cascade " + Protobot.Motion.Sandbox.CascadeRopesText() + nl); } catch (System.Exception e) { sb.Append("cascade ? " + e.Message + nl); }
sb.Append("interlocks " + Protobot.Motion.Sandbox.Interlocks.Count + nl);
if (cmd[0] == "bodies") {
    try { sb.Append("ties " + Protobot.Motion.Sandbox.ChainTiesText() + nl); } catch (System.Exception e) { sb.Append("ties ? " + e.Message + nl); }
    foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
        if (rb.gameObject.layer == 16 && !rb.isKinematic) sb.Append("body " + rb.GetInstanceID() + " m " + rb.mass.ToString("F3") + " at " + rb.worldCenterOfMass.ToString("F2") + " v " + rb.linearVelocity.ToString("F1") + " w " + rb.angularVelocity.magnitude.ToString("F1") + nl);
}
if (Protobot.Motion.Sandbox.Running) sb.Append("strdbg " + Protobot.Motion.Sandbox.StringDebug() + nl);
return sb.ToString();
