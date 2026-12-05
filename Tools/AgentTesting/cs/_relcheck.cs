// Edit/Play: the release settings: bundle version, run in background, target, keep-number flag, baked hole plans' age.
var hf = new System.IO.FileInfo("Assets/ProtobotRebuilt/Resources/Parts/HoleFixes.json").LastWriteTime;
var vf = new System.IO.FileInfo("Assets/ProtobotRebuilt/Scripts/Motion/VexHoleFixes.cs").LastWriteTime;
return "bundle " + UnityEditor.PlayerSettings.bundleVersion + " | runInBackground " + UnityEditor.PlayerSettings.runInBackground + " | target " + UnityEditor.EditorUserBuildSettings.activeBuildTarget + " | keep " + UnityEditor.EditorPrefs.GetBool("V2.Build.KeepNumber", false) + " | holefixes " + hf + " vexholefixes " + vf + " | playing " + UnityEditor.EditorApplication.isPlaying;
