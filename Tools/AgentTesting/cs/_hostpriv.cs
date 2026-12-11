// Play: hosts a private test room (invite only, nobody else sees it) and shows the room page.
var o = new Protobot.Online.MatchSessions.HostOptions { name = "Agent test room", mode = 0, maxPlayers = 4, inviteOnly = true };
var t = Protobot.Online.MatchSessions.Host(o);
System.AppDomain.CurrentDomain.SetData("hostTask", t);
return "hosting";
