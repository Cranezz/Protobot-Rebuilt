// (Play) Build 184 checks. Temp/b184.txt, one command:
//   rig              a 5x10 plate "FlushA" at (200, 6, 200) turned (25, 10, 0) and a 5x15 plate "FlushB" flat at (200, 0.5, 212)
//   select A|B       selects that plate in the Transform tool
//   turn AXIS DEG    ArrowNudge.TurnBy (0 x 1 y 2 z) on the selection; says the turn
//   flush            A's bottom face (a ray up from under it) flush on B's top (a ray down onto it), one undo step
//   floor            A's bottom face on the floor (y = 0)
//   undo             StateSystem undo
//   circle R         a new sketch, a circle of radius R placed by the Circle tool's typed size; its size and dimensions
//   state            both plates' poses
var cmd = System.IO.File.ReadAllText("Temp/b184.txt").Trim().Split(' ');
var inv = System.Globalization.CultureInfo.InvariantCulture;
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
System.Func<string, GameObject> Find = n => { foreach (var o in Protobot.PartsManager.FindLoadedObjects()) if (o != null && o.name == n) return o; return null; };
System.Func<GameObject, string> Pose = g => g == null ? "none" : g.name + " at " + g.transform.position.ToString("F3") + " up " + g.transform.up.ToString("F3") + " euler " + g.transform.eulerAngles.ToString("F2");
var A = Find("FlushA"); var B = Find("FlushB");
if (cmd[0] == "rig") {
    if (A == null) { A = Protobot.PartsManager.GeneratePart("PLTE-5-10", new Vector3(200, 6, 200), Quaternion.Euler(25, 10, 0)); A.name = "FlushA"; }
    if (B == null) { B = Protobot.PartsManager.GeneratePart("PLTE-5-15", new Vector3(200, 0.5f, 212), Quaternion.identity); B.name = "FlushB"; }
    Physics.SyncTransforms();
    var c = Camera.main.transform; c.position = new Vector3(200, 22, 180); c.LookAt(new Vector3(200, 2, 206));
    return "rig";
}
if (cmd[0] == "select") {
    var g = cmd[1] == "A" ? A : B;
    var mgr = GameObject.Find("Primary Selection Manager").GetComponent<Protobot.SelectionSystem.SelectionManager>();
    Protobot.Interface.ToolRail.Select("Transform");
    mgr.SetCurrent(new Protobot.SelectionSystem.ObjectSelection { gameObject = g });
    return "selected " + g.name;
}
if (cmd[0] == "turn") {
    var before = A.transform.rotation;
    var problem = Protobot.Tools.ArrowNudge.TurnBy(int.Parse(cmd[1]), float.Parse(cmd[2], inv));
    return (problem ?? "ok") + ": turned " + Quaternion.Angle(before, A.transform.rotation).ToString("F3") + "° " + Pose(A);
}
if (cmd[0] == "flush" || cmd[0] == "floor") {
    Physics.SyncTransforms();
    var below = A.GetComponent<Renderer>().bounds.center - Vector3.up * 10f;
    RaycastHit ha = new RaycastHit(); var found = false;
    foreach (var h in Physics.RaycastAll(below, Vector3.up, 30f, LayerMask.GetMask("Default")).OrderBy(h => h.distance)) if (Protobot.Interface.FeaturePicker.PartOf(h.collider.gameObject) == A) { ha = h; found = true; break; }
    if (!found) return "no hit on A's bottom";
    Vector3 pb, nb;
    if (cmd[0] == "floor") { pb = new Vector3(ha.point.x, 0, ha.point.z); nb = Vector3.up; }
    else {
        RaycastHit hb = new RaycastHit(); found = false;
        foreach (var h in Physics.RaycastAll(B.transform.position + Vector3.up * 10f, Vector3.down, 30f, LayerMask.GetMask("Default")).OrderBy(h => h.distance)) if (Protobot.Interface.FeaturePicker.PartOf(h.collider.gameObject) == B) { hb = h; found = true; break; }
        if (!found) return "no hit on B's top";
        pb = hb.point; nb = hb.normal;
    }
    Protobot.Tools.FlushTool.Begin(A);
    var plan = Protobot.Tools.FlushTool.Plan(ha.point, ha.normal, pb, nb, false);
    Protobot.Tools.FlushTool.Instance.Apply(plan);
    Protobot.Tools.FlushTool.Instance.End();
    Physics.SyncTransforms();
    // A's lowest point now vs the target plane
    var low = float.MaxValue;
    var mesh = A.GetComponent<MeshFilter>().sharedMesh;
    foreach (var v in mesh.vertices) low = Mathf.Min(low, Vector3.Dot(A.transform.TransformPoint(v) - pb, nb));
    return cmd[0] + ": A's lowest point " + low.ToString("F4") + "\" from the face, tilt " + Vector3.Angle(A.transform.up, nb).ToString("F3") + "° " + Pose(A);
}
if (cmd[0] == "undo") { Protobot.StateSystems.StateSystem.instance.Undo(); return "undo " + Pose(A); }
if (cmd[0] == "circle") {
    Protobot.Polycarb.SheetEditor.Open();
    var ed = Protobot.Polycarb.SheetEditor.Instance;
    var T = ed.GetType();
    T.GetField("circleRadius", bf).SetValue(ed, float.Parse(cmd[1], inv));
    var snapType = T.GetNestedType("SnapInfo", bf);
    var snap = System.Activator.CreateInstance(snapType);
    snapType.GetField("p").SetValue(snap, new Vector2(1.25f, 0.75f));
    snapType.GetField("point").SetValue(snap, -1);
    var circle = T.GetMethod("PlaceSizedCircle", bf).Invoke(ed, new[] { snap });
    var sketch = T.GetField("sketch", bf).GetValue(ed);
    var r = circle.GetType().GetField("radius").GetValue(circle);
    var dims = (System.Collections.IList)sketch.GetType().GetField("dimensions").GetValue(sketch);
    var text = "radius " + r + ", dimensions " + dims.Count;
    foreach (var d in dims) text += " [" + d.GetType().GetField("kind").GetValue(d) + " " + d.GetType().GetField("value").GetValue(d) + "]";
    return text;
}
return Pose(A) + " | " + Pose(B);
