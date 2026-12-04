// Along(shaft, gear hole) for the imported claw's shaft.
var sb = new System.Text.StringBuilder();
var f = typeof(Protobot.CadImport.Fastening).GetMethod("Along", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var gp = new UnityEngine.Vector3(-0.779f, 1.852f, -3.317f); var ga = new UnityEngine.Vector3(0.012f, 1f, 0.019f).normalized;
foreach (var sp in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
    if (!sp.id.StartsWith("SHFT")) continue;
    if ((sp.transform.position - gp).magnitude > 3f) continue;
    var cp = sp.GetComponent<Protobot.ConnectingPart>();
    sb.Append(sp.id + " cp " + (cp != null));
    if (cp == null) { sb.Append("\n"); continue; }
    var rs = sp.GetComponentsInChildren<UnityEngine.Renderer>();
    sb.Append(" renderers " + rs.Length);
    if (rs.Length > 0) sb.Append(" box " + rs[0].bounds.center.ToString("F3") + " ext " + rs[0].bounds.extents.ToString("F3"));
    sb.Append(" along " + f.Invoke(null, new object[] { cp, gp, ga, 0.08f, 0.1f }) + "\n");
}
return sb.ToString();
