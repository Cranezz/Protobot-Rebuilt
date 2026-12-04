// Play: a Game view picture (UI included) named by Temp/shot.txt into Assets/Screenshots.
var name = System.IO.File.Exists("Temp/shot.txt") ? System.IO.File.ReadAllText("Temp/shot.txt").Trim() : "shot";
var pt = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor");
pt.GetMethod("Screenshot").Invoke(null, new object[] { name });
return "shot " + name;
