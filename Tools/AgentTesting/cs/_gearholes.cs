var sb = new System.Text.StringBuilder();
foreach (var id in new[] { "GEAR-Normal-36T", "GEAR-Normal-60T", "GEAR-Normal-84T", "GEAR-High Strength-36T", "GEAR-High Strength-60T", "GEAR-Normal-12T" }) {
  var g = Protobot.PartsManager.GeneratePart(id, new Vector3(100, 0, 0), Quaternion.identity);
  if (g == null) { sb.AppendLine(id + " none"); continue; }
  var b = g.GetComponent<Renderer>().bounds;
  sb.Append(id + " size " + b.size.ToString("F2") + " holes:");
  foreach (var h in g.GetComponentsInChildren<Protobot.HoleCollider>(true)) { var p = h.transform.position - b.center; sb.Append(" (" + p.x.ToString("F2") + "," + p.y.ToString("F2") + "," + p.z.ToString("F2") + " f" + h.transform.forward.ToString("F1") + ")"); }
  sb.AppendLine();
  UnityEngine.Object.Destroy(g);
}
return sb.ToString();
