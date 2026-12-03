var s = "";
foreach (var d in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Dialog>(FindObjectsSortMode.None)) {
    var t = d.GetComponentsInChildren<TMPro.TMP_Text>().Select(x => x.text).FirstOrDefault();
    s += "dialog '" + t + "'\n";
    if (System.IO.File.Exists("Temp/closedialogs.txt")) d.Close();
}
return s + "paused " + Protobot.InputEvents.TextInput.ShortcutsPaused;
