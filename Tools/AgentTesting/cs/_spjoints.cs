// (Play, simulating) joints touching the light bodies high up (the top idlers): kind, other body, axis distance to the body's middle.
var sb = new System.Text.StringBuilder();
var all = UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None);
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) {
    if (rb.gameObject.layer != 16 || rb.mass > 0.01f || rb.worldCenterOfMass.y < 12f) continue;
    sb.Append("body m" + rb.mass.ToString("0.000") + " at " + rb.worldCenterOfMass.ToString("F2") + "\n");
    foreach (var j in all) {
        var owner = j.GetComponent<Rigidbody>();
        if (owner != rb && j.connectedBody != rb) continue;
        var other = owner == rb ? j.connectedBody : owner;
        var axis = j.transform.TransformDirection(j.axis).normalized;
        var anchor = j.transform.TransformPoint(j.anchor);
        sb.Append("  joint " + (owner == rb ? "owned" : "on other") + " other m" + (other ? other.mass.ToString("0.000") : "world") + " ax " + j.angularXMotion + "/" + j.angularYMotion + "/" + j.angularZMotion + " x " + j.xMotion + " axis " + axis.ToString("F2") + " anchor " + anchor.ToString("F2") + "\n");
    }
}
return sb.ToString();
