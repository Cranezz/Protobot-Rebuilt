// (Play) The Inspect tab's rows: name, state, text, parts.
var sb = new System.Text.StringBuilder();
foreach (var r in Protobot.Builds.Inspection.Rows) sb.Append(r.name + " [" + r.state + "] " + r.text + " (" + r.parts.Count + " parts); ");
return sb.ToString();
