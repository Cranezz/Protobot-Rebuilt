// Temp/btseq.txt: share | leave | room | roomleave | state
var cmd = System.IO.File.ReadAllText("Temp/btseq.txt").Trim();
if (cmd == "share") { Protobot.Online.BuildTogether.Share().ContinueWith(t => System.IO.File.AppendAllText("Temp/btseq.out", "share: " + (t.IsFaulted ? "FAULT " + t.Exception : (t.Result ?? "ok " + Protobot.Online.BuildTogether.Code)) + "\n")); return "sharing"; }
if (cmd == "leave") { Protobot.Online.BuildTogether.Leave(null).ContinueWith(t => System.IO.File.AppendAllText("Temp/btseq.out", "left " + t.IsFaulted + "\n")); return "leaving"; }
if (cmd == "room") { Protobot.Online.MatchSessions.QuickMatch().ContinueWith(t => System.IO.File.AppendAllText("Temp/btseq.out", "room: " + (t.IsFaulted ? "FAULT " + t.Exception : (t.Result ?? "ok")) + "\n")); return "rooming"; }
if (cmd == "roomleave") { Protobot.Online.MatchSessions.Leave(null).ContinueWith(t => System.IO.File.AppendAllText("Temp/btseq.out", "roomleft " + t.IsFaulted + "\n")); return "leaving room"; }
return "active " + Protobot.Online.BuildTogether.Active + " match " + (Protobot.Online.MatchSessions.Current != null) + " net " + (Unity.Netcode.NetworkManager.Singleton != null ? Unity.Netcode.NetworkManager.Singleton.IsListening.ToString() : "none");
