var g = Protobot.Game.SkillsGame.Current;
if (g == null) return "no game";
var f = typeof(Protobot.Online.OnlineMatch).GetField("TestAllowIllegal", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
if (f != null) f.SetValue(null, true);
if (g.onlineReady == null) return "no onlineReady";
g.onlineReady();
return "ready sent";
