// (Play, paused) Steps Temp/stepn.txt frames (10 at a time), then the robot program's state and marks.
var n = int.Parse(System.IO.File.ReadAllText("Temp/stepn.txt").Trim());
var pt = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor");
for (var i = 0; i < n; i += 10) pt.GetMethod("Frames").Invoke(null, new object[] { 10 });
var p = Protobot.RobotCode.RobotProgram.Current;
return (p == null ? "none" : p.Status + " t=" + p.Time.ToString("0.0")) + "\n" + UnityEngine.PlayerPrefs.GetString("t_code_marks");
