var b = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).First(s => s.id == "BTRY").gameObject;
var p = Protobot.Motion.Sandbox.SimPoint(b, b.transform.position);
var f = Protobot.Motion.Sandbox.SimDirection(b, Vector3.forward);
var cmds = string.Join(", ", Protobot.Motion.MotorDrive.All.Where(m => m != null).Select(m => Protobot.Motion.Controls.GivenName(m.gameObject) + " " + m.Command.ToString("F2")));
return "battery at " + p.ToString("F1") + " heading " + (Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg).ToString("F0") + " | " + cmds;
