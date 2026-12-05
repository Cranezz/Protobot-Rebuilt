// (Play) presses every visible "Not now" button (the guest account card)
int n = 0;
foreach (var b in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
    if (b.gameObject.activeInHierarchy && b.GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text == "Not now")) { b.onClick.Invoke(); n++; }
return "pressed " + n;
