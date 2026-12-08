// Build 167 (Play): one hand turn on the 6b4b's lift shaft, applied in chunks. Temp/bigstep.txt "STEP [STEP...]": each
// value one MotorRunner.Apply call (all in one run), then End. Returns what each call turned.
var a = System.IO.File.ReadAllText("Temp/bigstep.txt").Trim().Split(' ');
var at = new UnityEngine.Vector3(-7.9f, 16.7f, -7.5f);
var all = Protobot.Motion.GearTrain.Current();
Protobot.Motion.Rotor best = null; var bd = 1e9f;
var keep = System.AppDomain.CurrentDomain.GetData("bigshaft") as UnityEngine.GameObject;
foreach (var x in all) { if (x.shaft == null) continue; if (keep != null) { if (x.shaft == keep) best = x; continue; } var d = (x.shaft.transform.position - at).magnitude; if (d < bd) { bd = d; best = x; } }
if (best == null) return "shaft lost"; System.AppDomain.CurrentDomain.SetData("bigshaft", best.shaft);
var run = Protobot.Motion.MotorRunner.Begin(Protobot.Motion.GearTrain.SystemOf(best, all), null, out var refusal);
if (run == null) return "refused " + refusal;
var res = "";
if (run.loops != null) {
    var dump = new System.Text.StringBuilder();
    foreach (var b in run.loops.bodies) { var names = new System.Collections.Generic.List<string>(); foreach (var o in b.objects) names.Add(o.name + o.GetInstanceID()); names.Sort(); dump.Append((run.still.Contains(b) ? "STILL " : "") + string.Join(",", names) + System.Environment.NewLine); }
    foreach (var pin in run.loops.pins) dump.Append("pin " + run.loops.bodies.IndexOf(pin.a) + "-" + run.loops.bodies.IndexOf(pin.b) + " gap " + (pin.a.Map(pin.point) - pin.b.Map(pin.point)).magnitude.ToString("0.000") + System.Environment.NewLine);
    System.IO.File.WriteAllText("Temp/loops_" + System.IO.File.ReadAllText("Temp/bigtag.txt").Trim() + ".txt", dump.ToString());
}
foreach (var s in a) res += s + "->" + Protobot.Motion.MotorRunner.Apply(run, float.Parse(s)).ToString("0.0") + " ";
Protobot.Motion.MotorRunner.End(run);
return best.shaft.name + " bearings " + best.bearings.Count + " | " + res + "| " + Protobot.Motion.MotorRunner.LoopInfo;
