var b = Resources.FindObjectsOfTypeAll<UnityEngine.UI.Button>().FirstOrDefault(x => x.name == "Discord Button" && x.gameObject.scene.IsValid());
if (b == null) return "none";
var rt = (RectTransform)b.transform; var s = "active " + b.gameObject.activeInHierarchy + " parent " + rt.parent.name + " pos " + rt.anchoredPosition + " size " + rt.sizeDelta + " world " + rt.position;
for (var t = rt.parent; t != null; t = t.parent) { if (t.GetComponent<UnityEngine.UI.Mask>() || t.GetComponent<UnityEngine.UI.RectMask2D>()) s += " | mask on " + t.name; }
return s;
