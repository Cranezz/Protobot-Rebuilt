// Temp/clickbtn.txt: "DIALOG NAME PART|BUTTON LABEL" clicks that button (its onClick) in the first matching dialog.
var spec = System.IO.File.ReadAllText("Temp/clickbtn.txt").Trim().Split('|');
foreach (var d in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Dialog>(UnityEngine.FindObjectsSortMode.None)) {
    if (!d.name.Contains(spec[0])) continue;
    foreach (var b in d.GetComponentsInChildren<UnityEngine.UI.Button>()) {
        var t = b.GetComponentInChildren<TMPro.TMP_Text>();
        if (t != null && t.text.Trim() == spec[1]) { b.onClick.Invoke(); return "clicked " + spec[1] + " in " + d.name; }
    }
    return "no button " + spec[1] + " in " + d.name;
}
return "no dialog " + spec[0];
