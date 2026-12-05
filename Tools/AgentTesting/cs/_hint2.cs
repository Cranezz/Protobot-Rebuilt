var f = typeof(Protobot.CadImport.Recognizer).GetField("Hints", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var arr = (System.Array)f.GetValue(null);
var sb = new System.Text.StringBuilder();
foreach (var o in arr) sb.Append(o.ToString() + " ; ");
return sb.ToString();
