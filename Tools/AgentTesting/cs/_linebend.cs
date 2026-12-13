// (Play) Build 183: plate bend lines at any angle. Temp/linebend.txt: "make" (two 5x10 plates at 300,6,200 and 310,6,200) /
// "bend LINEDEG AT DEG" (the newest plate: line angle, then a bend AT inches along the turned line) / "info" / "undo" / "cam"
var cmd = System.IO.File.ReadAllText("Temp/linebend.txt").Trim().Split(' ');
var inv = System.Globalization.CultureInfo.InvariantCulture;
var sb = new System.Text.StringBuilder();
if (cmd[0] == "make") {
    for (var n = 0; n < 3; n++) { var p = Protobot.PartsManager.GeneratePart("PLTE-5-10", new Vector3(300 + n * 6f, 6f, 200), Quaternion.identity); p.name = "LinePlate" + n; }
    return "made";
}
var plates = new System.Collections.Generic.List<GameObject>();
foreach (var o in Protobot.PartsManager.FindLoadedObjects()) if (o != null && o.activeInHierarchy && o.name.StartsWith("LinePlate")) plates.Add(o);
plates.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
if (cmd[0] == "bend") {
    var part = plates[int.Parse(cmd[4])];
    sb.Append("line set " + Protobot.Tools.PartBend.SetLineAngle(part, float.Parse(cmd[1], inv)) + "; ");
    var bend = new Protobot.Tools.PartBend.Bend { start = float.Parse(cmd[2], inv), angle = float.Parse(cmd[3], inv), toward = Protobot.Tools.PartBend.PlateToward(part), radius = 0.1f };
    Protobot.Tools.PartBend.Add(part, bend);
}
if (cmd[0] == "undo") Protobot.StateSystems.StateSystem.instance.Undo();
if (cmd[0] == "cam") {
    var c = Camera.main.transform; c.position = new Vector3(cmd.Length > 1 ? float.Parse(cmd[1], inv) : 306, cmd.Length > 2 ? float.Parse(cmd[2], inv) : 30, cmd.Length > 3 ? float.Parse(cmd[3], inv) : 182); c.LookAt(new Vector3(306, 6, 200));
}
foreach (var part in plates) {
    var f = Protobot.Tools.PartBend.Frame(part, Protobot.Tools.PartBend.Straight(part));
    var m = part.GetComponent<MeshFilter>().sharedMesh;
    sb.Append(part.name + " state '" + part.GetComponent<Protobot.SavedObject>().state + "' axis " + f.axis + " len " + f.length.ToString("F2") + " width " + Protobot.Tools.PartBend.Width(part, Protobot.Tools.PartBend.Straight(part)).ToString("F2")
        + " mesh " + m.bounds.size.ToString("F2") + " holes " + part.GetComponentsInChildren<Protobot.HoleCollider>(true).Length + "\n");
}
return sb.ToString();
