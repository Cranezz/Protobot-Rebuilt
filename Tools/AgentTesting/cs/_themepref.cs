// The saved theme (PlayerPrefs V2.Theme) and Run In Background, for the end-of-night check.
return "theme=" + UnityEngine.PlayerPrefs.GetString("V2.Theme", "(none)") + " runInBackground=" + UnityEditor.PlayerSettings.runInBackground;
