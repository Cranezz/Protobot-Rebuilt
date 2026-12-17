// (Play, simulating) Each body with a wheel or gear renderer: its position in the main body's frame, spin about the main body's x (rad/s), mass, renderers.
var bodies = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 16).ToList();
var main = bodies.OrderByDescending(b => b.mass).First();
var sb = new System.Text.StringBuilder();
foreach (var rb in bodies) {
  var names = rb.GetComponentsInChildren<Renderer>().Select(r => r.name.Replace("(Clone)", "")).ToList();
  if (!names.Any(n => n.Contains("3.25") || n.Contains("60T"))) continue;
  var lp = main.transform.InverseTransformPoint(rb.worldCenterOfMass);
  var w = main.transform.InverseTransformDirection(rb.angularVelocity - main.angularVelocity);
  sb.Append(lp.ToString("F1") + " w " + w.ToString("F1") + " m " + rb.mass.ToString("0.000") + " [" + string.Join(",", names.Take(5)) + "]\n");
}
return sb.ToString();
