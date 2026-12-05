var sb = new System.Text.StringBuilder();
foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
  if (o.id == null || !o.id.StartsWith("CLMP")) continue;
  sb.AppendLine(o.id + " role " + Protobot.Builds.PartStandards.RoleOf(o.id, o.gameObject));
  foreach (var h in o.GetComponentsInChildren<Protobot.HoleCollider>()) sb.AppendLine("  hole " + h.holeType + " at " + h.transform.position.ToString("F3") + " fwd " + h.transform.forward.ToString("F3") + " scale " + h.transform.lossyScale.ToString("F3"));
  break;
}
return sb.ToString();
