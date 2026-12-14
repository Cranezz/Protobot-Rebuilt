// (tests) lets go of the zip tie limit joints (xyz Limited, angular free) on the bodies near the lift
var n = 0;
foreach (var j in UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None))
  if (j.xMotion == ConfigurableJointMotion.Limited && j.yMotion == ConfigurableJointMotion.Limited && j.zMotion == ConfigurableJointMotion.Limited && j.angularXMotion == ConfigurableJointMotion.Free && j.connectedBody != null && j.connectedBody.mass < 0.2f && j.connectedBody.worldCenterOfMass.y > 6f) { j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Free; n++; }
return "freed " + n;
