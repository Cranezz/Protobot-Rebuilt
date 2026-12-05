// Edit: gather patch notes and keep the build number for the next player build.
UnityEditor.EditorApplication.ExecuteMenuItem("Tools/Protobot/Gather Patch Notes");
UnityEditor.EditorPrefs.SetBool("V2.Build.KeepNumber", true);
return "ok keep " + UnityEditor.EditorPrefs.GetBool("V2.Build.KeepNumber");
