// Makes a CAD import report zip without sending it: Temp/cadzip.txt = "PATH|1" (1 = include the file, 0 = not); with
// t_cad "recognize" run first (Play) its custom parts go in too. Writes Temp/cadzip.zip and lists what's inside.
var arg = System.IO.File.ReadAllText("Temp/cadzip.txt").Trim().Split('|');
var items = Protobot.CadImport.CadTest.last != null ? Protobot.CadImport.CadCustomList.ItemsOf(Protobot.CadImport.CadTest.last) : new System.Collections.Generic.List<Protobot.CadImport.CadCustomList.Item>();
var bytes = Protobot.CadImport.CadCustomList.Zip(items, arg[0], null, "test note", arg.Length < 2 || arg[1] == "1");
System.IO.File.WriteAllBytes("Temp/cadzip.zip", bytes);
var sb = new System.Text.StringBuilder(items.Count + " items, zip " + bytes.Length / 1024 + " KB\n");
using (var z = new System.IO.Compression.ZipArchive(new System.IO.MemoryStream(bytes))) {
    foreach (var e in z.Entries) sb.Append(e.FullName + " " + e.Length + "\n");
    var md = z.GetEntry("report.md");
    if (md != null) using (var r = new System.IO.StreamReader(md.Open())) foreach (var l in r.ReadToEnd().Split('\n')) if (l.Contains("riginal")) sb.Append("md: " + l + "\n");
}
return sb.ToString();
