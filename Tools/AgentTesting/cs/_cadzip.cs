// (Play, after t_cad "recognize") makes the custom parts report zip without sending it: Temp/cadzip.zip.
var items = Protobot.CadImport.CadCustomList.ItemsOf(Protobot.CadImport.CadTest.last);
var zip = typeof(Protobot.CadImport.CadCustomList).GetMethod("Zip", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var bytes = (byte[])zip.Invoke(null, new object[] { items, "C:/somewhere/clawbot.obj", null, "test note: these are the V5 Claw's pieces" });
System.IO.File.WriteAllBytes("Temp/cadzip.zip", bytes);
return items.Count + " items, zip " + bytes.Length / 1024 + " KB";
