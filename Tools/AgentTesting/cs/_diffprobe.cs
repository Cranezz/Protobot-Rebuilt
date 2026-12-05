var sb = new System.Text.StringBuilder();
foreach (var go in Resources.LoadAll<GameObject>("Part Prefabs")) {
  var pt = go.GetComponent<Protobot.PartType>();
  if (pt == null || pt.id != "VXADVANCEDGEARS") continue;
  foreach (Transform t in go.transform) {
    if (!t.name.Contains("Differential") && !t.name.Contains("Bevel")) continue;
    var mf = t.GetComponent<MeshFilter>();
    sb.AppendLine(t.name + " mesh " + (mf != null ? mf.sharedMesh.name + " sub " + mf.sharedMesh.subMeshCount + " b " + mf.sharedMesh.bounds.center.ToString("F3") + " " + mf.sharedMesh.bounds.size.ToString("F3") : "-"));
    foreach (var h in t.GetComponentsInChildren<Protobot.HoleCollider>(true)) sb.AppendLine("  hole " + h.transform.localPosition.ToString("F3") + " fwd " + (h.transform.localRotation * Vector3.forward).ToString("F2") + " scale " + h.transform.localScale.ToString("F3") + " " + h.holeType);
  }
}
return sb.ToString();
