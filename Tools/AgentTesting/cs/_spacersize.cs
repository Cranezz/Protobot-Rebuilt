// (Play) every part in Hardware > Spacers: its catalog name, id and measured outer diameter / length (inches).
var r = "";
foreach (var n in Protobot.Interface.PartsCatalog.Nodes) {
  if (n.name != "Spacers") continue;
  foreach (var g in n.children) foreach (var leaf in g.Leaves()) {
    var id = leaf.typeId + (leaf.p1 != null ? "-" + leaf.p1 : "") + (leaf.p2 != null ? "-" + leaf.p2 : "");
    GameObject o = null;
    try { o = Protobot.PartsManager.GeneratePart(id, new Vector3(9000, 9000, 9000), Quaternion.identity); } catch (System.Exception e) { r += g.name + " | " + leaf.name + " | " + id + " ERR " + e.Message + "\n"; continue; }
    var b = new Bounds(); bool first = true;
    foreach (var mr in o.GetComponentsInChildren<MeshRenderer>()) { if (first) { b = mr.bounds; first = false; } else b.Encapsulate(mr.bounds); }
    var s = b.size; var d = new float[] { s.x, s.y, s.z }; System.Array.Sort(d);
    r += g.name + " | " + leaf.name + " | " + id + " | OD " + d[1].ToString("F3") + " " + d[2].ToString("F3") + " len " + d[0].ToString("F3") + "\n";
    UnityEngine.Object.DestroyImmediate(o);
  }
}
return r;
