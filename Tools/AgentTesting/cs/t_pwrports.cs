// lists the blind/through openings HoleScanner finds on the brain and the battery models (inches, in the part's space)
var o = new System.Text.StringBuilder();
foreach (var id in new[] { "BRAN", "BTRY" }) {
    var type = Protobot.PartsManager.GetPartType(id);
    if (type == null) { o.Append(id + ": no type\n"); continue; }
    var gen = type.GetComponent<Protobot.PartGenerator>();
    var mesh = gen.GetMesh();
    if (mesh == null || !mesh.isReadable) { o.Append(id + ": mesh unreadable\n"); continue; }
    o.Append(id + " bounds " + mesh.bounds.min.ToString("F2") + " - " + mesh.bounds.max.ToString("F2") + " verts " + mesh.vertexCount + "\n");
    var holes = Protobot.Geometry.HoleScanner.Scan(mesh.vertices.Select(v => v * 0.0254f).ToList(), mesh.triangles);
    foreach (var h in holes) {
        var a = h.size / 0.0254f; var b = h.size2 > 0 ? h.size2 / 0.0254f : a;
        if (Mathf.Max(a, b) < 0.15f) continue;
        o.Append((h.through ? "through " : "blind ") + (h.square ? "sq " : "rd ") + a.ToString("F3") + " x " + b.ToString("F3") + " at " + (h.entry / 0.0254f).ToString("F2") + " axis " + h.axis.ToString("F2") + " depth " + (h.depth / 0.0254f).ToString("F2") + "\n");
    }
}
return o.ToString();
