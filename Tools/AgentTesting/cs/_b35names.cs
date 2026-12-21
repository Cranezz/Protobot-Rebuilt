// (Simulating) every simulated body with its parts, mass, speed and drift from where it started, fastest first.
var inst = Protobot.Motion.Sandbox.Instance; if (inst == null) return "not simulating";
var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
var bodyOf = (System.Collections.IDictionary)typeof(Protobot.Motion.Sandbox).GetField("bodyOf", F).GetValue(inst);
var by = new System.Collections.Generic.Dictionary<Rigidbody, System.Collections.Generic.List<GameObject>>();
foreach (System.Collections.DictionaryEntry e in bodyOf) { var b = e.Value; var r = (Rigidbody)b.GetType().GetField("rb").GetValue(b); if (r == null) continue; if (!by.ContainsKey(r)) by[r] = new System.Collections.Generic.List<GameObject>(); by[r].Add((GameObject)e.Key); }
var rows = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, string>>();
foreach (var kv in by) {
    var p = kv.Value[0]; var now = Protobot.Motion.Sandbox.SimPoint(p, p.transform.position);
    var move = (now - p.transform.position).magnitude;
    var names = string.Join(", ", kv.Value.Take(12).Select(g => g.name.Replace("(Clone)", "") + "@" + g.transform.position.ToString("F1")));
    rows.Add(new System.Collections.Generic.KeyValuePair<float, string>(move, "moved " + move.ToString("0.0") + " v " + kv.Key.linearVelocity.magnitude.ToString("0.0") + " m " + kv.Key.mass.ToString("0.000") + " joints " + kv.Key.GetComponents<Joint>().Length + " n" + kv.Value.Count + " " + names));
}
rows.Sort((a, b) => b.Key.CompareTo(a.Key));
return string.Join("\n", rows.Select(x => x.Value));
