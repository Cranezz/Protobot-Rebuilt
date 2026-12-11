// (Play) Temp/code.txt: "open" (the code window) / "close".
var c = System.IO.File.ReadAllText("Temp/code.txt").Trim();
Protobot.Online.OnlineLaunch.CloseLaunchWindow();
if (c == "open") { if (!Protobot.RobotCode.CodePanel.IsOpen) Protobot.RobotCode.CodePanel.Open(); return "open"; }
Protobot.RobotCode.CodePanel.Close();
return "closed";
