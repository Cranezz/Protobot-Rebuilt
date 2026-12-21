var sb = new System.Text.StringBuilder();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.Screw>(FindObjectsSortMode.None)) {
    if (s.GetComponent<Protobot.SavedObject>().id != "SCRW-3/8in" || Mathf.Abs(s.transform.position.x + 1.86f) > 0.05f || s.transform.position.z > -24f) continue;
    var det = s.holeDetector; var col = det.GetComponent<CapsuleCollider>();
    sb.Append(s.transform.position.ToString("F3") + " detector on " + col.enabled + " h " + col.height + " at " + det.transform.position.ToString("F3") + " deleted " + s.gameObject.activeInHierarchy + " holes " + string.Join(", ", det.holes.Select(h => h.GetComponentInParent<Protobot.SavedObject>().id + "(" + h.detectors.Count + " mine " + h.detectors.Contains(det) + ")")) + "\n");
    foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.Screw>(FindObjectsSortMode.None)) if (o != s && (o.transform.position - s.transform.position).magnitude < 0.2f) sb.Append("    double of " + o.transform.position.ToString("F3") + ": " + det.DoubleOf(o.holeDetector) + " fwd dot " + Vector3.Dot(o.transform.forward, s.transform.forward) + "\n");
}
return sb.ToString();
