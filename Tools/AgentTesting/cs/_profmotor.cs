// (Play, a build open) Temp/profmotor.txt "start NAME": opens the Devices panel on that motor, runs it by hand and profiles; "read"; "stop"; "nopanel".
var cmd = System.IO.File.ReadAllText("Temp/profmotor.txt").Trim();
if (cmd.StartsWith("start")) {
    var name = cmd.Length > 6 ? cmd.Substring(6) : "";
    Protobot.Motion.MotorDrive motor = null;
    foreach (var m in Protobot.Motion.MotorDrive.Live()) if (name == "" || Protobot.Motion.Controls.GivenName(m.gameObject) == name) { motor = m; break; }
    if (motor == null) return "no motor " + name;
    Protobot.Devices.DevicesPanel.Focus(motor.gameObject);
    UnityEditorInternal.ProfilerDriver.ClearAllFrames();
    UnityEditorInternal.ProfilerDriver.enabled = true;
    UnityEngine.Profiling.Profiler.enabled = true;
    UnityEngine.PlayerPrefs.SetInt("t_prof_first", UnityEditorInternal.ProfilerDriver.lastFrameIndex + 30);
    motor.Manual = 1f;
    return "running " + Protobot.Motion.Controls.GivenName(motor.gameObject) + " at frame " + Time.frameCount;
}
if (cmd == "nopanel") { Protobot.Devices.DevicesPanel.Close(); return "closed"; }
if (cmd == "stop") { foreach (var m in Protobot.Motion.MotorDrive.Live()) m.Manual = 0f; UnityEditorInternal.ProfilerDriver.enabled = false; UnityEngine.Profiling.Profiler.enabled = false; return "stopped"; }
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
foreach (var fr in frames.OrderByDescending(x => x.y).Take(1)) {
    var f = (int)fr.x; var ms = fr.y;
    sb.Append("== frame " + f + " " + ms.ToString("0.0") + " ms\n");
    using (var view = UnityEditorInternal.ProfilerDriver.GetHierarchyFrameDataView(f, 0, UnityEditor.Profiling.HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, UnityEditor.Profiling.HierarchyFrameDataView.columnTotalTime, false)) {
        System.Action<int, int> walk = null;
        walk = (id, depth) => {
            var kids = new System.Collections.Generic.List<int>();
            view.GetItemChildren(id, kids);
            foreach (var k in kids.OrderByDescending(k => view.GetItemColumnDataAsFloat(k, UnityEditor.Profiling.HierarchyFrameDataView.columnTotalTime))) {
                var t = view.GetItemColumnDataAsFloat(k, UnityEditor.Profiling.HierarchyFrameDataView.columnTotalTime);
                if (t < 0.4f) continue;
                sb.Append(new string(' ', depth * 2) + view.GetItemName(k) + " " + t.ToString("0.0") + "\n");
                if (depth < 14) walk(k, depth + 1);
            }
        };
        walk(view.GetRootItemID(), 1);
    }
}
return sb.ToString();
