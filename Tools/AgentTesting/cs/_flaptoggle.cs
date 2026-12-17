// (game running) Temp/flaptoggle.txt: "make RPM DEPTH [N]" = a motor-driven roller (hinge motor, world-anchored) with N zip-tie
// flaps (3" long, 0.19 x 0.055) on FlapLayer, its axis along Toggle 0's, placed out from the wall so the flap tips reach
// DEPTH inches into the bar's corner circle; "read" = the toggle's turn, color, touched; "clear" removes the roller.
var c = System.IO.File.ReadAllText("Temp/flaptoggle.txt").Trim().Split(' ');
var g = Protobot.Game.SkillsGame.Current; if (g == null) return "no game";
var t = g.Toggles[0];
var old = GameObject.Find("Test flap roller");
if (c[0] == "clear") { if (old) UnityEngine.Object.Destroy(old); return "cleared"; }
if (c[0] == "read") return "turned " + t.Turned.ToString("F1") + " color " + t.SetColor + " touched " + t.TouchedByRobot + " seated " + t.Seated + " lifted " + t.Lifted.ToString("F2") + " spin " + t.body.angularVelocity.magnitude.ToString("F1") + (old ? " roller w " + old.GetComponent<Rigidbody>().angularVelocity.magnitude.ToString("F1") : "");
if (old) UnityEngine.Object.Destroy(old);
float rpm = float.Parse(c[1], System.Globalization.CultureInfo.InvariantCulture), depth = float.Parse(c[2], System.Globalization.CultureInfo.InvariantCulture);
int n = c.Length > 3 ? int.Parse(c[3]) : 4;
var axis = t.transform.TransformDirection(t.axisLocal).normalized;
var pivot = t.transform.TransformPoint(t.pivotLocal);
var outward = Vector3.ProjectOnPlane(-new Vector3(pivot.x, 0, pivot.z), axis); outward.y = 0; outward.Normalize();
float hub = 0.5f, len = 3f;
var centre = pivot + outward * (t.cornerRadius + hub + len - depth);
var go = new GameObject("Test flap roller") { layer = Protobot.Motion.Sandbox.FlapLayer };
go.transform.position = centre;
go.transform.rotation = Quaternion.LookRotation(axis, Vector3.up);
var rb = go.AddComponent<Rigidbody>(); rb.mass = 0.2f; rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.None; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; rb.maxAngularVelocity = 200f;
for (int i = 0; i < n; i++) {
  var f = new GameObject("Flap") { layer = Protobot.Motion.Sandbox.FlapLayer };
  f.transform.SetParent(go.transform, false);
  var ang = 360f * i / n;
  f.transform.localRotation = Quaternion.Euler(0, 0, ang);
  f.transform.localPosition = f.transform.localRotation * new Vector3(hub + len / 2f, 0, 0);
  var bc = f.AddComponent<BoxCollider>(); bc.size = new Vector3(len, 0.055f, 0.19f);
  Protobot.Motion.FlexGrip.RegisterFlap(bc);
}
var hj = go.AddComponent<HingeJoint>(); hj.axis = Vector3.forward; hj.anchor = Vector3.zero;
var m = hj.motor; m.targetVelocity = rpm * 6f; m.force = 1e7f; m.freeSpin = false; hj.motor = m; hj.useMotor = true;
var cj = go.AddComponent<ConfigurableJoint>(); cj.xMotion = cj.yMotion = cj.zMotion = ConfigurableJointMotion.Locked; cj.angularXMotion = ConfigurableJointMotion.Free; cj.angularYMotion = cj.angularZMotion = ConfigurableJointMotion.Locked; cj.axis = Vector3.forward;
return "roller at " + centre.ToString("F2") + " axis " + axis.ToString("F2") + " out " + outward.ToString("F2") + " toggle pivot " + pivot.ToString("F2");
