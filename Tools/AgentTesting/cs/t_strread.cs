var o = new System.Text.StringBuilder();
foreach (var s in Protobot.Motion.Sandbox.Strings()) o.Append("slack " + s.slack.ToString("0.00") + " tension " + s.tension.ToString("0.0") + " peak " + s.peak.ToString("0.0") + " moving " + s.moving + (s.broken ? " BROKEN" : "") + "\n");
o.Append(Protobot.Motion.Sandbox.StringDebug());
return o.ToString();
