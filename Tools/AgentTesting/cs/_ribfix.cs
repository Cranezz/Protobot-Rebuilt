// Edit: run in background off for a release build, and Playtest's remembered value off too (else leaving Play puts it back on).
UnityEditor.EditorPrefs.SetBool("Protobot.Playtest.RunInBackground", false);
UnityEditor.EditorPrefs.DeleteKey("Protobot.Playtest.RestoreRunInBackground");
UnityEditor.PlayerSettings.runInBackground = false;
UnityEditor.EditorPrefs.SetBool("V2.Build.KeepNumber", true);
UnityEditor.AssetDatabase.SaveAssets();
return "rib " + UnityEditor.PlayerSettings.runInBackground + " keep " + UnityEditor.EditorPrefs.GetBool("V2.Build.KeepNumber");
