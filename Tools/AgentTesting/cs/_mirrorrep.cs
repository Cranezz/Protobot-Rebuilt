// (Play) LDPilot's report: mirror a big group, save, reopen. Temp/mirrorrep.txt: "mirror" (the biggest part's group across
// the build's +X side) / "save PATH" / "open PATH" (as the home menu's recent list) / "count".
var line = System.IO.File.ReadAllText("Temp/mirrorrep.txt").Trim();
var cmd = line.Split(' ')[0];
var arg = line.Length > cmd.Length ? line.Substring(cmd.Length + 1) : "";
var bm = UnityEngine.Object.FindAnyObjectByType<Protobot.Builds.BuildsManager>();
System.Func<int> Count = () => System.Linq.Enumerable.Count(Protobot.PartsManager.FindLoadedObjects(), p => p != null && p.activeInHierarchy && p.layer != UnityEngine.LayerMask.NameToLayer("Deleted"));
if (cmd == "count") return "parts " + Count() + " path " + bm.buildPath;
if (cmd == "mirror") {
    UnityEngine.GameObject big = null; float size = -1;
    foreach (var p in Protobot.PartsManager.FindLoadedObjects()) {
        if (p == null || !p.activeInHierarchy) continue;
        var r = p.GetComponent<UnityEngine.Renderer>(); if (r == null) continue;
        var s = r.bounds.size.sqrMagnitude; if (s > size) { size = s; big = p; }
    }
    var group = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Distinct(System.Linq.Enumerable.Where(Protobot.ConnectedObjExtensions.GetConnectedObjects(big, true, true), o => o != null && o.GetComponent<Protobot.SavedObject>() != null)));
    var targets = Protobot.Tools.MirrorTool.WithShafts(group);
    var box = new UnityEngine.Bounds(big.transform.position, UnityEngine.Vector3.zero);
    foreach (var t in targets) { var r = t.GetComponent<UnityEngine.Renderer>(); if (r != null) box.Encapsulate(r.bounds); }
    var before = Count();
    var sw = System.Diagnostics.Stopwatch.StartNew();
    Protobot.Tools.MirrorTool.Mirror(targets, UnityEngine.Vector3.right, new UnityEngine.Vector3(box.max.x + 0.5f, 0, 0));
    return "group " + group.Count + " targets " + targets.Count + " parts " + before + " -> " + Count() + " in " + sw.ElapsedMilliseconds + " ms";
}
if (cmd == "save") { bm.buildPath = arg; var sw = System.Diagnostics.Stopwatch.StartNew(); bm.SaveQuietly(); return "saved " + arg + " in " + sw.ElapsedMilliseconds + " ms, " + new System.IO.FileInfo(arg).Length / 1024 + " KB"; }
if (cmd == "open") { var sw = System.Diagnostics.Stopwatch.StartNew(); bm.AttemptLoad(Protobot.Builds.BuildsManager.ParsePath(arg), arg); return "opened in " + sw.ElapsedMilliseconds + " ms, parts " + Count(); }
return "?";
