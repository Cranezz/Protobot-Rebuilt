// Play only: runs the app's own Set up Fusion (writes ProtobotExport into Fusion's scripts folder, starts the watcher).
if (!UnityEngine.Application.isPlaying) return "not playing";
var t = System.Type.GetType("Protobot.CadImport.CadSources, Assembly-CSharp");
if (t == null) foreach (var a in System.AppDomain.CurrentDomain.GetAssemblies()) { t = a.GetType("Protobot.CadImport.CadSources"); if (t != null) break; }
if (t == null) return "no CadSources";
var args = new object[] { null };
var ok = (bool)t.GetMethod("SetUpFusion").Invoke(null, args);
return "set up " + ok + " " + args[0] + " | folder " + t.GetProperty("FusionScriptsFolder").GetValue(null) + " | exports " + t.GetProperty("ExportFolder").GetValue(null) + " | setUp " + t.GetProperty("FusionSetUp").GetValue(null);
