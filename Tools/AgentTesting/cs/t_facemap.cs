// Depth map of a part's face. Temp/facemap.txt: "PARTNAME ox oy oz dx dy dz ux uy uz u0 u1 v0 v1 step" (part-local: origin,
// ray direction, u axis; v = d x u). Each cell: depth along the ray from the origin, 'a' = 0, +1 letter per 0.02", ' ' = no hit.
var ci = System.Globalization.CultureInfo.InvariantCulture;
var a = System.IO.File.ReadAllText("Temp/facemap.txt").Trim().Split(' ');
var f = a.Skip(1).Select(x => float.Parse(x, ci)).ToArray();
var part = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Select(s => s.gameObject).First(g => g.name == a[0].Replace("_", " "));
var t = part.transform;
var tmp = new GameObject("faceprobe");
var mc = new System.Collections.Generic.List<MeshCollider>();
foreach (var mf in part.GetComponentsInChildren<MeshFilter>()) { if (mf.sharedMesh == null) continue; var g = new GameObject("p"); g.transform.SetParent(tmp.transform); g.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation); g.transform.localScale = mf.transform.lossyScale; var c = g.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh; mc.Add(c); }
Physics.SyncTransforms();
var o = new Vector3(f[0], f[1], f[2]); var d = new Vector3(f[3], f[4], f[5]).normalized; var u = new Vector3(f[6], f[7], f[8]).normalized; var v = Vector3.Cross(d, u);
var sb = new System.Text.StringBuilder();
sb.Append("v axis " + v + "\n");
for (var vv = f[12]; vv >= f[11] - 1e-4f; vv -= f[13]) {
    sb.Append(vv.ToString("F3").PadLeft(7) + " ");
    for (var uu = f[9]; uu <= f[10] + 1e-4f; uu += f[13]) {
        var from = t.TransformPoint(o + u * uu + v * vv);
        var best = 99f;
        foreach (var c in mc) if (c.Raycast(new Ray(from, t.TransformDirection(d)), out var h, 10f)) best = Mathf.Min(best, h.distance);
        sb.Append(best > 50f ? ' ' : (char)('a' + Mathf.Clamp(Mathf.RoundToInt(best / 0.02f), 0, 25)));
    }
    sb.Append('\n');
}
UnityEngine.Object.Destroy(tmp);
return sb.ToString();
