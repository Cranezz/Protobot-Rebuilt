var nl = System.Environment.NewLine; var sb = new System.Text.StringBuilder();
var claw = UnityEngine.Object.FindObjectsByType<Protobot.Motion.ClawMotion>(FindObjectsSortMode.None).OrderBy(c => c.transform.position.x).First();
foreach (var h in claw.GetComponentsInChildren<Protobot.HoleCollider>(true).Where(x => x.name == "Pad Hole")) {
  var c = h.GetComponent<Collider>();
  sb.Append(claw.transform.InverseTransformPoint(h.transform.position).ToString("F3") + " scale " + h.transform.lossyScale.ToString("F3") + " layer " + h.gameObject.layer + " active " + h.gameObject.activeInHierarchy + " col " + (c != null ? c.GetType().Name + " en " + c.enabled + " trig " + c.isTrigger : "none") + " part " + h.holeData.part.name + " type " + h.holeType + nl);
}
var s = UnityEngine.Object.FindObjectsByType<Protobot.Screw>(FindObjectsSortMode.None).First(x => claw.transform.InverseTransformPoint(x.transform.position).magnitude < 6f);
var det = s.GetComponentInChildren<Protobot.HoleDetector>(true);
sb.Append("screw det " + (det != null) + " active " + (det != null && det.gameObject.activeInHierarchy) + " colliders " + (det != null ? string.Join(",", det.GetComponents<Collider>().Select(x => x.GetType().Name + " en " + x.enabled)) : "") + " layer " + (det != null ? det.gameObject.layer : -1) + nl);
var hits = Physics.OverlapSphere(s.transform.position - s.transform.forward * 0.7f, 0.15f, ~0, QueryTriggerInteraction.Collide);
sb.Append("near screw: " + string.Join(", ", hits.Select(x => x.name + "@" + x.gameObject.layer)));
return sb.ToString();
