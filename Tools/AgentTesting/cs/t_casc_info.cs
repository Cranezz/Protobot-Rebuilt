// (Play, a build open) what a cascade is made of: strings (kind, length, nodes: part, spool/round), slide trucks, motors
// and their systems, and the build's tight groups (bodies) with their sizes and parts.
var sb = new System.Text.StringBuilder();
var parts = Protobot.PartsManager.FindLoadedObjects().Where(p => p != null && p.layer != LayerMask.NameToLayer("Deleted")).ToList();
sb.Append("parts " + parts.Count + "\n");
foreach (var line in Protobot.Motion.StringLine.All) {
    if (line == null || line.gameObject.layer == LayerMask.NameToLayer("Deleted")) continue;
    sb.Append("STRING " + line.kind.key + " len " + line.length.ToString("0.00") + " turns " + line.turns.ToString("0.0") + " nodes " + line.nodes.Count + "\n");
    foreach (var n in line.nodes) sb.Append("   " + (n.post.part != null && n.post.part.GetComponent<Protobot.SavedObject>() != null ? n.post.part.GetComponent<Protobot.SavedObject>().id + " uid " + n.post.part.GetComponent<Protobot.SavedObject>().uid : n.post.part != null ? n.post.part.name : "(point)") + " at " + n.post.Center.ToString("F2") + " r " + n.post.radius.ToString("0.000") + (n.spool ? " SPOOL" : "") + (n.Round ? " round" : "") + "\n");
}
foreach (var t in UnityEngine.Object.FindObjectsByType<Protobot.Motion.SlideTruck>(UnityEngine.FindObjectsSortMode.None))
    sb.Append("TRUCK " + t.name + " member " + (t.Member != null ? t.Member.name : "none") + "\n");
var rotors = Protobot.Motion.GearTrain.Rotors();
foreach (var m in Protobot.Motion.MotorDrive.Live()) {
    var sys = Protobot.Motion.GearTrain.SystemOf(m, rotors);
    sb.Append("MOTOR " + m.Number + " rpm " + m.Rpm + " side " + Protobot.Motion.Controls.Side(m.gameObject) + " at " + m.transform.position.ToString("F1") + (sys == null ? " (no shaft)" : " rotors " + sys.rotors.Count + " parts " + string.Join(",", sys.rotors.SelectMany(r => r.parts).Where(p => p != null && p.GetComponent<Protobot.SavedObject>() != null).Select(p => p.GetComponent<Protobot.SavedObject>().id).Distinct().Take(8))) + "\n");
}
// tight groups: what's screwed together (GroupManager)
var seen = new System.Collections.Generic.HashSet<GameObject>();
var groups = new System.Collections.Generic.List<System.Collections.Generic.List<GameObject>>();
foreach (var p in parts) {
    if (seen.Contains(p)) continue;
    var g = new System.Collections.Generic.List<GameObject>();
    var q = new System.Collections.Generic.Queue<GameObject>(); q.Enqueue(p); seen.Add(p);
    while (q.Count > 0) { var x = q.Dequeue(); g.Add(x); foreach (var n in Protobot.GroupManager.Neighbours(x)) if (n != null && n.layer != LayerMask.NameToLayer("Deleted") && seen.Add(n)) q.Enqueue(n); }
    groups.Add(g);
}
sb.Append("GROUPS " + groups.Count + "\n");
foreach (var g in groups.OrderByDescending(g => g.Count).Take(25)) {
    var b = new Bounds(g[0].transform.position, Vector3.zero);
    foreach (var x in g) foreach (var r in x.GetComponentsInChildren<MeshRenderer>()) b.Encapsulate(r.bounds);
    var ids = g.Select(x => x.GetComponent<Protobot.SavedObject>() != null ? x.GetComponent<Protobot.SavedObject>().id : x.name).GroupBy(s => s.Split('-')[0]).Select(k => k.Key + "x" + k.Count());
    sb.Append(" " + g.Count + " parts, box " + b.min.ToString("F1") + " - " + b.max.ToString("F1") + " : " + string.Join(" ", ids.Take(12)) + "\n");
}
return sb.ToString();
