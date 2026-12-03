// Play: the parts list tree per section (groups with child counts; leaves by name only at depth <= 2), to Temp/catdump.txt.
var sb = new System.Text.StringBuilder();
System.Action<Protobot.Interface.CatalogNode, int> Walk = null;
Walk = (n, d) => {
  var kids = n.children != null ? n.children.Count : 0;
  sb.AppendLine(new string(' ', d * 2) + n.name + (kids > 0 ? " [" + kids + "]" : "") + (n.typeId != null && kids == 0 ? "  <" + n.typeId + (n.p1 != null ? "-" + n.p1 : "") + ">" : ""));
  if (kids > 0 && d < 3) foreach (var c in n.children) Walk(c, d + 1);
};
foreach (var n in Protobot.Interface.PartsCatalog.Nodes) Walk(n, 0);
System.IO.File.WriteAllText("Temp/catdump.txt", sb.ToString());
return "lines " + sb.ToString().Split('\n').Length;
