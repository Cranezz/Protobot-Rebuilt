// For the first rotor fixed to its frame: the shortest chain of fastened neighbours (GroupManager + Linkage.Fastens, as
// Dynamics.Fastened walks) from a locked part to each part it turns in, with how each link is made (held, screw...).
var sb = new System.Text.StringBuilder();
System.Func<GameObject, string> N = g => g == null ? "null" : ((g.GetComponent<Protobot.SavedObject>()?.id ?? g.name) + g.transform.position.ToString("F1"));
foreach (var r in Protobot.Motion.GearTrain.Rotors()) {
    if (!r.fixedToFrame) continue;
    var locked = r.parts.Where(p => p != null && p != r.shaft).ToList();
    var prev = new System.Collections.Generic.Dictionary<GameObject, GameObject>();
    var queue = new System.Collections.Generic.Queue<GameObject>();
    foreach (var l in locked) { prev[l] = null; queue.Enqueue(l); }
    while (queue.Count > 0) {
        var at = queue.Dequeue();
        foreach (var n in Protobot.GroupManager.Neighbours(at)) {
            if (n == null || prev.ContainsKey(n) || !Protobot.Motion.Linkage.Fastens(at, n) || n.GetComponent<Protobot.Shaft>() != null) continue;
            prev[n] = at; queue.Enqueue(n);
        }
    }
    sb.Append("ROTOR ").Append(N(r.shaft)).Append('\n');
    foreach (var b in r.bearings.Select(x => x.part).Distinct()) {
        if (!prev.ContainsKey(b)) { sb.Append("  ").Append(N(b)).Append(": not reached\n"); continue; }
        var chain = new System.Collections.Generic.List<string>();
        for (var at = b; at != null; at = prev[at]) chain.Add(N(at) + (Protobot.CadImport.CadHold.IsHeld(at, prev[at]) ? " <held>" : prev[at] != null ? " <fastened>" : ""));
        sb.Append("  ").Append(string.Join(" - ", chain)).Append('\n');
    }
    break;
}
return sb.ToString();
