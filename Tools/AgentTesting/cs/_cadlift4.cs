// each layer-16 body: mass, y, speed, child copies' names (counted), and its joints
var sb = new System.Text.StringBuilder();
foreach (var rb in UnityEngine.Object.FindObjectsByType<UnityEngine.Rigidbody>(UnityEngine.FindObjectsSortMode.None)) {
    if (rb.gameObject.layer != 16) continue;
    var names = new System.Collections.Generic.Dictionary<string, int>();
    foreach (UnityEngine.Transform c in rb.transform) { var n = c.name.Length > 18 ? c.name.Substring(0, 18) : c.name; names[n] = names.TryGetValue(n, out var k) ? k + 1 : 1; }
    sb.Append("[" + rb.GetInstanceID() + "] m " + rb.mass.ToString("F2") + " y " + rb.position.y.ToString("F1") + " v " + rb.linearVelocity.magnitude.ToString("F0") + ": ");
    foreach (var kv in names) sb.Append(kv.Key + (kv.Value > 1 ? " x" + kv.Value : "") + ", ");
    foreach (var j in rb.GetComponents<UnityEngine.ConfigurableJoint>()) sb.Append(" J->" + (j.connectedBody ? j.connectedBody.GetInstanceID().ToString() : "world") + " ax " + j.axis.ToString("F2") + " m " + j.xMotion + j.angularXMotion + j.angularYMotion);
    sb.Append(" | ");
}
return sb.ToString();
