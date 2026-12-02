var arm = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 16 && Mathf.Abs(r.mass - 0.077f) < 0.002f).First();
var o = "";
foreach (var j in UnityEngine.Object.FindObjectsByType<Joint>(FindObjectsSortMode.None)) {
    if (j.GetComponent<Rigidbody>() != arm && j.connectedBody != arm) continue;
    o += j.GetType().Name + " on " + j.GetComponent<Rigidbody>().mass.ToString("F3") + " to " + (j.connectedBody ? j.connectedBody.mass.ToString("F3") : "world") + " axis(world) " + j.transform.TransformDirection(j.axis).ToString("F3") + " anchor " + j.transform.TransformPoint(j.anchor).ToString("F2");
    if (j is ConfigurableJoint c) o += " x " + c.angularXMotion + " y " + c.angularYMotion + " z " + c.angularZMotion + " lin " + c.xMotion + c.yMotion + c.zMotion + " limitX? " + c.lowAngularXLimit.limit + "/" + c.highAngularXLimit.limit + " proj " + c.projectionMode;
    o += "\n";
}
// the arm's shaft direction: its SHFT node's up
var sb = Protobot.Motion.Sandbox.Instance;
return o + "arm pos " + arm.position.ToString("F2") + " collisions on " + arm.detectCollisions;
