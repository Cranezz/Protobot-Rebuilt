// (Play) presses the first card's Report in the open CAD import window, then lists the dialogs' texts and switches.
var reports = new System.Collections.Generic.List<UnityEngine.UI.Button>();
foreach (var b in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(UnityEngine.FindObjectsSortMode.None))
    if (b.name == "Report" && b.GetComponentInChildren<TMPro.TMP_Text>() != null && b.GetComponentInChildren<TMPro.TMP_Text>().text == "Report") reports.Add(b);
if (reports.Count == 0) return "no card Report";
reports[0].onClick.Invoke();
var s = "";
foreach (var d in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Dialog>(UnityEngine.FindObjectsSortMode.None)) {
    if (d.name.Contains("Import robot")) continue;
    s += "[" + d.name + "]\n";
    foreach (var t in d.GetComponentsInChildren<TMPro.TMP_Text>()) s += t.text + "\n";
}
return s;
