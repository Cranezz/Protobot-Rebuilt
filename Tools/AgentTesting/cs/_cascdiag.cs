// (Play, simulating) chain ties, strings' last step, and every robot body (mass, height, speed).
var sb = new System.Text.StringBuilder();
var t = typeof(Protobot.Motion.Sandbox);
t.GetField("DebugStrings", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, true);
sb.Append("chain ties:\n" + Protobot.Motion.Sandbox.ChainTiesText() + "\n");
sb.Append("strings:\n" + Protobot.Motion.Sandbox.StringDebug() + "\n");
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) {
    if (rb.gameObject.layer != 16 || rb.isKinematic) continue;
    var names = new System.Collections.Generic.List<string>();
    foreach (Transform c in rb.transform) { names.Add(c.name); if (names.Count > 3) break; }
    sb.Append("body " + rb.GetInstanceID() + " m " + rb.mass.ToString("0.000") + " y " + rb.worldCenterOfMass.y.ToString("0.00") + " v " + rb.linearVelocity.magnitude.ToString("0.0") + " w " + rb.angularVelocity.magnitude.ToString("0.0") + " [" + string.Join(",", names) + "]\n");
}
return sb.ToString();
