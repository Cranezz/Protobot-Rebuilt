// The build's parts by height: lowest and highest five (id, box min/max y), and the overall box.
var list = new System.Collections.Generic.List<System.Tuple<string, float, float>>();
var all = new UnityEngine.Bounds(); var first = true;
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) {
    if (!s.gameObject.activeInHierarchy || s.id == null) continue;
    var rs = s.GetComponentsInChildren<MeshRenderer>(); if (rs.Length == 0) continue;
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    if (first) { all = b; first = false; } else all.Encapsulate(b);
    list.Add(System.Tuple.Create(s.id, b.min.y, b.max.y));
}
var sb = new System.Text.StringBuilder("box " + all.min.ToString("F1") + " - " + all.max.ToString("F1") + "\n");
foreach (var t in list.OrderBy(t => t.Item2).Take(5)) sb.Append("low ").Append(t.Item1).Append(' ').Append(t.Item2.ToString("F1")).Append('\n');
foreach (var t in list.OrderByDescending(t => t.Item3).Take(5)) sb.Append("high ").Append(t.Item1).Append(' ').Append(t.Item3.ToString("F1")).Append('\n');
return sb.ToString();
