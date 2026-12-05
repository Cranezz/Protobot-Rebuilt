// (Play, after t_cad "recognize PATH") CadContacts.Touching on the last recognition's bodies the old way and the new way:
// time and whether they found the same pairs.
var bodies = new System.Collections.Generic.List<Protobot.CadImport.CadBody>();
foreach (var m in Protobot.CadImport.CadTest.last) bodies.AddRange(m.bodies);
System.Func<Protobot.CadImport.CadBody, string> key = b => b.key ?? b.name;
var w = System.Diagnostics.Stopwatch.StartNew();
Protobot.CadImport.CadContacts.OldWay = false;
var fresh = Protobot.CadImport.CadContacts.Touching(bodies, key);
var tNew = w.ElapsedMilliseconds; w.Restart();
var r = bodies.Count + " bodies: new " + fresh.Count + " pairs in " + tNew + " ms";
if (System.IO.File.Exists("Temp/contacts_old.txt")) {
    Protobot.CadImport.CadContacts.OldWay = true;
    var old = Protobot.CadImport.CadContacts.Touching(bodies, key);
    Protobot.CadImport.CadContacts.OldWay = false;
    r += "; old " + old.Count + " pairs in " + w.ElapsedMilliseconds + " ms; same: " + old.SetEquals(fresh);
}
return r;
