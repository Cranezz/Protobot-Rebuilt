// (Play, a build open) issue #38: a lift whose 60T gears' axle is zip-tied to the pinion shaft. Temp/b38.txt:
// "rotors" (the gear rotors, the ties' pairs) / "bodies" (Simulate running: which body each gear, tie post and its rotor is on,
// the trains) / "lift P" (lift motors at P) / "read" (the 60T gears' and standoffs' sim bodies against their start, the lift's height,
// Sandbox.MeshTieCount and the 12T-60T gear links).
var cmd = System.IO.File.ReadAllText("Temp/b38.txt").Trim().Split(' ');
var nl = "\n"; var sb = new System.Text.StringBuilder();
System.Func<GameObject, string> L = g => g == null ? "-" : (g.GetComponent<Protobot.SavedObject>() != null ? g.GetComponent<Protobot.SavedObject>().id : g.name) + "@" + g.transform.position.ToString("F2");
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public;
if (cmd[0] == "rotors") {
    foreach (var r in Protobot.Motion.GearTrain.Rotors()) {
        if (r.gears.Count == 0 && r.motors.Count == 0) continue;
        sb.Append("rotor " + L(r.shaft) + " axis " + r.axis.ToString("F2") + " gears " + string.Join(",", r.gears.Select(g => g.teeth + "T")) + " motors " + r.motors.Count + " fixed " + r.fixedToFrame + nl);
        sb.Append("   parts " + string.Join("; ", r.parts.Select(L)) + nl);
        sb.Append("   bearings " + string.Join("; ", r.bearings.Select(b => L(b.part))) + nl);
    }
    foreach (var t in Protobot.Motion.ZipTie.All) {
        if (t == null) continue;
        foreach (var p in t.Pairs()) sb.Append("tie " + t.name + " " + L(p.a.part) + " r " + p.a.radius.ToString("F3") + " axis " + p.a.Axis.ToString("F2") + " <-> " + L(p.b.part) + " r " + p.b.radius.ToString("F3") + " axis " + p.b.Axis.ToString("F2") + " clamp " + p.clamp + " most " + p.most.ToString("F3") + nl);
    }
    foreach (var p in Protobot.Motion.HeldCheck.Problems()) sb.Append("problem: " + p.text + nl);
    return sb.ToString();
}
var sim = Protobot.Motion.Sandbox.Instance;
if (cmd[0] == "sim") { if (!Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "simulating " + Protobot.Motion.Sandbox.Running; }
if (cmd[0] == "stop") { foreach (var m in Protobot.Motion.MotorDrive.All) if (m != null) m.Manual = 0f; if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "stopped"; }
if (cmd[0] == "lift") {
    var q = float.Parse(cmd[1], System.Globalization.CultureInfo.InvariantCulture); var c = 0;
    foreach (var m in Protobot.Motion.MotorDrive.All) if (m != null && Protobot.Motion.Controls.Side(m.gameObject) == "") { m.Manual = q; c++; }
    return "lift motors " + c + " at " + q;
}
var gears60 = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(s => s.id != null && s.id.StartsWith("GEAR-High Strength v2-60T")).Select(s => s.gameObject).ToList();
if (cmd[0] == "bodies") {
    if (sim == null) return "not simulating";
    var bodyOf = (System.Collections.IDictionary)typeof(Protobot.Motion.Sandbox).GetField("bodyOf", bf).GetValue(sim);
    System.Func<GameObject, Rigidbody> RB = g => g != null && bodyOf.Contains(g) ? (Rigidbody)bodyOf[g].GetType().GetField("rb").GetValue(bodyOf[g]) : null;
    System.Func<GameObject, string> B = g => { var rb = RB(g); return rb == null ? "none" : rb.name + "#" + rb.GetInstanceID() + " m " + rb.mass.ToString("F3"); };
    foreach (var g in gears60) sb.Append("60T " + L(g) + " body " + B(g) + nl);
    foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None))
        if (s.id != null && (s.id.StartsWith("GEAR-High Strength-12T") || s.id.StartsWith("SHFT-Normal-10") || s.id.StartsWith("SNDF-4.00") || s.id.StartsWith("MOTR"))) sb.Append(s.id + " " + L(s.gameObject) + " body " + B(s.gameObject) + nl);
    foreach (var t in Protobot.Motion.ZipTie.All) if (t != null) foreach (var p in t.Pairs()) sb.Append("tie " + L(p.a.part) + " body " + B(p.a.part) + " <-> " + L(p.b.part) + " body " + B(p.b.part) + nl);
    var trains = (System.Collections.IList)typeof(Protobot.Motion.Sandbox).GetField("trains", bf).GetValue(sim);
    foreach (var tr in trains) {
        var rotors = (System.Collections.IList)tr.GetType().GetField("rotors").GetValue(tr);
        var motors = (System.Collections.IList)tr.GetType().GetField("motors").GetValue(tr);
        var byJoint = (bool)tr.GetType().GetField("byJoint").GetValue(tr);
        var parts = new System.Collections.Generic.List<string>();
        foreach (var r in rotors) { var rb = (Rigidbody)r.GetType().GetField("Item1").GetValue(r); var fr = (Rigidbody)r.GetType().GetField("Item2").GetValue(r); parts.Add((rb != null ? rb.name + "#" + rb.GetInstanceID() : "-") + " in " + (fr != null ? fr.name + "#" + fr.GetInstanceID() : "-") + " k " + ((float)r.GetType().GetField("Item5").GetValue(r)).ToString("F2")); }
        sb.Append("train motors " + motors.Count + " byJoint " + byJoint + ": " + string.Join(" | ", parts) + nl);
    }
    sb.Append(Protobot.Motion.Sandbox.GearLinksText() + nl);
    return sb.ToString();
}
// read: where the sim bodies of the 60T gears and the standoffs (the lift's axle) are, against their start
if (sim != null) {
    var bodyOf2 = (System.Collections.IDictionary)typeof(Protobot.Motion.Sandbox).GetField("bodyOf", bf).GetValue(sim);
    foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) {
        if (s.id == null || !(s.id.StartsWith("GEAR-High Strength v2-60T") || s.id.StartsWith("SNDF-4.00") || s.id.StartsWith("SNDF-3/4"))) continue;
        if (!bodyOf2.Contains(s.gameObject)) continue;
        var body = bodyOf2[s.gameObject];
        var rb = (Rigidbody)body.GetType().GetField("rb").GetValue(body);
        var start = (Matrix4x4)body.GetType().GetField("startInverse").GetValue(body);
        if (rb == null) continue;
        var now = Matrix4x4.TRS(rb.position, rb.rotation, Vector3.one) * start;   // start pose -> now
        var at = now.MultiplyPoint3x4(s.transform.position);
        var turn = now.rotation.eulerAngles;
        sb.Append(s.id.Substring(0, System.Math.Min(30, s.id.Length)) + " start " + s.transform.position.ToString("F2") + " now " + at.ToString("F2") + " turned " + Quaternion.Angle(Quaternion.identity, now.rotation).ToString("F1") + nl);
    }
}
var high = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 16 && !r.isKinematic).Select(r => r.worldCenterOfMass.y).DefaultIfEmpty(0f).Max();
sb.Append("t " + Time.time.ToString("0.00") + " highest body " + high.ToString("F2") + " mesh ties " + Protobot.Motion.Sandbox.MeshTieCount + nl);
foreach (var g in Protobot.Motion.Sandbox.GearLinksText().Split('|')) if (g.Contains("ratio 0.200") || g.Contains("ratio -0.200")) sb.Append("  " + g.Trim().Substring(g.Trim().IndexOf("ratio")) + nl);
return sb.ToString();
