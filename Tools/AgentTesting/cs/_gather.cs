var ok = UnityEditor.EditorApplication.ExecuteMenuItem("Tools/Protobot/Gather Patch Notes");
UnityEditor.EditorPrefs.SetBool("V2.Build.KeepNumber", true);
UnityEditor.PlayerSettings.bundleVersion = Protobot.Builds.BuildInfo.BundleVersion(135);
UnityEditor.PlayerSettings.runInBackground = false;
UnityEditor.AssetDatabase.SaveAssets();
return "gather " + ok + " | bundle " + UnityEditor.PlayerSettings.bundleVersion + " | runInBackground " + UnityEditor.PlayerSettings.runInBackground + " | keep " + UnityEditor.EditorPrefs.GetBool("V2.Build.KeepNumber");
