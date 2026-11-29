var cmd = System.IO.File.ReadAllText("Temp/cablesave.txt").Trim();
var path = System.IO.Path.GetFullPath("Temp/cable_roundtrip.pbb");
System.Func<string> List = () => string.Join("\n", Protobot.Motion.Wire.Wires.Where(w => w != null && w.gameObject.layer != 12).Select(w => w.GetComponent<Protobot.SavedObject>().id + " " + w.GetComponent<Parts_List.PartName>().name + " len " + w.lengthMm + ": " + w.Describe(w.Length).Replace("\n", " / ")));
if (cmd == "save") { Protobot.Builds.BuildFile.Write(path, Protobot.Builds.SceneBuild.ToBuildData()); return "saved\n" + List(); }
if (cmd == "load") { Protobot.PartsManager.DestroyLoadedObjects(); Protobot.Builds.SceneBuild.GenerateBuild(Protobot.Builds.BuildFile.Read(path)); return "loaded"; }
return List();
