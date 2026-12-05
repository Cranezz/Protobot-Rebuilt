var mode = System.IO.File.Exists("Temp/coast.txt") ? System.IO.File.ReadAllText("Temp/coast.txt").Trim() : "Coast";
var n = 0;
foreach (var m in UnityEngine.Object.FindObjectsByType<Protobot.Motion.MotorDrive>(FindObjectsSortMode.None)) { Protobot.Motion.Controls.SetStopping(m.gameObject, mode); n++; }
return mode + " on " + n;
