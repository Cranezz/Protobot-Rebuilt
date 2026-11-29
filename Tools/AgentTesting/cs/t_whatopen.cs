// What build is open: its path, part count, ropes, and whether it has unsaved changes.
var m = UnityEngine.Object.FindAnyObjectByType<Protobot.Builds.BuildsManager>();
var parts = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Count(p => p.gameObject.activeInHierarchy);
return "path " + m.buildPath + " parts " + parts + " ropes " + Protobot.Motion.StringLine.All.Count(l => l != null && l.gameObject.activeInHierarchy) + " paused " + UnityEditor.EditorApplication.isPaused + " focused " + Application.isFocused;
