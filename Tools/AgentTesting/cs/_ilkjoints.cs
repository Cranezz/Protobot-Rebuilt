// (Play, simulating) every interlock-style slide joint (x limited, rest locked, preprocessing off): its limit, where it is
// on its slide now (0 = the middle of its travel), each body's mass and height, and the joint's force.
var sb = new System.Text.StringBuilder();
foreach (var j in UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None)) {
    if (j.xMotion != ConfigurableJointMotion.Limited || j.yMotion != ConfigurableJointMotion.Locked || j.angularXMotion != ConfigurableJointMotion.Locked || j.enablePreprocessing) continue;
    var a = j.GetComponent<Rigidbody>(); var b = j.connectedBody;
    if (b == null) continue;
    var wa = a.transform.TransformPoint(j.anchor); var wb = b.transform.TransformPoint(j.connectedAnchor);
    var axis = a.transform.TransformDirection(j.axis).normalized;
    var t = Vector3.Dot(wa - wb, axis);
    sb.Append("slide axis.y " + axis.y.ToString("0.00") + " limit +-" + j.linearLimit.limit.ToString("0.00") + " at " + t.ToString("0.00") + " | a m" + a.mass.ToString("0.000") + " y" + a.worldCenterOfMass.y.ToString("0.00") + " vy" + a.linearVelocity.y.ToString("0.0") + " | b m" + b.mass.ToString("0.000") + " y" + b.worldCenterOfMass.y.ToString("0.00") + " | force " + j.currentForce.magnitude.ToString("0") + "\n");
}
return sb.ToString();
