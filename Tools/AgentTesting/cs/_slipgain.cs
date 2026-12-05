var g = float.Parse(System.IO.File.ReadAllText("Temp/slipgain.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture);
typeof(Protobot.Motion.Sandbox).GetField("SlipGain", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, g);
return "slip gain " + g;
