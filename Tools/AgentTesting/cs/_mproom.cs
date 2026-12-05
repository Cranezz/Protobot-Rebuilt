// Play: the online screen from scripts. Temp/mproom.txt: "quick" / "sample" / "ready" / "state" / "leave"
var cmd = System.IO.File.ReadAllText("Temp/mproom.txt").Trim();
var screen = UnityEngine.Object.FindAnyObjectByType<Protobot.Online.OnlineScreen>();
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
if (cmd == "quick") { screen.GetType().GetMethod("QuickMatch", flags).Invoke(screen, null); return "quick"; }
if (cmd == "sample") { screen.UseSample(); return "sample"; }
if (cmd == "ready") { Protobot.Online.MatchSessions.Set(Protobot.Online.MatchSessions.ReadyKey, "1"); return "ready"; }
if (cmd == "leave") { _ = Protobot.Online.MatchSessions.Leave(null); return "left"; }
var s = Protobot.Online.MatchSessions.Current;
if (s == null) return "no session";
var sb = new System.Text.StringBuilder("code " + s.Code + " host " + s.IsHost + " seats " + Protobot.Online.MatchSessions.SessionProp(Protobot.Online.MatchSessions.SeatsKey) + " mode " + Protobot.Online.MatchSessions.SessionProp(Protobot.Online.MatchSessions.ModeKey) + "\n");
foreach (var p in s.Players) sb.AppendLine(Protobot.Online.MatchSessions.Get(p, "name") + " seat " + Protobot.Online.MatchSessions.Get(p, "seat") + " team " + Protobot.Online.MatchSessions.Get(p, "team") + " robot " + Protobot.Online.MatchSessions.Get(p, "robot") + " ready " + Protobot.Online.MatchSessions.Get(p, "ready"));
return sb.ToString();
