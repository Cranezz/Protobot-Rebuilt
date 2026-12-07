Protobot.PartsManager.DestroyLoadedObjects();
var data = Protobot.Builds.SceneBuild.ToBuildData();
var s = "parts " + (data.parts == null ? "NULL" : data.parts.Length.ToString());
try { s += " name '" + Protobot.Builds.ModelExport.BuildName() + "'"; } catch (System.Exception e) { s += " name threw " + e; }
try { s += " maxuid " + Protobot.Builds.Timeline.MaxUid(); } catch (System.Exception e) { s += " maxuid threw " + e; }
try { Protobot.Builds.Versions.Save("probe"); s += " version ok"; } catch (System.Exception e) { s += " version threw " + e; }
return s;
