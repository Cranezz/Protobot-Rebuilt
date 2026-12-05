var rotors = Protobot.Motion.GearTrain.Rotors();
var sb = new System.Text.StringBuilder();
var seen = new System.Collections.Generic.HashSet<Protobot.Motion.Rotor>();
foreach (var r in rotors) {
  if (seen.Contains(r)) continue;
  var sys = Protobot.Motion.GearTrain.SystemOf(r, rotors);
  foreach (var x in sys.rotors) seen.Add(x);
  var motors = 0; foreach (var m in sys.Motors) motors++;
  sb.AppendLine("system " + sys.rotors.Count + " rotors, motors " + motors + " blocked " + sys.blocked + " jammed " + sys.jammed + " slips " + sys.slips.Count + " diffs " + sys.differentials.Count);
  foreach (var x in sys.rotors) foreach (var p in Protobot.Motion.ScrewPawl.Of(x)) sb.AppendLine("   pawl " + p.post.name + " on " + p.gear.name + " blocks " + p.blocked);
}
return sb.ToString();
