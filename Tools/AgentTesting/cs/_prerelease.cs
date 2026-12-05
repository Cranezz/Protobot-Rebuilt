UnityEditor.PlayerSettings.runInBackground = false;
var kept = UnityEditor.EditorPrefs.GetBool("V2.Build.KeepNumber", false);
UnityEditor.EditorPrefs.DeleteKey("V2.Build.KeepNumber");
UnityEngine.PlayerPrefs.DeleteKey("t_mac_keep");
UnityEditor.AssetDatabase.SaveAssets();
return "runInBackground " + UnityEditor.PlayerSettings.runInBackground + ", keep was " + kept + ", version " + UnityEditor.PlayerSettings.bundleVersion + ", build.txt " + System.IO.File.ReadAllText("Assets/ProtobotRebuilt/Resources/Version/build.txt").Trim();
