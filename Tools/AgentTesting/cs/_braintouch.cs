// (Play) what the brain/battery/radio touch: every mesh point, spheres of 0.1" on the Default layer
var sb = new System.Text.StringBuilder();
var hits = new Collider[32];
foreach (var id in new[] { "BRAN", "BTRY", "RDIO" }) {
    var p = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(s => s.id == id).gameObject;
    var found = new System.Collections.Generic.Dictionary<string, int>();
    int pts = 0, readable = 0;
    foreach (var f in p.GetComponentsInChildren<MeshFilter>(true)) {
        if (f.sharedMesh == null) continue; if (!f.sharedMesh.isReadable) continue; readable++;
        var v = f.sharedMesh.vertices; var m = f.transform.localToWorldMatrix; pts += v.Length;
        for (int k = 0; k < v.Length; k += Mathf.Max(1, v.Length / 2000)) {
            int c = Physics.OverlapSphereNonAlloc(m.MultiplyPoint3x4(v[k]), 0.1f, hits, 1, QueryTriggerInteraction.Ignore);
            for (int h = 0; h < c; h++) { var o = hits[h].GetComponentInParent<Protobot.SavedObject>(); var n = o == null ? hits[h].name + "(no part)" : o.id; if (o != null && o.gameObject == p) continue; found[n] = found.TryGetValue(n, out var x) ? x + 1 : 1; }
        }
    }
    sb.AppendLine(id + " active " + p.activeInHierarchy + " layer " + p.layer + " meshes " + readable + " pts " + pts + ": " + string.Join(", ", found.Select(kv => kv.Key + " " + kv.Value)));
}
return sb.ToString();
