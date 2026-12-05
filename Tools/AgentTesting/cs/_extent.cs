var parts = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(s => s.gameObject.activeInHierarchy).ToList();
var list = parts.Select(s => { Bounds? b = null; foreach (var r in s.GetComponentsInChildren<Renderer>()) { if (b == null) b = r.bounds; else { var q = b.Value; q.Encapsulate(r.bounds); b = q; } } return (s.id, b.Value); }).ToList();
var sb = new System.Text.StringBuilder();
sb.Append("z min: " + string.Join(", ", list.OrderBy(x => x.Item2.min.z).Take(3).Select(x => x.Item1 + " " + x.Item2.min.z.ToString("F2"))) + "\n");
sb.Append("z max: " + string.Join(", ", list.OrderByDescending(x => x.Item2.max.z).Take(3).Select(x => x.Item1 + " " + x.Item2.max.z.ToString("F2"))) + "\n");
sb.Append("x: " + list.Min(x => x.Item2.min.x).ToString("F2") + ".." + list.Max(x => x.Item2.max.x).ToString("F2") + " y: " + list.Min(x => x.Item2.min.y).ToString("F2") + ".." + list.Max(x => x.Item2.max.y).ToString("F2"));
return sb.ToString();
