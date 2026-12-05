var sb = new System.Text.StringBuilder();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
  if (!(s.id.StartsWith("MOTR") || s.id.Contains("Wheel") || s.id.StartsWith("OMNI") || s.id.StartsWith("TWHL"))) continue;
  sb.Append(s.id + " scale " + s.transform.lossyScale + ": ");
  foreach (var r in s.GetComponentsInChildren<UnityEngine.MeshRenderer>()) {
    var mf = r.GetComponent<UnityEngine.MeshFilter>();
    sb.Append(r.name + " " + r.bounds.size + " sub " + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : -1) + " en " + r.enabled + "; ");
  }
  sb.AppendLine();
}
return sb.ToString();
