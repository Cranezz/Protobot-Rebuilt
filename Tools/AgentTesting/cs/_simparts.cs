var root = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Simulation" && t.GetComponentInChildren<Rigidbody>() != null).Select(t => t.gameObject).FirstOrDefault();
var s = "";
foreach (var rb in root.GetComponentsInChildren<Rigidbody>()) {
    var names = rb.GetComponentsInChildren<MeshRenderer>().Select(r => Protobot.Motion.Sandbox.SourceOf(r)).Where(r => r != null).Select(r => { var so = r.GetComponentInParent<Protobot.SavedObject>(); return so != null ? so.id : r.name; }).GroupBy(n => n).Select(g => g.Key + (g.Count() > 1 ? "x" + g.Count() : ""));
    s += rb.mass.ToString("F2") + ": " + string.Join(", ", names) + "\n";
}
return s;
