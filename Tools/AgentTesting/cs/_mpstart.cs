// Play: host starts the match; or "game" state. Temp/mpstart.txt: "start" / "game"
var cmd = System.IO.File.ReadAllText("Temp/mpstart.txt").Trim();
if (cmd == "start") return Protobot.Online.OnlineMatch.HostStart() ?? "started";
var g = Protobot.Game.SkillsGame.Current;
if (g == null) return "no game";
return "state " + g.state + " online " + g.online + " locked " + g.onlineLocked + " red " + g.redAlliance + " quadrant " + g.startQuadrant + " left " + (g.onlineSetupUntil - UnityEngine.Time.unscaledTime).ToString("F0") + "s legal " + g.Legal;
