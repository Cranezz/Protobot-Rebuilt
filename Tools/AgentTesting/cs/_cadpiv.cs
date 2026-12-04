// joint screws in the build (position, axis, parts in their holes) and, for each bearing, coaxial holes of other parts within 2"
var sb = new System.Text.StringBuilder();
var all = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None);
foreach (var s in all) {
    var screw = s.GetComponent<Protobot.Screw>();
    if (screw == null) continue;
    var tok = Protobot.Motion.Dynamics.Token(s.gameObject, "joint");
    if (tok != "1") continue;
    var hd = s.GetComponentInChildren<Protobot.HoleDetector>();
    sb.Append("JOINT " + s.id + " at " + s.transform.position.ToString("F2") + " ax " + s.transform.forward.ToString("F2") + " holes:");
    if (hd != null) foreach (var h in hd.holes) if (h != null) { var o = h.GetComponentInParent<Protobot.SavedObject>(); sb.Append(" " + (o ? o.id : "?")); }
    sb.Append("\n");
}
var holes = UnityEngine.Object.FindObjectsByType<Protobot.HoleCollider>(UnityEngine.FindObjectsSortMode.None);
foreach (var s in all) {
    if (!s.id.StartsWith("BRNG")) continue;
    foreach (var h in s.GetComponentsInChildren<Protobot.HoleCollider>()) {
        var a = h.transform.forward; var p = h.transform.position;
        sb.Append("BRNG hole at " + p.ToString("F2") + " ax " + a.ToString("F2") + " size " + h.transform.lossyScale.ToString("F2") + ":");
        foreach (var o in holes) {
            var op = o.GetComponentInParent<Protobot.SavedObject>();
            if (op == s || op == null) continue;
            var d = o.transform.position - p;
            if (UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(o.transform.forward, a)) < 0.99f) continue;
            if (UnityEngine.Vector3.ProjectOnPlane(d, a).magnitude > 0.1f || UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(d, a)) > 2f) continue;
            sb.Append(" " + op.id + " along " + UnityEngine.Vector3.Dot(d, a).ToString("F2") + " sz " + o.transform.lossyScale.ToString("F2") + " " + o.holeType);
        }
        sb.Append("\n");
    }
}
return sb.ToString();
