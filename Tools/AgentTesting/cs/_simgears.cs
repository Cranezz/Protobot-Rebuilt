// Play, while simulating: every gear's (and motor's) turn in the simulation from its build pose, degrees about its axle
// (the hole along the axle: the part's closest axis to world z/x/y by its middle hole), and the body it rides on.
var sb = new System.Text.StringBuilder();
foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
  if (o.id == null || !o.gameObject.activeInHierarchy) continue;
  var gear = o.id.StartsWith("GEAR") || o.id.Contains("Gear") || o.id.StartsWith("MOTR") || o.id.StartsWith("SHFT") || o.id.Contains("Collar");
  if (!gear) continue;
  var t = o.transform;
  // the axle: the part's axis most along world z (the DR4B's shafts are along z)
  var axes = new[] { t.right, t.up, t.forward }; var axis = axes[0];
  foreach (var a in axes) if (UnityEngine.Mathf.Abs(a.z) > UnityEngine.Mathf.Abs(axis.z)) axis = a;
  var ref0 = UnityEngine.Vector3.ProjectOnPlane(UnityEngine.Vector3.up, axis).normalized;
  var now = Protobot.Motion.Sandbox.SimDirection(o.gameObject, ref0);
  var simAxis = Protobot.Motion.Sandbox.SimDirection(o.gameObject, axis);
  var ang = UnityEngine.Vector3.SignedAngle(ref0, UnityEngine.Vector3.ProjectOnPlane(now, simAxis), simAxis);
  var rb = Protobot.Motion.Sandbox.BodyOf(o.gameObject);
  sb.AppendLine(o.id + " at " + t.position.ToString("F2") + " turned " + ang.ToString("F1") + " body " + (rb == null ? "-" : rb.name + (rb.isKinematic ? " (kinematic)" : "")));
}
return sb.ToString();
