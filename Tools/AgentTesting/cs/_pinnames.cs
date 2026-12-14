// Lists the Override light field's notable children (goals, pins, cups, loaders, toggles, tape) with field-frame centers.
var def = Resources.LoadAll<Protobot.Game.GameDefinition>("Games").First(g => g.title == "Override");
var sb = new System.Text.StringBuilder();
foreach (var pf in new[] { def.fieldLight, def.field }) {
  sb.Append("== " + pf.name + "\n");
  var names = new System.Collections.Generic.Dictionary<string,int>();
  foreach (var t in pf.GetComponentsInChildren<Transform>(true)) {
    var n = t.name; var key = n.Length > 12 ? n.Substring(0, 12) : n;
    if (n.StartsWith("276-9250-840") || n.StartsWith("276-9250-80x") || n.StartsWith("276-9250-81x") || n.StartsWith("276-9250-830") || n.StartsWith("276-9250-120") || n.ToLower().Contains("tape") ) {
      if (pf == def.field && !n.ToLower().Contains("tape")) continue;
      var p = t.position; sb.Append(n + "  parent " + t.parent.name + "  pos(" + (-p.x).ToString("F1") + "," + (-p.z).ToString("F1") + "," + p.y.ToString("F1") + ") children " + t.childCount + "\n");
    }
  }
  var mats = new System.Collections.Generic.HashSet<string>();
  foreach (var r in pf.GetComponentsInChildren<MeshRenderer>(true)) foreach (var m in r.sharedMaterials) if (m) mats.Add(m.name);
  sb.Append("materials: " + string.Join(", ", mats) + "\n");
  sb.Append("top children: " + string.Join(", ", System.Linq.Enumerable.Range(0, pf.transform.childCount).Select(i => pf.transform.GetChild(i).name).Take(40)) + "\n");
}
return sb.ToString();
