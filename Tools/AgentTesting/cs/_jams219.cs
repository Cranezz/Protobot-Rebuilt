// (Play) every gear train that can't turn, why, and the parts the message points at
var rs = Protobot.Motion.GearTrain.Current(); var seen = new System.Collections.Generic.HashSet<Protobot.Motion.Rotor>(); var sb = new System.Text.StringBuilder(rs.Count + " shafts\n");
foreach (var r in rs) { if (seen.Contains(r)) continue; var s = Protobot.Motion.GearTrain.SystemOf(r, rs); if (s == null) continue; foreach (var x in s.rotors) seen.Add(x); if (s.jammed) sb.Append("jam: " + s.jamReason + " | " + (s.jamParts == null ? "-" : string.Join(" > ", s.jamParts.Select(p => p.GetComponent<Protobot.SavedObject>()?.id))) + "\n"); }
return sb.ToString();
