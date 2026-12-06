// Shows the tooltip of the first TipSource whose title contains Temp/tiptest.txt, then (next call with "read") reports its panel.
var q = System.IO.File.ReadAllText("Temp/tiptest.txt").Trim();
var tt = UnityEngine.Object.FindAnyObjectByType<Protobot.Interface.Tooltip>();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
if (q == "read") {
    var panel = (RectTransform)typeof(Protobot.Interface.Tooltip).GetField("panel", flags).GetValue(tt);
    var title = (TMPro.TextMeshProUGUI)typeof(Protobot.Interface.Tooltip).GetField("title", flags).GetValue(tt);
    return "panel active " + panel.gameObject.activeInHierarchy + " size " + panel.rect.size + " scale " + panel.lossyScale + " title '" + title.text + "' pref " + title.GetPreferredValues(title.text) + " fontSize " + title.fontSize + " rect " + title.rectTransform.rect.size + " overflow " + title.overflowMode + " auto " + title.enableAutoSizing + " canvas " + tt.GetComponentInParent<Canvas>().name;
}
var tip = UnityEngine.Object.FindObjectsByType<Protobot.Interface.TipSource>(FindObjectsSortMode.None).FirstOrDefault(t => t.title != null && t.title.Contains(q) && t.isActiveAndEnabled);
if (tip == null) return "no tip";
Protobot.Interface.Tooltip.Show(tip);
return "shown " + tip.title;
