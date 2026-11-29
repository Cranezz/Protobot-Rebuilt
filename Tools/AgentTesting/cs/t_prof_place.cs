// (Play, a build open) profiles a placement. Temp/profplace.txt "start": switches the profiler on and places a copy of a
// part 3" up (as placing does: GeneratePart + an undo step), "read": the frames since, slowest first, with the samples
// over 2 ms under each (merged by name). Then "stop".
var cmd = System.IO.File.ReadAllText("Temp/profplace.txt").Trim();
if (cmd == "start") {
    UnityEditorInternal.ProfilerDriver.ClearAllFrames();
    UnityEditorInternal.ProfilerDriver.enabled = true;
    UnityEngine.Profiling.Profiler.enabled = true;
    UnityEngine.PlayerPrefs.SetInt("t_prof_first", UnityEditorInternal.ProfilerDriver.lastFrameIndex + 1);
    var part = Protobot.PartsManager.FindLoadedObjects().FirstOrDefault(p => p != null && p.GetComponent<Protobot.SavedObject>() != null && p.GetComponent<Protobot.SavedObject>().id.StartsWith("SCRW"))
               ?? Protobot.PartsManager.FindLoadedObjects().First();
    var data = Protobot.Builds.SceneBuild.PartData(part);
    data.uid = 0; data.yPos += 3;
    var copy = Protobot.Builds.SceneBuild.GeneratePart(data, new Protobot.Builds.BuildData { version = Application.version });
    Protobot.StateSystems.StateSystem.AddState(new Protobot.StateSystems.State(new System.Collections.Generic.List<Protobot.StateSystems.IElement> { new Protobot.StateSystems.ObjectElement(copy) }));
    return "placed a copy of " + data.partId + " at frame " + Time.frameCount;
}
if (cmd == "stop") { UnityEditorInternal.ProfilerDriver.enabled = false; UnityEngine.Profiling.Profiler.enabled = false; return "stopped"; }
var sb = new System.Text.StringBuilder();
var first = Math.Max(UnityEditorInternal.ProfilerDriver.firstFrameIndex, UnityEngine.PlayerPrefs.GetInt("t_prof_first", 0));
var last = UnityEditorInternal.ProfilerDriver.lastFrameIndex;
var frames = new System.Collections.Generic.List<UnityEngine.Vector2>();
for (var f = first; f <= last; f++) {
    using (var view = UnityEditorInternal.ProfilerDriver.GetHierarchyFrameDataView(f, 0, UnityEditor.Profiling.HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, UnityEditor.Profiling.HierarchyFrameDataView.columnTotalTime, false)) {
        if (view == null || !view.valid) continue;
        frames.Add(new UnityEngine.Vector2(f, view.frameTimeMs));
    }
}
sb.Append("frames " + frames.Count + " (" + first + ".." + last + ")\n");
foreach (var fr in frames.OrderByDescending(x => x.y).Take(4)) {
    var f = (int)fr.x; var ms = fr.y;
    sb.Append("== frame " + f + " " + ms.ToString("0.0") + " ms\n");
    using (var view = UnityEditorInternal.ProfilerDriver.GetHierarchyFrameDataView(f, 0, UnityEditor.Profiling.HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, UnityEditor.Profiling.HierarchyFrameDataView.columnTotalTime, false)) {
        System.Action<int, int> walk = null;
        walk = (id, depth) => {
            var kids = new System.Collections.Generic.List<int>();
            view.GetItemChildren(id, kids);
            foreach (var k in kids.OrderByDescending(k => view.GetItemColumnDataAsFloat(k, UnityEditor.Profiling.HierarchyFrameDataView.columnTotalTime))) {
                var t = view.GetItemColumnDataAsFloat(k, UnityEditor.Profiling.HierarchyFrameDataView.columnTotalTime);
                if (t < 2f) continue;
                sb.Append(new string(' ', depth * 2) + view.GetItemName(k) + " " + t.ToString("0.0") + "\n");
                if (depth < 9) walk(k, depth + 1);
            }
        };
        walk(view.GetRootItemID(), 1);
    }
}
return sb.ToString();
