// (Play) Build 183: the Bend panel's Line angle on a plate. Temp/bendline.txt: "start" (a 5x10 plate at 320,6,220, the Bend
// tool opened on it) / "line DEG" (SetLine) / "ok" / "state"
var cmd = System.IO.File.ReadAllText("Temp/bendline.txt").Trim().Split(' ');
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
var tool = UnityEngine.Object.FindFirstObjectByType<Protobot.Tools.BendTool>(UnityEngine.FindObjectsInactive.Include);
GameObject plate = null;
foreach (var o in Protobot.PartsManager.FindLoadedObjects()) if (o != null && o.name == "LinePanelPlate") plate = o;
if (cmd[0] == "start") {
    if (plate == null) { plate = Protobot.PartsManager.GeneratePart("PLTE-5-10", new Vector3(320, 6, 220), Quaternion.identity); plate.name = "LinePanelPlate"; }
    Protobot.Interface.ToolRail.Select("Bend");
    tool = UnityEngine.Object.FindFirstObjectByType<Protobot.Tools.BendTool>(UnityEngine.FindObjectsInactive.Include);
    if (tool == null) return "no bend tool";
    typeof(Protobot.Tools.BendTool).GetMethod("Begin", bf).Invoke(tool, new object[] { plate, null });
    var c = Camera.main.transform; c.position = new Vector3(320, 26, 205); c.LookAt(new Vector3(320, 6, 220));
    return "started on " + plate.name;
}
if (cmd[0] == "line") typeof(Protobot.Tools.BendTool).GetMethod("SetLine", bf).Invoke(tool, new object[] { float.Parse(cmd[1], System.Globalization.CultureInfo.InvariantCulture) });
if (cmd[0] == "ok") typeof(Protobot.Tools.BendTool).GetMethod("Ok", bf).Invoke(tool, null);
var panel = Protobot.Interface.Interface.Root.Find("Bend Panel");
var labels = new System.Collections.Generic.List<string>();
if (panel != null) foreach (var t in panel.GetComponentsInChildren<TMPro.TMP_Text>()) if (t.text.Contains("Line") || t.text.Contains("°") || t.text == "Across" || t.text == "Lengthwise") labels.Add(t.text);
return "tool " + (tool != null && tool.isActiveAndEnabled) + " current " + Protobot.Interface.ToolRail.Current + " state '" + plate.GetComponent<Protobot.SavedObject>().state + "' panel " + (panel != null && panel.gameObject.activeInHierarchy) + " [" + string.Join(" | ", labels) + "]";
