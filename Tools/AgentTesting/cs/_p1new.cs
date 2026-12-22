// (Play) Growth phase 1: Temp/p1new.txt: "new" (File > New), "mark" (as if a change had been made and not saved), "say" (parts, path, dialogs' texts).
var c = System.IO.File.ReadAllText("Temp/p1new.txt").Trim();
var m = UnityEngine.Object.FindAnyObjectByType<Protobot.Builds.BuildsManager>();
if (c == "new") m.CreateNewBuild();
var s = "parts " + Protobot.PartsManager.FindLoadedObjects().Count + " path '" + m.buildPath + "' home " + Protobot.Interface.HomeWindow.Shown + " game " + Protobot.Game.SkillsGame.Active + " sim " + Protobot.Motion.Sandbox.Running;
foreach (var d in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Dialog>(FindObjectsSortMode.None))
    s += "\n[" + string.Join(" | ", d.GetComponentsInChildren<TMPro.TMP_Text>().Select(x => x.text)) + "]";
return s;
