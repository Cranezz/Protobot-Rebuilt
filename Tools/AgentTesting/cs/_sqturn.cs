// Play: per part on an HS shaft line, the angle (mod 90) between its square hole's up and the shaft's up/right, about the shaft.
var sb = new System.Text.StringBuilder();
var shafts = new System.Collections.Generic.List<UnityEngine.Transform>();
foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None))
  if (o.id != null && o.id.StartsWith("SHFT") && o.gameObject.activeInHierarchy) { shafts.Add(o.transform); sb.AppendLine("shaft " + o.id + " " + o.transform.position.ToString("F2") + " fwd " + o.transform.forward.ToString("F3") + " up " + o.transform.up.ToString("F3")); }
foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
  if (o.id == null || o.id.StartsWith("SHFT") || !o.gameObject.activeInHierarchy) continue;
  foreach (var h in o.GetComponentsInChildren<Protobot.HoleCollider>()) {
    foreach (var s in shafts) {
      var c = h.transform.position - s.position;
      if (UnityEngine.Vector3.ProjectOnPlane(c, s.forward).magnitude > 0.15f) continue;
      if (UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(h.transform.forward, s.forward)) < 0.94f) continue;
      var a = UnityEngine.Vector3.SignedAngle(UnityEngine.Vector3.ProjectOnPlane(s.up, s.forward), UnityEngine.Vector3.ProjectOnPlane(h.transform.up, s.forward), s.forward);
      var m = ((a % 90f) + 135f) % 90f - 45f;
      sb.AppendLine("  " + o.id + " " + o.transform.position.ToString("F2") + " hole " + h.holeType + " scale " + h.transform.lossyScale.ToString("F3") + " turn " + a.ToString("F1") + " mod90 " + m.ToString("F1"));
    }
  }
}
System.IO.File.WriteAllText("Temp/sqturn.txt", sb.ToString()); return "ok";
