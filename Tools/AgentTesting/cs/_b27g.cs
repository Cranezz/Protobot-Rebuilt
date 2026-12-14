return Protobot.Motion.Sandbox.ChainTiesText() + "\ncmds " + string.Join(",", Protobot.Motion.MotorDrive.All.Where(m => m != null).Select(m => m.Command.ToString("F1")));
