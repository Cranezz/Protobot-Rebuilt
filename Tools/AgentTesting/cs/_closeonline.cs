var f = typeof(Protobot.Online.OnlineWindow).GetField("screen", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var s = f.GetValue(null) as Component;
if (s != null) s.SendMessage("BackToMenu", SendMessageOptions.DontRequireReceiver);
var shot = Protobot.Online.OnlineWindow.IsOpen;
return "online open " + shot;
