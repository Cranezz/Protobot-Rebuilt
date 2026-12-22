// (Play, simulating) Where each named motor's body and the claw's fingers are, and the robot: to see what a key does.
var sb = new System.Text.StringBuilder();
foreach (var m in Protobot.Motion.MotorDrive.Live()) {
    var p = Protobot.Motion.Sandbox.SimPoint(m.gameObject, m.transform.position);
    sb.Append(m.Label + " at " + p.ToString("0.0") + "  ");
}
var claw = UnityEngine.Object.FindFirstObjectByType<Protobot.Motion.ClawMotion>();
if (claw != null) sb.Append("claw y " + Protobot.Motion.Sandbox.SimPoint(claw.gameObject, claw.transform.position).ToString("0.0"));
var fingers = Resources.FindObjectsOfTypeAll<Rigidbody>().Where(r => r.gameObject.scene.IsValid() && r.name.ToLower().Contains("finger")).ToArray();
if (fingers.Length == 2) sb.Append("  fingers apart " + Vector3.Distance(fingers[0].worldCenterOfMass, fingers[1].worldCenterOfMass).ToString("0.00"));
return sb.ToString();
