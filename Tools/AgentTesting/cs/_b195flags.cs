// Temp/b195flags.txt "P S K B" (0/1): PinRideOff, SweepOff, SlickOff, ProfileBoxesOff (tests: build 195's old ways).
var c = System.IO.File.ReadAllText("Temp/b195flags.txt").Trim().Split(' '); var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
var n = new[] { "PinRideOff", "SweepOff", "SlickOff", "ProfileBoxesOff" };
for (var i = 0; i < n.Length; i++) typeof(Protobot.Motion.Sandbox).GetField(n[i], F).SetValue(null, c[i] == "1");
return "flags " + string.Join(" ", c);
