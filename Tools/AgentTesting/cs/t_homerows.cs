// (Play, home menu) every launch-window button: parent, position, size, label size, icon size
var launch = GameObject.Find("Launch Canvas");
var sb = new System.Text.StringBuilder();
foreach (var b in launch.GetComponentsInChildren<UnityEngine.UI.Button>(false)) {
    var r = (RectTransform)b.transform;
    var t = b.GetComponentInChildren<TMPro.TMP_Text>();
    var icon = b.transform.Find("Icon") as RectTransform;
    var lg = r.parent.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
    sb.Append(b.name + " in " + r.parent.name + (lg != null ? "(VLG sp " + lg.spacing + ")" : "") + " pos " + r.anchoredPosition.ToString("F0") + " size " + r.rect.size.ToString("F0")
        + " font " + (t != null ? t.fontSize.ToString("F1") + " '" + t.text + "' at " + t.rectTransform.anchoredPosition.ToString("F0") : "-")
        + " icon " + (icon != null ? icon.rect.size.ToString("F0") + " at " + icon.anchoredPosition.ToString("F0") : "-") + "\n");
}
return sb.ToString();
