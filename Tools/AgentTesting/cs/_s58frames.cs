// (Play, simulating) #58: each simulated string's frame, drum and moving points (StringDebug without the step details).
var sb = new System.Text.StringBuilder();
foreach (var l in Protobot.Motion.Sandbox.StringDebug().Split('\n')) { var i = l.IndexOf(" wound "); if (l.Trim() != "") sb.Append((i > 0 ? l.Substring(0, i) : l) + "\n"); }
return sb.ToString();
