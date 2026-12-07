var n = (int)System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor").GetMethod("Frames").Invoke(null, new object[] { 20 });
return "frame " + n + " active " + Protobot.Online.BuildTogether.Active + " code " + Protobot.Online.BuildTogether.Code;
