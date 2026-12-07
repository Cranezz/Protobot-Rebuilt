var sb = new System.Text.StringBuilder();
var rotors = Protobot.Motion.GearTrain.Rotors();
sb.Append("rotors " + rotors.Count + " motors " + Protobot.Motion.MotorDrive.All.Count + " live " + System.Linq.Enumerable.Count(Protobot.Motion.MotorDrive.Live()) + "\n");
foreach (var m in Protobot.Motion.MotorDrive.Live()) {
    var s = Protobot.Motion.GearTrain.SystemOf(m, rotors);
    sb.Append(m.GetComponent<Protobot.SavedObject>().id + " at " + m.transform.position.ToString("F1") + " side " + Protobot.Motion.Controls.Side(m.gameObject) + " fkey " + Protobot.Motion.Dynamics.Token(m.gameObject, "fkey") + (s == null ? " NO SYSTEM" : " rotors " + s.rotors.Count + " meshes " + s.meshes.Count + " jammed " + s.jammed + " " + s.jamReason) + "\n");
}
foreach (var r in rotors) sb.Append("rotor shaft " + (r.shaft ? r.shaft.name + r.shaft.transform.position.ToString("F1") : "-") + " parts " + r.parts.Count + " gears " + r.gears.Count + " motors " + r.motors.Count + " bearings " + r.bearings.Count + "\n");
return sb.ToString();
