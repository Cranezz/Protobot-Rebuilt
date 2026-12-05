// (Play, sandbox) The PTO rig's cylinder: rod and rod plate movement, the slide joints.
var rig = System.Type.GetType("Protobot.EditorTools.MotionTestRig, Assembly-CSharp-Editor");
var parts = (System.Collections.Generic.Dictionary<string, GameObject>)rig.GetField("CoupleParts").GetValue(null);
var cyl = parts["cylinder"].GetComponent<Protobot.Motion.PneumaticCylinder>();
var sb = new System.Text.StringBuilder();
System.Action<string, GameObject> M = (n, g) => { if (g == null) { sb.AppendLine(n + " none"); return; } var c = g.GetComponent<Renderer>() != null ? g.GetComponent<Renderer>().bounds.center : g.transform.position; sb.AppendLine(n + " moved " + (Protobot.Motion.Sandbox.SimPoint(g, c) - c).ToString("F2")); };
M("cylinder", cyl.gameObject); M("rod", cyl.Rod != null ? cyl.Rod.gameObject : null); M("thread", cyl.Thread != null ? cyl.Thread.gameObject : null); M("back", parts["back"]); M("shaft b", parts["shaft b"]); M("gear b", parts["gear b"]); M("fixed", parts["fixed"]); M("gear a", parts["gear a"]);
foreach (var kv in parts) if (!new[]{"cylinder","back","shaft b","gear b","fixed","gear a","motor","shaft a"}.Contains(kv.Key)) M(kv.Key, kv.Value);
foreach (var j in UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None))
  if (j.xMotion != ConfigurableJointMotion.Locked) sb.AppendLine("slide " + j.name + " -> " + (j.connectedBody != null ? j.connectedBody.name + " m " + j.connectedBody.mass.ToString("F3") : "world") + " x " + j.xMotion + " limit " + j.linearLimit.limit.ToString("F2") + " drive " + j.xDrive.positionSpring + "/" + j.xDrive.positionDamper + "/" + j.xDrive.maximumForce + " target " + j.targetPosition.ToString("F2") + " tv " + j.targetVelocity.ToString("F2") + " m " + j.GetComponent<Rigidbody>().mass.ToString("F3"));
return sb.ToString();
