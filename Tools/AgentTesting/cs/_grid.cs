var g = GameObject.Find("Grid View"); if (g == null) return "no grid";
var sb = new System.Text.StringBuilder("view " + ((RectTransform)g.transform).rect + "\n");
foreach (Transform c in g.transform.GetChild(0)) sb.AppendLine(c.name + " " + ((RectTransform)c).anchoredPosition + " active " + c.gameObject.activeSelf);
return sb.ToString();
