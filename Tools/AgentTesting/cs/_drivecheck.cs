// (Play) Temp/drivecheck.txt: "check" (DriveCheck's problems) | "list" (motors: label, side, rev, speed, rpm) |
// "rev LABEL" (switch its Reversed) | "side LABEL L|R|-" | "speed LABEL PCT" | "rpm LABEL N".
var cmd = System.IO.File.ReadAllText("Temp/drivecheck.txt").Trim().Split(' ');
var motors = Protobot.Motion.MotorDrive.Live();
System.Func<string, Protobot.Motion.MotorDrive> Find = label => { foreach (var mm in motors) if (mm.Label.Replace(" ", "") == label) return mm; return null; };
if (cmd[0] == "list") { var s = ""; foreach (var m in motors) s += m.Label + " side=" + Protobot.Motion.Controls.Side(m.gameObject) + " rev=" + Protobot.Motion.Controls.Reversed(m.gameObject) + " speed=" + Protobot.Motion.Controls.Speed(m.gameObject) + " rpm=" + m.Rpm + "\n"; return s; }
if (cmd[0] == "rev") { var m = Find(cmd[1]); Protobot.Motion.Controls.SetReversed(m.gameObject, !Protobot.Motion.Controls.Reversed(m.gameObject)); return "rev " + m.Label; }
if (cmd[0] == "side") { var m = Find(cmd[1]); Protobot.Motion.Controls.SetSide(m.gameObject, cmd[2] == "-" ? null : cmd[2]); return "side " + m.Label; }
if (cmd[0] == "speed") { var m = Find(cmd[1]); Protobot.Motion.Controls.SetSpeed(m.gameObject, float.Parse(cmd[2]) / 100f); return "speed " + m.Label; }
if (cmd[0] == "rpm") { var m = Find(cmd[1]); m.SetCartridge(int.Parse(cmd[2])); return "rpm " + m.Label; }
var p = Protobot.Motion.DriveCheck.Problems();
var r = p.Count + " problems\n";
foreach (var x in p) r += "- " + x.text + "\n";
return r;
