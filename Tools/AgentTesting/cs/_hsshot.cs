// Play: a picture of the game field. Temp/hsshot.txt: "FX FY H PITCH YAW DIST NAME" (field-frame focus, yaw in the field's frame) -> Temp/NAME.png
var a = System.IO.File.ReadAllText("Temp/hsshot.txt").Trim().Split(' ');
System.Func<int, float> F = i => float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture);
var g = Protobot.Game.SkillsGame.Current;
var focus = g.field.ToWorld(new UnityEngine.Vector2(F(0), F(1)), F(2));
var yaw = g.field.transform.eulerAngles.y + F(4);
Protobot.PivotCamera.Main.SetTransform(focus, new UnityEngine.Vector3(F(3), yaw, 0f), -F(5));
UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/" + a[6] + ".png"));
return "ok";
