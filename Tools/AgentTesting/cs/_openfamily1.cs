// (Play) opens a parts-list family (Temp/openfamily.txt "SECTION/Family name") and scrolls to it
var key = System.IO.File.ReadAllText("Temp/openfamily.txt").Trim();
var pb = UnityEngine.Object.FindAnyObjectByType<Protobot.Interface.PartsBrowser>();
var t = pb.GetType(); var f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var folded = (System.Collections.Generic.HashSet<string>)t.GetField("folded", f).GetValue(pb);
folded.RemoveWhere(k => k.StartsWith("Motion/") && k != key); folded.Add(key);
t.GetMethod("Refresh", f, null, System.Type.EmptyTypes, null).Invoke(pb, null);
Canvas.ForceUpdateCanvases();
var scroll = pb.GetComponentsInChildren<UnityEngine.UI.ScrollRect>().First(s => s.name == "Scroll");
var row = scroll.content.Cast<Transform>().FirstOrDefault(x => x.name == "Family " + key.Substring(key.IndexOf('/') + 1));
if (row != null) scroll.content.anchoredPosition = new Vector2(0f, Mathf.Max(0f, -((RectTransform)row).anchoredPosition.y - 20f));
return row != null ? "opened " + key : "no row; open: " + string.Join("|", folded);
