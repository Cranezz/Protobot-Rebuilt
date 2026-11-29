var t = typeof(Protobot.Interface.NotebookPage);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var page = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.NotebookPage>();
var pages = (System.Collections.Generic.List<Protobot.Interface.Instructions.Page>)t.GetField("pages", bf).GetValue(page);
var parts = Protobot.Interface.StandIns.LiveParts();
var sb = new System.Text.StringBuilder();
foreach (var p in pages) {
  sb.Append("P").Append(p.number).Append(" steps ").Append(p.firstStep + 1).Append("-").Append(p.lastStep + 1).Append(": ");
  foreach (var e in Protobot.Interface.Instructions.PartsList(p, parts)) sb.Append(e.Item1).Append("x ").Append(e.Item2).Append("; ");
  sb.Append("\n");
}
return sb.ToString();
