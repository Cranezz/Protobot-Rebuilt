var sb = new System.Text.StringBuilder();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
    if (s.id == null || !s.id.StartsWith("MOTR")) continue;
    foreach (var h in s.GetComponentsInChildren<Protobot.HoleCollider>()) {
        if (h.transform.lossyScale.x < 0.3f) continue;
        sb.Append(s.id + " socket " + h.transform.position.ToString("F2") + " axis " + h.transform.forward.ToString("F2") + " depth " + h.transform.lossyScale.z.ToString("F2") + " occupied " + h.IsOccupied + ": ");
        foreach (var sh in UnityEngine.Object.FindObjectsByType<Protobot.Shaft>(UnityEngine.FindObjectsSortMode.None)) {
            var t = sh.transform; var d = UnityEngine.Vector3.ProjectOnPlane(t.position - h.transform.position, t.forward).magnitude;
            if (d > 1f) continue;
            var along = UnityEngine.Vector3.Dot(h.transform.position - t.position, t.forward);
            sb.Append(sh.GetComponent<Protobot.SavedObject>().id + " off " + d.ToString("F3") + " dot " + UnityEngine.Vector3.Dot(t.forward, h.transform.forward).ToString("F2") + " socket at " + along.ToString("F2") + " of " + sh.ShaftLength.ToString("F2") + "; ");
        }
        sb.Append(" || ");
    }
}
return sb.ToString();
