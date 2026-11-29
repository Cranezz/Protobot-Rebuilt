var o = new System.Text.StringBuilder();
foreach (var s in Protobot.Motion.Sandbox.Strings()) o.Append("tension " + s.tension.ToString("0.0") + " peak " + s.peak.ToString("0.0") + (s.broken ? " BROKEN" : "") + " released " + s.line.released + " | ");
return o.ToString();
