// (Play) #48: strings on pulleys. Temp/strs.txt: "state" (each string: its posts; at each round one how far off the groove's
// middle the string comes and goes, how far its coil reaches out and along the axle, and how deep the string's middle is inside
// the pulley's own metal at worst) / "turns N" / "kind KEY" (every string) / "pull" (inches per degree of a drum's turn).
var cmd = System.IO.File.ReadAllText("Temp/strs.txt").Trim().Split(' ');
var o = new System.Text.StringBuilder();
foreach (var line in Resources.FindObjectsOfTypeAll<Protobot.Motion.StringLine>()) {
    if (line == null || !line.gameObject.scene.IsValid() || !line.gameObject.activeInHierarchy || Protobot.Extensions.IsDeleted(line.gameObject)) continue;
    if (cmd[0] == "turns") line.turns = float.Parse(cmd[1], System.Globalization.CultureInfo.InvariantCulture);
    if (cmd[0] == "kind") line.UseKind(Protobot.Motion.StringKind.Of(cmd[1]));
    if (cmd[0] != "state" && cmd[0] != "pull") { line.Refresh(true); o.Append(line.name + " turns " + line.turns + " " + line.kind.key + "\n"); continue; }
    var path = Protobot.Motion.StringLine.PathOf(line.nodes, line.kind, line.turns);
    o.Append(line.name + " " + line.kind.key + " turns " + line.turns.ToString("F2") + " length " + line.length.ToString("F3") + " tight " + path.tight.ToString("F3") + " wound " + path.wound.ToString("F3") + " valid " + path.Valid + "\n");
    if (!path.Valid) continue;
    for (var i = 0; i < line.nodes.Count; i++) {
        var node = line.nodes[i];
        var axis = node.post.Axis.normalized; var c = node.post.Center;
        o.Append("  " + i + " " + (node.post.part != null ? node.post.part.name : "none") + (node.spool ? " SPOOL" : "") + (node.Round ? " round r " + node.post.radius.ToString("F3") : " point") + " at " + c.ToString("F2"));
        if (node.Round) {
            if (i < path.spans.Count) o.Append(" leaves " + Vector3.Dot(path.spans[i].a - c, axis).ToString("F3"));
            if (i > 0) o.Append(" arrives " + Vector3.Dot(path.spans[i - 1].b - c, axis).ToString("F3"));
            var pts = new System.Collections.Generic.List<Vector3>(path.pieces[i * 2]);
            if (node.spool) foreach (var coil in path.coils) if (coil.Count > 0 && (coil[0] - c).magnitude < node.post.radius + 1.5f) pts.AddRange(coil);
            var mf = node.post.part != null ? node.post.part.GetComponent<MeshFilter>() : null;
            Vector3[] v = mf != null && mf.sharedMesh.isReadable ? mf.sharedMesh.vertices : new Vector3[0]; int[] tr = v.Length > 0 ? mf.sharedMesh.triangles : new int[0];
            for (var k = 0; k < v.Length; k++) v[k] = mf.transform.TransformPoint(v[k]) - c;
            float outMost = 0f, lo = 9f, hi = -9f, deep = -9f; string where = "";
            var seen = new System.Collections.Generic.Dictionary<int, float>();
            foreach (var p in pts) {
                var s = Vector3.Dot(p - c, axis); var rho = Vector3.ProjectOnPlane(p - c, axis).magnitude;
                outMost = Mathf.Max(outMost, rho); lo = Mathf.Min(lo, s); hi = Mathf.Max(hi, s);
                var bin = Mathf.RoundToInt(s / 0.01f); float most;
                if (!seen.TryGetValue(bin, out most)) {
                    most = 0f;
                    for (var t = 0; t + 2 < tr.Length; t += 3) for (var e = 0; e < 3; e++) {
                        Vector3 a = v[tr[t + e]], b = v[tr[t + (e + 1) % 3]]; float ta = Vector3.Dot(a, axis) - bin * 0.01f, tb = Vector3.Dot(b, axis) - bin * 0.01f;
                        if (ta * tb > 0f) continue;
                        var q = Vector3.Lerp(a, b, Mathf.Abs(ta - tb) < 1e-7f ? 0f : ta / (ta - tb));
                        most = Mathf.Max(most, Vector3.ProjectOnPlane(q, axis).magnitude);
                    }
                    seen[bin] = most;
                }
                if (most - rho > deep) { deep = most - rho; where = s.ToString("F2"); }
            }
            o.Append(" | out to " + (outMost - node.post.radius).ToString("F3") + " along " + lo.ToString("F3") + ".." + hi.ToString("F3") + " middle in metal " + deep.ToString("F3") + " at " + where);
        }
        o.Append("\n");
    }
}
return o.ToString();
