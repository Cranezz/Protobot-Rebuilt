typeof(Protobot.Motion.Sandbox).GetField("DebugStrings", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, true);
var dbg = typeof(Protobot.Motion.Sandbox).GetMethod("StringDebug", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
return "" + dbg.Invoke(null, null);
