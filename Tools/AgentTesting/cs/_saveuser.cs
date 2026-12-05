var path = "C:/Dev/ProtobotRebuiltV2/Bug Reports/tests/user motion test.pbb";
var data = Protobot.Builds.SceneBuild.ToBuildData();
Protobot.Builds.BuildFile.Write(path, data);
return "saved " + data.parts.Length + " parts";
