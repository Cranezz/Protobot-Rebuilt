// (Play, simulating) bug #27: each zip tie's state now.
var sb = new System.Text.StringBuilder();
foreach (var t in UnityEngine.Object.FindObjectsByType<Protobot.Motion.ZipTie>(FindObjectsSortMode.None)) {
  var mf = t.GetComponentInChildren<MeshFilter>(true); var mr = t.GetComponentInChildren<MeshRenderer>(true);
  sb.Append("tie at " + t.transform.position + " valid " + (t.Shape != null && t.Shape.Valid) + " problem " + t.Shape?.problem + " verts " + (mf && mf.sharedMesh ? mf.sharedMesh.vertexCount : -1) + " rend " + (mr ? mr.enabled + "/" + mr.gameObject.activeInHierarchy + " layer " + mr.gameObject.layer : "none") + "\n");
  foreach (var p in t.PostsNow()) sb.Append("   now " + p.center + "\n");
  foreach (var p in t.posts) sb.Append("   sim " + (p.part ? p.part.name + " simulated " + Protobot.Motion.Sandbox.Simulated(p.part) : "") + "\n");
}
sb.Append("sandbox " + Protobot.Motion.Sandbox.Running);
return sb.ToString();
