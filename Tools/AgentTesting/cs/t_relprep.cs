var o = "runInBackground was " + UnityEditor.PlayerSettings.runInBackground + ", bundle " + UnityEditor.PlayerSettings.bundleVersion + ", target " + UnityEditor.EditorUserBuildSettings.activeBuildTarget + ", keep " + UnityEditor.EditorPrefs.GetBool("V2.Build.KeepNumber", false);
UnityEditor.PlayerSettings.runInBackground = false;
return o + " -> runInBackground " + UnityEditor.PlayerSettings.runInBackground;
