// (Play) Temp/polysim.txt: "setup" = three throwaway POLY pieces (L, cut-out, bent) lying at x 40..70 (kept out of the library) /
// "query" = in Simulate: boxes at points inside each notch (must be empty) and on the plastic (must be hit)
var cmd = System.IO.File.ReadAllText("Temp/polysim.txt").Trim();
var sb = new System.Text.StringBuilder(); var th = 0.115f;
System.Func<Vector3[], string, Protobot.Custom.CustomPartData> Make = (bx, n) => {
  var vs = new System.Collections.Generic.List<Vector3>(); var ts = new System.Collections.Generic.List<int>();
  for (int bi = 0; bi < bx.Length; bi += 2) {
    var c = bx[bi]; var h = bx[bi+1] / 2f; var b = vs.Count;
    for (int i = 0; i < 8; i++) vs.Add(c + new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z));
    int[] q = { 0,2,3,1, 4,5,7,6, 0,1,5,4, 2,6,7,3, 0,4,6,2, 1,3,7,5 };
    for (int k = 0; k < 24; k += 4) { ts.Add(b+q[k]); ts.Add(b+q[k+1]); ts.Add(b+q[k+2]); ts.Add(b+q[k]); ts.Add(b+q[k+2]); ts.Add(b+q[k+3]); }
  }
  if (n == "ZBent") { var a = vs.ToArray(); for (int i = 8; i < a.Length; i++) a[i] = new Vector3(4, 0, 0) + Quaternion.Euler(0, 0, 35) * (a[i] - new Vector3(4, 0, 0)); vs = new System.Collections.Generic.List<Vector3>(a); }
  var d = new Protobot.Custom.CustomPartData(); d.key = "zt" + n.GetHashCode().ToString("x6"); d.kind = "POLY"; d.name = n; d.material = "Polycarbonate"; d.thickness = th; d.origin = "others"; d.created = 1;
  Protobot.Custom.CustomParts.SetMesh(d, vs, ts); Protobot.Custom.CustomParts.Add(d, false); return d;
};
var names = new string[] { "ZL", "ZCut", "ZBent" };
if (cmd == "setup") {
  var L = Make(new Vector3[] { new Vector3(3, th/2, 0.5f), new Vector3(6, th, 1), new Vector3(0.5f, th/2, 3), new Vector3(1, th, 4) }, "ZL");
  var C = Make(new Vector3[] { new Vector3(3, th/2, 0.5f), new Vector3(6, th, 1), new Vector3(3, th/2, 5.5f), new Vector3(6, th, 1), new Vector3(0.5f, th/2, 3), new Vector3(1, th, 4), new Vector3(5.5f, th/2, 3), new Vector3(1, th, 4) }, "ZCut");
  var B = Make(new Vector3[] { new Vector3(2, th/2, 0), new Vector3(4, th, 4), new Vector3(5.5f, th/2, 0), new Vector3(3, th, 4) }, "ZBent");
  float x = 40; foreach (var d in new[] { L, C, B }) { var go = Protobot.PartsManager.GeneratePart(d.Id, new Vector3(x, 0.2f, 0), Quaternion.identity); sb.Append(d.Id + " " + (go != null) + "; "); x += 15; }
  return sb.ToString();
}
// query: world point = piece origin + local
Collider[] hits = new Collider[16];
System.Func<string, Vector3, string> Probe = (id, p) => { int n = Physics.OverlapBoxNonAlloc(p, new Vector3(0.12f, 0.03f, 0.12f), hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore); int mine = 0; for (int i = 0; i < n; i++) if (hits[i].attachedRigidbody != null && hits[i].attachedRigidbody.gameObject.layer == 16) mine++; return mine.ToString(); };
float[] xs = { 40, 55, 70 };
foreach (var o in Protobot.PartsManager.FindLoadedObjects()) {
  var id = o.GetComponent<Protobot.SavedObject>().id; if (!id.StartsWith("POLY-zt")) continue;
  var rb = Protobot.Motion.Sandbox.BodyOf(o); var org = o.transform.position; var tr = o.transform;
  System.Func<Vector3, string> W = (l) => Probe(id, new Vector3(org.x + l.x, l.y, org.z + l.z));
  sb.Append(id + " body " + (rb != null) + " at " + org.ToString("F2") + " sleeping " + (rb != null && rb.IsSleeping()) + "\n");
  var y = th / 2f;
  var cd = (Protobot.Custom.CustomParts.Find(id) ?? null);
  string nm = cd != null ? cd.name : "";
  if (nm == "ZL") sb.Append("  L: notch(4,3) hits " + W(new Vector3(4, y, 3)) + " (want 0) | arm(3,.5) " + W(new Vector3(3, y, .5f)) + " | upright(.5,3) " + W(new Vector3(.5f, y, 3)) + " (want>0)\n");
  if (nm == "ZCut") sb.Append("  Cut: hole(3,3) " + W(new Vector3(3, y, 3)) + " (want 0) | edge(3,.5) " + W(new Vector3(3, y, .5f)) + " (want>0)\n");
  if (nm == "ZBent") sb.Append("  Bent: under flap(6,.4,0) " + W(new Vector3(6, .4f, 0)) + " (want 0) | flap(" + (4 + 2 * Mathf.Cos(35 * Mathf.Deg2Rad)).ToString("F2") + "," + (2 * Mathf.Sin(35 * Mathf.Deg2Rad) + 0.06f).ToString("F2") + ") " + W(new Vector3(4 + 2 * Mathf.Cos(35 * Mathf.Deg2Rad), 2 * Mathf.Sin(35 * Mathf.Deg2Rad) + 0.06f, 0)) + " (want>0) | flat(2,y,0) " + W(new Vector3(2, y, 0)) + "\n");
}
return sb.ToString();
