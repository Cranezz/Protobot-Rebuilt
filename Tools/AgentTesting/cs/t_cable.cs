// (Play) cables between real ports. Temp/cable.txt =
//   "ports"                         the brain's, the battery's and each motor's sockets (world)
//   "make KIND FROM TO [VIA] [LEN]" KIND V5 / 3W / PW; FROM, TO: brain:11, brain:A, brain:battery, motor:I (the I-th motor),
//                                   battery; VIA: points "x,y,z;x,y,z" (or "-"); LEN: auto / custom / mm
//   "clear"                         removes every cable
//   "list"                          every cable: kind, length, what it says
//   "look X Y Z PITCH YAW DIST NAME" camera, picture to Temp/NAME.png
var a = System.IO.File.ReadAllText("Temp/cable.txt").Trim().Split(' ');
var ci = System.Globalization.CultureInfo.InvariantCulture;
var o = new System.Text.StringBuilder();
var saved = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(s => !Protobot.Extensions.IsDeleted(s.gameObject)).ToList();
var rigOnly = System.IO.File.Exists("Temp/cablerig.txt");
if (rigOnly) saved = saved.Where(s => s.gameObject.name.StartsWith("CableRig ")).ToList();
var brain = saved.Select(s => s.gameObject).FirstOrDefault(g => Protobot.Motion.WirePorts.IsBrain(g));
var battery = saved.Select(s => s.gameObject).FirstOrDefault(g => Protobot.Motion.WirePorts.IsBattery(g));
var motors = saved.Where(s => s.id != null && s.id.StartsWith("MOTR")).OrderBy(s => s.transform.position.x).ThenBy(s => s.transform.position.z).Select(s => s.gameObject).ToList();
System.Func<string, Protobot.Motion.WireKind, Protobot.Motion.WirePort> Port = (spec, kind) => {
    var f = spec.Split(':');
    if (f[0] == "battery") return battery == null ? null : Protobot.Motion.WirePorts.Of(battery).FirstOrDefault();
    if (f[0] == "brain") {
        if (brain == null) return null;
        var all = Protobot.Motion.WirePorts.Of(brain);
        if (f[1] == "battery") return all.FirstOrDefault(p => p.kind == Protobot.Motion.WireKind.Power);
        return all.FirstOrDefault(p => p.label == "Port " + f[1]);
    }
    if (f[0] == "motor") { var m = motors[int.Parse(f[1])]; return Protobot.Motion.WirePorts.Of(m).FirstOrDefault(); }
    if (f[0] == "bumper") {
        var bump = saved.Select(x => x.gameObject).FirstOrDefault(g => g.name == "CableRig bumper");
        if (bump == null) return null;
        var bb = bump.GetComponentInChildren<Renderer>().bounds;
        var top = new Vector3(bb.center.x, bb.max.y, bb.center.z);
        return new Protobot.Motion.WirePort { part = bump, local = bump.transform.InverseTransformPoint(top), outLocal = bump.transform.InverseTransformDirection(Vector3.up),
                                              upLocal = bump.transform.InverseTransformDirection(Vector3.right), kind = Protobot.Motion.WireKind.ThreeWire, label = "" };
    }
    return null;
};
if (a[0] == "ports") {
    o.Append("brain " + (brain != null ? brain.transform.position.ToString("F2") : "none") + " battery " + (battery != null ? battery.transform.position.ToString("F2") : "none") + "\n");
    if (brain != null) foreach (var p in Protobot.Motion.WirePorts.Of(brain).Where(p => p.number == 1 || p.number == 11 || p.number == 21 || p.kind != Protobot.Motion.WireKind.Smart && (p.number <= 1)))
        o.Append("  brain " + p.label + " " + p.kind + " at " + p.Position.ToString("F2") + " out " + p.Out.ToString("F2") + "\n");
    if (battery != null) foreach (var p in Protobot.Motion.WirePorts.Of(battery)) o.Append("  battery " + p.label + " at " + p.Position.ToString("F2") + " out " + p.Out.ToString("F2") + "\n");
    for (var i = 0; i < motors.Count; i++) { var p = Protobot.Motion.WirePorts.Of(motors[i]).FirstOrDefault(); o.Append("  motor " + i + " " + (p == null ? "no port" : p.Position.ToString("F2") + " out " + p.Out.ToString("F2")) + "\n"); }
    return o.ToString();
}
if (a[0] == "rig") {
    foreach (var g in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("CableRig ")).Select(t => t.gameObject).ToList()) UnityEngine.Object.Destroy(g);
    System.Func<string, string, Vector3, Quaternion, GameObject> Make = (name, id, at, turn) => { var g = Protobot.EditorTools.MotionTestRig.Make(id, at, turn); g.name = "CableRig " + name; return g; };
    Make("brain", "BRAN", new Vector3(100f, 0.6f, 100f), Quaternion.identity);
    Make("motor", "MOTR-11W", new Vector3(100f, 1f, 111f), Quaternion.identity);
    Make("battery", "BTRY", new Vector3(91f, 0.92f, 100f), Quaternion.identity);
    Make("bumper", "VXSENSORS-V5 Bumper Switch", new Vector3(110f, 0.5f, 100f), Quaternion.identity);
    Physics.SyncTransforms();
    return "rig";
}
if (a[0] == "clear") { foreach (var w in Protobot.Motion.Wire.Wires.ToList()) UnityEngine.Object.Destroy(w.gameObject); return "cleared"; }
if (a[0] == "make") {
    var kind = a[1] == "3W" ? Protobot.Motion.WireKind.ThreeWire : a[1] == "PW" ? Protobot.Motion.WireKind.Power : Protobot.Motion.WireKind.Smart;
    var from = Port(a[2], kind);
    var to = Port(a[3], kind);
    if (from == null || to == null) return "no port: " + (from == null ? a[2] : a[3]);
    var gen = Protobot.PartsManager.GetPartType("WIRE").GetComponent<Protobot.PartGenerator>();
    gen.param1.value = Protobot.Motion.WirePartGenerator.Key(kind);
    var obj = gen.Generate(from.Position, Quaternion.identity);
    var wire = obj.GetComponent<Protobot.Motion.Wire>();
    var route = new System.Collections.Generic.List<Protobot.Motion.TubeNode>();
    route.Add(new Protobot.Motion.TubeNode { part = from.part, local = from.local, dirLocal = from.outLocal, kind = Protobot.Motion.TubeNode.Port, depth = Protobot.Motion.Wire.PortDepth(kind) });
    if (a.Length > 4 && a[4] != "-")
        foreach (var v in a[4].Split(';')) {
            var x = v.Split(',').Select(t => float.Parse(t, ci)).ToArray();
            route.Add(Protobot.Motion.PneumaticTube.Attach(obj.transform, new Vector3(x[0], x[1], x[2]), Vector3.zero, Protobot.Motion.TubeNode.Point, 0f, from.part));
        }
    route.Add(new Protobot.Motion.TubeNode { part = to.part, local = to.local, dirLocal = to.outLocal, kind = Protobot.Motion.TubeNode.Port, depth = Protobot.Motion.Wire.PortDepth(kind) });
    wire.Set(route);
    if (a.Length > 5 && a[5] != "auto") wire.SetLength(a[5] == "custom" ? -1 : int.Parse(a[5]));
    return "made: " + wire.Describe(wire.Length).Replace("\n", " / ") + " · route " + wire.Length.ToString("F2") + "\"";
}
if (a[0] == "list") {
    foreach (var w in Protobot.Motion.Wire.Wires) if (w != null) o.Append(w.GetComponent<Protobot.SavedObject>().id + " " + w.GetComponent<Parts_List.PartName>().name + ": " + w.Describe(w.Length).Replace("\n", " / ") + "\n");
    return o.ToString();
}
if (a[0] == "look") {
    foreach (var i in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Intro>(FindObjectsSortMode.None)) UnityEngine.Object.Destroy(i.gameObject);
    var v = a.Skip(1).Take(6).Select(x => float.Parse(x, ci)).ToArray();
    Protobot.PivotCamera.Main.SetTransform(new Vector3(v[0], v[1], v[2]), new Vector3(v[3], v[4], 0f), -v[5]);
    UnityEditor.EditorApplication.isPaused = false;
    UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/" + a[7] + ".png"));
    return "shot";
}
return "?";
