// (Play) For the first gear whose id contains Temp/gearholes.txt: its hole colliders (local pos, size, type, which screw is in it) and the screws near it.
var key = System.IO.File.ReadAllText("Temp/gearholes.txt").Trim();
var sb = new System.Text.StringBuilder();
GameObject g = null;
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) if (s.gameObject.activeInHierarchy && s.id.Contains(key)) { g = s.gameObject; break; }
if (g == null) return "none";
sb.AppendLine(g.GetComponent<Protobot.SavedObject>().id + " at " + g.transform.position.ToString("F2"));
foreach (var h in g.GetComponentsInChildren<Protobot.HoleCollider>(true)) {
  var lp = g.transform.InverseTransformPoint(h.transform.position);
  sb.AppendLine(" hole " + lp.ToString("F3") + " r " + (lp.x*lp.x+lp.y*lp.y+lp.z*lp.z > 0 ? Mathf.Sqrt(lp.x*lp.x+lp.z*lp.z).ToString("F3") : "0") + " scale " + h.transform.lossyScale.ToString("F3") + " det " + (h.holeData != null ? h.holeData.ToString() : "") );
}
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.Screw>(FindObjectsSortMode.None)) {
  if ((s.transform.position - g.transform.position).magnitude > 2f) continue;
  var lp = g.transform.InverseTransformPoint(s.transform.position);
  var hd = s.GetComponentInChildren<Protobot.HoleDetector>();
  sb.AppendLine(" screw " + s.GetComponent<Protobot.SavedObject>().id + " local " + lp.ToString("F3") + " holes " + (hd != null ? hd.holes.Count.ToString() : "?") + (hd != null ? " [" + string.Join(",", hd.holes.Select(x => x == null ? "null" : x.transform.parent.name)) + "]" : ""));
}
return sb.ToString();
