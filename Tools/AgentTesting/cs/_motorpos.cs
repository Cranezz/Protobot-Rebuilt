var sb = new System.Text.StringBuilder();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
    if (s.id == null || !s.id.StartsWith("MOTR")) continue;
    var t = s.transform; sb.Append(s.id + " at " + t.position.ToString("F2") + " fwd " + t.forward.ToString("F2") + " up " + t.up.ToString("F2") + "; holes: ");
    foreach (var h in s.GetComponentsInChildren<Protobot.HoleCollider>()) {
        var best = 9f; string near = "";
        foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.HoleCollider>(UnityEngine.FindObjectsSortMode.None)) {
            if (o.holeData.part == s.gameObject || o.holeData.part == null) continue;
            if (UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(o.transform.forward, h.transform.forward)) < 0.95f) continue;
            var d = UnityEngine.Vector3.ProjectOnPlane(o.transform.position - h.transform.position, h.transform.forward).magnitude;
            if (d < best) { best = d; near = o.holeData.part.name + " along " + UnityEngine.Vector3.Dot(o.transform.position - h.transform.position, h.transform.forward).ToString("F2"); }
        }
        sb.Append(h.holeType + " " + h.transform.lossyScale.x.ToString("F3") + " off " + best.ToString("F3") + " (" + near + "); ");
    }
    sb.Append(" || ");
}
return sb.ToString();
