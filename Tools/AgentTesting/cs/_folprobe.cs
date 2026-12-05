var sb = new System.Text.StringBuilder();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
  if (s.id == null || !(s.id.Contains("Cam Follower") || s.id.Contains("Drop Off Cam"))) continue;
  var mf = s.GetComponent<MeshFilter>(); var b = mf.sharedMesh.bounds;
  sb.AppendLine(s.id + " bounds " + b.size.ToString("0.000") + " center " + b.center.ToString("0.000") + " rot " + s.transform.rotation.eulerAngles.ToString("0"));
  foreach (var h in s.GetComponentsInChildren<Protobot.HoleCollider>(true)) sb.AppendLine("  hole local " + h.transform.localPosition.ToString("0.000") + " fwd(local) " + (Quaternion.Inverse(s.transform.rotation) * h.transform.forward).ToString("0.00") + " scale " + h.transform.localScale.ToString("0.000") + " world fwd " + h.transform.forward.ToString("0.00"));
}
return sb.ToString();
