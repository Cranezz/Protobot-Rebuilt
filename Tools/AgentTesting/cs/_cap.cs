// (Play) Screenshot to Temp/cap_NAME.png (Temp/cap.txt = NAME); step a frame after.
var n = System.IO.File.ReadAllText("Temp/cap.txt").Trim();
UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/cap_" + n + ".png"));
return "shot " + n + " " + Screen.width + "x" + Screen.height;
