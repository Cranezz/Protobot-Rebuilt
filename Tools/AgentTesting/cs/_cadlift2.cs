// lists each CCHL's build and sim height, plus the sandbox's bodies
var sb = new System.Text.StringBuilder();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
    if (s.id == null) continue;
    var y = Protobot.Motion.Sandbox.SimPoint(s.gameObject, s.transform.position).y;
    if (y < -5 || s.id.StartsWith("CCHL") || s.id.StartsWith("MOTR")) sb.Append(s.id + " build " + s.transform.position.y.ToString("F2") + " sim " + y.ToString("F2") + "; ");
}
return sb.ToString();
