// (Play) what the feedback toast says now, whether it shows, and its width against its canvas.
var sb = new System.Text.StringBuilder();
foreach (var d in Resources.FindObjectsOfTypeAll<Protobot.UI.FeedbackDisplay>()) { if (d.gameObject.scene.name == null) continue; var c = d.GetComponentInParent<Canvas>(); sb.Append("showing " + d.showing + " [" + d.displayText.text + "] width " + ((RectTransform)d.transform).rect.width + " of canvas " + ((RectTransform)c.rootCanvas.transform).rect.size + " font " + d.displayText.fontSize + " wrap " + d.displayText.horizontalOverflow + "\n"); }
return sb.ToString();
