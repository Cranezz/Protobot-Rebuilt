// (Play) bug #27: the motors (keys, their gear system's chains) and, simulating, the chain ties made.
var sb = new System.Text.StringBuilder();
var rotors = Protobot.Motion.GearTrain.Current();
foreach (var m in Protobot.Motion.MotorDrive.All) {
  if (m == null) continue;
  var rotor = rotors.FirstOrDefault(r => r.motors.Contains(m));
  var sys = rotor != null ? Protobot.Motion.GearTrain.SystemOf(rotor, rotors) : null;
  sb.Append("motor " + m.name + " at " + m.transform.position.ToString("F1") + " keys " + Protobot.Motion.Dynamics.Token(m.gameObject, "fkey") + "/" + Protobot.Motion.Dynamics.Token(m.gameObject, "rkey") + " side " + Protobot.Motion.Dynamics.Token(m.gameObject, "side") + " rotors " + (sys != null ? sys.rotors.Count : 0) + " chains " + (sys != null ? sys.chains.Count : 0) + " jammed " + (sys != null && sys.jammed) + "\n");
}
foreach (var t in Protobot.Motion.Sandbox.ChainTies) sb.Append("tie chain " + t.chain.transform.position.ToString("F1") + " part " + t.part.name + " k " + t.k + "\n");
sb.Append("sandbox " + Protobot.Motion.Sandbox.Running);
return sb.ToString();
