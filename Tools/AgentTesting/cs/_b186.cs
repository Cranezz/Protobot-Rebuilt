// (Play) Build 186 checks. Temp/b186.txt: "rig" (a C-channel at the origin selected in the Transform tool, camera on it)
// / "rings" (each rotate ring: name, and screen points on its rim in 1920x1080 top-left coordinates) / "pose" (the
// channel's pose) / "typein" (TypeIn state) / "flush" (FlushTool state) / "faces" (FacePatch of the part under each of a
// few screen points X,Y).
var cmd = System.IO.File.ReadAllText("Temp/b186.txt").Trim();
var s = 1080f / Screen.height;
GameObject ch = null;
foreach (var o in Protobot.PartsManager.FindLoadedObjects()) if (o != null && o.name == "B186") ch = o;
if (cmd == "rig") {
    Protobot.Online.OnlineLaunch.CloseLaunchWindow();
    if (ch == null) { ch = Protobot.PartsManager.GeneratePart("CCHL-1x2-10", new Vector3(0, 1, 0), Quaternion.identity); ch.name = "B186"; }
    Physics.SyncTransforms();
    Protobot.PivotCamera.Main.SetTransform(new Vector3(0, 1, 0), new Vector3(32, 35, 0), -9f);
    Protobot.Interface.ToolRail.Select("Transform");
    var mgr = GameObject.Find("Primary Selection Manager").GetComponent<Protobot.SelectionSystem.SelectionManager>();
    mgr.SetCurrent(new Protobot.SelectionSystem.ObjectSelection { gameObject = ch });
    return "rig";
}
if (cmd == "pose") return ch == null ? "none" : ch.transform.position.ToString("F3") + " euler " + ch.transform.eulerAngles.ToString("F2");
if (cmd == "typein") return "active " + Protobot.Interface.TypeIn.Active + " text '" + Protobot.Interface.TypeIn.Text + "'";
if (cmd == "flush") return "flush " + (Protobot.Tools.FlushTool.Instance != null) + " tool " + Protobot.Interface.ToolRail.Current;
if (cmd == "rings") {
    var sb = new System.Text.StringBuilder();
    foreach (var r in UnityEngine.Object.FindObjectsByType<Protobot.Tools.RotateRing>(FindObjectsSortMode.None)) {
        if (!r.isActiveAndEnabled) continue;
        var rt = r.GetComponent<RectTransform>() ?? r.GetComponentInChildren<RectTransform>();
        sb.Append(r.name + " " + (rt != null) + ": ");
        if (rt != null) {
            var c = new Vector3[4]; rt.GetWorldCorners(c);
            var mids = new[] { (c[0] + c[1]) / 2f, (c[1] + c[2]) / 2f, (c[2] + c[3]) / 2f, (c[3] + c[0]) / 2f };
            foreach (var w in mids) { var p = Camera.main.WorldToScreenPoint(w); sb.Append((p.x * s).ToString("0") + "," + ((Screen.height - p.y) * s).ToString("0") + " "); }
        }
        sb.AppendLine();
    }
    return sb.ToString();
}
if (cmd.StartsWith("probe")) {
    var sb = new System.Text.StringBuilder();
    foreach (var o in Protobot.PartsManager.FindLoadedObjects()) {
        if (o == null) continue;
        var r = o.GetComponentInChildren<Renderer>(); if (r == null) continue;
        var sp = Camera.main.WorldToScreenPoint(r.bounds.center);
        foreach (var d in new[] { Vector2.zero, new Vector2(20, 0), new Vector2(-30, 5), new Vector2(0, 12) }) {
            var ray = Camera.main.ScreenPointToRay((Vector2)sp + d);
            Physics.Raycast(ray, out var hit, 1e5f, LayerMask.GetMask("Default", "HoleCollisions"));
            sb.Append(o.name + " " + d + ": ");
            if (hit.collider == null) { sb.AppendLine("nothing"); continue; }
            var mc = hit.collider as MeshCollider;
            sb.Append(hit.collider.name + " " + hit.collider.GetType().Name + " tri " + hit.triangleIndex + (mc != null ? " convex " + mc.convex + " readable " + (mc.sharedMesh != null && mc.sharedMesh.isReadable) + " tris " + (mc.sharedMesh != null ? mc.sharedMesh.triangles.Length / 3 : -1) : ""));
            var patch = Protobot.Interface.FacePatch.At(hit);
            sb.AppendLine(" patch " + (patch == null ? "null" : patch.Triangles + " tris"));
        }
    }
    return sb.ToString();
}
return "?";
