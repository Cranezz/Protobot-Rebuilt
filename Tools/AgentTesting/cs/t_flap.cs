// (Play) zip tie intake flaps. Temp/flap.txt =
//   "roller N LEN"      N flap ties (tails LEN") along the sample intake's 12" shaft (the longest shaft), where the
//                       shaft is bare, heads turned round it 90° apart, through the Zip tie tool's own code
//   "chain SPACING LEN" flaps on the first chain in the build (as a click with the tool would)
//   "pin DX DZ"         an Override pin lying on the floor in front of the shaft (DX along it, DZ out in front)
//   "list"              ties with tails, chains with flaps, pins
//   "sim" / "stop"      the sandbox
//   "motor P"           the intake shaft's motor at power P (-1..1)
//   "read"              flap bodies, their colliders' layers, pins' places, the shaft's turn speed
//   "shot NAME X Y Z PITCH YAW DIST"
var cmd = System.IO.File.ReadAllText("Temp/flap.txt").Trim().Split(' ');
var ci = System.Globalization.CultureInfo.InvariantCulture;
var o = new System.Text.StringBuilder();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public;
System.Func<GameObject, Bounds> Box = g => { var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; };
// the roller: the shaft named in Temp/flapshaft.txt (its middle's x,y,z), else the longest
var shafts = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)
    .Where(s => s.id != null && s.id.StartsWith("SHFT") && !Protobot.Extensions.IsDeleted(s.gameObject) && s.GetComponentInChildren<Renderer>() != null).Select(s => s.gameObject).ToList();
