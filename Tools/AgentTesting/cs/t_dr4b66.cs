// (Play, build mode) #66: a double reverse four-bar whose middle bar carries two meshed 60T gears, one screwed to the lower
// stage's top arm and one to the upper stage's bottom arm (nothing else ties the stages), the lower stage driven by a motor
// on the tower (a 5x10 plate, held still in Simulate). Arms are 1-wide plates, 8" pivot to pivot, in one plane (axes +z).
// Temp/dr4b66.txt: probe | build [ANGLE] (lower arms' angle up from level, default 30) | joints | sim | drive P | read | stop
var cmd = System.IO.File.ReadAllText("Temp/dr4b66.txt").Trim().Split(' ');
var inv = System.Globalization.CultureInfo.InvariantCulture;
var sb = new System.Text.StringBuilder();
System.Func<string, GameObject> N = n => Protobot.PartsManager.FindLoadedObjects().FirstOrDefault(x => x != null && x.name == n);
const string Gear = "GEAR-High Strength-60T";
var Z = Vector3.forward;
System.Func<GameObject, System.Collections.Generic.List<Protobot.HoleCollider>> HolesZ = p => p.GetComponentsInChildren<Protobot.HoleCollider>(true).Where(x => Mathf.Abs(Vector3.Dot(x.transform.forward, Z)) > 0.98f).ToList();

if (cmd[0] == "probe") {
    foreach (var id in new[] { Gear, "GEAR-Normal-60T", "PLTE-1-5", "PLTE-5-10" }) {
        var p = Protobot.PartsManager.GeneratePart(id, new Vector3(0, 30, 0), Quaternion.LookRotation(Z, Vector3.up)); Physics.SyncTransforms();
        var b = p.GetComponent<Renderer>() != null ? p.GetComponent<Renderer>().bounds : new Bounds();
        sb.Append(id + " bounds " + b.min.ToString("F3") + ".." + b.max.ToString("F3") + " holes " + string.Join(" ", p.GetComponentsInChildren<Protobot.HoleCollider>(true).Take(14).Select(h => p.transform.InverseTransformPoint(h.transform.position).ToString("F2") + "f" + p.transform.InverseTransformDirection(h.transform.forward).ToString("F0") + "s" + h.transform.lossyScale.ToString("F2"))) + "\n");
        UnityEngine.Object.DestroyImmediate(p);
    }
    return sb.ToString();
}

