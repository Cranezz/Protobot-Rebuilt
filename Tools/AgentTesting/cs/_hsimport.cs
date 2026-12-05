// Edit mode: Tools > Protobot > Import Field, then Build Game Definitions; reports the High Stakes prefabs' layout.
UnityEditor.EditorApplication.ExecuteMenuItem("Tools/Protobot/Import Field");
UnityEditor.EditorApplication.ExecuteMenuItem("Tools/Protobot/Build Game Definitions");
var sb = new System.Text.StringBuilder();
foreach (var p in new[]{"Assets/Protobot/Field/High Stakes/High Stakes Field.prefab","Assets/Protobot/Field/High Stakes/High Stakes Field (light).prefab"}) {
  var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);
  if (go == null) { sb.AppendLine("missing " + p); continue; }
  var inst = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(go);
  int n = 0; var b = new UnityEngine.Bounds(); bool first = true;
  UnityEngine.Vector3 red = UnityEngine.Vector3.zero, high = UnityEngine.Vector3.zero;
  foreach (var r in inst.GetComponentsInChildren<UnityEngine.MeshRenderer>()) {
    n++; if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
    var nm = r.name + " " + r.transform.parent.name;
    if (nm.Contains("8868-205_RED")) red = r.bounds.center;
    if (nm.Contains("8868-058")) high = r.bounds.center;
  }
  sb.AppendLine(p + ": " + n + " renderers bounds " + b.center.ToString("F1") + " size " + b.size.ToString("F1") + " red top " + red.ToString("F1") + " high stake " + high.ToString("F1"));
  UnityEngine.Object.DestroyImmediate(inst);
}
foreach (var g in Protobot.Game.GameDefinition.All()) sb.AppendLine(g.Name + " field " + (g.field != null) + " light " + (g.fieldLight != null));
return sb.ToString();
