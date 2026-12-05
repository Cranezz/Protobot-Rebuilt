var g = Protobot.PartsManager.GeneratePart("VXADVANCEDGEARS-Cam Follower", new Vector3(0, -50, 0), Quaternion.identity);
var m = g.GetComponent<MeshFilter>().sharedMesh; var b = m.bounds; var sb = new System.Text.StringBuilder();
// along z (5.1). slices of 0.1" along z: x and y extents
for (float z = b.min.z; z < b.max.z; z += 0.15f) {
  Vector3 lo = Vector3.one * 1e9f, hi = -Vector3.one * 1e9f; int n = 0;
  foreach (var v in m.vertices) if (v.z >= z && v.z < z + 0.15f) { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); n++; }
  if (n > 0) sb.Append(z.ToString("0.00") + ": x " + lo.x.ToString("0.00") + ".." + hi.x.ToString("0.00") + " y " + lo.y.ToString("0.00") + ".." + hi.y.ToString("0.00") + " | ");
}
UnityEngine.Object.Destroy(g);
return sb.ToString();
