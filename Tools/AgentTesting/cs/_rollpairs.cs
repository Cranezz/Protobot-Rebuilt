// Sprockets with another on the same shaft line (band roller partners)
var sb = new System.Text.StringBuilder();
foreach (var e in Protobot.Motion.ChainLoop.AllSprockets()) {
  var part = e.part;
  var rim = Protobot.Motion.BandRoller.RimOf(part);
  if (rim == null) continue;
  var ps = Protobot.Motion.BandRoller.Partners(rim);
  sb.AppendLine(part.name + " " + rim.teeth + "T " + rim.center.ToString("F2") + " root " + rim.root.ToString("F3") + " tip " + rim.tipRadius.ToString("F3") + " faces " + rim.lo.ToString("F3") + "/" + rim.hi.ToString("F3") + " partners " + ps.Count + (ps.Count > 0 ? " first " + ps[0].teeth + "T at " + ps[0].center.ToString("F2") : ""));
}
return sb.ToString();
