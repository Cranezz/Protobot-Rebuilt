// (tests) Temp/strung.txt "1": interlocks only for strung stages (Sandbox.StrungOnly); "0" back
var on = System.IO.File.ReadAllText("Temp/strung.txt").Trim() == "1";
typeof(Protobot.Motion.Sandbox).GetField("StrungOnly", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, on);
return "strung only " + on;
