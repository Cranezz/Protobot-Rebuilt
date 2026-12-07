var w = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).First(s => s.gameObject.activeInHierarchy && s.id.StartsWith("FWHL") && s.state.Contains("ring:")).gameObject;
var mesh = w.GetComponent<MeshFilter>().sharedMesh;
var face = Protobot.Tools.GearChamfer.Faces(w)[0];
var axis = face.inward.normalized; var center = mesh.bounds.center;
var vertices = mesh.vertices; var triangles = mesh.triangles;
System.Func<Vector3, float> R = v => Vector3.ProjectOnPlane(v - center, axis).magnitude;
float rim = vertices.Max(v => R(v));
var hub = 0f;
var o = "rim " + rim + " hub " + hub + " verts " + vertices.Length + "\n";
var weld = new Dictionary<Vector3Int, int>(); var id = new int[vertices.Length];
for (var i = 0; i < vertices.Length; i++) { var k = Vector3Int.RoundToInt(vertices[i] * 250f); int ww; if (!weld.TryGetValue(k, out ww)) { ww = weld.Count; weld[k] = ww; } id[i] = ww; }
foreach (var margin in new[] { 0.7f, 0.75f, 0.8f, 0.9f, 1.0f }) foreach (var all in new[] { false, true }) {
    var parent = Enumerable.Range(0, weld.Count).ToArray();
    System.Func<int, int> F = null; F = x => parent[x] == x ? x : (parent[x] = F(parent[x]));
    var roots = new HashSet<int>(); var used = new List<int>();
    for (var t = 0; t < triangles.Length; t += 3) {
        var a = vertices[triangles[t]]; var b = vertices[triangles[t+1]]; var cc = vertices[triangles[t+2]];
        var ok = all ? Mathf.Min(R(a), Mathf.Min(R(b), R(cc))) >= hub + margin : R((a + b + cc) / 3f) >= hub + margin;
        if (!ok) continue; used.Add(t);
        parent[F(id[triangles[t+1]])] = F(id[triangles[t]]); parent[F(id[triangles[t+2]])] = F(id[triangles[t]]);
    }
    var sizes = used.GroupBy(t => F(id[triangles[t]])).Select(g => g.Count()).OrderByDescending(x => x).ToList();
    o += "margin " + margin + " all " + all + ": " + sizes.Count + " comps [" + string.Join(",", sizes.Take(14)) + "]\n";
}
return o;
