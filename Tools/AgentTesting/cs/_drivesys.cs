var s = "";
foreach (var m in Protobot.Motion.MotorDrive.Live()) {
    var sys = Protobot.Motion.GearTrain.SystemOf(m);
    s += Protobot.Motion.Controls.GivenName(m.gameObject) + ": " + (sys == null ? "no system" : sys.rotors.Count + " rotors jammed '" + sys.jammed + "' parts " + string.Join(";", sys.rotors.Select(r => string.Join(",", r.parts.Select(p => p.name))))) + "\n";
}
return s;
