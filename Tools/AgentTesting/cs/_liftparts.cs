// lists the lift sample's long structure parts (ids, positions, sizes) and the string posts' parts
var sb = new System.Text.StringBuilder();
foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) {
  if (o.id == null || !o.gameObject.activeInHierarchy) continue;
  var r = o.GetComponentInChildren<Renderer>(); if (r == null) continue;
  var size = r.bounds.size; if (Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < 6f) continue;
  sb.Append(o.id + " at " + o.transform.position.ToString("F2") + " box " + r.bounds.min.ToString("F2") + "-" + r.bounds.max.ToString("F2") + "\n");
}
foreach (var l in Protobot.Motion.StringLine.All) if (l != null) sb.Append("line: " + string.Join(" | ", l.nodes.Select(n => n.post.part != null ? n.post.part.GetComponent<Protobot.SavedObject>().id + "@" + n.post.part.transform.position.ToString("F1") : "-")) + "\n");
return sb.ToString();
