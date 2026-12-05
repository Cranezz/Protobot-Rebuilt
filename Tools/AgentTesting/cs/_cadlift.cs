// Temp/cadlift.txt: "begin" | "begin hold" | "key P" | "run P" (both motors' Manual = P, mirrored motors given opposite signs) | "read" | "stop"
var cmd = System.IO.File.ReadAllText("Temp/cadlift.txt").Trim();
var motors = new System.Collections.Generic.List<Protobot.Motion.MotorDrive>(UnityEngine.Object.FindObjectsByType<Protobot.Motion.MotorDrive>(UnityEngine.FindObjectsSortMode.None));
if (cmd == "begin" || cmd == "begin hold" || cmd == "begin holdbase") {
    Protobot.Motion.Sandbox.Begin();
    if (cmd == "begin") return "running " + Protobot.Motion.Sandbox.Running + ", motors " + motors.Count;
    cmd = cmd.Substring(6);   // held before the first step (a tower with nothing under it fell a few inches between two calls)
}
// "holdbase": the base on the floor held instead (the DR4B file's floor frame, CCHL-1x2-20)
if (cmd == "holdbase") {
    foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None))
        if (o.id == "CCHL-1x2-20") { var rb = Protobot.Motion.Sandbox.BodyOf(o.gameObject); if (rb != null) { rb.isKinematic = true; return "held base " + rb.name; } }
    return "no base";
}
if (cmd == "hold") {
    // the lift's tower held still (the file has no drivetrain under it)
    foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None))
        if (o.id == "CCHL-1x2-17" || o.id == "CCHL-1x2-18") { var rb = Protobot.Motion.Sandbox.BodyOf(o.gameObject); if (rb != null) { rb.isKinematic = true; return "held " + rb.name; } }
    return "no tower";
}
if (cmd == "stop") { Protobot.Motion.Sandbox.Stop(); return "stopped"; }
// "key P": as pressing each motor's forward key: P, flipped when the motor is set reversed (the setup's directions).
if (cmd.StartsWith("key ")) {
    var p = float.Parse(cmd.Substring(4), System.Globalization.CultureInfo.InvariantCulture);
    var said = "";
    foreach (var m in motors) { m.Manual = p * (Protobot.Motion.Controls.Reversed(m.gameObject) ? -1f : 1f); said += Protobot.Motion.Controls.ForwardKey(m.gameObject) + (Protobot.Motion.Controls.Reversed(m.gameObject) ? " rev " : " ") ; }
    return "keys " + said;
}
if (cmd.StartsWith("run ")) {
    var p = float.Parse(cmd.Substring(4), System.Globalization.CultureInfo.InvariantCulture);
    foreach (var m in motors) m.Manual = p * UnityEngine.Mathf.Sign(UnityEngine.Vector3.Dot(m.transform.forward, UnityEngine.Vector3.forward));
    return "manual " + p;
}
// read: the lower arm's angle to the tower (each side), the middle links' height
var sb = new System.Text.StringBuilder();
var all = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None);
foreach (var side in new[] { -1f, 1f }) {
    UnityEngine.GameObject bar = null, tower = null, link = null;
    foreach (var o in all) {
        if (o.id == null || UnityEngine.Mathf.Sign(o.transform.position.z) != side) continue;
        var p = o.transform.position;
        if (o.id == "CCHL-1x2-30" && UnityEngine.Mathf.Abs(p.y - 12.1f) < 0.3f && UnityEngine.Mathf.Abs(p.x - 0.2f) < 0.5f) bar = o.gameObject;
        if ((o.id == "CCHL-1x2-17" || o.id == "CCHL-1x2-18") && tower == null) tower = o.gameObject;
        if (o.id == "CCHL-1x2-25") link = o.gameObject;
    }
    if (bar == null || tower == null) { sb.Append("side " + side + ": not found; "); continue; }
    var run = Protobot.Motion.Sandbox.Running;
    var a = run ? Protobot.Motion.Sandbox.SimDirection(bar, UnityEngine.Vector3.right) : UnityEngine.Vector3.right;
    var t = run ? Protobot.Motion.Sandbox.SimDirection(tower, UnityEngine.Vector3.up) : UnityEngine.Vector3.up;
    sb.Append("side " + side + ": arm " + (90f - UnityEngine.Vector3.Angle(a, t)).ToString("F1") + " deg from square to the tower");
    if (link != null) sb.Append(", link y " + (run ? Protobot.Motion.Sandbox.SimPoint(link, link.transform.position).y : link.transform.position.y).ToString("F2"));
    sb.Append("; ");
}
// any lift: each side's highest part middle (sides along the line between the first two motors), so a robot imported
// turned another way reads too
if (motors.Count >= 2) {
    var across = motors[1].transform.position - motors[0].transform.position; across.y = 0f; across.Normalize();
    var mid = (motors[0].transform.position + motors[1].transform.position) * 0.5f;
    var top = new float[] { float.MinValue, float.MinValue };
    var moved = new float[2]; var rise = new float[2];
    foreach (var o in all) {
        if (o.id == null || !o.gameObject.activeInHierarchy || o.GetComponent<Protobot.Motion.MotorDrive>() != null) continue;
        var at = Protobot.Motion.Sandbox.Running ? Protobot.Motion.Sandbox.SimPoint(o.gameObject, o.transform.position) : o.transform.position;
        var i = UnityEngine.Vector3.Dot(o.transform.position - mid, across) < 0f ? 0 : 1;
        top[i] = UnityEngine.Mathf.Max(top[i], at.y);
        var d = (at - o.transform.position).magnitude;
        if (d > moved[i]) { moved[i] = d; rise[i] = at.y - o.transform.position.y; }
    }
    sb.Append("top y " + top[0].ToString("F2") + " / " + top[1].ToString("F2") + ", most moved " + moved[0].ToString("F2") + " (up " + rise[0].ToString("F2") + ") / " + moved[1].ToString("F2") + " (up " + rise[1].ToString("F2") + "); ");
}
return sb + "motors " + string.Join(",", motors.ConvertAll(m => m.Command.ToString("F2")));
