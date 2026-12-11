// (Play) Temp/game.txt: "open match|skills|prog" (light field) / "run" / "exit" / "state".
var c = System.IO.File.ReadAllText("Temp/game.txt").Trim().Split(' ');
var g = Protobot.Game.SkillsGame.Current;
if (c[0] == "open") {
    if (g != null) g.Exit();
    var mode = c.Length > 1 && c[1] == "skills" ? Protobot.Game.SkillsGame.Mode.Skills : c.Length > 1 && c[1] == "prog" ? Protobot.Game.SkillsGame.Mode.Programming : Protobot.Game.SkillsGame.Mode.Match;
    Protobot.Game.SkillsGame.Open(Protobot.Game.GameDefinition.Current, true, mode);
    return Protobot.Game.SkillsGame.Current != null ? "open " + mode : "no";
}
if (g == null) return "no game";
if (c[0] == "run") { g.StartRun(); return g.state.ToString(); }
if (c[0] == "exit") { g.Exit(); return "exit"; }
if (c[0] == "finish") { g.FinishNow(); return "finish " + g.state; }
if (c[0] == "reveal") {   // the score reveal straight to its breakdown
    var r = UnityEngine.Object.FindAnyObjectByType<Protobot.Game.ScoreReveal>();
    if (r == null) return "no reveal";
    r.GetType().GetMethod("ShowBreakdown", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(r, null);
    return "breakdown";
}
return g.state + " " + g.mode + " legal " + g.Legal;
