// (Play, a build open) every string and band: its points, the part each is on, what body, whether its end is wound
var sb = new System.Text.StringBuilder();
foreach (var l in Protobot.Motion.StringLine.All) { if (l == null) continue; sb.Append("STRING " + l.name + " len " + l.length.ToString("F2") + " " + l.Describe().Replace('\n', ' ') + "\n");
  foreach (var n in l.nodes) sb.Append("   " + (n.post?.part != null ? n.post.part.name + " uid" : "-") + " at " + (n.post != null ? n.post.Center.ToString("F2") + " axis " + n.post.Axis.ToString("F2") + " r " + n.post.radius.ToString("F2") : "") + " spool " + n.spool + " round " + n.Round + "\n"); }
return sb.ToString();
