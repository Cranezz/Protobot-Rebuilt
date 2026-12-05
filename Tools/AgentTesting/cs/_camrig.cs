// Play: a VXADVANCEDGEARS cam on a shaft at (40,20,0) (axis Z), the bracket and follower listed with their sizes/holes.
var sb = new System.Text.StringBuilder();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) if (s.transform.position.x > 35f && s.transform.position.x < 50f) UnityEngine.Object.Destroy(s.gameObject);
var ids = new System.Collections.Generic.List<string>();
foreach (var t in Protobot.PartsManager.partTypes) { var g = t.GetComponent<Protobot.PartGenerator>(); if (g == null) continue; try { foreach (var o in g.GetParam1Options()) { var id = t.id + "-" + o; if (id.Contains("Cam") || id.Contains("Follower")) ids.Add(id);} } catch {} }
foreach (var id in ids) sb.AppendLine("id " + id);
var x = 40f;
foreach (var id in ids) {
  var p = Protobot.PartsManager.GeneratePart(id, new UnityEngine.Vector3(x, 20f, 0f), UnityEngine.Quaternion.identity);
  if (p == null) { sb.AppendLine("null " + id); continue; }
  var b = p.GetComponent<UnityEngine.MeshFilter>().sharedMesh.bounds;
  sb.AppendLine(id + " bounds c " + b.center.ToString("0.000") + " size " + b.size.ToString("0.000"));
  foreach (var h in p.GetComponentsInChildren<Protobot.HoleCollider>(true)) sb.AppendLine("   hole " + h.transform.localPosition.ToString("0.000") + " fwd " + h.transform.localRotation * UnityEngine.Vector3.forward + " scale " + h.transform.localScale.ToString("0.000"));
  x += 3f;
}
return sb.ToString();
