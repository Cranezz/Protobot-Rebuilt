// (Play) Temp/sawflex.txt: "begin" (saw on the test flex wheel), "click LABEL" (a tool options button), "keys" (option texts).
var c = System.IO.File.ReadAllText("Temp/sawflex.txt").Trim().Split(new[] { ' ' }, 2);
var saw = UnityEngine.Object.FindAnyObjectByType<Protobot.Tools.PartSaw>(FindObjectsInactive.Include);
if (c[0] == "begin") {
    GameObject wheel = null;
    foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) if (s.name.StartsWith("flextest") && s.gameObject.activeInHierarchy) wheel = s.gameObject;
    Protobot.Interface.ToolRail.Select("Saw");
    typeof(Protobot.Tools.PartSaw).GetMethod("BeginCut", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(saw, new object[] { wheel });
    Protobot.Interface.ToolOptions.Rebuild();
    return "begun";
}
if (c[0] == "click") {
    foreach (var b in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)) {
        var t = b.GetComponentInChildren<TMPro.TMP_Text>();
        if (t != null && t.text == c[1]) { b.onClick.Invoke(); Protobot.Interface.ToolOptions.Rebuild(); return "clicked " + c[1]; }
    }
    return "no button " + c[1];
}
var bar = GameObject.Find("Tool Options");
return bar == null ? "no bar" : string.Join(" | ", bar.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text).Where(t => t.Length > 0));
