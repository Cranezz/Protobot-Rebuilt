// Play: start the sandbox (base held), list every body's mass and centre of mass, then stop.
Protobot.Motion.Sandbox.Begin();
var sb = new System.Text.StringBuilder();
float total = 0f;
foreach (var rb in UnityEngine.Object.FindObjectsByType<UnityEngine.Rigidbody>(UnityEngine.FindObjectsSortMode.None)) {
  if (rb.gameObject.layer != 16) continue;
  total += rb.mass;
  sb.AppendLine(rb.mass.ToString("F3") + " kg at " + rb.worldCenterOfMass.ToString("F1"));
}
Protobot.Motion.Sandbox.Stop();
return "total " + total.ToString("F2") + "\n" + sb;
