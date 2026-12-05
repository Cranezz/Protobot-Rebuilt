var launch = GameObject.Find("Launch Canvas");
Protobot.PartsManager.DestroyLoadedObjects();
Protobot.EditorTools.ClawbotRig.NoClaw = System.IO.File.ReadAllText("Temp/noclaw.txt").Trim() == "1";
var r = Protobot.EditorTools.ClawbotRig.Build();
Protobot.EditorTools.ClawbotRig.NoClaw = false;
return r;
