// (Play) each part made at the origin unturned: its box (centre, size) and its holes' directions (counts per axis)
var ids = System.IO.File.ReadAllText("Temp/partframes.txt").Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim());
var sb = new System.Text.StringBuilder();
var x = 0f;
foreach (var id in ids) {
    var p = Protobot.PartsManager.GeneratePart(id, new Vector3(400f + x, 200f, 400f), Quaternion.identity);
    x += 40f;
    Physics.SyncTransforms();
    if (p == null) { sb.Append(id + ": null\n"); continue; }
    Bounds? b = null;
    foreach (var r in p.GetComponentsInChildren<MeshRenderer>()) { if (r.GetComponentInParent<Protobot.HoleCollider>() != null) continue; if (b == null) b = r.bounds; else { var q = b.Value; q.Encapsulate(r.bounds); b = q; } }
    var c = b.Value.center - p.transform.position;
    var holes = p.GetComponentsInChildren<Protobot.HoleCollider>(true);
    var dirs = holes.GroupBy(h => { var f = h.transform.forward; return Mathf.Abs(f.x) > 0.9f ? "x" : Mathf.Abs(f.y) > 0.9f ? "y" : Mathf.Abs(f.z) > 0.9f ? "z" : "o"; }).Select(g => g.Key + g.Count());
    var hx = holes.Select(h => h.transform.position - p.transform.position).ToList();
    var range = hx.Count == 0 ? "" : " holes x " + hx.Min(v => v.x).ToString("F2") + ".." + hx.Max(v => v.x).ToString("F2") + " y " + hx.Min(v => v.y).ToString("F2") + ".." + hx.Max(v => v.y).ToString("F2") + " z " + hx.Min(v => v.z).ToString("F2") + ".." + hx.Max(v => v.z).ToString("F2");
    sb.Append(id + ": centre " + c.ToString("F2") + " size " + b.Value.size.ToString("F2") + " holes " + string.Join(",", dirs) + range + "\n");
    UnityEngine.Object.Destroy(p);
}
return sb.ToString();
