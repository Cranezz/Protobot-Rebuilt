// Temp/privtoggle.txt: "on" / "off" (ReplayPrivacy.Private: the player's shared replays follow it).
var c = System.IO.File.ReadAllText("Temp/privtoggle.txt").Trim();
Protobot.Game.ReplayPrivacy.Private = c == "on";
return "set " + Protobot.Game.ReplayPrivacy.Private + " (player " + Protobot.Online.OnlineServices.Name + ")";
