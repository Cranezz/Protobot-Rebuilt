// (Play) Temp/spokesim.txt: "cut" (every flex wheel in the build loses its ring), "info" (shapes made in the sim).
var c = System.IO.File.ReadAllText("Temp/spokesim.txt").Trim();
var wheels = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(s => s.gameObject.activeInHierarchy && Protobot.Tools.FlexWheelCut.IsFlexWheel(s.gameObject)).ToList();
if (c == "cut") return string.Join("\n", wheels.Select(w => w.id + " " + Protobot.Tools.FlexWheelCut.RemoveRing(w.gameObject)));
return "flex wheels " + wheels.Count + " | " + Protobot.Motion.Sandbox.SpokeInfo() + " | running " + Protobot.Motion.Sandbox.Running;
