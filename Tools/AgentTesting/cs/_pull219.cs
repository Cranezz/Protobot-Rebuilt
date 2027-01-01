// (Building, #61's build, after t_winch61lift "make") Temp/pull219.txt: "tie SLACK" = a string from the tower's lowest hole up to the stage's lowest hole, SLACK inches
// longer than it needs (the stage may rise that far and no more) / "drum SIDE" = from the same drum round a post at the tower's foot up to the stage, wound the other way (a pull-down string).
var cmd = System.IO.File.ReadAllText("Temp/pull219.txt").Trim().Split(' ');
var stage = Protobot.Builds.Timeline.Find(int.Parse(System.IO.File.ReadAllText("Temp/lift61.txt").Trim()));
var tower = Protobot.Motion.StringLine.Attach(new Vector3(-12.3f, 20.482f, -31.4f), new Vector3(0f, -0.0011f, 1f), 0.3212f, false, null).part; if (tower == null) return "no tower part";
Protobot.HoleCollider low = null, foot = null;
foreach (var h in stage.GetComponentsInChildren<Protobot.HoleCollider>()) if (low == null || h.transform.position.y < low.transform.position.y) low = h;
System.Func<Protobot.HoleCollider, float> Off = h => h.transform.position.y + 0.3f * Vector2.Distance(new Vector2(h.transform.position.x, h.transform.position.z), new Vector2(low.transform.position.x, low.transform.position.z));
GameObject bas = null; foreach (var o in Protobot.PartsManager.FindLoadedObjects()) { if (o == stage) continue; foreach (var h in o.GetComponentsInChildren<Protobot.HoleCollider>()) if (h.transform.position.y < low.transform.position.y - 1f && (foot == null || Off(h) < Off(foot))) { foot = h; bas = o; } }
if (foot == null) return "nothing lower than the stage's hole at " + low.transform.position;
var route = new System.Collections.Generic.List<Protobot.Motion.StringNode>();
var end = new Protobot.Motion.StringNode { post = Protobot.Motion.StringLine.Attach(low.transform.position, low.transform.forward, 0.08f, true, null) };
var extra = 0.05f; var turns = 0f;
if (cmd[0] == "tie") { route.Add(new Protobot.Motion.StringNode { post = Protobot.Motion.StringLine.Attach(foot.transform.position, foot.transform.forward, 0.08f, true, null) }); route.Add(end); extra = float.Parse(cmd[1]); }
else { var up = Protobot.Motion.StringLine.All.First(l => l != null && !Protobot.Extensions.IsDeleted(l.gameObject) && l.nodes[0].spool); route.Add(new Protobot.Motion.StringNode { post = up.nodes[0].post.Copy(), side = int.Parse(cmd[1]) }); route.Add(new Protobot.Motion.StringNode { post = Protobot.Motion.StringLine.Attach(foot.transform.position, foot.transform.forward, 0.08f, true, null) }); route.Add(end); Protobot.Motion.StringUi.MarkSpools(route); turns = 8f; }
var kind = Protobot.Motion.StringKind.Of("VEX"); var path = Protobot.Motion.StringLine.PathOf(route, kind, turns); if (!path.Valid) return "path: " + path.problem;
var gen = Protobot.PartsManager.GetPartType("STRG").GetComponent<Protobot.PartGenerator>(); gen.param1.value = kind.key;
var obj = gen.Generate(route[0].post.Center, Quaternion.identity); obj.GetComponent<Protobot.Motion.StringLine>().Set(route, path.tight + extra, turns);
return "made " + cmd[0] + " from " + bas.name + " " + foot.transform.position.ToString("F2") + " to " + low.transform.position.ToString("F2") + " spool " + route[0].spool + " side " + route[0].side + " tight " + path.tight.ToString("F2");
