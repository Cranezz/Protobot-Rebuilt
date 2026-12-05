// Play: for each part with a square bore on an HS shaft, the mesh corner turn of the bore minus the shaft's (mod 90).
var m = typeof(Protobot.CadImport.Fastening).GetMethod("CornerAngle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var sb = new System.Text.StringBuilder();
var all = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None);
foreach (var s in all) {
  if (s.id == null || !s.id.StartsWith("SHFT-High Strength") || !s.gameObject.activeInHierarchy) continue;
  var axis = s.transform.forward;
  foreach (var o in all) {
    if (o == s || o.id == null || !o.gameObject.activeInHierarchy || o.id.StartsWith("SHFT")) continue;
    if (!(o.id.StartsWith("CLMP") || o.id.Contains("Gear") || o.id.StartsWith("GEAR"))) continue;
    var c = o.transform.position - s.transform.position;
    if (UnityEngine.Vector3.ProjectOnPlane(c, axis).magnitude > 0.1f || UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(c, axis)) > 4f) continue;
    var p = s.transform.position + axis * UnityEngine.Vector3.Dot(c, axis);
    var sh = (float)m.Invoke(null, new object[] { s.gameObject, p, axis, 0.1f, 0.2f, true });
    var bo = (float)m.Invoke(null, new object[] { o.gameObject, p, axis, 0.11f, 0.2f, false });
    sb.AppendLine(o.id + " " + o.transform.position.ToString("F2") + " shaft " + sh.ToString("F1") + " bore " + bo.ToString("F1") + " diff " + (UnityEngine.Mathf.Repeat(sh - bo + 45f, 90f) - 45f).ToString("F1"));
  }
}
System.IO.File.WriteAllText("Temp/corners.txt", sb.ToString()); return "ok";
