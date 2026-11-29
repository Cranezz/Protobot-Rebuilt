// (Play) Temp/stacksim.txt: "start" simulates and remembers each tower piece's place; "read" says how far each moved.
var cmd = System.IO.File.ReadAllText("Temp/stacksim.txt").Trim();
var tower = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)
    .Where(p => p.id != null && Protobot.StackPlaceDisplacement.Stacks(p.id) && Mathf.Abs(p.transform.position.x - 60) < 3 && Mathf.Abs(p.transform.position.z - 60) < 3)
    .OrderBy(p => p.transform.position.y).ToList();
if (cmd == "start") { if (!Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "simulating, " + tower.Count + " pieces"; }
if (cmd == "stop") { if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "stopped"; }
var o = new System.Text.StringBuilder();
foreach (var p in tower) {
    var c = p.GetComponentInChildren<Renderer>().bounds.center;
    var now = Protobot.Motion.Sandbox.SimPoint(p.gameObject, c);
    o.Append(p.id + " moved " + (now - c).ToString("F2") + "\n");
}
return o.ToString();
