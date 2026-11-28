// (Play) The build history view. Temp/history.txt: "open", "show N" (step N), "play", "state", "restore" (makes the build
// the step shown, skipping the dialogs), "close".
var cmd = System.IO.File.ReadAllText("Temp/history.txt").Trim().Split(' ');
var t = typeof(Protobot.Interface.HistoryView);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
if (cmd[0] == "open") Protobot.Interface.HistoryView.Open();
if (cmd[0] == "close") Protobot.Interface.HistoryView.Close();
var view = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.HistoryView>();
if (view != null && cmd[0] == "show") t.GetMethod("Show", bf).Invoke(view, new object[] { int.Parse(cmd[1]), false });
if (view != null && cmd[0] == "play") t.GetMethod("TogglePlay", bf).Invoke(view, null);
if (view != null && cmd[0] == "restore") {
    var at = (int)t.GetField("at", bf).GetValue(view);
    var poses = t.GetMethod("PosesAfter", bf).Invoke(view, new object[] { at });
    t.GetMethod("Restore", bf).Invoke(view, new object[] { poses });
}
var real = Protobot.PartsManager.FindLoadedObjects().Count(o => o.layer != 12 && o.activeInHierarchy);
var visible = Protobot.PartsManager.FindLoadedObjects().Count(o => o.GetComponentsInChildren<Renderer>().Any(r => r.enabled));
if (view == null) return "closed · real parts " + real + " (with renderers on " + visible + ")";
var steps = (System.Collections.IList)t.GetField("steps", bf).GetValue(view);
var stands = (System.Collections.IDictionary)t.GetField("stands", bf).GetValue(view);
var shown = 0; foreach (var v in stands.Values) if ((bool)v.GetType().GetField("shown").GetValue(v)) shown++;
var label = view.GetComponentInChildren<TMPro.TextMeshProUGUI>();
var bar = Protobot.Interface.Interface.Root.Find("History Bar");
return "open · at " + t.GetField("at", bf).GetValue(view) + " of " + steps.Count + " steps · stand-ins shown " + shown + " of " + stands.Count + " · real parts " + real + " (with renderers on " + visible + ") · " + (bar != null ? bar.GetComponentsInChildren<TMPro.TextMeshProUGUI>().First(x => x.name == "Step").text : "no bar");
