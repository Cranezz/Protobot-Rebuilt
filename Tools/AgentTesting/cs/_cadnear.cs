// for every part whose id is in Temp/cadnear.txt: each hole, and other parts' coaxial holes within 1.5" (gap = faces apart)
var want = System.IO.File.ReadAllText("Temp/cadnear.txt").Trim();
var sb = new System.Text.StringBuilder();
var all = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None);
var holes = UnityEngine.Object.FindObjectsByType<Protobot.HoleCollider>(UnityEngine.FindObjectsSortMode.None);
foreach (var s in all) {
    if (s.id != want) continue;
    sb.Append("== " + s.id + " at " + s.transform.position.ToString("F2") + "\n");
    foreach (var h in s.GetComponentsInChildren<Protobot.HoleCollider>()) {
        var a = h.transform.forward; var p = h.transform.position; var hh = UnityEngine.Mathf.Abs(h.transform.lossyScale.z) / 2f;
        var line = "";
        foreach (var o in holes) {
            var op = o.GetComponentInParent<Protobot.SavedObject>();
            if (op == s || op == null) continue;
            if (UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(o.transform.forward, a)) < 0.99f) continue;
            var d = o.transform.position - p;
            if (UnityEngine.Vector3.ProjectOnPlane(d, a).magnitude > 0.06f) continue;
            var gap = UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(d, a)) - hh - UnityEngine.Mathf.Abs(o.transform.lossyScale.z) / 2f;
            if (gap > 1.5f) continue;
            line += " " + op.id + " gap " + gap.ToString("F2");
        }
        if (line != "") sb.Append("  hole " + p.ToString("F2") + " ax " + a.ToString("F1") + ":" + line + "\n");
    }
}
return sb.ToString();
