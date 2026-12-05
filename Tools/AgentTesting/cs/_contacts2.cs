// (Play, after t_cad "recognize PATH") writes CadContacts.Touching's pairs to Temp/contacts_<old|new>.txt (Temp/contacts_way.txt says which).
var way = System.IO.File.ReadAllText("Temp/contacts_way.txt").Trim();
var bodies = new System.Collections.Generic.List<Protobot.CadImport.CadBody>();
foreach (var m in Protobot.CadImport.CadTest.last) bodies.AddRange(m.bodies);
Protobot.CadImport.CadContacts.OldWay = way == "old";
var w = System.Diagnostics.Stopwatch.StartNew();
var pairs = Protobot.CadImport.CadContacts.Touching(bodies, b => b.key ?? b.name);
Protobot.CadImport.CadContacts.OldWay = false;
var lines = new System.Collections.Generic.List<string>();
foreach (var p in pairs) lines.Add(p.Item1 + " | " + p.Item2);
lines.Sort(System.StringComparer.Ordinal);
System.IO.File.WriteAllLines("Temp/contacts_" + way + ".txt", lines);
return way + " " + pairs.Count + " pairs in " + w.ElapsedMilliseconds + " ms";
