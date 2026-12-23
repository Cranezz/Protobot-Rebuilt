// (Play, #34) opens a Skills field and lists what stands in its Goals
var d = Protobot.Game.GameDefinition.All().First(x => x.title.Contains("Override")); if (!Protobot.Game.SkillsGame.Active) Protobot.Game.SkillsGame.Open(d, true);
System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor").GetMethod("Frames").Invoke(null, new object[] { 10 });
var o = "active " + Protobot.Game.SkillsGame.Active + " panel " + Resources.FindObjectsOfTypeAll<RectTransform>().Any(r => r.name == "Goal Stacks" && r.gameObject.activeInHierarchy);
foreach (var f in UnityEngine.Object.FindObjectsByType<Protobot.Game.GameField>(FindObjectsSortMode.None)) foreach (var g in f.goals) { var n = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Count(b => (b.name == "Pin" || b.name == "Cup") && (f.ToField(b.position) - g.position).magnitude < 2f); o += "\n" + f.GoalName(g) + " count " + f.StackCount(g) + " live pieces " + n + " held " + UnityEngine.Object.FindObjectsByType<Protobot.Game.HeldStack>(FindObjectsSortMode.None).Length; }
return o;
