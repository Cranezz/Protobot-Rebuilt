// (Play) the rotors of the 6b4b's lift system (shaft kept by _bigstep.cs) and their parts.
var keep = System.AppDomain.CurrentDomain.GetData("bigshaft") as UnityEngine.GameObject;
var all = Protobot.Motion.GearTrain.Current();
Protobot.Motion.Rotor best = null; foreach (var x in all) if (x.shaft == keep) best = x;
if (best == null) return "no shaft";
var sys = Protobot.Motion.GearTrain.SystemOf(best, all);
var sb = new System.Text.StringBuilder();
foreach (var r in sys.rotors) { sb.Append(r.shaft.name + "@" + r.shaft.transform.position.ToString("F1") + " parts " + r.parts.Count + ": " + string.Join(",", System.Linq.Enumerable.Select(r.parts, p => p == null ? "null" : p.name + p.GetInstanceID())) + "  bearings " + string.Join(",", System.Linq.Enumerable.Select(r.bearings, b => b.Item1 == null ? "null" : b.Item1.name + b.Item1.GetInstanceID())) + "\n"); }
return sb.ToString();
