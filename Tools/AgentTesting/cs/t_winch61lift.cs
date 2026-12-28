// (Play) #61, after t_winch61.cs "clear": a string from the spacer drum over the tower's top pulley down to the lowest hole of
// the middle stage (the first interlock's part a, found in Simulate: Temp/lift61.txt keeps its Timeline id). "find" (simulating)
// / "make" (building) / "read" (simulating: the stage's height from built, the string).
var cmd = System.IO.File.ReadAllText("Temp/lift61cmd.txt").Trim();
if (cmd == "find") {
    var il = Protobot.Motion.Sandbox.Interlocks[1];
    var id = Protobot.Builds.Timeline.IdOf(il.a.GetComponent<Protobot.SavedObject>());
    System.IO.File.WriteAllText("Temp/lift61.txt", id.ToString());
    return "stage " + il.a.name + " id " + id;
}
var stage = Protobot.Builds.Timeline.Find(int.Parse(System.IO.File.ReadAllText("Temp/lift61.txt").Trim()));
if (cmd == "read") {
    var c = stage.GetComponent<Renderer>().bounds.center;
    var now = Protobot.Motion.Sandbox.SimPoint(stage, c);
    var s = "stage moved " + (now - c).ToString("F2");
    foreach (var line in Protobot.Motion.StringLine.All) if (line != null) s += " | turns " + line.TurnsNow.ToString("F2") + " " + line.Describe().Split('\n')[0];
    return s;
}
Protobot.HoleCollider low = null;
foreach (var h in stage.GetComponentsInChildren<Protobot.HoleCollider>(true)) if (low == null || h.transform.position.y < low.transform.position.y) low = h;
var route = new System.Collections.Generic.List<Protobot.Motion.StringNode>();
Protobot.Motion.BandPost spacer;
Protobot.Motion.StringUi.PostAt(new Ray(new Vector3(-19.954f, 32.084f, -31.439f), (new Vector3(-14.289f, 8.421f, -31.397f) - new Vector3(-19.954f, 32.084f, -31.439f)).normalized), out spacer);
route.Add(new Protobot.Motion.StringNode { post = spacer });
route.Add(new Protobot.Motion.StringNode { post = Protobot.Motion.StringLine.Attach(new Vector3(-12.3f, 20.482f, -31.4f), new Vector3(0f, -0.0011f, 1f), 0.3212f, false, null) });
route.Add(new Protobot.Motion.StringNode { post = Protobot.Motion.StringLine.Attach(low.transform.position, low.transform.forward, 0.08f, true, null) });
Protobot.Motion.StringUi.MarkSpools(route);
var kind = Protobot.Motion.StringKind.Of("VEX");
var path = Protobot.Motion.StringLine.PathOf(route, kind, 3f);
if (!path.Valid) return "path: " + path.problem;
var gen = Protobot.PartsManager.GetPartType("STRG").GetComponent<Protobot.PartGenerator>();
gen.param1.value = kind.key;
var obj = gen.Generate(route[0].post.Center, Quaternion.identity);
obj.GetComponent<Protobot.Motion.StringLine>().Set(route, path.tight + 0.1f, 3f);
return "made: spacer post on " + spacer.part.name + " (" + spacer.what + ") spool " + route[0].spool + ", hole on " + route[2].post.part.name + " at " + low.transform.position.ToString("F2");
