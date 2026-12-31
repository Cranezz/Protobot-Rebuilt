// (Play, simulating) pairs of colliders of different bodies touching or within 0.03" that aren't told to pass: the bodies' masses, the shapes' names, where
var cols = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.attachedRigidbody != null && !c.isTrigger && c.enabled && c.gameObject.layer == 16).ToList(); Physics.SyncTransforms();
var sb = new System.Text.StringBuilder(); int n = 0;
for (int i = 0; i < cols.Count; i++) for (int j = i + 1; j < cols.Count; j++) { var a = cols[i]; var b = cols[j]; if (a.attachedRigidbody == b.attachedRigidbody || Physics.GetIgnoreCollision(a, b)) continue;
  var ba = a.bounds; ba.Expand(0.06f); if (!ba.Intersects(b.bounds)) continue;
  var ra = a.attachedRigidbody; var rb = b.attachedRigidbody; bool joined = ra.GetComponents<Joint>().Any(q => q.connectedBody == rb && !q.enableCollision) || rb.GetComponents<Joint>().Any(q => q.connectedBody == ra && !q.enableCollision); if (joined) continue;
  Vector3 dir; float d; var hit = Physics.ComputePenetration(a, a.transform.position + Vector3.up * 0f, a.transform.rotation, b, b.transform.position + Vector3.down * 0.03f, b.transform.rotation, out dir, out d) || Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position + Vector3.up * 0.03f, b.transform.rotation, out dir, out d);
  if (hit && n++ < 25) sb.Append("m" + ra.mass.ToString("F3") + " " + a.name + " / m" + rb.mass.ToString("F3") + " " + b.name + " " + d.ToString("F3") + " " + dir.ToString("F1") + " at " + a.bounds.center.ToString("F2") + " " + b.bounds.center.ToString("F2") + "\n"); }
return n + " touching\n" + sb;
