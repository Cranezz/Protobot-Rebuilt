try { System.Type.GetType("Protobot.EditorTools.BuildNumberStep, Assembly-CSharp-Editor").GetMethod("Next").Invoke(null, null); }
catch (System.Exception e) { return "ERR " + (e.InnerException ?? e).GetType().Name + ": " + (e.InnerException ?? e).Message + " | " + (e.InnerException ?? e).StackTrace; }
return System.IO.File.ReadAllText("Assets/ProtobotRebuilt/Resources/Version/build.txt") + " / " + UnityEditor.PlayerSettings.bundleVersion;
