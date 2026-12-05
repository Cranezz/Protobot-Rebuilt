var g = Protobot.Game.SkillsGame.Current; if (g != null) g.Exit();
Protobot.Game.SkillsGame.Open(Protobot.Game.GameDefinition.Current, true, Protobot.Game.SkillsGame.Mode.Skills);
return Protobot.Game.SkillsGame.Current != null ? "open" : "no";
