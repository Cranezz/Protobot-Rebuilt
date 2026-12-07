Protobot.Motion.MotorRunner.LeadOnly = System.IO.File.ReadAllText("Temp/leadonly.txt").Trim() == "on";
return "lead only " + Protobot.Motion.MotorRunner.LeadOnly;
