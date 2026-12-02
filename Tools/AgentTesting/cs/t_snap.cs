// (Play) a picture of the game view to Temp/NAME.png: Temp/snap.txt = NAME
var name = System.IO.File.ReadAllText("Temp/snap.txt").Trim();
foreach (var i in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Intro>(FindObjectsSortMode.None)) UnityEngine.Object.Destroy(i.gameObject);
UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/" + name + ".png"));
return "shot " + name;
