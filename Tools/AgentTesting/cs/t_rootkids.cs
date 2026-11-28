var root = Protobot.Interface.Interface.Root;
var s = "root " + root.name + " canvas " + root.GetComponentInParent<Canvas>().sortingOrder + "\n";
foreach (Transform c in root) s += c.GetSiblingIndex() + " " + c.name + (c.gameObject.activeSelf ? "" : " (off)") + (c.GetComponent<Canvas>() != null ? " [canvas " + c.GetComponent<Canvas>().sortingOrder + "]" : "") + "\n";
return s;
