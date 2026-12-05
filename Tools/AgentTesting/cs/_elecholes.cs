// (Play) holes of the brain, battery and radio (world positions, axis, type), and the cross-members' holes under the brain
var sb = new System.Text.StringBuilder();
foreach (var id in new[] { "BRAN", "BTRY", "RDIO" }) {
    var p = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).First(s => s.id == id);
    var r = p.GetComponentsInChildren<Renderer>(); var b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds);
    sb.AppendLine(id + " box " + b.min.ToString("F2") + ".." + b.max.ToString("F2"));
    foreach (var h in p.GetComponentsInChildren<Protobot.HoleCollider>(true))
        sb.AppendLine("  " + h.transform.position.ToString("F2") + " fwd " + h.transform.forward.ToString("F1") + " " + h.holeData.size.x.ToString("F2") + " s " + h.transform.lossyScale.ToString("F2"));
}
return sb.ToString();
