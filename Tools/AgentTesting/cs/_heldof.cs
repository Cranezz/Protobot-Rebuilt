// For the first motor's gear system: every part on its rotors and what CadHold holds it to (held pairs, pins, kept),
// plus how many held pairs and pins there are in all.
var sb = new System.Text.StringBuilder();
var held = Protobot.CadImport.CadHold.HeldPairs().ToList();
var pins = Protobot.CadImport.CadHold.Pins().ToList();
sb.Append("held pairs ").Append(held.Count).Append(", pins ").Append(pins.Count).Append('\n');
System.Func<GameObject, string> Name = g => g == null ? "null" : (g.GetComponent<Protobot.SavedObject>()?.id ?? g.name) + "#" + (g.GetComponent<Protobot.SavedObject>()?.uid ?? 0);
var rotors = Protobot.Motion.GearTrain.Current();
var m = Protobot.Motion.MotorDrive.Live().FirstOrDefault();
var sys = Protobot.Motion.GearTrain.SystemOf(m, rotors);
foreach (var r in sys.rotors)
    foreach (var p in r.parts) {
        var with = held.Where(h => h.a == p || h.b == p).Select(h => Name(h.a == p ? h.b : h.a)).ToList();
        var pinned = pins.Where(h => h.a == p || h.b == p).Select(h => Name(h.a == p ? h.b : h.a)).ToList();
        sb.Append(Name(p)).Append(" held to [").Append(string.Join(", ", with)).Append("] pinned to [").Append(string.Join(", ", pinned)).Append("]\n");
    }
sb.Append("bearings: ").Append(string.Join(", ", sys.rotors.SelectMany(r => r.bearings).Select(b => Name(b.part)))).Append('\n');
return sb.ToString();
