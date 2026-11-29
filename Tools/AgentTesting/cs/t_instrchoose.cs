// (Notebook > Build instructions open) chooses the drivetrain's parts: everything within the box round the wheels and
// motors (2" more), so loose parts lying beside it are left out; then the pages are made again.
var t = typeof(Protobot.Interface.NotebookPage);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var page = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.NotebookPage>();
var all = Protobot.Interface.StandIns.LiveParts();
UnityEngine.Bounds? box = null;
foreach (var p in all.Values) {
    var id = p.GetComponent<Protobot.SavedObject>().id;
    if (!(id.StartsWith("OMNI") || id.StartsWith("MOTR"))) continue;
    var c = p.transform.position;
    if (box == null) box = new UnityEngine.Bounds(c, UnityEngine.Vector3.zero);
    else { var b = box.Value; b.Encapsulate(c); box = b; }
}
var area = box.Value;
area.Expand(4f);
var chosen = (System.Collections.Generic.HashSet<UnityEngine.GameObject>)t.GetField("chosen", bf).GetValue(page);
chosen.Clear();
var left = new System.Text.StringBuilder();
foreach (var p in all.Values) {
    if (area.Contains(p.transform.position)) chosen.Add(p);
    else left.Append(p.name).Append("; ");
}
t.GetField("chosenOnly", bf).SetValue(page, true);
t.GetMethod("Repaginate", bf).Invoke(page, null);
var pages = (System.Collections.IList)t.GetField("pages", bf).GetValue(page);
return "chosen " + chosen.Count + " of " + all.Count + ", pages " + pages.Count + ", left out: " + left;
