// What's in the build after an import: parts by kind, screws (joints), and how many separate groups they make.
var counts = new System.Collections.Generic.SortedDictionary<string, int>();
int screws = 0, joints = 0, nuts = 0;
var parts = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
    var g = s.gameObject;
    if (g.layer == 12 || !g.activeInHierarchy) continue;
    parts.Add(g);
    var id = s.id ?? g.name;
    var kind = id.Split('-')[0];
    counts[kind] = counts.TryGetValue(kind, out var c) ? c + 1 : 1;
    if (g.GetComponent<Protobot.Screw>() != null) { screws++; if (Protobot.Motion.Linkage.IsJoint(g)) joints++; }
}
var seen = new System.Collections.Generic.HashSet<UnityEngine.GameObject>();
var groups = 0; var biggest = 0;
foreach (var p in parts) {
    if (seen.Contains(p) || p.GetComponent<Protobot.Screw>() != null || (p.GetComponent<Protobot.SavedObject>().id ?? "").StartsWith("NUT")) continue;
    var stack = new System.Collections.Generic.Stack<UnityEngine.GameObject>(); stack.Push(p); seen.Add(p); var n = 0;
    while (stack.Count > 0) { var q = stack.Pop(); n++; foreach (var nb in Protobot.GroupManager.Neighbours(q)) if (nb != null && seen.Add(nb)) stack.Push(nb); }
    groups++; if (n > biggest) biggest = n;
}
var sb = new System.Text.StringBuilder();
foreach (var kv in counts) sb.Append(kv.Key + " " + kv.Value + ", ");
return sb + "| screws " + screws + " (joints " + joints + ") | groups " + groups + ", biggest " + biggest;
