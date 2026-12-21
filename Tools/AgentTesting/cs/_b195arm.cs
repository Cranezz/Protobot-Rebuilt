// (Simulating) Temp/b195arm.txt "P": motors with no drive side at P (Reversed kept) and the heaviest/highest bodies' places.
var p = float.Parse(System.IO.File.ReadAllText("Temp/b195arm.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture); var sb = new System.Text.StringBuilder();
foreach (var m in Protobot.Motion.MotorDrive.All) if (m != null && Protobot.Motion.Controls.Side(m.gameObject) == "") { m.Manual = p; sb.Append(m.Label + " level " + m.Level.ToString("0.00") + "; "); }
return sb.ToString();
