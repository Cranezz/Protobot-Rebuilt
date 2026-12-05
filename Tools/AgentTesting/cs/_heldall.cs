// Every pair CadHold holds as modelled, by id#uid.
var sb = new System.Text.StringBuilder();
System.Func<GameObject, string> Name = g => g == null ? "null" : (g.GetComponent<Protobot.SavedObject>()?.id ?? g.name) + "#" + (g.GetComponent<Protobot.SavedObject>()?.uid ?? 0);
foreach (var h in Protobot.CadImport.CadHold.HeldPairs()) sb.Append(Name(h.a)).Append(" + ").Append(Name(h.b)).Append('\n');
return sb.ToString();
