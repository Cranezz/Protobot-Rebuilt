// (Play) Temp/fastrig.txt: "make SCREW NUT" (a 1/2" nylon spacer at (100, 0, 100), the screw down through it from its top,
// the nut on its far face) | "check" (what the screw holds) | "clear".
var cmd = System.IO.File.ReadAllText("Temp/fastrig.txt").Trim().Split(' ');
var root = UnityEngine.GameObject.Find("Fastener rig");
if (cmd[0] == "clear" || cmd[0] == "make") { if (root != null) { foreach (UnityEngine.Transform t in root.transform) UnityEngine.Object.Destroy(t.gameObject); UnityEngine.Object.Destroy(root); } if (cmd[0] == "clear") return "cleared"; }
if (cmd[0] == "make") {
    root = new UnityEngine.GameObject("Fastener rig");
    var o = new UnityEngine.Vector3(100, 0, 100);
    var up = UnityEngine.Quaternion.identity;   // z = up the stack
    var spacer = Protobot.PartsManager.GeneratePart("SPCR-Nylon-1/2in", o, up);
    var screw = Protobot.PartsManager.GeneratePart(cmd[1], o + new UnityEngine.Vector3(0, 0, 0.25f), up);
    var nut = Protobot.PartsManager.GeneratePart(cmd[2], o + new UnityEngine.Vector3(0, 0, -0.25f), up);
    return "made " + spacer.name + ", " + screw.name + ", " + nut.name;
}
var s = "";
foreach (var screw in UnityEngine.Object.FindObjectsByType<Protobot.Screw>(UnityEngine.FindObjectsSortMode.None)) {
    if (UnityEngine.Vector3.Distance(screw.transform.position, new UnityEngine.Vector3(100, 0, 100)) > 2) continue;
    s += screw.name + " length " + screw.ScrewLength.ToString("F3") + " target " + screw.holeDetector.TargetHoleFound + " holes " + screw.holeDetector.GetOrderedHoles().Count;
    var att = screw.GetAttachedParts();
    if (att != null) foreach (var a in att) s += " | " + a.name;
    s += "\n";
}
return s == "" ? "no screw" : s;
