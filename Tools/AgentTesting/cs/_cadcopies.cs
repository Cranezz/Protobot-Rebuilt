// Play: where the copies of chosen leaf names are (Temp/cadparents.txt = path).
var path = System.IO.File.ReadAllText("Temp/cadparents.txt").Trim();
string error;
var bodies = Protobot.CadImport.CadImporter.Read(path, Protobot.CadImport.CadImporter.Up.Y, out error);
var sb = new System.Text.StringBuilder();
foreach (var b in bodies) if (b.Leaf.StartsWith("276-4840-001") || b.Leaf.StartsWith("276-8026-001") || b.Leaf == "276-8026-003 Web_10" || b.Leaf.StartsWith("LS-GEAR"))
  sb.AppendLine(b.Leaf + " " + Protobot.CadImport.Recognizer.Bounds(b).center + " size " + Protobot.CadImport.Recognizer.Bounds(b).size + " tris " + b.triangles.Count / 3);
System.IO.File.WriteAllText("Temp/cad_parents_out.txt", sb.ToString());
return "ok";