if (cmd[0] == "build") {
    var a = (cmd.Length > 1 ? float.Parse(cmd[1], inv) : 30f) * Mathf.Deg2Rad;
    const float L = 8f, t = 0.046f, h = t / 2f;
    float z0 = 0f, z1 = t, z2 = 2f * t;
    var u = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);    // lower arms, tower -> middle bar
    var w = new Vector3(-u.x, u.y, 0f);                     // upper arms, middle bar -> carriage
    var up = Vector3.up;
    var P1 = new Vector3(0f, 8f, 0f); var P2 = P1 + up * 3f;
    var Q1 = P1 + u * L; var Q2 = Q1 + up * 3f; var R1 = Q2 + up * 2.5f; var R2 = R1 + up * 3f;
    var S1 = R1 + w * L; var S2 = S1 + up * 3f;
    System.Func<Vector3, float, Vector3> At = (p, zz) => new Vector3(p.x, p.y, zz);
    // a 1-wide plate in layer zz whose end hole is on `from`, its holes going `dir`
    System.Func<string, string, Vector3, Vector3, float, GameObject> Bar = (id, name, from, dir, zz) => {
        var p = Protobot.EditorTools.MotionTestRig.Make(id, At(from, zz), Quaternion.LookRotation(Z, Vector3.up)); p.name = name; Physics.SyncTransforms();
        var hs = HolesZ(p); Protobot.HoleCollider h1 = null, h2 = null; var most = -1f;
        foreach (var x in hs) foreach (var y in hs) { var d = (x.transform.position - y.transform.position).sqrMagnitude; if (d > most) { most = d; h1 = x; h2 = y; } }
        p.transform.RotateAround(h1.transform.position, Z, Vector3.SignedAngle(h2.transform.position - h1.transform.position, dir, Z)); Physics.SyncTransforms();
        p.transform.position += At(from, zz) - h1.transform.position; Physics.SyncTransforms();
        return p;
    };
    // a gear on the axle `c` (along z), its screw holes along `along`, its faces from zBack to zBack + thickness
    System.Func<string, Vector3, Vector3, float, bool, GameObject> MakeGear = (name, c, along, zFace, behind) => {
        var g = Protobot.EditorTools.MotionTestRig.Make(Gear, At(c, 0f), Quaternion.LookRotation(Z, Vector3.up)); g.name = name; Physics.SyncTransforms();
        var sideHole = g.transform.TransformDirection(Vector3.right);
        g.transform.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(sideHole, along, Z), Z) * g.transform.rotation; Physics.SyncTransforms();
        var center = Protobot.Motion.ChainLoop.SprocketFrame(g).Item1;
        var b = g.GetComponent<Renderer>().bounds;
        var dz = behind ? zFace - b.max.z : zFace - b.min.z;
        g.transform.position += new Vector3(c.x - center.x, c.y - center.y, dz); Physics.SyncTransforms();
        return g;
    };
    System.Func<GameObject, float> Thick = g => g.GetComponent<Renderer>().bounds.size.z;
    // tower: a 5x10 plate, its bottom right hole 1.5" under P1
    var T = Protobot.EditorTools.MotionTestRig.Make("PLTE-5-10", At(P1, z0), Quaternion.LookRotation(Z, Vector3.up)); T.name = "Tower"; Physics.SyncTransforms();
    var th = HolesZ(T); var ext = th.Aggregate(Vector3.zero, (m, x) => Vector3.Max(m, x.transform.position)) - th.Aggregate(Vector3.one * 1e6f, (m, x) => Vector3.Min(m, x.transform.position));
    if (ext.x > ext.y) { T.transform.RotateAround(T.transform.position, Z, 90f); Physics.SyncTransforms(); th = HolesZ(T); }
    var corner = th.OrderByDescending(x => x.transform.position.x * 10f - x.transform.position.y).First();
    T.transform.position += At(P1 - up * 1.5f, z0) - corner.transform.position; Physics.SyncTransforms();
    var A1 = Bar("PLTE-1-17", "A1", P1, u, z1);
    var A2 = Bar("PLTE-1-19", "A2", Q2 + u, -u, z1);
    var B1 = Bar("PLTE-1-19", "B1", R1 - w, w, z1);
    var B2 = Bar("PLTE-1-17", "B2", R2, w, z1);
    var M = Bar("PLTE-1-18", "Middle", Q1, up, z2);
    var C = Bar("PLTE-1-7", "Carriage", S1, up, z0);
    var G1 = MakeGear("G1", Q2, u, z1 - h, true);
    var G2 = MakeGear("G2", R1, w, z1 - h, true);
    var G0 = MakeGear("G0", P1, u, z1 + h, false);
    var gth = Thick(G1);
    // the motor behind the tower, its shaft up through the tower, A1 and G0 (G0's insert drives it)
    var motor = Protobot.EditorTools.MotionTestRig.Motor(At(P1, z0 - h), Z, Vector3.left); motor.name = "Motor";
    foreach (var d in new[] { 0.5f, 1.0f }) Protobot.EditorTools.MotionTestRig.Screw(At(P1 + Vector3.left * d, z0 + h), Z);
    Protobot.EditorTools.MotionTestRig.Shaft(At(P1, 0.2f), Z, 3);
    // pivots (joint screws, made joints by "joints"): the middle bar's four, the tower's top one, the carriage's two
    System.Action<string, Vector3, float, string, float> Pin = (name, p, head, size, nut) => { var s = Protobot.EditorTools.MotionTestRig.Screw(At(p, head), Z, size); s.name = name; Protobot.EditorTools.MotionTestRig.Nut(At(p, nut), Z); };
    Pin("pin Q1", Q1, z2 + h, "3/8in", z1 - h);
    Pin("pin R2", R2, z2 + h, "3/8in", z1 - h);
    Pin("pin Q2", Q2, z2 + h, "3/4in", z1 - h - gth);
    Pin("pin R1", R1, z2 + h, "3/4in", z1 - h - gth);
    Pin("pin P2", P2, z1 + h, "3/8in", z0 - h);
    Pin("pin S1", S1, z1 + h, "3/8in", z0 - h);
    Pin("pin S2", S2, z1 + h, "3/8in", z0 - h);
    // the gears screwed to their arms (two screws each; G0 one, A1 has no hole on the far side)
    foreach (var p in new[] { Q2 + u, Q2 - u, R1 + w, R1 - w }) { Protobot.EditorTools.MotionTestRig.Screw(At(p, z1 + h), Z, "3/4in"); Protobot.EditorTools.MotionTestRig.Nut(At(p, z1 - h - gth), Z); }
    Protobot.EditorTools.MotionTestRig.Screw(At(P1 + u, z1 + h + gth), Z, "3/4in"); Protobot.EditorTools.MotionTestRig.Nut(At(P1 + u, z1 - h), Z);
    return "built at " + (a * Mathf.Rad2Deg).ToString("F0") + " gear thickness " + gth.ToString("F3") + " parts " + Protobot.PartsManager.FindLoadedObjects().Count();
}

