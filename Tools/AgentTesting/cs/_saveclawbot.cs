var path = System.IO.Path.GetFullPath("Sample Builds/V5 Clawbot.pbb");
var data = Protobot.Builds.SceneBuild.ToBuildData();
Protobot.Builds.BuildFile.Write(path, data);
var b = UnityEngine.Object.FindFirstObjectByType<Protobot.Builds.BuildsManager>(FindObjectsInactive.Include);
return "saved " + data.parts.Length + " parts to " + path + " (" + new System.IO.FileInfo(path).Length / 1024 + " KB); weight chip " + Protobot.Interface.TopBar.Weight;
