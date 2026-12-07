// (Play) each band: its drawn mesh's middle (world) vs the middle of its posts (sim-aware), and its parts' state
var sb = new System.Text.StringBuilder();
sb.Append("sim " + Protobot.Motion.Sandbox.Running + " bands " + Protobot.Motion.ElasticBand.All.Count + "\n");
foreach (var b in Protobot.Motion.ElasticBand.All) {
    var mf = b.GetComponent<MeshFilter>();
    var r = b.GetComponent<MeshRenderer>();
    var drawn = r != null ? r.bounds.center : Vector3.zero;
    var mid = Vector3.zero; var n = 0; var parts = "";
    foreach (var p in b.posts) {
        var c = p.Center;
        mid += Protobot.Motion.Sandbox.Running && p.part != null ? Protobot.Motion.Sandbox.SimPoint(p.part, c) : c; n++;
        parts += (p.part == null ? "null" : p.part.name + (Protobot.Motion.Sandbox.Simulated(p.part) ? "*" : "")) + ",";
    }
    mid /= Mathf.Max(1, n);
    sb.Append(b.name + " drawn " + drawn.ToString("F2") + " posts " + mid.ToString("F2") + " off " + (drawn - mid).magnitude.ToString("F2") + " enabled " + b.enabled + " active " + b.gameObject.activeInHierarchy + " [" + parts + "]\n");
}
return sb.ToString();
