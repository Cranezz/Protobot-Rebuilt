// (Play) Opens the right-click part menu for the first part whose id starts with Temp/ctx.txt (or "close").
var want = System.IO.File.ReadAllText("Temp/ctx.txt").Trim();
if (want == "close") { Protobot.Interface.Popup.Close(); return "closed"; }
Protobot.SavedObject saved = null;
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None))
    if (s.gameObject.activeInHierarchy && s.id != null && s.id.StartsWith(want)) { saved = s; break; }
if (saved == null) return "no part";
var t = typeof(Protobot.Interface.PartMenu);
var raw = (System.Collections.IEnumerable)t.GetMethod("OptionsFor").Invoke(null, new object[] { saved, saved.transform.position });
var labels = new System.Collections.Generic.List<string>();
foreach (var o in raw) labels.Add((string)o.GetType().GetField("Item1").GetValue(o));
var icon = (System.Func<string, string>)System.Delegate.CreateDelegate(typeof(System.Func<string, string>), t.GetMethod("MenuIcon", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static));
var anchor = Protobot.Interface.Ui.Rect("Ctx Anchor", Protobot.Interface.Interface.Root);
anchor.anchorMin = anchor.anchorMax = Vector2.zero;
anchor.pivot = new Vector2(0f, 1f);
anchor.sizeDelta = new Vector2(200f, 0f);
anchor.anchoredPosition = new Vector2(900f, 800f);
Protobot.Interface.Popup.OpenMenu(anchor, Protobot.Interface.PartLabels.Short(saved.gameObject), "Right-click on a part", labels.ToArray(), icon, i => { });
return "open " + labels.Count;
