var sb = new System.Text.StringBuilder();
var rotors = Protobot.Motion.GearTrain.Rotors();
foreach (var r in rotors) {
  var b = Protobot.Motion.GearKit.Blocked(r);
  foreach (var p in Protobot.Motion.ScrewPawl.Of(r)) sb.AppendLine("pawl " + p.post.name + " at " + p.post.transform.position.ToString("F2") + " on " + p.gear.name + " blocks " + p.blocked);
  if (b != 0) sb.AppendLine("rotor " + r.Name + " at " + r.start.ToString("F1") + " blocked " + b);
}
var rings = 0;
foreach (var l in Protobot.Motion.StringLine.All) if (l != null) foreach (var n in l.nodes) if (n.spool) sb.AppendLine("spool on " + (n.post.part != null ? n.post.part.name : "-") + " winds " + Protobot.Motion.StandoffWinch.Winds(n.post));
return "rotors " + rotors.Count + "\n" + sb;
