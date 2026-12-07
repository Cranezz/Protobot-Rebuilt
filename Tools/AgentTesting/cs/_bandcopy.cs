// (Play, simulating) each band post's part: where its drawn copy is vs where SimPoint puts its middle
var sb = new System.Text.StringBuilder();
foreach (var b in Protobot.Motion.ElasticBand.All) {
    foreach (var p in b.posts) {
        if (p.part == null) continue;
        var r = p.part.GetComponentInChildren<Renderer>();
        if (r == null) continue;
        var src = r.bounds.center;
        var sim = Protobot.Motion.Sandbox.SimPoint(p.part, src);
        var copy = System.Linq.Enumerable.FirstOrDefault(Protobot.Motion.Sandbox.CopiesOf(r));
        var off = copy != null ? (copy.bounds.center - sim).magnitude : -1f;
        if (off > 0.05f || off < 0) sb.Append(p.part.name + " copy off " + off.ToString("F2") + "\n");
    }
}
return sb.Length == 0 ? "all posts' copies where SimPoint says" : sb.ToString();
