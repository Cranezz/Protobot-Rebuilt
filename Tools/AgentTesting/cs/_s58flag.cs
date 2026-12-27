// (Play) #58: Temp/s58flag.txt "0"/"1" = Sandbox.CascadeLoopsOff (ropes out and back between two stages as stop walls).
var on = System.IO.File.ReadAllText("Temp/s58flag.txt").Trim() == "1";
typeof(Protobot.Motion.Sandbox).GetField("CascadeLoopsOff", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, on);
return "CascadeLoopsOff " + on;
