// (Play) Temp/dumpui.txt = a GameObject name: lists each one's path, active, rect, text.
var name = System.IO.File.ReadAllText("Temp/dumpui.txt").Trim();
var sb = new System.Text.StringBuilder();
foreach (var t in UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    if (t.name != name) continue;
    var path = t.name; var p = t.parent; for (var i = 0; i < 4 && p != null; i++) { path = p.name + "/" + path; p = p.parent; }
    var tmp = t.GetComponent<TMPro.TMP_Text>();
    sb.AppendLine(path + " active=" + t.gameObject.activeInHierarchy + " rect=" + t.rect + " pos=" + t.anchoredPosition + (tmp != null ? " text='" + tmp.text + "' color=" + tmp.color + " a=" + tmp.alpha : ""));
}
return sb.ToString();
