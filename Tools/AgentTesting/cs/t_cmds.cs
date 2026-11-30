var o = new System.Text.StringBuilder();
foreach (var m in Protobot.Motion.MotorDrive.All) if (m != null) o.Append(m.Label + " command " + m.Command.ToString("F4") + " level " + m.Level.ToString("F3") + "\n");
return o.ToString();
