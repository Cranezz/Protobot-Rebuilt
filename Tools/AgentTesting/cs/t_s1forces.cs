// (Play, simulating) every joint on stage 1's body (uid 566): kind, the other body, the force it carries now (lbf).
var who = 566; try { who = int.Parse(System.IO.File.ReadAllText("Temp/s1forces.txt").Trim()); } catch {} var s1 = Protobot.Motion.Sandbox.BodyOf(Protobot.Builds.Timeline.Find(who));
var o = new System.Text.StringBuilder("stage1 v " + s1.linearVelocity.ToString("F2") + "\n");
foreach (var j in UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None)) {
    var a = j.GetComponent<Rigidbody>(); var b = j.connectedBody;
    if (a != s1 && b != s1) continue;
    var other = a == s1 ? b : a;
    var f = j.currentForce / Protobot.Motion.Sandbox.Newton / 4.448f;
    o.Append((j.xMotion == ConfigurableJointMotion.Limited && j.yMotion == ConfigurableJointMotion.Locked ? "slide " : j.xMotion == ConfigurableJointMotion.Limited && j.yMotion == ConfigurableJointMotion.Limited ? "string wall " : j.angularXMotion == ConfigurableJointMotion.Free ? "hinge " : "joint ") + "(on " + (a == s1 ? "this" : "other") + ") " + "to " + (other == null ? "world" : other.mass.ToString("0.00") + "kg") + " force " + f.ToString("F1") + " lbf (" + f.magnitude.ToString("0.0") + ")\n");
}
return o.ToString();
