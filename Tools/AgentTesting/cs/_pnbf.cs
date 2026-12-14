// Temp/pnbf.txt: "show N" (View > Field choice) / "state"
var c = System.IO.File.ReadAllText("Temp/pnbf.txt").Trim().Split(' ');
if (c[0] == "show") Protobot.Game.BuildField.Choice = int.Parse(c[1]);
var f = UnityEngine.Object.FindFirstObjectByType<Protobot.Game.GameField>();
var pins = UnityEngine.Object.FindObjectsByType<Protobot.Game.Pin>(FindObjectsSortMode.None).Length;
var cups = UnityEngine.Object.FindObjectsByType<Protobot.Game.Cup>(FindObjectsSortMode.None).Length;
return "choice " + Protobot.Game.BuildField.Choice + " names " + string.Join(",", Protobot.Game.BuildField.Names()) + " shown " + Protobot.Game.BuildField.Shown + " field " + (f != null ? f.definition.Name + " goals " + f.goals.Count : "none") + " sim pins " + pins + " cups " + cups + " sandbox " + Protobot.Motion.Sandbox.Running;
