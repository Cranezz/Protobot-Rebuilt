var g = Protobot.Game.SkillsGame.Current;
var s = Protobot.Game.HighStakesScoring.Evaluate(g.field, g.Rings, g.MobileGoals, false, 0, 0, UnityEngine.Vector3.zero, true);
return string.Join("\n", s.details) + "\nitems " + s.items.Count;
