// (Play) issue #39's old ways, for comparing: Temp/b39flags.txt "M S" 0/1 = Sandbox.CascadeManyOff (only three-post ropes
// coupled), Sandbox.ChainSlipKept (a chain tie keeps every inch of slip). Set before Simulate.
var f = System.IO.File.ReadAllText("Temp/b39flags.txt").Trim().Split(' ');
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
typeof(Protobot.Motion.Sandbox).GetField("CascadeManyOff", bf).SetValue(null, f[0] == "1");
typeof(Protobot.Motion.Sandbox).GetField("ChainSlipKept", bf).SetValue(null, f[1] == "1");
return "CascadeManyOff " + (f[0] == "1") + ", ChainSlipKept " + (f[1] == "1");
