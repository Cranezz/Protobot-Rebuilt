// (Play) #50: license plate numbers in exports. Temp/platex.txt: "make" (an empty build with 12 red plates, every font and
// size, one turned any way, one empty) / "info" / "export obj|stl mm|in all|sel FILE" (sel: the first plate's group).
var cmd = System.IO.File.ReadAllText("Temp/platex.txt").Trim().Split(' ');
var bf = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
var T = typeof(Protobot.Builds.ModelExport);
if (cmd[0] == "make") {
    var close = GameObject.Find("Close Button"); if (close != null) close.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
    Protobot.PartsManager.DestroyLoadedObjects();
    var texts = new[] { "1234A", "808B", "A-1", "6996X" };
    for (var i = 0; i < 14; i++) {
        var rot = i == 12 ? Quaternion.Euler(20f, 130f, 35f) : Quaternion.identity;
        var p = Protobot.PartsManager.GeneratePart(i % 2 == 0 ? "VXMISCELLANEOUS-Red License Plate" : "VXMISCELLANEOUS-Blue License Plate", new Vector3((i % 3) * 7f, 3f + (i / 3) * 4f, 0f), rot);
        p.name = "PlateX" + i;
        if (i < 13) p.GetComponent<Protobot.Motion.LicensePlate>().Set(texts[i % 4], i % 3, i % 12 / 3);
    }
    return "made";
}
var plates = new System.Collections.Generic.List<GameObject>();
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && Protobot.Motion.LicensePlate.Is(p) && !Protobot.Extensions.IsDeleted(p)) plates.Add(p);
if (cmd[0] == "info") {
    var s = "";
    foreach (var p in plates) s += p.name + " " + p.GetComponent<Protobot.SavedObject>().state + " at " + p.transform.position + " box " + p.GetComponent<Renderer>().bounds + "\n";
    return s;
}
var fmt = System.Enum.Parse(T.GetNestedType("Format"), cmd[1] == "obj" ? "Obj" : "Stl");
T.GetField("format", bf).SetValue(null, fmt);
var shapes = T.GetMethod("Gather", bf).Invoke(null, new object[] { cmd[3] == "sel" ? plates[0] : null });
var n = T.GetMethod(cmd[1] == "obj" ? "WriteObj" : "WriteStl", bf).Invoke(null, new object[] { cmd[4], shapes, cmd[2] == "mm" ? 25.4f : 1f });
var free = T.GetMethod("Free", bf); if (free != null) free.Invoke(null, new object[] { shapes });
var left = 0; foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>()) if (m.name == "Plate number") left++;
return "shapes " + ((System.Collections.ICollection)shapes).Count + " triangles " + n + " letters meshes left " + left;
