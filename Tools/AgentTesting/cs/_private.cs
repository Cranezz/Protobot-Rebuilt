// Phase B test (Temp/private.txt): "open PATH cloak|full" / "coarse OUT" (the open viewer's replay as a coarse file) /
// "check PATH" (what a file carries) / "shot NAME" (Temp/NAME.png) / "close" / "state".
var line = System.IO.File.ReadAllText("Temp/private.txt").Trim();
var cmd = line.Split(' ')[0];
var arg = line.Length > cmd.Length ? line.Substring(cmd.Length + 1) : "";
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var v = Protobot.Game.ReplayViewer.Instance;
if (cmd == "open") {
    var cloak = arg.EndsWith(" cloak");
    var path = arg.Substring(0, arg.LastIndexOf(' '));
    var r = Protobot.Game.Replays.FromBytes(System.IO.File.ReadAllBytes(path));
    r.cloaked = cloak;
    Protobot.Game.ReplayViewer.Open(r, cloak);
    return "opening " + r.Title + " cloaked " + cloak + " coarse " + r.coarse;
}
if (cmd == "openfile") { Protobot.Game.Replays.OpenPath(arg); return "opening"; }
if (cmd == "coarse") {
    if (v == null) return "no viewer";
    var replay = (Protobot.Game.ReplayFile)typeof(Protobot.Game.ReplayViewer).GetField("replay", flags).GetValue(v);
    var objects = (UnityEngine.Transform[])typeof(Protobot.Game.ReplayViewer).GetField("objects", flags).GetValue(v);
    var sw = System.Diagnostics.Stopwatch.StartNew();
    var c = Protobot.Game.ReplayPrivacy.Coarse(replay, objects);
    var ms = sw.ElapsedMilliseconds;
    var bytes = Protobot.Game.Replays.ToBytes(c);
    System.IO.File.WriteAllBytes(arg, bytes);
    var shapes = 0; var cells = 0;
    foreach (var o in c.objects) if (o.robot && o.shape != null && o.shape.x > 0) { shapes++; cells += o.shape.x * o.shape.y * o.shape.z; }
    return "coarse in " + ms + " ms, " + bytes.Length / 1024 + " KB (full " + Protobot.Game.Replays.ToBytes(replay).Length / 1024 + " KB), shapes " + shapes + ", cells " + cells;
}
if (cmd == "check") {
    var bytes = System.IO.File.ReadAllBytes(arg);
    var r = Protobot.Game.Replays.FromBytes(bytes);
    var json = UnityEngine.JsonUtility.ToJson(r);
    var proxies = 0; foreach (var o in r.objects) if (o.robot) proxies += o.proxies.Length;
    var ids = 0; foreach (var key in new[] { "VX", "CCHL", "MOTR", "SCRW", "partId\":\"" }) if (json.Contains(key)) ids++;
    return "coarse " + r.coarse + " cloaked " + r.cloaked + " parts " + r.build.parts.Length + " custom " + r.customParts.Length + " robot proxies " + proxies + " code " + (r.build.code == null || r.build.code == "" ? "none" : "yes") + " id-like strings " + ids;
}
if (cmd == "shot") { UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/" + arg + ".png")); return "ok"; }
if (cmd == "close") { if (v != null) v.Close(); return "closed"; }
if (cmd == "state") {
    if (v == null) return "no viewer";
    var ready = (bool)typeof(Protobot.Game.ReplayViewer).GetField("ready", flags).GetValue(v);
    var cam = UnityEngine.Camera.main;
    var data = cam != null ? cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() : null;
    var cloaks = 0; var mats = 0;
    foreach (var mr in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshRenderer>(UnityEngine.FindObjectsSortMode.None))
        if (mr.transform.parent != null && mr.transform.parent.name == "Robot body") { mats++; if (mr.sharedMaterial != null && mr.sharedMaterial.shader.name == "Protobot/Cloak") cloaks++; }
    var save = UnityEngine.GameObject.Find("Replay Viewer/Replay Canvas/Replay Bar/Buttons/Save") != null;
    return "ready " + ready + " robot renderers " + mats + " cloaked " + cloaks + " colorOption " + (data != null ? data.requiresColorOption.ToString() : "?") + " save button " + save;
}
return "?";
