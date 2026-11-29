// Temp/flapsnap.txt = NAME [DIST PITCH YAW]: points the camera at the game's first pin (or as it is) and saves Temp/NAME.png
var a = System.IO.File.ReadAllText("Temp/flapsnap.txt").Trim().Split(' ');
var ci = System.Globalization.CultureInfo.InvariantCulture;
var g = Protobot.Game.SkillsGame.Current;
if (a.Length > 3 && g != null) {
    var p = g.Pins[0].body.position;
    Protobot.PivotCamera.Main.SetTransform(p, new Vector3(float.Parse(a[2], ci), float.Parse(a[3], ci), 0f), -float.Parse(a[1], ci));
}
UnityEditor.EditorApplication.isPaused = false;
UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/" + a[0] + ".png"));
return "shot";
