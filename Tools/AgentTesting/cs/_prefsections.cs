// (Play) With Settings open at Preferences: shows each of its tabs and runs the cut-off text check on each (Temp/clips.txt).
var t = typeof(Protobot.Interface.PreferencesWindow);
var f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
var sw = System.Type.GetType("Protobot.Interface.SettingsWindow, Assembly-CSharp");
sw.GetMethod("Open", new[] { sw.GetNestedType("Section") }).Invoke(null, new[] { System.Enum.Parse(sw.GetNestedType("Section"), "Preferences") });
var win = t.GetField("open", f).GetValue(null);
if (win == null) return "no prefs";
var tabType = t.GetNestedType("Tab", f);
var outp = "";
foreach (var name in System.Enum.GetNames(tabType)) {
    t.GetMethod("ShowTab", f).Invoke(win, new[] { System.Enum.Parse(tabType, name) });
    Canvas.ForceUpdateCanvases();
    foreach (var x in UnityEngine.Object.FindObjectsByType<TMPro.TextMeshProUGUI>(FindObjectsSortMode.None)) {
        if (!x.isActiveAndEnabled || string.IsNullOrEmpty(x.text)) continue;
        x.ForceMeshUpdate();
        bool ell = false; for (int i = 0; i < x.textInfo.characterCount; i++) if (x.textInfo.characterInfo[i].character == '…') ell = true;
        if (x.isTextTruncated || (ell && !x.text.Contains("…") && !x.text.Contains("..."))) outp += "prefs_" + name + "\tCUT\t" + Mathf.RoundToInt(x.rectTransform.rect.width) + "w\t" + x.transform.parent.name + "/" + x.name + "\t" + x.text.Replace("\n", " ") + "\n";
    }
}
System.IO.File.AppendAllText("Temp/clips.txt", outp);
return "prefs checked";
