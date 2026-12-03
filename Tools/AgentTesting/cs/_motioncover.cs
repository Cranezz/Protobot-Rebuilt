// Play: every Motion-section part in the parts list vs the parts in the scene: writes Temp/motioncover.txt (MISSING lines).
var ids = new System.Collections.Generic.HashSet<string>();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None))
  if (s != null && s.gameObject.activeInHierarchy && s.id != null) ids.Add(s.id);
var sb = new System.Text.StringBuilder(); int have = 0, miss = 0;
foreach (var n in Protobot.Interface.PartsCatalog.Nodes) {
  if (n.section != "Motion") continue;
  foreach (var leaf in n.Leaves()) {
    if (leaf.typeId == null) { sb.AppendLine("(action) " + n.name + " / " + leaf.name + " " + leaf.action); continue; }
    var id = leaf.typeId + (leaf.p1 != null ? "-" + leaf.p1 : "") + (leaf.p2 != null ? "-" + leaf.p2 : "");
    var found = false;
    foreach (var x in ids) if (x == id || x.StartsWith(id + "-") || (leaf.p2 == null && leaf.p1 != null && x.StartsWith(leaf.typeId + "-" + leaf.p1))) { found = true; break; }
    if (found) have++; else { miss++; sb.AppendLine("MISSING " + n.name + " / " + leaf.name + "  " + id); }
  }
}
sb.Insert(0, "have " + have + " missing " + miss + "\n");
System.IO.File.WriteAllText("Temp/motioncover.txt", sb.ToString());
return "have " + have + " missing " + miss;
