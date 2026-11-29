// (Play, a build loaded and settled) the mechanism check's results as text: every card, its verdict, summary and lines.
// Temp/mech.txt "open" also opens the panel (for a screenshot).
var sb = new System.Text.StringBuilder();
var cmd = System.IO.File.Exists("Temp/mech.txt") ? System.IO.File.ReadAllText("Temp/mech.txt").Trim() : "";
foreach (var r in Protobot.Motion.MechanismCheck.All()) {
    sb.Append("## ").Append(r.title).Append(" [").Append(r.kind).Append(", ").Append(r.verdict).Append("] share ").Append(r.loadShare.ToString("0.00")).Append(" speed ").Append(r.topSpeed.ToString("0.0")).Append('\n');
    sb.Append("   ").Append(r.summary).Append('\n');
    foreach (var l in r.lines) sb.Append("   ").Append(l.label).Append(": ").Append(l.value).Append('\n');
}
if (cmd == "open") Protobot.Interface.MechanismPanel.Open();
return sb.ToString();
