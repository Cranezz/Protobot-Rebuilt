// (Play, simulating) "mark" / "read" (Temp/loose219.txt): how far every joint's two anchors are apart sideways, and how far every light body (< 0.03 kg) has moved off the body it's joined to since mark

var sb = new System.Text.StringBuilder();
int n = 0;
foreach (var j in UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None)) { var a = j.GetComponent<Rigidbody>(); var b = j.connectedBody; if (a == null || b == null || j.angularXMotion != ConfigurableJointMotion.Free || j.xMotion != ConfigurableJointMotion.Locked || j.yMotion != ConfigurableJointMotion.Locked) continue;
  var apart = Vector3.Distance(a.transform.TransformPoint(j.anchor), b.transform.TransformPoint(j.connectedAnchor)); n++;
  if (apart > 0.03f) sb.Append("apart " + apart.ToString("F3") + " m" + a.mass.ToString("F3") + "/m" + b.mass.ToString("F3") + " at " + a.worldCenterOfMass.ToString("F2") + "\n"); }
var jointed = new System.Collections.Generic.HashSet<Rigidbody>(); foreach (var j in UnityEngine.Object.FindObjectsByType<Joint>(FindObjectsSortMode.None)) { jointed.Add(j.GetComponent<Rigidbody>()); jointed.Add(j.connectedBody); }
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) if (!rb.isKinematic && rb.gameObject.layer == 16 && !jointed.Contains(rb)) sb.Append("UNJOINED m" + rb.mass.ToString("F3") + " at " + rb.worldCenterOfMass.ToString("F2") + "\n");
return n + " hinges\n" + sb;
