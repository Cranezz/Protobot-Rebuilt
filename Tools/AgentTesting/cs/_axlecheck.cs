// Parts near the claw motor's socket line: id, position, middle hole and axis (the imported copy is the one away from the sample).
var sb = new System.Text.StringBuilder();
var c = new UnityEngine.Vector3(-0.751f, 2.891f, -3.275f);
foreach (var sp in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
    var go = sp.gameObject; if (!go.activeInHierarchy) continue;
    if ((go.transform.position - c).magnitude > 3f) continue;
    sb.Append(sp.id + " @" + go.transform.position.ToString("F3") + " fwd " + go.transform.forward.ToString("F3"));
    foreach (var h in go.GetComponentsInChildren<Protobot.HoleCollider>()) {
        var off = UnityEngine.Vector3.ProjectOnPlane(h.transform.position - c, UnityEngine.Vector3.up).magnitude;
        if (off < 0.2f) sb.Append(" | hole " + h.transform.position.ToString("F3") + " ax " + h.transform.forward.ToString("F3") + " off " + off.ToString("F3") + " sz " + h.transform.lossyScale.ToString("F2"));
    }
    sb.Append("\n");
}
return sb.ToString();
