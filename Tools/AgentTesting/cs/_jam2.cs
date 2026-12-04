// For each rotor fixed to its frame: the path of fastened neighbours from a locked part to a bearing part.
var sb = new System.Text.StringBuilder();
System.Func<UnityEngine.GameObject, string> N = g => g == null ? "null" : ((g.GetComponent<Protobot.SavedObject>() != null ? g.GetComponent<Protobot.SavedObject>().id : g.name) + "#" + (g.GetInstanceID() % 10000) + g.transform.position.ToString("F1"));
foreach (var r in Protobot.Motion.GearTrain.Rotors()) {
    if (!r.fixedToFrame) continue;
    var bearings = new System.Collections.Generic.HashSet<UnityEngine.GameObject>(r.bearings.Select(b => b.part));
    foreach (var m in r.motors) bearings.Add(m.gameObject);
    sb.Append("ROTOR " + N(r.shaft) + " parts: " + string.Join(", ", r.parts.Select(N)) + "\n  bearings: " + string.Join(", ", bearings.Select(N)) + "\n");
    var from = new System.Collections.Generic.Dictionary<UnityEngine.GameObject, UnityEngine.GameObject>();
    var q = new System.Collections.Generic.Queue<UnityEngine.GameObject>();
    foreach (var p in r.parts) if (p != r.shaft) { from[p] = null; q.Enqueue(p); }
    UnityEngine.GameObject hit = null, via = null;
    while (q.Count > 0 && hit == null) {
        var o = q.Dequeue();
        foreach (var n in Protobot.GroupManager.Neighbours(o)) {
            if (n == null || from.ContainsKey(n) || n.GetComponent<Protobot.Shaft>() != null || (bearings.Contains(n) && !N(n).Contains("1x2-15") && false)) continue;
            if (!Protobot.Motion.Linkage.Fastens(o, n)) continue;
            from[n] = o;
            if (bearings.Contains(n) && N(n).Contains("1x2-15")) { hit = n; break; }
            q.Enqueue(n);
        }
    }
    var path = new System.Collections.Generic.List<string>();
    for (var x = hit; x != null; x = from[x]) path.Add(N(x) + (from[x] != null ? (Protobot.CadImport.CadHold.IsHeld(x, from[x]) ? " <held> " : " <fastened> ") : ""));
    sb.Append("  path: " + string.Join("", path) + "\n");
}
return sb.ToString();
