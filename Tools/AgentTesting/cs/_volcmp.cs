var id = System.IO.File.ReadAllText("Temp/selfrec.txt").Trim();
var sb = new System.Text.StringBuilder();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
  if (s.id != id) continue;
  var mf = s.GetComponent<UnityEngine.MeshFilter>(); var mesh = mf.sharedMesh;
  System.Func<System.Func<UnityEngine.Vector3, UnityEngine.Vector3>, string> run = f => {
    var v = new System.Collections.Generic.List<UnityEngine.Vector3>(); foreach (var p in mesh.vertices) v.Add(f(p));
    var t = new System.Collections.Generic.List<int>(mesh.triangles);
    var sh = Protobot.CadImport.ShapeSignature.Of(v, t); return sh.volume.ToString("0.000") + " " + sh.extents;
  };
  sb.Append("local " + run(p => p) + " | world " + run(p => s.transform.TransformPoint(p)) + " | shifted " + run(p => p + new UnityEngine.Vector3(30, 0, 0)) + " | turned " + run(p => UnityEngine.Quaternion.Euler(30, 40, 50) * p));
  var v2 = new System.Collections.Generic.List<UnityEngine.Vector3>(); var t2 = new System.Collections.Generic.List<int>();
  Protobot.CadImport.PartSignatures.Measure(s.gameObject, v2, t2);
  var sh2 = Protobot.CadImport.ShapeSignature.Of(v2, t2);
  sb.Append(" | measure " + sh2.volume.ToString("0.000") + " first tri verts " + t2[0] + "," + t2[1] + "," + t2[2] + " vs mesh " + mesh.triangles[0] + "," + mesh.triangles[1] + "," + mesh.triangles[2] + " sub " + mesh.subMeshCount);
  break;
}
return sb.ToString();
