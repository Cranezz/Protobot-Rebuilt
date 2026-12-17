// (Play) Every gear whose id contains Temp/gearholes.txt: its 1.75" bolts at local x = +-1 move to x = +-0.5 (with their nuts).
var key = System.IO.File.ReadAllText("Temp/gearholes.txt").Trim();
int moved = 0;
var nuts = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(s => s.id.StartsWith("NUT")).Select(s => s.transform).ToList();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) {
  if (!s.gameObject.activeInHierarchy || !s.id.Contains(key)) continue;
  var g = s.transform;
  foreach (var sc in UnityEngine.Object.FindObjectsByType<Protobot.Screw>(FindObjectsSortMode.None)) {
    var lp = g.InverseTransformPoint(sc.transform.position);
    if (Mathf.Abs(Mathf.Abs(lp.x) - 1f) > 0.05f || Mathf.Abs(lp.y) > 0.05f || Mathf.Abs(lp.z) > 1f) continue;
    var d = g.TransformVector(new Vector3(-Mathf.Sign(lp.x) * 0.5f, 0, 0));
    var axis = sc.transform.forward;
    foreach (var n in nuts) { var v = n.position - sc.transform.position; if ((v - Vector3.Dot(v, axis) * axis).magnitude < 0.05f && v.magnitude < 3f) n.position += d; }
    sc.transform.position += d; moved++;
  }
}
Physics.SyncTransforms();
return "moved " + moved;
