// (Play) opens Temp/top.pbr in the replay viewer and says which robot bodies ride on the chassis (build 108 smoothing).
var close = GameObject.Find("Close Button"); if (close != null) close.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
var viewer = UnityEngine.Object.FindAnyObjectByType<Protobot.Game.ReplayViewer>();
if (viewer == null) { Protobot.Game.Replays.OpenPath(System.IO.Path.GetFullPath("Temp/top.pbr")); return "opening (run again)"; }
var f = typeof(Protobot.Game.ReplayViewer).GetField("riding", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
var riding = (System.Array)f.GetValue(viewer);
if (riding == null) return "not ready";
var rf = typeof(Protobot.Game.ReplayViewer).GetField("replay", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
var replay = (Protobot.Game.ReplayFile)rf.GetValue(viewer);
int robot = 0, ride = 0, spin = 0;
var sb = new System.Text.StringBuilder();
for (var i = 0; i < riding.Length; i++) {
    if (!replay.objects[i].robot) continue;
    robot++;
    var r = riding.GetValue(i);
    if (r == null) { sb.Append("as recorded: body " + i + " " + string.Join(", ", replay.objects[i].proxies.Select(p => p.mesh).Distinct().Take(3)) + "\n"); continue; }
    ride++;
    var axle = (Vector3)r.GetType().GetField("axle").GetValue(r);
    if (axle != Vector3.zero) spin++;
}
return "robot bodies " + robot + " (the chassis is one), riding " + ride + ", spinning " + spin + "\n" + sb;
