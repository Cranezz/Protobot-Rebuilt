// What lies on each motor's socket line (holes within 0.3" of it, and shafts near it), for CAD import checks.
var s = "";
var parts = UnityEngine.Object.FindObjectsByType<Protobot.Builds.SavedObject>(UnityEngine.FindObjectsSortMode.None).Select(o => o.gameObject).ToList();
foreach (var m in parts) {
    var id = m.name;
    if (m.GetComponent<Protobot.Motion.MotorDrive>() == null) continue;
    var mid = m.GetComponentsInChildren<HoleCollider>().FirstOrDefault(h => UnityEngine.Mathf.Min(UnityEngine.Mathf.Abs(h.transform.lossyScale.x), UnityEngine.Mathf.Abs(h.transform.lossyScale.y)) > 0.3f);
    if (mid == null) { s += m.name + ": no socket\n"; continue; }
    var p = mid.transform.position; var a = mid.transform.forward.normalized;
    s += m.name + " socket " + p.ToString("F2") + " along " + a.ToString("F2") + "\n";
    foreach (var o in parts) {
        if (o == m) continue;
        foreach (var c in o.GetComponentsInChildren<HoleCollider>()) {
            var d = UnityEngine.Vector3.ProjectOnPlane(c.transform.position - p, a).magnitude;
            if (d > 0.6f) continue;
            var t = UnityEngine.Vector3.Dot(c.transform.position - p, a);
            if (UnityEngine.Mathf.Abs(t) > 6) continue;
            s += "   " + o.name + " hole off " + d.ToString("F2") + " t " + t.ToString("F2") + " par " + UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(c.transform.forward, a)).ToString("F3") + "\n";
        }
        if (o.name.Contains("SHFT") || o.name.Contains("Shaft")) {
            var r = o.GetComponentInChildren<UnityEngine.Renderer>();
            if (r == null) continue;
            var d = UnityEngine.Vector3.ProjectOnPlane(r.bounds.center - p, a).magnitude;
            if (d < 1.5f) s += "   shaft " + o.name + " centre off line " + d.ToString("F2") + " t " + UnityEngine.Vector3.Dot(r.bounds.center - p, a).ToString("F2") + " ext " + r.bounds.extents.ToString("F2") + "\n";
        }
    }
}
return s;
