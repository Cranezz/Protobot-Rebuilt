// Clicks the first active Button whose own or child text is Temp/btn.txt (anywhere).
var want = System.IO.File.ReadAllText("Temp/btn.txt").Trim();
foreach (var b in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)) {
    if (!b.gameObject.activeInHierarchy || !b.interactable) continue;
    var t = b.GetComponentInChildren<TMPro.TMP_Text>();
    if (b.name == want || (t != null && t.text.Trim() == want)) { b.onClick.Invoke(); return "clicked " + want; }
}
return "no button " + want;
