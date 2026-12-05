var v = System.IO.File.ReadAllText("Temp/chassisonly.txt").Trim(); Protobot.EditorTools.ClawbotRig.ChassisOnly = v == "1"; Protobot.EditorTools.ClawbotRig.NoClaw = v == "2"; return "mode " + v;
