// (Play, a part selected) opens its right-click menu in the middle of the screen, for a picture.
var BF = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic; var p = Protobot.Tools.SelectTool.SelectedPart; var M = typeof(Protobot.Interface.PartMenu);
var opts = Protobot.Interface.PartMenu.OptionsFor(p.GetComponent<Protobot.SavedObject>(), p.transform.position); var a = Protobot.Interface.Ui.Rect("Part Menu Anchor", Protobot.Interface.Interface.Root);
a.anchorMin = a.anchorMax = Vector2.zero; a.pivot = new Vector2(0f, 1f); a.sizeDelta = new Vector2(200f, 0f); a.anchoredPosition = new Vector2(500f, 700f);
var names = new System.Collections.Generic.List<string>(); foreach (var o in opts) names.Add(o.Item1);
var icon = (System.Func<string, string>)System.Delegate.CreateDelegate(typeof(System.Func<string, string>), M.GetMethod("MenuIcon", BF));
Protobot.Interface.Popup.OpenMenu(a, "Gear", "Right-click on a part", names.ToArray(), icon, i => opts[i].Item2()); return names.Count;
