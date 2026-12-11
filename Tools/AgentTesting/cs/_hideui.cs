// (Play) Temp/hideui.txt: 1 hides the interface, 0 shows it.
var h = System.IO.File.ReadAllText("Temp/hideui.txt").Trim() == "1";
Protobot.Builds.FrameRecorder.HideInterface(h);
return "hide " + h;
