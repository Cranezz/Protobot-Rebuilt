var n = 0; var names = new System.Collections.Generic.Dictionary<string,int>();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) { n++; var k = s.id.Split('-')[0]; names[k] = names.ContainsKey(k) ? names[k] + 1 : 1; }
var sb = new System.Text.StringBuilder("parts " + n + ": ");
foreach (var kv in names) sb.Append(kv.Key + " " + kv.Value + ", ");
return sb.ToString();
