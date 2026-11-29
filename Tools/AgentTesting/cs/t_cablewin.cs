Protobot.Motion.TubeTool.BeginWire(Protobot.Motion.WireKind.Smart);
UnityEditor.EditorApplication.isPaused = false;
UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/cable_window.png"));
return "shot";
