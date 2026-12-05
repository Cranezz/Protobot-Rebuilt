// Edit mode: the High Stakes light prefab's objects: name | parent | field-frame centre (turned -90) | size | readable
var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Protobot/Field/High Stakes/High Stakes Field (light).prefab");
var inst = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(go);
inst.transform.rotation = UnityEngine.Quaternion.Euler(0, -90, 0);
var sb = new System.Text.StringBuilder();
var seen = new System.Collections.Generic.Dictionary<string,int>();
foreach (var r in inst.GetComponentsInChildren<UnityEngine.MeshRenderer>()) {
  var key = r.name.Split(' ')[0] + " | " + r.transform.parent.name;
  if (r.name.Contains("8868") || r.transform.parent.name.Contains("8868")) {
    var c = r.bounds.center;
    sb.AppendLine(r.name + " | " + r.transform.parent.name + " | " + c.x.ToString("F1") + "," + c.z.ToString("F1") + " h " + c.y.ToString("F1") + " size " + r.bounds.size.ToString("F1") + " read " + r.GetComponent<UnityEngine.MeshFilter>().sharedMesh.isReadable + " mats " + string.Join(",", System.Linq.Enumerable.Select(r.sharedMaterials, m => m.name)));
  } else { seen[key] = seen.ContainsKey(key) ? seen[key] + 1 : 1; }
}
foreach (var kv in seen) sb.AppendLine("OTHER " + kv.Key + " x" + kv.Value);
UnityEngine.Object.DestroyImmediate(inst);
System.IO.File.WriteAllText("Temp/hsnames.txt", sb.ToString());
return "ok";
