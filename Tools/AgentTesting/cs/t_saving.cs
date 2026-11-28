// (Play, Temp/tl.pbb open: t_timeline.cs "reload") Saving after changes. Temp/saving.txt: "mode N" (autosave 0 off, 1 minute,
// 2 every change), "times" (when Temp/tl.pbb and the recovery copy were last written, and the save's cost), "step N".
var cmd = System.IO.File.ReadAllText("Temp/saving.txt").Trim().Split(' ');
if (cmd[0] == "mode") { Protobot.Builds.AutoSave.Current = (Protobot.Builds.AutoSave.Mode)int.Parse(cmd[1]); return "autosave " + Protobot.Builds.AutoSave.Current; }
if (cmd[0] == "step") {
    var pt = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor");
    pt.GetMethod("Frames").Invoke(null, new object[] { int.Parse(cmd[1]) });
    return "stepped";
}
var file = new System.IO.FileInfo(System.IO.Path.GetFullPath("Temp/tl.pbb"));
var recovery = new System.IO.FileInfo(System.IO.Path.Combine(Application.persistentDataPath, "Recovery", "recovery.pbb"));
var watch = System.Diagnostics.Stopwatch.StartNew();
var data = Protobot.Builds.SceneBuild.ToBuildData();
var build = watch.ElapsedMilliseconds;
Protobot.Builds.BuildFile.Write(System.IO.Path.GetFullPath("Temp/cost.pbb"), data);
var write = watch.ElapsedMilliseconds - build;
var now = System.DateTime.Now;
return "file written " + (now - file.LastWriteTime).TotalSeconds.ToString("0.0") + " s ago, recovery " + (recovery.Exists ? (now - recovery.LastWriteTime).TotalSeconds.ToString("0.0") + " s ago" : "none")
    + " | a save: build data " + build + " ms, writing " + write + " ms | unsaved " + UnityEngine.Object.FindFirstObjectByType<Protobot.Builds.BuildsManager>(FindObjectsInactive.Include).HasUnsavedChanges();
