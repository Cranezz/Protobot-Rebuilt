var T = typeof(Protobot.Online.OnlineServices).Assembly.GetType("Protobot.Online.AccountAsk");
T.GetField("After", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, 1f);
return "after set to 1 s; open now " + (T.GetField("dialog", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null) != null);