GameObject shaft = null;
if (System.IO.File.Exists("Temp/flapshaft.txt")) {
    var w = System.IO.File.ReadAllText("Temp/flapshaft.txt").Trim().Split(',').Select(x => float.Parse(x, ci)).ToArray();
    var want = new Vector3(w[0], w[1], w[2]);
    shaft = shafts.OrderBy(g => (Box(g).center - want).sqrMagnitude).FirstOrDefault();
}
if (shaft == null) shaft = shafts.OrderByDescending(g => Box(g).size.magnitude).FirstOrDefault();
var sb = shaft != null ? Box(shaft) : new Bounds();
var along = sb.size.x > sb.size.z ? Vector3.right : Vector3.forward;
var outFront = Vector3.Cross(Vector3.up, along);
if (cmd[0] == "roller") {
    var n = int.Parse(cmd[1]);
    var len = float.Parse(cmd[2], ci);
    Protobot.Motion.ZipTieTool.Begin();
    var tool = UnityEngine.Object.FindFirstObjectByType<Protobot.Motion.ZipTieTool>();
    var settings = (Protobot.Motion.ZipTieUi.Settings)typeof(Protobot.Motion.ZipTieTool).GetField("settings", flags).GetValue(null);
    settings.flap = true;
    settings.flapLength = len;
    settings.loose = false;
    var made = 0;
    var half = Vector3.Dot(sb.size, along) / 2f;
    var from = cmd.Length > 3 ? float.Parse(cmd[3], ci) : -half + 0.4f;
    for (var s = from; s < half - 0.4f && made < n; s += 0.25f) {
        var p = sb.center + along * s;
        Protobot.Motion.BandPost post;
        if (!Protobot.Motion.ZipTieTool.ThingAt(new Ray(p + Vector3.up * 6f, Vector3.down), out post) || post.part != shaft) continue;
        // the click: from a side, so the head (and the tail) goes that way
        var a = made * 90f;
        var side = Quaternion.AngleAxis(a, along) * Vector3.up;
        var way = (Vector3?)typeof(Protobot.Motion.ZipTieTool).GetMethod("FlapWay", flags).Invoke(null, new object[] { post, new Ray(p + side * 6f, -side) });
        var ok = (bool)typeof(Protobot.Motion.ZipTieTool).GetMethod("Make", flags).Invoke(tool, new object[] { new System.Collections.Generic.List<Protobot.Motion.BandPost> { post }, way });
        o.Append("at " + s.ToString("F2") + " way " + (way?.ToString("F2") ?? "none") + " made " + ok + "\n");
        if (ok) { made++; s += 0.55f; }
    }
    Protobot.Motion.ZipTieTool.Stop();
    return o.ToString();
}
if (cmd[0] == "chain") {
    var chain = Protobot.Motion.ChainLoop.All.FirstOrDefault(c => c != null && !Protobot.Extensions.IsDeleted(c.gameObject));
    if (chain == null) return "no chain";
    chain.SetFlaps(float.Parse(cmd[1], ci), float.Parse(cmd[2], ci), null);
    return chain.name + " " + chain.GetComponent<Parts_List.PartName>().name + " every " + chain.FlapEvery + " tie " + (chain.FlapTie?.name ?? "none");
}
if (cmd[0] == "pin") {
    var at = new Vector3(sb.center.x, 0f, sb.center.z) + along * float.Parse(cmd[1], ci) + outFront * float.Parse(cmd[2], ci);
    var pin = Protobot.EditorTools.MotionTestRig.Make("OVPN-Red Blue", at, Quaternion.FromToRotation(Vector3.up, cmd.Length > 3 && cmd[3] == "across" ? -outFront : along));
    pin.name = "Flap pin";
    Physics.SyncTransforms();
    var b = Box(pin);
    pin.transform.position += Vector3.up * (0.02f - b.min.y);
    return "pin at " + Box(pin).center.ToString("F2") + " size " + Box(pin).size.ToString("F2") + " shaft " + sb.center.ToString("F2") + " along " + along;
}
if (cmd[0] == "list") {
    o.Append("shaft " + (shaft != null ? shaft.GetComponent<Protobot.SavedObject>().id + " " + sb.center.ToString("F2") : "none") + " along " + along + "\n");
    foreach (var t in Protobot.Motion.ZipTie.All) if (t.tail > 0.01f) o.Append(t.GetComponent<Protobot.SavedObject>().id + ": " + t.Describe().Replace("\n", " / ") + " head " + t.headLocal.ToString("F2") + " tailpts " + (t.Shape != null ? t.Shape.tailLine.Count : -1) + "\n");
    foreach (var c in Protobot.Motion.ChainLoop.All) if (c != null && c.flapSpacing > 0f) o.Append(c.GetComponent<Parts_List.PartName>().name + " flaps " + c.Links.Count(l => l.Find("Flap") != null) + "\n");
    foreach (var g in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Flap pin")) o.Append("pin " + Box(g.gameObject).center.ToString("F2") + "\n");
    return o.ToString();
}
if (cmd[0] == "drive") {
    var p = float.Parse(cmd[1], ci);
    if (p == 0f) Protobot.Motion.Sandbox.TestSticks = null;
    else Protobot.Motion.Sandbox.TestSticks = () => new System.ValueTuple<Vector2, Vector2>(new Vector2(0f, p), new Vector2(0f, p));
    return "drive " + p;
}
if (cmd[0] == "shafts") {
    foreach (var g in shafts) o.Append(g.GetComponent<Protobot.SavedObject>().id + " " + Box(g).center.ToString("F2") + " size " + Box(g).size.ToString("F2") + "\n");
    foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) if (s.id != null && s.id.StartsWith("FWHL")) o.Append(s.id + " " + Box(s.gameObject).center.ToString("F2") + "\n");
    return o.ToString();
}
if (cmd[0] == "sim") { Protobot.Motion.Sandbox.Toggle(); return "sim " + Protobot.Motion.Sandbox.Running; }
if (cmd[0] == "stop") { if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "stopped"; }
if (cmd[0] == "motor") {
    var p = float.Parse(cmd[1], ci);
    // the motor whose gear train turns the long shaft
    foreach (var m in Protobot.Motion.MotorDrive.Live()) {
        var sys = Protobot.Motion.GearTrain.SystemOf(m);
        if (sys != null && sys.rotors.Any(r => r.shaft == shaft || r.parts.Contains(shaft))) { m.Manual = p; o.Append("motor " + m.name + " " + p + "\n"); }
    }
    return o.Length > 0 ? o.ToString() : "no motor turns the shaft";
}
if (cmd[0] == "read") {
    o.Append("flap bodies " + Protobot.Motion.Sandbox.FlapBodies.Count + "\n");
    var pieces = UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(b => b.name == "Flap piece").ToList();
    o.Append("flap pieces " + pieces.Count + " layers " + string.Join(",", pieces.Select(p => p.gameObject.layer).Distinct()) + "\n");
    foreach (var rb in Protobot.Motion.Sandbox.FlapBodies.Distinct()) if (rb != null) o.Append("body " + rb.name + " w " + rb.angularVelocity.magnitude.ToString("F1") + " rad/s\n");
    foreach (var g in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Flap pin")) {
        var pos = Protobot.Motion.Sandbox.SimPoint(g.gameObject, Box(g.gameObject).center);
        var axle = Protobot.Motion.Sandbox.SimPoint(shaft, sb.center); var fr = Protobot.Motion.Sandbox.SimDirection(shaft, outFront); o.Append("pin now " + pos.ToString("F2") + " (ahead of the roller " + (-Vector3.Dot(pos - axle, fr)).ToString("F2") + ", above it " + (pos.y - axle.y).ToString("F2") + ", up " + pos.y.ToString("F2") + ")\n");
    }
    return o.ToString();
}
if (cmd[0] == "shot") {
    foreach (var i in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Intro>(FindObjectsSortMode.None)) UnityEngine.Object.Destroy(i.gameObject);
    var v = cmd.Skip(2).Select(x => float.Parse(x, ci)).ToArray();
    Protobot.PivotCamera.Main.SetTransform(new Vector3(v[0], v[1], v[2]), new Vector3(v[3], v[4], 0f), -v[5]);
    UnityEditor.EditorApplication.isPaused = false;
    UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/" + cmd[1] + ".png"));
    return "shot";
}
return "?";
