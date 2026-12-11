// (Play) Temp/dumpui.txt = a GameObject name: its children (one level) with rects and layout components.
var name = System.IO.File.ReadAllText("Temp/dumpui.txt").Trim();
var sb = new System.Text.StringBuilder();
foreach (var t in UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    if (t.name != name) continue;
    sb.AppendLine("== " + t.parent.name + "/" + t.name + " rect=" + t.rect + " comps=" + string.Join(",", System.Linq.Enumerable.Select(t.GetComponents<Component>(), c => c.GetType().Name + (c is Behaviour b && !b.enabled ? "(off)" : ""))));
    foreach (RectTransform k in t) sb.AppendLine("   " + k.name + " active=" + k.gameObject.activeSelf + " rect=" + k.rect + " pos=" + k.anchoredPosition);
}
return sb.ToString();
