// (Play) The build tools' visibility (the Code workspace hides them).
var s = "";
foreach (var n in new[] { "Tool Rail", "Tool Options", "Parts Browser" }) {
    var t = Protobot.Interface.Interface.Root.Find(n);
    var g = t != null ? t.GetComponent<CanvasGroup>() : null;
    s += n + " " + (g != null ? g.alpha.ToString() : "no group") + "  ";
}
var w = GameObject.Find("Code Panel/Window");
return s + (w != null ? " code " + ((RectTransform)w.transform).rect : " no code");
