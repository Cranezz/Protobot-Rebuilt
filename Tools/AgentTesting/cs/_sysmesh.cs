// Each motor's drive system: rotors (shaft, motors on it), meshes (gear part ids and where), jam reason.
var sb = new System.Text.StringBuilder();
var rotors = Protobot.Motion.GearTrain.Rotors();
foreach (var m in Protobot.Motion.MotorDrive.All) {
    if (m == null) continue;
    var s = Protobot.Motion.GearTrain.SystemOf(m, rotors);
    sb.Append("MOTOR ").Append(m.transform.position.ToString("F2")).Append(s == null ? " no system" : " rotors " + s.rotors.Count + " meshes " + s.meshes.Count + " jammed " + s.jammed + " " + s.jamReason).Append('\n');
    if (s == null) continue;
    foreach (var r in s.rotors) sb.Append("  rotor ").Append(r.shaft == null ? "-" : r.shaft.transform.position.ToString("F2")).Append(" motors ").Append(r.motors.Count).Append(" ratio ").Append(s.ratio.TryGetValue(r, out var k) ? k.ToString("F3") : "?").Append('\n');
    foreach (var mm in s.meshes) sb.Append("  mesh ").Append(mm.a.part.name).Append(mm.a.part.transform.position.ToString("F2")).Append(" - ").Append(mm.b.part.name).Append(mm.b.part.transform.position.ToString("F2")).Append('\n');
    sb.Append("  motor ratio ").Append(s.MotorRatio(m).ToString("F3")).Append('\n');
}
return sb.ToString();
