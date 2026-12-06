// Presses every visible "Not now" button (the autosave notice) so it's out of pictures.
var n = 0;
foreach (var b in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(UnityEngine.FindObjectsSortMode.None)) {
    var t = b.GetComponentInChildren<TMPro.TMP_Text>();
    if (t != null && t.text == "Not now" && b.gameObject.activeInHierarchy) { b.onClick.Invoke(); n++; }
}
return "pressed " + n;
