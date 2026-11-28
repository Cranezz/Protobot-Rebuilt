var view = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.InspectView>();
var row = view.GetComponentsInChildren<RectTransform>().First(r => r.name == "R3 Size");
var s = "row " + row.rect.height + " minH " + UnityEngine.UI.LayoutUtility.GetMinHeight(row) + " prefH " + UnityEngine.UI.LayoutUtility.GetPreferredHeight(row) + "\n";
foreach (Transform c in row) { var r = (RectTransform)c; s += c.name + " h " + r.rect.height + " min " + UnityEngine.UI.LayoutUtility.GetMinHeight(r) + " pref " + UnityEngine.UI.LayoutUtility.GetPreferredHeight(r) + "\n";
  foreach (Transform d in c) { var q = (RectTransform)d; s += "   " + d.name + " h " + q.rect.height + " w " + q.rect.width + " pref " + UnityEngine.UI.LayoutUtility.GetPreferredHeight(q) + "\n"; } }
return s;
