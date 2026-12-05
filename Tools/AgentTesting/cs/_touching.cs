// Play, simulating: colliders of the robot (layer 16) pressing into each other (> 0.005"), with their bodies' build parts.
var sb = new System.Text.StringBuilder();
var cols = new System.Collections.Generic.List<UnityEngine.Collider>();
foreach (var c in UnityEngine.Object.FindObjectsByType<UnityEngine.Collider>(UnityEngine.FindObjectsSortMode.None))
  if (c.enabled && c.gameObject.activeInHierarchy && (c.gameObject.layer == 16 || c.gameObject.layer == 17) && c.attachedRigidbody != null) cols.Add(c);
var seen = new System.Collections.Generic.HashSet<string>();
for (var i = 0; i < cols.Count; i++) for (var k = i + 1; k < cols.Count; k++) {
  var a = cols[i]; var b = cols[k];
  if (a.attachedRigidbody == b.attachedRigidbody || !a.bounds.Intersects(b.bounds)) continue;
  if (UnityEngine.Physics.GetIgnoreCollision(a, b)) continue;
  if (!UnityEngine.Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out var dir, out var dist) || dist < 0.001f) continue;
  var key = a.name + "|" + b.name;
  if (!seen.Add(key)) continue;
  sb.AppendLine(a.attachedRigidbody.name + "/" + a.name + " c" + a.bounds.center.ToString("F1") + " s" + a.bounds.size.ToString("F1") + " m" + a.attachedRigidbody.mass.ToString("F3") + " <> " + b.attachedRigidbody.name + "/" + b.name + " c" + b.bounds.center.ToString("F1") + " s" + b.bounds.size.ToString("F1") + " m" + b.attachedRigidbody.mass.ToString("F3") + (b.attachedRigidbody.isKinematic ? " kin" : "") + " depth " + dist.ToString("F3"));
}
return sb.Length == 0 ? "none" : sb.ToString();
