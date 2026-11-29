var cmd = System.IO.File.ReadAllText("Temp/zipsim.txt").Trim();
var path = System.IO.Path.GetFullPath("Temp/zip_roundtrip.pbb");
System.Func<string> List = () => string.Join("\n", Protobot.Motion.ZipTie.All.Where(t => t != null && t.gameObject.activeInHierarchy && t.gameObject.layer != 12).Select(t => t.GetComponent<Protobot.SavedObject>().id + ": " + t.Describe().Replace("\n", " / ")));
if (cmd == "save") { Protobot.Builds.BuildFile.Write(path, Protobot.Builds.SceneBuild.ToBuildData()); return "saved " + Protobot.Motion.ZipTie.All.Count + " ties\n" + List(); }
if (cmd == "load") { Protobot.PartsManager.DestroyLoadedObjects(); Protobot.Builds.SceneBuild.GenerateBuild(Protobot.Builds.BuildFile.Read(path)); return "loaded"; }
if (cmd == "list") return List();
if (cmd == "undo") { Protobot.StateSystems.StateSystem.instance.Undo(); return "undone"; }
if (cmd == "redo") { Protobot.StateSystems.StateSystem.instance.Redo(); return "redone"; }
return "?";
