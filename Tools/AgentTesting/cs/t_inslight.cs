// (Play) Clicks the first problem row of the Inspect tab that has parts, and reports the highlighted renderers.
var view = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.InspectView>();
if (view == null) return "no view";
var b = view.GetComponentsInChildren<UnityEngine.UI.Button>().FirstOrDefault();
if (b == null) return "no clickable row";
b.onClick.Invoke();
return "clicked " + b.name;
