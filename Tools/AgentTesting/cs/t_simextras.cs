var o = new System.Text.StringBuilder();
o.Append("interlocks " + Protobot.Motion.Sandbox.Interlocks.Count + "\n");
foreach (var i in Protobot.Motion.Sandbox.Interlocks) o.Append("  " + i.a.name + " / " + i.b.name + "\n");
o.Append("loose " + Protobot.Motion.Sandbox.LooseParts.Count + ": " + string.Join(", ", Protobot.Motion.Sandbox.LooseParts.Select(g => g.GetComponent<Protobot.SavedObject>()?.id)) + "\n");
var joints = UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None);
o.Append("configurable joints " + joints.Length + ", hinge " + UnityEngine.Object.FindObjectsByType<HingeJoint>(FindObjectsSortMode.None).Length + ", spring " + UnityEngine.Object.FindObjectsByType<SpringJoint>(FindObjectsSortMode.None).Length);
return o.ToString();
