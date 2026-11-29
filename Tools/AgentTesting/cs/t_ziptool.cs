var cmd = System.IO.File.ReadAllText("Temp/zipsim.txt").Trim().Split(' ');
if (cmd[0] == "begin") { Protobot.Motion.ZipTieTool.Begin(); return "tool on"; }
if (cmd[0] == "stop") { Protobot.Motion.ZipTieTool.Stop(); return "tool off"; }
if (cmd[0] == "point") {
    var w = new Vector3(float.Parse(cmd[1]), float.Parse(cmd[2]), float.Parse(cmd[3]));
    var s = Camera.main.WorldToScreenPoint(w);
    UnityEngine.InputSystem.LowLevel.InputState.Change(UnityEngine.InputSystem.Mouse.current.position, new Vector2(s.x, s.y));
    return "mouse at " + s.ToString("F0");
}
if (cmd[0] == "shot") { UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/" + cmd[1] + ".png")); return "shot"; }
return "?";
