// (Play) #47: every tie's posts: hole/radius/axis, how far from a chain's line, what a chain sits near.
var o = new System.Text.StringBuilder();
foreach (var z in Protobot.Motion.ZipTie.All) {
    if (Protobot.Extensions.IsDeleted(z.gameObject)) continue;
    o.Append(z.GetComponent<Protobot.SavedObject>().state + " drawn " + (z.Shape != null && z.Shape.Valid) + "\n");
    foreach (var p in z.posts) {
        var d = 99f;
        foreach (var c in Protobot.Motion.ChainLoop.All) { var l = c.transform.InverseTransformPoint(p.Center); foreach (var q in c.Path.points) d = Mathf.Min(d, Vector3.Distance((Vector3)q, l)); }
        o.Append("   " + (p.part == null ? "none" : p.part.name) + " r " + p.radius.ToString("F3") + " hole " + p.hole + " axis " + p.axisLocal.ToString("F2") + " at " + p.Center.ToString("F2") + " chain line " + d.ToString("F2") + "\n");
    }
}

o.Append(Protobot.Motion.Sandbox.ChainTiesText() + "\ncaps " + Protobot.Motion.Sandbox.ChainTieCaps() + "\n"); return o.ToString();
