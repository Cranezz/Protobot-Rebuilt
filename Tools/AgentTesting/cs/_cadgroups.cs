var parts = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None))
    if (s.gameObject.layer != 12 && s.gameObject.activeInHierarchy) parts.Add(s.gameObject);
var seen = new System.Collections.Generic.HashSet<UnityEngine.GameObject>();
var sb = new System.Text.StringBuilder();
foreach (var p in parts) {
    var id0 = p.GetComponent<Protobot.SavedObject>().id ?? "";
    if (seen.Contains(p) || id0.StartsWith("SCRW") || id0.StartsWith("NUT")) continue;
    var stack = new System.Collections.Generic.Stack<UnityEngine.GameObject>(); stack.Push(p); seen.Add(p);
    var kinds = new System.Collections.Generic.SortedDictionary<string, int>();
    while (stack.Count > 0) {
        var q = stack.Pop(); var id = q.GetComponent<Protobot.SavedObject>()?.id ?? q.name; var k = id.Split('-')[0];
        if (k != "SCRW" && k != "NUT") kinds[k] = kinds.TryGetValue(k, out var c) ? c + 1 : 1;
        foreach (var nb in Protobot.GroupManager.Neighbours(q)) if (nb != null && seen.Add(nb)) stack.Push(nb);
    }
    foreach (var kv in kinds) sb.Append(kv.Key + kv.Value + " ");
    sb.Append("| ");
}
return sb.ToString();