if (cmd[0] == "joints") {
    var c = 0; foreach (var n in new[] { "pin Q1", "pin R2", "pin Q2", "pin R1", "pin P2", "pin S1", "pin S2" }) { var s = N(n); if (s != null) { Protobot.Motion.Linkage.SetJoint(s, true); c++; } }
    var groups = ""; foreach (var n in new[] { "Tower", "A1", "A2", "B1", "B2", "Middle", "Carriage", "G0", "G1", "G2", "Motor" }) { Transform gt = null; groups += n + ":" + (N(n) != null && Protobot.Extensions.TryGetGroup(N(n), out gt) ? gt.name + "/" + gt.childCount : "-") + " "; }
    return "joints " + c + " | group sizes " + groups;
}

var sandbox = typeof(Protobot.Motion.Sandbox);
var key = "dr4b66";
if (cmd[0] == "sim") { UnityEditor.EditorApplication.isPaused = true;
    if (!Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle();
    var tower = Protobot.Motion.Sandbox.BodyOf(N("Tower")); if (tower != null) tower.isKinematic = true;
    System.AppDomain.CurrentDomain.SetData(key, null);
    return "simulating " + Protobot.Motion.Sandbox.Running + " tower held " + (tower != null) + " | " + Protobot.Motion.Sandbox.GearLinksText();
}
if (cmd[0] == "stop") { foreach (var m in Protobot.Motion.MotorDrive.All) if (m != null) m.Manual = 0f; if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "stopped"; }
if (cmd[0] == "drive") { var p = float.Parse(cmd[1], inv); foreach (var m in Protobot.Motion.MotorDrive.All) if (m != null) { m.Manual = p; m.Command = p; } return "motor at " + p; }
if (cmd[0] == "steps") {   // N physics steps exactly (as the simulation runs them), whatever the editor's frame time
    UnityEditor.EditorApplication.isPaused = true; var n = int.Parse(cmd[1]); var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    var fix = sandbox.GetMethod("FixedUpdate", BF); var sim = sandbox.GetField("instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
    var was = Physics.simulationMode; Physics.simulationMode = SimulationMode.Script;
    try { for (var s = 0; s < n; s++) { fix.Invoke(sim, null); Physics.Simulate(Time.fixedDeltaTime); } } finally { Physics.simulationMode = was; }
    cmd = new[] { "read" };
}
if (cmd[0] == "read") {
    var names = new[] { "A1", "A2", "B1", "B2", "Middle", "Carriage" };
    var rbs = names.Select(n => Protobot.Motion.Sandbox.BodyOf(N(n))).ToArray();
    if (rbs.Any(r => r == null)) return "no bodies (simulating?) " + string.Join(",", rbs.Select(r => r != null));
    var start = System.AppDomain.CurrentDomain.GetData(key) as Quaternion[];
    if (start == null) { start = rbs.Select(r => r.rotation).ToArray(); System.AppDomain.CurrentDomain.SetData(key, start); }
    System.Func<int, float> Turn = i => { float an; Vector3 ax; var dq = rbs[i].rotation * Quaternion.Inverse(start[i]); dq.ToAngleAxis(out an, out ax); if (an > 180f) an -= 360f; return float.IsNaN(ax.x) ? 0f : an * Vector3.Dot(ax, Z); };
    var m0 = Turn(4);
    float dA1 = Turn(0) - m0, dA2 = Turn(1) - m0, dB1 = Turn(2) - m0, dB2 = Turn(3) - m0;
    sb.Append("A1 " + dA1.ToString("F1") + " A2 " + dA2.ToString("F1") + " B1 " + dB1.ToString("F1") + " B2 " + dB2.ToString("F1") + " middle " + m0.ToString("F1")
        + " | out of step (A2 + B1) " + (dA2 + dB1).ToString("F2") + " | carriage y " + rbs[5].position.y.ToString("F2") + " bodies " + string.Join(",", rbs.Select(r => r.mass.ToString("F3"))) + "\n");
    sb.Append(Protobot.Motion.Sandbox.GearLinksText());
    return sb.ToString();
}
return "?";
