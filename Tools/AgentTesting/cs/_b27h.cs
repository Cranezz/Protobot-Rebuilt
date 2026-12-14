// (Play, simulating) pushes the tied stage (the body of the 3/4" screw at (-9.38, 6.27, -30.91)) up with a force (Temp/b27h.txt: lbf), and the interlock joints on it.
var screw = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(o => o.id != null && o.id.StartsWith("SCRW-3/4")).OrderBy(o => (o.transform.position - new Vector3(-9.38f, 6.27f, -30.91f)).magnitude).First();
var rb = Protobot.Motion.Sandbox.BodyOf(screw.gameObject);
var f = float.Parse(System.IO.File.ReadAllText("Temp/b27h.txt").Trim());
rb.AddForce(Vector3.up * f * 4.448f * 39.37f, ForceMode.Force);
var sb = new System.Text.StringBuilder("body " + rb.name + " mass " + rb.mass + " v " + rb.linearVelocity.ToString("F2") + "\n");
foreach (var j in rb.GetComponents<ConfigurableJoint>()) sb.Append(" joint to " + (j.connectedBody ? j.connectedBody.mass.ToString("F3") : "world") + " x " + j.xMotion + " y " + j.yMotion + " ang " + j.angularXMotion + " axis " + rb.transform.TransformDirection(j.axis).ToString("F2") + " limit " + j.linearLimit.limit + " force " + j.currentForce.magnitude.ToString("F0") + "\n");
foreach (var other in UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None)) if (other.connectedBody == rb) sb.Append(" from " + other.GetComponent<Rigidbody>().mass.ToString("F3") + " x " + other.xMotion + " y " + other.yMotion + " ang " + other.angularXMotion + " axis " + other.transform.TransformDirection(other.axis).ToString("F2") + " limit " + other.linearLimit.limit + " force " + other.currentForce.magnitude.ToString("F0") + "\n");
return sb.ToString();
