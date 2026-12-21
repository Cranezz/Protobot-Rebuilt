// (Simulating #35's build) holds the lift gears' axle (SNDF-5.00in) to the frame, as a missing bearing would.
var inst = Protobot.Motion.Sandbox.Instance; if (inst == null) return "not simulating";
var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
var bodyOf = (System.Collections.IDictionary)typeof(Protobot.Motion.Sandbox).GetField("bodyOf", F).GetValue(inst);
Rigidbody main = null, axle = null;
foreach (System.Collections.DictionaryEntry e in bodyOf) { var b = e.Value; var r = (Rigidbody)b.GetType().GetField("rb").GetValue(b); if (r == null) continue; if (main == null || r.mass > main.mass) main = r; if (((GameObject)e.Key).GetComponent<Protobot.SavedObject>().id == "SNDF-5.00in") axle = r; }
if (axle == null) return "no axle";
var j = axle.gameObject.AddComponent<FixedJoint>(); j.connectedBody = main;
return "held " + axle.name + " to " + main.name;
