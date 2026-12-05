var s = "";
foreach (var d in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Dialog>(UnityEngine.FindObjectsSortMode.None)) {
    s += "[" + d.name + "]\n";
    foreach (var t in d.GetComponentsInChildren<TMPro.TMP_Text>()) s += t.text + "\n";
}
return s == "" ? "no dialogs" : s;
