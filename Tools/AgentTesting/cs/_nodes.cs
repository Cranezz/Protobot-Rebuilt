var sb = new System.Text.StringBuilder();
foreach (var l in Protobot.Motion.StringLine.All) {
  if (l == null) continue;
  sb.Append(l.kind.key + " len " + l.length.ToString("F2") + " turns " + l.turns.ToString("F2") + ":");
  foreach (var n in l.nodes) sb.Append(" [" + (n.post.part != null ? n.post.part.name : "-") + " r" + n.post.radius.ToString("F2") + (n.spool ? " S" : "") + (n.post.hole ? " H" : "") + " side" + n.side + "]");
  sb.AppendLine();
}
return sb.ToString();
