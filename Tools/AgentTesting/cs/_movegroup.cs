// (Play) Temp/movegroup.txt = an id prefix: for each matching part, what moving it takes (old group vs GetMovingGroup), and
// parts with a Shaft left out of the old group. "all" = every structure part's counts.
var q = System.IO.File.ReadAllText("Temp/movegroup.txt").Trim();
var sb = new System.Text.StringBuilder();
var parts = Protobot.PartsManager.FindLoadedObjects();
sb.Append("parts " + parts.Count + "\n");
int n = 0;
foreach (var p in parts) {
    var s = p.GetComponent<Protobot.SavedObject>();
    if (s == null || !s.id.StartsWith(q)) continue;
    if (n++ >= 3) break;
    var oldG = Protobot.ConnectedObjExtensions.GetConnectedObjects(p, true);
    var newG = Protobot.ConnectedObjExtensions.GetMovingGroup(p, true);
    sb.Append(s.id + "#" + p.GetInstanceID() + ": old " + oldG.Count + " new " + newG.Count + "\n");
    var extra = new System.Collections.Generic.Dictionary<string,int>();
    foreach (var o in newG) if (!oldG.Contains(o)) { var id = o.GetComponent<Protobot.SavedObject>().id.Split('-')[0]; extra[id] = extra.ContainsKey(id) ? extra[id] + 1 : 1; }
    foreach (var kv in extra) sb.Append("   + " + kv.Key + " x" + kv.Value + "\n");
    var left = new System.Collections.Generic.Dictionary<string,int>();
    foreach (var o in parts) if (!newG.Contains(o)) { var id = o.GetComponent<Protobot.SavedObject>().id.Split('-')[0]; left[id] = left.ContainsKey(id) ? left[id] + 1 : 1; }
    sb.Append("   left behind:"); foreach (var kv in left) sb.Append(" " + kv.Key + "x" + kv.Value); sb.Append("\n");
}
return sb.ToString();
