// (Play) a channel posed as in the flush demo (-4,5,0 turned 25,30,15), the demo's camera; for a grid of screen offsets
// from its middle: what's hit (H = hole, number = the flat face's triangles, . = nothing).
GameObject ch = null;
foreach (var o in Protobot.PartsManager.FindLoadedObjects()) if (o != null && o.name == "B186b") ch = o;
if (ch == null) { ch = Protobot.PartsManager.GeneratePart("CCHL-1x2-10", new Vector3(-4, 5, 0), Quaternion.Euler(25, 30, 15)); ch.name = "B186b"; }
foreach (var o in Protobot.PartsManager.FindLoadedObjects()) if (o != null && o != ch && o.name.StartsWith("B186")) o.SetActive(false);
Protobot.PivotCamera.Main.SetTransform(new Vector3(0, 1, 0), new Vector3(45, 0, 0), -17f);
Physics.SyncTransforms();
var sp = (Vector2)Camera.main.WorldToScreenPoint(ch.GetComponentInChildren<Renderer>().bounds.center);
var s = Screen.height / 1080f;
var sb = new System.Text.StringBuilder("screen " + Screen.width + "x" + Screen.height + " middle " + sp + "\n");
for (var dy = 60; dy >= -60; dy -= 10) {
    for (var dx = -100; dx <= 100; dx += 10) {
        var ray = Camera.main.ScreenPointToRay(sp + new Vector2(dx, dy) * s);
        if (!Physics.Raycast(ray, out var hit, 1e5f, LayerMask.GetMask("Default", "HoleCollisions"))) { sb.Append("   ."); continue; }
        if (hit.collider.GetComponent<Protobot.HoleCollider>() != null) { sb.Append("   H"); continue; }
        var p = Protobot.Interface.FacePatch.At(hit);
        sb.Append((p == null ? "?" : p.Triangles.ToString()).PadLeft(4));
    }
    sb.AppendLine("  dy " + dy);
}
foreach (var off in new[] { new Vector2(0, 10), new Vector2(-50, 10), new Vector2(0, -30) }) {
    var ray = Camera.main.ScreenPointToRay(sp + off * s);
    if (Physics.Raycast(ray, out var hit, 1e5f, LayerMask.GetMask("Default", "HoleCollisions"))) sb.AppendLine(off + " world " + hit.point.ToString("F3") + " local " + ch.transform.InverseTransformPoint(hit.point).ToString("F3"));
}
return sb.ToString();
