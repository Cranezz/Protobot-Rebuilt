// (Play) How an imported robot moves in the simulation. Temp/cadmove.txt: "begin" | "run P" (every motor's Manual = P) |
// "read" / "list" (the C-channels' heights now vs built, the lowest/highest, and how far the joint screws' two sides are apart) | "stop"
var cmd = System.IO.File.ReadAllText("Temp/cadmove.txt").Trim();
var motors = new System.Collections.Generic.List<Protobot.Motion.MotorDrive>(UnityEngine.Object.FindObjectsByType<Protobot.Motion.MotorDrive>(UnityEngine.FindObjectsSortMode.None));
if (cmd == "begin") {
    foreach (var d in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Dialog>(UnityEngine.FindObjectsSortMode.None)) d.Close();
    Protobot.Motion.Sandbox.Begin(); return "running " + Protobot.Motion.Sandbox.Running + ", motors " + motors.Count;
}
if (cmd == "stop") { Protobot.Motion.Sandbox.Stop(); return "stopped"; }
if (cmd.StartsWith("run ")) {
    var p = float.Parse(cmd.Substring(4), System.Globalization.CultureInfo.InvariantCulture);
    foreach (var m in motors) m.Manual = p * UnityEngine.Mathf.Sign(UnityEngine.Vector3.Dot(m.transform.forward, motors[0].transform.forward));
    return "manual " + p + " on " + motors.Count;
}
var sb = new System.Text.StringBuilder("running " + Protobot.Motion.Sandbox.Running + "; ");
float lo = 1e9f, hi = -1e9f, moved = 0f; string movedName = ""; var detail = new System.Text.StringBuilder();
foreach (var so in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
    if (so.id == null || !so.id.StartsWith("CCHL")) continue;
    var r = so.GetComponent<UnityEngine.Renderer>();
    if (r == null) continue;
    var c = r.bounds.center;
    var now = Protobot.Motion.Sandbox.Running ? Protobot.Motion.Sandbox.SimPoint(so.gameObject, c) : c;
    lo = UnityEngine.Mathf.Min(lo, now.y); hi = UnityEngine.Mathf.Max(hi, now.y);
    var d = (now - c).magnitude;
    if (d > moved) { moved = d; movedName = so.name; }
    if (cmd == "list" && d > 1f) detail.Append(so.name + " " + so.id + " at " + c.ToString("F1") + " now " + now.ToString("F1") + "; ");
}
sb.Append("channels' middles y " + lo.ToString("F2") + " to " + hi.ToString("F2") + ", most moved " + moved.ToString("F2") + "\" (" + movedName + ")");
var worst = 0f;
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.Screw>(UnityEngine.FindObjectsSortMode.None)) {
    if (!Protobot.Motion.Linkage.IsJoint(s.gameObject) || !Protobot.Motion.Sandbox.Running) continue;
    foreach (var next in Protobot.GroupManager.Neighbours(s.gameObject)) {
        var gap = (Protobot.Motion.Sandbox.SimPoint(next, s.transform.position) - Protobot.Motion.Sandbox.SimPoint(s.gameObject, s.transform.position)).magnitude;
        worst = UnityEngine.Mathf.Max(worst, gap);
    }
}
sb.Append("; joint screws apart at most " + worst.ToString("F3") + "\"; motors " + string.Join(",", motors.Select(m => m.Level.ToString("F2"))));
return sb.ToString() + " | " + detail;
