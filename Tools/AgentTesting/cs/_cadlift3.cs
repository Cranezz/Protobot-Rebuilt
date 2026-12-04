// Temp/cadlift.txt read by _cadlift; this one: interlocks, bodies, fastest bodies now
var sb = new System.Text.StringBuilder();
sb.Append("interlocks " + Protobot.Motion.Sandbox.Interlocks.Count + ": ");
foreach (var il in Protobot.Motion.Sandbox.Interlocks) sb.Append(il.a.name + "|" + il.b.name + " " + il.down.ToString("F1") + "/" + il.up.ToString("F1") + "; ");
var bodies = new System.Collections.Generic.List<UnityEngine.Rigidbody>();
foreach (var rb in UnityEngine.Object.FindObjectsByType<UnityEngine.Rigidbody>(UnityEngine.FindObjectsSortMode.None)) if (rb.gameObject.layer == 16) bodies.Add(rb);
bodies.Sort((x, y) => y.linearVelocity.magnitude.CompareTo(x.linearVelocity.magnitude));
sb.Append(" bodies " + bodies.Count + ", fastest: ");
for (var i = 0; i < System.Math.Min(6, bodies.Count); i++) sb.Append(bodies[i].name + " v " + bodies[i].linearVelocity.magnitude.ToString("F0") + " m " + bodies[i].mass.ToString("F2") + " y " + bodies[i].position.y.ToString("F1") + "; ");
var joints = UnityEngine.Object.FindObjectsByType<UnityEngine.ConfigurableJoint>(UnityEngine.FindObjectsSortMode.None);
sb.Append(" joints " + joints.Length);
return sb.ToString();
