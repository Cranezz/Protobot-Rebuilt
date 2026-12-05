var id = System.IO.File.ReadAllText("Temp/selfrec.txt").Trim();
var m = Protobot.CadImport.PartSignatures.Live(id);
var sb = new System.Text.StringBuilder("live " + m.vertices.Count + " v " + m.triangles.Count/3 + " t vol " + m.shape.volume + " ext " + m.shape.extents + "; ");
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
  if (s.id != id) continue;
  var v = new System.Collections.Generic.List<UnityEngine.Vector3>(); var t = new System.Collections.Generic.List<int>();
  Protobot.CadImport.PartSignatures.Measure(s.gameObject, v, t);
  var sh = Protobot.CadImport.ShapeSignature.Of(v, t);
  sb.Append("scene " + v.Count + " v " + t.Count/3 + " t vol " + sh.volume + " ext " + sh.extents + "; ");
  foreach (var mf in s.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) sb.Append(mf.name + " mesh " + (mf.sharedMesh ? mf.sharedMesh.name + " " + mf.sharedMesh.vertexCount : "null") + "; ");
  break;
}
var g = Protobot.PartsManager.GeneratePart(id, new UnityEngine.Vector3(9000,-9000,9000), UnityEngine.Quaternion.identity);
foreach (var mf in g.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) sb.Append(" gen " + mf.name + " mesh " + (mf.sharedMesh ? mf.sharedMesh.name + " " + mf.sharedMesh.vertexCount : "null") + " en " + (mf.GetComponent<UnityEngine.MeshRenderer>()?.enabled) + "; ");
UnityEngine.Object.DestroyImmediate(g);
return sb.ToString();
