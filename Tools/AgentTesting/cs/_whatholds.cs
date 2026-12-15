// standoffs near the rope ends: what each is fastened to (GroupManager neighbours), loose riders
var sb = new System.Text.StringBuilder();
foreach (var so in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) {
  if (!so.id.StartsWith("SNDF") && !so.id.StartsWith("SPKT") && !so.id.StartsWith("SCRW-1/2") && !so.id.Contains("3/8\" Nylon")) continue;
  var p = so.transform.position;
  if (p.x < -11f || p.x > -7f || p.z < -33f || p.z > -29f) continue;
  var con = Protobot.ConnectedObjExtensions.GetConnectedObjects(so.gameObject, false, true);
  var holes = so.GetComponentsInChildren<Protobot.HoleCollider>();
  var det = new System.Collections.Generic.HashSet<string>();
  foreach (var h in holes) foreach (var d in h.detectors) if (d != null) { var o = d.GetComponentInParent<Protobot.SavedObject>(); if (o) det.Add(o.id); }
  sb.Append(so.id + " at " + p.ToString("F2") + " group " + (con == null ? 0 : con.Count) + " screws in it: " + string.Join(",", det) + "\n");
}
return sb.ToString();
