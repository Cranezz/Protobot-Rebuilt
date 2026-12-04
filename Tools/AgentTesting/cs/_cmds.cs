return string.Join(" | ", Protobot.Motion.MotorDrive.Live().Select(m => m.transform.position.ToString("F1") + " cmd " + m.Command.ToString("0.00") + " lvl " + m.Level.ToString("0.00")));
