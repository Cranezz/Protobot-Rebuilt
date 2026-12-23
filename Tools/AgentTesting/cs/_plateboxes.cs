// (Edit mode) boxes the polycarbonate collider makes for an L, a cut-out, a bent and a plain flat piece (inches).
var T = typeof(Protobot.Motion.Sandbox); var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
var f = T.GetMethod("PlateBoxesOf", F | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
System.Func<Vector3[], string, Mesh> Build = (bx, n) => {
  var vs = new System.Collections.Generic.List<Vector3>(); var ts = new System.Collections.Generic.List<int>();
  for (int bi = 0; bi < bx.Length; bi += 2) {
    var c = bx[bi]; var h = bx[bi+1] / 2f; var b = vs.Count;
    for (int i = 0; i < 8; i++) vs.Add(c + new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z));
    int[] quads = { 0,2,3,1, 4,5,7,6, 0,1,5,4, 2,6,7,3, 0,4,6,2, 1,3,7,5 };
    for (int k = 0; k < 24; k += 4) { ts.Add(b+quads[k]); ts.Add(b+quads[k+1]); ts.Add(b+quads[k+2]); ts.Add(b+quads[k]); ts.Add(b+quads[k+2]); ts.Add(b+quads[k+3]); }
  }
  var m = new Mesh(); m.name = n; m.vertices = vs.ToArray(); m.triangles = ts.ToArray(); m.RecalculateNormals(); m.RecalculateBounds(); return m;
};
var th = 0.115f; var sb = new System.Text.StringBuilder();
var L = Build(new Vector3[] { new Vector3(3, th/2, 0.5f), new Vector3(6, th, 1), new Vector3(0.5f, th/2, 3), new Vector3(1, th, 4) }, "L");
var cut = Build(new Vector3[] { new Vector3(3, th/2, 0.5f), new Vector3(6, th, 1), new Vector3(3, th/2, 5.5f), new Vector3(6, th, 1), new Vector3(0.5f, th/2, 3), new Vector3(1, th, 4), new Vector3(5.5f, th/2, 3), new Vector3(1, th, 4) }, "Cutout");
var bent = Build(new Vector3[] { new Vector3(2, th/2, 0), new Vector3(4, th, 4), new Vector3(5.5f, th/2, 0), new Vector3(3, th, 4) }, "Bent");
{ var vs = bent.vertices; for (int i = 8; i < vs.Length; i++) { vs[i] = new Vector3(4, 0, 0) + Quaternion.Euler(0, 0, 35) * (vs[i] - new Vector3(4, 0, 0)); } bent.vertices = vs; bent.RecalculateBounds(); bent.RecalculateNormals(); }
var flat = Build(new Vector3[] { new Vector3(3, th/2, 3), new Vector3(6, th, 6) }, "Flat");
foreach (var m in new[] { L, cut, bent, flat }) {
  var r = (System.Collections.Generic.List<Bounds>)f.Invoke(null, new object[] { m });
  float vol = 0; if (r != null) foreach (var b in r) vol += b.size.x * b.size.y * b.size.z;
  sb.Append(m.name + " bounds " + m.bounds.size.ToString("F2") + " -> " + (r == null ? "NONE (hull)" : r.Count + " boxes, volume " + vol.ToString("F2") + " vs bounds " + (m.bounds.size.x*m.bounds.size.y*m.bounds.size.z).ToString("F2")) + "\n");
}
return sb.ToString();
