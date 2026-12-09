// (Play) every VXSPACERS / SPCR-Nylon option: mesh OD measured radially round the thin axis, and the bore.
var r = "";
var ids = new System.Collections.Generic.List<string>();
var t = Protobot.PartsManager.GetPartType("VXSPACERS");
var gen = t.GetComponent<Protobot.PartGenerator>();
foreach (var o in ((Protobot.ChildPartGenerator)gen).GetParam1Options()) ids.Add("VXSPACERS-" + o);
foreach (var s in new[]{"1/8in","1/4in","3/8in","1/2in"}) ids.Add("SPCR-Nylon-" + s);
foreach (var id in ids) {
  if (!(id.Contains("OD") || id.StartsWith("SPCR"))) continue;
  var go = Protobot.PartsManager.GeneratePart(id, new Vector3(9000, 9000, 9000), Quaternion.identity);
  float rMax = 0, rMin = 99; 
  foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) {
    var m = mf.sharedMesh; var bb = m.bounds; var c = bb.center; var sz = bb.size;
    int ax = sz.x < sz.y && sz.x < sz.z ? 0 : (sz.y < sz.z ? 1 : 2);
    // the axis is the one along which the length is: for a long spacer it's the longest instead
    float[] d = { sz.x, sz.y, sz.z }; var two = 0; for (int i = 0; i < 3; i++) if (Mathf.Abs(d[i] - d[(i+1)%3]) < 0.01f) two = (i+2)%3;
    ax = two;
    foreach (var v0 in m.vertices) { var v = Vector3.Scale(v0, mf.transform.lossyScale) ; var cc = Vector3.Scale(c, mf.transform.lossyScale); var q = v - cc; q[ax] = 0; var rr = q.magnitude; rMax = Mathf.Max(rMax, rr); rMin = Mathf.Min(rMin, rr); }
  }
  r += id + " OD " + (2*rMax).ToString("F3") + " bore " + (2*rMin).ToString("F3") + "\n";
  UnityEngine.Object.DestroyImmediate(go);
}
return r;
