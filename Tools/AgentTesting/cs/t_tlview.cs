// (Play) The Timeline tab and versions. Temp/tlview.txt: "tab", "save NAME" (a version), "compare" (the newest version vs now),
// "back" (go back to the oldest version), "versions" (list), "rows" (the tab's row names).
var cmd = System.IO.File.ReadAllText("Temp/tlview.txt").Trim();
if (cmd == "tab") Protobot.Interface.PartsBrowser.ShowTimeline();
if (cmd.StartsWith("save ")) Protobot.Builds.Versions.Save(cmd.Substring(5));
if (cmd == "compare") { var c = Protobot.Builds.Versions.Compare(Protobot.Builds.Versions.All.Last()); return "added " + c.Item1 + " removed " + c.Item2 + " moved " + c.Item3 + " changed " + c.Item4; }
if (cmd == "back") Protobot.Builds.Versions.GoBack(Protobot.Builds.Versions.All.First());
var s = "versions: " + string.Join(" | ", Protobot.Builds.Versions.All.Select(v => v.name + " (" + v.parts + " parts)")) + "\nparts now " + Protobot.PartsManager.FindLoadedObjects().Count(o => o.layer != 12);
if (cmd == "rows") {
    var view = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.TimelineView>();
    if (view != null) s += "\nrows: " + string.Join(", ", view.transform.GetComponentsInChildren<RectTransform>().Where(r => r.parent != null && r.parent.name == "Content").Take(12).Select(r => r.name));
}
return s;
