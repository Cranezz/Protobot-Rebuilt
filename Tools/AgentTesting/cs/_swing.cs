// Each motor's gear system: every rotor's axle, its parts (by id) and how far their weighted middle is off the axle (what
// CadDrive.Swing measures), and whether the system is jammed.
var sb = new System.Text.StringBuilder();
var rotors = Protobot.Motion.GearTrain.Current();
foreach (var m in Protobot.Motion.MotorDrive.Live()) {
    var sys = Protobot.Motion.GearTrain.SystemOf(m, rotors);
    sb.Append("motor ").Append(m.transform.position.ToString("F1")).Append(sys == null ? " no system\n" : " jammed " + sys.jammed + ", " + sys.rotors.Count + " rotors\n");
    if (sys == null) continue;
    foreach (var r in sys.rotors) {
        var sum = Vector3.zero; var weight = 0f;
        foreach (var part in r.parts) {
            if (part == null || part.GetComponent<Protobot.Motion.MotorDrive>() != null) continue;
            Bounds? bx = null;
            foreach (var rr in part.GetComponentsInChildren<Renderer>()) { if (bx == null) bx = rr.bounds; else { var b0 = bx.Value; b0.Encapsulate(rr.bounds); bx = b0; } }
            if (bx == null) continue;
            var w = Mathf.Max(0.001f, bx.Value.size.x * bx.Value.size.y * bx.Value.size.z);
            sum += bx.Value.center * w; weight += w;
        }
        var axis = r.axis.normalized;
        var mid = weight > 0 ? sum / weight : r.start;
        var arm = mid - (r.start + Vector3.Dot(mid - r.start, axis) * axis);
        sb.Append("  rotor axis ").Append(axis.ToString("F2")).Append(" at ").Append(r.start.ToString("F1")).Append(" arm ").Append(arm.magnitude.ToString("F2"))
          .Append(" parts: ").Append(string.Join(", ", r.parts.Where(p => p != null).Select(p => (p.GetComponent<Protobot.SavedObject>()?.id ?? p.name)))).Append('\n');
    }
}
return sb.ToString();
