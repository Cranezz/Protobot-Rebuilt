var sb = new System.Text.StringBuilder();
foreach (var id in new[] { "VXADVANCEDGEARS-Cam Follower", "MCMS-Cam Follower-", "VXADVANCEDGEARS-Drop Off Cam", "MCMS-Drop Off Cam-" }) {
  var g = Protobot.PartsManager.GeneratePart(id, new Vector3(0, -50, 0), Quaternion.identity);
  if (g == null) { sb.AppendLine(id + " none"); continue; }
  var m = g.GetComponent<MeshFilter>().sharedMesh; var b = m.bounds;
  // cross-section of the middle 40% along the longest axis
  var size = b.size; int a = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
  Vector3 lo = Vector3.one * 1e9f, hi = -Vector3.one * 1e9f;
  foreach (var v in m.vertices) { if (Mathf.Abs(v[a] - b.center[a]) > size[a] * 0.2f) continue; lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
  sb.AppendLine(id + " size " + size.ToString("0.000") + " mid-section " + (hi - lo).ToString("0.000") + " tris " + m.triangles.Length / 3 + " holes " + g.GetComponentsInChildren<Protobot.HoleCollider>(true).Length + " mesh " + m.name);
  UnityEngine.Object.Destroy(g);
}
return sb.ToString();
