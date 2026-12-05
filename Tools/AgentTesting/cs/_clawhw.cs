var nl = System.Environment.NewLine;
var mode = System.IO.File.Exists("Temp/clawhw.txt") ? System.IO.File.ReadAllText("Temp/clawhw.txt").Trim() : "info";
var claw = UnityEngine.Object.FindObjectsByType<Protobot.Motion.ClawMotion>(FindObjectsSortMode.None).OrderBy(c => c.transform.position.x).First();
var sb = new System.Text.StringBuilder();
if (mode == "add") {
    var made = Protobot.Motion.ClawHardware.Add(claw);
    sb.Append("made " + made.Count + ": " + string.Join(", ", made.GroupBy(m => m.GetComponent<Protobot.SavedObject>().id).Select(g => g.Key + " x" + g.Count())) + nl);
}
if (mode.StartsWith("open")) {
    var t = float.Parse(mode.Substring(5), System.Globalization.CultureInfo.InvariantCulture);
    claw.SetInstant(t);
}
sb.Append("claw at " + claw.transform.position.ToString("F2") + " opening " + claw.Opening.ToString("F1") + " gap " + claw.GapAt(claw.Opening).ToString("F2") + nl);
foreach (var f in claw.Fingers) {
    var riders = claw.Riders(f);
    sb.Append(f.name + " riders " + riders.Count + ": " + string.Join(", ", riders.GroupBy(r => r.GetComponent<Protobot.SavedObject>().id).Select(g => g.Key + " x" + g.Count())) + nl);
    foreach (var h in f.GetComponentsInChildren<Protobot.HoleCollider>(true))
        sb.Append("   hole " + claw.transform.InverseTransformPoint(h.transform.position).ToString("F3") + " part " + (h.holeData.part != null ? h.holeData.part.name : "null") + " detectors " + h.detectors.Count + nl);
}
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.Screw>(FindObjectsSortMode.None)) {
    var local = claw.transform.InverseTransformPoint(s.transform.position);
    if (local.magnitude > 6f) continue;
    var det = s.GetComponentInChildren<Protobot.HoleDetector>();
    sb.Append("screw " + local.ToString("F3") + " holes " + (det != null ? string.Join(",", det.GetObjects().Select(o => o.name)) : "none") + nl);
}
return sb.ToString();
