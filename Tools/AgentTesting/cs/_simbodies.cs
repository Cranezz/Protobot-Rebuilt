// While simulating: each body (parts, kinematic, largest move of its parts and their ids).
var by = new System.Collections.Generic.Dictionary<UnityEngine.Rigidbody, System.Collections.Generic.List<Protobot.SavedObject>>();
foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
    if (o.id == null || !o.gameObject.activeInHierarchy) continue;
    var rb = Protobot.Motion.Sandbox.BodyOf(o.gameObject); if (rb == null) continue;
    if (!by.TryGetValue(rb, out var l)) by[rb] = l = new System.Collections.Generic.List<Protobot.SavedObject>();
    l.Add(o);
}
var sb = new System.Text.StringBuilder();
foreach (var kv in by.OrderByDescending(k => k.Value.Max(o => (Protobot.Motion.Sandbox.SimPoint(o.gameObject, o.transform.position) - o.transform.position).magnitude))) {
    var mv = kv.Value.Max(o => (Protobot.Motion.Sandbox.SimPoint(o.gameObject, o.transform.position) - o.transform.position).magnitude);
    sb.Append(kv.Key.name).Append(kv.Key.isKinematic ? " KIN" : "").Append(" mass ").Append(kv.Key.mass.ToString("F2")).Append(" moved ").Append(mv.ToString("F1")).Append(": ");
    sb.Append(string.Join(", ", kv.Value.Take(7).Select(o => o.id + o.transform.position.ToString("F0")))).Append(kv.Value.Count > 7 ? " +" + (kv.Value.Count - 7) : "").Append('\n');
}
return sb.ToString();
