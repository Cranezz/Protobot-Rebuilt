// The lowest parts of the build: id and the bottom of their drawn box.
var list = new System.Collections.Generic.List<(float y, string s)>();
foreach (var sp in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
    if (!sp.gameObject.activeInHierarchy) continue;
    var rs = sp.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToList();
    if (rs.Count == 0) continue;
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    list.Add((b.min.y, sp.id + " bottom " + b.min.y.ToString("F2") + " z " + b.center.z.ToString("F1")));
}
return string.Join(" | ", list.OrderBy(x => x.y).Take(10).Select(x => x.s));
