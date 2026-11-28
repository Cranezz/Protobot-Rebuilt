// (Play) The timeline (Builds/Timeline). Temp/timeline.txt: "state" (counts by kind, version), "move" (moves the first
// C-channel 1" up as one undo step), "delete" (deletes the last screw as one undo step), "undo", "redo", "save" (the
// build to Temp/tl.pbb and its sizes with and without the timeline), "reload" (opens Temp/tl.pbb again), "last N".
var cmd = System.IO.File.ReadAllText("Temp/timeline.txt").Trim().Split(' ');
var T = Protobot.Builds.Timeline.Entries;
System.Func<string> State = () => {
    var active = T.Where(e => e.step < 0 || e.step <= Protobot.StateSystems.StateSystem.curIndex).ToList();
    return "entries " + T.Count + " in force " + active.Count + ": " + string.Join(", ", active.GroupBy(e => e.kind).Select(g => g.Key + " " + g.Count()))
        + " | parts with uid " + UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Count(s => s.uid > 0)
        + " distinct " + UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Select(s => s.uid).Distinct().Count()
        + " | version " + Protobot.Builds.Timeline.Version;
};
var parts = Protobot.PartsManager.FindLoadedObjects().Where(o => o.layer != 12).ToList();
var ss = Protobot.StateSystems.StateSystem.instance;
if (cmd[0] == "move") {
    var p = parts.First(o => o.GetComponent<Protobot.SavedObject>().id.StartsWith("CCHL"));
    Protobot.StateSystems.StateSystem.AddElement(new Protobot.StateSystems.ObjectElement(p));
    p.transform.position += Vector3.up;
    Protobot.StateSystems.StateSystem.AddState(new Protobot.StateSystems.ObjectElement(p));
    return "moved uid " + p.GetComponent<Protobot.SavedObject>().uid;
}
if (cmd[0] == "delete") {
    var p = parts.Last(o => o.GetComponent<Protobot.SavedObject>().id.StartsWith("SCRW"));
    Protobot.StateSystems.ObjectElement.SetExistence(p, true, false);
    return "deleted uid " + p.GetComponent<Protobot.SavedObject>().uid;
}
if (cmd[0] == "mirror") {   // mirrors the first C-channel to the side (a whole copy)
    var p = parts.First(o => o.GetComponent<Protobot.SavedObject>().id.StartsWith("CCHL"));
    Protobot.Tools.MirrorTool.Mirror(new System.Collections.Generic.List<GameObject> { p }, Vector3.right, p.transform.position + Vector3.right * 12f);
    return "mirrored uid " + p.GetComponent<Protobot.SavedObject>().uid;
}
if (cmd[0] == "undo") { ss.Undo(); return State(); }
if (cmd[0] == "redo") { ss.Redo(); return State(); }
if (cmd[0] == "save") {
    var data = Protobot.Builds.SceneBuild.ToBuildData();
    data.name = "tl"; data.fileName = "tl";
    var path = System.IO.Path.GetFullPath("Temp/tl.pbb");
    Protobot.Builds.BuildFile.Write(path, data);
    var with = new System.IO.FileInfo(path).Length;
    var tl = data.timeline;
    data.timeline = null;
    Protobot.Builds.BuildFile.Write(path + ".no", data);
    var without = new System.IO.FileInfo(path + ".no").Length;
    data.timeline = tl;
    Protobot.Builds.BuildFile.Write(path, data);
    return "file " + with + " bytes, without the timeline " + without + " (timeline text " + (tl ?? "").Length + " chars, " + (tl ?? "").Split('\n').Length + " lines)";
}
if (cmd[0] == "reload") {
    var builds = UnityEngine.Object.FindFirstObjectByType<Protobot.Builds.BuildsManager>(FindObjectsInactive.Include);
    var path = System.IO.Path.GetFullPath("Temp/tl.pbb");
    Protobot.PartsManager.DestroyLoadedObjects();
    builds.LoadRecovered(Protobot.Builds.BuildFile.Read(path), path);
    return "reloaded";
}
if (cmd[0] == "last") {
    var n = int.Parse(cmd[1]);
    return string.Join("\n", T.Skip(Mathf.Max(0, T.Count - n)).Select(e => e.kind + " uid " + e.uid + " " + e.partId + " t " + e.time + " step " + e.step + " pos " + e.position.ToString("F2")));
}
return State();
