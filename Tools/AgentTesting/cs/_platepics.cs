// Pictures of name plate styles on a robot's license plates. Temp/platepics.txt:
// "setup SAMPLE" (loads it, two red plates on its sides, team 1234A) / "style ID" / "render NAME YAW PITCH DIST [W H]" (around the +X plate)
var cmd = System.IO.File.ReadAllText("Temp/platepics.txt").Trim().Split(' ');
System.Func<int, UnityEngine.GameObject> Plate = side => { foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && p.name.StartsWith("PlatePic" + side)) return p; return null; };
System.Func<UnityEngine.Bounds> RobotBounds = () => { var b = new UnityEngine.Bounds(); bool any = false; foreach (var p in Protobot.PartsManager.FindLoadedObjects()) { if (p == null || p.name.StartsWith("PlatePic")) continue; foreach (var r in p.GetComponentsInChildren<UnityEngine.MeshRenderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); } } return b; };
if (cmd[0] == "setup") {
    var close = UnityEngine.GameObject.Find("Close Button"); if (close != null) close.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
    Protobot.PartsManager.DestroyLoadedObjects();
    var data = Protobot.Builds.BuildFile.Read(@"C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Sample Builds/" + string.Join(" ", cmd, 1, cmd.Length - 1));
    Protobot.Builds.SceneBuild.GenerateBuild(data);
    return "loaded " + data.parts.Length;
}
if (cmd[0] == "plates") {
    var rb = RobotBounds();
    var log = "robot " + rb.min + " " + rb.max;
    foreach (var side in new[] { 1, -1 }) {
        var go = Protobot.PartsManager.GeneratePart("VXMISCELLANEOUS-Red License Plate", UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
        go.name = "PlatePic" + side;
        var mb = go.GetComponent<UnityEngine.MeshFilter>().sharedMesh.bounds; var s = UnityEngine.Vector3.Scale(mb.size, go.transform.lossyScale);
        var ax = new[] { UnityEngine.Vector3.right, UnityEngine.Vector3.up, UnityEngine.Vector3.forward };
        int t = s.x <= s.y && s.x <= s.z ? 0 : s.y <= s.z ? 1 : 2;
        int w = t == 0 ? (s.y >= s.z ? 1 : 2) : t == 1 ? (s.x >= s.z ? 0 : 2) : (s.x >= s.y ? 0 : 1);
        int h = 3 - t - w;
        var rot = UnityEngine.Quaternion.LookRotation(UnityEngine.Vector3.right * side, UnityEngine.Vector3.up) * UnityEngine.Quaternion.Inverse(UnityEngine.Quaternion.LookRotation(ax[t], ax[h]));
        go.transform.rotation = rot;
        var wb = go.GetComponent<UnityEngine.Renderer>().bounds;
        var target = new UnityEngine.Vector3(side > 0 ? rb.max.x + wb.extents.x + 0.02f : rb.min.x - wb.extents.x - 0.02f, rb.min.y + rb.size.y * 0.42f, rb.center.z);
        go.transform.position += target - wb.center;
        go.GetComponent<Protobot.Motion.LicensePlate>()?.Set("1234A", 1, 0);
        log += " | plate " + side + " size " + s;
    }
    return log;
}
if (cmd[0] == "style") {
    Protobot.Online.CosmeticRig.Clear(Protobot.Online.OnlineScreen.PreviewRig);
    var parts = new System.Collections.Generic.List<UnityEngine.GameObject>(Protobot.PartsManager.FindLoadedObjects());
    if (cmd[1] != "none") Protobot.Online.CosmeticRig.Show(Protobot.Online.OnlineScreen.PreviewRig, parts, cmd[1], "1234A");
    return "style " + cmd[1];
}
if (cmd[0] == "render") {
    var plate = Plate(1);
    var rb = RobotBounds();
    var aim = cmd.Length > 7 && cmd[7] == "robot" ? rb.center : plate.GetComponent<UnityEngine.Renderer>().bounds.center;
    float yaw = float.Parse(cmd[2]), pitch = float.Parse(cmd[3]), dist = float.Parse(cmd[4]);
    int W = cmd.Length > 5 ? int.Parse(cmd[5]) : 1200, H = cmd.Length > 6 ? int.Parse(cmd[6]) : 800;
    var cam = UnityEngine.Camera.main;
    var oldPos = cam.transform.position; var oldRot = cam.transform.rotation; var oldOrtho = cam.orthographic; var oldFov = cam.fieldOfView;
    var dir = UnityEngine.Quaternion.Euler(pitch, yaw, 0f) * UnityEngine.Vector3.forward;
    cam.orthographic = false; cam.fieldOfView = 30f;
    cam.transform.position = aim - dir * dist; cam.transform.rotation = UnityEngine.Quaternion.LookRotation(dir, UnityEngine.Vector3.up);
    var rt = new UnityEngine.RenderTexture(W, H, 24); rt.antiAliasing = 8;
    cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
    UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    System.IO.File.WriteAllBytes("Temp/" + cmd[1] + ".png", tex.EncodeToPNG());
    rt.Release(); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(tex);
    cam.transform.position = oldPos; cam.transform.rotation = oldRot; cam.orthographic = oldOrtho; cam.fieldOfView = oldFov;
    return "rendered " + cmd[1];
}
return "?";
