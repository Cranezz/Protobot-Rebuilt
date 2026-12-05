// (Play) the build tools' visibility: Temp/chrome.txt = a workspace to switch to first (or "read")
var w = System.IO.File.ReadAllText("Temp/chrome.txt").Trim();
if (w != "read") Protobot.Interface.Workspace.Switch((Protobot.Interface.Workspace.Kind)System.Enum.Parse(typeof(Protobot.Interface.Workspace.Kind), w));
var root = Protobot.Interface.Interface.Root;
return Protobot.Interface.Workspace.Current + ": " + string.Join(", ", new[] { "Tool Rail", "Tool Options", "Parts Browser" }.Select(n => { var t = root.Find(n); if (t == null) return n + " none"; var g = t.GetComponent<CanvasGroup>(); return n + " active " + t.gameObject.activeInHierarchy + " alpha " + (g == null ? 1f : g.alpha); }));
