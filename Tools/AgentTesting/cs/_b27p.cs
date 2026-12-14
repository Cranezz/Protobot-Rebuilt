// every joint on or to the tied stage's body (and stage 2's) with its type, motions, force
var screw = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(o => o.id != null && o.id.StartsWith("SCRW-3/4")).OrderBy(o => (o.transform.position - new Vector3(-9.38f, 6.27f, -30.91f)).magnitude).First();
var rb0 = Protobot.Motion.Sandbox.BodyOf(screw.gameObject); var rb = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => Mathf.Abs(r.mass - float.Parse(System.IO.File.ReadAllText("Temp/b27o.txt").Trim())) < 0.0006f).OrderBy(r => (r.worldCenterOfMass - rb0.worldCenterOfMass).magnitude).First();
var sb = new System.Text.StringBuilder();
var bodies = new HashSet<Rigidbody> { rb };
foreach (var j in UnityEngine.Object.FindObjectsByType<Joint>(FindObjectsSortMode.None)) {
  var a = j.GetComponent<Rigidbody>();
  if (a != rb && j.connectedBody != rb) continue;
  var other = a == rb ? j.connectedBody : a;
  var cj = j as ConfigurableJoint;
  sb.Append((a == rb ? "on " : "from ") + j.GetType().Name + " other " + (other ? other.mass.ToString("F3") + other.worldCenterOfMass.ToString("F1") : "world") + (cj ? " x" + cj.xMotion + " y" + cj.yMotion + " z" + cj.zMotion + " ax" + cj.angularXMotion + " ay" + cj.angularYMotion + " lim " + cj.linearLimit.limit.ToString("F2") + " xd " + cj.xDrive.maximumForce.ToString("F0") + "/" + cj.xDrive.positionSpring + "/" + cj.xDrive.positionDamper + " axisW " + j.transform.TransformDirection(cj.axis).ToString("F2") : "") + " force " + j.currentForce.ToString("F0") + "\n");
}
return sb.ToString();
