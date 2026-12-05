// Each motor's middle hole (where and which way) and the shafts in the build (ends, axis), the build's box, and for each
// motor the nearest shaft line and how far it is.
var sb = new System.Text.StringBuilder();
var parts = Protobot.PartsManager.FindLoadedObjects();
var shafts = new System.Collections.Generic.List<(string id, Vector3 a, Vector3 b)>();
Bounds? box = null;
foreach (var p in parts) {
    foreach (var r in p.GetComponentsInChildren<Renderer>()) { if (box == null) box = r.bounds; else { var b0 = box.Value; b0.Encapsulate(r.bounds); box = b0; } }
    var id = p.GetComponent<Protobot.SavedObject>()?.id ?? "";
    if (!id.StartsWith("SHFT") && !id.Contains("Shaft") || id.Contains("Collar")) continue;
    var bb = new Bounds(p.transform.position, Vector3.zero);
    foreach (var r in p.GetComponentsInChildren<MeshRenderer>()) bb.Encapsulate(r.bounds);
    var axis = bb.size.x > bb.size.y && bb.size.x > bb.size.z ? Vector3.right : bb.size.y > bb.size.z ? Vector3.up : Vector3.forward;
    var half = Vector3.Scale(bb.extents, axis);
    shafts.Add((id, bb.center - half, bb.center + half));
}
sb.Append("box ").Append(box?.min).Append(" .. ").Append(box?.max).Append(" size ").Append(box?.size).Append('\n');
foreach (var s in shafts) sb.Append("shaft ").Append(s.id).Append(' ').Append(s.a.ToString("F2")).Append(" -> ").Append(s.b.ToString("F2")).Append('\n');
foreach (var p in parts) {
    var id = p.GetComponent<Protobot.SavedObject>()?.id ?? "";
    if (!id.StartsWith("MOTR")) continue;
    sb.Append("motor ").Append(id).Append(" at ").Append(p.transform.position.ToString("F2")).Append(" rot ").Append(p.transform.eulerAngles.ToString("F0")).Append('\n');
    foreach (var h in p.GetComponentsInChildren<Protobot.HoleCollider>()) {
        var hp = h.transform.position; var ha = h.transform.forward;
        var best = float.MaxValue; string near = "";
        foreach (var s in shafts) {
            var d = s.b - s.a; var t = Mathf.Clamp01(Vector3.Dot(hp - s.a, d) / d.sqrMagnitude);
            var dist = Vector3.Distance(hp, s.a + d * t);
            if (dist < best) { best = dist; near = s.id + " angle " + Vector3.Angle(d, ha).ToString("F0"); }
        }
        sb.Append("  hole ").Append(h.holeType).Append(" at ").Append(hp.ToString("F2")).Append(" axis ").Append(ha.ToString("F2"))
          .Append(" size ").Append(h.transform.lossyScale.ToString("F2")).Append(" nearest shaft ").Append(best.ToString("F2")).Append(" ").Append(near).Append('\n');
    }
}
return sb.ToString();
