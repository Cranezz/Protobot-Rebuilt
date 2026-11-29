// ASCII depth map of the brain's +z side (local), rays along -z: digits = how deep the hit is past the side's front
var brain = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Select(s => s.gameObject).First(g => g.name == "CableRig brain");
var tmp = new GameObject("brainprobe");
var mc = new System.Collections.Generic.List<MeshCollider>();
foreach (var mf in brain.GetComponentsInChildren<MeshFilter>()) { var g = new GameObject("p"); g.transform.SetParent(tmp.transform); g.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation); g.transform.localScale = mf.transform.lossyScale; var c = g.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh; mc.Add(c); }
Physics.SyncTransforms();
var o = new System.Text.StringBuilder();
var t = brain.transform;
var face = System.IO.File.Exists("Temp/brainface.txt") ? System.IO.File.ReadAllText("Temp/brainface.txt").Trim() : "z";
var rg = System.IO.File.ReadAllText("Temp/brainrange.txt").Trim().Split(' ').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
float x0 = rg[0], x1 = rg[1], y0 = rg[2], y1 = rg[3], step = rg[4];

for (var y = y1; y >= y0; y -= step) {
    o.Append(y.ToString("F2") + " ");
    for (var x = x0; x <= x1; x += step) {
        var from = face == "z" ? t.TransformPoint(new Vector3(x, y, 4f)) : t.TransformPoint(new Vector3(-6f, y, x));
        var dir = face == "z" ? -t.forward : t.right;
        float best = 99f;
        foreach (var c in mc) if (c.Raycast(new Ray(from, dir), out var h, 20f)) best = Mathf.Min(best, h.distance);
        var depth = face == "z" ? 4f - best : best - 6f;   // local z (or x) of the hit
        o.Append(best > 50f ? ' ' : (char)('a' + Mathf.Clamp(Mathf.RoundToInt((face == "z" ? 2.2f - depth : depth + 3.3f) * 10f), 0, 25)));
    }
    o.Append('\n');
}
UnityEngine.Object.Destroy(tmp);
return o.ToString();
