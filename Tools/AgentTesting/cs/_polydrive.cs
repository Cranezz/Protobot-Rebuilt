// (Simulating) Temp/polydrive.txt: "fwd" | "turn" | "stop": drive sides at 0.8, then the robot's place and the loose test pieces'.
var cmd = System.IO.File.ReadAllText("Temp/polydrive.txt").Trim(); var sb = new System.Text.StringBuilder();
foreach (var m in Protobot.Motion.MotorDrive.All) { if (m == null) continue; var side = Protobot.Motion.Controls.Side(m.gameObject); if (side == "") continue;
  var rev = Protobot.Motion.Controls.Reversed(m.gameObject) ? -1f : 1f; var sgn = side == "L" || side == "Left" ? 1f : -1f;
  m.Manual = cmd == "stop" ? 0f : cmd == "fwd" ? 0.8f * rev : 0.8f * rev * sgn; }
Rigidbody main = null; foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) if (rb.gameObject.layer == 16 && !rb.isKinematic && (main == null || rb.mass > main.mass)) main = rb;
sb.Append("main " + main.worldCenterOfMass.ToString("F2") + " yaw " + main.rotation.eulerAngles.y.ToString("F0") + " v " + main.linearVelocity.magnitude.ToString("F1") + "\n");
foreach (var o in Protobot.PartsManager.FindLoadedObjects()) { var id = o.GetComponent<Protobot.SavedObject>().id; if (!id.StartsWith("POLY-zt")) continue; var rb = Protobot.Motion.Sandbox.BodyOf(o); sb.Append(id + " " + rb.position.ToString("F2") + " v " + rb.linearVelocity.magnitude.ToString("F2") + "; "); }
return sb.ToString();
