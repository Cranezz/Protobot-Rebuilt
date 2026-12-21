// (Play, #35's build, not simulating) the two lift motors (on the tower) hold when not driven.
var n = 0;
foreach (var m in Protobot.Motion.MotorDrive.All) if (m != null && m.transform.position.y > 2f) { Protobot.Motion.Dynamics.SetToken(m.gameObject, "hold", "1"); n++; }
return "holding " + n;
