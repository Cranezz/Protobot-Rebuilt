var o = new System.Text.StringBuilder();
var names = new System.Collections.Generic.Dictionary<int, string>();
foreach (var uid in new[] { 573, 566, 178, 116 }) { var rb = Protobot.Motion.Sandbox.BodyOf(Protobot.Builds.Timeline.Find(uid)); if (rb != null) names[rb.GetInstanceID()] = uid == 573 ? "BASE" : uid == 566 ? "STAGE1" : uid == 178 ? "STAGE2" : "CARRIAGE"; }
foreach (var line in Protobot.Motion.StringLine.All) {
    if (line == null || !line.gameObject.activeInHierarchy) continue;
    o.Append("rope:");
    foreach (var n in line.nodes) {
        var part = n.post.part;
        var rb = Protobot.Motion.Sandbox.BodyOf(part);
        var id = part == null ? 0 : Protobot.Builds.Timeline.IdOf(part.GetComponent<Protobot.SavedObject>());
        o.Append(" #" + id + "->" + (rb == null ? "none" : names.TryGetValue(rb.GetInstanceID(), out var nm) ? nm : rb.mass.ToString("0.00") + "kg"));
    }
    o.Append("\n");
}
o.Append("loose: " + string.Join(", ", Protobot.Motion.Sandbox.LooseParts.Where(p => p != null).Select(p => "#" + Protobot.Builds.Timeline.IdOf(p.GetComponent<Protobot.SavedObject>()) + "->" + (names.TryGetValue(Protobot.Motion.Sandbox.BodyOf(p).GetInstanceID(), out var nn) ? nn : Protobot.Motion.Sandbox.BodyOf(p).mass.ToString("0.00")))));
return o.ToString();
