// Play: steps a few frames (Play doesn't tick with Unity in the background), then a Game view picture named by
// Temp/shot.txt into Assets/Screenshots, then steps again so it's written.
var name = System.IO.File.Exists("Temp/shot.txt") ? System.IO.File.ReadAllText("Temp/shot.txt").Trim() : "shot";
var pt = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor");
pt.GetMethod("Frames").Invoke(null, new object[] { 4 });
pt.GetMethod("Screenshot").Invoke(null, new object[] { name });
pt.GetMethod("Frames").Invoke(null, new object[] { 2 });
return "shot " + name + " frame " + Time.frameCount;
