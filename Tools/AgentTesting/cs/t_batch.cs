// (Play, a build open) the batch gate's numbers. Temp/batch.txt:
//   "count"      parts, zip ties drawn, strings, chains; the export's shapes and triangles
//   "save"       saves the build to its own path (open copies only)
//   "quiet P"    every motor with a chain at P (0 stops), in Build
//   "ft N"       milliseconds per frame over N stepped frames, on Very Low (not saved), then the settings back
var cmd = System.IO.File.ReadAllText("Temp/batch.txt").Trim().Split(' ');
var inv = System.Globalization.CultureInfo.InvariantCulture;
if (cmd[0] == "save") {
    var m = UnityEngine.Object.FindAnyObjectByType<Protobot.Builds.BuildsManager>();
    if (m.GetFileName() == "") return "no path";
    m.SaveQuietly();
    return "saved " + m.GetFileName();
}
if (cmd[0] == "quiet") {
    var n = 0;
    foreach (var m in Protobot.Motion.MotorDrive.Live()) {
        var sys = Protobot.Motion.GearTrain.SystemOf(m, Protobot.Motion.GearTrain.Current());
        if (sys == null || sys.chains.Count == 0) continue;
        var ratio = sys.MotorRatio(m);
        m.Manual = float.Parse(cmd[1], inv) * Mathf.Sign(ratio);
        n++;
    }
    return n + " chain motors at " + cmd[1];
}
if (cmd[0] == "ft") {

    var before = Protobot.GraphicsQuality.GraphicsSettingsManager.Current.Clone();
    var low = before.Clone(); low.SetQualityFromPreset(Protobot.GraphicsQuality.GraphicsPreset.VeryLow);
    Protobot.GraphicsQuality.GraphicsSettingsManager.Apply(low, false);
    var pt = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor").GetMethod("Frames");
    pt.Invoke(null, new object[] { 10 });
    var all = new List<float>();
    for (var k = 0; k < 5; k++) {
        var w = System.Diagnostics.Stopwatch.StartNew();
        pt.Invoke(null, new object[] { int.Parse(cmd[1]) / 5 });
        all.Add((float)w.Elapsed.TotalMilliseconds / (int.Parse(cmd[1]) / 5));
    }
    Protobot.GraphicsQuality.GraphicsSettingsManager.Apply(before, false);
    UnityEditor.EditorApplication.isPaused = false;
    all.Sort();
    return "ms/frame median " + all[2].ToString("0.00") + " best " + all[0].ToString("0.00") + " worst " + all[4].ToString("0.00");
}
int ties = 0, drawn = 0;
foreach (var z in UnityEngine.Object.FindObjectsByType<Protobot.Motion.ZipTie>(FindObjectsSortMode.None)) if (!Protobot.Extensions.IsDeleted(z.gameObject)) { ties++; if (z.Shape != null && z.Shape.Valid) drawn++; }
var gather = typeof(Protobot.Builds.ModelExport).GetMethod("Gather", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var shapes = (System.Collections.IEnumerable)gather.Invoke(null, new object[] { null });
int ns = 0; long tris = 0;
foreach (var s in shapes) { ns++; var mesh = (Mesh)s.GetType().GetField("mesh").GetValue(s); for (var i = 0; i < mesh.subMeshCount; i++) tris += mesh.GetIndexCount(i) / 3; }
return "parts " + Protobot.PartsManager.FindLoadedObjects().Count() + " ties " + drawn + "/" + ties + " chains " + Protobot.Motion.ChainLoop.All.Count(c => c != null) + " strings " + Protobot.Motion.StringLine.All.Count(c => c != null) + " export shapes " + ns + " triangles " + tris;
