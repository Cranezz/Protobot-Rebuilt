// the longest battery cable route, and how long a cable a route takes
var o = new System.Text.StringBuilder();
o.Append("battery max route " + Protobot.Motion.Wire.MaxRoute(Protobot.Motion.WireKind.Power).ToString("F3") + "\"\n");
foreach (var r in new[] { 5f, 18.5f, 25f }) o.Append("route " + r + "\" -> smart " + Protobot.Motion.Wire.LengthText(Protobot.Motion.Wire.Needed(Protobot.Motion.WireKind.Smart, r)) + ", battery " + Protobot.Motion.Wire.LengthText(Protobot.Motion.Wire.Needed(Protobot.Motion.WireKind.Power, r)) + "\n");
return o.ToString();
