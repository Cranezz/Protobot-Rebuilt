// (Play, simulating) the parts of each body 0.03-1 kg: name, build place (Temp/body219.txt: a mass to list only that)
var f = System.IO.File.Exists("Temp/body219.txt") ? float.Parse(System.IO.File.ReadAllText("Temp/body219.txt"), System.Globalization.CultureInfo.InvariantCulture) : 0f;
var sb = new System.Text.StringBuilder();
var inst = typeof(Protobot.Motion.Sandbox).GetField("instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
var bodyOf = (System.Collections.IDictionary)typeof(Protobot.Motion.Sandbox).GetField("bodyOf", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(inst);
var by = new System.Collections.Generic.Dictionary<Rigidbody, System.Collections.Generic.List<GameObject>>();
foreach (System.Collections.DictionaryEntry e in bodyOf) { var rb = (Rigidbody)e.Value.GetType().GetField("rb").GetValue(e.Value); var go = (GameObject)e.Key; if (rb == null || go == null) continue; if (!by.ContainsKey(rb)) by[rb] = new System.Collections.Generic.List<GameObject>(); by[rb].Add(go); }
foreach (var kv in by.OrderByDescending(k => k.Key.mass)) { if (f > 0f ? Mathf.Abs(kv.Key.mass - f) > 0.0006f : kv.Key.mass < 0.03f || kv.Key.mass > 1f) continue;
  sb.Append("BODY m" + kv.Key.mass.ToString("F3") + " parts " + kv.Value.Count + "\n"); if (f > 0f) foreach (var g in kv.Value.OrderBy(g => g.transform.position.x)) sb.Append("  " + g.GetComponent<Protobot.SavedObject>()?.id + " " + g.transform.position.ToString("F2") + " fwd " + g.transform.forward.ToString("F1") + "\n"); }
return sb.ToString();
