var s = "";
foreach (var m in Protobot.Motion.MotorDrive.Live()) {
    var sys = Protobot.Motion.GearTrain.SystemOf(m);
    s += Protobot.Motion.Controls.GivenName(m.gameObject) + " side " + Protobot.Motion.Controls.Side(m.gameObject) + " at " + m.transform.position.ToString("F1") + ": ";
    if (sys == null) { s += "no system\n"; continue; }
    s += sys.rotors.Count + " rotors, jammed '" + sys.jammed + "'\n";
    foreach (var r in sys.rotors) s += "   rotor " + (r.shaft != null ? r.shaft.name : "?") + " ratio " + (sys.ratio != null && sys.ratio.ContainsKey(r) ? sys.ratio[r].ToString("F3") : "?") + ": " + string.Join(", ", r.parts.Select(p => p.name.Replace("(Clone)", ""))) + " | bearings " + r.bearings.Count + "\n";
}
return s;
