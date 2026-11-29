var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
var s = (Protobot.Motion.ZipTieUi.Settings)typeof(Protobot.Motion.ZipTieTool).GetField("settings", flags).GetValue(null);
s.flap = true; s.flapLength = 2f; s.spacing = 1.5f;
Protobot.Motion.ZipTieTool.Begin();
UnityEditor.EditorApplication.isPaused = false;
UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/flap_bar.png"));
return "shot";
