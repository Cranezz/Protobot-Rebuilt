// (Play, sandbox) Every simulated body: mass, max angular speed, angular velocity, its joints (to what, motions, drives).
var sb = new System.Text.StringBuilder();
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) {
  if (rb.gameObject.layer != 16) continue;
  sb.AppendLine(rb.name + "#" + rb.GetInstanceID() + " m " + rb.mass.ToString("F3") + " maxw " + rb.maxAngularVelocity + " w " + rb.angularVelocity.ToString("F2") + " kin " + rb.isKinematic + " children " + rb.transform.childCount);
  foreach (var j in rb.GetComponents<ConfigurableJoint>())
    sb.AppendLine("   joint -> " + (j.connectedBody != null ? j.connectedBody.name + "#" + j.connectedBody.GetInstanceID() : "world") + " ax " + j.axis.ToString("F2") + " angX " + j.angularXMotion + " angYZ " + j.angularYMotion + "/" + j.angularZMotion + " lin " + j.xMotion + j.yMotion + j.zMotion + " driveX spring " + j.angularXDrive.positionSpring + " damp " + j.angularXDrive.positionDamper + " max " + j.angularXDrive.maximumForce + " tv " + j.targetAngularVelocity.ToString("F2") + " friction? " + j.enableCollision);
}
return sb.ToString();
