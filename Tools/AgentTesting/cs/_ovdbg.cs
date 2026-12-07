var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
var ov = Protobot.Interface.Overlay.Instance;
var list = (System.Collections.IList)typeof(Protobot.Interface.Overlay).GetField("quads", F).GetValue(ov);
var q = list.Count > 0 ? list[0] : null;
var qa = q == null ? "" : q.GetType().GetField("a").GetValue(q).ToString() + " col " + q.GetType().GetField("color").GetValue(q);
var rt = ov.rectTransform;
var cg = ov.GetComponentInParent<CanvasGroup>();
var canvas = ov.canvas;
return "count " + list.Count + " first " + qa + " rect " + rt.rect + " active " + ov.isActiveAndEnabled + " canvas " + (canvas ? canvas.name + " order " + canvas.sortingOrder + " mode " + canvas.renderMode : "-") + " cg " + (cg ? cg.alpha.ToString() : "-") + " sibling " + rt.GetSiblingIndex() + " parent " + rt.parent.name + " color " + ov.color;
