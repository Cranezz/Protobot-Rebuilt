var s = Protobot.Motion.Balance.Measure();
var r = "support: " + string.Join(" ", s.support.Select(p => "(" + p.x.ToString("F1") + "," + p.z.ToString("F1") + ")")) + "\nwheels:";
foreach (var so in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(o => o.id.StartsWith("OMNI") || o.id.StartsWith("FWHL"))) {
  Bounds? b = null; foreach (var rr in so.GetComponentsInChildren<Renderer>(true)) { if (b == null) b = rr.bounds; else { var x = b.Value; x.Encapsulate(rr.bounds); b = x; } }
  r += "\n " + so.id + " center " + b.Value.center.ToString("F1") + " size " + b.Value.size.ToString("F1");
}
return r;
