// (Play) Temp/cadsim.txt: "arm P" sets the highest motor's manual command (the Clawbot's arm), "pose": every robot body
// (mass, middle, up, spin, what it draws).
var cmd = System.IO.File.ReadAllText("Temp/cadsim.txt").Trim().Split(' ');
var motors = Protobot.Motion.MotorDrive.Live().OrderByDescending(m => m.transform.position.y).ToList();
if (cmd[0] == "arm") { motors[0].Manual = float.Parse(cmd[1], System.Globalization.CultureInfo.InvariantCulture); return "arm motor manual " + motors[0].Manual; }
var bodies = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 16).ToList();
return string.Join(" || ", bodies.OrderByDescending(b => b.mass).Select(b => "m " + b.mass.ToString("0.00") + " com " + b.worldCenterOfMass.ToString("F1") + " up " + b.transform.up.ToString("F2") + " w " + b.angularVelocity.magnitude.ToString("0.0") + " [" + string.Join(",", b.GetComponentsInChildren<Renderer>().Take(2).Select(r => r.name.Replace("(Clone)", ""))) + "]"));
