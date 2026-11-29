// How far a ray gets into a brain smart socket from points near its mouth, by tilt (0 = straight in from the side,
// 90 = straight down). Temp/portangle.txt: "x zsign". Rows: tilt, then the inward distance for mouth points along the
// socket's middle (y, z) on a grid.
var brain = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Select(s => s.gameObject).First(g => g.name == "CableRig brain");
var t = brain.transform;
var tmp = new GameObject("angleprobe");
var mc = new System.Collections.Generic.List<MeshCollider>();
foreach (var mf in brain.GetComponentsInChildren<MeshFilter>()) { if (mf.sharedMesh == null) continue; var g = new GameObject("p"); g.transform.SetParent(tmp.transform); g.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation); g.transform.localScale = mf.transform.lossyScale; var c = g.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh; mc.Add(c); }
Physics.SyncTransforms();
var ci = System.Globalization.CultureInfo.InvariantCulture;
var a = System.IO.File.ReadAllText("Temp/portangle.txt").Trim().Split(' ').Select(x => float.Parse(x, ci)).ToArray();
var zs = a[1];
var o = new System.Text.StringBuilder();
// the outside surface: a ray straight down at each z (the brain's profile at this x, from above)
o.Append("profile from above (z: top y)\n");
for (var z = 1.2f; z <= 2.05f; z += 0.05f) {
    var from = new Vector3(a[0], 3f, z * zs); var near = 99f;
    foreach (var c in mc) if (c.Raycast(new Ray(t.TransformPoint(from), -t.up), out var h, 10f)) near = Mathf.Min(near, h.distance);
    o.Append("  z " + z.ToString("F2") + ": " + (near > 50 ? "-" : (3f - near).ToString("F3")) + "\n");
}
o.Append("profile from the side (y: face z)\n");
for (var y = -0.3f; y <= 0.66f; y += 0.04f) {
    var from = new Vector3(a[0], y, 4f * zs); var near = 99f;
    foreach (var c in mc) if (c.Raycast(new Ray(t.TransformPoint(from), t.TransformDirection(new Vector3(0, 0, -zs))), out var h, 10f)) near = Mathf.Min(near, h.distance);
    o.Append("  y " + y.ToString("F2") + ": " + (near > 50 ? "-" : (4f - near).ToString("F3")) + "\n");
}
UnityEngine.Object.Destroy(tmp);
return o.ToString();
