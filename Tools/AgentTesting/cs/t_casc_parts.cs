// (Play) every part in a box (Temp/cascbox.txt "x0 y0 z0 x1 y1 z1"): id, uid, middle, size, its group's size.
var w = System.IO.File.ReadAllText("Temp/cascbox.txt").Trim().Split(' ').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
var box = new Bounds(); box.SetMinMax(new Vector3(w[0], w[1], w[2]), new Vector3(w[3], w[4], w[5]));
var sb = new System.Text.StringBuilder();
foreach (var p in Protobot.PartsManager.FindLoadedObjects().Where(p => p != null && p.layer != LayerMask.NameToLayer("Deleted"))) {
    var rs = p.GetComponentsInChildren<MeshRenderer>(); if (rs.Length == 0) continue;
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    if (!box.Contains(b.center)) continue;
    var s = p.GetComponent<Protobot.SavedObject>();
    var group = 0; var seen = new System.Collections.Generic.HashSet<GameObject> { p }; var q = new System.Collections.Generic.Queue<GameObject>(); q.Enqueue(p);
    while (q.Count > 0) { var x = q.Dequeue(); group++; foreach (var n in Protobot.GroupManager.Neighbours(x)) if (n != null && seen.Add(n)) q.Enqueue(n); }
    sb.Append((s != null ? s.id : p.name) + " uid " + (s != null ? s.uid : 0) + " mid " + b.center.ToString("F2") + " size " + b.size.ToString("F2") + " group " + group + "\n");
}
return sb.ToString();
