var path = System.IO.Path.GetFullPath("Sample Builds/Standoff Winch and Ratchet.pbb");
var data = Protobot.Builds.SceneBuild.ToBuildData();
Protobot.Builds.BuildFile.Write(path, data);
return "saved " + data.parts.Length + " parts to " + path + " (" + new System.IO.FileInfo(path).Length / 1024 + " KB)";
