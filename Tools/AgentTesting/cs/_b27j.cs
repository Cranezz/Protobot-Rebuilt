// (Play, simulating) Temp/b27j.txt "free" = the chain couplings let go; "push LBF" = push the tied stage up; reports its speed and joints.
var cmd = System.IO.File.ReadAllText("Temp/b27j.txt").Trim().Split(' ');
var screw = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(o => o.id != null && o.id.StartsWith("SCRW-3/4")).OrderBy(o => (o.transform.position - new Vector3(-9.38f, 6.27f, -30.91f)).magnitude).First();
var rb = Protobot.Motion.Sandbox.BodyOf(screw.gameObject);
var sb = new System.Text.StringBuilder();
if (cmd[0] == "free") foreach (var j in UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None)) if (j.connectedBody == rb && j.xMotion == ConfigurableJointMotion.Locked && j.yMotion == ConfigurableJointMotion.Free) { j.xMotion = ConfigurableJointMotion.Free; sb.Append("freed coupling\n"); }
if (cmd[0] == "push") { var cf = rb.GetComponent<ConstantForce>(); if (cf == null) cf = rb.gameObject.AddComponent<ConstantForce>(); cf.force = Vector3.up * float.Parse(cmd[1]) * 4.448f * 39.37f; }
sb.Append("v " + rb.linearVelocity.ToString("F2") + " y " + rb.worldCenterOfMass.y.ToString("F2") + "\n");
foreach (var j in rb.GetComponents<ConfigurableJoint>()) sb.Append(" joint to " + (j.connectedBody ? j.connectedBody.mass.ToString("F3") : "world") + " x " + j.xMotion + " sep " + (rb.transform.TransformPoint(j.anchor) - (j.connectedBody ? j.connectedBody.transform.TransformPoint(j.connectedAnchor) : j.connectedAnchor)).ToString("F2") + " force " + j.currentForce.ToString("F0") + "\n");
var contacts = new List<string>();
return sb.ToString();
