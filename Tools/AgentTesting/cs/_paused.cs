var was = UnityEditor.EditorApplication.isPaused;
if (System.IO.File.Exists("Temp/unpause.txt")) UnityEditor.EditorApplication.isPaused = false;
return "paused was " + was + " now " + UnityEditor.EditorApplication.isPaused + " frame " + Time.frameCount;
