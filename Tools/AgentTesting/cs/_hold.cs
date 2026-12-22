// (Play, simulating) Holds keys down for the robot (Temp/hold.txt: Key names with spaces, empty = let go): Controls.TestHeld.
var names = System.IO.File.ReadAllText("Temp/hold.txt").Split(new[] { ' ', '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
Protobot.Motion.Controls.TestHeld.Clear();
foreach (var n in names) Protobot.Motion.Controls.TestHeld.Add((UnityEngine.InputSystem.Key)System.Enum.Parse(typeof(UnityEngine.InputSystem.Key), n, true));
return "holding " + string.Join(" ", names);
