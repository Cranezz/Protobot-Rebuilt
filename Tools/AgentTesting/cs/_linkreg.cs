// The open build's linkage summary, tensioners and pawls, with shaft pins on and off (Linkage.ShaftPinsOff).
var sb = new System.Text.StringBuilder();
foreach (var off in new[] { true, false }) {
  Protobot.Motion.Linkage.ShaftPinsOff = off;
  var parts = new System.Collections.Generic.List<UnityEngine.GameObject>();
  foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && p.activeInHierarchy) parts.Add(p);
  var m = Protobot.Motion.Linkage.Analyze(parts);
  sb.Append(off ? "OLD " : "NEW ").Append("bodies " + m.bodies.Count + " pins " + m.pins.Count);
  foreach (var c in Protobot.Motion.ChainLoop.All) { if (c == null) continue; var t = Protobot.Motion.ChainTensioner.Of(c); sb.Append(" | tens " + (t == null ? "none" : t.armPart.name + "/" + t.framePart.name + " carried " + t.carried.Count)); }
  foreach (var r in Protobot.Motion.GearTrain.Rotors()) foreach (var pw in Protobot.Motion.ScrewPawl.Of(r)) sb.Append(" | pawl " + pw.post.name + " blocks " + pw.blocked);
  sb.AppendLine();
}
Protobot.Motion.Linkage.ShaftPinsOff = false;
return sb.ToString();
