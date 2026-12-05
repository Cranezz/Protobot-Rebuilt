UnityEditor.PlayerSettings.runInBackground = false;
var n = System.IO.File.ReadAllText("Assets/ProtobotRebuilt/Resources/Version/build.txt").Trim();
UnityEditor.PlayerSettings.bundleVersion = "2.0 Beta 2 build " + n;
UnityEditor.EditorApplication.ExecuteMenuItem("Tools/Protobot/Gather Patch Notes");
UnityEditor.AssetDatabase.SaveAssets();
UnityEditor.EditorPrefs.SetBool("V2.Build.KeepNumber", true);
return "play " + UnityEditor.EditorApplication.isPlaying + ", version " + UnityEditor.PlayerSettings.bundleVersion + ", runInBackground " + UnityEditor.PlayerSettings.runInBackground + ", keep " + UnityEditor.EditorPrefs.GetBool("V2.Build.KeepNumber", false);
