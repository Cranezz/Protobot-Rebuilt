var s = "";
foreach (var d in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Dialog>(FindObjectsSortMode.None))
    foreach (var t in d.GetComponentsInChildren<TMPro.TMP_Text>()) s += t.text + "\n";
return s;
