// (Play) a skills game from start to exit: Temp/gameflow.txt "open" / "start" / "state" / "end" / "exit"
var cmd = System.IO.File.ReadAllText("Temp/gameflow.txt").Trim();
var g = Protobot.Game.SkillsGame.Current;
if (cmd == "open") { var def = Resources.LoadAll<Protobot.Game.GameDefinition>("Games")[0]; Protobot.Game.SkillsGame.Open(def, true); g = Protobot.Game.SkillsGame.Current; return "open: active " + Protobot.Game.SkillsGame.Active + " problem " + Protobot.Game.SkillsGame.RobotProblem(); }
if (g == null) return "no game";
if (cmd == "start") { g.StartRun(); return "state " + g.state; }
if (cmd == "end") { g.EndRun(); return "state " + g.state; }
if (cmd == "exit") { g.Exit(); return "active " + Protobot.Game.SkillsGame.Active; }
return "state " + g.state + " active " + Protobot.Game.SkillsGame.Active + " sandbox " + Protobot.Motion.Sandbox.Running;
