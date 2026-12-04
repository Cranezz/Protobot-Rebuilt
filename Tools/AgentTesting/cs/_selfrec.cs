// Play: recognizes the open build's own parts (ids starting with Temp/selfrec.txt) from their meshes, as a CAD file would give them.
var prefix = System.IO.File.ReadAllText("Temp/selfrec.txt").Trim();
var sb = new System.Text.StringBuilder();
Protobot.CadImport.Recognizer.Forget();
var seen = new System.Collections.Generic.HashSet<string>();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
  if (!s.id.StartsWith(prefix) || !seen.Add(s.id)) continue;
  foreach (var mainOnly in new[] { true, false }) {
    var body = new Protobot.CadImport.CadBody { name = "self", key = "b0" };
    foreach (var mf in s.GetComponentsInChildren<UnityEngine.MeshFilter>()) {
      if (mainOnly && mf.gameObject != s.gameObject) continue;
      var r = mf.GetComponent<UnityEngine.MeshRenderer>(); if (r == null || !r.enabled || mf.sharedMesh == null) continue;
      var start = body.vertices.Count;
      foreach (var v in mf.sharedMesh.vertices) body.vertices.Add(mf.transform.TransformPoint(v));
      foreach (var t in mf.sharedMesh.triangles) body.triangles.Add(start + t);
    }
    body.shape = Protobot.CadImport.ShapeSignature.Of(body.vertices, body.triangles);
    var m = Protobot.CadImport.Recognizer.Best(new System.Collections.Generic.List<Protobot.CadImport.CadBody> { body }, "self");
    sb.AppendLine(s.id + (mainOnly ? " main" : " all") + ": " + (m == null ? "none (" + Protobot.CadImport.Recognizer.LastNear + ")" : m.id + " fit " + m.fit) + " vol " + body.shape.volume);
  }
}
return sb.ToString();
