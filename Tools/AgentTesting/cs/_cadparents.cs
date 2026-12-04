// Play: the bodies of a CAD file by parent path (Temp/cadparents.txt = path), counts and leaf names.
var path = System.IO.File.ReadAllText("Temp/cadparents.txt").Trim();
string error;
var bodies = Protobot.CadImport.CadImporter.Read(path, Protobot.CadImport.CadImporter.Up.Y, out error);
if (bodies == null) return "error " + error;
var sb = new System.Text.StringBuilder();
foreach (var g in System.Linq.Enumerable.GroupBy(bodies, b => b.Parent))
  sb.AppendLine(g.Count() + " | " + g.Key + " | " + string.Join(", ", System.Linq.Enumerable.Take(System.Linq.Enumerable.Distinct(System.Linq.Enumerable.Select(g, b => b.Leaf)), 8)));
System.IO.File.WriteAllText("Temp/cad_parents_out.txt", sb.ToString());
return "ok " + bodies.Count;
