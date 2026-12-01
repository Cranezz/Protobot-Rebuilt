// (Play) runs the claw motor by hand: Temp/clawmotor.txt = power (-1..1, 0 stops)
var p = float.Parse(System.IO.File.ReadAllText("Temp/clawmotor.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture);
var m = Protobot.Motion.MotorDrive.Live().First(x => Protobot.Motion.Controls.GivenName(x.gameObject) == "Claw");
m.Manual = p;
return "claw motor manual " + p;
