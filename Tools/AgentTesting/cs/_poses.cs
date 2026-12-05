// Play: motors', collars' and gears' rotations and how far each of their axes is from the nearest world axis (degrees)
var sb = new System.Text.StringBuilder();
foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
  if (o.id == null) continue;
  if (!(o.id.StartsWith("MOTR") || o.id.Contains("CLMP") || o.id.Contains("Collar") || o.id.Contains("GEAR") || o.id.Contains("Gear") || o.id.StartsWith("BRNG"))) continue;
  var t = o.transform; var offs = "";
  foreach (var a in new[] { t.right, t.up, t.forward }) {
    var best = 180f;
    foreach (var w in new[] { UnityEngine.Vector3.right, UnityEngine.Vector3.up, UnityEngine.Vector3.forward }) { var g = UnityEngine.Vector3.Angle(a, w); best = UnityEngine.Mathf.Min(best, UnityEngine.Mathf.Min(g, 180f - g)); }
    offs += best.ToString("F1") + " ";
  }
  sb.AppendLine(o.id + " at " + t.position.ToString("F2") + " euler " + t.eulerAngles.ToString("F1") + " axes off " + offs);
}
return sb.ToString();
