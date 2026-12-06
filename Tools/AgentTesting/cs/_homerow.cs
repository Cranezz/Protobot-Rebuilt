var b = UnityEngine.GameObject.Find("Create New Button");
if (b == null) return "none";
var r = (UnityEngine.RectTransform)b.transform;
var s = "row " + r.rect + " pivot " + r.pivot + " scale " + r.lossyScale + "\n";
foreach (UnityEngine.RectTransform c in r) s += c.name + " rect " + c.rect + " lp " + c.localPosition + " ls " + c.localScale + " anchors " + c.anchorMin + c.anchorMax + "\n";
var lg = b.GetComponent<UnityEngine.UI.LayoutGroup>(); s += "layout " + (lg != null ? lg.GetType().Name : "none");
return s;
