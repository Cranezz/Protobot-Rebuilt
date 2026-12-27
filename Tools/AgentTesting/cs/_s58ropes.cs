// (Play, simulating) #58: the cascade ropes held as couplings (without the debug) and how many strings are stop walls.
var t = Protobot.Motion.Sandbox.CascadeRopesText();
var sb = new System.Text.StringBuilder();
foreach (var l in t.Split('\n')) { var i = l.IndexOf(" || "); var s = i > 0 ? l.Substring(0, i) : l; if (s.Trim() != "") sb.Append(System.Text.RegularExpressions.Regex.Replace(s, @"(length|pull) [0-9.]+", "$1 _") + "\n"); }
sb.Append("walls " + Protobot.Motion.Sandbox.Strings().Count);
return sb.ToString();
