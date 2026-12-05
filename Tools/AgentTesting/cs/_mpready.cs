var s = Protobot.Online.MatchSessions.Current;
s.CurrentPlayer.SetProperty("team", new Unity.Services.Multiplayer.PlayerProperty("red"));
Protobot.Online.MatchSessions.Set("ready", "1");
var sb = new System.Text.StringBuilder();
foreach (var p in s.Players) sb.Append(Protobot.Online.MatchSessions.Get(p, Protobot.Online.MatchSessions.NameKey) + ": team " + Protobot.Online.MatchSessions.Get(p, Protobot.Online.MatchSessions.TeamKey) + ", robot '" + Protobot.Online.MatchSessions.Get(p, Protobot.Online.MatchSessions.RobotKey) + "', ready " + Protobot.Online.MatchSessions.Get(p, Protobot.Online.MatchSessions.ReadyKey) + " | ");
return sb.ToString();
