// (Play) Unfolds the Devices window (the minimized preference) and reports its rect.
var t = typeof(Protobot.Devices.DevicesPanel);
var f = t.GetField("open", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var panel = f.GetValue(null);
if (panel == null) return "not open";
t.GetMethod("SetMinimized", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(panel, new object[] { false });
var w = (RectTransform)((Component)panel).transform.Find("Window");
return "rect " + w.rect;
