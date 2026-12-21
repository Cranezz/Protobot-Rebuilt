// (Play) parts whose box comes near Temp/b35near.txt "x y z r": id, place, box, state, what they're grouped with.
var c = System.IO.File.ReadAllText("Temp/b35near.txt").Trim().Split(' ').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
var at = new Vector3(c[0], c[1], c[2]); var sb = new System.Text.StringBuilder();
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) {
    if (p == null || !p.activeInHierarchy) continue;
    var b = new Bounds(); var any = false;
    foreach (var r in p.GetComponentsInChildren<MeshRenderer>()) { if (!r.enabled) continue; if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
    if (!any || b.SqrDistance(at) > c[3] * c[3]) continue;
    var s = p.GetComponent<Protobot.SavedObject>();
    sb.Append(s.id + " | min " + b.min.ToString("F2") + " max " + b.max.ToString("F2") + " | " + s.state + "\n");
}
return sb.ToString();
