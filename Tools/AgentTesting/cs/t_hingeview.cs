// (Play) a 5-hole hinge on the grid beside a C-channel (Temp/hinge.txt: "make" / "aim PITCH YAW DIST" / "info")
var cmd = System.IO.File.ReadAllText("Temp/hinge.txt").Trim().Split(' ');
if (cmd[0] == "make") {
    Protobot.PartsManager.DestroyLoadedObjects();
    var h = Protobot.PartsManager.GeneratePart("VXHINGES-5 Hole Hinge (bottom)", new Vector3(0f, 0.5f, 0f), Quaternion.identity);
    var c = Protobot.PartsManager.GeneratePart("CCHL-1x2x1x5", new Vector3(0f, 0.5f, -2f), Quaternion.identity);
    return "made " + h.name + " / " + (c != null ? c.name : "no channel");
}
if (cmd[0] == "aim") {
    var f = cmd.Skip(1).Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    Protobot.PivotCamera.Main.SetTransform(new Vector3(0f, 0.5f, 0f), new Vector3(f[0], f[1], 0f), -f[2]);
    return "aimed";
}
var hinge = UnityEngine.Object.FindObjectsByType<Protobot.Motion.HingePart>(FindObjectsSortMode.None).FirstOrDefault();
if (hinge == null) return "no hinge";
var leaf = hinge.Leaf;
var rb = hinge.GetComponent<MeshFilter>().sharedMesh.bounds;
var lr = leaf.GetComponent<MeshFilter>().sharedMesh.bounds;
return "angle " + hinge.Angle + " pin " + hinge.PinPoint + " axis " + hinge.PinAxis + " bottom " + rb + " leaf at " + leaf.position + " leafbounds " + leaf.GetComponent<Renderer>().bounds;
