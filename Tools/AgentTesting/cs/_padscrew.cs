// (Play) the claw's pad screws: the holes each detector holds, and the claw's holes on its line (part, position, size, occupied by)
var sb = new System.Text.StringBuilder();
var claw = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).First(s => s.id.Contains("V5 Claw"));
var clawHoles = claw.GetComponentsInChildren<Protobot.HoleCollider>(true);
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) {
    if (s.id != "SCRW-1.00in") continue;
    var det = s.GetComponentInChildren<Protobot.HoleDetector>();
    var t = s.transform;
    sb.Append(s.id + "#" + s.uid + " holds: " + string.Join(", ", det.holes.Where(h => h != null).Select(h => h.GetComponentInParent<Protobot.SavedObject>().id.Replace("VXMOTIONPARTS-", "") + "@" + Vector3.Dot(h.transform.position - t.position, t.forward).ToString("0.00"))) + "\n");
    foreach (var h in clawHoles) {
        var off = Vector3.ProjectOnPlane(h.transform.position - t.position, t.forward).magnitude;
        if (off < 0.1f && Mathf.Abs(Vector3.Dot(h.transform.forward, t.forward)) > 0.9f)
            sb.Append("   claw hole under " + h.transform.parent.name + " @" + Vector3.Dot(h.transform.position - t.position, t.forward).ToString("0.00") + " scale " + h.transform.lossyScale.ToString("F3") + " occupied " + h.IsOccupied + " by this " + h.IsOccupiedBy(det) + "\n");
    }
}
return sb.ToString();
