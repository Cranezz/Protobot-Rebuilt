// (Play, not simulating) every rope as built: its length, and each post nudged 0.03" along x, y, z (refused = NaN).
var o = new System.Text.StringBuilder();
foreach (var line in Protobot.Motion.StringLine.All) {
    if (line == null || !line.gameObject.activeInHierarchy) continue;
    var world = line.nodes.Select(n => (n.post.Center, n.post.Axis)).ToList();
    var basePath = Protobot.Motion.StringPath.Of(line.nodes, world, line.kind.PathRadius, line.turns);
    o.Append("rope " + (basePath.Valid ? basePath.tight.ToString("0.000") : "refused: " + basePath.problem) + "\n");
    for (var i = 0; i < world.Count; i++) {
        o.Append("  node " + i + " #" + Protobot.Builds.Timeline.IdOf(line.nodes[i].post.part.GetComponent<Protobot.SavedObject>()) + ":");
        for (var d = 0; d < 3; d++) foreach (var sgn in new[] { 1f, -1f }) {
            var w = new System.Collections.Generic.List<(Vector3, Vector3)>(world);
            var e = Vector3.zero; e[d] = 0.03f * sgn;
            w[i] = (world[i].Item1 + e, world[i].Item2);
            var p = Protobot.Motion.StringPath.Of(line.nodes, w, line.kind.PathRadius, line.turns);
            o.Append(" " + "xyz"[d] + (sgn > 0 ? "+" : "-") + (p.Valid ? (p.tight - basePath.tight).ToString("+0.000;-0.000") : "REFUSED(" + p.problem + ")"));
        }
        o.Append("\n");
    }
}
return o.ToString();
