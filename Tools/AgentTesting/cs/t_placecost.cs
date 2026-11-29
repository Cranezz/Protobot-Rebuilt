// (Play, a build open) what each piece of work that follows a change costs on this build, in ms (median of 3).
var sb = new System.Text.StringBuilder();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
System.Func<System.Action, double> T = a => {
    var times = new System.Collections.Generic.List<double>();
    for (var i = 0; i < 3; i++) { var w = System.Diagnostics.Stopwatch.StartNew(); a(); times.Add(w.Elapsed.TotalMilliseconds); }
    times.Sort(); return times[1];
};
sb.Append("parts " + Protobot.PartsManager.FindLoadedObjects().Count + "\n");
var tl = typeof(Protobot.Builds.Timeline);
var record = tl.GetMethod("Record", flags);
sb.Append("Timeline.Record " + T(() => record.Invoke(null, new object[] { Protobot.StateSystems.StateSystem.curIndex })).ToString("0.0") + "\n");
sb.Append("SceneBuild.ToBuildData " + T(() => Protobot.Builds.SceneBuild.ToBuildData()).ToString("0.0") + "\n");
var cg = typeof(Protobot.Builds.CrashGuard).GetMethod("SaveRecovery", flags);
if (cg != null) sb.Append("CrashGuard.SaveRecovery " + T(() => cg.Invoke(null, new object[] { false })).ToString("0.0") + "\n");
sb.Append("FindLoadedObjects " + T(() => Protobot.PartsManager.FindLoadedObjects()).ToString("0.0") + "\n");
sb.Append("GearTrain.Rotors " + T(() => Protobot.Motion.GearTrain.Rotors()).ToString("0.0") + "\n");
var insp = typeof(Protobot.Builds.Inspection).GetMethod("Override", flags);
var rp = typeof(Protobot.Builds.Inspection).GetMethod("RobotParts", flags);
sb.Append("Inspection " + T(() => insp.Invoke(null, new object[] { rp.Invoke(null, null) })).ToString("0.0") + "\n");
sb.Append("Balance.Measure " + T(() => Protobot.Motion.Balance.Measure()).ToString("0.0") + "\n");
sb.Append("Timeline.Serialize " + T(() => Protobot.Builds.Timeline.Serialize()).ToString("0.0") + "\n");
sb.Append("SheetUsage.Plan " + T(() => Protobot.Polycarb.SheetUsage.Plan()).ToString("0.0") + "\n");
return sb.ToString();
