// (Play, simulating) the interlock pairs: each side's body height (its rigidbody's centre of mass) and speed, and the joint's offset along its slide.
var sb = new System.Text.StringBuilder();
foreach (var i in Protobot.Motion.Sandbox.Interlocks) {
    var ra = i.a.GetComponentInParent<Rigidbody>(); var rb = i.b.GetComponentInParent<Rigidbody>();
    sb.Append(i.a.name + "@" + (ra ? ra.worldCenterOfMass.y.ToString("0.00") + " m" + ra.mass.ToString("0.000") + " v" + ra.linearVelocity.y.ToString("0.0") : "?") + "  vs  " + i.b.name + "@" + (rb ? rb.worldCenterOfMass.y.ToString("0.00") + " m" + rb.mass.ToString("0.000") + " v" + rb.linearVelocity.y.ToString("0.0") : "?") + "  down " + i.down.ToString("0.0") + " up " + i.up.ToString("0.0") + "\n");
}
foreach (var j in UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None)) {
    if (j.name != "Interlock" && !j.gameObject.name.Contains("Interlock")) continue;
}
return sb.ToString();
