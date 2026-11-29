// (Play) makes an Override pin and cup off to the side and measures them: the long axis, length, and the outside and
// inside radius along it (24 slices), then removes them.
var o = new System.Text.StringBuilder();
foreach (var id in new[] { "OVPN-Yellow", "OVCP" }) {
    var part = Protobot.EditorTools.MotionTestRig.Make(id, new Vector3(200, 50, 200), Quaternion.identity);
    var pts = new System.Collections.Generic.List<Vector3>();
    foreach (var mf in part.GetComponentsInChildren<MeshFilter>()) {
        if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
        var m = part.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
        foreach (var v in mf.sharedMesh.vertices) pts.Add(m.MultiplyPoint3x4(v));
    }
    var mn = pts.Aggregate(Vector3.positiveInfinity, (a, b) => Vector3.Min(a, b)); var mx = pts.Aggregate(Vector3.negativeInfinity, (a, b) => Vector3.Max(a, b));
    var size = mx - mn; var ax = size.x > size.y && size.x > size.z ? 0 : size.y > size.z ? 1 : 2;
    var c = (mn + mx) / 2f;
    o.Append(id + " verts " + pts.Count + " local box " + mn.ToString("F2") + " - " + mx.ToString("F2") + " axis " + "xyz"[ax] + " length " + size[ax].ToString("F2") + " meshes " + part.GetComponentsInChildren<MeshFilter>().Length + "\n");
    const int S = 24; var outer = new float[S]; var inner = Enumerable.Repeat(99f, S).ToArray();
    foreach (var p in pts) {
        var t = Mathf.Clamp((int)((p[ax] - mn[ax]) / size[ax] * S), 0, S - 1);
        var q = p - c; q[ax] = 0; var r = q.magnitude;
        outer[t] = Mathf.Max(outer[t], r); inner[t] = Mathf.Min(inner[t], r);
    }
    for (var i = 0; i < S; i++) o.Append("  z " + (mn[ax] + (i + 0.5f) * size[ax] / S).ToString("0.00") + " out " + outer[i].ToString("0.00") + " in " + inner[i].ToString("0.00") + "\n");
    UnityEngine.Object.DestroyImmediate(part);
}
return o.ToString();
