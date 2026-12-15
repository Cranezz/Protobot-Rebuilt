var sb = new System.Text.StringBuilder();
foreach (var line in Protobot.Motion.StringLine.All) {
    if (line == null) continue;
    sb.Append("string " + line.name + "\n");
    foreach (var n in line.nodes) {
        var p = n.post;
        if (p == null) { sb.Append("  (no post)\n"); continue; }
        var s = p.part != null ? p.part.GetComponent<Protobot.SavedObject>() : null;
        sb.Append("  " + (s != null ? s.id : "?") + " center " + p.Center.ToString("F2") + " r " + p.radius.ToString("0.000") + " axis " + (p.HasAxis ? p.Axis.ToString("F2") : "-") + "\n");
        // other parts with a hole through that point
        foreach (var h in Physics.OverlapSphere(p.Center, 0.05f, 1 << 11)) { var hc = h.GetComponentInParent<Protobot.SavedObject>(); if (hc != null && hc.gameObject != (p.part)) sb.Append("     also there: " + hc.id + "\n"); }
    }
}
return sb.ToString();
