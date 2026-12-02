// (Play) shows the save indicator; Temp/snap.txt names a picture taken at the end of the frame
Protobot.Interface.SaveIndicator.Saved();
UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/" + System.IO.File.ReadAllText("Temp/snap.txt").Trim() + ".png"));
return "saved shown";
