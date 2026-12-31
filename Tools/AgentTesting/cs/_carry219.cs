// Temp/carry219.txt: 1 = each shaft's drive by what it turns (build 219), 0 = alike (before); set before Simulate
var a = System.IO.File.ReadAllText("Temp/carry219.txt").Trim(); typeof(Protobot.Motion.Sandbox).GetField("SharesByLoad", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, a == "1"); return "by load " + a;
