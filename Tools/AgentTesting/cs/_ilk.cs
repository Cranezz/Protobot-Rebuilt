var sb = new System.Text.StringBuilder();
sb.Append("interlocks " + Protobot.Motion.Sandbox.Interlocks.Count + "\n");
foreach (var i in Protobot.Motion.Sandbox.Interlocks) sb.Append(i.a.name + " | " + i.b.name + " down " + i.down.ToString("0.00") + " up " + i.up.ToString("0.00") + "\n");
foreach (var line in Protobot.Motion.StringLine.All) { var t = line.GetComponent<Protobot.SavedObject>(); sb.Append("string " + (t != null ? t.id + " " + Protobot.Motion.Dynamics.Token(line.gameObject, "string") : "") + "\n"); }
return sb.ToString();
