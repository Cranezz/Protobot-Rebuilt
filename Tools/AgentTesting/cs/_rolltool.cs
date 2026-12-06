var cmd = System.IO.File.ReadAllText("Temp/rolltool.txt").Trim();
if (cmd == "begin") { Protobot.Motion.BandRollerTool.Begin(); return "active " + Protobot.Motion.BandRollerTool.Active; }
if (cmd == "stop") { Protobot.Motion.BandRollerTool.Stop(); return "stopped"; }
var sb = new System.Text.StringBuilder();
System.Action<System.Collections.Generic.IEnumerable<Protobot.Interface.CatalogNode>, string> walk = null;
walk = (nodes, path) => { foreach (var n in nodes) { if (n.action == "bandroller" || (n.name != null && n.name.Contains("Rubber band"))) sb.AppendLine(path + " > " + n.name + " [" + n.action + "]"); if (n.children != null) walk(n.children, path + " > " + n.name); } };
walk(Protobot.Interface.PartsCatalog.Nodes, "");
return sb.ToString();
