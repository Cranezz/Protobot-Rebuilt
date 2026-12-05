// Cross-sections: follower (local, slice z in 0.4..0.6) and bracket (slice z in -0.05..0.05), as ASCII grids of vertices.
var sb = new System.Text.StringBuilder();
System.Action<string, int, int, float, float, float> Slice = (id, ax, ay, sliceAxisIdx, lo, hi) => {};
foreach (var pair in new[] { new[] { "VXADVANCEDGEARS-Cam Follower", "2", "0.4", "0.6", "0", "1" }, new[] { "VXADVANCEDGEARS-Cam Follower Mounting Bracket", "2", "-0.05", "0.05", "0", "1" }, new[] { "VXADVANCEDGEARS-Cam Follower", "1", "-0.3", "0.3", "0", "2" } }) {
  var p = Protobot.PartsManager.GeneratePart(pair[0], new UnityEngine.Vector3(0f, -500f, 0f), UnityEngine.Quaternion.identity);
  var m = p.GetComponent<UnityEngine.MeshFilter>().sharedMesh; var v = m.vertices;
  int si = int.Parse(pair[1]); float lo = float.Parse(pair[2]), hi = float.Parse(pair[3]); int a = int.Parse(pair[4]), b = int.Parse(pair[5]);
  float step = 0.05f; var grid = new System.Collections.Generic.HashSet<long>(); float mina = 9, maxa = -9, minb = 9, maxb = -9;
  foreach (var q in v) { if (q[si] < lo || q[si] > hi) continue; int ia = UnityEngine.Mathf.RoundToInt(q[a] / step), ib = UnityEngine.Mathf.RoundToInt(q[b] / step); grid.Add(ia * 100000L + ib); mina = System.Math.Min(mina, q[a]); maxa = System.Math.Max(maxa, q[a]); minb = System.Math.Min(minb, q[b]); maxb = System.Math.Max(maxb, q[b]); }
  sb.AppendLine(pair[0] + " slice axis " + si + " [" + lo + "," + hi + "] a " + mina.ToString("0.000") + ".." + maxa.ToString("0.000") + " b " + minb.ToString("0.000") + ".." + maxb.ToString("0.000"));
  int a0 = UnityEngine.Mathf.RoundToInt(mina / step), a1 = UnityEngine.Mathf.RoundToInt(maxa / step), b0 = UnityEngine.Mathf.RoundToInt(minb / step), b1 = UnityEngine.Mathf.RoundToInt(maxb / step);
  for (var ib = b1; ib >= b0; ib--) { var line = (ib * step).ToString("+0.00;-0.00") + " "; for (var ia = a0; ia <= a1; ia++) line += grid.Contains(ia * 100000L + ib) ? "#" : "."; sb.AppendLine(line); }
  UnityEngine.Object.Destroy(p);
}
return sb.ToString();
