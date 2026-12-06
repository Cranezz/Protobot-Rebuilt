var sb = new System.Text.StringBuilder();
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) {
  if (p == null || !Protobot.Motion.Linkage.IsJoint(p)) continue;
  sb.Append(p.transform.position.ToString("F1") + ":");
  foreach (var n in Protobot.GroupManager.Neighbours(p)) { var so = n.GetComponent<Protobot.SavedObject>(); var r = n.GetComponent<UnityEngine.Renderer>(); sb.Append(" " + (so != null ? so.id.Split('-')[0] : n.name) + (r != null ? r.bounds.center.ToString("F1") : "") + (Protobot.Motion.Linkage.IsGrounded(n) ? "G" : "")); }
  sb.AppendLine();
}
return sb.ToString();
