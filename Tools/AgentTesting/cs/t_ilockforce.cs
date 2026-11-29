// (Play, simulating) each interlock slide joint: the force it carries (lbf), and where it is along its travel
// (displacement along its axis from its rest place vs the limit).
var o = new System.Text.StringBuilder();
foreach (var j in UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None)) {
    if (j.xMotion != ConfigurableJointMotion.Limited || j.yMotion != ConfigurableJointMotion.Locked || j.connectedBody == null) continue;
    var a = j.GetComponent<Rigidbody>(); var b = j.connectedBody;
    var anchorW = a.transform.TransformPoint(j.anchor); var connW = b.transform.TransformPoint(j.connectedAnchor);
    var axis = a.transform.TransformDirection(j.axis).normalized;
    var along = Vector3.Dot(anchorW - connW, axis);
    var off = (anchorW - connW) - along * axis;
    o.Append("slide " + a.mass.ToString("0.00") + " on " + b.mass.ToString("0.00") + " axis " + axis.ToString("F2") + " at " + along.ToString("0.00") + " of +-" + j.linearLimit.limit.ToString("0.00") + " sideways " + off.magnitude.ToString("0.000") + " force " + (j.currentForce.magnitude / 4.448f / Protobot.Motion.Sandbox.Newton).ToString("0.0") + " lbf\n");
}
return o.ToString();
