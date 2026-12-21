// (Play) issue #33: each string's drawn line: its slack, its points' box and how far they stray sideways (x/z) from
// the posts' box.
var sb = new System.Text.StringBuilder();
foreach (var s in Protobot.Motion.StringLine.All) {
    if (s == null || s.Line == null || s.Line.Count == 0) continue;
    var lo = s.Line[0]; var hi = s.Line[0];
    foreach (var p in s.Line) { if (float.IsInfinity(p.x)) continue; lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
    var plo = new Vector3(1e9f, 1e9f, 1e9f); var phi = -plo;
    foreach (var n in s.nodes) { var c = n.post.Center; plo = Vector3.Min(plo, c); phi = Vector3.Max(phi, c); }
    var stray = Mathf.Max(Mathf.Max(plo.x - lo.x, hi.x - phi.x), Mathf.Max(plo.z - lo.z, hi.z - phi.z));
    sb.Append(s.name + " slack " + s.Slack.ToString("F2") + " points " + s.Line.Count + " box " + lo.ToString("F2") + "-" + hi.ToString("F2") + " posts " + plo.ToString("F2") + "-" + phi.ToString("F2") + " stray " + stray.ToString("F2") + " below " + (plo.y - lo.y).ToString("F2") + System.Environment.NewLine);
}
return sb.ToString();
